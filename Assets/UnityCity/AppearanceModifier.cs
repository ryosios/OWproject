using System;
using UnityEngine;

namespace UnityCity
{
    public enum SurfaceEffect { Unused,Rust,Dirt,Peeling,Dust }
    [Serializable] public struct AppearanceProfile
    {
        public Color tint;
        [Range(0,2)] public float brightness,saturation,contrast;
        [Range(0,1)] public float fade,age;
        public SurfaceEffect red,green,blue,alpha;
        [Range(0,1)] public float rust,dirt,peeling,dust;
        public bool allowRust;
        public int seed;
        public static AppearanceProfile Default=>new AppearanceProfile{
            tint=Color.white,brightness=1,saturation=1,contrast=1,age=1,allowRust=true,
            rust=1,dirt=1,peeling=1,dust=1,red=SurfaceEffect.Rust,green=SurfaceEffect.Dirt,
            blue=SurfaceEffect.Peeling,alpha=SurfaceEffect.Dust};

        public Color Tone(Color source)
        {
            var c=source*tint;
            var gray=Color.white*c.grayscale;
            c=Color.LerpUnclamped(gray,c,saturation);
            c=(c-Color.gray)*contrast+Color.gray;
            c=Color.Lerp(c,Color.white,fade*age)*brightness;
            c.a=source.a;
            return c;
        }

        public Vector4 Effects(Color raw)
        {
            var mapped=Vector4.zero;
            void Add(SurfaceEffect effect,float value)
            {
                if(effect==SurfaceEffect.Unused) return;
                int i=(int)effect-1;
                mapped[i]=Mathf.Max(mapped[i],value);
            }
            Add(red,raw.r); Add(green,raw.g); Add(blue,raw.b); Add(alpha,raw.a);
            return Vector4.Scale(mapped,new Vector4(allowRust?rust:0,dirt,peeling,dust))*age;
        }
    }

    [AddComponentMenu("Unity City/Appearance Modifier")]
    public class AppearanceModifier : BuildingModifier
    {
        public AppearanceProfile profile=AppearanceProfile.Default;
        public override void Apply(ShellSettings settings,BlockDesign plan)
        {
            CheckSlot(settings.appearanceSource,this);
            settings.appearanceSource=this;
            settings.customAppearance=true;
            settings.appearance=profile;
        }
    }
}
