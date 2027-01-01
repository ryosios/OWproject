using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityCity
{
    public class BuildingStudioTests
    {
        Scene scene;
        [SetUp] public void Setup()
        {
            scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        }
        [TearDown] public void Cleanup()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        }

        [TestCase(BuildingPreset.GardenHouse,6)]
        [TestCase(BuildingPreset.Cafe,4)]
        [TestCase(BuildingPreset.Terrace,5)]
        public void CreateFromToolAndRebuild(BuildingPreset preset,int count)
        {
            var block=BuildingStudio.Create(preset,Vector3.zero);
            var shell=block.generated;
            Assert.AreEqual(count,shell.settings.windows.Count);
            Assert.IsNotNull(shell.GetComponent<MeshCollider>().sharedMesh);
            var vertices=shell.Surface.vertices;
            Assert.AreEqual(vertices.Length,shell.Surface.uv2.Length);
            var row=block.GetComponentInChildren<FacadeLayoutGroup>();
            var id=block.buildingId;
            CityBuilder.Apply(block,block.design,CityBuilder.Street(block));
            CollectionAssert.AreEqual(vertices,block.generated.Surface.vertices);
            Assert.AreSame(row,block.GetComponentInChildren<FacadeLayoutGroup>());
            Assert.AreEqual(id,block.buildingId);
            Assert.AreEqual(1,block.GetComponentsInChildren<BlockShell>().Length);
        }

        [Test] public void WidthRepeatUndoAndConflict()
        {
            var b=BuildingStudio.Create(BuildingPreset.GardenHouse,Vector3.zero);
            var p=b.design;
            p.width=13;
            var preview=LayoutPreview.Check(b,p);
            Assert.AreEqual(5,preview.windows.Count(w=>w.level==1));
            Assert.AreEqual(4,b.generated.settings.windows.Count(w=>w.level==1));
            CityBuilder.Apply(b,p,new[]{b});
            Assert.AreEqual(5,b.generated.settings.windows.Count(w=>w.level==1));
            Undo.PerformUndo();
            Assert.AreEqual(10,b.design.width);
            Assert.AreEqual(4,b.generated.settings.windows.Count(w=>w.level==1));
            Undo.PerformRedo();
            Assert.AreEqual(13,b.design.width);
            var before=b.generated;
            b.GetComponentInChildren<OpeningModifier>().width=6;
            Assert.Throws<ArgumentException>(()=>CityBuilder.Apply(b,p,new[]{b}));
            Assert.AreSame(before,b.generated);
        }

        [Test] public void AllFloorsAndFixedSlots()
        {
            var b=BuildingStudio.Create(BuildingPreset.Terrace,Vector3.zero);
            var rows=b.GetComponentsInChildren<FacadeLayoutGroup>();
            rows[1].enabled=false;
            rows[0].floors=FloorScope.All;
            rows[0].mode=RowMode.Horizontal;
            rows[0].count=3;
            CityBuilder.Apply(b,b.design,new[]{b});
            var windows=b.generated.settings.windows;
            Assert.AreEqual(3,windows.Count(w=>w.level==1));
            Assert.IsTrue(windows.Where(w=>w.level==1).All(w=>w.B<b.design.width/2-b.design.setback));
            Assert.IsTrue(windows.Where(w=>w.level==0).All(w=>Mathf.Abs(w.x-b.design.entry)>1));
        }

        [Test] public void SavedStreetHasThreeIndependentEditableBuildings()
        {
            scene=EditorSceneManager.OpenScene(StageC5Setup.Path);
            var blocks=scene.GetRootGameObjects().SelectMany(go=>go.GetComponentsInChildren<CityBlock>()).ToArray();
            Assert.AreEqual(3,blocks.Length);
            Assert.AreEqual(3,blocks.Select(b=>b.buildingId).Distinct().Count());
            Assert.AreEqual(3,blocks.Select(b=>b.generated.Surface.vertexCount).Distinct().Count());
            foreach(var b in blocks)
            {
                Assert.AreSame(b.hinge,b.GetComponent<InteriorRoom>().door);
                var original=b.generated.Surface.vertices;
                CityBuilder.Apply(b,b.design,blocks);
                CollectionAssert.AreEqual(original,b.generated.Surface.vertices);
            }
        }

        [Test] public void RepeatShrinksForShuttersWithoutChangingPrototype()
        {
            var b=BuildingStudio.Create(BuildingPreset.GardenHouse,Vector3.zero);
            var p=b.design;
            p.width=12.15f;
            var row=b.GetComponentsInChildren<FacadeLayoutGroup>().Single(r=>r.floors==FloorScope.Upper);
            row.GetComponentInChildren<OpeningModifier>().width=1.35f;
            var windows=LayoutPreview.Check(b,p).windows.Where(w=>w.level==1).OrderBy(w=>w.x).ToArray();
            Assert.AreEqual(4,windows.Length);
            for(int i=1;i<windows.Length;i++)
                Assert.GreaterOrEqual(windows[i].A-windows[i-1].B,.86f);
            Assert.AreEqual(1.35f,row.GetComponentInChildren<OpeningModifier>().width);
        }

        [Test] public void FailedCreationKeepsOriginal()
        {
            var first=BuildingStudio.Create(BuildingPreset.Cafe,Vector3.zero);
            Assert.Throws<ArgumentException>(()=>BuildingStudio.Create(BuildingPreset.GardenHouse,Vector3.zero));
            Assert.IsTrue(first.generated);
            Assert.AreEqual(1,scene.GetRootGameObjects().Length);
        }
    }
}
