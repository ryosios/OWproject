using UnityEngine;

namespace UnityCity
{
    // Owner-local pose, with the model origin at the centre of its supporting surface.
    public readonly struct PrefabPlacement
    {
        public readonly GameObject prefab;
        public readonly Vector3 point;
        public readonly Quaternion rotation;
        public PrefabPlacement(GameObject prefab,Vector3 point,Quaternion rotation)
        {
            this.prefab=prefab;
            this.point=point;
            this.rotation=rotation;
        }
        public void Apply(Transform target)
        {
            target.SetLocalPositionAndRotation(point,rotation);
        }
    }
}
