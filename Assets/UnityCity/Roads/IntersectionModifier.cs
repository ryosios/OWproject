using System;
using System.Linq;
using UnityEngine;

namespace UnityCity.Roads
{
    [AddComponentMenu("Unity City/Intersection Modifier")]
    public class IntersectionModifier : BlockModifier
    {
        [Min(.01f)] public float radius=3;
        [Range(0,5)] public float rounding=1;
        public Decision decision=Decision.Connect;
        [HideInInspector] public string branches, junctionId;
        [HideInInspector] public Vector3 approvedCenter;

        public RoadPlanner.Candidate Search(RoadPlanner planner)
        {
            var hits=planner.candidates.Where(n=>Vector3.Distance(transform.position,n.center)<=radius).ToArray();
            if(hits.Length!=1) throw new ArgumentException(name+" 探索範囲の候補は "+hits.Length+" 件です。1件に絞ってください");
            return hits[0];
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.DrawWireSphere(transform.position,radius);
        }

        public void Bind(RoadPlanner.Candidate node)
        {
            branches=node.Key;
            approvedCenter=node.center;
            junctionId=node.choice.id;
        }

        public static void Resolve(RoadNetwork network,RoadPlanner planner)
        {
            planner.treeRules.Clear();
            foreach(var trees in Collect<StreetTreeModifier>(network))
            {
                if(network.generated && trees.transform.IsChildOf(network.generated))
                    throw new ArgumentException("街路樹は Generated Roads の外に置いてください");
                if(!string.IsNullOrEmpty(trees.routeName) && planner.tracks.Count(t=>t.route.name==trees.routeName)!=1)
                    throw new ArgumentException(trees.name+" 路線名を1件に絞ってください");
                planner.treeRules.Add(trees);
            }
            planner.exclusions.Clear();
            foreach(var area in Collect<ExcludeModifier>(network))
            {
                if(network.generated && area.transform.IsChildOf(network.generated))
                    throw new ArgumentException("除外範囲は Generated Roads の外に置いてください");
                planner.exclusions.Add(area.Area());
            }
            foreach(var n in planner.candidates) n.modifier=null;
            foreach(var m in Collect<IntersectionModifier>(network))
            {
                if(network.generated && m.transform.IsChildOf(network.generated))
                    throw new ArgumentException("Junction は Generated Roads の外に置いてください");
                var n=m.Search(planner);
                if(n.Key!=m.branches || Vector3.Distance(n.center,m.approvedCenter)>m.radius)
                    throw new ArgumentException(m.name+" 交差点の位置と枝を再確認してください");
                CheckSlot(n.modifier,m);
                n.modifier=m;
            }
        }
    }
}
