using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityCity.Roads;
using Object=UnityEngine.Object;

namespace UnityCity
{
    public class TransportTests
    {
        const string Folder="Assets/UnityCity/StageC3/";
        static Route Line(float x,float z,float a,float b) => new Route{knots=new(){new(x,0,z),new(a,0,b)}};
        [Test]
        public void CrossTeeFourEndsAndOverpass()
        {
            var plan=new RoadPlan();
            plan.roads.Add(Line(-20,0,20,0));plan.roads.Add(Line(0,-20,0,20));
            var bridge=Line(-12,-12,12,12);bridge.elevation=Elevation.Elevated;bridge.offset=3;
            plan.roads.Add(bridge);
            var p=new RoadPlanner(plan,null);
            Assert.AreEqual(1,p.candidates.Count);
            var node=p.candidates.Single();
            Assert.AreEqual(4,node.arms.Count);
            p.Approve(node,Decision.Connect);p.Build();
            Assert.AreEqual(4,p.outputs.Single(o=>o.name.StartsWith("Junction")).links.Length);
            Assert.AreEqual(0,p.tracks.Last().cuts.Count);
            foreach(var t in p.tracks.Take(2)) Assert.AreEqual(2,t.cuts.Count);
            foreach(var mode in new[]{Decision.Overpass,Decision.Ignore})
            {
                p.Approve(node,mode);p.Build();
                Assert.IsFalse(p.tracks.Any(t=>t.cuts.Count>0));
                Assert.IsTrue(p.warnings.Any(x=>x.Contains("重複")));
            }
            plan.roads.Clear();plan.choices.Clear();
            plan.roads.AddRange(new[]{Line(-20,0,0,0),Line(0,0,20,0),Line(0,0,0,20),Line(0,-20,0,0)});
            var end=new RoadPlanner(plan,null);
            Assert.AreEqual(4,end.candidates.Single().arms.Count);
            plan.roads.Clear();
            plan.roads.AddRange(new[]{Line(-20,0,20,0),Line(0,-20,0,-1)});
            Assert.AreEqual(3,new RoadPlanner(plan,null).candidates.Single().arms.Count);
            plan.roads[1]=Line(-20,3,20,3);
            Assert.IsEmpty(new RoadPlanner(plan,null).candidates);
        }

        [Test]
        public void ClearanceReversalAndRejection()
        {
            var plan=StageC3Setup.Demo();
            var p=new RoadPlanner(plan,null);
            Assert.AreEqual(3,p.candidates.Count);
            foreach(var n in p.candidates)p.Approve(n,Decision.Connect);
            p.Build();
            Assert.AreEqual(2.6f,p.heights.Single().clearance,.001f);
            Assert.AreEqual(3,p.outputs.Count(o=>o.name.StartsWith("Junction")));
            plan.roads[0].offset=.5f;
            var bad=new RoadPlanner(plan,null);
            Assert.Throws<ArgumentException>(()=>bad.Build());
            Assert.AreEqual(2.1f,bad.heights.Single().clearance,.001f);
            var r=plan.roads.Last();r.style.left=2;r.style.right=1;
            var first=r.knots.First();r.Reverse();
            Assert.AreEqual(first,r.knots.Last());
            Assert.AreEqual(2,r.style.right);
        }

