using System;
using UnityEngine;
using UnityEditor;

namespace UnityCity
{
    [CustomEditor(typeof(PlotHouse))]
    public class PlotEditor : Editor
    {
        PlotHouse House => (PlotHouse)target;
        HousePlan draft;
        string error;
        bool drawing;
        Vector3? first, center;
        void ResetDraft()
        {
            draft=House.plan;
            error=null;
            drawing=false;
            first=center=null;
            Repaint();
            SceneView.RepaintAll();
        }
        void OnEnable() { ResetDraft(); Undo.undoRedoPerformed+=ResetDraft; }
        void OnDisable() => Undo.undoRedoPerformed-=ResetDraft;

        void Check()
        {
            try { HouseBuilder.Validate(House,draft); error=null; }
            catch (Exception e) { error=e.Message; }
            Repaint();
            SceneView.RepaintAll();
        }

        public override void OnInspectorGUI()
        {
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                EditorGUI.BeginChangeCheck();
                if (GUILayout.Button(drawing ? "描画を中止" : "床面に敷地の対角2点を指定"))
                {
                    drawing=!drawing;
                    first=null;
                    SceneView.RepaintAll();
                }
                if (drawing) EditorGUILayout.HelpBox("現在の床高で2点をクリック。建物も敷地中央に移動します。",MessageType.Info);
                draft.plot=EditorGUILayout.Vector2Field("敷地  間口 / 奥行 (m)",draft.plot);
                draft.size=EditorGUILayout.Vector3Field("建物  幅 / 階高 / 奥行 (m)",draft.size);
                draft.doorX=EditorGUILayout.FloatField("玄関 X (m)",draft.doorX);
                draft.plainFront=EditorGUILayout.Toggle("窓を省略",draft.plainFront);
                if (EditorGUI.EndChangeCheck()) Check();
                EditorGUILayout.LabelField("有効開口  1.00 × 2.20 m    枠  0.08 m");
                if (error!=null) EditorGUILayout.HelpBox(error,MessageType.Error);
                EditorGUILayout.HelpBox("水色は敷地、黄は玄関前の家具禁止範囲。選択を外す前に適用してください。",MessageType.Info);
                using (new EditorGUI.DisabledScope(error!=null || drawing))
                    if (GUILayout.Button("適用・再生成"))
                    {
                        try
                        {
                            int group=Undo.GetCurrentGroup();
                            HouseBuilder.Apply(House,draft);
                            if (center.HasValue)
                            {
                                Undo.RegisterCompleteObjectUndo(House.transform,"Move plot");
                                House.transform.position=center.Value;
                                Undo.CollapseUndoOperations(group);
                            }
                            ResetDraft();
                        }
                        catch(Exception e) { error=e.Message; }
                    }
                if (GUILayout.Button("変更案を破棄")) ResetDraft();
            }
        }

