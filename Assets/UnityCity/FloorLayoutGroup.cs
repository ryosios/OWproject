using System;
using System.Linq;
using UnityEngine;
namespace UnityCity
{
    [DisallowMultipleComponent]
    public class FloorLayoutGroup : MonoBehaviour
    {
        [Min(0)] public float totalHeight;
        public static BlockDesign Resolve(CityBlock owner,BlockDesign p)
        {
            var groups=owner.GetComponentsInChildren<FloorLayoutGroup>().Where(g=>g.enabled && g.transform.parent==owner.transform).ToArray();
            p.useSetback=owner.TryGetComponent<SetbackModifier>(out var setback) && setback.enabled;
            p.setbackDistance=p.useSetback?setback.distance:0;
            p.heights=null;
            p.maxStep=0;
            p.minSteps=0;
            foreach(var floor in owner.GetComponentsInChildren<FloorGenerator>())
                if(floor.transform.parent==owner.transform && floor.TryGetComponent<ArrayModifier>(out var steps) && steps.enabled)
                {
                    if(!(steps.maxPitch>0 && steps.maxPitch<=.18f && steps.count>0)) throw new ArgumentException("階段の最大蹴上げと最小段数を確認してください");
                    p.maxStep=steps.maxPitch;
                    p.minSteps=steps.count;
                }
            if(groups.Length==0) return p;
            if(groups.Length!=1 || groups[0].totalHeight<0) throw new ArgumentException("階高設定を確認してください");
            p.heights=BlockLayoutElement.Solve(groups[0].transform,1,groups[0].totalHeight,0).Select(r=>r.size).ToArray();
            if(p.heights.Length<1 || p.heights.Length>12 || p.heights.Any(h=>!(h>=3 && h<=5)))
                throw new ArgumentException("1～12階、階高3～5mで設定してください");
            p.upper=p.heights.Length>1;
            p.extraFloors=Math.Max(0,p.heights.Length-2);
            return p;
        }
    }
}
