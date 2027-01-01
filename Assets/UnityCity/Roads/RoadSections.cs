using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UnityCity.Roads
{
    public partial class RoadPlanner
    {
        internal Dictionary<string,BandSlot[]> sections=new();
        readonly List<Bounds> occupied=new();
        public readonly List<PrefabPlacement> placements=new();

        bool NearBridge(Track t,float s,float margin=0) =>
            plan.bridges.Any(b=>b.route==t.route.id && s>b.distance-b.run-2-margin && s<b.distance+2+margin);

        bool Reserved(Track t,float s,float margin,float bridgeMargin=0) =>
            t.cuts.Any(c=>s>=c.x-margin && s<=c.y+margin) || NearBridge(t,s,bridgeMargin);

        void Along(Track t,BandSlot[] bands,Pavement surface,SortedSet<float> stations)
        {
            foreach(var slot in bands)
            {
                if(slot.Width<=0) continue;
                var band=slot.source;
                var output=new PathOutput
                {
                    stations=stations,
                    quad=surface.Quad,
                    skip=s=>t.cuts.Any(c=>s>=c.x && s<=c.y),
                    place=(group,s,half,p,rotation,bounds)=>
                    {
                        if(Reserved(t,s,group.margin+half,half) || exclusions.Exists(b=>b.Intersects(bounds))) return;
                        if(occupied.Exists(b=>b.Intersects(bounds)))
                            warnings.Add(group.name+" 配置範囲が重なっています。間隔または占有範囲を確認してください");
                        occupied.Add(bounds);
                        placements.Add(new PrefabPlacement(group.Model,p,rotation));
                    }
                };
                var range=LayoutRange.Along(t,(s,x)=>Edge(t,s,x),slot.Width,slot.Center,slot.rise);
                new GeneratorContext(range,output).Run(band);
            }
        }
    }
}
