using System;
using UnityEngine;
namespace UnityCity
{
    [DisallowMultipleComponent]
    public class SetbackModifier : LayoutModifier
    {
        [Min(0)] public float distance=.5f;
        [Tooltip("独立輪郭の辺番号。0 は全周、1 は最初の辺。")]
        [Min(0)] public int edge;
        public static Vector2[] Apply(Vector2[] path,float distance,int edge)
        {
            var v=PlanarShape.Validate(path);
            if(!float.IsFinite(distance) || edge<0 || edge>v.Length) throw new ArgumentException("後退距離または辺番号が不正です");
            if(distance==0) return v;
            if(edge==0) return PlanarShape.Validate(ContourGeometry.Offset(v,-distance));
            int i=edge-1,j=edge%v.Length;
            var n=Vector2.Perpendicular(v[j]-v[i]).normalized;
            Vector2 Move(int k,int next)
            {
                var d=v[next]-v[k];
                float dot=Vector2.Dot(n,d);
                if(Mathf.Abs(dot)<.00001f || distance/dot>=1) throw new ArgumentException("後退で隣の辺が消えます");
                return v[k]+d*(distance/dot);
            }
            var a=Move(i,(i+v.Length-1)%v.Length);
            var b=Move(j,(j+1)%v.Length);
            if(Vector2.Dot(b-a,v[j]-v[i])<=0) throw new ArgumentException("後退で辺が反転します");
            v[i]=a; v[j]=b;
            return PlanarShape.Validate(v);
        }
        public static Vector2[] Resolve(Component owner,Vector2[] path)
        {
            if(!owner.TryGetComponent<SetbackModifier>(out var mod) || !mod.enabled) return path;
            if(!(mod.distance>=0)) throw new ArgumentException("後退距離は0以上です");
            return Apply(path,mod.distance,mod.edge);
        }
    }
}
