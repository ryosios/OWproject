using UnityEngine;

namespace UnityCity
{
    public partial class ShellGeometry
    {
        void FrontWall(int level)
        {
            float y=p.Base(level), l=-p.width/2,r=p.width/2-p.Inset(level);
            float cursor=l;
            void Wall(float x,float end,float bottom,float top) =>
                Box(x,end,y+bottom,y+top,front,front+.2f,style.plaster,true,true);
            void Opening(float x,bool entry,float width=1.3f,bool arch=false)
            {
                float half=entry?.5f:width/2,bottom=entry?0:.85f,top=entry?2.2f:2;
                float a=x-half,b=x+half;
                Wall(cursor,a,0,p.Storey(level));
                Wall(a,b,0,bottom);
                cursor=b;
                foreach(float edge in new[]{a-.05f,b+.05f})
                    Box(edge-.05f,edge+.05f,y+bottom,y+top,front-.09f,front+.2f,style.stone,false);
                if (!entry)
                {
                    Box(a-.12f,b+.12f,y+.74f,y+.85f,front-.17f,front+.2f,style.stone,false);
                    Vector3 s=new(a,y+bottom,front+.1f),t=new(b,y+bottom,front+.1f);
                    var glass=Y*1.8f;
                    Quad(s,t,t+glass,s+glass,style.frames,true,false);
                    Quad(t,s,s+glass,t+glass,style.frames,true,false);
                    Box(x-.025f,x+.025f,y+bottom,y+top,front+.02f,front+.08f,style.frames,false);
                }
                if (entry || !arch)
                {
                    Wall(a,b,top,p.Storey(level));
                    Box(a-.1f,b+.1f,y+top,y+top+.12f,front-.1f,front,style.stone,false);
                    return;
                }
                arches++;
                Vector3 Arc(int index,float radius) => new Vector3(x-radius*Mathf.Cos(index*Mathf.PI/12),
                    y+top+radius*Mathf.Sin(index*Mathf.PI/12),front);
                for(int i=0;i<12;i++)
                {
                    var u=Arc(i,half); var v=Arc(i+1,half);
                    var m=Arc(i,half+.105f); var n=Arc(i+1,half+.105f);
                    var c=u; var d=v; c.y=d.y=y+p.Storey(level);
                    var z=Z*.2f;
                    Prism(u,v,v+z,u+z,c,d,d+z,c+z,style.plaster);
                    Prism(u-Z*.09f,v-Z*.09f,v,u,m-Z*.09f,n-Z*.09f,n,m,style.stone,false);
                }
            }
            int count=Mathf.Max(2,Mathf.FloorToInt((r-l)/2.6f));
            bool entered=level!=0;
            // Explicit openings have already been handled by ModifiedWall.
            for(int i=0;i<count;i++)
            {
                float x=Mathf.Lerp(l,r,(i+.5f)/count);
                if (level==0 && (Mathf.Abs(x-p.entry)<1.65f || Mathf.Abs(x-p.Column)<1.03f)) continue;
                if (!entered && x>p.entry) { Opening(p.entry,true); entered=true; }
                Opening(x,false,1.3f,style.arches);
            }
            if (!entered) Opening(p.entry,true);
            Wall(cursor,r,0,p.Storey(level));
            Columns(level);
        }

        void Columns(int level)
        {
            if (level!=0) return;
            foreach(float x in new[]{p.Column,p.entry-.68f,p.entry+.68f})
            {
                if(x==p.Column?rules.customPillar:rules.customEntrance) continue;
                void Part(float radius,float low,float high) =>
                    Box(x-radius,x+radius,low,high,front-.22f,front,style.stone,false);
                Part(.15f,0,.3f); Part(.1f,.3f,(p.Storey(0)-.5f)); Part(.15f,(p.Storey(0)-.5f),p.Storey(0));
            }
        }

        void Trim(int level)
        {
            float inset=p.Inset(level);
            foreach(float top in new[]{2.8f,2.95f})
            {
                float y=p.Base(level+1)-3+top;
                Vector3[] ring={new(-p.Half(front),y,front),new(p.Half(front)-inset,y,front),
                    new(p.Half(back)-inset,y,back),new(-p.Half(back),y,back)};
                bool On(int i)
                {
                    int index=i%4;
                    if(p.HasWing && index==2) return false;
                    if((style.trimEdges&(1<<index))==0) return false;
                    return level!=p.Levels-1 || !rules.profile.Targets((WallFace)index) ||
                        rules.profile.Top(p,style.roofShape,(WallFace)index,front)>=y+.055f;
                }
                Vector3 Outer(Vector3 v) => v+new Vector3(v.x>0?.065f:-.065f,0,v.z>0?.065f:-.065f);
                for(int i=0;i<4;i++)
                {
                    if (!On(i)) continue;
                    var a=ring[i]; var b=ring[(i+1)%4]; var c=Outer(b); var d=Outer(a);
                    var up=Y*.055f;
                    Quad(a,b,c,d,style.stone,false);
                    Quad(a+up,d+up,c+up,b+up,style.stone,false);
                    Quad(d,d+up,c+up,c,style.stone,false);
                    if (!On(i+3)) Quad(a,a+up,d+up,d,style.stone,false);
                    if (!On(i+1)) Quad(c,c+up,b+up,b,style.stone,false);
                }
            }
        }

