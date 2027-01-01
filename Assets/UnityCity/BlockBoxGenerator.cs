using UnityEngine;

namespace UnityCity
{
    [RequireComponent(typeof(BlockTransform)),DisallowMultipleComponent,AddComponentMenu("Unity City/Block Box Generator")]
    public class BlockBoxGenerator : BlockGenerator
    {
        public Color color=Color.white;
        public bool collision;
        public override void Generate(ShellSettings output,Bounds bounds,Color tint,int maskSet,float yaw)
        {
            output.parts.Add(new LayoutPart{bounds=bounds,color=color*tint,collision=collision,maskSet=maskSet,yaw=yaw});
        }
    }
}
