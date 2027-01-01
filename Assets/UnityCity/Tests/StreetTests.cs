using System;
using System.Linq;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace UnityCity
{
    public class StreetTests
    {
        const string Dir="Assets/UnityCity/StageC2/";
        static CityBlock Add(float x,float width)
        {
            var b=new GameObject("Test block").AddComponent<CityBlock>();
            b.buildingId=Guid.NewGuid().ToString();
            b.transform.position=Vector3.right*x;
            b.design=BlockDesign.Default;
            b.design.width=width;
            b.surface=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Block.mat");
            b.doorMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/UnityCity/StageA/Teal.mat");
            return b;
        }

        [Test]
        public void AdjacentLevelsAndProtectedParts()
        {
            var a=Add(0,8); var b=Add(10,12); var c=Add(-14,10);
            var all=new[]{a,b,c};
            try
            {
                var tower=new GameObject("Manual").transform;
                tower.SetParent(a.transform,false);
                a.design.pinColumn=true; a.design.columnX=-3.65f;
                CityBuilder.Apply(a,a.design,all);
                Assert.AreEqual(2,a.generated.SideWindows);
                Assert.AreEqual(2,b.generated.SideWindows);
                Assert.AreEqual(4,c.generated.SideWindows);
                var other=b.generated;
                var untouched=c.generated;
                var original=a.generated.Surface.vertices;
                var draft=a.design;
                draft.style=AssetDatabase.LoadAssetAtPath<FacadeTemplate>(Dir+"Arcade.asset").style;
                draft.style.version++;
                CityBuilder.Apply(a,draft,all);
                CollectionAssert.AreEqual(original,a.generated.Surface.vertices);
                Assert.AreEqual(-3.65f,a.design.Column);
                Assert.IsTrue(tower);
                Assert.AreSame(other,b.generated);
                Assert.AreSame(untouched,c.generated);
                Undo.IncrementCurrentGroup();
                Undo.PerformUndo();
                Assert.AreEqual(1,a.design.style.version);
                Assert.IsTrue(a.generated.Surface);
                Undo.PerformRedo();
                Assert.AreEqual(2,a.design.style.version);
                Assert.IsTrue(a.generated.Surface);
                draft.fixedRight=true;
                Assert.Throws<ArgumentException>(()=>CityBuilder.Apply(a,draft,all));
                b.transform.position=Vector3.right*11;
                CityBuilder.Apply(a,a.design,all);
                Assert.AreEqual(4,a.generated.SideWindows);
                b.transform.position=Vector3.right*10;
                var small=b.design; small.upper=false;
                CityBuilder.Apply(b,small,all);
                Assert.AreEqual(3,a.generated.SideWindows);
                Object.DestroyImmediate(b.gameObject);
                CityBuilder.Apply(a,a.design,new[]{a,c});
                Assert.AreEqual(4,a.generated.SideWindows);
                Assert.IsTrue(tower);
                Assert.AreSame(untouched,c.generated);
            }
            finally { foreach(var block in all) if(block) Object.DestroyImmediate(block.gameObject); }
        }

        [Test]
        public void GeometryAndClearance()
        {
            Assert.AreEqual(2,BlockDesign.TrimEnds(7));
            Assert.AreEqual(4,BlockDesign.TrimEnds(5));
            Assert.AreEqual(2,BlockDesign.TrimEnds(9));
            Assert.AreEqual(0,BlockDesign.TrimEnds(15));
            var p=BlockDesign.Default;
            p.setback=3;
            Assert.AreEqual(3,p.LowerWidth);
            var stair=new InteriorRules.Box {bottom=Vector3.right*.75f,size=Vector3.one*.4f,rotation=Quaternion.identity};
            Assert.IsTrue(p.Forbidden(stair));
            Assert.IsTrue(p.Forbidden(stair,1));
            p.setback=4;
            Assert.Throws<ArgumentException>(()=>p.Check());
            p.setback=0; p.taper=1;
            Assert.AreEqual(4,p.Half(4.5f));
            var geo=new ShellGeometry(p,Array.Empty<Contact>());
            geo.Build();
            var mesh=geo.Mesh(false);
            try
            {
                var colors=mesh.colors;
                var v=mesh.vertices;
                Assert.Greater(geo.arches,0);
                Assert.Greater(geo.plants,0);
                Assert.IsTrue(colors.Any(x=>x.g>0));
                for(int i=0;i<v.Length;i++)
                    if (v[i].y>.201f) Assert.AreEqual(0,colors[i].g);
                Assert.IsFalse(ShaderUtil.ShaderHasError(AssetDatabase.LoadAssetAtPath<Material>(Dir+"Block.mat").shader));
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void GroundPeakAndEightMetreOffset()
        {
            var block=Add(0,10);
            var support=new GameObject("Support").AddComponent<MeshFilter>();
            var mesh=new Mesh();
            try
            {
                mesh.vertices=new Vector3[]{new(-5,0,-4.5f),new(5,0,-4.5f),new(5,0,4.5f),
                    new(-5,0,4.5f),new(0,.3f,0),new(7,3,0)};
                mesh.triangles=new[]{0,4,1,1,4,2,2,4,3,3,4,0,1,2,5};
                support.sharedMesh=mesh;
                var h=SiteSurvey.Measure(block.transform,block.design,support);
                Assert.AreEqual(.3f,h.high,.001f);
                Assert.AreEqual(0,h.threshold,.001f);
                block.transform.rotation=Quaternion.Euler(0,37,0);
                var point=SiteSurvey.Opposite(block.transform,9,9,8,2,1);
                Assert.AreEqual(1,point.y);
                foreach(float x in new[]{-3f,0f,3f})
                    Assert.AreEqual(8,-block.transform.InverseTransformPoint(point+block.transform.right*x).z-9,.01f);
            }
            finally
            {
                Object.DestroyImmediate(block.gameObject);
                Object.DestroyImmediate(support.gameObject);
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void UpperFloorAndDoorOptions()
        {
            var block=Add(0,10);
            var room=block.gameObject.AddComponent<InteriorRoom>();
            room.layout=ScriptableObject.CreateInstance<InteriorLayout>();
            room.layout.buildingId=room.buildingId=block.buildingId;
            room.catalog=AssetDatabase.LoadAssetAtPath<FurnitureCatalog>("Assets/UnityCity/StageA/Catalog.asset");
            try
            {
                var chair=new Placement {placementId="c",assetId="Chair_A",materialId="Oak",
                    surfaceId="Floor2",position=Vector3.left*2};
                var rows=room.layout.rows;
                rows.Add(chair);
                Assert.IsEmpty(InteriorRules.Validate(room,rows));
                Assert.AreEqual(3,InteriorRules.Resolve(room,rows,chair).bottom.y);
                var p=block.design;
                p.upper=false;
                Assert.IsNotEmpty(InteriorRules.Validate(room,rows,null,p));
                chair.position=Vector3.right*.75f; rows[0]=chair;
                Assert.IsNotEmpty(InteriorRules.Validate(room,rows));
                rows.Clear();
                foreach(bool right in new[]{false,true})
                    foreach(bool inward in new[]{false,true})
                    {
                        p.hingeRight=right; p.opensIn=inward;
                        CityBuilder.Apply(block,p,new[]{block});
                        var leaf=room.door.GetChild(0);
                        Assert.AreEqual(p.entry,leaf.position.x,.001f);
                        room.door.localRotation=Quaternion.Euler(0,p.Angle,0);
                        Assert.AreEqual(inward,leaf.position.z>p.Front);
                    }
            }
            finally { Object.DestroyImmediate(room.layout); Object.DestroyImmediate(block.gameObject); }
        }

        static void Walk(WalkPlayer player,Vector3 target)
        {
            for(int i=0;i<400;i++)
            {
                var delta=target-player.transform.position;
                delta.y=0;
                if(delta.magnitude<.04f) break;
                player.Step(delta.normalized,1f/60);
            }
            for(int i=0;i<32;i++) player.Step(Vector3.zero,1f/60);
            Assert.Less(Vector3.Distance(player.transform.position,target),.11f,
                $"Goal {target:F2} reached {player.transform.position:F2}");
        }

        [UnityTest]
        public IEnumerator TwoMetreStairs()
        {
            yield return new EnterPlayMode();
            EditorSceneManager.LoadSceneInPlayMode(Dir+"StageC2.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var player=Object.FindFirstObjectByType<WalkPlayer>();
            player.enabled=false;
            var room=player.tour.rooms[0];
            var house=room.GetComponent<CityBlock>();
            Assert.AreEqual(3,house.design.LowerWidth);
            Assert.IsTrue(house.generated.Surface);
            Assert.AreEqual(2,player.GetComponent<CharacterController>().height);
            Walk(player,new Vector3(-1.2f,0,-3.4f));
            Walk(player,new Vector3(.75f,0,-3.4f));
            Walk(player,new Vector3(.75f,3,3.3f));
            Walk(player,new Vector3(-1,3,3.3f));
            Walk(player,new Vector3(.75f,3,3.3f));
            Walk(player,new Vector3(.75f,0,-3.4f));
            Walk(player,new Vector3(-1.2f,0,-3.4f));
            Walk(player,new Vector3(-1.2f,0,-10));
            Assert.IsNull(player.tour.Current);
            yield return new ExitPlayMode();
        }
    }
}
