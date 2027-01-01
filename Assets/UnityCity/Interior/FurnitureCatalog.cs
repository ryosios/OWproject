using System;
using UnityEngine;

namespace UnityCity
{
    [CreateAssetMenu(menuName="UnityCity/Furniture Catalog")]
    public class FurnitureCatalog : ScriptableObject
    {
        public enum ActionKind { Fixed, Crate, Pickup }
        [Serializable] public struct Item
        {
            public string id;
            [Tooltip("占有幅、高さ、奥行き (m)。Prefab の原点は底面中央")]
            public Vector3 size;
            public GameObject prefab;
            [Min(0)] public int prewarm;
            [Tooltip("室内のみ全描画スロットを配置素材で置換。オフならモデルの素材を維持")]
            public bool useFinish;
            public bool hasTop, decoration;
            public ActionKind action;
        }
        public Item[] items;
        public bool CanEdit(System.Collections.Generic.IEnumerable<Placement> rows,out string reason)
        {
            reason=null;
            if(items==null || items.Length==0 || finishes==null || finishes.Length==0 ||
                Array.Exists(finishes,m=>!m))
                reason="家具と素材をカタログに登録してください";
            else
            {
                var ids=new System.Collections.Generic.HashSet<string>();
                foreach(var item in items)
                    if(string.IsNullOrWhiteSpace(item.id) || !ids.Add(item.id))
                    {
                        reason="家具 ID が空または重複しています: "+item.id;
                        return false;
                    }
                foreach(var row in rows)
                {
                    if(!ids.Contains(row.assetId)) {reason="未登録の家具: "+row.assetId;break;}
                    if(!Array.Exists(finishes,m=>m.name==row.materialId)) {reason="未登録の素材: "+row.materialId;break;}
                }
            }
            return reason==null;
        }
        public Material[] finishes;

        public Item ItemFor(string id)
        {
            if(items!=null) foreach (var item in items) if (item.id == id) return item;
            throw new ArgumentException("未知の家具 " + id);
        }

        public Material Finish(string id)
        {
            if(finishes!=null) foreach (var finish in finishes) if (finish && finish.name == id) return finish;
            throw new ArgumentException("未知の素材 " + id);
        }
    }
}
