using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UnityCity.Roads
{
    [AddComponentMenu("Unity City/Street Tree Modifier")]
    public class StreetTreeModifier : BlockModifier
    {
        [Tooltip("空欄で全路線。指定時は路線名を完全一致で選択")]
        public string routeName;
        public bool left,right=true;
        [Min(2)] public float spacing=7;
        [Range(.5f,3)] public float setback=.8f;
        [Range(0,6)] public float cornerMargin=1.5f;
        public Color leaves=new(.22f,.46f,.18f);
    }

    public partial class RoadPlanner
    {
        public readonly List<StreetTreeModifier> treeRules=new();
        public readonly List<Vector3> treeBases=new();
        void Trees(Track t,Pavement surface)
        {
            if(t.route.elevation!=Elevation.Ground) return;
            var style=t.route.style;
            foreach(var rule in treeRules)
            {
                if(!string.IsNullOrEmpty(rule.routeName) && rule.routeName!=t.route.name) continue;
                if(!(rule.spacing>=2 && rule.setback>=.5f)) throw new ArgumentException(rule.name+" 街路樹の間隔・後退量が不正です");
                foreach(int side in new[]{-1,1})
                {
                    if(side<0?!rule.left:!rule.right) continue;
                    float width=side<0?style.left:style.right;
                    if(width<rule.setback+.4f) continue;
                    foreach(float s in BlockLayout.Path(t.Length,rule.spacing))
                    {
                        if(Reserved(t,s,rule.cornerMargin)) continue;
                        var point=Edge(t,s,side*(style.width/2+rule.setback))+Y*style.Rise;
                        if(exclusions.Exists(b=>b.Intersects(new Bounds(point+Y*1.8f,new Vector3(1.6f,3.6f,1.6f)))) ||
                            treeBases.Exists(v=>(v-point).sqrMagnitude<3.24f)) continue;
                        if(side<0 && style.spacing>=1)
                        {
                            float lamp=(Mathf.Floor(s/style.spacing)+.5f)*style.spacing;
                            if(lamp<t.Length && Vector3.Distance(point,Edge(t,lamp,-style.width/2-width+.26f))<1.15f) continue;
                        }
                        treeBases.Add(point);
                        var along=t.Direction(s);
                        surface.Box(point+Y*1.05f,along,.18f,.18f,2.1f,new Color(.34f,.22f,.12f),false);
                        surface.Box(point+Y*2.55f,along,1.5f,1.5f,1.6f,rule.leaves,false);
                        surface.Box(point+Y*3.45f,along,.95f,.95f,.45f,rule.leaves,false);
                    }
                }
            }
        }
    }
}
