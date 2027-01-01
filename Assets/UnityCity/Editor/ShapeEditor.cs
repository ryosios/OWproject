using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
namespace UnityCity
{
    [CustomEditor(typeof(ShapeMesh))]
    public class ShapeEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if(GUILayout.Button("面を再生成")) ((ShapeMesh)target).Rebuild();
        }
    }
    [CustomEditor(typeof(EdgeLayoutGroup))]
    public class EdgeEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if(GUILayout.Button("辺を同期")) Sync((EdgeLayoutGroup)target);
        }
        public static void Sync(EdgeLayoutGroup group)
        {
            if(group.TryGetComponent<CityBlock>(out var city))
            {
                CityBuilder.Apply(city,city.design,CityBuilder.Street(city));
                return;
            }
            var frames=EdgeLayoutGroup.Frames(group.Path(),group.height);
            var slots=group.GetComponentsInChildren<EdgeSlot>(true).Where(s=>s.transform.parent==group.transform).ToArray();
            if(slots.Any(s=>s.index>=frames.Length)) throw new ArgumentException("不要になる辺を退避してから再同期してください");
            for(int i=0;i<frames.Length;i++)
            {
                var f=frames[i];
                var slot=slots.SingleOrDefault(s=>s.index==i);
                if(!slot)
                {
                    var go=new GameObject("Edge_"+(i+1));
                    go.transform.SetParent(group.transform,false);
                    slot=go.AddComponent<EdgeSlot>();
                    slot.index=i;
                    go.AddComponent<MeshCollider>();
                    go.AddComponent<ShapeMesh>();
                    go.AddComponent<ExtrudeModifier>();
                    go.GetComponent<MeshRenderer>().sharedMaterial=group.material;
                    Undo.RegisterCreatedObjectUndo(go,"Create edges");
                }
                var surface=slot.GetComponent<ShapeMesh>();
                Undo.RecordObjects(new UnityEngine.Object[]{surface,slot.transform},"Align edge");
                slot.transform.localPosition=f.origin+Vector3.up*group.height/2;
                slot.transform.localRotation=Quaternion.Euler(0,f.Yaw,0);
                surface.size=new Vector2(f.length,group.height);
                surface.Rebuild();
            }
            foreach(var roof in group.GetComponentsInChildren<RoofMesh>())
                if(roof.perimeter==group) roof.Rebuild();
        }
    }
}
