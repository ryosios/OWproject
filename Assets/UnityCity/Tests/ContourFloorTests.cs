using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace UnityCity
{
    public class ContourFloorTests
    {
        const string Path="Assets/UnityCity/StageC68/StageC68.unity";
        [Test] public void ScheduleAndShape()
        {
            var scene=EditorSceneManager.OpenScene(Path);
            var all=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<CityBlock>()).ToArray();
            var b=all.Single(o=>o.name=="Maison");
            Assert.AreEqual(17,b.generated.plan.Height);
            Assert.GreaterOrEqual(2*b.design.StairHalfRun/b.design.Steps(0),.28f);
            Assert.LessOrEqual(b.design.Storey(0)/b.design.Steps(0),.18f);
            var g=b.GetComponentInChildren<FloorLayoutGroup>();
            g.totalHeight=20;
            var p=FloorLayoutGroup.Resolve(b,b.design);
            CollectionAssert.AreEqual(new float[]{4.5f,4,4,4,3.5f},p.heights);
            CityBuilder.Apply(b,p,all);
            var s=ShellSettings.Capture(b,p,false);
            Assert.AreEqual(16,s.windows.Count(w=>w.arch && w.customFrame));
            Assert.AreEqual(16,s.contours.Count(c=>c.inner.Length==15 && c.outer==null));
            Assert.IsTrue(s.contours.Any(c=>Mathf.Abs(c.inner[0].y-19.8f)<.001f));
            var window=b.GetComponentInChildren<BooleanModifier>().GetComponent<BlockTransform>();
            window.shape=BlockShape.Rectangle;
            s=ShellSettings.Capture(b,p,false);
            Assert.IsFalse(s.windows.Any(w=>w.arch && w.customFrame));
            Assert.IsFalse(s.contours.Any(c=>c.inner.Length==15));
            g.totalHeight=12;
            Assert.Throws<ArgumentException>(()=>CityBuilder.Apply(b,p,all));
            Assert.AreEqual(20,b.generated.plan.Height);
            var wing=all.First(o=>o.design.HasWing);
            Assert.IsTrue(ShellSettings.Capture(wing,wing.design,false).contours.Any(c=>c.inner.Length==6));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        }

        [UnityTest] public IEnumerator WalkArrayStairs()=>WalkScene(StageC611Setup.Path);
        [UnityTest] public IEnumerator WalkTallStorey()=>WalkScene(Path);
        [UnityTest] public IEnumerator WalkPlanarDeck()=>WalkScene("Assets/UnityCity/StageC610/StageC610.unity");
        static IEnumerator WalkScene(string path)
        {
            yield return new EnterPlayMode();
            EditorSceneManager.LoadSceneInPlayMode(path,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var player=Object.FindFirstObjectByType<WalkPlayer>();
            player.enabled=false;
            var room=Object.FindObjectsByType<InteriorRoom>(FindObjectsSortMode.None).Single(o=>o.name=="Maison");
            var motor=player.GetComponent<CharacterController>();
            motor.enabled=false;
            player.transform.position=room.transform.TransformPoint(.75f,.03f,-4.25f);
            motor.enabled=true;
            void Walk(float x,float y,float z)
            {
                var goal=room.transform.TransformPoint(x,y,z);
                for(int i=0;i<400;i++)
                {
                    var delta=goal-player.transform.position;
                    delta.y=0;
                    if(delta.magnitude<.04f) break;
                    player.Step(delta.normalized,1f/60);
                }
                for(int i=0;i<32;i++) player.Step(Vector3.zero,1f/60);
                Assert.Less(Vector3.Distance(goal,player.transform.position),.12f,$"Expected {goal}, got {player.transform.position}");
            }
            
            Walk(.75f,4.5f,4.25f);
            Walk(.75f,0,-4.25f);
            yield return new ExitPlayMode();
        }
    }
}