        void OnSceneGUI()
        {
            if (Application.isPlaying) return;
            var t=House.transform;
            if (drawing)
            {
                var ev=Event.current;
                HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
                var ray=HandleUtility.GUIPointToWorldRay(ev.mousePosition);
                if (new Plane(t.up,t.position).Raycast(ray,out var distance))
                {
                    Vector3 point=ray.GetPoint(distance);
                    if (first.HasValue)
                    {
                        var delta=t.InverseTransformVector(point-first.Value);
                        var extent=new Vector2(Mathf.Abs(delta.x),Mathf.Abs(delta.z));
                        using(new Handles.DrawingScope(Color.cyan,Matrix4x4.TRS((first.Value+point)/2,t.rotation,Vector3.one)))
                            Handles.DrawWireCube(Vector3.zero,new Vector3(extent.x,.03f,extent.y));
                        if (ev.type==EventType.MouseDown && ev.button==0 && !ev.alt)
                        {
                            center=(first.Value+point)/2;
                            draft.plot=extent;
                            drawing=false;
                            ev.Use();
                            Check();
                        }
                    }
                    else if (ev.type==EventType.MouseDown && ev.button==0 && !ev.alt)
                    {
                        first=point;
                        ev.Use();
                    }
                    if (ev.type==EventType.MouseMove) SceneView.RepaintAll();
                }
                return;
            }
            using (new Handles.DrawingScope(Matrix4x4.TRS(center ?? t.position,t.rotation,Vector3.one)))
            {
                Handles.color=Color.cyan;
                Handles.DrawWireCube(Vector3.up*.02f,new Vector3(draft.plot.x,.02f,draft.plot.y));
                Handles.ArrowHandleCap(0,Vector3.back*draft.plot.y/2,Quaternion.LookRotation(Vector3.back),1,EventType.Repaint);
                EditorGUI.BeginChangeCheck();
                var corner=Handles.Slider2D(new Vector3(draft.plot.x/2,.05f,draft.plot.y/2),
                    Vector3.up,Vector3.right,Vector3.forward,.18f,Handles.RectangleHandleCap,.1f);
                if (EditorGUI.EndChangeCheck()) { draft.plot=new Vector2(corner.x,corner.z)*2; Check(); }
                Handles.color=error==null?Color.yellow:Color.red;
                Handles.DrawWireCube(draft.KeepOut.center,draft.KeepOut.size);
                Handles.DrawWireCube(Vector3.up*draft.size.y/2,draft.size);
                var point=new Vector3(draft.doorX,1.1f,draft.Front-.25f);
                Handles.DrawWireCube(point,new Vector3(1,2.2f,.02f));
                EditorGUI.BeginChangeCheck();
                var moved=Handles.Slider(point,Vector3.right,1,Handles.ArrowHandleCap,.1f);
                if (EditorGUI.EndChangeCheck()) { draft.doorX=Mathf.Round(moved.x*100)/100; Check(); }
            }
        }
    }

    [CustomEditor(typeof(PlotStrip))]
    public class StripEditor : Editor
    {
        PlotStrip Strip => (PlotStrip)target;
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject,"m_Script","generated");
            serializedObject.ApplyModifiedProperties();
            try
            {
                var widths=Strip.Split();
                int old=Strip.generated ? Strip.generated.childCount : 0;
                EditorGUILayout.HelpBox($"現在 {old} 棟 → 案 {widths.Length} 棟。再分割は既存の子区画と編集内容を全て置き換えます。",MessageType.Info);
                using (new EditorGUI.DisabledScope(!Strip.palette || Application.isPlaying))
                    if (GUILayout.Button("分割・平屋生成") && (old==0 ||
                        EditorUtility.DisplayDialog("再分割",$"既存の{old}区画を削除し、{widths.Length}区画に新しいIDを発行します。","置換","戻る")))
                        Generate(Strip);
            }
            catch (Exception e) { EditorGUILayout.HelpBox(e.Message,MessageType.Error); }
        }

        static HousePlan Plan(PlotStrip strip,float width)
        {
            var p=HousePlan.Default;
            p.plot=new Vector2(width,strip.depth);
            p.size.x=width-.1f;
            p.plainFront=p.size.x<5.2f;
            p.size.z=Mathf.Min(7,strip.depth-1);
            return p;
        }

        public static void Generate(PlotStrip strip)
        {
            var widths=strip.Split();
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            const string label="Split plots";
            try
            {
                var root=new GameObject("Plots").transform;
                Undo.RegisterCreatedObjectUndo(root.gameObject,label);
                Undo.SetTransformParent(root,strip.transform,label);
                Undo.RegisterCompleteObjectUndo(root,label);
                root.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                float x=-strip.frontage/2;
                foreach (float width in widths)
                {
                    var house=new GameObject($"Plot {root.childCount+1}").AddComponent<PlotHouse>();
                    house.transform.SetParent(root,false);
                    house.transform.localPosition=Vector3.right*(x+width/2);
                    house.plotId=Guid.NewGuid().ToString("N");
                    house.buildingId=Guid.NewGuid().ToString("N");
                    house.grid=strip.palette.grid;
                    house.floor=strip.palette.floor;
                    house.accent=strip.palette.accent;
                    house.trim=strip.palette.trim;
                    Undo.RegisterCreatedObjectUndo(house.gameObject,label);
                    HouseBuilder.Apply(house,Plan(strip,width));
                    x+=width+strip.alley;
                }
                Undo.RegisterCompleteObjectUndo(strip,label);
                if (strip.generated) Undo.DestroyObjectImmediate(strip.generated.gameObject);
                strip.generated=root;
                Undo.CollapseUndoOperations(group);
            }
            catch { Undo.RevertAllDownToGroup(group); throw; }
        }

        void OnSceneGUI()
        {
            float[] widths;
            try { widths=Strip.Split(); } catch(ArgumentException) { return; }
            using (new Handles.DrawingScope(Color.cyan,Strip.transform.localToWorldMatrix))
            {
                float x=-Strip.frontage/2;
                foreach(float width in widths)
                {
                    var center=Vector3.right*(x+width/2);
                    Handles.DrawWireCube(center,new Vector3(width,.05f,Strip.depth));
                    Handles.DrawWireCube(center+Vector3.up*1.5f,Plan(Strip,width).size);
                    x+=width+Strip.alley;
                }
            }
        }
    }
}
