using System;
using UnityEngine;

namespace UnityCity
{
    [DisallowMultipleComponent]
    public sealed class BuildingDefinition : MonoBehaviour
    {
        [SerializeField, HideInInspector] string buildingId;
        [SerializeField, HideInInspector] Vector3 size = new Vector3(12, 3, 8);
        [SerializeField, HideInInspector] Transform[] parts = new Transform[7];

        public string Id => buildingId;
        public Vector3 Size => size;
        public Transform Part(int index) => parts[index];

        public void Initialize()
        {
            if (!string.IsNullOrEmpty(buildingId)) throw new InvalidOperationException();
            buildingId = Guid.NewGuid().ToString("N");
        }

        public void Apply(Vector3 dimensions, Bounds[] plan, Transform[] targets)
        {
            size = dimensions;
            parts = targets;
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].SetLocalPositionAndRotation(plan[i].center,
                    i < 4 ? BlockLayout.Rotation(i) : Quaternion.identity);
                parts[i].localScale = plan[i].size;
            }
        }
    }
}
