using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace UnityCity
{
    public class StageC6Tests
    {
        static CityBlock[] Open()
        {
            var scene=EditorSceneManager.OpenScene(StageC6Setup.Path);
            return scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<CityBlock>())
                .OrderBy(b=>b.transform.position.x).ToArray();
        }

        [Test] public void RebuildAndChangeStoreys()
        {
            var blocks=Open();
            CollectionAssert.AreEqual(new[]{3,5,4},blocks.Select(b=>b.design.Levels));
            foreach(var b in blocks)
            {
                var vertices=b.generated.Surface.vertices;
                CityBuilder.Apply(b,b.design,blocks);
                CollectionAssert.AreEqual(vertices,b.generated.Surface.vertices);
                Assert.AreEqual(b.design.Levels,b.generated.settings.windows.Select(w=>w.level).Distinct().Count());
            }
            var first=blocks[0];
            var p=first.design;
            p.extraFloors=10;
            CityBuilder.Apply(first,p,blocks);
            Assert.AreEqual(36,first.design.Height);
            Assert.IsTrue(first.generated.settings.windows.Any(w=>w.level==11));
            Undo.PerformUndo();
            Assert.AreEqual(3,first.design.Levels);
            Undo.PerformRedo();
            Assert.AreEqual(12,first.design.Levels);
            Undo.PerformUndo();
        }

        [Test] public void RoofCoversOnlyFootprint()
        {
            foreach(var b in Open())
            {
                var p=b.design;
                var col=b.generated.GetComponent<MeshCollider>();
                Physics.SyncTransforms();
                for(float x=-p.width/2+.21f;x<p.width/2;x+=.47f)
                for(float z=p.Front+.23f;z<p.Rear;z+=.49f)
                {
                    if(Mathf.Abs(z+p.Front)<.03f) continue;
                    bool expected=z<-p.Front || p.HasWing && p.WingRect.Contains(new Vector2(x,z));
                    var origin=b.transform.TransformPoint(x,p.Height+6,z);
                    var found=col.Raycast(new Ray(origin,Vector3.down),out var hit,6.001f);
                    Assert.AreEqual(expected,found,$"{b.name} ({x},{z})");
                    if(found) Assert.Greater(hit.normal.y,.05f);
                }
            }
        }

        [Test] public void WingAndFurnitureChecks()
        {
            var b=Open()[0];
            var room=b.GetComponent<InteriorRoom>();
            var chair=new Placement{placementId="chair",assetId="Desk_A",materialId="Oak",
                surfaceId="Floor3",position=new Vector3(-4,0,8)};
            var rows=new System.Collections.Generic.List<Placement>{chair};
            Assert.AreEqual(6,InteriorRules.Resolve(room,rows,chair).bottom.y);
            Assert.IsEmpty(InteriorRules.Validate(room,rows));
            chair.position=new Vector3(4,0,8);
            rows[0]=chair;
            Assert.IsNotEmpty(InteriorRules.Validate(room,rows));
            chair.position=new Vector3(-4,0,8);
            chair.surfaceId="Floor4";
            rows[0]=chair;
            Assert.IsNotEmpty(InteriorRules.Validate(room,rows));
        }

        [Test] public void SurveyIncludesWingAndRejectsMissingSupport()
        {
            var b=Open()[0];
            var support=new GameObject("Support").AddComponent<MeshFilter>();
            support.transform.position=b.transform.position;
            var mesh=new Mesh();
            try
            {
                mesh.vertices=new Vector3[]{new(-8,0,-5),new(8,0,-5),new(8,0,4.5f),new(-8,0,4.5f),
                    new(-8,1,12.5f),new(8,1,12.5f)};
                mesh.triangles=new[]{0,2,1,0,3,2};
                support.sharedMesh=mesh;
                Assert.Throws<ArgumentException>(()=>SiteSurvey.Measure(b.transform,b.design,support));
                mesh.triangles=new[]{0,2,1,0,3,2,3,4,5,3,5,2};
                Assert.AreEqual(1,SiteSurvey.Measure(b.transform,b.design,support).high,.001f);
            }
            finally { Object.DestroyImmediate(support.gameObject); Object.DestroyImmediate(mesh); }
        }

        [Test] public void InvalidWingDoesNotReplaceMesh()
        {
            var all=Open();
            var b=all[2];
            var original=b.generated;
            var p=b.design;
            p.wingWidth=p.width;
            Assert.Throws<ArgumentException>(()=>CityBuilder.Apply(b,p,all));
            Assert.AreSame(original,b.generated);
            p=b.design;
            p.wing=WingSide.Left;
            p.wingDepth=4;
            CityBuilder.Apply(b,p,all);
            Assert.AreEqual(WingSide.Left,b.generated.plan.wing);
            Undo.PerformUndo();
        }

        [UnityTest] public IEnumerator WalkThreeFloorsAndWing()
        {
            yield return new EnterPlayMode();
            EditorSceneManager.LoadSceneInPlayMode(StageC6Setup.Path,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var player=Object.FindFirstObjectByType<WalkPlayer>();
            player.enabled=false;
            var room=player.tour.rooms[0];
            var motor=player.GetComponent<CharacterController>();
            motor.enabled=false;
            player.transform.position=room.transform.TransformPoint(.75f,.03f,-3.45f);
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
            Walk(.75f,3,3.4f);
            Walk(-1,3,3.4f);
            Walk(-1,3,-3.4f);
            Walk(.75f,3,-3.4f);
            Walk(.75f,6,3.4f);
            Walk(-4,6,3.4f);
            Walk(-4,6,9);
            Assert.AreSame(room,player.tour.Current);
            Walk(-4,6,3.4f);
            Walk(.75f,6,3.4f);
            Walk(.75f,3,-3.4f);
            Walk(-1,3,-3.4f);
            Walk(-1,3,3.4f);
            Walk(.75f,3,3.4f);
            Walk(.75f,0,-3.4f);
            yield return new ExitPlayMode();
        }
    }
}
