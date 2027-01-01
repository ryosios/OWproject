using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityCity.Roads;
using Object=UnityEngine.Object;

namespace UnityCity
{
    public class StageE4Tests
    {
        [Test] public void MissingCatalogReferences()
        {
            var catalog=AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(StageE4Setup.Folder+"/Catalog.asset");
            var rows=new[]{new Placement{assetId="Chair_A",materialId="Oak"}};
            Assert.IsTrue(catalog.CanEdit(rows,out _));
            rows[0].materialId="MissingFinish";
            Assert.IsFalse(catalog.CanEdit(rows,out var issue));
            StringAssert.Contains("MissingFinish",issue);
            rows[0].assetId="MissingChair";
            Assert.IsFalse(catalog.CanEdit(rows,out issue));
            StringAssert.Contains("MissingChair",issue);
        }

        [Test] public void CatalogPathAndBounds()
        {
            var net=new GameObject("Road").AddComponent<RoadNetwork>();
            try
            {
                var r=new Route{knots=new(){Vector3.zero,Vector3.forward*12}};
                net.plan.roads.Add(r);
                var group=RoadHierarchy.Create(net,r).Bands()[2].gameObject.AddComponent<PathLayoutGroup>();
                group.catalog=AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(StageE4Setup.Folder+"/Catalog.asset");
                group.assetId="Chair_A";
                group.clearance=Vector3.zero;
                var planner=RoadSectionLayoutGroup.Prepare(net,net.plan);
                planner.Build();
                Assert.AreEqual(3,planner.placements.Count);
                Assert.AreEqual(group.catalog.ItemFor("Chair_A").prefab,planner.placements[0].prefab);
                Assert.AreEqual(new Vector3(.5f,.8f,.5f),group.Clearance);
                group.assetId="Clock_A";
                Assert.Throws<System.ArgumentException>(()=>planner.Build());
            }
            finally { Object.DestroyImmediate(net.gameObject); }
        }

        [UnityTest] public IEnumerator SharedFurniture()
        {
            yield return new EnterPlayMode();
            EditorSceneManager.LoadSceneInPlayMode(StageE4Setup.Scene,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var street=Object.FindFirstObjectByType<StageDStreet>();
            street.player.enabled=false;
            var tour=street.player.tour;
            Assert.AreEqual(9,tour.rooms.Length);
            Assert.AreEqual(6,tour.Created);
            Assert.AreEqual(0,tour.active.Count);
            tour.Prewarm();
            Assert.AreEqual(6,tour.Created);
            var room=tour.rooms[0];
            var chairs=room.GetComponent<CityBlock>().generated.transform.Cast<Transform>()
                .Where(t=>t.name=="Chair_A").ToArray();
            Assert.AreEqual(2,chairs.Length);
            void Enter(int n)
            {
                tour.Visit(tour.rooms[n]);tour.Tick(1);
                Physics.SyncTransforms();
            }
            void Exit() {tour.Visit(null);tour.Tick(1);}
            Enter(0);
            var desk=tour.active["desk"];
            var chair=tour.active["chair1"];
            Assert.AreEqual(new Vector3(-4,0,2),chair.localPosition);
            Assert.AreEqual(Vector3.one,chair.localScale);
            Assert.AreEqual(new Vector3(0,.4f,0),chair.GetComponent<BoxCollider>().center);
            Assert.AreEqual(1,chair.GetComponentsInChildren<Collider>().Count(c=>c.enabled));
            Assert.AreEqual(8,chair.GetComponentsInChildren<Renderer>().Length);
            Assert.IsTrue(tour.Interact("crate",new Vector3(-3,0,-2.7f)));
            Assert.IsTrue(tour.Interact("token",new Vector3(-3,0,-.5f)));
            Exit();
            Assert.IsFalse(chair.gameObject.activeSelf);
            Assert.IsTrue(chairs.All(t=>t.gameObject.activeInHierarchy));
            Enter(1);
            Assert.AreEqual(6,tour.active.Count);
            Assert.Contains(desk,tour.active.Values.ToList());
            Assert.Contains(chair,tour.active.Values.ToList());
            Assert.AreEqual(6,tour.Created);
            Exit();
            Enter(0);
            Assert.AreEqual(4,tour.active.Count);
            Assert.AreEqual(6,tour.Created);
            Exit();
            var alt=Object.Instantiate(room.catalog);
            int i=System.Array.FindIndex(alt.items,x=>x.id=="Chair_A");
            alt.items[i].useFinish=true;
            tour.rooms[2].catalog=alt;
            Enter(2);
            Assert.IsTrue(tour.active["chair1"].GetComponentsInChildren<Renderer>().All(r=>r.sharedMaterial.name=="Teal"));
            Exit();
            Enter(0);
            Assert.IsTrue(tour.active["chair1"].GetComponentsInChildren<Renderer>().Any(r=>r.sharedMaterial.name=="Oak"));
            Exit();
            alt.items[i].prefab=alt.ItemFor("Desk_A").prefab;
            Enter(2);
            Assert.AreEqual(8,tour.Created);
            Assert.IsFalse(tour.active.Values.Contains(chair));
            Exit();
            Object.Destroy(alt);
            yield return new ExitPlayMode();
        }
    }
}
