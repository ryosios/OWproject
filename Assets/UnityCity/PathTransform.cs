using UnityEngine;

namespace UnityCity
{
    [DisallowMultipleComponent,AddComponentMenu("Unity City/Path Transform")]
    public class PathTransform : BlockModifier
    {
        [Min(0)] public float trimStart,trimEnd;
        public float lateral,height;
        public Color tint=Color.white;
    }
}
