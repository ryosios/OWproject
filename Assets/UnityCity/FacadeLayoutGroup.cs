using System;
using System.Linq;
using UnityEngine;

namespace UnityCity
{
    [Flags] public enum WindowDetail { Plain=0, Mullions=1, Shutters=2, Flowers=4, Awning=8, Rail=16 }
    public enum FloorScope { Ground,Upper,All,AboveGround,Specific }
    public enum RowMode { Repeat,Horizontal }

    [DisallowMultipleComponent]
    public class FacadeLayoutGroup : LayoutModifier
    {
        public FloorScope floors;
        [Range(1,12)] public int story=3;
        public RowMode mode;
        [Range(1,12)] public int count=3;
        [Min(.5f)] public float pitch=2.6f;
        [Min(0)] public float padding=.2f;
        [Min(0)] public float spacing=.3f;
        public bool stretch;
        public WindowDetail detail=WindowDetail.Mullions;
        public Color accent=new(.15f,.34f,.34f);

        public void Arrange(OpeningModifier item,ShellSettings settings,BlockDesign p)
        {
            if(!(padding>=0 && spacing>=0 && count>=1 && count<=12 && pitch>=.5f &&
                item.height>=.1f && item.sill>=.12f && item.width>=.2f && item.depth>0 && item.depth<.2f))
                throw new ArgumentException(name+" 窓寸法または配置の設定が不正です");
            if(!p.upper && floors==FloorScope.Upper) return;
            var surface=GetComponentInParent<WallGenerator>();
            var frame=WallFrame.All(p).First(e=>e.edge==(surface?surface.edge:WallFace.Front));
            var origin=(surface?surface.transform:item.Owner.transform).InverseTransformPoint(item.transform.position);
            int levels=p.Levels;
            for(int level=0;level<levels;level++)
            {
                if(floors==FloorScope.AboveGround?level==0:
                    floors==FloorScope.Specific?level!=story-1:
                    floors!=FloorScope.All && level!=(int)floors) continue;
                float inset=frame.Side?0:p.Inset(level);
                float center=frame.edge==WallFace.Back?inset/2:-inset/2;
                var floor=BlockLayout.Vertical(new Bounds(new Vector3(center,p.Height/2,0),
                    new Vector3(frame.length-inset,p.Height,p.depth)),level,levels);
                floor.center=new Vector3(center,p.Base(level)+p.Storey(level)/2,0);
                floor.size=new Vector3(frame.length-inset,p.Storey(level),p.depth);
                float span=floor.size.x-2*padding;
                int n=mode==RowMode.Repeat?BlockLayout.RepeatCount(span,pitch):count;
                if(mode==RowMode.Repeat)
                {
                    float minimum=stretch?.2f:item.width;
                    minimum+=(detail&WindowDetail.Shutters)!=0?.86f:.26f;
                    n=Mathf.Clamp(n,1,Mathf.Max(1,Mathf.FloorToInt((span+spacing)/(minimum+spacing))));
                }
                int accepted=0;
                for(int i=0;i<n;i++)
                {
                    var slot=BlockLayout.Horizontal(floor,i,n,padding,spacing);
                    float extra=(detail&WindowDetail.Shutters)!=0?.43f:.13f;
                    var anchor=new BlockRect{anchorMin=new Vector3(stretch?0:.5f,0,0),
                        anchorMax=new Vector3(stretch?1:.5f,0,0),pivot=new Vector3(.5f,0,0),
                        sizeDelta=new Vector3(stretch?-2*extra:item.width,item.height,.2f),
                        anchoredPosition=new Vector3(origin.x+item.offsetX,item.sill,0)};
                    var rect=anchor.Resolve(slot);
                    float x=rect.center.x,r=rect.extents.x+extra;
                    if(rect.size.x<.2f || r>slot.extents.x+.001f || x-r<floor.min.x-.001f || x+r>floor.max.x+.001f)
                        throw new ArgumentException($"{name} {level+1}階 {i+1}番の窓が区画に収まりません");
                    if(frame.edge!=WallFace.Front)
                    {
                        rect.center+=Vector3.forward*(p.depth/2);
                        LayoutTree.Place(item,rect,frame,p,settings,detail,accent);
                        accepted++;
                        continue;
                    }
                    if(level==0 && (Mathf.Abs(x-p.entry)<r+.83f || Mathf.Abs(x-p.Column)<r+.15f)) continue;
                    if(settings.windows.Exists(w=>w.face==WallFace.Front && w.level==level &&
                        Mathf.Abs(w.x-x)<r+w.width/2+((w.detail&WindowDetail.Shutters)!=0?.43f:.12f)))
                        throw new ArgumentException($"{name} {level+1}階 {i+1}番の窓が重なります");
                    settings.windows.Add(new FrontWindow{face=WallFace.Front,level=level,x=x,
                        width=rect.size.x,sill=rect.min.y-floor.min.y,height=rect.size.y,arch=item.arch,
                        depth=item.depth,kind=item.kind,detail=detail,accent=accent});
                    accepted++;
                }
                if(accepted==0) throw new ArgumentException(name+" 玄関・柱を避けて窓を配置できません");
            }
        }
    }
}
