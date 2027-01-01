using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace UnityCity.Roads
{
    public readonly struct BandSlot
    {
        public readonly RoadBandGenerator source;
        public readonly float left,right,rise;
        public float Center=>(left+right)*.5f;
        public float Width=>right-left;
        public BandSlot(RoadBandGenerator source,float left,float right,float rise)
        {
            this.source=source; this.left=left; this.right=right; this.rise=rise;
        }
    }

    [DisallowMultipleComponent]
    public class RoadSectionLayoutGroup : BlockModifier
    {
        [HideInInspector] public string routeId;
        [HideInInspector] public bool custom;
        [Min(0),Tooltip("自由断面の全幅 (m)。0 は各帯の希望幅の合計")] public float totalWidth;

        public RoadBandGenerator[] Bands()
        {
            var bands=GetComponentsInChildren<RoadBandGenerator>()
                .Where(b=>b.enabled && b.GetComponentInParent<RoadSectionLayoutGroup>()==this).ToArray();
            if(custom) return bands;
            bands=bands.OrderBy(b=>b.band).ToArray();
            if(bands.Length!=3 || bands[0].band!=RoadBand.Left || bands[1].band!=RoadBand.Lane || bands[2].band!=RoadBand.Right)
                throw new ArgumentException(name+" 左歩道・車道・右歩道を各1個指定してください。歩道なしは幅0です");
            return bands;
        }

        public BandSlot[] Resolve(RoadStyle style)
        {
            var bands=Bands();
            if(!custom)
            {
                style.left=bands[0].width; style.width=bands[1].width; style.right=bands[2].width;
                float h=style.width*.5f;
                return new[]{new BandSlot(bands[0],-h-style.left,-h,style.Rise),
                    new BandSlot(bands[1],-h,h,0),new BandSlot(bands[2],h,h+style.right,style.Rise)};
            }
            foreach(var b in bands)
                if(b.transform.parent!=transform || !b.TryGetComponent<BlockLayoutElement>(out _))
                    throw new ArgumentException(b.name+" は断面直下に Block Layout Element と一緒に置いてください");
            var rows=BlockLayoutElement.Solve(transform,0,totalWidth,0,
                t=>t.TryGetComponent<RoadBandGenerator>(out var b) && b.enabled,
                t=>t.GetComponent<RoadBandGenerator>().width);
            var sources=rows.Select(r=>r.child.GetComponent<RoadBandGenerator>()).ToArray();
            if(!sources.Any(b=>b.band==RoadBand.Lane))
                throw new ArgumentException(name+" 車道 (Lane) が必要です");
            int side=-1;
            float left=0,center=0,right=0;
            for(int i=0;i<rows.Count;i++)
            {
                int next=sources[i].band switch {RoadBand.Left=>-1,RoadBand.Right=>1,_=>0};
                if(next<side) throw new ArgumentException(name+" 左歩道は左端、右歩道は右端に並べてください");
                side=next;
                if(side<0) left+=rows[i].size;
                else if(side>0) right+=rows[i].size;
                else center+=rows[i].size;
            }
            if(!(center>=1 && center<=40 && left<=12 && right<=12))
                throw new ArgumentException(name+" 中央部1〜40m、左右歩道は各12m以内にしてください");
            style.left=left;style.right=right;style.width=center;
            float x=-center*.5f-left;
            var slots=new BandSlot[rows.Count];
            for(int i=0;i<slots.Length;i++)
            {
                var source=sources[i];
                bool walk=source.band==RoadBand.Left || source.band==RoadBand.Right;
                float end=x+rows[i].size;
                slots[i]=new BandSlot(source,x,end,walk?style.Rise:0);
                x=end;
            }
            return slots;
        }

        public static RoadPlanner Prepare(RoadNetwork net,RoadPlan draft)
        {
            var bindings=new Dictionary<string,BandSlot[]>();
            foreach(var g in Collect<RoadSectionLayoutGroup>(net))
            {
                if(net.generated && g.transform.IsChildOf(net.generated)) throw new ArgumentException("断面は生成物の外に置いてください");
                var route=draft.roads.Find(r=>r.id==g.routeId);
                if(route==null) continue;
                if(!bindings.TryAdd(route.id,g.Resolve(route.style))) throw new ArgumentException(route.name+" 断面指定が重複しています");
            }
            var planner=new RoadPlanner(draft,net.support);
            planner.sections=bindings;
            IntersectionModifier.Resolve(net,planner);
            return planner;
        }
    }
}
