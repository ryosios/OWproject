using System;
using System.Collections.Generic;
using UnityEngine;
namespace UnityCity
{
    public enum BlockShape { Inherit,Rectangle,Arch,Footprint,Polygon,Circle,Reference }
    [Serializable] public class ContourPart
    {
        public Vector3[] inner,outer;
        public Matrix4x4 placement;
        public Vector3 extrusion;
        public PlanarShape surface;
        public Vector3 origin,x,y,z;
        public float distance;
        public Color color;
    }
    public static class ContourGeometry
    {
        public const int Samples=12;
        public static float Cos(int i)=>Mathf.Cos(i*Mathf.PI/Samples);
        public static BlockShape Shape(BlockTransform b)
        {
            for(Transform t=b.Source().transform;t;t=t.parent)
            {
                if(t.TryGetComponent<BlockTransform>(out var n) && n.shape!=BlockShape.Inherit) return n.shape;
                if(t.TryGetComponent<OpeningModifier>(out var o)) return o.arch?BlockShape.Arch:BlockShape.Rectangle;
                if(t.GetComponent<WallGenerator>()) break;
            }
            return BlockShape.Rectangle;
        }
        public static Vector2[] Offset(Vector2[] path,float d)
        {
            int n=path.Length;
            var result=new Vector2[n];
            for(int i=0;i<n;i++)
            {
                var a=(path[i]-path[(i+n-1)%n]).normalized;
                var b=(path[(i+1)%n]-path[i]).normalized;
                result[i]=path[i]-Vector2.Perpendicular(a+b)*(d/(1+Vector2.Dot(a,b)));
            }
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n;
                if(!(Vector2.Dot(result[j]-result[i],path[j]-path[i])>0))
                    throw new ArgumentException("オフセットで輪郭が潰れます");
            }
            return result;
        }
        public static void Emit(BlockGenerator g,ShellSettings s,Bounds box,Color color,float yaw,float width,float depth)
        {
            bool profile=g is ProfileGenerator;
            if(profile && !(width>0 && depth>0)) throw new ArgumentException("断面寸法が不正です");
            var shape=Shape(g.GetComponent<BlockTransform>());
            float offset=0,normal=0;
            if(g.TryGetComponent<OffsetModifier>(out var m) && m.enabled) { offset=m.contour; normal=m.normal; }
            var p=s.contourPlan;
            void Add(Vector2[] points,Vector3 origin,Vector3 x,Vector3 y,Vector3 z)
            {
                Vector3[] Ring(float d)=>Array.ConvertAll(Offset(points,d),v=>origin+x*v.x+y*v.y+z*normal);
                s.contours.Add(new ContourPart{inner=Ring(offset),outer=profile?Ring(offset+width):null,
                    extrusion=z*depth,color=color});
            }
            if(shape==BlockShape.Footprint)
            {
                if(g is not ProfileGenerator band) throw new ArgumentException("外周帯は Profile Generator を指定してください");
                s.customBands=true;
                for(int i=0;i<p.Levels;i++)
                {
                    var path=PlanarShape.Footprint(p,i);
                    foreach(float h in band.floorOffsets) Add(path,Vector3.up*(p.Base(i+1)+h),Vector3.right,Vector3.forward,Vector3.up);
                }
                return;
            }
            var node=g.GetComponent<BlockTransform>();
            var range=new LayoutRange(box,color);
            var pts=range.Contour(node,s.contourScale);
            var q=Quaternion.Euler(0,yaw,0);
            Add(pts,box.center,q*Vector3.right,Vector3.up,q*Vector3.back);
            if(!profile)
            {
                var part=s.contours[s.contours.Count-1];
                part.surface=SurfaceGenerator.ResolveContour(node,range,pts,s.contourScale,offset);
                part.origin=box.center+q*Vector3.back*normal;
                part.x=q*Vector3.right; part.y=Vector3.up; part.z=q*Vector3.forward;
                part.distance=SurfaceGenerator.Depth(node);
            }
        }
    }
    public partial class ShellGeometry
    {
        void Contours()
        {
            foreach(var part in rules.contours)
            {
                int start=vertices.Count,face=faces.Count,collider=solid.Count;
                EmitContour(part);
                ApplyPlacement(part.placement,start,face,collider);
            }
        }
        void EmitContour(ContourPart part)
        {
                if(part.surface?.points?.Length>=3)
                {
                    Vector3 Map(Vector3 a)=>part.origin+part.x*a.x+part.y*a.y+part.z*a.z;
                    part.surface.Extrude(part.distance,(a,b,c,d)=>Quad(Map(a),Map(b),Map(c),Map(d),part.color,part.distance!=0));
                    return;
                }
                var ring=part.inner;
                var v=part.extrusion;
                for(int i=0;i<ring.Length;i++)
                {
                    int j=(i+1)%ring.Length;
                    var a=ring[i]; var b=ring[j];
                    if(part.outer==null || part.outer.Length==0)
                    {
                        if(i==0 || j==0) continue;
                        Quad(ring[0],b,a,a,part.color,false);
                        Quad(ring[0],a,b,b,part.color,false);
                        continue;
                    }
                    var c=part.outer[j]; var d=part.outer[i];
                    Quad(a,d,c,b,part.color,false);
                    Quad(a+v,b+v,c+v,d+v,part.color,false);
                    Quad(d,d+v,c+v,c,part.color,false);
                    Quad(a,b,b+v,a+v,part.color,false);
                }
        }
    }
}
