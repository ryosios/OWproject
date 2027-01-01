using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace UnityCity
{
    // A repeatable grid of identical, independently addressable houses for the Stage D scene.
    public class StageDStreet : MonoBehaviour
    {
        public CityBlock seed;
        public WalkPlayer player;
        [Range(0,3)] public int radius=2;
        public bool simplify;
        [Min(20)] public float farDistance=45;
        public readonly List<CityBlock> blocks=new();
        readonly List<(Renderer shell,Renderer leaf,Renderer proxy)> views=new();
        Mesh far;
        public double spawnMs;
        public int FarCount {get;private set;}
        public int FarTriangles=>far?(int)far.GetIndexCount(0)/3:0;
        Camera eye;
        public static IEnumerable<Vector3> Sites(int radius)
        {
            for(int n=0;n<=radius;n++)
                for(int z=-n;z<=n;z++)
                    for(int x=-n;x<=n;x++)
                        if(Mathf.Max(Mathf.Abs(x),Mathf.Abs(z))==n) yield return new Vector3(18*x,0,24*z);
        }
        void Awake()
        {
            bool batch=StageDMeasure.Options(out int rings,out bool lod);
            if(batch) { radius=rings; simplify=lod; player.enabled=false; }
            eye=player.eyes.GetComponent<Camera>();
            Populate();
            if(batch) gameObject.AddComponent<StageDMeasure>().street=this;
        }
        public void Populate()
        {
            if(blocks.Count!=0) return;
            var clock=System.Diagnostics.Stopwatch.StartNew();
            var tour=player.tour;
            var rooms=new List<InteriorRoom>();
            foreach(var pos in Sites(radius))
            {
                bool first=pos==Vector3.zero;
                var b=first?seed:Instantiate(seed,pos,Quaternion.identity,transform);
                var room=b.GetComponent<InteriorRoom>();
                if(!first)
                {
                    b.name="Olive "+blocks.Count;
                    b.buildingId=room.buildingId=seed.buildingId+"-"+blocks.Count;
                    room.layout=Instantiate(room.layout);
                    room.layout.buildingId=b.buildingId;
                    foreach(var wall in b.GetComponentsInChildren<WallGenerator>()) wall.edgeId=b.buildingId+"/"+wall.edge;
                }
                blocks.Add(b); rooms.Add(room);
            }
            tour.rooms=rooms.ToArray();
            if(simplify)
            {
                var shell=seed.generated;
                var builder=new ShellGeometry(shell.plan,shell.contacts,shell.settings);
                far=builder.Distant();
                foreach(var b in blocks)
                {
                    var proxy=new GameObject("Distant shell");
                    proxy.transform.SetParent(b.transform,false);
                    proxy.AddComponent<MeshFilter>().sharedMesh=far;
                    var r=proxy.AddComponent<MeshRenderer>();
                    r.sharedMaterial=b.surface;
                    views.Add((b.generated.GetComponent<Renderer>(),b.hinge.GetComponentInChildren<GeneratedLeaf>().GetComponent<Renderer>(),r));
                }
                Refresh(eye.transform.position);
            }
            Physics.SyncTransforms();
            spawnMs=clock.Elapsed.TotalMilliseconds;
        }
        public void Refresh(Vector3 camera)
        {
            FarCount=0;
            for(int i=0;i<views.Count;i++)
            {
                var v=views[i];
                var delta=camera-blocks[i].transform.position;
                bool distant=delta.sqrMagnitude>farDistance*farDistance;
                if(distant) FarCount++;
                if(v.proxy.enabled!=distant || v.shell.enabled==distant)
                {
                    v.shell.enabled=v.leaf.enabled=!distant;
                    v.proxy.enabled=distant;
                }
            }
        }
        void LateUpdate() { if(views.Count>0 && eye.enabled) Refresh(eye.transform.position); }
        void OnDestroy()
        {
            if(far) Destroy(far);
            for(int i=1;i<blocks.Count;i++) if(blocks[i]) Destroy(blocks[i].GetComponent<InteriorRoom>().layout);
        }
    }

    public partial class ShellGeometry
    {
        // Stage D uses the rectangular, non-setback C6.15 module only.
        public Mesh Distant()
        {
            if(p.HasWing || p.LowerWidth!=0 || p.taper!=0) throw new ArgumentException("Stage D requires the Olive Court module");
            foreach(var f in WallFrame.All(p))
            {
                void Panel(float x,float y,float w,float h,float outward,Color color)
                {
                    Vector3 Point(float u,float v)=>f.Map(new Vector3(u,v,-outward));
                    Quad(Point(x,y),Point(x,y+h),Point(x+w,y+h),Point(x+w,y),color,false);
                }
                Panel(-f.length/2,0,f.length,p.Height,0,style.plaster);
                if(f.edge==WallFace.Front) Panel(p.entry-.5f,0,1,2.2f,.035f,style.frames);
                foreach(var w in rules.windows)
                    if(w.face==f.edge) Panel(f.Local(w.x)-w.width/2,p.Base(w.level)+w.Bottom,w.width,w.Crown-w.Bottom,.03f,style.frames);
                for(int i=1;i<p.Levels;i++) Panel(-f.length/2,p.Base(i)-.15f,f.length,.1f,.025f,style.stone);
            }
            Roof();
            return Mesh(false);
        }
    }
}
