using System;
using UnityEditor;
using System.Linq;
using UnityEngine;
using UnityCity.Roads;

namespace UnityCity
{
    [CustomEditor(typeof(BlockModifier),true)]
    public class ModifierInspector : Editor
    {
        string error;

        static void PathButtons(BlockModifier m)
        {
            if(m is PathTransform)
                EditorGUILayout.HelpBox("親の両端から指定距離を除き、横位置と高さを加算します。Tint は子の帯に乗算します。",MessageType.Info);
            if(GUILayout.Button("＋ 子の経路範囲")) AddPathPart<PathTransform>(m.transform,"Path Range");
            if(GUILayout.Button("＋ Prefab の等間隔配置")) AddPathPart<PathLayoutGroup>(m.transform,"Path Layout");
            if(GUILayout.Button("＋ 断面の押し出し")) AddPathPart<SweepGenerator>(m.transform,"Sweep");
        }

        public static void AddPathPart<T>(Transform parent,string label) where T:BlockModifier
        {
            var child=new GameObject(label);
            child.transform.SetParent(parent,false);
            child.AddComponent<T>();
            Undo.RegisterCreatedObjectUndo(child,label);
            Selection.activeGameObject=child;
        }
        void OnSceneGUI()
        {
            if(Application.isPlaying || target is not BuildingModifier m || m.Owner is not CityBlock b) return;
            var p=b.design;
            LayoutPreview.Draw(b,p);
            using var scope=new Handles.DrawingScope(Color.yellow,b.transform.localToWorldMatrix);
            if(error!=null) LayoutPreview.Error(p,error);
            if(m is OpeningModifier w && !m.GetComponent<BlockTransform>() && (w.GetComponentInParent<FacadeLayoutGroup>() ||
                w.targetWall==WallFace.Front || w.targetWall==WallFace.Parent && !w.GetComponentInParent<WallTarget>()))
            {
                var row=w.GetComponentInParent<FacadeLayoutGroup>();
                float y=p.Base(row?(row.floors==FloorScope.Specific?row.story-1:row.floors==FloorScope.Ground?0:1):w.floor);
                var surface=w.GetComponentInParent<WallGenerator>();
                var basis=surface?surface.transform:b.transform;
                using var localScope=new Handles.DrawingScope(basis.localToWorldMatrix);
                var origin=basis.InverseTransformPoint(w.transform.position);
                var at=new Vector3(origin.x+w.offsetX,y+w.sill,(surface?0:p.Front)-.5f);
                EditorGUI.BeginChangeCheck();
                var x=Handles.Slider(at,Vector3.right,.8f,Handles.ArrowHandleCap,.05f);
                var h=Handles.Slider(at,Vector3.up,.8f,Handles.ArrowHandleCap,.05f);
                if(EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(w,"Move window");
                    w.offsetX=x.x-origin.x;
                    w.sill=Mathf.Max(.12f,h.y-y);
                    EditorUtility.SetDirty(w);
                    Repaint();
                }
            }
            if(m is RoofModifier roof)
            {
                var pt=new Vector3(p.width/2-p.LowerWidth,roof.lowerRoof?p.Storey(0):p.Height,roof.lowerRoof?p.Front:0);
                bool slope=roof.lowerRoof || roof.shape!=RoofShape.Flat;
                pt.y+=roof.profile.offset+(slope?roof.profile.rise:0);
                EditorGUI.BeginChangeCheck();
                var h=Handles.Slider(pt,Vector3.up,1,Handles.ArrowHandleCap,.05f);
                if(EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(roof,"Edit roof");
                    if(slope) roof.profile.rise=Mathf.Clamp(roof.profile.rise+h.y-pt.y,0,8);
                    else roof.profile.offset=Mathf.Clamp(roof.profile.offset+h.y-pt.y,-.7f,3);
                    EditorUtility.SetDirty(roof);
                    Repaint();
                }
            }
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var m=(BlockModifier)target;
            if(m is PathLayoutGroup path && path.catalog && path.catalog.items!=null)
            {
                var models=path.catalog.items.Where(i=>i.prefab).Select(i=>i.id).ToArray();
                int index=Array.IndexOf(models,path.assetId);
                if(models.Length==0) EditorGUILayout.HelpBox("カタログに Prefab がありません",MessageType.Warning);
                else
                {
                    int next=EditorGUILayout.Popup("登録モデル",index,models);
                    if(next>=0 && next!=index)
                    {
                        Undo.RecordObject(path,"Select catalog model");
                        path.assetId=models[next];
                        EditorUtility.SetDirty(path);
                    }
                    if(next>=0) EditorGUILayout.LabelField("占有寸法 (m)",path.Clearance.ToString("F2"));
                }
            }
            using var scope=new EditorGUI.DisabledScope(Application.isPlaying || EditorUtility.IsPersistent(m));
            try
            {
                if(m is IntersectionModifier junction && m.Owner is RoadNetwork network)
                {
                    EditorGUILayout.LabelField("承認済みの枝",string.IsNullOrEmpty(junction.branches)?"未承認":junction.branches);
                    if(junction.isActiveAndEnabled)
                    {
                        var planner=new RoadPlanner(network.plan.Copy(),network.support);
                        var node=junction.Search(planner);
                        EditorGUILayout.HelpBox(node.Label+" / "+node.arms.Count+"枝",MessageType.Info);
                        if(GUILayout.Button("この候補を承認"))
                        {
                            Undo.RecordObject(junction,"Bind junction");
                            junction.Bind(node);
                            EditorUtility.SetDirty(junction);
                            error=null;
                        }
                    }
                    if(GUILayout.Button("道路を再生成")) { RoadBuilder.Apply(network,network.plan); error=null; }
                }
                else if((m is ExcludeModifier || m is StreetTreeModifier || m is RoadSectionLayoutGroup || m is RoadBandGenerator || m is PathTransform || m is PathLayoutGroup || m is SweepGenerator) && m.Owner is RoadNetwork roads)
                {
                    if(m is RoadSectionLayoutGroup layout) SectionTools.Draw(layout);
                    if(m is RoadBandGenerator && m.GetComponentInParent<RoadSectionLayoutGroup>() is {custom:true})
                        EditorGUILayout.HelpBox("幅は Block Layout Element の Preferred、Min、Max、Weight で設定。Fit Content のときだけ Width を使用します。帯を除外するには Ignore Layout。",MessageType.Info);
                    if(m is RoadBandGenerator || m is PathTransform)
                    {
                        EditorGUILayout.HelpBox("基準は帯の中央。横位置は進行方向の右が正、上が高さです。従来の3帯では幅0で歩道なし。",MessageType.Info);
                        PathButtons(m);
                    }
                    if((m is PathTransform || m is PathLayoutGroup || m is SweepGenerator) && !m.GetComponentInParent<RoadBandGenerator>())
                        EditorGUILayout.HelpBox("車道または歩道の子に配置してください",MessageType.Warning);
                    if(m is RoadSectionLayoutGroup section && !roads.plan.roads.Exists(r=>r.id==section.routeId))
                        EditorGUILayout.HelpBox("対応する路線がありません。生成対象外です。",MessageType.Warning);
                    if(GUILayout.Button("道路を再生成")) { RoadBuilder.Apply(roads,roads.plan); error=null; }
                }
                else if((m is FootprintPath || m is PathTransform || m is PathLayoutGroup || m is SweepGenerator) && m.Owner is CityBlock city)
                {
                    if(m is FootprintPath || m is PathTransform)
                    {
                        EditorGUILayout.HelpBox("Floor は1階始まり。高さは階の床から、横位置は外側が正です。",MessageType.Info);
                        PathButtons(m);
                    }
                    if(!m.GetComponentInParent<FootprintPath>())
                        EditorGUILayout.HelpBox("建物の輪郭 Path の子に配置してください",MessageType.Warning);
                    else if(GUILayout.Button("建物を再生成"))
                    {
                        CityBuilder.Apply(city,city.design,CityBuilder.Street(city));
                        error=null;
                    }
                }
                else if(m is ExtrudeModifier && m.TryGetComponent<RoofMesh>(out var mesh))
                {
                    if(GUILayout.Button("屋根を再生成")) mesh.Rebuild();
                }
                else if(m is FacadeAnchor && m.Owner is CityBlock house)
                {
                    EditorGUILayout.HelpBox("子の寸法と配置は Block Transform で設定します。扉は左吊りを原型にしてください。",MessageType.Info);
                    if(GUILayout.Button("建物を再生成"))
                    {
                        CityBuilder.Apply(house,house.design,CityBuilder.Street(house));
                        error=null;
                    }
                }
                else if(m is BuildingModifier && m.Owner is CityBlock block)
                {
                    EditorGUILayout.LabelField("対象",block.name);
                    if(m is OpeningModifier && !m.GetComponent<BlockTransform>() && !m.GetComponentInChildren<BlockTransform>() &&
                        GUILayout.Button("反復する柵を追加")) LayoutTools.Add(LayoutTools.AttachRailing);
                    if(m is OpeningModifier && m.GetComponent<BlockTransform>())
                        EditorGUILayout.HelpBox("Block Transform の範囲を親壁の開口に使います。Kind、Arch、Depth が有効です。",MessageType.Info);
                    else if(m is OpeningModifier && m.GetComponentInParent<FacadeLayoutGroup>())
                        EditorGUILayout.HelpBox("親壁の列全体に適用します。階と配置は Row で設定します。",MessageType.Info);
                    ShellSettings.Capture(block,block.design,false);
                    if(GUI.changed) error=null;
                    if(GUILayout.Button("建物を再生成"))
                    {
                        CityBuilder.Apply(block,block.design,CityBuilder.Street(block));
                        error=null;
                    }
                }
                else EditorGUILayout.HelpBox("CityBlock または RoadNetwork の下に配置してください",MessageType.Warning);
            }
            catch(ArgumentException e) { error=e.Message; }
            if(error!=null) EditorGUILayout.HelpBox(error,MessageType.Error);
        }
    }
}
