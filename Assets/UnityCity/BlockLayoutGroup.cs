using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityCity
{
    public enum LayoutAxis { X,Y,Z }
    public enum Distribution { Children,FixedCount,FixedPitch,AutoFit,Storeys,Elements }

    [RequireComponent(typeof(BlockTransform)),DisallowMultipleComponent,AddComponentMenu("Unity City/Block Layout Group")]
    public class BlockLayoutGroup : LayoutModifier
    {
        public LayoutAxis axis;
        public Distribution mode=Distribution.Children;
        [Min(1)] public int count=3;
        [Min(.001f)] public float pitch=.15f;
        [Min(0)] public float padding,gap;
        [Tooltip("固定ピッチ時の部材幅。余りは両端に振り分けます")]
        [Min(.001f)] public float thickness=.04f;
        public bool reverse;
        [Min(1)] public int firstFloor=1;
        [Min(0)] public int lastFloor;

        public IEnumerable<Bounds> Slots(Bounds parent,int children)
        {
            if(children==0) yield break;
            int k=(int)axis;
            float span=parent.size[k]-padding*2;
            if(!(span>0 && padding>=0 && gap>=0 && pitch>=.001f && thickness>=.001f))
                throw new ArgumentException(name+" の有効寸法・余白・間隔を確認してください");
            bool fixedPitch=mode==Distribution.FixedPitch;
            if(fixedPitch && (thickness>span || thickness>pitch))
                throw new ArgumentException(name+" の部材幅が配置幅またはピッチを超えています");
            int n=mode switch {
                Distribution.Children=>children,
                Distribution.FixedCount=>count,
                Distribution.FixedPitch=>1+Mathf.FloorToInt((span-thickness)/pitch+.00001f),
                _=>Mathf.Max(1,Mathf.FloorToInt((span+gap)/(pitch+gap)+.00001f)) };
            if(n<1 || n>LayoutTree.Limit) throw new ArgumentException(name+" の反復数が範囲外です");
            float width=fixedPitch?thickness:(span-gap*(n-1))/n;
            if(!(width>.0001f)) throw new ArgumentException(name+" の隙間が大きすぎます");
            var size=parent.size;
            size[k]=width;
            for(int i=0;i<n;i++)
            {
                var center=parent.center;
                center[k]+=(reverse?-1:1)*(i-(n-1)*.5f)*(fixedPitch?pitch:width+gap);
                yield return new Bounds(center,size);
            }
        }
    }
}
