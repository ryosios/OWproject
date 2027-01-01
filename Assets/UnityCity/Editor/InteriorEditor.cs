using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UnityCity
{
    [CustomEditor(typeof(InteriorRoom))]
    public class InteriorEditor : Editor
    {
        InteriorRoom Room => (InteriorRoom)target;
        static readonly Dictionary<InteriorRoom,InteriorLayout> drafts = new Dictionary<InteriorRoom,InteriorLayout>();
        InteriorLayout draft;
        int selected, item, grid;
        Vector3 Snap(Vector3 point)
        {
            if(grid==0) return point;
            float step=grid==1?.25f:.5f;
            point.x=Mathf.Round(point.x/step)*step;
            point.z=Mathf.Round(point.z/step)*step;
            return point;
        }
        bool csv;
        bool correction;
        string message;

        void OnEnable()
        {
            Undo.undoRedoPerformed += Refresh;
            if (Room.layout) Reload();
        }

        void OnDisable()
        {
            Undo.undoRedoPerformed -= Refresh;
            drafts.Remove(Room);
            if (draft) DestroyImmediate(draft);
        }

        void Refresh()
        {
            if (draft && Room.layout && draft.revision != Room.layout.revision) Reload();
            Repaint();
            SceneView.RepaintAll();
        }

        void Reload()
        {
            if (draft) DestroyImmediate(draft);
            draft = Instantiate(Room.layout);
            draft.hideFlags = HideFlags.HideAndDontSave;
            drafts[Room] = draft;
            csv = false;
            correction = false;
            message = "";
            SceneView.RepaintAll();
        }

        void Record()
        {
            Undo.RegisterCompleteObjectUndo(draft, "Edit furniture");
            SceneView.RepaintAll();
            message = "";
        }

        void Edit(Placement p)
        {
            Record();
            var old = draft.rows[selected];
            if (!p.SamePose(old)) p.protectPose = true;
            if (!p.SameFinish(old)) p.protectMaterial = true;
            draft.rows[selected] = p;
        }

        public override void OnInspectorGUI()
        {
            if (!Room.layout || !Room.catalog) { DrawDefaultInspector(); return; }
            if (Application.isPlaying) { EditorGUILayout.LabelField("Play Mode"); return; }
            if (!draft) Reload();
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("catalog"));
            if(serializedObject.hasModifiedProperties)
            {
                var next=serializedObject.FindProperty("catalog").objectReferenceValue as FurnitureCatalog;
                string reason="カタログを指定してください";
                if(next && next.CanEdit(Room.layout.rows,out reason) && next.CanEdit(draft.rows,out reason))
                {
                    serializedObject.ApplyModifiedProperties();
                    message="";
                    item=0;
                }
                else
                {
                    message="カタログ変更を保留しました。"+reason;
                    serializedObject.Update();
                }
            }
            var catalog=Room.catalog;
            grid=EditorGUILayout.Popup("家具のXZスナップ",grid,new[]{"自由","25 cm","50 cm"});
            var rows=draft.rows;
            EditorGUILayout.LabelField(Room.name+"   /   Rev "+draft.revision,EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("選択を外す前に保存してください。未保存の案は選択解除で破棄されます。",MessageType.Info);
            if(!catalog.CanEdit(rows,out var issue))
            {
                EditorGUILayout.HelpBox(issue+"。カタログを修正するか、対応するカタログを選んでください。",MessageType.Error);
                if(GUILayout.Button("案を破棄して再読込")) Reload();
                return;
            }
            item=Mathf.Clamp(item,0,catalog.items.Length-1);
            if(csv)
            {
                EditorGUILayout.LabelField("CSV 全件プレビュー",EditorStyles.boldLabel);
                correction=EditorGUILayout.Toggle("案を手動修正",correction);
            }
            if (!csv || correction)
            {
                if (!csv)
                {
                item = EditorGUILayout.Popup("家具", item, catalog.items.Select(x=>x.id).ToArray());
                if (GUILayout.Button("＋ 配置"))
                {
                    Record();
                    selected = rows.Count;
                    var asset = catalog.items[item];
                    var desk = rows.Find(x=>catalog.ItemFor(x.assetId).hasTop);
                    bool onTop = asset.decoration && desk.placementId != null;
                    rows.Add(new Placement { placementId=Guid.NewGuid().ToString("N").Substring(0,10),
                        assetId=asset.id, materialId=catalog.finishes[0].name, protectPose=true, protectMaterial=true,
                        parentId=onTop ? desk.placementId : "", surfaceId=onTop ? "Top" : "Floor1" });
                }
                }
                if (rows.Count > 0)
                {
                    selected = EditorGUILayout.Popup("配置", Mathf.Clamp(selected,0,rows.Count-1),
                        rows.Select(x=>x.placementId+" / "+x.assetId).ToArray());
                    var p = rows[selected];
                    EditorGUI.BeginChangeCheck();
                    var surfaces = rows.Where(x=>x.placementId!=p.placementId && catalog.ItemFor(x.assetId).hasTop)
                        .Select(x=>x.placementId).ToList();
                    var floors=Room.TryGetComponent<CityBlock>(out var city) ? city.design.Levels : 1;
                    var labels=Enumerable.Range(1,floors).Select(i=>"Floor"+i).Concat(surfaces.Select(x=>x+" / Top")).ToArray();
                    int parent=string.IsNullOrEmpty(p.parentId)?Mathf.Max(0,Array.IndexOf(labels,p.surfaceId)):surfaces.IndexOf(p.parentId)+floors;
                    int choice=EditorGUILayout.Popup("支持面",parent,labels);
                    if (choice != parent)
                    {
                        p.parentId=choice<floors?"":surfaces[choice-floors];
                        p.surfaceId=choice<floors?labels[choice]:"Top";
                        p.position=Vector3.zero;
                    }
                    var position=EditorGUILayout.Vector3Field("ローカル位置",p.position);
                    if(position!=p.position) p.position=Snap(position);
                    var model=catalog.items.FirstOrDefault(x=>x.id==p.assetId);
                    if(model.prefab)
                    {
                        using(new EditorGUI.DisabledScope(true))
                            EditorGUILayout.ObjectField("表示モデル",model.prefab,typeof(GameObject),false);
                        EditorGUILayout.LabelField("占有寸法 (m)",model.size.ToString("F2"));
                        if(!model.useFinish) EditorGUILayout.HelpBox("表示には Prefab の素材を使用。配置素材はデータに保持します。",MessageType.Info);
                    }
                    p.yaw = EditorGUILayout.FloatField("Y 回転", p.yaw);
                    var finishes = catalog.finishes.Select(x=>x.name).ToArray();
                    p.materialId = finishes[EditorGUILayout.Popup("素材",Array.IndexOf(finishes,p.materialId),finishes)];
                    p.rust = EditorGUILayout.Slider("錆",p.rust,0,1);
                    p.dirt = EditorGUILayout.Slider("汚れ",p.dirt,0,1);
                    p.locked = EditorGUILayout.Toggle("CSV 全体ロック",p.locked);
                    p.protectPose = EditorGUILayout.Toggle("配置保護",p.protectPose);
                    p.protectMaterial = EditorGUILayout.Toggle("素材保護",p.protectMaterial);
                    if (EditorGUI.EndChangeCheck()) Edit(p);
                    using (new EditorGUI.DisabledScope(p.locked || rows.Exists(x=>x.parentId==p.placementId)))
                        if (GUILayout.Button("削除")) { Record(); rows.RemoveAt(selected); }
                }
            }
            string errors = InteriorCsv.Preview(Room, rows, csv, out var diff);
            if (diff.Length>0) EditorGUILayout.HelpBox(diff,MessageType.Info);
            if (errors.Length>0) EditorGUILayout.HelpBox(errors,MessageType.Error);
            try
            {
                using (new EditorGUI.DisabledScope(errors.Length>0 || diff.Length==0))
                    if (GUILayout.Button(csv?"全件適用して保存":"保存"))
                    {
                        InteriorCsv.Commit(Room,rows,draft.revision,csv);
                        Reload();
                    }
                if (GUILayout.Button("案を破棄して再読込")) Reload();
                if (GUILayout.Button("保存済み配置をCSV出力"))
                {
                    var path=EditorUtility.SaveFilePanel("CSV + JSON","",Room.name,"csv");
                    if (path!="") InteriorCsv.Export(path,Room.layout);
                }
                if (GUILayout.Button("CSV案を開く") && (diff.Length==0 ||
                    EditorUtility.DisplayDialog("変更案","現在の案を置き換えますか？","置き換え","戻る")))
                {
                    var path=EditorUtility.OpenFilePanel("CSV","","csv");
                    if (path!="")
                    {
                        var proposal=InteriorCsv.Import(path,Room);
                        Reload(); draft.rows=proposal; csv=true;
                    }
                }
            }
            catch (Exception e) { message=e.Message; }
            if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message,MessageType.Error);
            if (GUI.changed) SceneView.RepaintAll();
        }

        void OnSceneGUI()
        {
            if (Application.isPlaying || (csv && !correction) || !draft || selected>=draft.rows.Count || selected<0) return;
            var p=draft.rows[selected];
            InteriorRules.Box box;
            try { box=InteriorRules.Resolve(Room,draft.rows,p); }
            catch (ArgumentException) { return; }
            if (!(box.Center.sqrMagnitude<float.PositiveInfinity) || !(Mathf.Abs(p.yaw)<float.PositiveInfinity)) return;
            var basis=Room.transform.rotation * box.rotation * Quaternion.Inverse(p.Rotation);
            var point=Room.transform.TransformPoint(box.bottom);
            Handles.Label(point+Vector3.up*box.size.y,p.placementId);
            EditorGUI.BeginChangeCheck();
            var moved=Handles.PositionHandle(point,basis);
            if (EditorGUI.EndChangeCheck())
            {
                p.position+=Quaternion.Inverse(basis)*(moved-point);
                p.position.y=0;
                p.position=Snap(p.position);
                Edit(p); Repaint();
            }
        }

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        static void Draw(InteriorRoom room,GizmoType type)
        {
            if (Application.isPlaying || !room.layout || !room.catalog) return;
            var rows=drafts.TryGetValue(room,out var d) && d ? d.rows : room.layout.rows;
            var matrix=Gizmos.matrix;
            var color=Gizmos.color;
            try
            {
                foreach (var p in rows)
                {
                    try
                    {
                        var b=InteriorRules.Resolve(room,rows,p);
                        if (!(b.Center.sqrMagnitude < float.PositiveInfinity) || !(Mathf.Abs(p.yaw) < float.PositiveInfinity)) continue;
                        Gizmos.matrix=room.transform.localToWorldMatrix * Matrix4x4.TRS(b.Center,b.rotation,Vector3.one);
                        Gizmos.color=room.catalog.Finish(p.materialId).color;
                        var prefab=room.catalog.ItemFor(p.assetId).prefab;
                        if(!prefab) Gizmos.DrawCube(Vector3.zero,b.size);
                        else
                        {
                            var boxMatrix=Gizmos.matrix;
                            var origin=room.transform.localToWorldMatrix*Matrix4x4.TRS(b.bottom,b.rotation,prefab.transform.localScale);
                            foreach(var filter in prefab.GetComponentsInChildren<MeshFilter>())
                            {
                                if(!filter.sharedMesh) continue;
                                Gizmos.matrix=origin*prefab.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                                Gizmos.DrawMesh(filter.sharedMesh);
                            }
                            Gizmos.matrix=boxMatrix;
                        }
                        Gizmos.color=Color.black;
                        Gizmos.DrawWireCube(Vector3.zero,b.size);
                    }
                    catch (ArgumentException) { }
                }
            }
            finally { Gizmos.matrix=matrix; Gizmos.color=color; }
        }
    }
}
