using System;
using System.Linq;
using UnityEngine;

namespace UnityCity
{
    [Serializable] public struct FrontWindow
    {
        public int level;
        public float x,width;
        public bool customFrame,customContour,customDetails;
        public Vector2[] contour;
        public bool arch;
        public WallFace face;
        public WindowDetail detail;
        public Color accent;
        public OpeningKind kind;
        public float sill,height,depth;
        public float Bottom=>height>0?sill:.85f;
        public float Top=>height>0?sill+height:2;
        public float Crown=>Top+(arch?width/2:0);
        public float A=>x-width/2;
        public float B=>x+width/2;
        public float Head(float u)=>Top+(arch?Mathf.Sqrt(Mathf.Max(0,width*width/4-(u-x)*(u-x))):0);
    }

    [AddComponentMenu("Unity City/Opening Modifier")]
    public class OpeningModifier : BuildingModifier
    {
        public WallFace targetWall=WallFace.Parent;
        public OpeningKind kind;
        [Range(0,11)] public int floor;
        [Tooltip("前後は X、左右は Z 方向の補正 (m)")]
        public float offsetX;
        [Min(.2f)] public float width=1.3f;
        public float sill=.85f,height=1.15f;
        [Range(.01f,.19f)] public float depth=.1f;
        public bool arch=true;
        public bool checkWallDepth;
        [Min(.01f)] public float reach=.25f;

        public override void Apply(ShellSettings settings,BlockDesign p)
        {
            var layout=GetComponentInParent<FacadeLayoutGroup>();
            if(layout && layout.GetComponentInParent<CityBlock>()==Owner)
            {
                if(layout.isActiveAndEnabled) layout.Arrange(this,settings,p);
                return;
            }
            var surface=GetComponentInParent<WallGenerator>();
            if(surface && targetWall==WallFace.Parent && !GetComponentInParent<WallTarget>())
            {
                var f=WallFrame.All(p).First(e=>e.edge==surface.edge);
                var local=surface.transform.InverseTransformPoint(transform.position);
                if(checkWallDepth && (local.z< -reach || local.z>.2f+reach))
                    throw new ArgumentException(name+" 開口が壁厚に届きません");
                LayoutTree.Place(this,new Bounds(new Vector3(local.x+offsetX,p.Base(floor)+sill+height/2,.1f),
                    new Vector3(width,height,.2f)),f,p,settings);
                return;
            }
            var pos=Owner.transform.InverseTransformPoint(transform.position);
            var wall=targetWall;
            int level=floor;
            if(wall==WallFace.Parent)
            {
                var parent=GetComponentInParent<WallTarget>();
                wall=parent?parent.face:WallFace.Front;
                if(parent) level=parent.floor;
            }
            if(level<0 || level>=p.Levels || wall==WallFace.Parent || wall==WallFace.Tip || wall==WallFace.Return)
                throw new ArgumentException(name+" 対象の壁または階を指定してください");
            float inset=p.Inset(level);
            float scale=.2f/p.WallOffset;
            float[] distances={pos.z-p.Front,(p.Half(pos.z)-inset-pos.x)*scale,-p.Front-pos.z,(pos.x+p.Half(pos.z))*scale};
            if(wall==WallFace.Nearest)
            {
                float best=float.MaxValue;
                bool tie=false;
                for(int i=0;i<4;i++)
                {
                    float d=Mathf.Abs(distances[i]);
                    if(d<best-.001f) { best=d; wall=(WallFace)i; tie=false; }
                    else if(Mathf.Abs(d-best)<=.001f) tie=true;
                }
                if(tie) throw new ArgumentException(name+" 最近接壁が複数あります。壁を指定してください");
            }
            if(p.HasWing && wall==WallFace.Back)
                throw new ArgumentException(name+" L字の背面は張り出しが管理します");
            if(checkWallDepth && (distances[(int)wall]<-reach || distances[(int)wall]>.2f+reach))
                throw new ArgumentException(name+" 開口が壁厚に届きません");
            bool side=wall==WallFace.Left || wall==WallFace.Right;
            if(side && (wall==WallFace.Left?p.fixedLeft || p.left==WindowPolicy.NoWindows:p.fixedRight || p.right==WindowPolicy.NoWindows))
                throw new ArgumentException(name+" 固定窓または開口禁止面です");
            float x=(side?pos.z:pos.x)+offsetX;
            float half=side?p.depth/2-.2f:p.Half(wall==WallFace.Back?-p.Front:p.Front);
            float margin=width/2+.12f;
            var w=new FrontWindow{level=level,x=x,width=width,arch=arch,face=wall,kind=kind,
                sill=sill,height=height,depth=depth};
            if(!(width>=.2f && height>=.1f && sill>=.12f && x-margin>=-half &&
                x+margin<=half-(side?0:inset) && depth>0 && depth<.2f) ||
                (wall==WallFace.Front && level==0 && (Mathf.Abs(x-p.entry)<margin+.83f || Mathf.Abs(x-p.Column)<margin+.15f)))
                throw new ArgumentException(name+" 開口寸法が不正、または外周・柱・玄関と干渉します");
            if(settings.windows.Exists(a=>a.level==level && a.face==wall && Mathf.Abs(a.x-x)<margin+a.width/2+((a.detail&WindowDetail.Shutters)!=0?.43f:.12f)))
                throw new ArgumentException(name+" 窓枠が重なります");
            settings.windows.Add(w);
        }
    }
}
