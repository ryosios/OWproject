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
    public class StageE3Tests
    {
        RoadNetwork net;
        RoadSectionLayoutGroup section;
        Route road;
        BlockLayoutElement lane;

        [SetUp] public void Setup()
        {
            net=new GameObject("E3").AddComponent<RoadNetwork>();
            road=new Route{knots=new(){Vector3.zero,Vector3.forward*20}};
            road.style.spacing=0;
            net.plan.roads.Add(road);
            section=RoadHierarchy.Create(net,road);
            SectionTools.Convert(section);
            lane=section.Bands()[1].GetComponent<BlockLayoutElement>();
        }
        [TearDown] public void Cleanup()=>Object.DestroyImmediate(net.gameObject);

        [Test] public void ConversionCanBeUndone()
        {
            var second=new Route();
            second.style.left=0;
            net.plan.roads.Add(second);
            var legacy=RoadHierarchy.Create(net,second);
            Undo.IncrementCurrentGroup();
            SectionTools.Convert(legacy);
            Undo.FlushUndoRecordObjects();
            Assert.AreEqual(2,legacy.Resolve(new RoadStyle()).Length);
            Undo.PerformUndo();
            Assert.IsFalse(legacy.custom);
            Assert.AreEqual(3,legacy.Bands().Length);
            Assert.AreEqual(0,legacy.GetComponentsInChildren<BlockLayoutElement>().Length);
            Undo.PerformRedo();
            Assert.IsTrue(legacy.custom);
            Assert.AreEqual(2,legacy.Resolve(new RoadStyle()).Length);
        }

        [Test] public void SharedWidthsAndClamping()
        {
            lane.preferred=3;lane.min=2;
            SectionTools.Add(section,RoadBand.Median,1);
            var second=SectionTools.Add(section,RoadBand.Lane,3).GetComponent<BlockLayoutElement>();
            second.weight=2;second.max=6;
            section.totalWidth=13;
            var style=new RoadStyle();
            var slots=section.Resolve(style);
            CollectionAssert.AreEqual(new[]{1.5f,4,1,5,1.5f},slots.Select(s=>s.Width));
            CollectionAssert.AreEqual(BlockLayoutElement.Solve(section.transform,0,13,0).Select(r=>r.size),slots.Select(s=>s.Width));
            Assert.AreEqual(10,style.width);
            section.totalWidth=16;
            slots=section.Resolve(style);
            Assert.AreEqual(6,slots[1].Width);
            Assert.AreEqual(6,slots[3].Width);
            section.totalWidth=6;
            Assert.Throws<ArgumentException>(()=>section.Resolve(style));
        }

        [Test] public void RepeatCarriesPathsAndCollision()
        {
            lane.preferred=3;lane.repeat=2;
            var posts=lane.gameObject.AddComponent<PathLayoutGroup>();
            posts.prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityCity/StageC3/StreetPost.prefab");
            var planner=RoadSectionLayoutGroup.Prepare(net,net.plan.Copy());
            planner.Build();
            Assert.AreEqual(10,planner.placements.Count);
            Assert.AreEqual(-1.5f,planner.placements[0].point.x,.001f);
            Assert.AreEqual(1.5f,planner.placements[5].point.x,.001f);
            var mesh=planner.outputs.Single().mesh;
            Assert.Greater(mesh.collision.Count,0);
            Assert.AreEqual(-4.5f,mesh.positions.Min(p=>p.x),.001f);
            Assert.AreEqual(4.5f,mesh.positions.Max(p=>p.x),.001f);
            Assert.AreEqual(5,road.style.width);
        }

        [Test] public void HierarchyOrderAndDisabledBands()
        {
            var cycle=SectionTools.Add(section,RoadBand.Cycle,1.25f);
            cycle.transform.SetSiblingIndex(1);
            var style=new RoadStyle();
            Assert.AreEqual(cycle,section.Resolve(style)[1].source);
            cycle.GetComponent<BlockLayoutElement>().ignoreLayout=true;
            Assert.AreEqual(3,section.Resolve(style).Length);
            cycle.GetComponent<BlockLayoutElement>().ignoreLayout=false;
            cycle.transform.SetAsLastSibling();
            Assert.Throws<ArgumentException>(()=>section.Resolve(style));
            cycle.enabled=false;
            Assert.AreEqual(3,section.Resolve(style).Length);
            lane.enabled=false;
            Assert.Throws<ArgumentException>(()=>section.Resolve(style));
        }

        [Test] public void SavedAvenueAndUndo()
        {
            var scene=EditorSceneManager.OpenScene(SectionTools.Scene,OpenSceneMode.Additive);
            try
            {
                var sample=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RoadNetwork>()).Single();
                var group=sample.GetComponentsInChildren<RoadSectionLayoutGroup>().Single(g=>g.custom);
                var slots=group.Resolve(new RoadStyle());
                Assert.AreEqual(6,slots.Length);
                Assert.AreEqual(2.6f,slots[2].Width,.001f);
                Assert.AreEqual(2.6f,slots[4].Width,.001f);
                var original=sample.generated;
                group.totalWidth=9;
                Assert.Throws<ArgumentException>(()=>RoadBuilder.Apply(sample,sample.plan));
                Assert.AreSame(original,sample.generated);
                group.totalWidth=13;
                var preview=RoadBuilder.Preview(sample,sample.plan);
                Assert.AreEqual(3,preview.candidates.Count);
                Assert.IsTrue(preview.outputs.Any(o=>o.name=="Bridge"));
                RoadBuilder.Apply(sample,sample.plan);
                Assert.AreEqual(8,sample.plan.roads[0].style.width,.001f);
                Undo.PerformUndo();
                Assert.AreEqual(7,sample.plan.roads[0].style.width,.001f);
                Undo.PerformRedo();
                Assert.AreEqual(8,sample.plan.roads[0].style.width,.001f);
            }
            finally {EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
