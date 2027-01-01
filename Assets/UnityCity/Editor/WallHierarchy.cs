using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UnityCity
{
    public static class WallHierarchy
    {
        const string Label="Synchronize wall frames";

        public static void Sync(CityBlock house,BlockDesign design)
        {
            var frames=WallFrame.All(design).ToArray();
            var existing=house.GetComponentsInChildren<WallGenerator>(true)
                .Where(w=>w.transform.parent==house.transform).ToArray();
            if(existing.GroupBy(w=>w.edge).Any(set=>set.Count()>1))
                throw new ArgumentException(house.name+" 壁の識別子が重複しています");
            foreach(var old in existing)
            {
                if(frames.Any(edge=>edge.edge==old.edge)) continue;
                if(old.transform.childCount!=0 || old.GetComponents<Component>().Length>3)
                    throw new ArgumentException(old.name+" に編集内容があります。別の壁へ移してから輪郭を変更してください");
                Undo.DestroyObjectImmediate(old.gameObject);
            }
            if(!house.TryGetComponent<BlockTransform>(out _)) Undo.AddComponent<BlockTransform>(house.gameObject);
            void Ensure<T>(string label) where T:BlockGenerator
            {
                var attached=house.GetComponentsInChildren<T>(true).Where(g=>g.transform.parent==house.transform).ToArray();
                if(attached.Length>1) throw new ArgumentException(label+" が重複しています");
                if(attached.Length==1) return;
                var found=house.transform.Find(label);
                if(found && found.TryGetComponent<RoofModifier>(out var roof) && !roof.lowerRoof &&
                    !found.GetComponent<BlockTransform>())
                {
                    Undo.AddComponent<BlockTransform>(found.gameObject);
                    Undo.AddComponent<T>(found.gameObject);
                    return;
                }
                var go=new GameObject(label);
                go.transform.SetParent(house.transform,false);
                go.AddComponent<BlockTransform>();
                go.AddComponent<T>();
                Undo.RegisterCreatedObjectUndo(go,Label);
            }
            Ensure<FloorGenerator>("Floors");
            Ensure<RoofGenerator>("Roof");
            foreach(var frame in frames)
            {
                var wall=existing.FirstOrDefault(w=>w && w.edge==frame.edge);
                if(!wall)
                {
                    var go=new GameObject("Wall_"+frame.edge);
                    go.transform.SetParent(house.transform,false);
                    go.AddComponent<BlockTransform>();
                    wall=go.AddComponent<WallGenerator>();
                    wall.edge=frame.edge;
                    wall.edgeId=house.buildingId+"/"+frame.edge;
                    Undo.RegisterCreatedObjectUndo(go,Label);
                }
                var t=wall.transform;
                Undo.RecordObject(t,Label);
                t.SetLocalPositionAndRotation(frame.origin,Quaternion.Euler(0,frame.Yaw,0));
                t.localScale=Vector3.one;
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                if(frame.edge!=WallFace.Front) continue;
                // Before surface frames, both types of row were direct children.
                foreach(var child in house.transform.Cast<Transform>().ToArray())
                {
                    if(child.GetComponent<BlockTransform>()?.shape==BlockShape.Footprint || child.GetComponent<BlockGenerator>() is WallGenerator or FloorGenerator or RoofGenerator || child.GetComponent<CityBlock>() ||
                       !(child.GetComponent<FacadeLayoutGroup>() || child.GetComponent<BlockTransform>())) continue;
                    var pos=child.localPosition;
                    var rotation=child.localRotation;
                    var scale=child.localScale;
                    Undo.SetTransformParent(child,t,Label);
                    Undo.RecordObject(child,Label);
                    child.SetLocalPositionAndRotation(pos,rotation);
                    child.localScale=scale;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(child);
                }
            }
        }
    }

    [CustomEditor(typeof(WallGenerator))]
    public class WallInspector:Editor
    {
        WallGenerator Wall=>(WallGenerator)target;
        string error;
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var owner=Wall.GetComponentInParent<CityBlock>();
            if(!owner) { EditorGUILayout.HelpBox("CityBlock の直下で使用します",MessageType.Warning); return; }
            using var locked=new EditorGUI.DisabledScope(Application.isPlaying || EditorUtility.IsPersistent(owner));
            EditorGUILayout.LabelField("辺 ID",Wall.edgeId);
            EditorGUILayout.HelpBox("X は外から見て右、Y は上、−Z は壁の外側。原点は外面の下辺中央です。",MessageType.Info);
            if(GUILayout.Button("窓の反復列を追加")) LayoutTools.Add(LayoutTools.WindowStrip);
            if(GUILayout.Button("建物を再生成"))
            {
                try { CityBuilder.Apply(owner,owner.design,CityBuilder.Street(owner)); error=null; }
                catch(ArgumentException e) { error=e.Message; }
            }
            if(error!=null) EditorGUILayout.HelpBox(error,MessageType.Error);
        }
        void OnSceneGUI()
        {
            var owner=Wall.GetComponentInParent<CityBlock>();
            if(!owner || Event.current.type!=EventType.Repaint) return;
            var frame=WallFrame.All(owner.design).FirstOrDefault(e=>e.edge==Wall.edge);
            using var scope=new Handles.DrawingScope(Color.cyan,Wall.transform.localToWorldMatrix);
            Handles.DrawWireCube(frame.Slot.center,frame.Slot.size);
            Handles.Label(Vector3.up*frame.height,$"{Wall.edge}   {frame.length:F2} × {frame.height:F2} m");
            Handles.DrawLine(Vector3.zero,Vector3.back);
        }
    }
}
