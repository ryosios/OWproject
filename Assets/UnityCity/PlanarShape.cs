using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace UnityCity
{
    public enum ShapeOperation { Difference,Union,Intersection }
    [Serializable] public class ShapeCut
    {
        public Vector2[] points;
        public ShapeOperation operation;
    }
    [Serializable] public class PlanarShape
    {
        public Vector2[] points;
        public List<ShapeCut> cuts=new();
        const float E=.00001f;
        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        public static Vector2[] Rectangle(float l,float b,float r,float t)=>new Vector2[]{new(l,b),new(r,b),new(r,t),new(l,t)};
        public static Vector2[] Footprint(BlockDesign p,int level)
        {
            float f=p.Front,b=-f,r=p.Half(b),l=-p.Half(b);
            var v=new List<Vector2>{new(-p.width/2,f),new(p.width/2,f)};
            if(p.wing==WingSide.Right) v.AddRange(new Vector2[]{new(r,p.Rear),new(p.WingLeft,p.Rear),new(p.WingLeft,b),new(l,b)});
            else if(p.wing==WingSide.Left) v.AddRange(new Vector2[]{new(r,b),new(p.WingRight,b),new(p.WingRight,p.Rear),new(l,p.Rear)});
            else { v.Add(new(r,b)); v.Add(new(l,b)); }
            var path=v.ToArray();
            // City setbacks are measured along X, even on a tapered wall.
            return p.Inset(level)>0?SetbackModifier.Apply(path,p.Inset(level)*.2f/p.WallOffset,2):path;
        }
        public static Vector2[] Validate(Vector2[] src)
        {
            if(src==null || src.Length<3 || src.Length>256) throw new ArgumentException("輪郭は3〜256頂点です");
            var v=(Vector2[])src.Clone();
            float area=0;
            for(int i=0;i<v.Length;i++)
            {
                var a=v[i]; var b=v[(i+1)%v.Length]; var d=b-a;
                if(!float.IsFinite(a.sqrMagnitude) || d.magnitude<E) throw new ArgumentException("頂点の重複または不正な座標です");
                area+=Cross(a,b);
                for(int j=0;j<v.Length;j++)
                {
                    if(j==i || j==(i+1)%v.Length) continue;
                    var u=v[j]-a;
                    if(Mathf.Abs(Cross(u,d))<E*d.magnitude && Vector2.Dot(u,u-d)<=0) throw new ArgumentException("輪郭が接触しています");
                    var w=v[(j+1)%v.Length]-a;
                    if(Cross(d,u)*Cross(d,w)<0 && Cross(w-u,-u)*Cross(w-u,d-u)<0) throw new ArgumentException("輪郭が交差しています");
                }
            }
            if(Mathf.Abs(area)<E) throw new ArgumentException("輪郭の面積がありません");
            if(area<0) Array.Reverse(v);
            return v;
        }
        static bool Inside(Vector2[] v,Vector2 p)
        {
            bool inside=false;
            for(int i=0,j=v.Length-1;i<v.Length;j=i++)
            {
                var a=v[i]; var b=v[j];
                if((a.y>p.y)!=(b.y>p.y) && p.x<a.x+(b.x-a.x)*(p.y-a.y)/(b.y-a.y)) inside=!inside;
            }
            return inside;
        }
        public bool Contains(Vector2 p)
        {
            bool value=Inside(points,p);
            foreach(var c in cuts)
            {
                bool hit=Inside(c.points,p);
                value=c.operation switch {ShapeOperation.Union=>value||hit,ShapeOperation.Intersection=>value&&hit,_=>value&&!hit};
            }
            return value;
        }
        struct Edge
        {
            public Vector2 a,b;
            public float Y(float x)=>a.y+(b.y-a.y)*((x-a.x)/(b.x-a.x));
        }
        // Partition at every vertex and crossing. Within one slab the order of edges is constant.
        public void Build(Action<Vector2,Vector2,Vector2,Vector2> face,Action<Vector2,Vector2> boundary=null)
        {
            var edges=new List<Edge>();
            var xs=new SortedSet<float>();
            foreach(var ring in new[]{points}.Concat(cuts.Select(c=>c.points)))
            {
                Validate(ring);
                for(int i=0;i<ring.Length;i++)
                {
                    xs.Add(ring[i].x);
                    edges.Add(new Edge{a=ring[i],b=ring[(i+1)%ring.Length]});
                }
            }
            if(edges.Count>1024) throw new ArgumentException("輪郭の合計辺数が1024を超えています");
            var seen=new HashSet<(Vector2,Vector2)>();
            foreach(var e in edges)
            {
                var d=e.b-e.a;
                var split=new SortedSet<float>{0,1};
                foreach(var f in edges)
                {
                    var h=f.b-f.a;
                    float det=Cross(d,h);
                    if(Mathf.Abs(det)<1e-9f)
                    {
                        if(Mathf.Abs(Cross(d,f.a-e.a))<E*d.magnitude)
                        {
                            split.Add(Mathf.Clamp01(Vector2.Dot(f.a-e.a,d)/d.sqrMagnitude));
                            split.Add(Mathf.Clamp01(Vector2.Dot(f.b-e.a,d)/d.sqrMagnitude));
                        }
                        continue;
                    }
                    float t=Cross(f.a-e.a,h)/det,u=Cross(f.a-e.a,d)/det;
                    if(t>0 && t<1 && u>=0 && u<=1) { split.Add(t); xs.Add(e.a.x+t*d.x); }
                }
                if(boundary==null) continue;
                var n=Vector2.Perpendicular(d).normalized*E;
                var a=e.a;
                foreach(float t in split)
                {
                    var b=e.a+t*d;
                    if((b-a).magnitude<E) continue;
                    var mid=(a+b)/2;
                    bool left=Contains(mid+n);
                    if(left!=Contains(mid-n))
                    {
                        var start=left?a:b; var end=left?b:a;
                        if(seen.Add((start,end))) boundary(start,end);
                    }
                    a=b;
                }
            }
            float l=xs.Min;
            foreach(float r in xs)
            {
                if(r-l<E) continue;
                float x=(l+r)/2;
                var active=edges.Where(e=>(e.a.x>x)!=(e.b.x>x)).OrderBy(e=>e.Y(x)).ToArray();
                for(int i=1;i<active.Length;i++)
                {
                    var a=active[i-1]; var b=active[i];
                    if(b.Y(x)-a.Y(x)<E || !Contains(new Vector2(x,(a.Y(x)+b.Y(x))/2))) continue;
                    face(new(l,a.Y(l)),new(r,a.Y(r)),new(r,b.Y(r)),new(l,b.Y(l)));
                }
                l=r;
            }
        }
        public void Extrude(float depth,Action<Vector3,Vector3,Vector3,Vector3> quad)
        {
            var z=Vector3.forward*depth;
            void Emit(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                if(depth<0) quad(d,c,b,a); else quad(a,b,c,d);
            }
            Build((a,b,c,d)=>{
                Emit(d,c,b,a);
                Emit((Vector3)a+z,(Vector3)b+z,(Vector3)c+z,(Vector3)d+z);
            },(a,b)=>{if(depth!=0) Emit(a,b,(Vector3)b+z,(Vector3)a+z);});
        }
    }
}
