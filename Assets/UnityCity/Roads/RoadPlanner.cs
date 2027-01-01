using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace UnityCity.Roads
{
    public partial class RoadPlanner
    {
        public class Track : SampledPath
        {
            public Route route;
            public List<Vector2> cuts=new();
        }
        public class Arm
        {
            public Track track;
            public float station,cut;
            public int sign;
            public string Key=>track.route.id+(sign==1?"+":"-");
            public float End=>station+sign*cut;
            public Vector3 Dir=>track.Direction(End)*sign;
            public Vector3 Point=>track.At(End);
            public RoadStyle Style=>track.route.style;
            public float Side(bool left)=>left==(sign>0)?Style.left:Style.right;
        }
        public class Candidate
        {
            public Vector3 center;
            public List<Arm> arms=new();
            public Crossing choice;
            public IntersectionModifier modifier;
            public Decision Mode=>modifier?modifier.decision:choice.decision;
            public float Rounding=>modifier?modifier.rounding:choice.rounding;
            public string Key=>string.Join("|",arms.Select(a=>a.Key).OrderBy(k=>k));
            public string Label=>string.Join(" / ",arms.Select(a=>a.track.route.name).Distinct());
        }
        public class Output
        {
            public string name,id;
            public Pavement mesh=new();
            public string[] links;
        }
        public List<Track> tracks=new();
        public List<Candidate> candidates=new();
        public List<Output> outputs=new();
        public List<string> warnings=new();
        public List<(Vector3 point,float clearance)> heights=new();
        readonly Collider ground;
        readonly RoadPlan plan;
        public RoadPlan ResolvedPlan=>plan;
        public static Vector3 Flat(Vector3 v)=>new(v.x,0,v.z);
        static Vector3 Y=>Vector3.up;
        static Vector3 Right(Vector3 v)=>Vector3.Cross(Y,v);
        static float Cross(Vector3 a,Vector3 b)=>a.x*b.z-a.z*b.x;
        static void Require(bool ok,string reason)
        {
            if(!ok) throw new ArgumentException(reason);
        }
        public RoadPlanner(RoadPlan source,Collider support)
        {
            ground=support;plan=source;
            foreach(var route in source.roads)
            {
                Require(!tracks.Any(t=>t.route.id==route.id),"道路IDの重複");
                tracks.Add(Trace(route));
            }
            Detect();
        }

        float Height(Vector3 point)
        {
            if(!ground) return point.y;
            var ray=new Ray(new Vector3(point.x,ground.bounds.max.y+1,point.z),-Y);
            if(!ground.Raycast(ray,out var hit,ground.bounds.size.y+2))
                throw new ArgumentException($"支持面の外です {point:F1}");
            return hit.point.y+.025f;
        }

        Track Trace(Route road)
        {
            var t=new Track{route=road};
            var pts=road.knots;
            var style=road.style;
            Require(pts.Count>=2 && style.width>=1 && style.width<=40 && style.left>=0 && style.right>=0 &&
                style.left<=12 && style.right<=12 && style.curb>=0 && style.curb<=.2f && style.spacing>=0,
                road.name+" 制御点は2点以上、幅は1〜40m、縁石は0〜0.2m");
            float total=0;
            void Add(Vector3 v)
            {
                if(road.elevation==Elevation.Ground) v.y=Height(v);
                v.y+=road.offset;
                if(t.samples.Count>0)
                {
                    var prev=t.samples.Last();
                    float length=Flat(v-prev).magnitude;
                    Require(length>.0001f,road.name+" 制御点が重複しています");
                    if(Mathf.Abs(prev.y-v.y)>length*.3f && !warnings.Contains(road.name+" 急勾配"))
                        warnings.Add(road.name+" 急勾配");
                    total+=length;
                }
                t.samples.Add(v);t.distances.Add(total);
            }
            Add(pts[0]);
            for(int i=1;i<pts.Count;i++)
            {
                var a=pts[Math.Max(0,i-2)]; var b=pts[i-1]; var c=pts[i]; var d=pts[Math.Min(i+1,pts.Count-1)];
                float span=Flat(c-b).magnitude;
                Require(span>.1f && span<2000,road.name+" 制御点の間隔が不正です");
                int steps=Mathf.CeilToInt(span/(road.smooth?.65f:1.25f));
                for(int j=1;j<=steps;j++)
                {
                    float u=(float)j/steps;
                    Add(road.smooth?.5f*(2*b+(c-a)*u+(2*a-5*b+4*c-d)*u*u+(-a+3*b-3*c+d)*u*u*u):Vector3.Lerp(b,c,u));
                }
            }
            for(int i=1;i<t.samples.Count-1;i++)
            {
                var a=Flat(t.samples[i]-t.samples[i-1]); var b=Flat(t.samples[i+1]-t.samples[i]);
                float bend=(a.normalized-b.normalized).magnitude;
                Require(bend*(style.width/2+Mathf.Max(style.left,style.right))<(a.magnitude+b.magnitude)*.98f,
                    road.name+" 急カーブ。点を離すか幅を縮めてください");
            }
            return t;
        }

        void Detect()
        {
            for(int i=0;i<tracks.Count;i++)
            for(int j=i+1;j<tracks.Count;j++)
            {
                var a=tracks[i]; var b=tracks[j];
                if(a.route.style.profile==Profile.DecorationOnly || b.route.style.profile==Profile.DecorationOnly) continue;
                void Hit(float s,float t)
                {
                    var pa=a.At(s); var pb=b.At(t);
                    if(Mathf.Abs(pa.y-pb.y)>.25f || a.route.elevation!=b.route.elevation)
                    {
                        string info=a.route.name+" / "+b.route.name+" 高さ違い・独立";
                        if(!warnings.Contains(info)) warnings.Add(info);
                        return;
                    }
                    var point=s<.01f || s>a.Length-.01f?pb:pa;
                    var node=candidates.Find(n=>Flat(n.center-point).magnitude<.35f && Mathf.Abs(n.center.y-point.y)<.25f);
                    if(node==null) {node=new Candidate{center=point}; candidates.Add(node);}
                    void Join(Track track,float distance)
                    {
                        foreach(int sign in new[]{-1,1})
                        {
                            if((sign<0?distance:track.Length-distance)<.05f) continue;
                            if(!node.arms.Any(x=>x.track==track && x.sign==sign))
                                node.arms.Add(new Arm{track=track,station=distance,sign=sign});
                        }
                    }
                    Join(a,s); Join(b,t);
                }
                bool intersects=false;
                for(int u=1;u<a.samples.Count;u++)
                for(int v=1;v<b.samples.Count;v++)
                {
                    var x=a.samples[u-1];var y=b.samples[v-1];
                    var r=a.samples[u]-x;var q=b.samples[v]-y;
                    float det=Cross(r,q);
                    if(Mathf.Abs(det)<1e-6f) continue;
                    float f=Cross(y-x,q)/det,g=Cross(y-x,r)/det;
                    if(f<-.0001f||g<-.0001f||f>1.0001f||g>1.0001f) continue;
                    Hit(Mathf.Lerp(a.distances[u-1],a.distances[u],f),Mathf.Lerp(b.distances[v-1],b.distances[v],g));
                    intersects=true;
                }
                if(intersects) continue;
                void Endpoint(Track end,Track main,bool swap)
                {
                    foreach(float e in new[]{0,end.Length})
                    {
                        float best=main.route.style.width/2+.001f, station=-1;
                        for(int k=1;k<main.samples.Count;k++)
                        {
                            var r=Flat(main.samples[k]-main.samples[k-1]);
                            float f=Mathf.Clamp01(Vector3.Dot(end.At(e)-main.samples[k-1],r)/r.sqrMagnitude);
                            float s=Mathf.Lerp(main.distances[k-1],main.distances[k],f);
                            float dist=Flat(main.At(s)-end.At(e)).magnitude;
                            if(dist<best){best=dist;station=s;}
                        }
                        if(station<0 || Mathf.Abs(Cross(main.Direction(station),end.Direction(e)))<.15f) continue;
                        if(swap) Hit(station,e); else Hit(e,station);
                    }
                }
                Endpoint(a,b,false);Endpoint(b,a,true);
            }
            candidates.RemoveAll(n=>n.arms.Count<3);
            var used=new HashSet<string>();
            foreach(var node in candidates)
            {
                node.arms.Sort((a,b)=>Mathf.Atan2(a.Dir.z,a.Dir.x).CompareTo(Mathf.Atan2(b.Dir.z,b.Dir.x)));
                node.choice=plan.choices.Where(c=>c.branches==node.Key && !used.Contains(c.id))
                    .OrderBy(c=>(c.center-node.center).sqrMagnitude).FirstOrDefault();
                if(node.choice!=null) used.Add(node.choice.id);
                else node.choice=new Crossing{center=node.center,branches=node.Key};
            }
            if(plan.choices.Any(c=>!used.Contains(c.id) && c.decision==Decision.Connect))
                warnings.Add("接続先が変化しました。旧承認を解除して再選択してください");
        }

        public void Approve(Candidate node,Decision decision)
        {
            node.choice.decision=decision;
            node.choice.center=node.center;
            if(!plan.choices.Contains(node.choice)) plan.choices.Add(node.choice);
        }
    }
}
