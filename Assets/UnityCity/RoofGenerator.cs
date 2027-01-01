using UnityEngine;
namespace UnityCity
{
    [AddComponentMenu("Unity City/Roof Generator")]
    public class RoofGenerator : BlockGenerator
    {
        public bool useContour;
        [Min(.001f)] public float thickness=.16f;
        [Min(0)] public float overhang;
        public float Thickness=>TryGetComponent<ExtrudeModifier>(out var mod) && mod.enabled?Mathf.Abs(mod.distance):thickness;
        public override void Generate(ShellSettings output,Bounds bounds,Color tint,int maskSet,float yaw)
        {
            output.roofOff=!isActiveAndEnabled || !GetComponent<BlockTransform>().enabled;
            output.roofTint=tint;
            if(output.roofOff || !useContour) return;
            if(!(Thickness>0 && float.IsFinite(Thickness))) throw new System.ArgumentException("屋根厚を正の値にしてください");
            var p=output.contourPlan;
            output.roofPath=PlanarShape.Footprint(p,p.Levels-1);
            output.roofDepth=Thickness;
            output.eaves=overhang;
        }
    }
}
