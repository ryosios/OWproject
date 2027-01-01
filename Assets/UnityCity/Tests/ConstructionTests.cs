using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UnityCity
{
    public class SingleStoreyTests
    {
        const string Demo="Assets/UnityCity/StageC1/StageC1.unity";
        const string Shared="Assets/UnityCity/StageA/";

        static PlotHouse House()
        {
            var house=new GameObject("C1 test").AddComponent<PlotHouse>();
            house.grid=AssetDatabase.LoadAssetAtPath<Material>("Assets/UnityCity/StageC1/Grid.mat");
            house.floor=AssetDatabase.LoadAssetAtPath<Material>(Shared+"Floor.mat");
            house.trim=AssetDatabase.LoadAssetAtPath<Material>(Shared+"Oak.mat");
            house.accent=AssetDatabase.LoadAssetAtPath<Material>(Shared+"Teal.mat");
            return house;
        }

        static void CheckFacade(PlotHouse house,float x)
        {
            var generated=house.generated;
            Assert.IsTrue(generated);
            Assert.AreEqual(x,house.plan.doorX);
            Assert.AreEqual(x,house.plan.KeepOut.center.x);
            Assert.AreEqual(x-.69f,generated.Find("PierL").localPosition.x,.0001f);
            Assert.AreEqual(x+.69f,generated.Find("PierR").localPosition.x,.0001f);
            Assert.AreEqual(x-.5f,generated.Find("Hinge").localPosition.x,.0001f);
            Physics.SyncTransforms();
            bool Filled(float at) => generated.GetComponentsInChildren<BoxCollider>().Any(c=>
                c.name=="Front" && c.bounds.Contains(new Vector3(at,1,-3.4f)));
            Assert.IsFalse(Filled(x));
            Assert.AreEqual(x>.1f,Filled(-.35f));
            int walls=0;
            foreach(var filter in generated.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.name!="Front") continue;
                walls++;
                var mesh=filter.sharedMesh;
                Assert.IsTrue(mesh);
                var uv=mesh.uv;
                var normals=mesh.normals;
                var verts=mesh.vertices;
                for(int i=0;i<verts.Length;i++)
                {
                    if (normals[i].z>-.9f) continue;
                    var v=filter.transform.TransformPoint(verts[i]);
                    Assert.AreEqual((v.x+5)/2,uv[i].x,.0001f);
                    Assert.AreEqual(v.y/2,uv[i].y,.0001f);
                }
            }
            Assert.AreEqual(9,walls);
        }

        [Test]
        public void MoveOpeningUndoRedoAndRejectOverlap()
        {
            var house=House();
            try
            {
                var plan=HousePlan.Default;
                HouseBuilder.Apply(house,plan);
                CheckFacade(house,0);
                var chair=new InteriorRules.Box {bottom=new Vector3(.92f,0,-2.7f),
                    size=new Vector3(.5f,.8f,.5f),rotation=Quaternion.identity};
                Assert.IsFalse(plan.Blocks(chair));
                plan.doorX=.5f;
                Assert.IsTrue(plan.Blocks(chair));
                HouseBuilder.Apply(house,plan);
                CheckFacade(house,.5f);
                Undo.IncrementCurrentGroup();
                Undo.PerformUndo();
                CheckFacade(house,0);
                Undo.PerformRedo();
                CheckFacade(house,.5f);
                var old=house.generated;
                plan.doorX=2;
                Assert.Throws<System.ArgumentException>(()=>HouseBuilder.Apply(house,plan));
                Assert.AreSame(old,house.generated);
                CheckFacade(house,.5f);
            }
            finally { Object.DestroyImmediate(house.gameObject); }
        }

        [Test]
        public void SplitWithAndWithoutAlleys()
        {
            var house=House();
            var strip=new GameObject("Test strip").AddComponent<PlotStrip>();
            try
            {
                strip.palette=house;
                foreach(float alley in new[]{0,1.2f})
                {
                    strip.alley=alley;
                    var widths=strip.Split();
                    if (alley==0) Assert.That(widths.Length,Is.InRange(5,10));
                    Assert.AreEqual(50,widths.Sum()+alley*(widths.Length-1),.001f);
                    CollectionAssert.AreEqual(widths,strip.Split());
                    foreach(float width in widths) Assert.That(width,Is.InRange(4.9999f,10.0001f));
                    StripEditor.Generate(strip);
                    Assert.AreEqual(widths.Length,strip.generated.childCount);
                    Assert.AreEqual(widths.Length,strip.GetComponentsInChildren<PlotHouse>()
                        .Select(x=>x.plotId).Distinct().Count());
                    Undo.IncrementCurrentGroup();
                    Undo.PerformUndo();
                    Undo.PerformRedo();
                    Assert.AreEqual(widths.Length,strip.generated.childCount);
                    Assert.IsTrue(strip.generated.GetChild(0).Find("Generated/PierL"));
                }
            }
            finally
            {
                Object.DestroyImmediate(strip.gameObject);
                Object.DestroyImmediate(house.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator WalkThroughGeneratedDoor()
        {
            yield return new EnterPlayMode();
            EditorSceneManager.LoadSceneInPlayMode(Demo,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var house=Object.FindFirstObjectByType<PlotHouse>();
            CheckFacade(house,0);
            var player=Object.FindFirstObjectByType<WalkPlayer>();
            player.enabled=false;
            for(int i=0;i<155;i++) player.Step(Vector3.forward,1f/60);
            Assert.Greater(player.transform.position.z,-1.2f);
            Assert.AreEqual(1,player.tour.OpenAmount);
            for(int i=0;i<155;i++) player.Step(Vector3.back,1f/60);
            Assert.Less(player.transform.position.z,-8.5f);
            yield return new ExitPlayMode();
        }
    }
}
