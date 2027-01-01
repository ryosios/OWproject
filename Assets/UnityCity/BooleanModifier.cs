using UnityEngine;
namespace UnityCity
{
    [RequireComponent(typeof(BlockTransform))]
    [AddComponentMenu("Unity City/Boolean Modifier (Wall Difference)")]
    public class BooleanModifier : OpeningModifier
    {
        public ShapeOperation operation;
        [Tooltip("面の子として使う場合の演算対象。寸法は子の Block Transform で指定します")]
        public bool surfaceOperand;
    }
}
