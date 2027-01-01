using System;
using UnityEngine;

namespace UnityCity
{
    [AddComponentMenu("Unity City/Block Cylinder Generator")]
    public class BlockCylinderGenerator : BlockGenerator
    {
        [Range(3,32)] public int sides=10;
        public Color color=Color.white;
        public bool collision;
        public override void Generate(ShellSettings output,Bounds bounds,Color tint,int maskSet,float yaw)
        {
            if(sides<3 || sides>32) throw new ArgumentException(name+" 分割数は3〜32です");
            output.parts.Add(new LayoutPart{bounds=bounds,color=color*tint,collision=collision,
                maskSet=maskSet,yaw=yaw,sides=sides});
        }
    }

    public partial class ShellGeometry
    {
        void Cylinder(LayoutPart part)
        {
            var e=part.bounds.extents;
            var rotation=Quaternion.Euler(0,part.yaw,0);
            var bottom=part.bounds.center-Y*e.y;
            var up=Y*e.y*2;
            var top=bottom+up;
            Vector3 Rim(int i)
            {
                float angle=(i%part.sides)*2*Mathf.PI/part.sides;
                return bottom+rotation*new Vector3(e.x*Mathf.Cos(angle),0,e.z*Mathf.Sin(angle));
            }
            for(int i=0;i<part.sides;i++)
            {
                var a=Rim(i);
                var b=Rim(i+1);
                Quad(a,a+up,b+up,b,part.color,part.collision);
                Quad(bottom,a,b,b,part.color,part.collision);
                Quad(top,b+up,a+up,a+up,part.color,part.collision);
            }
        }
    }
}
