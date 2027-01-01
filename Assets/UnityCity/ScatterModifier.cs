using System;
using UnityEngine;

namespace UnityCity
{
    public enum ScatterZone { Area,Border,Column }
    [Serializable] public struct ScatterPoint
    {
        public Vector3 center,normal;
        public float spacing;
        public float radius,height;
        public Color color;
    }

    [AddComponentMenu("Unity City/Scatter Modifier")]
    public class ScatterModifier : BuildingModifier
    {
        public ScatterZone zone;
        public Collider support;
        public Vector2 size=new(3,2);
        public float border=.4f;
        [Range(.1f,5)] public float spacing=.4f;
        [Range(0,1)] public float density=.65f;
        [Range(0,80)] public float slopeLimit=30;
        [Range(.01f,1)] public float maxDrop=.25f;
        public bool alignNormal=true;
        public float groundOffset;
        public int seed=13;
        public Color color=new(.26f,.43f,.22f);

        public override void Apply(ShellSettings settings,BlockDesign plan)
        {
            if(!support || !support.enabled || !support.gameObject.activeInHierarchy ||
                support.transform.IsChildOf(Owner.transform))
                throw new ArgumentException(name+" 独立した有効な支持面 Collider を指定してください");
            if(!(size.x>0 && size.y>0 && spacing>=.1f && size.x*size.y/(spacing*spacing)<20000 &&
                size.x<=100 && size.y<=100 && maxDrop>0))
                throw new ArgumentException(name+" 散布範囲・間隔・接地距離を確認してください");
            settings.regions.Add(this);
        }

        public void Sample(ShellSettings settings,BlockDesign p)
        {
            var root=Owner.transform;
            var center=root.InverseTransformPoint(transform.position);
            if(zone==ScatterZone.Column) center=new Vector3(p.Column,0,p.Front-.22f);
            // The jitter is bounded so even neighbouring cells stay at least spacing apart.
            float step=spacing*1.4f;
            var half=size*.5f;
            int x0=Mathf.FloorToInt((center.x-half.x)/step),x1=Mathf.CeilToInt((center.x+half.x)/step);
            int z0=Mathf.FloorToInt((center.z-half.y)/step),z1=Mathf.CeilToInt((center.z+half.y)/step);
            var grid=new System.Collections.Generic.Dictionary<Vector2Int,System.Collections.Generic.List<ScatterPoint>>();
            float cell=spacing;
            foreach(var pt in settings.points) cell=Mathf.Max(cell,pt.spacing);
            Vector2Int Cell(Vector3 v)=>new(Mathf.FloorToInt(v.x/cell),Mathf.FloorToInt(v.z/cell));
            void Index(ScatterPoint entry)
            {
                var id=Cell(entry.center);
                if(!grid.TryGetValue(id,out var list)) grid.Add(id,list=new());
                list.Add(entry);
            }
            foreach(var pt in settings.points) Index(pt);
            bool Occupied(Vector3 v)
            {
                var centerCell=Cell(v);
                for(int a=-1;a<=1;a++)
                for(int b=-1;b<=1;b++)
                {
                    if(!grid.TryGetValue(centerCell+new Vector2Int(a,b),out var list)) continue;
                    foreach(var other in list)
                    {
                        float min=Mathf.Max(spacing,other.spacing);
                        if((other.center-v).sqrMagnitude<min*min) return true;
                    }
                }
                return false;
            }
            var owner=(CityBlock)Owner;
            int key=seed;
            foreach(char ch in owner.buildingId??"") key=unchecked(key*31+ch);
            for(int i=x0;i<=x1;i++)
            for(int j=z0;j<=z1;j++)
            {
                var random=new System.Random(unchecked(key^(i*73856093)^(j*19349663)));
                float Next()=>(float)random.NextDouble();
                if(Next()>=density) continue;
                float x=step*i+(Next()-.5f)*spacing*.38f,z=step*j+(Next()-.5f)*spacing*.38f;
                float edge=Mathf.Min(half.x-Mathf.Abs(x-center.x),half.y-Mathf.Abs(z-center.z));
                if(edge<0 || (zone==ScatterZone.Border && edge>border)) continue;
                float r=Mathf.Min(.13f,spacing*.3f);
                if(p.HasWing && z>=-p.Front-r && z<=p.Rear+r && x>=p.WingLeft-r && x<=p.WingRight+r) continue;
                if(z>=p.Front-r && z<=-p.Front+r && Mathf.Abs(x)<=p.Half(z)+r) continue;
                if(Mathf.Abs(x-p.entry)<1.25f+r && Mathf.Abs(z-p.Front)<1.5f+r) continue;
                var origin=root.TransformPoint(new Vector3(x,center.y+maxDrop,z));
                if(!support.Raycast(new Ray(origin,-root.up),out var hit,2*maxDrop) ||
                   Vector3.Angle(root.up,hit.normal)>slopeLimit) continue;
                var point=root.InverseTransformPoint(hit.point)+Vector3.up*groundOffset;
                float h=zone==ScatterZone.Column?r:.12f+Next()*.34f;
                var bounds=new Bounds(point+Vector3.up*h*.5f,new Vector3(2*r,h,2*r));
                if(settings.exclusions.Exists(b=>b.Intersects(bounds))) continue;
                if(Occupied(point)) continue;
                settings.points.Add(new ScatterPoint{center=point,spacing=spacing,normal=alignNormal?
                    root.InverseTransformDirection(hit.normal):Vector3.up,radius=r,height=h,color=color});
                Index(settings.points[settings.points.Count-1]);
            }
        }
    }
}
