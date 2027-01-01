using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityCity
{
    [Serializable]
    public struct Placement
    {
        public string placementId, assetId, parentId, surfaceId, materialId;
        public Vector3 position;
        public float yaw, rust, dirt;
        public bool locked, protectPose, protectMaterial;

        public Quaternion Rotation => Quaternion.Euler(0, yaw, 0);
        public bool SamePose(Placement p) => (parentId ?? "") == (p.parentId ?? "") &&
            surfaceId == p.surfaceId && position.Equals(p.position) && yaw == p.yaw;
        public bool SameFinish(Placement p) => materialId == p.materialId && rust == p.rust && dirt == p.dirt;
    }

    public class InteriorLayout : ScriptableObject
    {
        public string buildingId;
        public int revision;
        public List<Placement> rows = new List<Placement>();
    }
}
