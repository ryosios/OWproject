using UnityEngine;
namespace UnityCity
{
    public partial class ShellGeometry
    {
        void Detail(FrontWindow w)
        {
            if(w.face!=WallFace.Front || w.detail==0) return;
            float y=p.Base(w.level)+w.Bottom,top=p.Base(w.level)+w.Top;
            var c=w.accent;
            void Part(float a,float b,float h,float k,float near,float far,Color tint)=>
                Box(a,b,h,k,front-far,front-near,tint,false);
            bool Has(WindowDetail flag)=>(w.detail&flag)!=0;
            if(Has(WindowDetail.Mullions))
            {
                Part(w.x-.03f,w.x+.03f,y,p.Base(w.level)+w.Crown,.02f,.08f,style.stone);
                Part(w.A,w.B,top-.34f,top-.29f,.02f,.08f,style.stone);
                Part(w.A-.1f,w.B+.1f,y-.09f,y,0,.21f,style.stone);
            }
            if(Has(WindowDetail.Shutters))
                foreach(int s in new[]{-1,1})
                {
                    float a=w.x+s*(w.width/2+.26f);
                    Part(a-.15f,a+.15f,y,top,.02f,.09f,c);
                    for(float h=y+.08f;h<top-.03f;h+=.13f)
                        Part(a-.14f,a+.14f,h,h+.035f,.09f,.13f,c*.75f);
                }
            if(Has(WindowDetail.Flowers))
            {
                Part(w.A,w.B,y-.18f,y+.02f,.12f,.43f,c);
                Part(w.A-.03f,w.B+.03f,y-.04f,y+.03f,.1f,.46f,style.stone);
                for(float a=w.A+.1f;a<w.B-.04f;a+=.18f)
                {
                    Part(a-.09f,a+.09f,y+.03f,y+.15f,.18f,.4f,new Color(.23f,.46f,.25f));
                    Part(a-.05f,a+.05f,y+.15f,y+.24f,.22f,.35f,new Color(.96f,.33f,.31f));
                }
            }
            if(Has(WindowDetail.Rail))
            {
                Part(w.A-.12f,w.B+.12f,y-.14f,y,0,.68f,style.stone);
                Part(w.A-.1f,w.B+.1f,y+.57f,y+.63f,.57f,.65f,c);
                foreach(int s in new[]{-1,1})
                {
                    float edge=w.x+s*(w.width/2+.07f);
                    Part(edge-.03f,edge+.03f,y+.57f,y+.63f,0,.65f,c);
                }
                for(int i=0;i<=10;i++)
                {
                    float a=Mathf.Lerp(w.A-.07f,w.B+.07f,i/10f);
                    Part(a-.022f,a+.022f,y,y+.58f,.58f,.63f,c);
                }
            }
            if(Has(WindowDetail.Awning))
            {
                float h=p.Base(w.level)+w.Crown+.06f;
                for(int i=0;i<9;i++)
                {
                    float a=Mathf.Lerp(w.A-.12f,w.B+.12f,i/9f),b=Mathf.Lerp(w.A-.12f,w.B+.12f,(i+1)/9f);
                    Color stripe=i%2==0?c:style.stone;
                    Vector3 u=new(a,h-.31f,front-.97f),v=new(b,h-.31f,front-.97f),
                        r=new(b,h,front),s=new(a,h,front);
                    var up=Y*.055f;
                    Prism(u,v,r,s,u+up,v+up,r+up,s+up,stripe,false);
                    Part(a,b,h-.47f,h-.31f,.92f,.97f,stripe);
                }
            }
        }
    }
}
