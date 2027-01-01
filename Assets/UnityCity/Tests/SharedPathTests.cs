using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityCity.Roads;

namespace UnityCity
{
    public class SharedPathTests
    {
        [Test] public void RoadAndFootprintShareStations()
        {
            var plan=new RoadPlan();
            plan.roads.Add(new Route{knots=new(){new(-5,0,-4),new(5,0,-4)}});
            SampledPath road=new RoadPlanner(plan,null).tracks.Single();
            var ring=SampledPath.Ring(PlanarShape.Rectangle(-5,-4,5,4),0);
            Assert.IsFalse(road.Closed);
            Assert.IsTrue(ring.Closed);
            Assert.AreEqual(36,ring.Length);
            Assert.AreEqual(road.At(10),road.At(12));
            Assert.AreEqual(ring.At(35),ring.At(-1));
            Assert.Less(Vector3.Distance(road.Offset(4,1),ring.Offset(4,1)),.00001f);
            Assert.AreEqual(new Vector3(-6,0,-5),ring.Offset(0,1));
            Assert.AreEqual(ring.Offset(0,1),ring.Offset(ring.Length,1));
        }

        [TestCase(WingSide.Left)]
        [TestCase(WingSide.Right)]
        public void ReentrantCorner(WingSide side)
        {
            var p=BlockDesign.Default;
            p.wing=side;p.wingWidth=3;p.wingDepth=4;
            var ring=SampledPath.Ring(PlanarShape.Footprint(p,0),3);
            Assert.AreEqual(7,ring.samples.Count);
            for(int i=0;i<6;i++)
            {
                var a=ring.Offset(ring.distances[i],.25f);
                var b=ring.Offset(ring.distances[i+1],.25f);
                var dir=(ring.samples[i+1]-ring.samples[i]).normalized;
                Assert.AreEqual(3,a.y);
                Assert.AreEqual(.25f,Vector3.Dot(a-ring.samples[i],Vector3.Cross(Vector3.up,dir)),.0001f);
                Assert.Less(Vector3.Cross(b-a,dir).magnitude,.0001f);
            }
        }

        [Test] public void SavedBuildingRebuildAndUndo()
        {
            var scene=EditorSceneManager.OpenScene(SharedPathSample.Scene,OpenSceneMode.Additive);
            try
            {
                var house=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<CityBlock>()).Single();
                var path=house.GetComponentInChildren<FootprintPath>();
                var group=path.GetComponentInChildren<PathLayoutGroup>();
                var sweep=path.GetComponentInChildren<SweepGenerator>();
                var ring=path.Resolve(house.design);
                var before=house.generated.Surface.vertices;
                var posts=house.generated.transform.Cast<Transform>().Where(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)).ToArray();
                Assert.Greater(posts.Length,0);
                Assert.IsTrue(posts.All(t=>Mathf.Abs(t.localPosition.x)>1.25f || t.localPosition.z>house.design.Front));
                Assert.AreEqual(12,house.generated.settings.pathFaces.Count);
                house.transform.SetPositionAndRotation(new Vector3(8,0,4),Quaternion.Euler(0,90,0));
                void Apply()=>CityBuilder.Apply(house,house.design,new[]{house});
                Apply();
                CollectionAssert.AreEqual(before,house.generated.Surface.vertices);
                Assert.AreEqual(posts.Length,house.generated.transform.Cast<Transform>().Count(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)));
                Assert.Less(Vector3.Distance(house.transform.TransformPoint(ring.Place(group,ring.Offset).First().point),
                    house.generated.transform.Cast<Transform>().First(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)).position),.001f);
                var exclusion=path.GetComponentInChildren<ExcludeModifier>();
                exclusion.offset=ring.Place(group,ring.Offset).First().point;
                Assert.AreEqual(posts.Length-1,ShellSettings.Capture(house,house.design,false).pathInstances.Count);
                path.floor=2;
                Assert.AreEqual(house.design.Base(1),path.Resolve(house.design).At(0).y);
                path.floor=99;
                var old=house.generated;
                Assert.Throws<ArgumentException>(Apply);
                Assert.AreSame(old,house.generated);
                path.floor=1;
                sweep.enabled=false;
                Apply();
                Assert.AreEqual(0,house.generated.settings.pathFaces.Count);
                Undo.PerformUndo();
                Assert.AreEqual(12,house.generated.settings.pathFaces.Count);
                Undo.PerformRedo();
                Assert.AreEqual(0,house.generated.settings.pathFaces.Count);
            }
            finally {EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
