using System;
using System.Collections.Generic;
using UnityEngine;
namespace UnityCity
{
    [DisallowMultipleComponent,RequireComponent(typeof(BlockTransform))]
    public class ReferenceLayoutGroup : LayoutModifier
    {
        public MonoBehaviour source;
        [Min(1)] public int first=1;
        [Min(0)] public int last;
        public bool fitTarget;

        public IEnumerable<Bounds> Cells(Bounds target,Bounds original,int axis,List<Bounds> cells)
        {
            if(first<1 || last<0 || last>0 && last<first || original.size[axis]<=0)
                throw new ArgumentException(name+" の参照範囲が不正です");
            float scale=fitTarget?target.size[axis]/original.size[axis]:1;
            int end=last==0?cells.Count:Mathf.Min(last,cells.Count);
            for(int i=first-1;i<end;i++)
            {
                var pos=target.center;
                var size=target.size;
                pos[axis]=target.min[axis]+(cells[i].center[axis]-original.min[axis])*scale;
                size[axis]=cells[i].size[axis]*scale;
                yield return new Bounds(pos,size);
            }
        }
    }
}
