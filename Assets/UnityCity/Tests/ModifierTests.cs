using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityCity.Roads;
using Object=UnityEngine.Object;

namespace UnityCity
{
    public class ModifierTests
    {
        GameObject root;
        CityBlock block;
        [SetUp] public void Setup()
        {
            root=new GameObject("C4");
            block=root.AddComponent<CityBlock>();
            block.design=BlockDesign.Default;
        }
        [TearDown] public void Cleanup()=>Object.DestroyImmediate(root);
        ShellSettings Capture()=>ShellSettings.Capture(block,block.design);
        void Apply()=>CityBuilder.Apply(block,block.design,new[]{block});

        [Test] public void SavedSceneRestoresSettingsAndJunction()
        {
            var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(StageC4Setup.Path,
                UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                var all=scene.GetRootGameObjects();
                var opening=all.SelectMany(o=>o.GetComponentsInChildren<OpeningModifier>()).Single();
                var house=(CityBlock)opening.Owner;
                var mesh=house.generated.Surface;
                Assert.IsNotNull(mesh);
                Assert.AreEqual(1,house.generated.settings.windows.Count);
                Assert.IsTrue(house.generated.settings.overrideRoof);
                var junction=all.SelectMany(o=>o.GetComponentsInChildren<IntersectionModifier>()).Single();
                var net=(RoadNetwork)junction.Owner;
                var preview=RoadBuilder.Preview(net,net.plan.Copy());
                Assert.AreEqual(4,preview.outputs.Single(o=>o.id==junction.junctionId).links.Length);
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true); }
        }

        [Test] public void RoofPriorityConflictAndDisable()
        {
            var a=root.AddComponent<RoofModifier>();
            a.shape=RoofShape.Flat;
            var b=root.AddComponent<RoofModifier>();
            Assert.Throws<ArgumentException>(()=>Capture());
            b.priority=1;
            Assert.AreEqual(RoofShape.Gable,Capture().roof);
            b.enabled=false;
            Assert.AreEqual(RoofShape.Flat,Capture().roof);
            a.enabled=false;
            Assert.IsFalse(Capture().overrideRoof);
        }

        [Test] public void UndoRedoRestoresAcceptedSettings()
        {
            Apply();
            var original=block.generated.Surface.vertices;
            var roof=root.AddComponent<RoofModifier>();
            roof.shape=RoofShape.Flat;
            Apply();
            var changed=block.generated.Surface.vertices;
            Assert.AreNotEqual(original.Length,changed.Length);
            UnityEditor.Undo.PerformUndo();
            CollectionAssert.AreEqual(original,block.generated.Surface.vertices);
            Assert.IsFalse(block.generated.settings.overrideRoof);
            UnityEditor.Undo.PerformRedo();
            CollectionAssert.AreEqual(changed,block.generated.Surface.vertices);
            Assert.IsTrue(block.generated.settings.overrideRoof);
        }

        [Test] public void RegenerationRestoresLegacyGeometry()
        {
            Apply();
            var original=block.generated.Surface.vertices;
            int plants=block.generated.PlantCount;
            Assert.Greater(plants,0);
            var area=root.AddComponent<ExcludeModifier>();
            area.size=Vector3.one*40;
            var window=root.AddComponent<OpeningModifier>();
            window.floor=1;
            var layer=root.AddComponent<VertexColorModifier>();
            layer.mask.channel=MaskChannel.R;
            Apply();
            Assert.AreEqual(0,block.generated.PlantCount);
            Assert.IsTrue(block.generated.Surface.colors.Any(c=>c.r>0));
            Assert.AreEqual(1,block.generated.settings.windows.Count);
            var accepted=block.generated;
            window.floor=0;
            window.offsetX=block.design.entry;
            Assert.Throws<ArgumentException>(Apply);
            Assert.AreSame(accepted,block.generated);
            area.enabled=layer.enabled=window.enabled=false;
            Apply();
            CollectionAssert.AreEqual(original,block.generated.Surface.vertices);
            Assert.AreEqual(plants,block.generated.PlantCount);
        }

        [Test] public void JunctionRequiresApprovedArmsAndPreservesPlan()
        {
            Object.DestroyImmediate(block);
            var net=root.AddComponent<RoadNetwork>();
            var plan=net.plan;
            plan.roads.Add(new Route{knots=new(){Vector3.left*20,Vector3.right*20}});
            plan.roads.Add(new Route{knots=new(){Vector3.forward*20,Vector3.back*20}});
            var p=new RoadPlanner(plan,null);
            var j=root.AddComponent<IntersectionModifier>();
            Assert.Throws<ArgumentException>(()=>IntersectionModifier.Resolve(net,p));
            j.Bind(j.Search(p));
            IntersectionModifier.Resolve(net,p);
            p.Build();
            Assert.AreEqual(4,p.outputs.Single(o=>o.id==j.junctionId).links.Length);
            Assert.IsEmpty(plan.choices);
            j.enabled=false;
            IntersectionModifier.Resolve(net,p);
            p.Build();
            Assert.IsFalse(p.tracks.Any(t=>t.cuts.Count>0));
            j.enabled=true;
            plan.roads[0].id="changed";
            Assert.Throws<ArgumentException>(()=>IntersectionModifier.Resolve(net,new RoadPlanner(plan,null)));
        }
    }
}
