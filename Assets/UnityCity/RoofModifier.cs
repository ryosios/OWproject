using System;
using UnityEngine;

namespace UnityCity
{
    public enum RoofFit { None,Fit,Clip,Extend }
    [Flags] public enum RoofWalls { Front=1,Right=2,Back=4,Left=8,All=15 }

    [Serializable] public struct RoofProfile
    {
        public RoofFit mode;
        public RoofWalls walls;
        public float offset,rise;
        public bool Targets(WallFace face)=>mode!=RoofFit.None && ((int)walls & (1<<(int)face))!=0;
        public float LowerTop(BlockDesign p,WallFace face,float x,float z)
        {
            if(!Targets(face) || p.LowerWidth<=0 || face==WallFace.Left) return p.Storey(0);
            float t=(p.Half(z)-x)/p.LowerWidth;
            if(t>1.0001f || t<-.0001f) return p.Storey(0);
            float h=p.Storey(0)+offset+rise*Mathf.Clamp01(t);
            return mode==RoofFit.Clip?Mathf.Min(h,p.Storey(0)):mode==RoofFit.Extend?Mathf.Max(h,p.Storey(0)):h;
        }
        public float Height(BlockDesign p,RoofShape shape,float z)=>
            p.Height+offset+(shape==RoofShape.Gable?rise*(1-Mathf.Abs(z)/(-p.Front)):0);
        public float Top(BlockDesign p,RoofShape shape,WallFace face,float z)
        {
            if(!Targets(face)) return p.Height;
            float h=Height(p,shape,z);
            return mode==RoofFit.Clip?Mathf.Min(h,p.Height):mode==RoofFit.Extend?Mathf.Max(h,p.Height):h;
        }
    }

    [AddComponentMenu("Unity City/Roof Modifier")]
    public class RoofModifier : BuildingModifier
    {
        [Tooltip("2階の後退部分だけを覆う片流れ下屋")]
        public bool lowerRoof;
        public RoofShape shape=RoofShape.Gable;
        public RoofProfile profile=new(){mode=RoofFit.Fit,walls=RoofWalls.All,offset=.08f,rise=1.62f};
        public override void Apply(ShellSettings settings,BlockDesign plan)
        {
            CheckSlot(lowerRoof?settings.lowerSource:settings.roofSource,this);
            if(!(profile.offset>=-.7f && profile.offset<=3 && profile.rise>=0 && profile.rise<=8))
                throw new ArgumentException(name+" 軒高補正は -0.7～3m、棟上げは 0～8m です");
            if(lowerRoof)
            {
                if(plan.LowerWidth<plan.WallOffset || plan.taper!=0)
                    throw new ArgumentException(name+" 下屋には矩形の2階建てで壁厚以上の後退が必要です");
                settings.lowerSource=this;
                settings.lower=profile;
                return;
            }
            settings.roofSource=this;
            settings.overrideRoof=true;
            settings.roof=shape;
            settings.profile=profile;
        }
    }
}
