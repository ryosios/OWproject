using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UnityCity
{
    public class WalkTests
    {
        static void Walk(WalkPlayer player,Vector3 destination,float y=0)
        {
            for(int i=0;i<500;i++)
            {
                var delta=destination-player.transform.position;
                delta.y=0;
                if (delta.magnitude<.04f) break;
                player.Step(delta.normalized,1f/60);
            }
            for(int i=0;i<35;i++) player.Step(Vector3.zero,1f/60);
            destination.y=y;
            Assert.Less(Vector3.Distance(player.transform.position,destination),.1f,
                $"Goal {destination:F3}, reached {player.transform.position:F3}");
        }

        static void Route(WalkPlayer player,InteriorRoom room,bool consumed)
        {
            var tour=player.tour;
            Vector3 Point(float x,float z) => room.transform.TransformPoint(new Vector3(x,0,z));
            Walk(player,Point(0,-8));
            Assert.IsNull(tour.Current);
            Walk(player,Point(0,1.9f));
            Assert.AreSame(room,tour.Current);
            Assert.IsTrue(room.GetComponentInChildren<Light>().enabled);
            Assert.AreEqual(1,tour.OpenAmount);
            Assert.AreEqual(!consumed,tour.active.ContainsKey("crate01"));
            Assert.AreEqual(!consumed,tour.active.ContainsKey("token01"));
            Assert.IsFalse(tour.Interact("desk01",player.transform.position));
            Walk(player,Point(0,-2.4f));
            Walk(player,Point(2.8f,-2.4f));
            Walk(player,Point(2.8f,2),1.7f);
            Walk(player,Point(2.8f,-2.4f));
            Walk(player,Point(-3,-2.4f));
            if (!consumed)
            {
                var crate=tour.active["crate01"];
                Assert.IsTrue(crate.GetComponent<Collider>().enabled);
                Assert.IsTrue(tour.Interact("crate01",player.transform.position));
                Assert.IsFalse(crate.gameObject.activeSelf);
                Assert.IsFalse(crate.GetComponent<Collider>().enabled);
                Assert.IsFalse(tour.Interact("crate01",player.transform.position));
            }
            Walk(player,Point(-3,.7f));
            if (!consumed)
            {
                var token=tour.active["token01"];
                Assert.IsFalse(token.GetComponent<Collider>().enabled);
                Assert.IsTrue(tour.Interact("token01",player.transform.position));
                Assert.IsFalse(token.gameObject.activeSelf);
                Assert.IsFalse(tour.Interact("token01",player.transform.position));
            }
            Walk(player,Point(-3,-2.4f));
            Walk(player,Point(0,-2.4f));
            Walk(player,Point(0,-8));
            Assert.IsNull(tour.Current);
            Assert.AreEqual(0,tour.active.Count);
            Assert.IsFalse(room.GetComponentInChildren<Light>().enabled);
        }

        [UnityTest]
        public IEnumerator WalkAndRevisit()
        {
            yield return new EnterPlayMode();
            EditorSceneManager.LoadSceneInPlayMode("Assets/UnityCity/StageB/StageB.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var player=Object.FindFirstObjectByType<WalkPlayer>();
            player.enabled=false;
            Assert.AreEqual(2,player.GetComponent<CharacterController>().height);
            var tour=player.tour;
            var house=tour.rooms[0];
            var shop=tour.rooms[1];
            Route(player,house,false);
            Assert.AreEqual(1,tour.Collected);
            Route(player,house,true);
            Assert.AreEqual(1,tour.Collected);
            Route(player,shop,false);
            Assert.AreEqual(2,tour.Collected);
            Route(player,shop,true);
            Assert.AreEqual(2,tour.Collected);
            Assert.AreEqual(6,tour.Created);
            Assert.AreEqual(6,house.layout.rows.Count);
            Assert.AreEqual(6,shop.layout.rows.Count);
            // A 90-degree bend with 0.9 m clearance on both legs.
            var origin=player.transform.position;
            void Wall(float x,float z,float width,float depth)
            {
                var wall=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                wall.position=origin+new Vector3(x,1,z);
                wall.localScale=new Vector3(width,2.4f,depth);
            }
            Wall(-.55f,-1,.2f,3.3f);
            Wall(1,-2.55f,3.3f,.2f);
            Wall(.55f,-.45f,.2f,2.2f);
            Wall(1.55f,-1.45f,2.2f,.2f);
            Walk(player,origin+Vector3.back*2);
            Walk(player,origin+new Vector3(2,0,-2));
            Walk(player,origin+Vector3.back*2);
            Walk(player,origin);
            yield return new ExitPlayMode();
        }
    }
}
