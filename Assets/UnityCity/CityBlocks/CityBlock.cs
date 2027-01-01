using System;
using UnityEngine;

namespace UnityCity
{
    public enum WingSide { None,Left,Right }

    [Serializable]
    public struct BlockDesign
    {
        public float width,depth,taper,setback,entry;
        public int seed;
        public int extraFloors;
        public WingSide wing;
        public float wingWidth,wingDepth;
        public int Levels=>upper?2+extraFloors:1;
        public bool HasWing=>wing!=WingSide.None;
        public float WingLeft=>wing==WingSide.Left?-width/2:width/2-wingWidth;
        public float WingRight=>WingLeft+wingWidth;
        public float Rear=>-Front+(HasWing?wingDepth:0);
        public Rect MainRect=>new Rect(-width/2,Front,width,depth);
        public Rect WingRect=>new Rect(WingLeft,-Front,wingWidth,wingDepth);
        public float foundation;
        public bool upper,hingeRight,opensIn,pinColumn;
        public float columnX;
        public WindowPolicy left,right;
        public bool fixedLeft,fixedRight;
        public FacadeStyle style;
        public const float Start=-2.52f,End=2.52f,Stair=.75f;
        public static BlockDesign Default => new BlockDesign {width=10,depth=9,entry=-1.2f,seed=11,
            upper=true,style=FacadeStyle.Default,columnX=-3.7f};
        public float Half(float z) => width/2-taper*(z/depth+.5f);
        [HideInInspector] public float[] heights;
        public float Storey(int i)=>heights!=null && heights.Length==Levels && i>=0 && i<Levels?heights[i]:3;
        public float Base(int i)
        {
            float y=0;
            for(int j=0;j<i;j++) y+=Storey(j);
            return y;
        }
        public int LevelAt(float y)
        {
            if(y<0) return -1;
            for(int i=0;i<Levels;i++) if(y<Base(i+1)) return i;
            return Levels;
        }
        public float Height => Base(Levels);
        [HideInInspector] public bool useSetback;
        [HideInInspector] public float setbackDistance;
        public float Setback=>useSetback?setbackDistance:setback;
        public float Inset(int floor) => floor>0 ? Setback : 0;
        public float LeafX => entry+(hingeRight?.5f:-.5f);
        public float Column => pinColumn?columnX:-width/2+.32f;
        public float Angle => (hingeRight?-1:1)*(opensIn?-1:1)*95;
        public float WallOffset => .2f*Mathf.Sqrt(1+taper*taper/(depth*depth));
        public float Front => -depth/2;
        [HideInInspector] public float maxStep;
        [HideInInspector] public int minSteps;
        public int Steps(int floor)=>ArrayModifier.FitCount(Storey(floor),maxStep>0?maxStep:.18f,Mathf.Max(18,minSteps));
        public float StairHalfRun
        {
            get
            {
                int steps=18;
                for(int i=0;i<Levels-1;i++) steps=Mathf.Max(steps,Steps(i));
                return steps*.14f;
            }
        }
        public float Headroom => Storey(0)-.2f;
        public float LowerWidth => upper?Setback:0;

        public void Check()
        {
            if(extraFloors<0 || extraFloors>10) throw new ArgumentException("階数は1～12階です");
            if(depth<StairHalfRun*2+2.8f) throw new ArgumentException($"階段・踊り場に奥行 {StairHalfRun*2+2.8f:F2}m 以上が必要です");
            if(HasWing && !(wingWidth>=3 && wingWidth<=width-1 && wingDepth>=2 && wingDepth<=20 && taper==0 && Setback==0))
                throw new ArgumentException("L字は台形・後退なし、張出幅3m以上で主棟幅より1m以上小さく、張出奥行2～20mです");
            if (!(width>=8 && width<=30 && depth>=8.6f && depth<=24 && taper>=0 && taper<=(width-6)/2))
                throw new ArgumentException("幅8〜30m、奥行8.6〜24m、背面幅6m以上が必要です");
            if (!(Setback>=0 && (!upper || width/2-taper-Setback>=1.85f)))
                throw new ArgumentException("2階の後退が階段・踊り場に干渉します");
            if (!(entry>=-width/2+1.35f && entry<=width/2-1.35f) ||
                upper && Mathf.Abs(entry-Stair)<1.4f && opensIn)
                throw new ArgumentException("玄関の位置または開閉範囲が不正です");
            if (!(Mathf.Abs(Column)<=width/2-.12f && Mathf.Abs(Column-entry)>.85f))
                throw new ArgumentException("固定柱が外周または入口と干渉します");
            if (fixedLeft && left==WindowPolicy.NoWindows || fixedRight && right==WindowPolicy.NoWindows)
                throw new ArgumentException("保護された側窓を削除できません");
        }

        public bool Forbidden(InteriorRules.Box box,int level=0)
        {
            float rear=box.Center.z+box.Radius(Vector3.forward);
            if(HasWing && rear>-Front-.199f && (rear>Rear-.199f ||
                box.Center.x-box.Radius(Vector3.right)<WingLeft+.199f ||
                box.Center.x+box.Radius(Vector3.right)>WingRight-.199f)) return true;
            if (box.Center.x+box.Radius(Vector3.right)>Half(rear)-WallOffset-Inset(level)+.001f ||
                box.Center.x-box.Radius(Vector3.right)<-Half(rear)+WallOffset-.001f) return true;
            var zone=new InteriorRules.Box {bottom=new Vector3(entry,0,Front+.8f),
                size=new Vector3(1.4f,2.3f,1.2f), rotation=Quaternion.identity};
            if (level==0 && zone.Intersects(box)) return true;
            zone.bottom=Vector3.right*Stair;
            zone.size=new Vector3(1.4f,Storey(level),StairHalfRun*2+2.4f);
            return upper && zone.Intersects(box);
        }

        public static int TrimEnds(int mask)
        {
            int count=0;
            for(int i=0;i<4;i++) if (((mask>>i)&1)!=((mask>>((i+1)%4))&1)) count++;
            return count;
        }
    }

    [Serializable]
    public struct Contact
    {
        public int sign,level;
        public float from,to;
        public bool Covers(float a,float b) => from<b-.001f && to>a+.001f;
    }

    public class CityBlock : MonoBehaviour
    {
        public string buildingId;
        public FacadeTemplate template;
        public BlockDesign design=BlockDesign.Default;
        public BlockShell generated;
        public Material surface, doorMaterial;
        public Transform hinge;
        public MeshFilter support;
    }
}
