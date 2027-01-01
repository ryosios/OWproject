using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityCity
{
    public class WallHierarchyTests
    {
        static CityBlock[] Open(string path)=>EditorSceneManager.OpenScene(path).GetRootGameObjects()
            .SelectMany(go=>go.GetComponentsInChildren<CityBlock>()).ToArray();
        static WallGenerator[] Walls(CityBlock b)=>b.GetComponentsInChildren<WallGenerator>(true);
        [TearDown] public void Close()=>EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);

        [Test] public void ExistingScenesHavePersistentComponents()
        {
            int total=0;
            foreach(var path in StageC66Setup.Targets)
            foreach(var block in Open("Assets/UnityCity/"+path+".unity"))
            {
                total++;
                Assert.IsTrue(block.GetComponent<BlockTransform>());
                Assert.IsTrue(block.GetComponentInChildren<FloorGenerator>());
                Assert.IsTrue(block.GetComponentInChildren<RoofGenerator>());
                var walls=Walls(block);
                Assert.AreEqual(block.design.HasWing?6:4,walls.Length);
                Assert.AreEqual(walls.Length,walls.Select(w=>w.edgeId).Distinct().Count());
                foreach(var wall in walls) Assert.IsTrue(wall.GetComponent<BlockTransform>());
                foreach(var t in block.GetComponentsInChildren<Transform>(true))
                    Assert.AreEqual(0,GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
                var original=block.generated.Surface.vertices;
                var settings=ShellSettings.Capture(block,block.design);
                var geometry=new ShellGeometry(block.design,block.generated.contacts,settings);
                geometry.Build();
                var mesh=geometry.Mesh(false);
                try { CollectionAssert.AreEqual(original,mesh.vertices,path+" / "+block.name); }
                finally { UnityEngine.Object.DestroyImmediate(mesh); }
            }
            Assert.AreEqual(25,total);
        }

        [Test] public void ResizeMaintainsIdentityAndEditableChildren()
        {
            var all=Open(StageC66Setup.Path);
            var b=all.Single(x=>x.name=="Maison");
            var wall=Walls(b).Single(w=>w.edge==WallFace.Right);
            var strip=wall.transform.Find("Window Strip");
            var id=wall.edgeId;
            var p=b.design;
            p.width=12;
            CityBuilder.Apply(b,p,all);
            Assert.AreEqual(6,wall.transform.localPosition.x,.001f);
            Assert.AreSame(strip,wall.transform.Find("Window Strip"));
            Assert.AreEqual(id,wall.edgeId);
            Undo.PerformUndo();
            Assert.AreEqual(5,wall.transform.localPosition.x,.001f);
            Undo.PerformRedo();
            Assert.AreEqual(6,wall.transform.localPosition.x,.001f);
        }

        [Test] public void SixFacesCutAndProjectOutwards()
        {
            var all=Open(StageC66Setup.Path);
            foreach(var b in all)
            {
                var p=b.design;
                var data=ShellSettings.Capture(b,p);
                var old=b.generated.Surface.vertices;
                CityBuilder.Apply(b,p,all);
                CollectionAssert.AreEqual(old,b.generated.Surface.vertices);
                Physics.SyncTransforms();
                foreach(var frame in WallFrame.All(p))
                {
                    var wall=Walls(b).Single(w=>w.edge==frame.edge);
                    Assert.Less(Vector3.Distance(frame.origin,wall.transform.localPosition),.0001f);
                    Assert.Less(Vector3.Distance(frame.Inward,wall.transform.localRotation*Vector3.forward),.0001f);
                    if(frame.edge==WallFace.Front) continue;
                    var opening=data.windows.First(w=>w.face==frame.edge && w.level==1);
                    var origin=frame.Map(new Vector3(frame.Local(opening.x),4.3f,-1));
                    var ray=new Ray(b.transform.TransformPoint(origin),b.transform.TransformDirection(frame.Inward));
                    var collider=b.generated.GetComponent<MeshCollider>();
                    Assert.IsTrue(collider.Raycast(ray,out var hit,1.3f),frame.edge.ToString());
                    Assert.AreEqual(1.1f,hit.distance,.002f,frame.edge.ToString());
                    var rail=wall.GetComponentsInChildren<BlockTransform>().Single(x=>x.name=="Railing");
                    var center=data.instances[rail][0].center;
                    Assert.AreEqual(-.3f,Vector3.Dot(center-frame.origin,frame.Inward),.001f);
                }
            }
        }

        [Test] public void RemovingAnEditedEdgeIsRejected()
        {
            var all=Open(StageC66Setup.Path);
            var b=all.First(x=>x.design.HasWing);
            var p=b.design;
            var old=b.generated;
            p.wing=WingSide.None;
            Assert.Throws<ArgumentException>(()=>CityBuilder.Apply(b,p,all));
            Assert.AreSame(old,b.generated);
            Assert.AreEqual(6,Walls(b).Length);
        }

        [Test] public void ReplaceBarGeneratorWithoutChangingRepetition()
        {
            var all=Open(StageC66Setup.Path);
            var b=all.Single(o=>o.name=="Maison");
            var bar=b.transform.Find("Wall_Front/Upper Wall/Storey/Window/Railing/Balusters/Bar");
            var collar=bar.Find("Collar").GetComponent<BlockTransform>();
            var before=ShellSettings.Capture(b,b.design);
            int original=b.generated.Surface.vertexCount;
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            Undo.DestroyObjectImmediate(bar.GetComponent<BlockBoxGenerator>());
            Undo.AddComponent<BlockCylinderGenerator>(bar.gameObject).sides=8;
            var after=ShellSettings.Capture(b,b.design);
            Assert.AreEqual(208,after.parts.Count(p=>p.sides==8));
            CollectionAssert.AreEqual(before.instances[collar],after.instances[collar]);
            CityBuilder.Apply(b,b.design,all);
            Assert.AreEqual(original+208*(8*12-24),b.generated.Surface.vertexCount);
            Undo.CollapseUndoOperations(group);
            Undo.PerformUndo();
            Assert.IsTrue(bar.GetComponent<BlockBoxGenerator>());
            Assert.AreEqual(original,b.generated.Surface.vertexCount);
        }

        [Test] public void SideLayoutAndRotation()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var b=BuildingStudio.Create(BuildingPreset.GardenHouse,Vector3.zero);
            b.transform.rotation=Quaternion.Euler(0,43,0);
            var wall=Walls(b).Single(w=>w.edge==WallFace.Left);
            var strip=LayoutTools.WindowStrip(wall.transform);
            var p=b.design;
            p.taper=1;
            CityBuilder.Apply(b,p,new[]{b});
            var frame=WallFrame.All(p).Single(f=>f.edge==WallFace.Left);
            Assert.AreEqual(Mathf.Sqrt(82),frame.length,.0001f);
            Assert.IsTrue(b.generated.settings.windows.Any(w=>w.face==WallFace.Left));
            Assert.AreSame(wall.transform,strip.transform.parent);
            var old=b.generated;
            p.left=WindowPolicy.NoWindows;
            Assert.Throws<ArgumentException>(()=>CityBuilder.Apply(b,p,new[]{b}));
            Assert.AreSame(old,b.generated);
        }
    }
}
