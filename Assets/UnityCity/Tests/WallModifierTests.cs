using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityCity.Roads;
using Object=UnityEngine.Object;

namespace UnityCity
{
    public class WallModifierTests
    {
        CityBlock block;
        GameObject holder;
        OpeningModifier window;
        [SetUp] public void Setup()
        {
            block=new GameObject("Test walls").AddComponent<CityBlock>();
            block.design=BlockDesign.Default;
            holder=new GameObject("Target");
            holder.transform.SetParent(block.transform,false);
            window=holder.AddComponent<OpeningModifier>();
            window.targetWall=WallFace.Back;
            window.arch=false;
            window.width=1;
        }
        [TearDown] public void Cleanup()=>Object.DestroyImmediate(block.gameObject);
        ShellSettings Capture()=>ShellSettings.Capture(block,block.design);
        void Apply()=>CityBuilder.Apply(block,block.design,new[]{block});

        [TestCase(WallFace.Front,2f)]
        [TestCase(WallFace.Back,0f)]
        [TestCase(WallFace.Left,-1f)]
        [TestCase(WallFace.Right,1f)]
        public void FourFacesAndModes(WallFace face,float x)
        {
            window.targetWall=face;
            window.offsetX=x;
            foreach(OpeningKind mode in Enum.GetValues(typeof(OpeningKind)))
            {
                window.kind=mode;
                Apply();
                Assert.IsNotNull(block.generated.GetComponent<MeshCollider>().sharedMesh);
                Assert.AreEqual(face,block.generated.settings.windows.Single().face);
            }
        }

        [Test] public void RecessDecorationAndMovingWindow()
        {
            bool Hit(float x,out float depth)
            {
                Physics.SyncTransforms();
                var col=block.generated.GetComponent<MeshCollider>();
                bool found=col.Raycast(new Ray(new Vector3(x,1.4f,5.5f),Vector3.back),out var hit,2);
                depth=hit.distance;
                return found;
            }
            window.kind=OpeningKind.Recess;
            window.depth=.15f;
            Apply();
            Assert.IsTrue(Hit(0,out float recessed));
            Assert.AreEqual(1.15f,recessed,.001f);
            window.offsetX=2;
            Apply();
            Assert.IsTrue(Hit(0,out float restored));
            Assert.AreEqual(1,restored,.001f);
            window.kind=OpeningKind.Decoration;
            Apply();
            Assert.IsTrue(Hit(2,out float flat));
            Assert.AreEqual(1,flat,.001f);
        }

        [Test] public void ExplicitParentNearestAndWallThickness()
        {
            window.targetWall=WallFace.Parent;
            holder.AddComponent<WallTarget>().face=WallFace.Right;
            Assert.AreEqual(WallFace.Right,Capture().windows.Single().face);
            window.targetWall=WallFace.Nearest;
            Assert.Throws<ArgumentException>(()=>Capture());
            holder.transform.localPosition=Vector3.left*4;
            window.checkWallDepth=true;
            Assert.Throws<ArgumentException>(()=>Capture());
            holder.transform.localPosition=Vector3.left*5;
            Assert.AreEqual(WallFace.Left,Capture().windows.Single().face);
            block.design.left=WindowPolicy.NoWindows;
            Assert.Throws<ArgumentException>(()=>Capture());
        }

        [Test] public void ContactAndRoofRejectionKeepAcceptedShell()
        {
            window.targetWall=WallFace.Left;
            var builder=new ShellGeometry(block.design,new[]{new Contact{sign=-1,from=-1,to=1}},Capture());
            Assert.Throws<ArgumentException>(builder.Build);
            window.floor=1;
            window.targetWall=WallFace.Back;
            window.arch=true;
            Apply();
            var accepted=block.generated;
            var roof=holder.AddComponent<RoofModifier>();
            roof.shape=RoofShape.Flat;
            roof.profile.offset=-.6f;
            Assert.Throws<ArgumentException>(Apply);
            Assert.AreSame(accepted,block.generated);
        }

