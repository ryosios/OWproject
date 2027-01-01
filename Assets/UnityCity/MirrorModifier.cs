using UnityEngine;
namespace UnityCity
{
    [DisallowMultipleComponent,RequireComponent(typeof(BlockTransform))]
    public class MirrorModifier : LayoutModifier
    {
        public LayoutAxis axis;
        public float offset;
        public bool keepOriginal=true;
        public Matrix4x4 Reflection(Vector3 center)
        {
            int k=(int)axis;
            var m=Matrix4x4.identity;
            m[k,k]=-1;
            m[k,3]=2*(center[k]+offset);
            return m;
        }
    }
}
