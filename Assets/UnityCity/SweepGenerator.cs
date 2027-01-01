using UnityEngine;
using System;
namespace UnityCity
{
    public class SweepGenerator : BlockModifier,ISpatialGenerator
    {
        [Tooltip("基準線からの横位置と高さ (m)。順に結んで帯を生成")]
        public Vector2[] profile={new(-.05f,.015f),new(.05f,.015f)};
        public Color color=Color.white;
        public bool collision;

        public void Generate(in GeneratorContext context)
        {
            var range=context.range;
            var output=context.output;
            range.path.Sweep(this,output.stations,range.Point,
                (a,b,c,d,color,physical)=>output.quad(a,b,c,d,color*range.tint,physical),
                output.skip,range.Start,range.End);
        }

        public void Segment(Func<float,Vector3> start,Func<float,Vector3> end,
            Action<Vector3,Vector3,Vector3,Vector3,Color,bool> quad)
        {
            if(profile==null || profile.Length<2) throw new ArgumentException(name+" 断面には2点以上必要です");
            Vector3 Point(Func<float,Vector3> edge,Vector2 p)=>edge(p.x)+Vector3.up*p.y;
            for(int i=1;i<profile.Length;i++)
            {
                var a=profile[i-1];var b=profile[i];
                if(a==b || !float.IsFinite(a.sqrMagnitude+b.sqrMagnitude))
                    throw new ArgumentException(name+" 断面の座標または重複を確認してください");
                quad(Point(start,a),Point(end,a),Point(end,b),Point(start,b),color,collision);
            }
        }
    }
}
