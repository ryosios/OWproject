using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityCity.Roads;
using Object=UnityEngine.Object;

namespace UnityCity
{
    public class RoadHierarchyTests
    {
        GameObject ground;
        RoadNetwork net;
        Route route;
        RoadBandGenerator[] bands;
        [SetUp] public void Setup()
        {
            ground=GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position=Vector3.down*.525f;
            ground.transform.localScale=new Vector3(100,1,100);
            net=new GameObject("Street").AddComponent<RoadNetwork>();
            net.support=ground.GetComponent<Collider>();
            net.material=AssetDatabase.LoadAssetAtPath<Material>("Assets/UnityCity/StageC2/Block.mat");
            route=new Route{knots=new(){Vector3.back*10,Vector3.forward*10}};
            route.style.spacing=0;
            net.plan.roads.Add(route);
            bands=RoadHierarchy.Create(net,route).Bands();
        }

        [TearDown] public void Cleanup()
        {
            Object.DestroyImmediate(net.gameObject);
            Object.DestroyImmediate(ground);
        }

        [Test] public void WidthPreviewAndFailureLeaveOriginalIntact()
        {
            RoadHierarchy.Create(net,route);
            Assert.AreEqual(1,net.GetComponentsInChildren<RoadSectionLayoutGroup>().Length);
            bands[0].width=3;
            route.name="Renamed";
            var p=RoadBuilder.Preview(net,net.plan);
            Assert.AreEqual(3,p.tracks.Single().route.style.left);
            Assert.AreEqual(1.5f,route.style.left);
            RoadBuilder.Apply(net,net.plan);
            Assert.AreEqual(3,net.plan.roads.Single().style.left);
            var old=net.generated;
            bands[2].band=RoadBand.Lane;
            Assert.Throws<ArgumentException>(()=>RoadBuilder.Apply(net,net.plan));
            Assert.AreSame(old,net.generated);
        }

        [Test] public void SpacingExclusionAndRebuild()
        {
            var group=bands[2].gameObject.AddComponent<PathLayoutGroup>();
            group.prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityCity/StageC3/StreetPost.prefab");
            var p=RoadBuilder.Preview(net,net.plan);
            Assert.AreEqual(5,p.placements.Count);
            var first=p.placements[0].point;
            Assert.AreEqual(3.25f,first.x,.001f);
            p.exclusions.Add(new Bounds(first,Vector3.one));
            p.Build();
            Assert.AreEqual(4,p.placements.Count);
            RoadBuilder.Apply(net,net.plan);
            RoadBuilder.Apply(net,net.plan);
            Assert.AreEqual(6,net.generated.childCount);
            Assert.IsTrue(PrefabUtility.IsPartOfPrefabInstance(net.generated.GetChild(1)));
            Assert.Less(Vector3.Distance(first,net.generated.GetChild(1).position),.001f);
            group.spacing=10;
            RoadBuilder.Apply(net,net.plan);
            Assert.AreEqual(3,net.generated.childCount);
            Undo.PerformUndo();
            Assert.AreEqual(6,net.generated.childCount);
            Undo.PerformRedo();
            Assert.AreEqual(3,net.generated.childCount);
        }

        [Test] public void SweepRespectsJunctionAndCollision()
        {
            net.plan.roads.Add(new Route{knots=new(){Vector3.left*10,Vector3.right*10}});
            var planner=new RoadPlanner(net.plan,null);
            planner.Approve(planner.candidates.Single(),Decision.Connect);
            Pavement Mesh()=>RoadBuilder.Preview(net,net.plan).outputs.Single(o=>o.id==route.id).mesh;
            var original=Mesh();
            var sweep=bands[1].gameObject.AddComponent<SweepGenerator>();
            var mixed=Mesh();
            Assert.AreEqual(original.collision.Count,mixed.collision.Count);
            Assert.Greater(mixed.visible.Count,original.visible.Count);
            sweep.collision=true;
            Assert.Greater(Mesh().collision.Count,original.collision.Count);
            var p=RoadBuilder.Preview(net,net.plan);
            var cuts=p.tracks.First().cuts;
            Assert.AreEqual(2,cuts.Count);
            var cut=new Vector2(cuts.Min(c=>c.x),cuts.Max(c=>c.y));
            foreach(var v in mixed.positions.Skip(original.positions.Count))
                Assert.IsFalse(v.z+10>cut.x+.001f && v.z+10<cut.y-.001f);
        }

        [Test] public void SavedSample()
        {
            var scene=EditorSceneManager.OpenScene(RoadHierarchy.Sample,OpenSceneMode.Additive);
            try
            {
                var sample=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RoadNetwork>()).Single();
                Assert.AreEqual(6,sample.GetComponentsInChildren<RoadSectionLayoutGroup>().Length);
                var p=RoadBuilder.Preview(sample,sample.plan);
                Assert.Greater(p.placements.Count,0);
                Assert.AreEqual(p.placements.Count,sample.generated.Cast<Transform>().Count(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)));
                Assert.AreEqual(3,p.candidates.Count);
            }
            finally {EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