        [Test]
        public void ReleaseAndUndo()
        {
            var ground=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var net=new GameObject("Test street").AddComponent<RoadNetwork>();
            var house=new GameObject("Fixed house").AddComponent<CityBlock>();
            house.buildingId="Fixed";
            var stored=JsonUtility.ToJson(house);
            try
            {
                ground.transform.position=Vector3.down*.525f;
                ground.transform.localScale=new Vector3(150,1,150);
                net.support=ground.GetComponent<Collider>();
                net.material=AssetDatabase.LoadAssetAtPath<Material>("Assets/UnityCity/StageC2/Block.mat");
                var plan=StageC3Setup.Demo();
                var p=new RoadPlanner(plan,null);
                foreach(var n in p.candidates)p.Approve(n,Decision.Connect);
                RoadBuilder.Apply(net,plan);
                var backup=JsonUtility.ToJson(net.plan);
                plan.bridges[0].left=false;
                plan.choices[0].decision=Decision.Ignore;
                RoadBuilder.Apply(net,plan);
                Assert.AreEqual(1,net.generated.Find("Bridge").GetComponent<RoadSurface>().links.Length);
                Assert.AreEqual(2,net.generated.GetComponentsInChildren<RoadSurface>().Count(s=>s.name.StartsWith("Junction")));
                Undo.IncrementCurrentGroup();Undo.PerformUndo();
                Assert.AreEqual(backup,JsonUtility.ToJson(net.plan));
                Assert.IsTrue(net.generated.Find("Left stairs").GetComponent<MeshCollider>().sharedMesh);
                Undo.PerformRedo();
                Assert.IsFalse(net.generated.Find("Left stairs"));
                Assert.AreEqual(stored,JsonUtility.ToJson(house));
                Assert.AreEqual(Vector3.zero,house.transform.position);
                var current=net.generated;
                plan.bridges[0].left=true;
                plan.bridges[0].distance=53;
                Assert.Throws<ArgumentException>(()=>RoadBuilder.Apply(net,plan));
                Assert.AreSame(current,net.generated);
            }
            finally { Object.DestroyImmediate(net.gameObject); Object.DestroyImmediate(ground); Object.DestroyImmediate(house.gameObject); }
        }

        static void Walk(WalkPlayer player,Vector3 target)
        {
            for(int i=0;i<600;i++)
            {
                var v=RoadPlanner.Flat(target-player.transform.position);
                if(v.magnitude<.04f)break;
                player.Step(v.normalized,1f/60);
            }
            for(int i=0;i<35;i++)player.Step(Vector3.zero,1f/60);
            Assert.Less(Vector3.Distance(target,player.transform.position),.12f,$"Goal {target:F2}, actual {player.transform.position:F2}");
        }

        [UnityTest]
        public IEnumerator WalkStreet()
        {
            yield return new EnterPlayMode();
            EditorSceneManager.LoadSceneInPlayMode(Folder+"StageC3.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var player=Object.FindFirstObjectByType<WalkPlayer>();
            player.enabled=false;
            var network=Object.FindFirstObjectByType<RoadNetwork>();
            Assert.AreEqual(3,network.generated.GetComponentsInChildren<RoadSurface>().Count(x=>x.name.StartsWith("Junction")));
            foreach(var surface in network.generated.GetComponentsInChildren<RoadSurface>().Where(s=>s.name.StartsWith("Junction")))
                foreach(var v in surface.data.positions)
                {
                    Assert.IsTrue(network.support.Raycast(new Ray(v+Vector3.up*5,Vector3.down),out var hit,10));
                    Assert.Greater(v.y-hit.point.y,.015f);
                }
            Walk(player,new Vector3(14,0,-10));
            Walk(player,new Vector3(0,0,-10));
            Walk(player,new Vector3(0,0,-5.7f));
            Walk(player,new Vector3(8,3,-5.7f));
            Walk(player,new Vector3(8,3,-14.3f));
            Walk(player,new Vector3(0,0,-14.3f));
            Walk(player,new Vector3(8,3,-14.3f));
            Walk(player,new Vector3(8,3,-5.7f));
            Walk(player,new Vector3(0,0,-5.7f));
            Walk(player,new Vector3(0,0,-10));
            Walk(player,new Vector3(-20,0,-10));
            Walk(player,new Vector3(-40,0,-10));
            Walk(player,new Vector3(-33,0,-10));
            Walk(player,new Vector3(-33,0,-17));
            Walk(player,new Vector3(-33,0,-10));
            Walk(player,new Vector3(-8,0,-10));
            Walk(player,new Vector3(17,0,-10));
            Walk(player,new Vector3(34,0,-10));
            Walk(player,new Vector3(26,0,-10));
            Walk(player,new Vector3(26,0,-2));
            Walk(player,new Vector3(26,.6f,-29));
            Walk(player,new Vector3(16,.87f,-34));
            yield return new ExitPlayMode();
        }
    }
}