        [TestCase(RoofFit.Fit,5.8f,7.8f)]
        [TestCase(RoofFit.Clip,5.8f,6)]
        [TestCase(RoofFit.Extend,6,7.8f)]
        [TestCase(RoofFit.None,6,6)]
        public void RoofDirections(RoofFit mode,float eave,float ridge)
        {
            var p=block.design;
            var profile=new RoofProfile{mode=mode,walls=RoofWalls.Right,offset=-.2f,rise=2};
            Assert.AreEqual(eave,profile.Top(p,RoofShape.Gable,WallFace.Right,p.Front),.001f);
            Assert.AreEqual(ridge,profile.Top(p,RoofShape.Gable,WallFace.Right,0),.001f);
            Assert.AreEqual(6,profile.Top(p,RoofShape.Gable,WallFace.Left,0));
        }

        [Test] public void MaskStopsAtWidthAndFollowsWindow()
        {
            var layer=holder.AddComponent<VertexColorModifier>();
            layer.mask=new VertexMask{source=MaskSource.OpeningEdge,channel=MaskChannel.B,width=.2f,strength=1};
            float Sample(float x)
            {
                var mesh=block.generated.Surface;
                var colors=mesh.colors;
                return mesh.vertices.Select((v,i)=>Mathf.Abs(v.z-4.5f)<.001f && Mathf.Abs(v.x-x)<.001f?colors[i].b:0).Max();
            }
            Apply();
            Assert.AreEqual(1,Sample(.5f),.001f);
            Assert.AreEqual(0,Sample(.7f),.001f);
            window.offsetX=2;
            Apply();
            Assert.AreEqual(0,Sample(.5f),.001f);
            Assert.AreEqual(1,Sample(1.5f),.001f);
        }

        [Test] public void ExampleSceneReopensAndRebuilds()
        {
            var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(StageC4Extension.Path,
                UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                var roots=scene.GetRootGameObjects();
                var target=roots.SelectMany(r=>r.GetComponentsInChildren<WallTarget>()).Single();
                var house=target.GetComponentInParent<CityBlock>();
                var old=house.generated.Surface.vertices;
                Assert.Greater(house.generated.PlantCount,0);
                Assert.AreEqual(RoofFit.Fit,house.generated.settings.lower.mode);
                CityBuilder.Apply(house,house.design,CityBuilder.Street(house));
                CollectionAssert.AreEqual(old,house.generated.Surface.vertices);
                var network=roots.SelectMany(r=>r.GetComponentsInChildren<RoadNetwork>()).Single();
                Assert.AreEqual(1,RoadBuilder.Preview(network,network.plan.Copy()).exclusions.Count);
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true); }
        }

        [Test] public void LowerRoofOnlyChangesCoveredThreeMetres()
        {
            window.enabled=false;
            block.design.setback=3;
            var roof=holder.AddComponent<RoofModifier>();
            roof.lowerRoof=true;
            roof.profile.offset=.12f;
            roof.profile.rise=.53f;
            Apply();
            var shell=block.generated;
            var shape=shell.settings.lower;
            Assert.AreEqual(3,shape.LowerTop(block.design,WallFace.Back,1,4.5f));
            Assert.AreEqual(3.65f,shape.LowerTop(block.design,WallFace.Back,2,4.5f),.001f);
            Assert.AreEqual(3.12f,shape.LowerTop(block.design,WallFace.Right,5,0),.001f);
            Assert.AreEqual(3,shape.LowerTop(block.design,WallFace.Left,-5,0));
            Assert.IsTrue(shell.Surface.vertices.Any(v=>Vector3.Distance(v,new Vector3(5,3.12f,4.3f))<.001f));
            Assert.IsFalse(shell.settings.overrideRoof);
        }