        void Roof()
        {
            float y=p.Height, inset=p.LowerWidth;
            if (inset>0)
            {
                var lower=PlanarShape.Footprint(p,0);
                var upper=PlanarShape.Footprint(p,1);
                Vector3 Edge(Vector2 point)=>new(point.x,p.Storey(0),point.y);
                var a=Edge(upper[1]); var b=Edge(lower[1]); var c=Edge(lower[2]); var d=Edge(upper[2]);
                if(rules.lower.mode==RoofFit.None)
                    Prism(a,b,c,d,a+Y*.65f,b+Y*.12f,c+Y*.12f,d+Y*.65f,style.roof);
                else
                {
                    var high=Y*(rules.lower.offset+rules.lower.rise);
                    var low=Y*rules.lower.offset;
                    var thickness=Y*.12f;
                    Prism(a+high,b+low,c+low,d+high,a+high+thickness,b+low+thickness,
                        c+low+thickness,d+high+thickness,style.roof);
                }
            }
            if(rules.roofPath?.Length>=3 && style.roofShape==RoofShape.Gable && rules.profile.mode==RoofFit.None)
                throw new System.ArgumentException("輪郭の切妻は Roof Modifier で壁の追従を設定してください");
            if(rules.roofPath?.Length>=3 || p.HasWing || style.roofShape==RoofShape.Hip || style.roofShape==RoofShape.Mansard)
            {
                CompoundRoof();
                return;
            }
            bool fitted=rules.profile.mode!=RoofFit.None;
            if(fitted) y+=rules.profile.offset;
            if (style.roofShape==RoofShape.Flat)
            {
                Slab(-p.Half(front),p.Half(front)-inset,-p.Half(back),p.Half(back)-inset,
                    front,back,y,y+.18f,style.roof);
                return;
            }
            foreach(int side in new[]{-1,1})
            {
                float z=side<0?front:0, end=side<0?0:back;
                Vector3 a=new(-p.Half(z),y,z),b=new(p.Half(z)-inset,y,z);
                Vector3 c=new(p.Half(end)-inset,y,end),d=new(-p.Half(end),y,end);
                Vector3 rise=Y*(side<0?.08f:1.7f),fall=Y*(side<0?1.7f:.08f);
                if(fitted)
                {
                    rise=Y*(side<0?0:rules.profile.rise);
                    fall=Y*(side<0?rules.profile.rise:0);
                }
                else Prism(a,b,c,d,a+rise,b+rise,c+fall,d+fall,style.plaster);
                var thick=Y*.14f;
                Prism(a+rise,b+rise,c+fall,d+fall,a+rise+thick,b+rise+thick,c+fall+thick,d+fall+thick,style.roof,fitted);
            }
        }

        void Scatter()
        {
            if(rules.customScatter)
            {
                foreach(var s in rules.points)
                {
                    var rotation=Quaternion.FromToRotation(Y,s.normal);
                    var xAxis=rotation*X*s.radius;
                    var zAxis=rotation*Z*s.radius;
                    var up=s.normal*s.height;
                    var a=s.center-xAxis-zAxis;
                    var b=s.center+xAxis-zAxis;
                    var c=s.center+xAxis+zAxis;
                    var d=s.center-xAxis+zAxis;
                    Prism(a,b,c,d,a+up,b+up,c+up,d+up,s.color,false);
                    plants++;
                }
                return;
            }
            for(int i=0;i<Mathf.Min(style.plants,Mathf.FloorToInt(p.width/.4f));i++)
            {
                var rng=new System.Random(unchecked(p.seed*7919+i*101));
                float x=-p.width/2+.2f+i*.4f;
                if (Mathf.Abs(x-p.entry)<1.25f) continue;
                float z=front-.38f-(float)rng.NextDouble()*.35f;
                float h=.12f+.34f*(float)rng.NextDouble();
                var plant=new Bounds(new Vector3(x,(h-.02f)/2,z),new Vector3(.26f,h+.02f,.26f));
                if(rules.exclusions.Exists(area=>area.Intersects(plant))) continue;
                Box(x-.13f,x+.13f,-.02f,h,z-.13f,z+.13f,new Color(.23f,.43f+h*.4f,.21f),false);
                plants++;
            }
        }
    }
}
