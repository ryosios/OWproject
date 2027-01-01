using UnityEngine;
namespace UnityCity
{
    public class PathLayoutGroup : BlockModifier,ISpatialGenerator
    {
        public void Generate(in GeneratorContext context)
        {
            var range=context.range;
            foreach(var item in range.path.Place(this,range.Point,range.Start,range.End))
                context.output.place(this,item.station,item.half,item.point,item.rotation,item.bounds);
        }

        [Tooltip("Catalog 未指定の場合の直接参照")]
        public GameObject prefab;
        [Tooltip("指定時は Asset Id から Prefab と占有寸法を取得")]
        public FurnitureCatalog catalog;
        public string assetId;
        public GameObject Model=>catalog?catalog.ItemFor(assetId).prefab:prefab;
        public Vector3 Clearance=>catalog?catalog.ItemFor(assetId).size:clearance;
        [Min(.1f)] public float spacing=4;
        public float lateral,height,yaw;
        [Min(0)] public float margin=1;
        public Vector3 clearance=new(1,2,1);

        public System.Collections.Generic.IEnumerable<float> Stations(float length)
        {
            if(!(margin>=0 && spacing>=.1f && float.IsFinite(spacing)) ||
                !float.IsFinite(Clearance.sqrMagnitude) || Mathf.Min(Clearance.x,Clearance.y,Clearance.z)<=0)
                throw new System.ArgumentException(name+" 配置間隔・余白・占有範囲を確認してください");
            foreach(var s in BlockLayout.Path(length,spacing))
                if(s>=margin && s<=length-margin) yield return s;
        }
    }
}
