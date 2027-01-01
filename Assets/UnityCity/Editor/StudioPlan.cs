using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace UnityCity
{
    [Serializable]
    public class StudioPlan
    {
        public string label="Olive Court";
        public float width=14,depth=11,ground=4.2f,typical=3.25f,rise=2.3f,eaves=.32f;
        public int levels=3,bays=5;
        public RoofShape roof=RoofShape.Hip;
        public Color plaster=new(.86f,.72f,.52f),tiles=new(.57f,.23f,.16f);
        public bool shade=true,flowers=true,shutters=true,rail=true,sideWindows=true,arches=true;
        public float Height=>ground+(levels-1)*typical;
        public float RequiredDepth=>levels==1?8.6f:Mathf.Max(8.6f,.28f*ArrayModifier.FitCount(levels==2?ground:Mathf.Max(ground,typical),.18f,18)+2.8f);
        public void Check()
        {
            if(string.IsNullOrWhiteSpace(label) || label.Contains("/")) throw new ArgumentException("建物名を指定してください（/ は使えません）");
            if(!(levels>=1 && levels<=12 && ground>=3 && ground<=5 && typical>=3 && typical<=5))
                throw new ArgumentException("1〜12階、階高3〜5mを指定してください");
            if(!(width>=8 && width<=30 && depth>=RequiredDepth && depth<=24))
                throw new ArgumentException($"間口8〜30m、奥行き{RequiredDepth:F2}〜24mが必要です");
            if(!(eaves>=0 && eaves<=2 && rise>=0 && rise<=8)) throw new ArgumentException("軒の出0〜2m、棟上げ0〜8mです");
            float minimum=1.18f+2*(shutters?.43f:.13f);
            int max=Mathf.Min(12,Mathf.FloorToInt((width-1.2f+.3f)/(minimum+.3f)));
            if(bays<3 || bays>max) throw new ArgumentException($"現在の間口と鎧戸では窓の列数は3〜{max}です");
        }

        internal void Configure(CityBlock b,ref BlockDesign p)
        {
            b.name=label.Trim();
            p.width=width; p.depth=depth; p.upper=levels>1; p.extraFloors=Mathf.Max(0,levels-2);
            p.style.plaster=plaster; p.style.roof=tiles; p.style.plants=0;
            var schedule=LayoutToolsParent(b.transform,"Floor Schedule").AddComponent<FloorLayoutGroup>();
            void Row(string name,float height,int repeat)
            {
                var e=LayoutToolsParent(schedule.transform,name).AddComponent<BlockLayoutElement>();
                e.preferred=height; e.repeat=repeat;
            }
            Row("Ground",ground,1);
            if(levels>1) Row("Typical",typical,levels-1);
            var modifier=b.GetComponentInChildren<RoofModifier>();
            modifier.shape=roof;
            modifier.profile.rise=roof==RoofShape.Flat?0:rise;
            modifier.profile.offset=0;
            foreach(var row in b.GetComponentsInChildren<FacadeLayoutGroup>())
            {
                bool lower=row.floors==FloorScope.Ground;
                if(!lower) { row.floors=FloorScope.AboveGround; row.name="Upper Floors"; }
                row.mode=RowMode.Horizontal; row.count=bays; row.padding=.6f;
                row.detail=WindowDetail.Mullions;
                if(lower && shade) row.detail|=WindowDetail.Awning;
                if(lower && flowers) row.detail|=WindowDetail.Flowers;
                if(shutters) row.detail|=WindowDetail.Shutters;
                if(!lower && rail) row.detail|=WindowDetail.Rail;
                var window=row.GetComponentInChildren<OpeningModifier>();
                window.arch=arches;
                window.height=lower?ground-1.83f:typical-1.75f;
            }
        }
        static GameObject LayoutToolsParent(Transform parent,string label)
        {
            var go=new GameObject(label);
            go.transform.SetParent(parent,false);
            return go;
        }
        internal void Finish(CityBlock b)
        {
            var generator=b.GetComponentInChildren<RoofGenerator>();
            Undo.RegisterCompleteObjectUndo(generator,"Configure contour roof");
            generator.useContour=true;
            generator.overhang=eaves;
            var floor=b.GetComponentInChildren<FloorGenerator>();
            Undo.RegisterCompleteObjectUndo(floor,"Configure floors");
            floor.planarFloors=true;
            floor.ceiling=true;
            FacadeParts.Add(b,false,true);
            FacadeParts.Part("Cornice",b.transform);
            if(!sideWindows) return;
            foreach(var wall in b.GetComponentsInChildren<WallGenerator>().Where(w=>w.edge!=WallFace.Front))
            {
                var holder=LayoutTools.Node(wall.transform,"Window Rows");
                var link=holder.gameObject.AddComponent<ReferenceLayoutGroup>();
                link.source=b.GetComponentInChildren<FloorLayoutGroup>();
                var strip=LayoutTools.WindowStrip(holder.transform);
                strip.rect.anchorMax=Vector3.one;
                strip.rect.sizeDelta=Vector3.zero;
                Undo.RegisterCreatedObjectUndo(holder.gameObject,"Add window rows");
            }
        }
    }

    public partial class BuildingStudio
    {
        [SerializeField] bool custom;
        [SerializeField] StudioPlan plan=new();
        Vector2 scroll;
        public static CityBlock CreateFromPlan(StudioPlan plan,Vector3 position)
        {
            plan.Check();
            return Create(BuildingPreset.GardenHouse,position,false,plan);
        }

        void PlanGUI()
        {
            using var locked=new EditorGUI.DisabledScope(Application.isPlaying);
            scroll=EditorGUILayout.BeginScrollView(scroll);
            EditorGUI.BeginChangeCheck();
            plan.label=EditorGUILayout.TextField("建物名",plan.label);
            placementCenter=EditorGUILayout.Vector3Field("中心位置 (m)",placementCenter);
            plan.width=EditorGUILayout.FloatField("間口 (m)",plan.width);
            plan.depth=EditorGUILayout.FloatField("奥行き (m)",plan.depth);
            plan.levels=EditorGUILayout.IntSlider("階数",plan.levels,1,12);
            plan.ground=EditorGUILayout.Slider("1階 (m)",plan.ground,3,5);
            if(plan.levels>1) plan.typical=EditorGUILayout.Slider("上階 (m)",plan.typical,3,5);
            EditorGUILayout.LabelField($"軒高 {plan.Height:F2} m　必要奥行き {plan.RequiredDepth:F2} m");
            plan.roof=(RoofShape)EditorGUILayout.EnumPopup("屋根",plan.roof);
            if(plan.roof!=RoofShape.Flat) plan.rise=EditorGUILayout.Slider("棟上げ (m)",plan.rise,0,8);
            plan.eaves=EditorGUILayout.Slider("軒の出 (m)",plan.eaves,0,2);
            plan.plaster=EditorGUILayout.ColorField("壁",plan.plaster);
            plan.tiles=EditorGUILayout.ColorField("屋根色",plan.tiles);
            plan.bays=EditorGUILayout.IntSlider("正面の列数",plan.bays,3,12);
            plan.arches=EditorGUILayout.Toggle("アーチ窓",plan.arches);
            plan.shutters=EditorGUILayout.Toggle("鎧戸",plan.shutters);
            plan.shade=EditorGUILayout.Toggle("1階の日除け",plan.shade);
            plan.flowers=EditorGUILayout.Toggle("1階の花壇",plan.flowers);
            if(plan.levels>1) plan.rail=EditorGUILayout.Toggle("上階の柵",plan.rail);
            plan.sideWindows=EditorGUILayout.Toggle("側面・背面の窓列",plan.sideWindows);
            if(EditorGUI.EndChangeCheck()) error=null;
            string problem=null;
            try { plan.Check(); } catch(ArgumentException ex) { problem=ex.Message; }
            if(problem!=null) EditorGUILayout.HelpBox(problem,MessageType.Warning);
            using(new EditorGUI.DisabledScope(problem!=null))
                if(GUILayout.Button("この位置に作成"))
                {
                    try
                    {
                        var b=CreateFromPlan(plan,placementCenter);
                        Selection.activeGameObject=b.gameObject;
                        SceneView.lastActiveSceneView?.FrameSelected();
                        placementCenter.x+=plan.width+4;
                        error=null;
                    }
                    catch(Exception ex) { error=ex.Message; }
                }
            if(GUILayout.Button("部材を検索・追加")) PartBrowser.Open();
            var selected=Selection.activeTransform?Selection.activeTransform.GetComponentInParent<CityBlock>():null;
            EditorGUILayout.HelpBox("歩行確認は空シーンに1棟だけ作成し、建物を選択してから追加します。",MessageType.Info);
            using(new EditorGUI.DisabledScope(!selected))
                if(GUILayout.Button("歩行確認を追加"))
                {
                    try { StudioWalk.Add(selected); error=null; } catch(Exception ex) { error=ex.Message; }
                }
            if(error!=null) EditorGUILayout.HelpBox(error,MessageType.Error);
            EditorGUILayout.EndScrollView();
        }
    }
}
