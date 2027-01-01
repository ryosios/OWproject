using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UnityCity
{
    public enum BuildingPreset { GardenHouse,Cafe,Terrace,Courtyard,Maison,CornerHouse }
    public partial class BuildingStudio : EditorWindow
    {
        BuildingPreset preset;
        Vector3 placementCenter;
        bool nestedWall;
        string error;

        [MenuItem("Unity City/Building Studio")]
        public static void ShowStudio()=>GetWindow<BuildingStudio>("Building Studio");

        void OnGUI()
        {
            custom=GUILayout.Toolbar(custom?1:0,new[]{"既存の原型","寸法から作成"})==1;
            if(custom) { PlanGUI(); return; }
            EditorGUILayout.LabelField("建物を追加",EditorStyles.boldLabel);
            preset=(BuildingPreset)EditorGUILayout.EnumPopup("原型",preset);
            if((int)preset>=(int)BuildingPreset.Courtyard)
                EditorGUILayout.HelpBox(preset==BuildingPreset.Maison?"5階・マンサード":preset==BuildingPreset.Courtyard?
                    "3階・背面左のL字・寄棟":"4階・背面右のL字・マンサード",MessageType.Info);
            if(preset!=BuildingPreset.Cafe && preset!=BuildingPreset.Terrace)
                nestedWall=EditorGUILayout.Toggle("上階を入れ子で作成",nestedWall);
            placementCenter=EditorGUILayout.Vector3Field("中心位置 (m)",placementCenter);
            EditorGUILayout.HelpBox("正面は −Z。作成後に建物で寸法、各階の Row で窓割り、Window で窓の形を編集できます。",MessageType.Info);
            using var locked=new EditorGUI.DisabledScope(Application.isPlaying);
            if(GUILayout.Button("この位置に作成"))
            {
                try
                {
                    var b=Create(preset,placementCenter,nestedWall && preset!=BuildingPreset.Cafe && preset!=BuildingPreset.Terrace);
                    Selection.activeGameObject=b.gameObject;
                    SceneView.lastActiveSceneView?.FrameSelected();
                    placementCenter.x+=18;
                    error=null;
                }
                catch(ArgumentException e) { error=e.Message; }
            }
            if(error!=null) EditorGUILayout.HelpBox(error,MessageType.Error);
        }

        public static CityBlock Create(BuildingPreset preset,Vector3 position)=>Create(preset,position,false);

        public static CityBlock Create(BuildingPreset preset,Vector3 position,bool nested)=>Create(preset,position,nested,null);
        static CityBlock Create(BuildingPreset preset,Vector3 position,bool nested,StudioPlan plan)
        {
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            var root=new GameObject(preset.ToString());
            try
            {
                var b=root.AddComponent<CityBlock>();
                root.transform.position=position;
                b.buildingId=Guid.NewGuid().ToString("N");
                b.surface=AssetDatabase.LoadAssetAtPath<Material>("Assets/UnityCity/StageC2/Block.mat");
                b.doorMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/UnityCity/StageA/Teal.mat");
                b.template=AssetDatabase.LoadAssetAtPath<FacadeTemplate>("Assets/UnityCity/StageC2/Arcade.asset");
                var p=BlockDesign.Default;
                bool cafe=preset==BuildingPreset.Cafe,terrace=preset==BuildingPreset.Terrace;
                p.upper=!cafe;
                p.width=cafe?13:terrace?11:10;
                p.setback=terrace?2.4f:0;
                p.entry=0;
                p.style.plaster=cafe?new Color(.9f,.55f,.33f):terrace?new Color(.48f,.68f,.73f):new Color(.96f,.82f,.57f);
                p.style.stone=new Color(.99f,.93f,.8f);
                p.style.frames=new Color(.13f,.24f,.27f);
                p.style.roof=terrace?new Color(.17f,.27f,.33f):new Color(.65f,.23f,.14f);
                p.style.plants=cafe?0:28;
                p.style.trimEdges=terrace?0:15;
                bool advanced=(int)preset>=(int)BuildingPreset.Courtyard;
                if(advanced)
                {
                    bool tower=preset==BuildingPreset.Maison;
                    p.extraFloors=tower?3:preset==BuildingPreset.Courtyard?1:2;
                    p.width=tower?10:14;
                    p.wing=tower?WingSide.None:preset==BuildingPreset.Courtyard?WingSide.Left:WingSide.Right;
                    p.wingWidth=6;
                    p.wingDepth=8;
                    p.style.plaster=tower?new Color(.82f,.56f,.43f):preset==BuildingPreset.Courtyard?
                        new Color(.93f,.81f,.59f):new Color(.54f,.72f,.69f);
                    p.style.roof=tower?new Color(.19f,.26f,.33f):preset==BuildingPreset.Courtyard?
                        new Color(.69f,.28f,.17f):new Color(.22f,.32f,.34f);
                }
                b.design=p;
                GameObject Child(string label,Transform parent)
                {
                    var go=new GameObject(label);
                    go.transform.SetParent(parent,false);
                    return go;
                }
                var roof=Child("Roof",root.transform).AddComponent<RoofModifier>();
                roof.shape=cafe || terrace?RoofShape.Flat:RoofShape.Gable;
                roof.profile.offset=cafe?.36f:.08f;
                if(advanced)
                {
                    roof.shape=preset==BuildingPreset.Courtyard?RoofShape.Hip:RoofShape.Mansard;
                    roof.profile.rise=2.65f;
                }
                if(terrace)
                {
                    var low=Child("Lower Roof",root.transform).AddComponent<RoofModifier>();
                    low.lowerRoof=true;
                    low.profile.rise=.51f;
                    low.profile.offset=.12f;
                }
                for(int f=0;f<(p.upper?2:1);f++)
                {
                    var row=Child((f+1)+"F Row",root.transform).AddComponent<FacadeLayoutGroup>();
                    row.floors=(FloorScope)f;
                    if(cafe) row.padding=.55f;
                    row.pitch=cafe?2.36f:terrace?2.6f:2.35f;
                    if(f==0 && !cafe) row.pitch=3;

                    row.detail=WindowDetail.Mullions | (cafe?WindowDetail.Awning:
                        terrace?(f==1?WindowDetail.Rail:WindowDetail.Plain):
                        WindowDetail.Shutters | WindowDetail.Flowers);
                    row.stretch=cafe || (terrace && f==1);
                    row.accent=cafe?new Color(.76f,.17f,.11f):terrace?new Color(.12f,.23f,.29f):new Color(.15f,.41f,.32f);
                    var window=Child("Window",row.transform).AddComponent<OpeningModifier>();
                    window.arch=!cafe && !terrace;
                    window.width=1.18f;
                    window.sill=cafe?.48f:terrace?.58f:.78f;
                    window.height=cafe?1.95f:terrace?1.68f:1.14f;
                }
                if(advanced)
                {
                    var upper=root.GetComponentsInChildren<FacadeLayoutGroup>().Single(g=>g.floors==FloorScope.Upper);
                    upper.floors=FloorScope.AboveGround;
                    upper.name="Upper Floors";
                    upper.detail=WindowDetail.Mullions | (preset==BuildingPreset.Maison?WindowDetail.Rail:
                        preset==BuildingPreset.Courtyard?WindowDetail.Shutters:WindowDetail.Flowers);
                    upper.GetComponentInChildren<OpeningModifier>().arch=preset!=BuildingPreset.Maison;
                }
                if(nested)
                {
                    if(!p.upper || p.Setback!=0) throw new ArgumentException("上階の反復には後退なしの2階建て以上を選択してください");
                    foreach(var row in root.GetComponentsInChildren<FacadeLayoutGroup>())
                        if(row.floors!=FloorScope.Ground) row.gameObject.SetActive(false);
                    LayoutTools.UpperWall(root.transform);
                }
                foreach(var row in root.GetComponentsInChildren<FacadeLayoutGroup>())
                {
                    if((row.detail&WindowDetail.Rail)==0) continue;
                    row.detail&=~WindowDetail.Rail;
                    LayoutTools.AttachRailing(row.GetComponentInChildren<OpeningModifier>().transform);
                }
                if(plan!=null)
                {
                    plan.Configure(b,ref p);
                    b.design=p;
                }
                Undo.RegisterCreatedObjectUndo(root,"Create building");
                if(plan!=null)
                {
                    WallHierarchy.Sync(b,p);
                    plan.Finish(b);
                }
                CityBuilder.Apply(b,p,CityBuilder.Street(b));
                Undo.CollapseUndoOperations(group);
                return b;
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                if(root) DestroyImmediate(root);
                throw;
            }
        }
    }
}
