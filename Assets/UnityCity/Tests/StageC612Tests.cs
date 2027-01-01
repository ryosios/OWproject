using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace UnityCity
{
    public class StageC612Tests
    {
        [Test] public void PartsFollowEntryAndReplaceLegacy()
        {
            var scene=EditorSceneManager.OpenScene(StageC612Setup.Path);
            try
            {
                var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CityBlock>()).ToArray();
                Assert.AreEqual(3,all.Length);
                foreach(var b in all)
                {
                    var s=b.generated.settings;
                    Assert.IsTrue(s.customPillar && s.customEntrance && s.customLeaf);
                    Assert.IsTrue(s.windows.Any(w=>w.customDetails));
                    Assert.IsTrue(s.windows.Where(w=>w.detail!=0).All(w=>w.customDetails));
                    Assert.IsNotNull(b.hinge.GetComponentInChildren<GeneratedLeaf>().GetComponent<MeshFilter>().sharedMesh);
                    Assert.IsFalse(b.hinge.GetChild(0).GetComponent<Renderer>().enabled);
                    Assert.IsTrue(b.hinge.GetChild(0).GetComponent<Collider>().enabled);
                }
                var house=all.Single(b=>b.name=="Maison");
                var count=house.GetComponentsInChildren<FacadeAnchor>().Length;
                FacadeParts.Add(house);
                Assert.AreEqual(count,house.GetComponentsInChildren<FacadeAnchor>().Length);
                var plan=house.design;
                plan.hingeRight=true;
                plan.entry+=.025f;
                CityBuilder.Apply(house,plan,all);
                var settings=ShellSettings.Capture(house,house.design,false);
                var handle=house.GetComponentsInChildren<BlockTransform>().Single(t=>t.name=="Handle");
                Assert.Less(settings.instances[handle].Single().center.x,plan.entry);
                var shaft=house.GetComponentsInChildren<BlockTransform>().Single(t=>t.name=="Shaft" && t.transform.parent.parent.name=="Entrance");
                var posts=settings.instances[shaft];
                Assert.AreEqual(2,posts.Count);
                Assert.AreEqual(plan.entry,posts.Average(b=>b.center.x),.0001f);
                Assert.AreEqual(plan.Storey(0)-.8f,posts[0].size.y,.001f);
                var canvas=house.GetComponentsInChildren<BlockTransform>().First(t=>t.name=="Canvas");
                Assert.Greater(settings.instances[canvas].Count,0);
                house.GetComponentsInChildren<FacadeAnchor>().Single(a=>a.slot==FacadeSlot.DoorLeaf).enabled=false;
                CityBuilder.Apply(house,plan,all);
                Assert.IsTrue(house.hinge.GetChild(0).GetComponent<Renderer>().enabled);
                Assert.IsNull(house.hinge.GetComponentInChildren<GeneratedLeaf>());
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); }
        }

        [UnityTest] public IEnumerator WalkThroughMaison()
        {
            yield return new EnterPlayMode();
            EditorSceneManager.LoadSceneInPlayMode(StageC612Setup.Path,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var player=Object.FindFirstObjectByType<WalkPlayer>();
            player.enabled=false;
            var house=Object.FindObjectsByType<CityBlock>(FindObjectsSortMode.None).Single(b=>b.name=="Maison");
            var motor=player.GetComponent<CharacterController>();
            motor.enabled=false;
            player.transform.position=house.transform.TransformPoint(house.design.entry,.04f,house.design.Front-2.5f);
            motor.enabled=true;
            var leaf=house.hinge.GetComponentInChildren<GeneratedLeaf>();
            var initial=leaf.transform.rotation;
            for(int i=0;i<88;i++) player.Step(house.transform.forward,1f/60);
            Assert.Greater(house.transform.InverseTransformPoint(player.transform.position).z,house.design.Front+.5f);
            Assert.Greater(Quaternion.Angle(initial,leaf.transform.rotation),90);
            for(int i=0;i<102;i++) player.Step(-house.transform.forward,1f/60);
            Assert.Less(house.transform.InverseTransformPoint(player.transform.position).z,house.design.Front-1);
            yield return new ExitPlayMode();
        }
    }
}
