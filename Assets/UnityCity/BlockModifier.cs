using System;
using System.Linq;
using UnityEngine;
using UnityCity.Roads;

namespace UnityCity
{
    public abstract class BlockModifier : MonoBehaviour
    {
        [Tooltip("小さい順に適用。同順位の排他的な指定はエラー")]
        public int priority;
        public Component Owner
        {
            get
            {
                for(var t=transform;t;t=t.parent)
                {
                    if(t.TryGetComponent<CityBlock>(out var block)) return block;
                    if(t.TryGetComponent<RoadNetwork>(out var network)) return network;
                }
                return null;
            }
        }

        public static T[] Collect<T>(Component owner) where T:BlockModifier =>
            owner.GetComponentsInChildren<T>().Where(m=>m.isActiveAndEnabled && m.Owner==owner)
                .OrderBy(m=>m.priority).ToArray();

        public static void CheckSlot(BlockModifier previous,BlockModifier next)
        {
            if(previous && previous.priority==next.priority)
                throw new ArgumentException($"{previous.name} / {next.name} の指定が競合しています。優先度を変更してください");
        }
    }

    public abstract class LayoutModifier : BlockModifier { }

    public abstract class BuildingModifier : BlockModifier
    {
        public abstract void Apply(ShellSettings settings,BlockDesign plan);
    }

    // Store values only. Reopening a scene must reproduce the last accepted mesh.
    [Serializable]
    public class ShellSettings
    {
        [NonSerialized] public BlockDesign contourPlan;
        [NonSerialized] public float contourScale=1;
        public bool customBands,customPillar,customEntrance,customLeaf;
        public System.Collections.Generic.List<PathFace> pathFaces=new();
        [NonSerialized] public System.Collections.Generic.List<PrefabPlacement> pathInstances=new();
        public System.Collections.Generic.List<LayoutPart> leafParts=new();
        public System.Collections.Generic.List<ContourPart> contours=new();
        public System.Collections.Generic.List<LayoutPart> parts=new();
        public System.Collections.Generic.List<PartMaskSet> partMasks=new();
        [NonSerialized] public System.Collections.Generic.Dictionary<BlockTransform,System.Collections.Generic.List<Bounds>> instances=new();
        public System.Collections.Generic.List<WallSpec> walls=new();
        public Vector2[] roofPath;
        public float roofDepth,eaves;
        public bool floorOff,roofOff,planarFloors,ceiling;
        public Color floorTint=Color.white,roofTint=Color.white;
        public bool customScatter;
        public System.Collections.Generic.List<ScatterPoint> points=new();
        [NonSerialized] public System.Collections.Generic.List<ScatterModifier> regions=new();
        public bool overrideRoof;
        public bool customAppearance;
        public AppearanceProfile appearance;
        [NonSerialized] public AppearanceModifier appearanceSource;
        public RoofShape roof;
        public RoofProfile profile,lower;
        [NonSerialized] public RoofModifier lowerSource;
        public System.Collections.Generic.List<FrontWindow> windows=new();
        public System.Collections.Generic.List<Bounds> exclusions=new();
        public System.Collections.Generic.List<VertexMask> masks=new();
        [NonSerialized] public RoofModifier roofSource;

        public static ShellSettings Capture(CityBlock owner,BlockDesign plan,bool sampleScatter=true)
        {
            var settings=new ShellSettings{contourPlan=plan};
            var layout=new LayoutTree(settings,plan);
            foreach(var m in BlockModifier.Collect<BuildingModifier>(owner))
            {
                if(m.GetComponentInParent<BlockShell>())
                    throw new ArgumentException("Modifier は Generated の外に置いてください");
                var wall=m.GetComponentInParent<WallGenerator>();
                if(wall && (!wall.enabled || !wall.GetComponent<BlockTransform>().enabled)) continue;
                if(BlockTransform.InLayout(m))
                {
                    if(!m.TryGetComponent<BlockTransform>(out _) || !(m is ExcludeModifier || m is OpeningModifier || m is VertexColorModifier))
                        throw new ArgumentException(m.name+" 反復内の Modifier は Block Transform 本体に Opening、Exclude または Vertex Color を指定してください");
                    continue;
                }
                int start=settings.windows.Count;
                m.Apply(settings,plan);
                if(m is OpeningModifier opening) layout.Windows(opening,start);
            }
            layout.Wall(owner);
            foreach(var g in owner.GetComponentsInChildren<BlockGenerator>(true))
            {
                if(g is not (FloorGenerator or RoofGenerator) || g.GetComponentInParent<CityBlock>()!=owner) continue;
                if(g.transform.parent!=owner.transform) throw new ArgumentException(g.name+" は CityBlock 直下に置いてください");
                var slot=new Bounds(Vector3.up*plan.Height/2,new Vector3(plan.width,plan.Height,plan.depth));
                new GeneratorContext(new LayoutRange(slot,g.GetComponent<BlockTransform>().tint),settings,0,0).Run(g);
            }
            foreach(var node in owner.GetComponentsInChildren<BlockTransform>())
            {
                if(node.Driven || !node.enabled || node.GetComponentInParent<CityBlock>()!=owner) continue;
                var parent=node.transform.parent;
                if(node.GetComponentInParent<FloorGenerator>() || node.GetComponentInParent<RoofGenerator>())
                    throw new ArgumentException(node.name+" 子の反復先は壁または開口を選択してください");
                if(node.GetComponentInParent<BlockShell>() || !parent ||
                    !(parent==owner.transform || parent.GetComponent<BlockTransform>() || parent.GetComponent<OpeningModifier>()))
                    throw new ArgumentException(node.name+" は建物、開口、または Block Transform の直下に置いてください");
            }
            if(sampleScatter && settings.regions.Count>0)
            {
                Physics.SyncTransforms();
                settings.customScatter=true;
                foreach(var region in settings.regions) region.Sample(settings,plan);
            }
            settings.windows.Sort((a,b)=>a.x.CompareTo(b.x));
            return settings;
        }
    }
}
