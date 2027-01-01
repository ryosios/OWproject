using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UnityCity
{
    [CustomEditor(typeof(BlockTransform))]
    public class LayoutBlockInspector:Editor
    {
        BlockTransform Selected=>(BlockTransform)target;
        CityBlock Owner=>Selected.GetComponentInParent<CityBlock>();
        string error;
        int selectedIndex;
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            if(Selected.Driven && !Selected.GetComponent<RoofMesh>())
            {
                if(Selected.TryGetComponent<WallGenerator>(out var wall) && Owner)
                {
                    var frame=WallFrame.All(Owner.design).FirstOrDefault(f=>f.edge==wall.edge);
                    EditorGUILayout.LabelField("輪郭から継承",frame.Slot.size.ToString("F2"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("tint"));
                    serializedObject.ApplyModifiedProperties();
                }
                else if(Selected.TryGetComponent<BlockGenerator>(out _) && Owner)
                {
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("tint"));
                    serializedObject.ApplyModifiedProperties();
                    using var lockEdit=new EditorGUI.DisabledScope(Application.isPlaying || EditorUtility.IsPersistent(Owner));
                    if(GUILayout.Button("建物を再生成"))
                    {
                        try { CityBuilder.Apply(Owner,Owner.design,CityBuilder.Street(Owner)); error=null; }
                        catch(ArgumentException ex) { error=ex.Message; }
                    }
                    if(error!=null) EditorGUILayout.HelpBox(error,MessageType.Error);
                }
                else EditorGUILayout.HelpBox("敷地の寸法は City Block から設定します",MessageType.Info);
                return;
            }
            EditorGUILayout.PropertyField(serializedObject.FindProperty("shape"));
            if(Selected.shape==BlockShape.Polygon) EditorGUILayout.PropertyField(serializedObject.FindProperty("polygon"),true);
            if(Selected.shape==BlockShape.Reference) EditorGUILayout.PropertyField(serializedObject.FindProperty("reference"));
            if(Selected.shape==BlockShape.Circle) EditorGUILayout.PropertyField(serializedObject.FindProperty("segments"));
            if(Selected.GetComponent<RoofMesh>())
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("tint"));
                serializedObject.ApplyModifiedProperties();
                EditorGUILayout.HelpBox("Perimeter がある場合は親の外周と高さを参照します。",MessageType.Info);
                return;
            }
            EditorGUILayout.PropertyField(serializedObject.FindProperty("partRotation"));
            var rect=serializedObject.FindProperty("rect");
            EditorGUILayout.LabelField("親の区画に対する寸法",EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            for(int i=0;i<3;i++)
            {
                int axis=i;
                if(GUILayout.Button("Stretch "+"XYZ"[i]))
                {
                    foreach(string key in new[]{"anchorMin","anchorMax","sizeDelta","anchoredPosition"})
                    {
                        var prop=rect.FindPropertyRelative(key);
                        var v=prop.vector3Value;
                        v[axis]=key=="anchorMax"?1:0;
                        prop.vector3Value=v;
                    }
                }
            }
            EditorGUILayout.EndHorizontal();
            foreach(string field in new[]{"anchorMin","anchorMax","pivot","anchoredPosition","sizeDelta"})
                EditorGUILayout.PropertyField(rect.FindPropertyRelative(field));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("tint"));
            if(serializedObject.ApplyModifiedProperties()) { error=null; SceneView.RepaintAll(); }
            if(!Owner)
            {
                EditorGUILayout.HelpBox("Prefab の原型です。建物内の配置先で展開します。",MessageType.Info);
                return;
            }
            using var disabled=new EditorGUI.DisabledScope(Application.isPlaying || EditorUtility.IsPersistent(Owner));
            try
            {
                var s=ShellSettings.Capture(Owner,Owner.design,false);
                if(s.instances.TryGetValue(Selected,out var list))
                {
                    selectedIndex=Mathf.Clamp(selectedIndex,0,list.Count-1);
                    if(list.Count>1)
                    {
                        int pick=EditorGUILayout.IntSlider("表示する区画",selectedIndex+1,1,list.Count)-1;
                        if(pick!=selectedIndex) { selectedIndex=pick; SceneView.RepaintAll(); }
                    }
                    EditorGUILayout.LabelField($"展開 {list.Count} 個   寸法 {list[selectedIndex].size:F3} m");
                }
                else EditorGUILayout.HelpBox("有効な配置先がありません",MessageType.Info);
                EditorGUILayout.LabelField($"建物全体の追加部材 {s.parts.Count} 個");
                if(GUILayout.Button("建物を再生成"))
                {
                    CityBuilder.Apply(Owner,Owner.design,CityBuilder.Street(Owner));
                    error=null;
                }
            }
            catch(ArgumentException e) { error=e.Message; }
            if(error!=null) EditorGUILayout.HelpBox(error,MessageType.Error);
        }

        void OnSceneGUI()
        {
            if(Selected.Driven || !Owner || Application.isPlaying || Event.current.type!=EventType.Repaint) return;
            using var scope=new Handles.DrawingScope(Owner.transform.localToWorldMatrix);
            try
            {
                var s=ShellSettings.Capture(Owner,Owner.design,false);
                if(!s.instances.TryGetValue(Selected,out var list)) return;
                int index=Mathf.Clamp(selectedIndex,0,list.Count-1);
                Handles.color=new Color(.3f,1,.9f,.6f);
                foreach(var r in list.Take(512)) Handles.DrawWireCube(r.center,r.size);
                var focus=list[index];
                Handles.color=Color.yellow;
                Handles.DrawWireCube(focus.center,focus.size);
                foreach(var part in s.parts)
                    if(focus.Intersects(part.bounds)) Handles.DrawWireCube(part.bounds.center,part.bounds.size);
                Handles.Label(focus.max,$"{Selected.name}  {index+1}/{list.Count}");
                Handles.color=Color.red;
                foreach(var cut in Selected.GetComponents<ExcludeModifier>())
                    if(cut.enabled) Handles.DrawWireCube(focus.center+cut.offset,cut.size);
            }
            catch(ArgumentException e) { LayoutPreview.Error(Owner.design,e.Message); }
        }
    }

    [CustomEditor(typeof(BlockLayoutGroup))]
    public class GroupInspector:Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            void Show(string key)=>EditorGUILayout.PropertyField(serializedObject.FindProperty(key));
            Show("mode");
            var mode=(Distribution)serializedObject.FindProperty("mode").enumValueIndex;
            if(mode==Distribution.Storeys) { Show("firstFloor"); Show("lastFloor"); }
            if(mode!=Distribution.Storeys)
            {
            Show("axis");
            if(mode==Distribution.FixedCount) Show("count");
            if(mode==Distribution.FixedPitch || mode==Distribution.AutoFit) Show("pitch");
            if(mode==Distribution.FixedPitch) Show("thickness"); else Show("gap");
            Show("padding"); Show("reverse");
            }
            if(serializedObject.ApplyModifiedProperties()) SceneView.RepaintAll();
            EditorGUILayout.HelpBox(mode switch {
                Distribution.Storeys=>"各階の床から上端までを Y 区画にします。1階始まり、Last Floor 0 は最上階まで。",
                Distribution.Elements=>"Block Layout Element の寸法と反復数を使います。対象外の子は親全体を参照します。",
                Distribution.Children=>"子を Hierarchy 順に1区画ずつ均等配置。",
                Distribution.FixedCount=>"指定個数の区画に子の一式を繰り返します。",
                Distribution.FixedPitch=>"中心間隔と部材幅を固定し、余りは両端に分けます。",
                _=>"Pitch を目安に個数を決め、余りを各区画へ均等に配分します。"
            },MessageType.Info);
        }
    }
}
