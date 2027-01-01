using System;
using System.Linq;
using UnityEngine;

namespace UnityCity
{
    [DisallowMultipleComponent]
    public class FootprintPath : BuildingModifier
    {
        [Min(1)] public int floor=1;
        public float height;

        public SampledPath Resolve(BlockDesign plan)
        {
            if(floor<1 || floor>plan.Levels || !float.IsFinite(height))
                throw new ArgumentException(name+" 対象階と高さを確認してください");
            return SampledPath.Ring(PlanarShape.Footprint(plan,floor-1),plan.Base(floor-1)+height);
        }

        public override void Apply(ShellSettings settings,BlockDesign plan)
        {
            if(!transform.parent || !transform.parent.GetComponent<CityBlock>())
                throw new ArgumentException(name+" は CityBlock 直下に置いてください");
            var ring=Resolve(plan);
            var excluded=Collect<ExcludeModifier>(Owner).Where(e=>!e.GetComponent<BlockTransform>()).Select(e=>e.Area()).ToArray();
            var output=new PathOutput
            {
                stations=ring.distances,
                place=(group,s,half,point,rotation,bounds)=>
                {
                    if(!excluded.Any(b=>b.Intersects(bounds)))
                        settings.pathInstances.Add(new PrefabPlacement(group.Model,point,rotation));
                },
                quad=(a,b,c,d,tint,physical)=>settings.pathFaces.Add(
                    new PathFace{a=a,b=b,c=c,d=d,color=tint,collision=physical})
            };
            new GeneratorContext(LayoutRange.Along(ring,ring.Offset),output).GeneratePathChildren(this);
        }
    }

    [Serializable]
    public struct PathFace
    {
        public Vector3 a,b,c,d;
        public Color color;
        public bool collision;
    }
}
