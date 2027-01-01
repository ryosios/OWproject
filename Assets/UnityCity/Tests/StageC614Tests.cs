using System;
using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace UnityCity
{
    public class StageC614Tests
    {
        static CityBlock[] Open(string path)=>EditorSceneManager.OpenScene(path).GetRootGameObjects()
            .SelectMany(g=>g.GetComponentsInChildren<CityBlock>()).OrderBy(b=>b.name).ToArray();

        [TearDown] public void Close()=>EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);

        static List<Vector4> Tint(Mesh m)
        {
            var data=new List<Vector4>();
            m.GetUVs(3,data);
            return data;
        }
        static IEnumerable<Mesh> Meshes(CityBlock b)
        {
            yield return b.generated.Surface;
            yield return b.generated.GetComponent<MeshCollider>().sharedMesh;
            yield return b.hinge.GetComponentInChildren<GeneratedLeaf>().GetComponent<MeshFilter>().sharedMesh;
        }

        [Test] public void SharedPartsPreserveAllThreeBuildings()
        {
            var expected=Open(StageC613Setup.Path).SelectMany(Meshes).Select(m=>
                (m.vertices,m.triangles,m.colors,m.uv,tint:Tint(m))).ToArray();
            var houses=Open(StageC614Setup.Path);
            Assert.AreEqual(3,houses.Length);
            foreach(var b in houses)
            {
                CityBuilder.Apply(b,b.design,houses);
                foreach(var anchor in b.GetComponentsInChildren<FacadeAnchor>().Where(a=>a.slot!=FacadeSlot.WindowDetails))
                    Assert.IsTrue(PrefabUtility.IsAnyPrefabInstanceRoot(anchor.gameObject),anchor.name);
            }
            var actual=houses.SelectMany(Meshes).ToArray();
            Assert.AreEqual(9,actual.Length);
            for(int i=0;i<actual.Length;i++)
            {
                var m=actual[i]; var e=expected[i];
                Assert.IsTrue(e.vertices.SequenceEqual(m.vertices),"vertices "+i);
                Assert.IsTrue(e.triangles.SequenceEqual(m.triangles),"triangles "+i);
                Assert.IsTrue(e.colors.SequenceEqual(m.colors),"colors "+i);
                Assert.IsTrue(e.uv.SequenceEqual(m.uv),"UV "+i);
                Assert.IsTrue(e.tint.SequenceEqual(Tint(m)),"tint "+i);
            }
        }

        [Test] public void InsertRejectDuplicateAndUndo()
        {
            var b=Open(StageC614Setup.Path).Single(x=>x.name=="Maison");
            var parent=b.GetComponentInChildren<BooleanModifier>().transform;
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(StageC614Setup.Library+"/Flower Box.prefab");
            int count=parent.childCount;
            int previous=b.generated.GetInstanceID();
            var added=PartBrowser.Attach(asset,parent);
            Assert.IsTrue(PrefabUtility.IsAnyPrefabInstanceRoot(added));
            Assert.AreEqual(count+1,parent.childCount);
            Assert.Throws<ArgumentException>(()=>PartBrowser.Attach(asset,parent));
            Undo.PerformUndo();
            Assert.AreEqual(count,parent.childCount);
            Assert.IsTrue(b.generated);
            Assert.AreEqual(previous,b.generated.GetInstanceID());
            Undo.PerformRedo();
            Assert.AreEqual(count+1,parent.childCount);
            Assert.IsTrue(b.generated);
        }
    }
}
