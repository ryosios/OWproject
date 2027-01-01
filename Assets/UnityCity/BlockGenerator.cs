using UnityEngine;

namespace UnityCity
{
    [RequireComponent(typeof(BlockTransform)),DisallowMultipleComponent]
    public abstract class BlockGenerator : MonoBehaviour,ISpatialGenerator
    {
        void ISpatialGenerator.Generate(in GeneratorContext context) =>
            Generate(context.shell,context.range.bounds,context.range.tint,context.maskSet,context.yaw);

        public abstract void Generate(ShellSettings output,Bounds bounds,Color color,int maskSet,float yaw);
    }
}
