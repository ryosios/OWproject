using UnityEngine;
namespace UnityCity
{
    public enum FacadeSlot { Pillar,Entrance,DoorLeaf,WindowDetails }
    [RequireComponent(typeof(BlockTransform)),DisallowMultipleComponent]
    public class FacadeAnchor : LayoutModifier
    {
        public FacadeSlot slot;
        [Tooltip("Window Details の上端をアーチの頂点まで伸ばします")]
        public bool includeCrown;
    }
}
