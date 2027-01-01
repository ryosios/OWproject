using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityCity
{
    public class HierarchyLayoutTests
    {
        CityBlock house;
        BlockTransform Node(string name)=>house.GetComponentsInChildren<BlockTransform>().Single(b=>b.name==name);
        ShellSettings Capture()=>ShellSettings.Capture(house,house.design);
        void Apply()=>CityBuilder.Apply(house,house.design,CityBuilder.Street(house));

        [SetUp] public void Setup()
        {
            var scene=EditorSceneManager.OpenScene(StageC65Setup.Path);
            house=scene.GetRootGameObjects().Single(o=>o.name=="Maison").GetComponent<CityBlock>();
        }
        [TearDown] public void Close()=>EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);

        [Test] public void NestedPrefabExpandsWithoutObjectClones()
        {
            var bar=Node("Bar");
            var rail=Node("Railing");
            Assert.IsTrue(PrefabUtility.IsPartOfPrefabInstance(rail));
            var data=Capture();
            Assert.AreEqual(4,data.instances[Node("Storey")].Count);
            Assert.AreEqual(16,data.instances[rail].Count);
            Assert.AreEqual(16,data.windows.Count(w=>w.level>0));
            Assert.AreEqual(16*13,data.instances[bar].Count);
            Assert.AreEqual(16*13,data.instances[Node("Collar")].Count);
            Assert.AreEqual(16*(8+26),data.parts.Count);
            var original=house.generated.Surface.vertices;
            int objects=house.GetComponentsInChildren<Transform>().Length;
            Apply();
            CollectionAssert.AreEqual(original,house.generated.Surface.vertices);
            Assert.AreEqual(objects,house.GetComponentsInChildren<Transform>().Length);
            Assert.AreEqual(1,house.GetComponentsInChildren<BlockShell>().Length);
            Assert.AreEqual(1,house.GetComponentsInChildren<Transform>().Count(t=>t.name=="Bar"));
        }

        [Test] public void ResizeBothAxesAndUndo()
        {
            var bar=Node("Bar");
            var plan=house.design;
            plan.width=11;
            plan.extraFloors=2;
            CityBuilder.Apply(house,plan,CityBuilder.Street(house));
            var data=Capture();
            Assert.AreEqual(12*15,data.instances[bar].Count);
            var row=data.instances[bar];
            Assert.AreEqual(.135f,row[1].center.x-row[0].center.x,.0001f);
            Assert.AreEqual(1.9825f,data.instances[Node("Window")][0].size.x,.0001f);
            Undo.PerformUndo();
            Assert.AreEqual(5,house.design.Levels);
            Assert.AreEqual(16*13,Capture().instances[bar].Count);
            Undo.PerformRedo();
            Assert.AreEqual(12*15,Capture().instances[bar].Count);
        }

        [Test] public void ExclusionAndDisableAreScoped()
        {
            var field=Node("Balusters");
            var cut=field.gameObject.AddComponent<ExcludeModifier>();
            cut.size=new Vector3(.045f,1,.3f);
            var data=Capture();
            Assert.AreEqual(16*12,data.instances[Node("Bar")].Count);
            Assert.AreEqual(16*12,data.instances[Node("Collar")].Count);
            Assert.IsEmpty(data.exclusions);
            field.enabled=false;
            Assert.AreEqual(16*8,Capture().parts.Count);
            field.enabled=true;
            cut.enabled=false;
            Assert.AreEqual(16*13,Capture().instances[Node("Bar")].Count);
        }

        [Test] public void GroundMaskRepeatsAtEachBarBase()
        {
            var layer=Node("Bar").gameObject.AddComponent<VertexColorModifier>();
            layer.mask=new VertexMask{channel=MaskChannel.R,width=.05f,strength=.9f};
            Apply();
            var mesh=house.generated.Surface;
            var vertices=mesh.vertices;
            var colors=mesh.colors;
            var bar=Capture().instances[Node("Bar")].Last();
            Assert.IsTrue(Enumerable.Range(0,vertices.Length).Any(i=>
                Vector3.Distance(vertices[i],bar.min)<.0001f && colors[i].r>.89f));
        }

        [Test] public void ChildOrderReverseAndDepth()
        {
            var group=Node("Storey").GetComponent<BlockLayoutGroup>();
            group.axis=LayoutAxis.Z;
            group.mode=Distribution.Children;
            group.padding=.2f;
            group.gap=.1f;
            var slot=new Bounds(Vector3.zero,new Vector3(2,3,4));
            var cells=group.Slots(slot,2).ToArray();
            Assert.AreEqual(1.75f,cells[0].size.z,.0001f);
            group.reverse=true;
            CollectionAssert.AreEqual(cells.Reverse().ToArray(),group.Slots(slot,2).ToArray());
        }

        [Test] public void BuildingStudioCreatesNestedFacade()
        {
            var b=BuildingStudio.Create(BuildingPreset.Maison,new Vector3(48,0,0),true);
            var data=ShellSettings.Capture(b,b.design);
            Assert.AreEqual(16,data.windows.Count(w=>w.level>0));
            Assert.AreEqual(544,b.generated.settings.parts.Count);
            Assert.IsEmpty(b.generated.settings.instances);
            Assert.IsTrue(PrefabUtility.IsPartOfPrefabInstance(b.transform.Find("Wall_Front/Upper Wall/Storey/Window/Railing")));
        }

        [Test] public void InvalidPitchCannotReplaceAcceptedMesh()
        {
            var before=house.generated;
            Node("Balusters").GetComponent<BlockLayoutGroup>().pitch=0;
            Assert.Throws<ArgumentException>(Apply);
            Assert.AreSame(before,house.generated);
        }

        [Test] public void ExistingFacadeUsesSharedTemplate()
        {
            house=GameObject.Find("CornerHouse").GetComponent<CityBlock>();
            var data=Capture();
            var windows=data.windows.Count(w=>w.level>0);
            Assert.Greater(windows,0);
            Assert.AreEqual(windows*6,data.instances[Node("Bar")].Count);
            Assert.IsTrue(data.windows.All(w=>(w.detail&WindowDetail.Rail)==0));
            var original=house.generated.Surface.vertices;
            Apply();
            CollectionAssert.AreEqual(original,house.generated.Surface.vertices);
        }
    }
}
