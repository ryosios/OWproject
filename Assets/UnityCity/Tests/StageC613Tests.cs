using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor.SceneManagement;
namespace UnityCity
{
    public class StageC613Tests
    {
        [TestCase(RoofShape.Flat)]
        [TestCase(RoofShape.Gable)]
        [TestCase(RoofShape.Hip)]
        [TestCase(RoofShape.Mansard)]
        public void OctagonHeightAndCoverage(RoofShape shape)
        {
            var ring=Enumerable.Range(0,8).Select(i=>new Vector2(3*Mathf.Cos(i*Mathf.PI/4),2*Mathf.Sin(i*Mathf.PI/4))).ToArray();
            float area=0,max=0,expected=0;
            for(int i=0;i<8;i++) expected+=Vector2.Dot(Vector2.Perpendicular(ring[i]),ring[(i+1)%8])/2;
            RoofSurface.Build(ring,shape,3,1.5f,.2f,null,(a,b,c)=>{
                area+=Mathf.Abs(Vector3.Cross(b-a,c-a).y)/2;
                max=Mathf.Max(max,a.y,b.y,c.y);
            });
            Assert.AreEqual(expected,area,.001f);
            Assert.AreEqual(shape==RoofShape.Flat?3.2f:4.7f,max,.001f);
        }

        [Test] public void SetbackMovesSelectedEdge()
        {
            var path=PlanarShape.Rectangle(-4,-3,4,3);
            var upper=SetbackModifier.Apply(path,.75f,2);
            Assert.AreEqual(3.25f,upper[1].x);
            Assert.AreEqual(-4,upper[0].x);
            Assert.AreEqual(4,path[1].x);
            Assert.Throws<ArgumentException>(()=>SetbackModifier.Apply(path,9,2));
            Assert.Throws<ArgumentException>(()=>SetbackModifier.Apply(path,4,0));
            var p=BlockDesign.Default;
            p.taper=1; p.setback=.6f;
            var v=PlanarShape.Footprint(p,1);
            Assert.AreEqual(p.Half(-p.Front)-p.setback,v[2].x,.0001f);
        }

        [Test] public void ReloadAndEdit()
        {
            var scene=EditorSceneManager.OpenScene(StageC613Setup.Path);
            try
            {
                var roots=scene.GetRootGameObjects();
                var all=roots.SelectMany(g=>g.GetComponentsInChildren<CityBlock>()).ToArray();
                var house=all.Single(b=>b.name=="Maison");
                Assert.AreEqual(.75f,house.design.LowerWidth);
                Assert.AreEqual(2,all.Count(b=>b.generated.settings.roofPath.Length==6));
                var roof=roots.SelectMany(g=>g.GetComponentsInChildren<RoofMesh>()).Single();
                var mesh=roof.GetComponent<MeshFilter>().sharedMesh;
                Assert.AreSame(mesh,roof.GetComponent<MeshCollider>().sharedMesh);
                Assert.AreEqual(4.89f,mesh.bounds.max.y,.001f);
                Assert.Greater(mesh.bounds.size.x,roof.perimeter.size.x);
                roof.perimeter.height+=1;
                EdgeEditor.Sync(roof.perimeter);
                Assert.AreEqual(5.89f,roof.GetComponent<MeshFilter>().sharedMesh.bounds.max.y,.001f);
                var mod=house.GetComponent<SetbackModifier>();
                mod.distance=.6f;
                CityBuilder.Apply(house,house.design,all);
                Assert.AreEqual(4.4f,house.generated.settings.roofPath[1].x,.001f);
                Assert.AreEqual(16,house.generated.settings.windows.Count(w=>w.customFrame));
                mod.distance=7;
                var previous=house.generated;
                Assert.Throws<ArgumentException>(()=>CityBuilder.Apply(house,house.design,all));
                Assert.AreSame(previous,house.generated);
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); }
        }
    }
}
