using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityCity
{
    public partial class ShellGeometry
    {
        void Wing(int level)
        {
            float y=p.Base(level), l=p.WingLeft,r=p.WingRight,end=p.Rear;
            float top=y+p.Storey(level);
            if(level==p.Levels-1 && rules.profile.mode!=RoofFit.None) top+=rules.profile.offset;
            float margin=level>0?.035f:0;
            wallTint=rules.floorTint;
            if(!rules.floorOff && !rules.planarFloors) Box(l+margin,r-margin,y-(level==0?Mathf.Max(.2f,p.foundation):.2f),y,back-margin,end-margin,style.stone);
            // Continue the outside wall from the main block, leaving the full joint open.
            void Run(bool alongX,float at,float from,float to,bool windowsAllowed)
            {
                void Panel(float a,float b,float low,float high,Color color,bool solid=true,float depth=.2f)
                {
                    if(alongX) Box(a,b,low,high,at-depth,at,color,solid);
                    else Box(at,at+depth,low,high,a,b,color,solid);
                }
                int count=windowsAllowed?Mathf.FloorToInt((to-from)/2.35f):0;
                float start=from;
                for(int i=0;i<count;i++)
                {
                    float center=Mathf.Lerp(from,to,(i+.5f)/count);
                    float a=center-.61f,b=center+.61f;
                    Panel(start,a,y,top,style.plaster);
                    Panel(a,b,y,y+.86f,style.plaster);
                    Panel(a,b,y+2.17f,top,style.plaster);
                    Panel(a,b,y+.86f,y+2.17f,style.frames,true,.17f);
                    Panel(a,b,y+1.78f,y+1.84f,style.stone,false,.24f);
                    Panel(center-.03f,center+.03f,y+.86f,y+2.17f,style.stone,false,.24f);
                    start=b;
                }
                Panel(start,to,y,top,style.plaster);
            }
            bool left=p.wing==WingSide.Left;
            void Section(WallFace edge,bool alongX,float at,float from,float to,bool allowed)
            {
                if(!BeginWall(edge)) return;
                if(rules.windows.Exists(w=>w.level==level && w.face==edge))
                {
                    // The long side was already emitted with the main wall.
                    if(edge!=WallFace.Left && edge!=WallFace.Right) ModifiedWall(level,edge);
                    return;
                }
                Run(alongX,at,from,to,allowed && !noWindows);
            }
            Section(WallFace.Back,true,back,left?r:-p.width/2,left?p.width/2:l,true);
            Section(left?WallFace.Left:WallFace.Return,false,l,back-.2f,end-.2f,p.left!=WindowPolicy.NoWindows);
            Section(left?WallFace.Return:WallFace.Right,false,r-.2f,back-.2f,end-.2f,p.right!=WindowPolicy.NoWindows);
            Section(WallFace.Tip,true,end,l,r,true);
        }


        public void PreviewRoof(Action<Vector3,Vector3,Vector3> triangle)=>CompoundRoof(triangle);

        void CompoundRoof(Action<Vector3,Vector3,Vector3> preview=null)
        {
            var shape=style.roofShape;
            bool fitted=rules.profile.mode!=RoofFit.None;
            if(shape==RoofShape.Gable && p.HasWing)
                throw new ArgumentException("L字は陸屋根、寄棟、マンサードを選択してください");
            if(fitted && (p.HasWing || shape==RoofShape.Hip || shape==RoofShape.Mansard) &&
                (rules.profile.mode!=RoofFit.Fit || rules.profile.walls!=RoofWalls.All))
                throw new ArgumentException("複合屋根は Fit・All で全周の軒を合わせてください");
            float y=p.Height+(fitted?rules.profile.offset:0);
            float rise=fitted?rules.profile.rise:1.62f;
            var ring=rules.roofPath?.Length>=3?rules.roofPath:PlanarShape.Footprint(p,p.Levels-1);
            RoofSurface.Build(ring,shape,y,rise,rules.roofDepth>0?rules.roofDepth:.16f,
                (a,b,c,d,inside)=>Quad(a,b,c,d,inside?style.stone:style.roof),preview,rules.eaves);
        }
    }
}
