using System;
using UnityEngine;
namespace UnityCity
{
    [DisallowMultipleComponent,RequireComponent(typeof(BlockTransform))]
    public class ArrayModifier : LayoutModifier
    {
        [Min(1)] public int count=3;
        public Vector3 offset=Vector3.right,rotation,scale=Vector3.one;
        public Vector3 pivot;
        [Range(.1f,.18f)] public float maxPitch=.18f;
        public static System.Collections.Generic.IEnumerable<(int index,Vector3 start,Vector3 end)> Divide(Vector3 span,int count)
        {
            if(count<1 || count>LayoutTree.Limit) throw new ArgumentException("配列数が不正です");
            var delta=span/count;
            for(int i=0;i<count;i++) yield return (i,delta*i,delta*(i+1));
        }
        public static Matrix4x4 Step(int i,Vector3 offset,Vector3 rotation,Vector3 scale,Vector3 pivot)
        {
            var s=new Vector3(Mathf.Pow(scale.x,i),Mathf.Pow(scale.y,i),Mathf.Pow(scale.z,i));
            var m=Matrix4x4.TRS(offset*i+pivot,Quaternion.Euler(rotation*i),s)*Matrix4x4.Translate(-pivot);
            if(!(scale.x>0 && scale.y>0 && scale.z>0 && float.IsFinite(m.determinant) && m.determinant>1e-9f &&
                float.IsFinite(m.GetColumn(3).sqrMagnitude))) throw new ArgumentException("Array の移動量・回転・倍率が不正です");
            return i==0?Matrix4x4.identity:m;
        }
        public static int FitCount(float span,float maxPitch,int minimum)
        {
            if(!(span>0 && maxPitch>0 && minimum>0)) throw new ArgumentException("反復の全長・最大間隔・最小数を確認してください");
            int n=Mathf.Max(minimum,Mathf.CeilToInt(span/maxPitch));
            if(n>LayoutTree.Limit) throw new ArgumentException("反復数が上限を超えています");
            return n;
        }
    }
}
