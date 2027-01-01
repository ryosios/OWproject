using UnityEngine;
namespace UnityCity
{
    [RequireComponent(typeof(BlockTransform)),DisallowMultipleComponent]
    public class OffsetModifier : BlockModifier
    {
        public float contour,normal;
    }
}
