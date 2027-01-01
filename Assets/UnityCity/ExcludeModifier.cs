using System;
using UnityEngine;

namespace UnityCity
{
    [AddComponentMenu("Unity City/Exclude Modifier")]
    public class ExcludeModifier : BuildingModifier
    {
        public Vector3 offset;
        public Vector3 size=new(2,2,2);
        public override void Apply(ShellSettings settings,BlockDesign plan)
        {
            settings.exclusions.Add(Area());
        }
        public Bounds Area()
        {
            if(!(size.x>0 && size.y>0 && size.z>0)) throw new ArgumentException(name+" 除外範囲は正の寸法が必要です");
            var center=Owner.transform.InverseTransformPoint(transform.position)+offset;
            return new Bounds(center,size);
        }
        void OnDrawGizmosSelected()
        {
            if(!Owner || GetComponent<BlockTransform>()) return;
            var old=Gizmos.matrix;
            Gizmos.matrix=Owner.transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Owner.transform.InverseTransformPoint(transform.position)+offset,size);
            Gizmos.matrix=old;
        }
    }
}
