using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace UnityCity
{
    public class StageC615Tests
    {
        static void Empty()=>EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        static void Check(CityBlock b)
        {
            Assert.AreEqual(3,b.design.Levels);
            Assert.AreEqual(10.7f,b.design.Height,.001f);
            Assert.AreEqual(4,b.GetComponentsInChildren<WallGenerator>().Length);
            Assert.AreEqual(3,b.GetComponentsInChildren<ReferenceLayoutGroup>().Length);
            Assert.AreEqual(14,b.generated.settings.windows.Count(w=>w.face==WallFace.Front));
            Assert.IsTrue(b.generated.settings.windows.All(w=>w.level!=0 || w.face!=WallFace.Front || Mathf.Abs(w.x)>1));
            Assert.IsTrue(b.generated.settings.customLeaf);
            var parts=b.GetComponentsInChildren<Transform>().Where(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)).Select(t=>t.name).ToArray();
            Assert.AreEqual(9,parts.Length,string.Join(", ",parts));
        }
        [Test] public void FromEmptyUndoAndRedo()
        {
            Empty();
            try
            {
                Assert.AreEqual(0,SceneManager.GetActiveScene().rootCount);
                var b=BuildingStudio.CreateFromPlan(new StudioPlan(),Vector3.zero);
                Check(b);
                Undo.PerformUndo();
                Assert.AreEqual(0,SceneManager.GetActiveScene().rootCount);
                Undo.PerformRedo();
                b=Object.FindFirstObjectByType<CityBlock>();
                Check(b);
                var vertices=b.generated.Surface.vertices;
                var before=b.generated.settings;
                CityBuilder.Apply(b,b.design,new[]{b});
                var after=b.generated.settings;
                var diff=before.parts.Zip(after.parts,(a,c)=>a.bounds==c.bounds).TakeWhile(v=>v).Count();
                Assert.IsTrue(vertices.SequenceEqual(b.generated.Surface.vertices),$"{vertices.Length} -> {b.generated.Surface.vertexCount}, parts {before.parts.Count} -> {after.parts.Count}, same {diff}, bands {before.contours.Count} -> {after.contours.Count}, roof {b.GetComponentInChildren<RoofGenerator>().useContour} floors {b.GetComponentInChildren<FloorGenerator>().planarFloors}");
                StudioWalk.Add(b);
                Assert.Throws<ArgumentException>(()=>StudioWalk.Add(b));
                Undo.PerformUndo();
                Assert.IsNull(Object.FindFirstObjectByType<WalkPlayer>());
                Assert.IsNull(b.GetComponent<InteriorRoom>());
                Undo.PerformRedo();
                Assert.IsTrue(b.GetComponent<InteriorRoom>().layout);
                Assert.IsTrue(Camera.main);
            }
            finally { Empty(); }
        }
        [Test] public void RejectInvalidAndOverlappingPlan()
        {
            Empty();
            try
            {
                Assert.Throws<ArgumentException>(()=>BuildingStudio.CreateFromPlan(new StudioPlan{width=8,bays=9},Vector3.zero));
                Assert.Throws<ArgumentException>(()=>BuildingStudio.CreateFromPlan(new StudioPlan{ground=5,depth=9},Vector3.zero));
                Assert.AreEqual(0,SceneManager.GetActiveScene().rootCount);
                var b=BuildingStudio.CreateFromPlan(new StudioPlan{levels=1,roof=RoofShape.Flat,shutters=false,arches=false,sideWindows=false},Vector3.zero);
                Assert.AreEqual(1,b.design.Levels);
                Assert.Throws<ArgumentException>(()=>BuildingStudio.CreateFromPlan(new StudioPlan(),Vector3.zero));
                Assert.AreEqual(1,SceneManager.GetActiveScene().rootCount);
                Assert.IsTrue(b.generated);
            }
            finally { Empty(); }
        }
        [Test] public void SavedSceneRebuild()
        {
            var scene=EditorSceneManager.OpenScene(StageC615Setup.Path);
            try
            {
                var b=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CityBlock>()).Single();
                Check(b);
                var room=b.GetComponent<InteriorRoom>();
                Assert.AreEqual(b.buildingId,room.layout.buildingId);
                var before=b.generated.Surface.vertices;
                CityBuilder.Apply(b,b.design,new[]{b});
                Assert.IsTrue(before.SequenceEqual(b.generated.Surface.vertices));
                Assert.AreSame(b.hinge,room.door);
            }
            finally { Empty(); }
        }
        [UnityTest] public IEnumerator WalkRoundTrip()
        {
            yield return new EnterPlayMode();
            EditorSceneManager.LoadSceneInPlayMode(StageC615Setup.Path,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var player=Object.FindFirstObjectByType<WalkPlayer>();
            player.enabled=false;
            var b=Object.FindFirstObjectByType<CityBlock>();
            var p=b.design;
            float x=BlockDesign.Stair,z=p.StairHalfRun+.8f;
            void Walk(float u,float h,float v)
            {
                var goal=b.transform.TransformPoint(u,h,v);
                for(int i=0;i<400;i++)
                {
                    var delta=goal-player.transform.position;
                    delta.y=0;
                    if(delta.magnitude<.04f) break;
                    player.Step(delta.normalized,1f/60);
                }
                for(int i=0;i<30;i++) player.Step(Vector3.zero,1f/60);
                Assert.Less(Vector3.Distance(goal,player.transform.position),.15f,$"goal {goal}, player {player.transform.position}");
            }
            Walk(0,0,-z);
            Assert.AreSame(b.GetComponent<InteriorRoom>(),player.tour.Current);
            Walk(x,0,-z);
            Walk(x,p.Base(1),z);
            Walk(-1,p.Base(1),z);
            Walk(-1,p.Base(1),-z);
            Walk(x,p.Base(1),-z);
            Walk(x,p.Base(2),z);
            Walk(x,p.Base(1),-z);
            Walk(-1,p.Base(1),-z);
            Walk(-1,p.Base(1),z);
            Walk(x,p.Base(1),z);
            Walk(x,0,-z);
            Walk(0,0,-z);
            Walk(0,-.06f,p.Front-9);
            Assert.IsNull(player.tour.Current);
            yield return new ExitPlayMode();
        }
    }
}
