using System;
using System.Collections.Generic;
using UnityEngine;
namespace UnityCity
{
    public enum ElementSize { Fixed,Flexible,FitContent }
    [DisallowMultipleComponent]
    public class BlockLayoutElement : MonoBehaviour
    {
        public ElementSize mode;
        public float preferred=3,min,max,weight=1;
        [Min(1)] public int repeat=1;
        public bool ignoreLayout;

        public static List<(Transform child,float size)> Solve(Transform parent,int axis,float span,float gap,
            Func<Transform,bool> include=null,Func<Transform,float> content=null)
        {
            var rows=new List<(Transform child,float size)>();
            var active=new List<int>();
            float total=0;
            foreach(Transform t in parent)
            {
                if(!t.gameObject.activeInHierarchy || (include!=null && !include(t)) || !t.TryGetComponent<BlockLayoutElement>(out var e) || !e.enabled || e.ignoreLayout) continue;
                float size=e.preferred;
                if(e.mode==ElementSize.FitContent)
                {
                    if(content!=null) size=content(t);
                    else if(t.TryGetComponent<BlockTransform>(out var b)) size=b.rect.sizeDelta[axis];
                }
                if(!(float.IsFinite(size) && float.IsFinite(e.weight) && float.IsFinite(e.min) && float.IsFinite(e.max) && size>0 && e.min>=0 && (e.max==0 || e.max>=e.min) && e.repeat>=1 && e.repeat<=LayoutTree.Limit-rows.Count && e.weight>0))
                    throw new ArgumentException(t.name+" の寸法・反復数が不正です");
                size=Mathf.Clamp(size,e.min,e.max==0?float.MaxValue:e.max);
                for(int i=0;i<e.repeat;i++)
                {
                    if(e.mode==ElementSize.Flexible) active.Add(rows.Count);
                    rows.Add((t,size));
                    total+=size;
                }
            }
            if(!float.IsFinite(span) || !float.IsFinite(total) || !(span>=0 && gap>=0 && float.IsFinite(gap)))
                throw new ArgumentException(parent.name+" の全幅・間隔が不正です");
            if(span==0) return rows;
            float rest=span-total-gap*(rows.Count-1);
            while(active.Count>0 && Mathf.Abs(rest)>.0001f)
            {
                float sum=0,delta=rest;
                foreach(int i in active) sum+=rows[i].child.GetComponent<BlockLayoutElement>().weight;
                for(int j=active.Count-1;j>=0;j--)
                {
                    int i=active[j];
                    var row=rows[i];
                    var e=row.child.GetComponent<BlockLayoutElement>();
                    float target=row.size+delta*e.weight/sum;
                    float actual=Mathf.Clamp(target,Mathf.Max(.001f,e.min),e.max==0?float.MaxValue:e.max);
                    rows[i]=(row.child,actual);
                    rest-=actual-row.size;
                    if(target!=actual) active.RemoveAt(j);
                }
                if(Mathf.Abs(rest)>=Mathf.Abs(delta)-.00001f) break;
            }
            if(Mathf.Abs(rest)>.001f) throw new ArgumentException(parent.name+" の指定寸法に収まりません");
            return rows;
        }
    }
}
