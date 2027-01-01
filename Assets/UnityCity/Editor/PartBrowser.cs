using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace UnityCity
{
    public class PartBrowser : EditorWindow
    {
        [MenuItem("Tools/UnityCity/Parts")]
        public static void Open()=>GetWindow<PartBrowser>("建物の部材");

        CityBlock house;
        string query="",message;
        Vector2 scroll;
        bool onlyPrefabs,failed;
        GameObject[] library;
        int choice;
        readonly List<(Transform t,string path,string type,bool prefab)> rows=new();
        readonly Dictionary<BlockTransform,int> counts=new();

        void OnEnable()
        {
            Undo.undoRedoPerformed+=Refresh;
            EditorApplication.hierarchyChanged+=Refresh;
            EditorApplication.projectChanged+=Reload;
            Reload();
            OnSelectionChange();
        }
        void OnDisable()
        {
            Undo.undoRedoPerformed-=Refresh;
            EditorApplication.hierarchyChanged-=Refresh;
            EditorApplication.projectChanged-=Reload;
        }
        void Reload()
        {
            library=AssetDatabase.FindAssets("t:Prefab",new[]{StageC614Setup.Library})
                .Select(id=>AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id)))
                .Where(go=>go && go.GetComponent<BlockTransform>()).OrderBy(go=>go.name).ToArray();
            choice=Mathf.Clamp(choice,0,Math.Max(0,library.Length-1));
            Refresh();
        }
        void OnSelectionChange()
        {
            var t=Selection.activeTransform;
            var b=t?t.GetComponentInParent<CityBlock>():null;
            if(b && !EditorUtility.IsPersistent(b) && b!=house) { house=b; Refresh(); }
            Repaint();
        }
        void Refresh()
        {
            rows.Clear(); counts.Clear(); message=null;
            if(house)
            {
                foreach(var t in house.GetComponentsInChildren<Transform>(true))
                {
                    if(t==house.transform || t.GetComponentInParent<BlockShell>()) continue;
                    var names=t.GetComponents<MonoBehaviour>().Where(m=>m && m is BlockGenerator or BlockModifier or BlockLayoutElement or FloorLayoutGroup)
                        .Select(m=>m.GetType().Name);
                    rows.Add((t,AnimationUtility.CalculateTransformPath(t,house.transform),string.Join(" ",names),PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)));
                }
            }
            Repaint();
        }

        public static GameObject Attach(GameObject asset,Transform target)
        {
            if(!asset || !target || !PrefabUtility.IsPartOfPrefabAsset(asset) || !asset.TryGetComponent<BlockTransform>(out var block))
                throw new ArgumentException("配置する部材 Prefab と親を選択してください");
            var owner=target.GetComponentInParent<CityBlock>();
            if(!owner || EditorUtility.IsPersistent(owner) || target.GetComponentInParent<BlockShell>() || Application.isPlaying)
                throw new ArgumentException("編集可能な建物の原型を選択してください");
            if(asset.TryGetComponent<FacadeAnchor>(out var anchor))
            {
                if(!target.TryGetComponent<WallGenerator>(out var wall) || wall.edge!=WallFace.Front)
                    throw new ArgumentException("正面の Wall を選択してください");
                if(target.Cast<Transform>().Any(t=>t.TryGetComponent<FacadeAnchor>(out var a) && a.slot==anchor.slot))
                    throw new ArgumentException("この壁には同じ役割の部材があります");
            }
            else if(block.shape==BlockShape.Footprint)
            {
                if(target!=owner.transform) throw new ArgumentException("外周帯は建物のルートを選択してください");
            }
            else if(!target.GetComponent<BlockTransform>() || target==owner.transform || target.GetComponent<WallGenerator>())
                throw new ArgumentException("Window、Window Details、Window Crown などを選択してください");
            if(target.Cast<Transform>().Any(t=>PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject)==asset))
                throw new ArgumentException("選択した親に同じ Prefab があります");
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            try
            {
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(asset,target);
                Undo.RegisterCreatedObjectUndo(instance,"Add building part");
                CityBuilder.Apply(owner,owner.design,CityBuilder.Street(owner));
                Undo.CollapseUndoOperations(group);
                return instance;
            }
            catch { Undo.RevertAllDownToGroup(group); throw; }
        }

        void Run(Action action)
        {
            try { failed=false; action(); }
            catch(Exception e) { failed=true; message=e.Message; }
        }
        void OnGUI()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) { EditorGUILayout.LabelField("編集モードで使用してください"); return; }
            var next=(CityBlock)EditorGUILayout.ObjectField("建物",house,typeof(CityBlock),true);
            if(next!=house) { house=next; Refresh(); }
            if(!house || EditorUtility.IsPersistent(house)) { EditorGUILayout.HelpBox("シーン内の建物か子部材を選択してください。",MessageType.Info); return; }
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("ルートを選択")) Selection.activeGameObject=house.gameObject;
            if(GUILayout.Button("検査・展開数")) Run(()=>{
                counts.Clear();
                var s=LayoutPreview.Check(house,house.design);
                foreach(var pair in s.instances) counts[pair.Key]=pair.Value.Count;
                message=$"検査時の部材 {s.parts.Count+s.contours.Count+s.leafParts.Count} 個　開口 {s.windows.Count} 個";
            });
            if(GUILayout.Button("再生成")) Run(()=>CityBuilder.Apply(house,house.design,CityBuilder.Street(house)));
            EditorGUILayout.EndHorizontal();
            if(library!=null && library.Length>0)
            {
                EditorGUILayout.BeginHorizontal();
                choice=EditorGUILayout.Popup(choice,library.Select(a=>a.name).ToArray());
                if(GUILayout.Button("原型",GUILayout.Width(55))) EditorGUIUtility.PingObject(library[choice]);
                var t=Selection.activeTransform;
                using(new EditorGUI.DisabledScope(!t || t.GetComponentInParent<CityBlock>()!=house))
                    if(GUILayout.Button("選択中の親に追加",GUILayout.Width(135))) Run(()=>Selection.activeGameObject=Attach(library[choice],t));
                EditorGUILayout.EndHorizontal();
            }
            if(!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message,failed?MessageType.Error:MessageType.Info);
            EditorGUILayout.BeginHorizontal();
            query=EditorGUILayout.TextField(query,EditorStyles.toolbarSearchField);
            onlyPrefabs=GUILayout.Toggle(onlyPrefabs,"Prefab のみ",GUILayout.Width(100));
            EditorGUILayout.EndHorizontal();
            scroll=EditorGUILayout.BeginScrollView(scroll);
            foreach(var row in rows)
            {
                if(!row.t || onlyPrefabs && !row.prefab || (row.path+" "+row.type).IndexOf(query,StringComparison.OrdinalIgnoreCase)<0) continue;
                EditorGUILayout.BeginHorizontal();
                string title=(row.prefab?"◆ ":"")+row.t.name;
                if(row.t.TryGetComponent<BlockTransform>(out var block) && counts.TryGetValue(block,out int n)) title+=" ×"+n;
                if(GUILayout.Button(new GUIContent(title,row.path+"\n"+row.type),Selection.activeTransform==row.t?EditorStyles.boldLabel:EditorStyles.label))
                {
                    Selection.activeGameObject=row.t.gameObject;
                    EditorGUIUtility.PingObject(row.t.gameObject);
                }
                if(row.prefab && GUILayout.Button("原型",GUILayout.Width(55)))
                    EditorGUIUtility.PingObject(PrefabUtility.GetCorrespondingObjectFromSource(row.t.gameObject));
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.LabelField(row.path,EditorStyles.miniLabel);
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
