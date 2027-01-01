using System;
using System.Collections.Generic;
using UnityEngine;
namespace UnityCity
{
    [DisallowMultipleComponent,RequireComponent(typeof(BlockTransform))]
    public class EdgeLayoutGroup : LayoutModifier
    {
        [Min(.001f)] public float height=2;
        public Vector2 size=new(5,4);
        public Material material;
        public Vector2[] Path()=>new LayoutRange(new Bounds(Vector3.zero,size),Color.white).Contour(GetComponent<BlockTransform>());
        public static WallFrame[] Frames(Vector2[] path,float height)
        {
            var result=new WallFrame[path.Length];
            Vector3 XZ(Vector2 v)=>new(v.x,0,v.y);
            for(int i=0;i<path.Length;i++)
            {
                var a=XZ(path[i]); var b=XZ(path[(i+1)%path.Length]);
                result[i]=new WallFrame{origin=(a+b)/2,axis=(b-a).normalized,length=(b-a).magnitude,height=height};
            }
            return result;
        }
        public static IEnumerable<WallFrame> Walls(BlockDesign p)
        {
            var frames=Frames(PlanarShape.Footprint(p,0),p.Height);
            int[] order=p.wing switch { WingSide.Left=>new[]{0,1,2,5,4,3},WingSide.Right=>new[]{0,1,4,5,2,3},_=>new[]{0,1,2,3} };
            var ids=new[]{WallFace.Front,WallFace.Right,WallFace.Back,WallFace.Left,WallFace.Tip,WallFace.Return};
            for(int i=0;i<order.Length;i++)
            {
                var frame=frames[order[i]];
                frame.edge=ids[i];
                yield return frame;
            }
        }
    }
}
