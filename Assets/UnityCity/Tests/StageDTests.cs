using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace UnityCity
{
    public class StageDTests
    {
        [TestCase(0,1)]
        [TestCase(1,9)]
        [TestCase(2,25)]
        [TestCase(3,49)]
        public void Grid(int radius,int expected)
        {
            var sites=StageDStreet.Sites(radius).ToArray();
            Assert.AreEqual(expected,sites.Distinct().Count());
            Assert.AreEqual(Vector3.zero,sites[0]);
            if(radius>0) CollectionAssert.AreEqual(StageDStreet.Sites(radius-1).ToArray(),
                sites.Take((2*radius-1)*(2*radius-1)).ToArray());
        }
        [UnityTest] public IEnumerator IndependentRooms()
        {
            yield return new EnterPlayMode();
            EditorSceneManager.LoadSceneInPlayMode(StageDSetup.Path,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var street=Object.FindFirstObjectByType<StageDStreet>();
            street.player.enabled=false;
            var tour=street.player.tour;
            Assert.AreEqual(25,tour.rooms.Length);
            Assert.AreEqual(25,tour.rooms.Select(r=>r.buildingId).Distinct().Count());
            Assert.IsTrue(tour.rooms.All(r=>r.layout.buildingId==r.buildingId && r.door==r.GetComponent<CityBlock>().hinge));
            tour.Visit(tour.rooms[0]); tour.Tick(1);
            Physics.SyncTransforms();
            Assert.AreEqual(6,tour.active.Count);
            Assert.IsTrue(tour.Interact("crate",new Vector3(-3,0,-2.7f)));
            Assert.IsTrue(tour.Interact("token",new Vector3(-3,0,-.5f)));
            tour.Visit(null); tour.Tick(1);
            Assert.AreEqual(0,tour.active.Count);
            tour.Visit(tour.rooms[1]); tour.Tick(1);
            Assert.AreEqual(6,tour.active.Count);
            Assert.AreEqual(6,tour.Created);
            tour.Visit(null); tour.Tick(1);
            tour.Visit(tour.rooms[0]); tour.Tick(1);
            Assert.AreEqual(4,tour.active.Count);
            yield return new ExitPlayMode();
        }
        [Test] public void DistantShellKeepsRoofAndBounds()
        {
            var scene=EditorSceneManager.OpenScene(StageDSetup.Path);
            Mesh mesh=null;
            try
            {
                var street=scene.GetRootGameObjects().Select(g=>g.GetComponent<StageDStreet>()).Single(s=>s);
                var shell=street.seed.generated;
                mesh=new ShellGeometry(shell.plan,shell.contacts,shell.settings).Distant();
                Assert.AreEqual(shell.Surface.bounds.max.y,mesh.bounds.max.y,.001f);
                Assert.Less(mesh.GetIndexCount(0)*50,shell.Surface.GetIndexCount(0));
                Assert.AreEqual(53,shell.settings.windows.Count);
            }
            finally
            {
                if(mesh) Object.DestroyImmediate(mesh);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            }
        }
    }
}
