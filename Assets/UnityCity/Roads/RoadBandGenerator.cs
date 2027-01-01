using UnityEngine;
namespace UnityCity.Roads
{
    public enum RoadBand { Left, Lane, Right, Median, Cycle, Planting, Gutter, Custom }
    [DisallowMultipleComponent]
    public class RoadBandGenerator : BlockModifier,ISpatialGenerator
    {
        public void Generate(in GeneratorContext context)=>context.GeneratePathChildren(this);
        public RoadBand band;
        [Min(0)] public float width=1.5f;
        public bool overrideColor;
        public Color color=Color.white;
    }
}
