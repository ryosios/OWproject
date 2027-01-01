using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityCity
{
    // Stations measure horizontal travel. The last sample of a ring repeats its first.
    public class SampledPath
    {
        public readonly List<Vector3> samples=new();
        public readonly List<float> distances=new();
        public bool Closed {get; private set;}
        public float Length=>distances[distances.Count-1];

        public static SampledPath Ring(Vector2[] vertices,float height)
        {
            if(vertices==null || vertices.Length<3) throw new ArgumentException("輪郭には3点以上必要です");
            var path=new SampledPath{Closed=true};
            float length=0;
            for(int i=0;i<=vertices.Length;i++)
            {
                var v=vertices[i%vertices.Length];
                if(i>0)
                {
                    float d=Vector2.Distance(vertices[i-1],v);
                    if(!(d>.0001f && float.IsFinite(d))) throw new ArgumentException("輪郭の辺が不正です");
                    length+=d;
                }
                path.samples.Add(new Vector3(v.x,height,v.y));
                path.distances.Add(length);
            }
            return path;
        }

        float Station(float s)=>Closed && (s<0 || s>Length)?Mathf.Repeat(s,Length):Mathf.Clamp(s,0,Length);
        public Vector3 At(float s)
        {
            s=Station(s);
            int i=distances.BinarySearch(s);
            if(i>=0) return samples[i];
            i=~i;
            return Vector3.Lerp(samples[i-1],samples[i],Mathf.InverseLerp(distances[i-1],distances[i],s));
        }
        public Vector3 Direction(float s)
        {
            var d=At(s+.05f)-At(s-.05f);
            d.y=0;
            return d.normalized;
        }

        // Intersect offset lines at corners, including the closing seam.
        public Vector3 Offset(float s,float lateral)
        {
            s=Station(s);
            int i=distances.BinarySearch(s);
            if(!Closed || i<0) return At(s)+Vector3.Cross(Vector3.up,Direction(s))*lateral;
            int n=samples.Count-1;
            i%=n;
            var incoming=(samples[i]-samples[(i+n-1)%n]).normalized;
            var outgoing=(samples[i+1]-samples[i]).normalized;
            float divisor=1+Vector3.Dot(incoming,outgoing);
            if(divisor<.001f) throw new ArgumentException("輪郭が折り返しています");
            return samples[i]+Vector3.Cross(Vector3.up,incoming+outgoing)*(lateral/divisor);
        }

        public IEnumerable<(float station,float half,Vector3 point,Quaternion rotation,Bounds bounds)> Place(
            PathLayoutGroup group,Func<float,float,Vector3> point,float start=0,float? limit=null)
        {
            var model=group.Model;
            if(!model || model.scene.IsValid()) throw new ArgumentException(group.name+" Project の Prefab を指定してください");
            var clearance=group.Clearance;
            float end=limit??Length;
            foreach(float local in group.Stations(end-start))
            {
                float s=start+local;
                var forward=Direction(s);
                var rotation=Quaternion.LookRotation(forward)*Quaternion.Euler(0,group.yaw,0);
                var x=rotation*Vector3.right*clearance.x;
                var z=rotation*Vector3.forward*clearance.z;
                float half=(Mathf.Abs(Vector3.Dot(x,forward))+Mathf.Abs(Vector3.Dot(z,forward)))*.5f;
                float margin=group.margin+half;
                if(local<margin || s>end-margin || (Closed && distances.Exists(d=>Mathf.Abs(d-s)<margin))) continue;
                var p=point(s,group.lateral)+Vector3.up*group.height;
                Vector3 Abs(Vector3 v)=>new(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z));
                var bounds=new Bounds(p+Vector3.up*clearance.y*.5f,Abs(x)+Abs(z)+Vector3.up*clearance.y);
                yield return (s,half,p,rotation,bounds);
            }
        }

        public void Sweep(SweepGenerator sweep,IEnumerable<float> stations,Func<float,float,Vector3> point,
            Action<Vector3,Vector3,Vector3,Vector3,Color,bool> quad,Predicate<float> skip=null,float from=0,float? limit=null)
        {
            float start=from;
            foreach(float station in stations)
            {
                if(station<=from) continue;
                float end=Mathf.Min(limit??Length,station);
                if(end>start+.0001f && !(skip?.Invoke((start+end)*.5f)??false))
                    sweep.Segment(x=>point(start,x),x=>point(end,x),quad);
                start=end;
                if(start>=(limit??Length)) break;
            }
        }
    }
}
