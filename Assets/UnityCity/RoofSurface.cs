using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace UnityCity
{
    public static class RoofSurface
    {
        static List<Vector2> ClipRoof(List<Vector2> input,Vector3 plane)
        {
            var result=new List<Vector2>();
            if(input.Count==0) return result;
            float D(Vector2 v)=>plane.x*v.x+plane.y*v.y+plane.z;
            var a=input[input.Count-1];
            float da=D(a);
            foreach(var b in input)
            {
                float db=D(b);
                if((da<0)!=(db<0)) result.Add(Vector2.LerpUnclamped(a,b,da/(da-db)));
                if(db>=0) result.Add(b);
                a=b; da=db;
            }
            return result;
        }


        public static void Build(Vector2[] points,RoofShape shape,float y,float rise,float depth,
            Action<Vector3,Vector3,Vector3,Vector3,bool> quad,Action<Vector3,Vector3,Vector3> preview=null,float eaves=0)
        {
            var ring=PlanarShape.Validate(points);
            if(!(rise>=0 && depth>0 && float.IsFinite(y+rise+depth))) throw new ArgumentException("屋根の高さ・厚みが不正です");
            float l=ring.Min(v=>v.x),r=ring.Max(v=>v.x),front=ring.Min(v=>v.y),rear=ring.Max(v=>v.y);
            float mid=(front+rear)/2;
            float radius=Mathf.Min(r-l,rear-front)/2;
            var thickness=Vector3.up*depth;
            bool convex=true,orthogonal=true;
            var planes=new List<Vector3>();
            for(int i=0;i<ring.Length;i++)
            {
                var a=ring[i]; var b=ring[(i+1)%ring.Length];
                var n=Vector2.Perpendicular(b-a).normalized;
                if(Vector2.Dot(n,ring[(i+2)%ring.Length]-b)<-.00001f) convex=false;
                if(Mathf.Abs(n.x*n.y)>.00001f) orthogonal=false;
                var plane=new Vector3(n.x,n.y,-Vector2.Dot(n,a));
                if(!planes.Any(other=>other==plane)) planes.Add(plane);
            }
            float Height(float distance)
            {
                float t=distance/radius;
                if(shape==RoofShape.Mansard) t=Mathf.Min(1.95f*t,.65f+.35f*t);
                return y+rise*t;
            }
            void Emit(List<Vector2> polygon,Vector3 plane)
            {
                if(polygon.Count<3) return;
                Vector3 Vertex(Vector2 v)=>new(v.x,Height(Mathf.Max(0,plane.x*v.x+plane.y*v.y+plane.z)),v.y);
                var a=Vertex(polygon[0]);
                for(int i=1;i+1<polygon.Count;i++)
                {
                    var b=Vertex(polygon[i]); var c=Vertex(polygon[i+1]);
                    if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-10f) continue;
                    if(preview!=null) { preview(a+thickness,b+thickness,c+thickness); continue; }
                    quad(a,b,c,c,true);
                    quad(a+thickness,c+thickness,b+thickness,b+thickness,false);
                }
            }
            void Facet(List<Vector2> polygon,Vector3 plane)
            {
                if(shape!=RoofShape.Mansard) { Emit(polygon,plane); return; }
                var line=plane-new Vector3(0,0,radius*.40625f);
                Emit(ClipRoof(polygon,line),plane);
                Emit(ClipRoof(polygon,-line),plane);
            }
            List<Vector2> Region(List<Vector2> poly,Vector3[] set,Vector3 plane)
            {
                foreach(var other in set) if(other!=plane) poly=ClipRoof(poly,other-plane);
                return poly;
            }
            void Patch(float x1,float x2,float z1,float z2,Vector3[] first,Vector3[] second=null)
            {
                if(x2<=x1) return;
                var rect=new List<Vector2>{new(x1,z1),new(x2,z1),new(x2,z2),new(x1,z2)};
                foreach(var a in first)
                {
                    var piece=Region(rect,first,a);
                    if(second==null) { Facet(piece,a); continue; }
                    foreach(var b in second)
                    {
                        var overlap=Region(piece,second,b);
                        if(a==b) Facet(overlap,a);
                        else
                        {
                            Facet(ClipRoof(overlap,a-b),a);
                            Facet(ClipRoof(overlap,b-a),b);
                        }
                    }
                }
            }

            if(shape==RoofShape.Flat || shape==RoofShape.Gable)
            {
                if(shape==RoofShape.Flat) rise=0;
                radius=(rear-front)/2;
                new PlanarShape{points=ring}.Build((a,b,c,d)=>{
                    var poly=new List<Vector2>{a,b,c,d};
                    var line=new Vector3(0,1,-mid);
                    Emit(ClipRoof(poly,-line),new Vector3(0,1,-front));
                    Emit(ClipRoof(poly,line),new Vector3(0,-1,rear));
                });
            }
            else if(convex)
            {
                var set=planes.ToArray();
                var path=new List<Vector2>(ring);
                // Normalize the rise by the largest inscribed circle, including non-rectangular lots.
                var facets=set.Select(plane=>Region(path,set,plane)).ToArray();
                radius=0;
                for(int i=0;i<set.Length;i++)
                    foreach(var v in facets[i]) radius=Mathf.Max(radius,set[i].x*v.x+set[i].y*v.y+set[i].z);
                if(radius<.0001f) throw new ArgumentException("屋根の幅が不足しています");
                for(int i=0;i<set.Length;i++) Facet(facets[i],set[i]);
            }
            else
            {
                var tip=ring.Where(v=>v.y==rear).Select(v=>v.x).ToArray();
                float back=ring.FirstOrDefault(v=>v.y>front && v.y<rear).y;
                if(!orthogonal || ring.Length!=6 || tip.Length!=2 || back<=front || back>=rear ||
                    !ring.Contains(new Vector2(l,front)) || !ring.Contains(new Vector2(r,front)))
                    throw new ArgumentException("寄棟・マンサードは凸多角形または背面に張り出す直交L字を指定してください");
                float left=tip.Min(),right=tip.Max();
                radius=Mathf.Min(r-l,back-front)/2;
                Vector3[] Planes(float a,float b,float far)=>new Vector3[]{
                    new(1,0,-a),new(-1,0,b),new(0,1,-front),new(0,-1,far)};
                var main=Planes(l,r,back);
                var extension=Planes(left,right,rear);
                Patch(l,left,front,back,main);
                Patch(right,r,front,back,main);
                Patch(left,right,front,back,main,extension);
                Patch(left,right,back,rear,extension);
            }
            if(!(eaves>=0 && float.IsFinite(eaves))) throw new ArgumentException("軒の出は0以上です");
            var outer=eaves>0?SetbackModifier.Apply(ring,-eaves,0):ring;
            Vector3 Rim(Vector2 v)=>new(v.x,y+(shape==RoofShape.Gable?rise*(1-Mathf.Abs(v.y-mid)/radius):0),v.y);
            void Side(Vector2 u,Vector2 v,Vector2 ou,Vector2 ov)
            {
                var a=Rim(u); var b=Rim(v);
                var c=new Vector3(ou.x,a.y,ou.y); var d=new Vector3(ov.x,b.y,ov.y);
                if(eaves>0)
                {
                    if(preview!=null)
                    {
                        preview(a+thickness,b+thickness,d+thickness);
                        preview(a+thickness,d+thickness,c+thickness);
                        return;
                    }
                    quad(a,c,d,b,true);
                    quad(a+thickness,b+thickness,d+thickness,c+thickness,false);
                }
                if(preview==null) quad(c,c+thickness,d+thickness,d,false);
            }
            for(int i=0;i<ring.Length;i++)
            {
                var a=ring[i]; var b=ring[(i+1)%ring.Length];
                if(shape==RoofShape.Gable && (a.y-mid)*(b.y-mid)<0)
                {
                    var m=Vector2.Lerp(a,b,(mid-a.y)/(b.y-a.y));
                    var o=Vector2.Lerp(outer[i],outer[(i+1)%ring.Length],(mid-a.y)/(b.y-a.y));
                    Side(a,m,outer[i],o); Side(m,b,o,outer[(i+1)%ring.Length]);
                }
                else Side(a,b,outer[i],outer[(i+1)%ring.Length]);
            }
        }
    }
}
