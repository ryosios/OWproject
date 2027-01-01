using System;
using UnityEngine;

namespace UnityCity
{
    // Coordinates are local to the owner. On a path Z is station, X is right and Y is up.
    public readonly struct LayoutRange
    {
        public readonly Bounds bounds;
        public readonly Color tint;
        public readonly SampledPath path;
        readonly Func<float,float,Vector3> sample;
        readonly float start,end;
        public float Start=>start;
        public float End=>end;
        public float Length=>end-start;

        public LayoutRange(Bounds bounds,Color tint)
        {
            this.bounds=bounds; this.tint=tint;
            path=null; sample=null; start=end=0;
        }
        LayoutRange(SampledPath path,Func<float,float,Vector3> sample,float start,float end,
            float lateral,float height,float width,Color tint)
        {
            this.path=path; this.sample=sample; this.start=start; this.end=end;
            bounds=new Bounds(new Vector3(lateral,height,(start+end)*.5f),new Vector3(width,0,end-start));
            this.tint=tint;
        }
        public static LayoutRange Along(SampledPath path,Func<float,float,Vector3> sample,float width=0,
            float lateral=0,float height=0) =>
            new LayoutRange(path,sample,0,path.Length,lateral,height,width,Color.white);

        // Polygon points stay relative to the slot centre. Mapping to the wall or floor is done by its generator.
        public Vector2[] Contour(BlockTransform node,float scale=1)
        {
            if(path!=null || !node) throw new ArgumentException("輪郭の解決には Block Transform が必要です");
            return SetbackModifier.Resolve(node,node.Path(bounds.size,scale));
        }

        public LayoutRange Child(BlockTransform node)
        {
            if(path!=null) throw new ArgumentException("経路の子には Path Transform を指定してください");
            var b=node.rect.Resolve(bounds);
            var tr=node.transform;
            b.center+=tr.localPosition;
            if(!float.IsFinite(b.center.sqrMagnitude) || tr.localScale!=Vector3.one ||
                Quaternion.Angle(tr.localRotation,Quaternion.identity)>.001f)
                throw new ArgumentException(node.name+" は等倍・回転なしで配置してください");
            return new LayoutRange(b,tint*node.tint);
        }

        public LayoutRange Child(PathTransform node)
        {
            float a=start+node.trimStart,b=end-node.trimEnd;
            var offset=(Vector2)bounds.center+new Vector2(node.lateral,node.height);
            if(path==null || !(node.trimStart>=0 && node.trimEnd>=0 && b-a>.0001f) ||
                !float.IsFinite(offset.sqrMagnitude))
                throw new ArgumentException(node.name+" 経路の残り長さとオフセットを確認してください");
            return new LayoutRange(path,sample,a,b,offset.x,offset.y,bounds.size.x,tint*node.tint);
        }

        public Vector3 Point(float station,float lateral)=>
            sample(station,bounds.center.x+lateral)+Vector3.up*bounds.center.y;
    }
}
