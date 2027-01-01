using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UnityCity
{
    [CustomEditor(typeof(CityBlock))]
    public class CityInspector : Editor
    {
        CityBlock House => (CityBlock)target;
        BlockDesign draft;
        string error;
        CityBlock reference;
        float gap=8, along;
        bool survey;
        void ResetDraft() { draft=House.design; error=null; Repaint(); SceneView.RepaintAll(); }
        void OnEnable(){ ResetDraft(); Undo.undoRedoPerformed+=ResetDraft; }
        void OnDisable(){ Undo.undoRedoPerformed-=ResetDraft; }

        public override void OnInspectorGUI()
        {
            using var disabled=new EditorGUI.DisabledScope(Application.isPlaying);
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.LabelField("形状と階段",EditorStyles.boldLabel);
            draft.width=EditorGUILayout.FloatField("間口 (m)",draft.width);
            draft.depth=EditorGUILayout.FloatField("奥行 (m)",draft.depth);
            draft.taper=EditorGUILayout.FloatField("背面の片側縮小 (m)",draft.taper);
            var schedule=House.GetComponentsInChildren<FloorLayoutGroup>().FirstOrDefault(g=>g.enabled && g.transform.parent==House.transform);
            if(schedule)
            {
                try { draft=FloorLayoutGroup.Resolve(House,draft); }
                catch(ArgumentException e) { EditorGUILayout.HelpBox(e.Message,MessageType.Error); }
                EditorGUILayout.LabelField("階高 (m)",string.Join(" + ",draft.heights??Array.Empty<float>())+" = "+draft.Height);
            }
            else draft.heights=null;
            int levels=schedule?draft.Levels:EditorGUILayout.IntSlider("階数",draft.Levels,1,12);
            draft.upper=levels>1;
            draft.extraFloors=Mathf.Max(0,levels-2);
            var wing=(WingSide)EditorGUILayout.EnumPopup("背面の張り出し",draft.wing);
            if(wing!=WingSide.None && !draft.HasWing && draft.wingWidth==0)
            { draft.wingWidth=5; draft.wingDepth=6; }
            draft.wing=wing;
            if(draft.HasWing)
            {
                draft.wingWidth=EditorGUILayout.FloatField("張出幅 (m)",draft.wingWidth);
                draft.wingDepth=EditorGUILayout.FloatField("張出奥行 (m)",draft.wingDepth);
                EditorGUILayout.HelpBox("台形・後退は0。Roof は Hip / Mansard / Flat、Fit・All を指定します。",MessageType.Info);
            }
            draft.useSetback=House.TryGetComponent<SetbackModifier>(out var setback) && setback.enabled;
            if(draft.useSetback)
            {
                draft.setbackDistance=setback.distance;
                EditorGUILayout.LabelField("上階右側の後退 (Setback Modifier)",draft.Setback.ToString("F2")+" m");
            }
            else if (draft.upper) draft.setback=EditorGUILayout.FloatField("上階右側の後退 (m)",draft.setback);
            draft.entry=EditorGUILayout.FloatField("玄関 X",draft.entry);
            draft.hingeRight=EditorGUILayout.Toggle("右吊元",draft.hingeRight);
            draft.opensIn=EditorGUILayout.Toggle("内開き",draft.opensIn);
            draft.pinColumn=EditorGUILayout.Toggle("左柱を固定",draft.pinColumn);
            if (draft.pinColumn) draft.columnX=EditorGUILayout.FloatField("固定位置 X",draft.columnX);
            draft.left=(WindowPolicy)EditorGUILayout.EnumPopup("左側窓",draft.left);
            draft.fixedLeft=EditorGUILayout.Toggle("左側窓を固定",draft.fixedLeft);
            draft.right=(WindowPolicy)EditorGUILayout.EnumPopup("右側窓",draft.right);
            draft.fixedRight=EditorGUILayout.Toggle("右側窓を固定",draft.fixedRight);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("外観とテンプレート",EditorStyles.boldLabel);
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("template"));
            serializedObject.ApplyModifiedProperties();
            if (House.template && GUILayout.Button($"テンプレート v{House.template.style.version} を案に反映"))
                draft.style=House.template.style;
            draft.style.roofShape=(RoofShape)EditorGUILayout.EnumPopup("屋根",draft.style.roofShape);
            draft.style.arches=EditorGUILayout.Toggle("正面のアーチ",draft.style.arches);
            draft.style.plaster=EditorGUILayout.ColorField("壁色",draft.style.plaster);
            draft.style.roof=EditorGUILayout.ColorField("屋根色",draft.style.roof);
            draft.style.trimEdges=EditorGUILayout.MaskField("二重帯",draft.style.trimEdges,new[]{"正面","右","背面","左"})&15;
            draft.style.dirt=EditorGUILayout.Slider("地際の汚れ",draft.style.dirt,0,1);
            draft.style.plants=EditorGUILayout.IntSlider("植栽候補",draft.style.plants,0,40);
            draft.seed=EditorGUILayout.IntField("Seed",draft.seed);
            if(EditorGUI.EndChangeCheck()) { error=null; SceneView.RepaintAll(); }
            try
            {
                var all=CityBuilder.Street(House);
                var changes=CityBuilder.Changes(House,draft,all);
                var layout=ShellSettings.Capture(House,draft,false);
                if(layout.parts.Count>0) EditorGUILayout.LabelField($"階層から展開する部材 {layout.parts.Count} 件");
                if(layout.windows.Count>0) EditorGUILayout.LabelField($"配置する開口 {layout.windows.Count} 件");
                var list=string.Join("、",changes.Select(x=>x.Key.name+"（接触 "+x.Value.Length+"）"));
                EditorGUILayout.HelpBox("再生成対象  "+list+"\n未適用の案は選択解除で破棄されます。",MessageType.Info);
                if(GUILayout.Button("全体の干渉を検査"))
                {
                    LayoutPreview.Check(House,draft);
                    error=null;
                    Debug.Log("干渉なし",House);
                }
                if (GUILayout.Button("適用・隣接を再判定"))
                {
                    CityBuilder.Apply(House,draft,all);
                    ResetDraft();
                }
            }
            catch(ArgumentException e) { error=e.Message; }
            if (GUILayout.Button("案を破棄")) ResetDraft();
            if(GUILayout.Button("＋ 建物の輪郭 Path"))
                ModifierInspector.AddPathPart<FootprintPath>(House.transform,"Footprint Path");
            survey=EditorGUILayout.Foldout(survey,"支持面と向かいの間隔");
            if (survey) Survey();
            if (error!=null) EditorGUILayout.HelpBox(error,MessageType.Error);
        }

        void Survey()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("support"));
            serializedObject.ApplyModifiedProperties();
            try
            {
                if (House.support)
                {
                    var h=SiteSurvey.Measure(House.transform,draft,House.support);
                    EditorGUILayout.LabelField($"最高Y {House.transform.position.y+h.high:F3}   高低差 {h.high-h.low:F3}   入口段差 {h.high-h.threshold:F3}");
                    if (h.high-h.threshold>.2f)
                        EditorGUILayout.HelpBox("玄関の段差が20cmを超えます。外階段の設置または位置の変更が必要です。",MessageType.Warning);
                    if (GUILayout.Button("計測した高さと基礎を適用"))
                    {
                        var next=draft;
                        next.foundation=h.high-h.low+.02f;
                        MoveAndBuild(House.transform.position+Vector3.up*h.high,House.transform.rotation,next);
                    }
                }
                reference=(CityBlock)EditorGUILayout.ObjectField("基準棟",reference,typeof(CityBlock),true);
                gap=EditorGUILayout.FloatField("外壁間隔 (m)",gap);
                along=EditorGUILayout.FloatField("通り方向のずれ",along);
                if (reference && reference!=House)
                {
                    var point=SiteSurvey.Opposite(reference.transform,reference.design.depth,draft.depth,gap,along,House.transform.position.y);
                    EditorGUILayout.LabelField($"突起を除く幅の目安 {gap-.44f:F2} m");
                    if (GUILayout.Button("正面を向かい合わせて適用"))
                        MoveAndBuild(point,reference.transform.rotation*Quaternion.Euler(0,180,0),draft);
                }
            }
            catch (ArgumentException e) { EditorGUILayout.HelpBox(e.Message,MessageType.Error); }
        }

        void MoveAndBuild(Vector3 point,Quaternion rotation,BlockDesign design)
        {
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            try
            {
                Undo.RegisterCompleteObjectUndo(House.transform,"Place building");
                House.transform.SetPositionAndRotation(point,rotation);
                CityBuilder.Apply(House,design,CityBuilder.Street(House));
                Undo.CollapseUndoOperations(group);
                ResetDraft();
            }
            catch { Undo.RevertAllDownToGroup(group); throw; }
        }

        void OnSceneGUI()
        {
            if (Application.isPlaying) return;
            using var scope=new Handles.DrawingScope(Color.cyan,House.transform.localToWorldMatrix);
            LayoutPreview.Draw(House,draft);
            if(error!=null) LayoutPreview.Error(draft,error);
            float w=draft.width/2,z=draft.depth/2,t=draft.taper;
            for(int f=0;f<=draft.Levels;f++)
            {
                float y=draft.Base(f),cut=f>0 && draft.upper?draft.Setback:0;
                if(draft.HasWing)
                {
                    float l=draft.WingLeft,r=draft.WingRight;
                    Handles.DrawAAPolyLine(3,new Vector3(-w,y,-z),new Vector3(w,y,-z),new Vector3(w,y,z),
                        new Vector3(r,y,z),new Vector3(r,y,draft.Rear),new Vector3(l,y,draft.Rear),
                        new Vector3(l,y,z),new Vector3(-w,y,z),new Vector3(-w,y,-z));
                    continue;
                }
                Handles.DrawAAPolyLine(3,new Vector3(-w,y,-z),new Vector3(w-cut,y,-z),new Vector3(w-cut-t,y,z),
                    new Vector3(-w+t,y,z),new Vector3(-w,y,-z));
            }
            if(draft.HasWing)
            {
                float sign=draft.wing==WingSide.Left?1:-1;
                var at=new Vector3(sign*(draft.wingWidth-w),1,draft.Rear);
                EditorGUI.BeginChangeCheck();
                var end=Handles.Slider(at,Vector3.forward,1,Handles.ArrowHandleCap,.1f);
                var edge=Handles.Slider(at,Vector3.right*sign,1,Handles.ArrowHandleCap,.1f);
                if(EditorGUI.EndChangeCheck())
                {
                    draft.wingDepth=Mathf.Clamp(end.z-z,2,20);
                    draft.wingWidth=Mathf.Clamp(w+sign*edge.x,3,draft.width-1);
                    error=null; Repaint();
                }
            }
            if(draft.upper)
            {
                Handles.color=Color.yellow;
                Handles.DrawWireCube(new Vector3(BlockDesign.Stair,draft.Storey(0),0),new Vector3(1.4f,.2f,draft.StairHalfRun*2));
            }
            EditorGUI.BeginChangeCheck();
            var width=Handles.Slider(new Vector3(w,1,-z),Vector3.right,.8f,Handles.ArrowHandleCap,.05f);
            var depth=Handles.Slider(new Vector3(0,1,z),Vector3.forward,.8f,Handles.ArrowHandleCap,.05f);
            if(EditorGUI.EndChangeCheck())
            {
                draft.width=Mathf.Clamp(Mathf.Round(width.x*20)/10,8,30);
                error=null;
                draft.depth=Mathf.Clamp(Mathf.Round(depth.z*20)/10,8.6f,24);
                Repaint();
            }
            EditorGUI.BeginChangeCheck();
            var grip=Handles.Slider(new Vector3(draft.entry,1,-z-.3f),Vector3.right,1,Handles.ArrowHandleCap,.1f);
            if (EditorGUI.EndChangeCheck()) { draft.entry=Mathf.Round(grip.x*100)/100; Repaint(); }
        }
    }
}
