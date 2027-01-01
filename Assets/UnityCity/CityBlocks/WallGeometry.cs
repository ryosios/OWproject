using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UnityCity
{
    public partial class ShellGeometry
    {
        Func<Vector3,float> openingDistance;
        float materialHeight;

        // U increases along X or Z. D runs from the street towards the room.
        bool ModifiedWall(int level,WallFace face)
        {
            var holes=rules.windows.FindAll(w=>w.level==level && w.face==face);
            bool topFloor=level==p.Levels-1;
            bool fit=topFloor && rules.profile.Targets(face);
            bool lower=level==0 && p.LowerWidth>0 && face!=WallFace.Left && rules.lower.Targets(face);
            if(!noWindows && holes.Count==0 && !fit && !lower && rules.masks.Count==0) return false;
            bool inner=face==WallFace.Return;
            bool tip=face==WallFace.Tip;
            bool side=inner || face==WallFace.Left || face==WallFace.Right;
            int sign=face==WallFace.Right || (inner && p.wing==WingSide.Left)?1:-1;
            bool reverse=tip || face==WallFace.Back || (side && sign<0);
            float baseY=p.Base(level),inset=p.Inset(level);
            float limit=side?back-.2f:p.Half(face==WallFace.Back?back:front);
            float lo=-limit, hi=limit-(side?0:inset);
            if(p.HasWing)
            {
                if(face==WallFace.Back)
                {
                    if(p.wing==WingSide.Left) lo=p.WingRight;
                    else hi=p.WingLeft;
                }
                if(tip) { lo=p.WingLeft; hi=p.WingRight; }
                if(inner) { lo=back-.2f; hi=p.Rear-.2f; }
                if(holes.Count>0 && face==(p.wing==WingSide.Left?WallFace.Left:WallFace.Right)) hi=p.Rear-.2f;
            }
            var spans=Array.FindAll(contacts,c=>side && c.sign==sign && c.level==level);
            Vector3 Point(float u,float h,float d)
            {
                if(tip) return new Vector3(u,baseY+h,p.Rear-d);
                if(inner) return new Vector3((sign>0?p.WingRight:p.WingLeft)-sign*d,baseY+h,u);
                if(side) return new Vector3(sign*(p.Half(u)-d*p.WallOffset/.2f)-(sign>0?inset:0),baseY+h,u);
                return new Vector3(u,baseY+h,face==WallFace.Front?front+d:back-d);
            }
            float join=p.width/2-p.LowerWidth;
            bool covered=true;
            float Cap(float u,float d)
            {
                var point=Point(u,0,d);
                if((tip || inner) && topFloor && rules.profile.mode!=RoofFit.None) return p.Storey(level)+rules.profile.offset;
                if(lower && covered) return rules.lower.LowerTop(p,face,point.x,point.z);
                return fit?rules.profile.Top(p,style.roofShape,face,point.z)-baseY:p.Storey(level);
            }
            if(!noWindows && holes.Count==0 && face==WallFace.Front)
            {
                int count=Mathf.Max(2,Mathf.FloorToInt((hi-lo)/2.6f));
                for(int i=0;i<count;i++)
                {
                    float u=Mathf.Lerp(lo,hi,(i+.5f)/count);
                    if(level==0 && (Mathf.Abs(u-p.entry)<1.65f || Mathf.Abs(u-p.Column)<1.03f)) continue;
                    holes.Add(new FrontWindow{x=u,width=1.3f,arch=style.arches});
                }
            }
            if(!noWindows && holes.Count==0 && side && !inner && !spans.Any(s=>s.Covers(-.84f,.84f)) &&
                (sign<0?p.fixedLeft || p.left==WindowPolicy.Auto:p.fixedRight || p.right==WindowPolicy.Auto))
                holes.Add(new FrontWindow{x=0,width=1.5f,sill=.85f,height=1.4f});
            if(level==0 && face==WallFace.Front)
                holes.Add(new FrontWindow{x=p.entry,width=1,height=2.2f});
            var cuts=new SortedSet<float>{lo,hi};
            void Cut(float u) { if(u>lo+.0001f && u<hi-.0001f) cuts.Add(u); }
            if(lower && !side)
            {
                Cut(join);
                if(rules.lower.offset<0 && rules.lower.rise>-rules.lower.offset)
                    Cut(hi+p.LowerWidth*rules.lower.offset/rules.lower.rise);
            }
            if(side && fit)
            {
                Cut(0);
                if(rules.profile.rise>0 && rules.profile.offset<0)
                {
                    float crossing=back*(1+rules.profile.offset/rules.profile.rise);
                    if(crossing>0) { Cut(-crossing); Cut(crossing); }
                }
            }
            foreach(var c in spans) { Cut(c.from); Cut(c.to); }
            foreach(var m in rules.masks)
                if(m.source==MaskSource.Corner) { Cut(lo+m.width); Cut(hi-m.width); }
            foreach(var w in holes)
            {
                if(w.A<lo-.001f || w.B>hi+.001f) throw new ArgumentException($"{face} {level+1}階の開口が壁端を超えます");
                if(spans.Any(s=>s.Covers(w.A-.1f,w.B+.1f)))
                    throw new ArgumentException($"{face} {level+1}階の開口が隣棟と干渉します");
                float ceiling=Mathf.Min(Cap(w.A,0),Cap(w.B,0),Cap(w.A,.2f),Cap(w.B,.2f));
                if(w.Crown+.08f>ceiling+.0001f)
                    throw new ArgumentException($"{face} {level+1}階の開口が屋根下面を超えます");
                Cut(w.A); Cut(w.B);
                if(w.arch)
                {
                    arches++;
                    for(int i=1;i<ContourGeometry.Samples;i++) Cut(w.x-w.width*.5f*ContourGeometry.Cos(i));
                }
                if(side) windows++;
                foreach(var m in rules.masks)
                    if(m.source==MaskSource.OpeningEdge || m.source==MaskSource.MaterialBoundary)
                    { Cut(w.A-m.width); Cut(w.B+m.width); }
            }

            bool polygon=holes.Any(w=>w.customContour);
            bool planar=holes.Count>0 && holes.All(w=>w.contour?.Length>=3 && w.customFrame) && !lower && !fit;
            if(polygon && (lower || fit || holes.Any(w=>w.contour==null || w.contour.Length<3)))
                throw new ArgumentException("任意輪郭の開口は屋根追従なし・同じ階の全開口を Boolean Through にしてください");
            if(planar || polygon)
            {
                var surface=new PlanarShape{points=PlanarShape.Rectangle(lo,0,hi,p.Storey(level))};
                materialHeight=baseY;
                Vector3 Map(Vector3 v)=>Point(v.x,v.y,v.z);
                void Emit(Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool show)
                {
                    if(reverse) Quad(Map(d),Map(c),Map(b),Map(a),style.plaster,true,show);
                    else Quad(Map(a),Map(b),Map(c),Map(d),style.plaster,true,show);
                }
                foreach(var w in holes)
                {
                    var cut=new PlanarShape{points=w.contour};
                    surface.cuts.Add(new ShapeCut{points=w.contour});
                    cut.Extrude(0,(a,b,c,d)=>Emit(a+Z*.1f,b+Z*.1f,c+Z*.1f,d+Z*.1f,false));
                }
                surface.Extrude(.2f,(a,b,c,d)=>Emit(a,b,c,d,true));
                if(face==WallFace.Front) Columns(level);
                return true;
            }

            // Distance to actual contours, never to triangulation edges.
            openingDistance=v=>
            {
                float u=side?v.z:v.x,h=v.y-baseY,nearest=float.PositiveInfinity;
                foreach(var w in holes)
                {
                    float du=Mathf.Abs(u-w.x)-w.width/2;
                    float dy=Mathf.Max(w.Bottom-h,h-w.Top);
                    float dist=w.arch && h>w.Top?
                        Mathf.Abs(new Vector2(u-w.x,h-w.Top).magnitude-w.width/2):
                        du<=0 && dy<=0?Mathf.Min(-du,-dy):new Vector2(Mathf.Max(0,du),Mathf.Max(0,dy)).magnitude;
                    nearest=Mathf.Min(nearest,dist);
                }
                return nearest;
            };
            materialHeight=baseY;
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color,bool paint=false,bool solid=true,bool visible=true)
            {
                if(reverse) Quad(d,c,b,a,color,solid,visible,paint);
                else Quad(a,b,c,d,color,solid,visible,paint);
            }
            // Each strip has two skins. Only real boundaries receive end faces.
            float left=lo;
            foreach(float right in cuts)
            {
                if(right-left<.00001f) continue;
                float mid=(left+right)/2;
                covered=!lower || side || mid>=join;
                var w=holes.Find(h=>mid>h.A && mid<h.B);
                bool hole=w.width>0;
                bool hidden=spans.Any(c=>c.Covers(left,right));
                Vector3 L(float h,float d=0)=>Point(left,h,d);
                Vector3 R(float h,float d=0)=>Point(right,h,d);
                float hl=w.Head(left),hr=w.Head(right);
                void Skin(float d,float a,float b,float c,float e,bool inside)
                {
                    if(c<=a && e<=b) return;
                    var rows=new SortedSet<float>();
                    void Row(float y) { if(y>Mathf.Max(a,b)+.0001f && y<Mathf.Min(c,e)-.0001f) rows.Add(y); }
                    Row(.2f-baseY);
                    foreach(var m in rules.masks)
                    {
                        if(m.source==MaskSource.Ground) Row(m.width-baseY);
                        if(m.source==MaskSource.MaterialBoundary) { Row(m.width); Row(2.8f-m.width); Row(2.8f); Row(2.95f); }
                        if(m.source==MaskSource.OpeningEdge || m.source==MaskSource.MaterialBoundary)
                            foreach(var other in holes)
                            {
                                if(right<other.A-m.width || left>other.B+m.width) continue;
                                Row(other.Bottom-m.width); Row(other.Bottom); Row(other.Top); Row(other.Crown); Row(other.Crown+m.width);
                            }
                    }
                    void Band(float x,float y)
                    {
                        if(inside) Face(L(a,d),R(b,d),R(y,d),L(x,d),style.plaster,true);
                        else Face(L(a,d),L(x,d),R(y,d),R(b,d),style.plaster,true,true,!hidden);
                        a=x; b=y;
                    }
                    foreach(float row in rows) Band(row,row);
                    Band(c,e);
                }
                float capL=Cap(left,0),capR=Cap(right,0),innerL=Cap(left,.2f),innerR=Cap(right,.2f);
                bool cut=hole && w.kind!=OpeningKind.Decoration;
                bool through=cut && w.kind==OpeningKind.Through;
                if(cut)
                {
                    Skin(0,0,0,w.Bottom,w.Bottom,false);
                    Skin(0,hl,hr,capL,capR,false);
                }
                else Skin(0,0,0,capL,capR,false);
                if(through)
                {
                    Skin(.2f,0,0,w.Bottom,w.Bottom,true);
                    Skin(.2f,hl,hr,innerL,innerR,true);
                }
                else Skin(.2f,0,0,innerL,innerR,true);
                Face(L(capL),L(innerL,.2f),R(innerR,.2f),R(capR),style.plaster);
                if(!through || w.Bottom>0) Face(L(0),R(0),R(0,.2f),L(0,.2f),style.plaster);
                if(lower && !side && left==join && Mathf.Abs(capL-p.Storey(0))>.0001f)
                    Face(L(p.Storey(0)),L(p.Storey(0),.2f),L(innerL,.2f),L(capL),style.plaster);
                if(left==lo) Face(L(0),L(0,.2f),L(innerL,.2f),L(capL),style.plaster);
                if(right==hi) Face(R(0),R(capR),R(innerR,.2f),R(0,.2f),style.plaster);
                if(hole)
                {
                    float d=through?.2f:w.depth;
                    float bottom=w.Bottom;
                    if(cut)
                    {
                        if(bottom>0) Face(L(bottom),L(bottom,d),R(bottom,d),R(bottom),style.stone);
                        Face(L(hl),R(hr),R(hr,d),L(hl,d),style.stone);
                        if(left==w.A) Face(L(bottom),L(hl),L(hl,d),L(bottom,d),style.stone);
                        if(right==w.B) Face(R(bottom),R(bottom,d),R(hr,d),R(hr),style.stone);
                    }
                    if(!through)
                    {
                        float panel=cut?d:-.01f;
                        Face(L(bottom,panel),L(hl,panel),R(hr,panel),R(bottom,panel),style.frames,false,cut);
                    }
                    else if(bottom>0)
                    {
                        Face(L(bottom,.1f),L(hl,.1f),R(hr,.1f),R(bottom,.1f),style.frames,false,true,false);
                        Face(R(bottom,.1f),R(hr,.1f),L(hl,.1f),L(bottom,.1f),style.frames,false,true,false);
                    }
                    if(!w.customFrame) Face(L(hl,-.02f),L(hl+.08f,-.02f),R(hr+.08f,-.02f),R(hr,-.02f),style.stone,false,false);
                    if(!w.customFrame && bottom>0) Face(L(bottom-.08f,-.02f),L(bottom,-.02f),R(bottom,-.02f),R(bottom-.08f,-.02f),style.stone,false,false);
                }
                left=right;
            }
            foreach(var w in holes)
                if(!w.customFrame) foreach(float edge in new[]{w.A,w.B})
                {
                    float a=edge==w.A?edge-.08f:edge;
                    Face(Point(a,w.Bottom,-.02f),Point(a,w.Top+.08f,-.02f),
                        Point(a+.08f,w.Top+.08f,-.02f),Point(a+.08f,w.Bottom,-.02f),style.stone,false,false);
                }
            openingDistance=null;
            if(face==WallFace.Front) Columns(level);
            foreach(var hole in holes)
            {
                if(hole.detail==0 || hole.customDetails) continue;
                if(face==WallFace.Front) { Detail(hole); continue; }
                var frame=WallFrame.All(p).First(f=>f.edge==face);
                var local=hole;
                local.face=WallFace.Front;
                local.x=frame.Local(hole.x);
                local.width/=frame.Scale;
                int start=vertices.Count;
                Detail(local);
                for(int i=start;i<vertices.Count;i++)
                {
                    var v=vertices[i];
                    vertices[i]=frame.Map(new Vector3(v.x,v.y,v.z-front))-(face==WallFace.Right?X*inset:Vector3.zero);
                }
            }
            return true;
        }
    }
}
