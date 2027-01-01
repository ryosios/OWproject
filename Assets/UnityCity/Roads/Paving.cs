using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UnityCity.Roads
{
    public partial class RoadPlanner
    {
        static readonly Color Asphalt=new(.32f,.37f,.41f), Walk=new(.8f,.76f,.67f),
            Rim=new(.96f,.91f,.77f), Steel=new(.12f,.26f,.3f),Gold=new(1,.75f,.28f);
        Output New(string name,string id,params string[] links)
        {
            var output=new Output{name=name,id=id,links=links};
            outputs.Add(output);
            return output;
        }

        public readonly List<Bounds> exclusions=new();

        public void Build()
        {
            occupied.Clear();placements.Clear();outputs.Clear();heights.Clear();treeBases.Clear();
            foreach(var t in tracks)t.cuts.Clear();
            foreach(var node in candidates)
            {
                if(node.Mode==Decision.Connect) Junction(node);
                else warnings.Add(node.Label+" 同一高さの重複が残ります");
            }
            foreach(var bridge in plan.bridges) Bridge(bridge);
            Require(!warnings.Any(x=>x.StartsWith("接続先")),"旧承認を解除して枝を再確認してください");
            foreach(var t in tracks) Road(t);
        }

        Vector3 Edge(Track t,float s,float lateral)
        {
            var pt=t.Offset(s,lateral);
            if(ground && t.route.elevation==Elevation.Ground)
            {
                float y=Height(pt)+t.route.offset;
                Require(Mathf.Abs(pt.y-y)<=Mathf.Abs(lateral)*.3f+.02f,t.route.name+" 横断勾配が急です");
                pt.y=y;
            }
            return pt;
        }

        public static Color BandColor(RoadBandGenerator band)=>band.overrideColor?band.color:band.band switch
        {
            RoadBand.Left or RoadBand.Right=>Walk,
            RoadBand.Cycle=>new Color(.28f,.55f,.62f),
            RoadBand.Median=>Rim,
            RoadBand.Planting=>new Color(.38f,.58f,.28f),
            RoadBand.Gutter=>Steel,
            _=>Asphalt
        };

        void Road(Track t)
        {
            var route=t.route;var style=route.style;
            var surface=New(route.name,route.id).mesh;
            sections.TryGetValue(route.id,out var bands);
            bool custom=bands!=null && bands[0].source.GetComponentInParent<RoadSectionLayoutGroup>().custom;
            Color Tint(int index,Color fallback)=>bands!=null && bands[index].source.overrideColor?bands[index].source.color:fallback;
            var stations=new SortedSet<float>(t.distances);
            foreach(var cut in t.cuts){stations.Add(cut.x);stations.Add(cut.y);}
            float half=style.width/2;
            float prev=0;
            foreach(float end in stations)
            {
                float start=prev;prev=end;
                if(end-start<.0001f || t.cuts.Any(c=>start>=c.x-.0001f && end<=c.y+.0001f) ||
                    style.profile==Profile.DecorationOnly) continue;
                void Strip(float x,float y,float h,float k,Color color,bool physical=true)
                {
                    var a=Edge(t,start,x)+Y*h;var b=Edge(t,end,x)+Y*h;
                    var c=Edge(t,end,y)+Y*k;var d=Edge(t,start,y)+Y*k;
                    Require(Vector3.Dot(Flat(b-a),Flat(t.At(end)-t.At(start)))>0 &&
                        Vector3.Dot(Flat(c-d),Flat(t.At(end)-t.At(start)))>0,route.name+" 外縁が折り返しています");
                    surface.Quad(a,b,c,d,color,physical);
                }
                if(custom)
                {
                    for(int i=0;i<bands.Length;i++)
                    {
                        var slot=bands[i];
                        var kind=slot.source.band;
                        bool left=kind==RoadBand.Left,right=kind==RoadBand.Right;
                        Color color=BandColor(slot.source);
                        float a=slot.left,b=slot.right,h=slot.rise;
                        if(left || right)
                        {
                            bool inside=left?bands[i+1].source.band!=kind:bands[i-1].source.band!=kind;
                            if(inside)
                            {
                                float x=left?b:a;
                                if(h>0) Strip(x,x,0,h,Rim);
                                float lip=Mathf.Min(.14f,b-a);
                                if(left) b-=lip; else a+=lip;
                                Strip(x,left?b:a,h,h,Rim);
                            }
                            if(h>0 && (i==0 || i==bands.Length-1))
                            {
                                float x=left?a:b;
                                Strip(x,x,h,0,color);
                            }
                        }
                        if(b>a) Strip(a,b,h,h,color);
                    }
                    continue;
                }
                Strip(-half,half,0,0,Tint(1,Asphalt));
                foreach(int sign in new[]{-1,1})
                {
                    float width=sign<0?style.left:style.right;
                    if(width<=0) continue;
                    float x=sign*half,z=sign*(half+width),lip=sign*(half+Mathf.Min(.14f,width));
                    if(style.Rise>0)
                    {
                        Strip(x,x,0,style.Rise,Rim);
                        Strip(z,z,style.Rise,0,Walk);
                    }
                    Strip(x,lip,style.Rise,style.Rise,Rim);
                    Strip(lip,z,style.Rise,style.Rise,Tint(sign+1,Walk));
                }
                if(Mathf.FloorToInt((start+end)/3)%2==0)
                    Strip(-.045f,.045f,.012f,.012f,Rim,false);
            }
            if(bands!=null) Along(t,bands,surface,stations);
            Trees(t,surface);
            if(style.spacing<1) return;
            foreach(float s in BlockLayout.Path(t.Length,style.spacing))
            {
                if(t.cuts.Any(c=>s>c.x-1 && s<c.y+1) ||
                    NearBridge(t,s)) continue;
                float side=half+style.left-.26f;
                if(style.left<.5f) continue;
                var point=Edge(t,s,-side)+Y*style.Rise;
                if(exclusions.Exists(b=>b.Intersects(new Bounds(point+Y*1.6f,new Vector3(.33f,3.2f,.33f))))) continue;
                surface.Box(point+Y*1.45f,t.Direction(s),.09f,.09f,2.9f,Steel,false);
                surface.Box(point+Y*3,t.Direction(s),.33f,.33f,.35f,Gold,false);
            }
        }

        public float Cut(Candidate node)
        {
            var arms=node.arms;
            float extent=arms.Max(a=>a.Style.width/2+Mathf.Max(a.Style.left,a.Style.right));
            float factor=1;
            for(int i=0;i<arms.Count;i++)
            {
                float angle=Vector3.Angle(arms[i].Dir,arms[(i+1)%arms.Count].Dir);
                Require(angle>24,"交差角が狭すぎます");
                factor=Mathf.Max(factor,1/Mathf.Tan(angle*Mathf.Deg2Rad*.5f));
            }
            return extent*factor+node.Rounding+.25f;
        }

        void Junction(Candidate node)
        {
            var arms=node.arms;
            float cut=Cut(node);
            var mesh=New("Junction "+arms.Count+" branches",node.modifier?node.modifier.junctionId:node.choice.id,arms.Select(a=>a.Key).ToArray()).mesh;
            foreach(var arm in arms)
            {
                var t=arm.track;
                arm.cut=cut-Vector3.Dot(t.At(arm.station)-node.center,t.Direction(arm.station)*arm.sign);
                Require(arm.cut>.1f && arm.End>=0 && arm.End<=t.Length,"切断長が不足 "+t.route.name);
                Require(Mathf.Abs(arm.Point.y-node.center.y)<cut*.24f,"交差点の勾配が急です");
                float a=Mathf.Min(arm.End,arm.station),b=Mathf.Max(arm.End,arm.station);
                Require(!t.cuts.Any(x=>a<x.y-.001f && b>x.x+.001f),"近接する交差点の切断競合 "+t.route.name);
                t.cuts.Add(new Vector2(a,b));
            }
            Vector3 At(Arm a,bool left,bool outer)
            {
                float width=a.Style.width/2+(outer?a.Side(left):0);
                return Edge(a.track,a.End,(left?-1:1)*a.sign*width);
            }
            for(int i=0;i<arms.Count;i++)
            {
                var a=arms[i];var b=arms[(i+1)%arms.Count];
                mesh.Tri(node.center,At(a,false,false),At(a,true,false),Asphalt);
                Vector3 Corner(bool outer,float u)
                {
                    var v=At(a,true,outer);var w=At(b,false,outer);
                    float det=Cross(a.Dir,b.Dir);
                    if(det<.005f) return Vector3.Lerp(v,w,u);
                    float k=Cross(w-v,b.Dir)/det;
                    var corner=v+a.Dir*k;
                    corner.y=(v.y+w.y)/2;
                    float r=Mathf.Min(node.Rounding,.95f*Mathf.Min(Flat(corner-v).magnitude,Flat(corner-w).magnitude));
                    var s=Vector3.MoveTowards(corner,v,r);var e=Vector3.MoveTowards(corner,w,r);
                    if(u<.2f) return Vector3.Lerp(v,s,u*5);
                    if(u>.8f) return Vector3.Lerp(e,w,(u-.8f)*5);
                    float t=(u-.2f)/.6f;
                    return Vector3.Lerp(Vector3.Lerp(s,corner,t),Vector3.Lerp(corner,e,t),t);
                }
                Vector3 Curve(bool outer,float u)
                {
                    var point=Corner(outer,u);
                    if(ground && a.track.route.elevation==Elevation.Ground && u>0 && u<1)
                        point.y=Height(point)+Mathf.Lerp(a.track.route.offset,b.track.route.offset,u);
                    return point;
                }
                for(int j=0;j<10;j++)
                {
                    float s=j*.1f,t=(j+1)*.1f;
                    var x=Curve(false,s);var z=Curve(false,t);
                    mesh.Tri(node.center,x,z,Asphalt);
                    var rise=Y*Mathf.Lerp(a.Style.Rise,b.Style.Rise,s);
                    var next=Y*Mathf.Lerp(a.Style.Rise,b.Style.Rise,t);
                    mesh.Quad(x,z,z+next,x+rise,Rim);
                    mesh.Quad(x+rise,z+next,Curve(true,t)+next,Curve(true,s)+rise,Walk);
                }
            }
        }

        void Bridge(Footbridge bridge)
        {
            var t=tracks.Find(x=>x.route.id==bridge.route);
            Require(t!=null && t.route.style.profile!=Profile.DecorationOnly,"橋の支持道路がありません");
            float s=bridge.distance;
            var style=t.route.style;
            Require(style.left>=1.4f && style.right>=1.4f,"階段の歩道幅が不足しています");
            Require(bridge.run>0 && s-bridge.run-1>0 && s+1<t.Length &&
                !t.cuts.Any(c=>s-bridge.run-1<c.y && s+1>c.x),"橋または階段が交差点・道路端と競合");
            var forward=t.Direction(s);var cross=Right(forward);
            float low=-(style.width/2+style.left), high=style.width/2+style.right;
            var center=t.At(s);center.y=bridge.height;
            float max=float.NegativeInfinity;
            for(int i=0;i<=10;i++)
            foreach(float x in new[]{low,-style.width/2,0,style.width/2,high})
                max=Mathf.Max(max,Edge(t,s-1+i*.2f,x).y+(Mathf.Abs(x)>style.width/2?style.Rise:0));
            float clearance=bridge.height-.4f-max;
            heights.Add((center,clearance));
            Require(clearance>=2.2f-.0001f,$"橋下 {clearance:F2} m：2.20m未満");
            var links=new List<string>();
            if(bridge.left) links.Add(bridge.route+":left");
            if(bridge.right) links.Add(bridge.route+":right");
            var deck=New("Bridge",bridge.route,links.ToArray()).mesh;
            var mid=center+cross*((high+low)/2);
            deck.Box(mid-Y*.12f,cross,high-low,2,.24f,Walk);
            deck.Box(mid-Y*.32f,cross,high-low,1.8f,.16f,Steel);
            void Rail(Vector3 pt,Vector3 dir,float length)
            {
                deck.Box(pt+Y*.55f,dir,length,.09f,1.1f,Steel);
                deck.Box(pt+Y*1.1f,dir,length,.13f,.08f,Gold,false);
            }
            Rail(mid+forward*.95f,cross,high-low);
            float l=low+(bridge.left?1.35f:0),r=high-(bridge.right?1.35f:0);
            Rail(center-forward*.95f+cross*((l+r)/2),cross,r-l);
            foreach(int sign in new[]{-1,1})
            {
                float outside=sign<0?low:high;
                Rail(center+cross*outside,forward,2);
                if(sign<0?!bridge.left:!bridge.right) continue;
                float lateral=outside-sign*.7f;
                var approach=Edge(t,s-bridge.run-1,lateral)+Y*style.Rise;
                var top=center+cross*lateral-forward;
                var dir=Flat(top-approach).normalized;
                float length=Flat(top-approach).magnitude;
                int steps=Mathf.CeilToInt((bridge.height-approach.y)/.18f);
                Require(steps>0 && length/steps>=.28f,"階段の踏面不足。Runを延ばしてください");
                var stairs=New(sign<0?"Left stairs":"Right stairs",bridge.route).mesh;
                for(int j=0;j<steps;j++)
                {
                    float u=(j+.5f)/steps;
                    var point=approach+dir*(length*u);
                    float h=(j+1)*(bridge.height-approach.y)/steps;
                    stairs.Box(point+Y*(h/2-.015f),dir,length/steps,1.2f,h+.03f,Walk);
                    foreach(int side in new[]{-1,1})
                    {
                        var basePoint=point+Y*h+Right(dir)*(.61f*side);
                        if(j%3==0 || j==steps-1) stairs.Box(basePoint+Y*.47f,dir,.06f,.06f,.96f,Steel);
                        float rise=(bridge.height-approach.y)/steps;
                        var span=dir*(length/steps)+Y*rise;
                        var edge=Right(dir)*.055f;
                        var a=basePoint+Y*.98f-span/2;var b=a+span;
                        stairs.Quad(a-edge,b-edge,b+edge,a+edge,Gold,false);
                        stairs.Quad(a-edge-Y*.08f,b-edge-Y*.08f,b-edge,a-edge,Steel,false);
                        stairs.Quad(b+edge-Y*.08f,a+edge-Y*.08f,a+edge,b+edge,Steel,false);
                    }
                }
            }
        }
    }
}
