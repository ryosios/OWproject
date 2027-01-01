using System;
using UnityEngine;

namespace UnityCity
{
    public enum MaskChannel { R,G,B,A }
    public enum MaskBlend { Max,Min,Add,Multiply }
    public enum MaskSource { Ground,Corner,OpeningEdge,MaterialBoundary }
    [Serializable] public struct VertexMask
    {
        public MaskSource source;
        public MaskChannel channel;
        public MaskBlend blend;
        [Min(.001f)] public float width;
        [Range(0,1)] public float strength;

        public AnimationCurve falloff;

        public void Paint(ref Color color,Vector3 v,BlockDesign p,float edge=float.PositiveInfinity,float boundary=float.PositiveInfinity)
        {
            float distance=Mathf.Abs(v.y);
            if(source==MaskSource.Corner)
            {
                float z=v.z<0?p.Front:-p.Front;
                float x=v.x<0?-p.Half(z):p.Half(z)-p.Inset(v.y>3?1:0);
                distance=new Vector2(v.x-x,v.z-z).magnitude;
            }
            if(source==MaskSource.OpeningEdge) distance=edge;
            if(source==MaskSource.MaterialBoundary) distance=boundary;
            float t=Mathf.Clamp01(1-distance/width);
            float mask=t<=0?0:Mathf.Clamp01(falloff!=null && falloff.length>0?falloff.Evaluate(t):t)*strength;
            int i=(int)channel;
            float a=color[i];
            color[i]=Mathf.Clamp01(blend switch {
                MaskBlend.Max=>Mathf.Max(a,mask), MaskBlend.Min=>Mathf.Min(a,mask),
                MaskBlend.Add=>a+mask, _=>a*mask });
        }
    }

    [AddComponentMenu("Unity City/Vertex Color Modifier")]
    public class VertexColorModifier : BuildingModifier
    {
        public VertexMask mask=new(){channel=MaskChannel.G,width=.3f,strength=.8f};
        public override void Apply(ShellSettings settings,BlockDesign plan)
        {
            ValidateMask();
            settings.masks.Add(mask);
        }
        public void ValidateMask()
        {
            if(!(mask.width>0 && mask.strength>=0 && mask.strength<=1))
                throw new ArgumentException(name+" マスクの幅・強度が不正です");
        }
    }
}