        [Test] public void AppearanceKeepsGeometryAndMaterialRestrictions()
        {
            Apply();
            var original=block.generated.Surface.vertices;
            var a=holder.AddComponent<AppearanceModifier>();
            a.profile.green=SurfaceEffect.Rust;
            a.profile.allowRust=false;
            a.profile.fade=.35f;
            Assert.AreEqual(Vector4.zero,a.profile.Effects(new Color(0,1,0,0)));
            Assert.AreEqual(1,a.profile.Effects(Color.green).w);
            Apply();
            CollectionAssert.AreEqual(original,block.generated.Surface.vertices);
            var effects=new System.Collections.Generic.List<Vector4>();
            block.generated.Surface.GetUVs(2,effects);
            Assert.AreEqual(original.Length,effects.Count);
            Assert.IsTrue(effects.All(v=>v.x==0));
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(Shader.Find("UnityCity/Plaster")));
        }

        [Test] public void ScatterUsesSelectedSupportAndStableCells()
        {
            var ground=GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                window.enabled=false;
                ground.transform.position=new Vector3(0,-.5f,-7);
                ground.transform.localScale=new Vector3(12,1,5);
                holder.transform.localPosition=new Vector3(0,0,-7);
                var area=holder.AddComponent<ScatterModifier>();
                area.support=ground.GetComponent<Collider>();
                area.size=new Vector2(8,2);
                area.density=1;
                Physics.SyncTransforms();
                var points=Capture().points;
                Assert.Greater(points.Count,10);
                var exclude=holder.AddComponent<ExcludeModifier>();
                var keep=Capture().points;
                Assert.Less(keep.Count,points.Count);
                CollectionAssert.AreEqual(points.Where(p=>keep.Contains(p)).ToArray(),keep);
                exclude.enabled=false;
                CollectionAssert.AreEqual(points,Capture().points);
                ground.transform.position+=Vector3.down*2;
                Physics.SyncTransforms();
                Assert.IsEmpty(Capture().points);
            }
            finally { Object.DestroyImmediate(ground); }
        }

        [Test] public void TreesFollowWidthCutsAndExclusions()
        {
            Object.DestroyImmediate(window);
            var net=holder.AddComponent<RoadNetwork>();
            var route=new Route{name="A",knots=new(){Vector3.left*20,Vector3.right*20}};
            net.plan.roads.Add(route);
            net.plan.roads.Add(new Route{knots=new(){Vector3.back*20,Vector3.forward*20}});
            var trees=holder.AddComponent<StreetTreeModifier>();
            trees.routeName="A";
            trees.spacing=4;
            Vector3[] Build()
            {
                var planner=new RoadPlanner(net.plan,null);
                planner.Approve(planner.candidates.Single(),Decision.Connect);
                IntersectionModifier.Resolve(net,planner);
                planner.Build();
                return planner.treeBases.ToArray();
            }
            var original=Build();
            Assert.IsNotEmpty(original);
            Assert.IsTrue(original.All(v=>Mathf.Abs(v.x)>4));
            route.style.width=9;
            Assert.IsTrue(Build().All(v=>Mathf.Abs(v.z)>4.5f));
            var area=holder.AddComponent<ExcludeModifier>();
            area.size=Vector3.one*70;
            Assert.IsEmpty(Build());
            area.enabled=false;
            route.style.width=5;
            CollectionAssert.AreEqual(original,Build());
        }

        [Test] public void RoadExclusionLeavesPavingAndCollision()
        {
            Object.DestroyImmediate(window);
            var net=holder.AddComponent<RoadNetwork>();
            net.plan.roads.Add(new Route{knots=new(){Vector3.left*20,Vector3.right*20}});
            var p=new RoadPlanner(net.plan,null);
            p.Build();
            int count=p.outputs.Single().mesh.positions.Count;
            int solid=p.outputs.Single().mesh.collision.Count;
            holder.AddComponent<ExcludeModifier>().size=Vector3.one*60;
            IntersectionModifier.Resolve(net,p);
            p.Build();
            Assert.Less(p.outputs.Single().mesh.positions.Count,count);
            Assert.AreEqual(solid,p.outputs.Single().mesh.collision.Count);
        }
    }
}
