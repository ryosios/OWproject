using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityCity
{
    public static class SiteSurvey
    {
        public struct Heights
        {
            public float high,low,threshold;
        }

        // Sutherland-Hodgman clipping keeps the original interpolated Y at each crossing.
        static List<Vector3> Clip(List<Vector3> source,Func<Vector3,float> inside)
        {
            var result=new List<Vector3>();
            if(source.Count==0) return result;
            var prev=source[source.Count-1];
            float d=inside(prev);
            foreach(var v in source)
            {
                float e=inside(v);
                if((d>=0)!=(e>=0)) result.Add(Vector3.Lerp(prev,v,d/(d-e)));
                if(e>=0) result.Add(v);
                prev=v; d=e;
            }
            return result;
        }

        public static Heights Measure(Transform plot,BlockDesign p,MeshFilter support)
        {
            p.Check();

            if (!support || !support.sharedMesh || !support.sharedMesh.isReadable || support.transform.IsChildOf(plot))
                throw new ArgumentException("別の読み取り可能な支持面Meshを指定してください");
            if (Vector3.Dot(plot.up,Vector3.up)<.99999f || plot.lossyScale!=Vector3.one)
                throw new ArgumentException("支持面計測には水平で等倍の建物が必要です");
            var mesh=support.sharedMesh;
            var v=mesh.vertices;
            var indices=mesh.triangles;
            for(int i=0;i<v.Length;i++) v[i]=plot.InverseTransformPoint(support.transform.TransformPoint(v[i]));
            var h=new Heights {high=float.NegativeInfinity,low=float.PositiveInfinity,threshold=float.NegativeInfinity};
            float area=0;
            for(int i=0;i<indices.Length;i+=3)
            {
                var a=v[indices[i]]; var b=v[indices[i+1]]; var c=v[indices[i+2]];
                var normal=Vector3.Cross(b-a,c-a);
                if (normal.y<=.000001f) continue;
                // Query the entrance directly. Opposing clips at the same X can
                // discard the entire zero-width slice through floating point error.
                var delta=new Vector3(p.entry-a.x,0,p.Front-a.z);
                float u=Vector3.Cross(delta,c-a).y/normal.y;
                float w=Vector3.Cross(b-a,delta).y/normal.y;
                if(u>=-1e-6f && w>=-1e-6f && u+w<=1.000001f)
                    h.threshold=Mathf.Max(h.threshold,a.y+u*(b.y-a.y)+w*(c.y-a.y));
                if(p.HasWing)
                {
                    var wing=Clip(new List<Vector3>{a,b,c},v=>v.z+p.Front);
                    wing=Clip(wing,v=>p.Rear-v.z);
                    wing=Clip(wing,v=>v.x-p.WingLeft);
                    wing=Clip(wing,v=>p.WingRight-v.x);
                    for(int j=1;j<wing.Count-1;j++)
                        area+=Vector3.Cross(wing[j]-wing[0],wing[j+1]-wing[0]).y*.5f;
                    foreach(var point in wing)
                    {
                        h.high=Mathf.Max(h.high,point.y);
                        h.low=Mathf.Min(h.low,point.y);
                    }
                }
                var poly=Clip(new List<Vector3>{a,b,c},x=>x.z-p.Front);
                poly=Clip(poly,x=>-p.Front-x.z);
                poly=Clip(poly,x=>p.Half(x.z)+x.x);
                poly=Clip(poly,x=>p.Half(x.z)-x.x);
                if (poly.Count<3) continue;
                for(int j=1;j<poly.Count-1;j++)
                    area+=Vector3.Cross(poly[j]-poly[0],poly[j+1]-poly[0]).y*.5f;
                foreach(var point in poly)
                {
                    h.high=Mathf.Max(h.high,point.y);
                    h.low=Mathf.Min(h.low,point.y);
                }
            }
            float expected=(p.width-p.taper)*p.depth+(p.HasWing?p.wingWidth*p.wingDepth:0);
            if(Mathf.Abs(area-expected)>.01f)
                throw new ArgumentException($"支持面に欠落または重複があります。実測 {area:F3}㎡、必要 {expected:F3}㎡");
            if(float.IsInfinity(h.threshold)) throw new ArgumentException("玄関位置に支持面がありません");
            return h;
        }

        public static Vector3 Opposite(Transform reference,float depth,float otherDepth,float gap,float along,float y)
        {
            if (!(gap>0) || Mathf.Abs(reference.forward.y)>.0001f) throw new ArgumentException("水平な基準辺と正の幅が必要です");
            var point=reference.position-reference.forward*((depth+otherDepth)/2+gap)+reference.right*along;
            point.y=y;
            return point;
        }
    }
}
