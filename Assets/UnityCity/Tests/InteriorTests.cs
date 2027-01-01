using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace UnityCity
{
    public class InteriorTests
    {
        const string Dir="Assets/UnityCity/StageA/";
        InteriorRoom room;
        string path, csv;

        [SetUp]
        public void SetUp()
        {
            path=AssetDatabase.GenerateUniqueAssetPath("Assets/UnityCity/TestLayout.asset");
            csv=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".csv");
            room=new GameObject("Test").AddComponent<InteriorRoom>();
            room.transform.SetPositionAndRotation(new Vector3(8,1,4),Quaternion.Euler(0,37,0));
            room.catalog=AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(Dir+"Catalog.asset");
            room.layout=Object.Instantiate(AssetDatabase.LoadAssetAtPath<InteriorLayout>(Dir+"ClockShop.asset"));
            room.buildingId=Guid.NewGuid().ToString();
            room.layout.buildingId=room.buildingId;
            AssetDatabase.CreateAsset(room.layout,path);
        }

        [TearDown]
        public void Cleanup()
        {
            if (room) Object.DestroyImmediate(room.gameObject);
            AssetDatabase.DeleteAsset(path);
            File.Delete(csv);
            File.Delete(Path.ChangeExtension(csv,".json"));
        }

        [Test]
        public void RotateSaveReloadAndUndo()
        {
            var rows=new List<Placement>(room.layout.rows);
            var first=InteriorRules.Resolve(room,rows,rows[1]);
            var desk=rows[0]; desk.position.x+=.4321f; desk.yaw+=23; rows[0]=desk;
            var expected=InteriorRules.Resolve(room,rows,rows[1]);
            Assert.Greater(Vector3.Distance(first.bottom,expected.bottom),.1);
            Undo.IncrementCurrentGroup();
            InteriorCsv.Commit(room,rows,1,false);
            Undo.IncrementCurrentGroup();
            Undo.PerformUndo();
            Assert.AreEqual(1,room.layout.revision);
            Assert.AreEqual(1,room.layout.rows[0].position.x);
            Undo.PerformRedo();
            AssetDatabase.SaveAssetIfDirty(room.layout);
            room.layout=null;
            Resources.UnloadAsset(AssetDatabase.LoadAssetAtPath<InteriorLayout>(path));
            room.layout=AssetDatabase.LoadAssetAtPath<InteriorLayout>(path);
            InteriorCsv.Export(csv,room.layout);
            var restored=InteriorCsv.Import(csv,room);
            Assert.AreEqual("desk01",restored[1].parentId);
            var actual=InteriorRules.Resolve(room,restored,restored[1]);
            Assert.Less(Vector3.Distance(room.transform.TransformPoint(expected.bottom),
                room.transform.TransformPoint(actual.bottom)),.001f);
            Assert.Less(Quaternion.Angle(expected.rotation,actual.rotation),.1f);
        }

        [Test]
        public void ContactOverlapAndRotation()
        {
            var rows=room.layout.rows;
            var chair=rows[2];
            chair.position=new Vector3(3.75f,0,0); rows[2]=chair;
            Assert.IsEmpty(InteriorRules.Validate(room,rows));
            chair.position.x+=.002f; rows[2]=chair;
            StringAssert.Contains("壁",InteriorRules.Validate(room,rows));
            chair.position.x=3.7f; chair.yaw=45; rows[2]=chair;
            StringAssert.Contains("壁",InteriorRules.Validate(room,rows));
            chair.position=rows[0].position; rows[2]=chair;
            StringAssert.Contains("desk01",InteriorRules.Validate(room,rows));
        }

        [Test]
        public void RepairWallCollisionAndApplyFullSnapshot()
        {
            InteriorCsv.Export(csv,room.layout);
            var proposal=InteriorCsv.Import(csv,room);
            var chair=proposal[2];
            chair.position.x=4;
            proposal[2]=chair;
            StringAssert.Contains("壁",InteriorCsv.Preview(room,proposal,true,out _));
            chair.position.x=-2;
            chair.locked=true;
            proposal[2]=chair;
            proposal.RemoveAt(1);
            proposal.Add(new Placement { placementId="extra", assetId="Chair_A", materialId="Oak",
                surfaceId="Floor1",position=Vector3.back });
            Assert.IsEmpty(InteriorCsv.Preview(room,proposal,true,out var diff));
            StringAssert.Contains("追加 extra",diff);
            StringAssert.Contains("削除 clock01",diff);
            StringAssert.Contains("移動 chair01",diff);
            InteriorCsv.Commit(room,proposal,1,true);
            Assert.AreEqual(2,room.layout.revision);
            Assert.IsTrue(room.layout.rows[1].locked);
            Assert.AreEqual(-2,room.layout.rows[1].position.x);
        }

        [TestCase("chair01","desk01")]
        [TestCase("Chair_A","Unknown")]
        [TestCase("Teal","Unknown")]
        [TestCase("-0.45","NaN")]
        [TestCase("-0.45","4")]
        [TestCase("desk01,Top","clock01,Top")]
        [TestCase("0.3,0,false","1.1,0,false")]
        [TestCase("true","false")]
        public void InvalidSnapshotIsAtomic(string from,string to)
        {
            InteriorCsv.Export(csv,room.layout);
            var text=File.ReadAllText(csv);
            StringAssert.Contains(from,text);
            File.WriteAllText(csv,text.Replace(from,to));
            var before=JsonUtility.ToJson(room.layout);
            var rows=InteriorCsv.Import(csv,room);
            Assert.Throws<InvalidDataException>(()=>InteriorCsv.Commit(room,rows,1,true));
            Assert.AreEqual(before,JsonUtility.ToJson(room.layout));
        }

        [Test]
        public void CheckParentLockDeletionAndRevision()
        {
            var rows=room.layout.rows;
            var clock=rows[1]; clock.protectPose=true; rows[1]=clock;
            var desk=rows[0]; desk.locked=false; rows[0]=desk;
            InteriorCsv.Export(csv,room.layout);
            var next=InteriorCsv.Import(csv,room);
            desk.position.x+=.3f; next[0]=desk;
            next.RemoveAt(2);
            StringAssert.Contains("clock01",InteriorCsv.Preview(room,next,true,out var diff));
            StringAssert.Contains("削除 chair01",diff);
            room.layout.revision++;
            Assert.Throws<InvalidDataException>(()=>InteriorCsv.Import(csv,room));
            Assert.Throws<InvalidOperationException>(()=>InteriorCsv.Commit(room,next,1,false));
        }
    }

    public class TourTests
    {
        [UnityTest]
        public IEnumerator TenRoundTrips()
        {
            yield return new EnterPlayMode();
            var scene=EditorSceneManager.LoadSceneInPlayMode("Assets/UnityCity/StageA/StageA.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var tour=Object.FindFirstObjectByType<InteriorTour>();
            Assert.IsNotNull(tour);
            var house=tour.rooms[0];
            var shop=tour.rooms[1];
            tour.Visit(house); tour.Tick(.2f);
            tour.Visit(null); tour.Tick(.1f);
            Assert.Greater(tour.OpenAmount,0);
            Assert.AreEqual(3,tour.active.Count);
            tour.Visit(house); tour.Tick(1);
            var chair=tour.active["chair01"];
            for (int i=0;i<10;i++)
                foreach (var next in new[]{shop,house})
                {
                    tour.Visit(next); tour.Tick(.2f);
                    Assert.AreEqual(3,tour.active.Count);
                    tour.Tick(1);
                    Assert.AreEqual(0,tour.active.Count);
                    Assert.IsFalse(chair.gameObject.activeSelf);
                    tour.Tick(1);
                    Assert.AreSame(chair,tour.active["chair01"]);
                    Assert.AreEqual(3,tour.Created);
                    Assert.AreEqual(next==shop?"Teal":"Oak",chair.GetComponent<Renderer>().sharedMaterial.name);
                    Assert.AreSame(next.transform,chair.parent);
                    Assert.Less(Vector3.Distance(chair.localPosition,next.layout.rows[2].position+Vector3.up*.4f),.001);
                }
            yield return new ExitPlayMode();
        }
    }
}
