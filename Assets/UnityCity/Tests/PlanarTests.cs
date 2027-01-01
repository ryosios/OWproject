using System;
using System.Linq;
using UnityEngine;
using UnityEditor.SceneManagement;
using NUnit.Framework;
namespace UnityCity
{
    public class PlanarTests
    {
        static float Area(PlanarShape shape)
        {
            float area=0;
            shape.Build((a,b,c,d)=>area+=(b.x-a.x)*(d.y-a.y+c.y-b.y)/2);
            return area;
        }
        [TestCase(ShapeOperation.Difference,3f)]
        [TestCase(ShapeOperation.Union,7f)]
        [TestCase(ShapeOperation.Intersection,1f)]
        public void Crossings(ShapeOperation op,float expected)
        {
            var p=new PlanarShape{points=PlanarShape.Rectangle(0,0,2,2)};
            p.cuts.Add(new ShapeCut{points=PlanarShape.Rectangle(1,1,3,3),operation=op});
            Assert.AreEqual(expected,Area(p),.0001f);
        }
        [Test] public void ConcaveAndHole()
        {
            var p=BlockDesign.Default;
            p.wing=WingSide.Left; p.wingWidth=4; p.wingDepth=4;
            var shape=new PlanarShape{points=PlanarShape.Footprint(p,0)};
            shape.cuts.Add(new ShapeCut{points=PlanarShape.Rectangle(-1,-1,1,1)});
            Assert.AreEqual(p.width*p.depth+12,Area(shape),.001f);
            Assert.IsFalse(shape.Contains(Vector2.zero));
            int sides=0;
            shape.Build((a,b,c,d)=>{},(a,b)=>sides++);
            Assert.AreEqual(10,sides);
            Assert.Throws<ArgumentException>(()=>PlanarShape.Validate(new[]{Vector2.zero,Vector2.one,Vector2.right,Vector2.up}));
        }
        [TestCase("StageC69",false)]
        [TestCase("StageC610",true)]
        public void Reopen(string stage,bool solid)
        {
            var scene=EditorSceneManager.OpenScene("Assets/UnityCity/"+stage+"/"+stage+".unity");
            try
            {
                var group=scene.GetRootGameObjects().Single(g=>g.name=="Polygon Pavilion").GetComponent<EdgeLayoutGroup>();
                var slots=group.GetComponentsInChildren<EdgeSlot>();
                Assert.AreEqual(8,slots.Length);
                var edge=slots.Single(e=>e.index==0);
                var collider=edge.GetComponent<MeshCollider>();
                var ray=new Ray(edge.transform.TransformPoint(0,0,-1),edge.transform.forward);
                Physics.SyncTransforms();
                Assert.AreEqual(!solid,collider.Raycast(ray,out _,2));
                foreach(var side in slots)
                {
                    var t=side.transform;
                    var test=new Ray(t.TransformPoint(0,0,-1),t.forward);
                    Assert.AreEqual(!solid,side.GetComponent<MeshCollider>().Raycast(test,out _,2),side.name);
                }
                EdgeEditor.Sync(group);
                Assert.AreSame(edge,group.GetComponentsInChildren<EdgeSlot>().Single(e=>e.index==0));
                var cap=group.transform.Find("Cap").GetComponent<BlockTransform>();
                Assert.AreEqual(8,cap.Path(Vector2.one).Length);
                cap.reference=cap;
                Assert.Throws<ArgumentException>(()=>cap.Path(Vector2.one));
                foreach(var b in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CityBlock>()))
                {
                    Assert.AreEqual(solid,b.generated.settings.planarFloors);
                    Assert.AreEqual(solid,b.generated.settings.ceiling);
                    Assert.IsNotNull(b.generated.GetComponent<MeshCollider>().sharedMesh);
                }
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); }
        }
    }
}
