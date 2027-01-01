using UnityEngine;

namespace UnityCity
{
    [DisallowMultipleComponent,AddComponentMenu("Unity City/Block Transform")]
    public class BlockTransform : MonoBehaviour
    {
        public bool Driven=>GetComponent<CityBlock>() || GetComponent<WallGenerator>() || GetComponent<RoofGenerator>() || GetComponent<FloorGenerator>();
        public static bool InLayout(Component item)
        {
            var block=item.GetComponentInParent<BlockTransform>();
            return block && !block.Driven;
        }

        public BlockShape shape;
        public Vector3 partRotation;
        public BlockTransform reference;
        public Vector2[] polygon=PlanarShape.Rectangle(-.5f,-.5f,.5f,.5f);
        [Range(3,128)] public int segments=32;

        public BlockTransform Source()
        {
            var node=this;
            for(int i=0;i<64 && node;i++)
            {
                if(node.shape==BlockShape.Reference)
                {
                    if(!node.reference) throw new System.ArgumentException(node.name+" の輪郭参照先がありません");
                    node=node.reference;
                }
                else if(node.shape==BlockShape.Inherit && !node.GetComponent<OpeningModifier>() &&
                    !node.Driven && !node.GetComponent<EdgeSlot>() && node.transform.parent && node.transform.parent.TryGetComponent<BlockTransform>(out var parent)) node=parent;
                else return node;
            }
            throw new System.ArgumentException("輪郭参照が循環しています");
        }
        public Vector2[] Path(Vector2 size,float scale=1)
        {
            var source=Source();
            var kind=ContourGeometry.Shape(source);
            float a=size.x/2,t=size.y/2;
            if(kind==BlockShape.Polygon)
            {
                if(source.polygon==null || System.Array.Exists(source.polygon,v=>Mathf.Abs(v.x)>.5f || Mathf.Abs(v.y)>.5f))
                    throw new System.ArgumentException("Polygon は中心基準で各軸 -0.5〜0.5 の範囲です");
                return PlanarShape.Validate(System.Array.ConvertAll(source.polygon,v=>Vector2.Scale(v,size)));
            }
            if(kind==BlockShape.Circle)
            {
                int n=Mathf.Clamp(source.segments,3,128);
                var ring=new Vector2[n];
                for(int i=0;i<n;i++) ring[i]=new Vector2(a*Mathf.Cos(i*2*Mathf.PI/n),t*Mathf.Sin(i*2*Mathf.PI/n));
                return ring;
            }
            if(kind==BlockShape.Footprint)
            {
                var house=source.GetComponentInParent<CityBlock>();
                if(!house) throw new System.ArgumentException("外周参照に CityBlock が必要です");
                return PlanarShape.Footprint(house.design,0);
            }
            if(kind!=BlockShape.Arch) return PlanarShape.Rectangle(-a,-t,a,t);
            var pts=new System.Collections.Generic.List<Vector2>{new(-a,-t),new(a,-t),new(a,t)};
            for(int i=1;i<ContourGeometry.Samples;i++)
                pts.Add(new(a*ContourGeometry.Cos(i),t+a*scale*Mathf.Sin(i*Mathf.PI/ContourGeometry.Samples)));
            pts.Add(new(-a,t));
            return pts.ToArray();
        }
        public BlockRect rect=new(){anchorMax=Vector3.one,pivot=Vector3.one*.5f};
        [Tooltip("子ブロックにも乗算する色")]
        public Color tint=Color.white;

        public Bounds Resolve(Bounds slot)=>new LayoutRange(slot,Color.white).Child(this).bounds;
    }
}
