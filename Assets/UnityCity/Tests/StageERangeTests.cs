using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityCity.Roads;
using Object=UnityEngine.Object;

namespace UnityCity
{
    public class StageERangeTests
    {
        GameObject root;
        [SetUp] public void Setup()=>root=new GameObject("E");
        [TearDown] public void Cleanup()=>Object.DestroyImmediate(root);

        static T Add<T>(Component parent) where T:Component
        {
            var go=new GameObject(typeof(T).Name);
            go.transform.SetParent(parent.transform,false);
            return go.AddComponent<T>();
        }

        [Test] public void BoxInheritsSlotAndTint()
        {
            var box=root.AddComponent<BlockBoxGenerator>();
            var node=box.GetComponent<BlockTransform>();
            node.tint=new Color(1,.25f,1);
            node.rect.anchorMax.x=.5f;
            var range=new LayoutRange(new Bounds(Vector3.zero,new Vector3(8,3,2)),Color.cyan).Child(node);
            var shell=new ShellSettings();
            new GeneratorContext(range,shell,2,90).Run(box);
            var part=shell.parts.Single();
            Assert.AreEqual(new Vector3(-2,0,0),part.bounds.center);
            Assert.AreEqual(4,part.bounds.size.x);
            Assert.AreEqual(new Color(0,.25f,1),part.color);
            Assert.AreEqual(2,part.maskSet);
            Assert.AreEqual(90,part.yaw);
        }

        [Test] public void PolygonUsesChildDimensionsAndInheritedShape()
        {
            var parent=root.AddComponent<BlockTransform>();
            parent.shape=BlockShape.Polygon;
            parent.polygon=new[]{new Vector2(-.5f,-.5f),new Vector2(.5f,-.5f),new Vector2(0,.5f)};
            var child=Add<BlockTransform>(parent);
            child.shape=BlockShape.Inherit;
            child.rect.anchorMax.x=.5f;
            var slot=new LayoutRange(new Bounds(Vector3.zero,new Vector3(8,6,2)),Color.white).Child(child);
            var points=slot.Contour(child);
            Assert.AreEqual(3,points.Length);
            Assert.AreEqual(2,points.Max(v=>v.x));
            Assert.AreEqual(3,points.Max(v=>v.y));
            Assert.AreEqual(2,slot.bounds.size.z);
            CollectionAssert.AreEqual(points,SurfaceGenerator.Resolve(child,slot.bounds.size).points);
        }

        [Test] public void BuildingTrimAndNestedOffsets()
        {
            var city=root.AddComponent<CityBlock>();
            var path=Add<FootprintPath>(city);
            var outer=Add<PathTransform>(path);
            outer.trimStart=1; outer.trimEnd=28;
            outer.height=2;outer.tint=Color.cyan;
            var inner=Add<PathTransform>(outer);
            inner.trimStart=1;inner.trimEnd=2;inner.height=.5f;inner.lateral=.5f;
            inner.tint=new Color(1,.5f,1);
            var sweep=inner.gameObject.AddComponent<SweepGenerator>();
            sweep.profile=new[]{Vector2.zero,Vector2.right*.1f};
            var group=Add<PathLayoutGroup>(inner);
            group.prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityCity/StageC3/StreetPost.prefab");
            var p=BlockDesign.Default;
            p.width=10;p.depth=9;p.wing=WingSide.None;p.taper=0;
            var output=new ShellSettings();
            path.Apply(output,p);
            var face=output.pathFaces.Single();
            Assert.AreEqual(new Vector3(-3,2.5f,-5),face.a);
            Assert.AreEqual(new Vector3(3,2.5f,-5),face.b);
            Assert.AreEqual(new Color(0,.5f,1),face.color);
            Assert.Less(Vector3.Distance(new Vector3(-1,2.5f,-5),output.pathInstances.Single().point),.00001f);
            inner.trimStart=20;
            Assert.Throws<ArgumentException>(()=>path.Apply(new ShellSettings(),p));
        }

        [Test] public void RoadRangeUsesOriginalStations()
        {
            var net=root.AddComponent<RoadNetwork>();
            var route=new Route{knots=new(){Vector3.zero,Vector3.forward*20}};
            net.plan.roads.Add(route);
            var band=RoadHierarchy.Create(net,route).Bands()[2];
            var offset=Add<PathTransform>(band);
            offset.trimStart=3;offset.trimEnd=7;offset.lateral=.25f;offset.height=1;
            var group=Add<PathLayoutGroup>(offset);
            group.prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityCity/StageC3/StreetPost.prefab");
            var planner=RoadSectionLayoutGroup.Prepare(net,net.plan.Copy());
            planner.Build();
            Assert.AreEqual(2,planner.placements.Count);
            Assert.Less(Vector3.Distance(new Vector3(3.5f,1,5),planner.placements[0].point),.00001f);
            planner.exclusions.Add(new Bounds(planner.placements[0].point,Vector3.one));
            planner.Build();
            Assert.AreEqual(1,planner.placements.Count);
            Assert.AreEqual(9,planner.placements[0].point.z,.001f);
        }
    }
}
