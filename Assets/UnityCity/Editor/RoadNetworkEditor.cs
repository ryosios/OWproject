using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UnityCity.Roads
{
    [CustomEditor(typeof(RoadNetwork))]
    public class RoadNetworkEditor:Editor
    {
        RoadNetwork Network=>(RoadNetwork)target;
        RoadPlan draft;
        RoadPlanner preview;
        int selected,index;
        bool draw,show=true,hideBridge,placing;
        float search=3;
        Vector3? pointer;
        string searchMessage;
        string error;
        List<Vector3> sketch=new();
        void OnEnable(){ Undo.undoRedoPerformed+=Reload; Reload(); }
        void OnDisable(){ Undo.undoRedoPerformed-=Reload; if(hideBridge)Hide(false); }
        void Reload()
        {
            if(!Network) return;
            draft=Network.plan.Copy();draw=placing=false;sketch.Clear();pointer=null;searchMessage=null;
            Refresh();
        }
        void Hide(bool hidden)
        {
            if(!Network || !Network.generated) return;
            foreach(Transform t in Network.generated)
                if(t.name=="Bridge" || t.name.EndsWith("stairs"))
                    if(hidden) SceneVisibilityManager.instance.Hide(t.gameObject,true);
                    else SceneVisibilityManager.instance.Show(t.gameObject,true);
        }
        void Refresh()
        {
            error=null; preview=null;
            try
            {
                Physics.SyncTransforms();
                preview=RoadSectionLayoutGroup.Prepare(Network,draft);
                preview.Build();
            }
            catch(ArgumentException ex){error=ex.Message;}
            Repaint(); SceneView.RepaintAll();
        }
        static string[] Choices={"候補","交差点を生成","立体交差を維持","接続しない"};
        public override void OnInspectorGUI()
        {
            if(Application.isPlaying) {EditorGUILayout.LabelField("編集は Play 停止後に行います");return;}
            if(!Network.support || !Network.material)
            {
                serializedObject.Update();
                EditorGUILayout.PropertyField(serializedObject.FindProperty("support"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("material"));
                if(serializedObject.ApplyModifiedProperties())Refresh();
                return;
            }
            EditorGUILayout.LabelField("道路と交差点",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("水色は道路外縁、黄は候補、緑は接続予定。選択解除前に適用してください。",MessageType.Info);
            EditorGUI.BeginChangeCheck();
            show=EditorGUILayout.Toggle("プレビュー",show);
            bool hide=EditorGUILayout.Toggle("橋を隠して編集",hideBridge);
            if(hide!=hideBridge){hideBridge=hide;Hide(hide);}
            if(draw)
            {
                EditorGUILayout.HelpBox("地面を左クリックして点を追加。Alt で視点操作。",MessageType.Info);
                using(new EditorGUI.DisabledScope(sketch.Count<2))
                    if(GUILayout.Button($"中心線を確定 ({sketch.Count}点)"))
                    {
                        selected=draft.roads.Count;
                        draft.roads.Add(new Route{name="Road "+(selected+1),smooth=sketch.Count>2,knots=sketch.ToList()});
                        draw=false;sketch.Clear();Refresh();
                    }
                if(GUILayout.Button("描画を中止")){draw=false;sketch.Clear();}
            }
            else if(GUILayout.Button("＋ 地面に道路を描く")) {draw=true;placing=false;show=true;}
            if(!draw && GUILayout.Button(placing?"交差点の指定を終了":"＋ Sceneで交差点を指定"))
            {
                placing=!placing;show=true;pointer=null;searchMessage=null;
            }
            if(placing)
            {
                search=EditorGUILayout.Slider("探索半径 (m)",search,.5f,12);
                EditorGUILayout.HelpBox(searchMessage??"接続したい交差位置を左クリックしてください。",MessageType.Info);
            }
            if(draft.roads.Count>0)
            {
                selected=EditorGUILayout.Popup("編集対象",Mathf.Clamp(selected,0,draft.roads.Count-1),draft.roads.Select(r=>r.name).ToArray());
                var road=draft.roads[selected];
                var s=road.style;
                road.name=EditorGUILayout.TextField("道路名",road.name);
                s.profile=(Profile)EditorGUILayout.EnumPopup("断面",s.profile);
                road.elevation=(Elevation)EditorGUILayout.EnumPopup("高さ",road.elevation);
                road.offset=EditorGUILayout.FloatField("高さ補正 (m)",road.offset);
                road.smooth=EditorGUILayout.Toggle("曲線",road.smooth);
                var section=Network.GetComponentsInChildren<RoadSectionLayoutGroup>(true).FirstOrDefault(g=>g.Owner==Network && g.routeId==road.id);
                if(section) EditorGUILayout.ObjectField("断面の編集先",section,typeof(RoadSectionLayoutGroup),true);
                else if(GUILayout.Button("道路を一括適用して断面ヒエラルキーを作成"))
                {
                    try
                    {
                        RoadBuilder.Apply(Network,draft);
                        RoadHierarchy.Create(Network,road);
                        EditorGUI.EndChangeCheck();
                        Reload();
                        return;
                    }
                    catch(ArgumentException ex){error=ex.Message;}
                }
                using(new EditorGUI.DisabledScope(section && section.isActiveAndEnabled))
                {
                s.width=EditorGUILayout.FloatField("路面幅",s.width);
                s.left=EditorGUILayout.FloatField("左歩道",s.left);
                s.right=EditorGUILayout.FloatField("右歩道",s.right);
                }
                if(s.profile==Profile.Standard)s.curb=EditorGUILayout.Slider("縁石高",s.curb,0,.2f);
                s.spacing=EditorGUILayout.FloatField("街灯間隔 (0で非表示)",s.spacing);
                if(road.knots.Count>0)
                {
                    index=EditorGUILayout.IntSlider("制御点",Mathf.Clamp(index,0,road.knots.Count-1),0,road.knots.Count-1);
                    road.knots[index]=EditorGUILayout.Vector3Field("座標",road.knots[index]);
                    using(new EditorGUILayout.HorizontalScope())
                    {
                        if(GUILayout.Button("中点追加"))
                        {
                            int k=Mathf.Min(index,road.knots.Count-2);
                            road.knots.Insert(k+1,(road.knots[k]+road.knots[k+1])/2);index=k+1;Refresh();
                        }
                        using(new EditorGUI.DisabledScope(road.knots.Count<=2))
                            if(GUILayout.Button("点を削除")){road.knots.RemoveAt(index);Refresh();}
                    }
                }
                var bridge=draft.bridges.Find(x=>x.route==road.id);
                if(bridge==null)
                {
                    if(GUILayout.Button("＋ 歩道橋"))
                    {
                        float station=preview==null?20:preview.tracks[selected].Length/2;
                        draft.bridges.Add(new Footbridge{route=road.id,distance=station});Refresh();
                    }
                }
                else
                {
                    EditorGUILayout.LabelField("歩道橋",EditorStyles.boldLabel);
                    bridge.distance=EditorGUILayout.FloatField("起点からの距離",bridge.distance);
                    bridge.height=EditorGUILayout.FloatField("橋面の標高",bridge.height);
                    bridge.run=EditorGUILayout.FloatField("階段の水平長",bridge.run);
                    bridge.left=EditorGUILayout.Toggle("左階段",bridge.left);
                    bridge.right=EditorGUILayout.Toggle("右階段",bridge.right);
                    if(GUILayout.Button("橋を撤去")) {draft.bridges.Remove(bridge);Refresh();}
                }
                if(GUILayout.Button("道路を撤去する案"))
                {
                    draft.roads.Remove(road);draft.bridges.RemoveAll(b=>b.route==road.id);
                    draft.choices.RemoveAll(c=>c.branches.Contains(road.id));Refresh();
                }
            }
            if(EditorGUI.EndChangeCheck()) Refresh();
            if(preview!=null)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("交差点の承認",EditorStyles.boldLabel);
                foreach(var n in preview.candidates.ToArray())
                {
                    EditorGUILayout.LabelField(n.Label+"  "+n.arms.Count+"枝",EditorStyles.boldLabel);
                    EditorGUI.BeginChangeCheck();
                    if(n.modifier)
                    {
                        EditorGUILayout.LabelField(n.modifier.name+" / "+Choices[(int)n.Mode]);
                        EditorGUI.EndChangeCheck();
                        continue;
                    }
                    var mode=(Decision)EditorGUILayout.Popup("接続",(int)n.choice.decision,Choices);
                    if(mode==Decision.Connect) n.choice.rounding=EditorGUILayout.Slider("角の丸み",n.choice.rounding,0,5);
                    if(EditorGUI.EndChangeCheck()){preview.Approve(n,mode);Refresh();break;}
                }
                if(preview!=null)
                {
                    foreach(var h in preview.heights)
                        EditorGUILayout.LabelField($"橋下の最小高さ {h.clearance:F2} m");
                    foreach(string warning in preview.warnings.Distinct())EditorGUILayout.HelpBox(warning,MessageType.Warning);
                    if(draft.choices.Any(c=>!preview.candidates.Any(n=>n.choice==c)) &&
                        GUILayout.Button("対応先を失った旧承認を解除"))
                    {
                        draft.choices.RemoveAll(c=>!preview.candidates.Any(n=>n.choice==c));Refresh();
                    }
                }
            }
            if(error!=null) EditorGUILayout.HelpBox(error,MessageType.Error);
            using(new EditorGUI.DisabledScope(draw || error!=null || preview==null))
                if(GUILayout.Button("道路と交差点を一括適用",GUILayout.Height(32)))
                {
                    try{RoadBuilder.Apply(Network,draft);Reload();Hide(hideBridge);}
                    catch(ArgumentException ex){error=ex.Message;}
                }
            if(GUILayout.Button("未適用の案を破棄"))Reload();
        }

        void OnSceneGUI()
        {
            if(Application.isPlaying || !Network.support) return;
            var ev=Event.current;
            if(placing && preview!=null)
            {
                HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
                if(Network.support.Raycast(HandleUtility.GUIPointToWorldRay(ev.mousePosition),out var supportHit,5000))
                {
                    pointer=supportHit.point;
                    if(ev.type==EventType.MouseMove) SceneView.RepaintAll();
                    if(ev.type==EventType.MouseDown && ev.button==0 && !ev.alt)
                    {
                        ev.Use();
                        var found=preview.candidates.Where(n=>RoadPlanner.Flat(n.center-supportHit.point).magnitude<=search).ToList();
                        if(found.Count!=1) searchMessage=$"候補 {found.Count} 件。1件になるよう中心と半径を調整してください。";
                        else if(found[0].modifier)
                        {
                            searchMessage=found[0].modifier.name+" の Intersection Modifier で接続を変更してください。";
                            placing=false;
                            pointer=null;
                        }
                        else
                        {
                            var target=found[0];
                            var menu=new GenericMenu();
                            for(int i=0;i<Choices.Length;i++)
                            {
                                var mode=(Decision)i;
                                menu.AddItem(new GUIContent(Choices[i]),target.choice.decision==mode,()=>
                                {
                                    preview.Approve(target,mode); placing=false;pointer=null; Refresh();
                                });
                            }
                            menu.ShowAsContext();
                        }
                        Repaint();
                    }
                }
                if(pointer.HasValue)
                    using(new Handles.DrawingScope(Color.yellow))
                        Handles.DrawWireDisc(pointer.Value+Vector3.up*.15f,Vector3.up,search);
            }
            if(draw)
            {
                HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
                if(Network.support.Raycast(HandleUtility.GUIPointToWorldRay(ev.mousePosition),out var hit,5000))
                {
                    if(ev.type==EventType.MouseDown && ev.button==0 && !ev.alt){ sketch.Add(hit.point);ev.Use();Repaint(); }
                    Handles.color=Color.yellow;
                    if(sketch.Count>0)Handles.DrawAAPolyLine(4,sketch.Append(hit.point).ToArray());
                    Handles.DrawWireDisc(hit.point,Vector3.up,.3f);
                    if(ev.type==EventType.MouseMove)SceneView.RepaintAll();
                }
            }
            if(!show)return;
            if(!draw && !placing && selected>=0 && selected<draft.roads.Count)
            {
                var r=draft.roads[selected];
                for(int i=0;i<r.knots.Count;i++)
                {
                    EditorGUI.BeginChangeCheck();
                    var point=Handles.PositionHandle(r.knots[i],Quaternion.identity);
                    if(EditorGUI.EndChangeCheck()){index=i;r.knots[i]=point;Refresh();}
                }
            }
            if(preview==null)return;
            using var scope=new Handles.DrawingScope(Color.cyan);
            foreach(var item in preview.placements)
                Handles.DrawWireCube(item.point+Vector3.up*.4f,Vector3.one*.8f);
            foreach(var t in preview.tracks)
            {
                var s=t.route.style;
                foreach(float offset in new[]{-s.width/2-s.left,0,s.width/2+s.right})
                {
                    Handles.color=offset==0?Color.white:Color.cyan;
                    Handles.DrawAAPolyLine(2,t.distances.Select(d=>t.At(d)+Vector3.up*.22f+
                        Vector3.Cross(Vector3.up,t.Direction(d))*offset).ToArray());
                }
            }
            foreach(var n in preview.candidates)
            {
                Handles.color=n.Mode==Decision.Connect?Color.green:Color.yellow;
                var pt=n.center+Vector3.up*.32f;
                Handles.DrawWireDisc(pt,Vector3.up,1.3f);
                Handles.Label(pt+Vector3.up,$"{n.arms.Count}枝  Y {n.center.y:F2}");
                foreach(var a in n.arms)
                {
                    var end=a.cut>0 ? a.Point : n.center+a.Dir*2;
                    Handles.DrawLine(pt,end+Vector3.up*.32f,3);
                    if(a.cut>0)
                    {
                        var lateral=Vector3.Cross(Vector3.up,a.Dir)*a.Style.width/2;
                        Handles.DrawLine(end+Vector3.up*.32f-lateral,end+Vector3.up*.32f+lateral,3);
                    }
                }
            }
            foreach(var h in preview.heights)
            {
                Handles.color=h.clearance<2.2f?Color.red:Color.green;
                Handles.DrawLine(h.point-Vector3.up*.4f,h.point-Vector3.up*(.4f+h.clearance),4);
                Handles.Label(h.point+Vector3.up*1.5f,$"橋下 {h.clearance:F2} m");
            }
        }
    }
}
