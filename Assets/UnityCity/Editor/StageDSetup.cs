using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using Object=UnityEngine.Object;
namespace UnityCity
{
    public static class StageDSetup
    {
        public const string Path="Assets/UnityCity/StageD/StageD.unity";
        public static void Create()
        {
            if(!Application.isBatchMode || File.Exists(Path)) throw new InvalidOperationException(Path);
            var scene=EditorSceneManager.OpenScene(StageC615Setup.Path);
            if(!AssetDatabase.IsValidFolder("Assets/UnityCity/StageD")) AssetDatabase.CreateFolder("Assets/UnityCity","StageD");
            var house=Object.FindFirstObjectByType<CityBlock>();
            var room=house.GetComponent<InteriorRoom>();
            room.catalog=AssetDatabase.LoadAssetAtPath<FurnitureCatalog>("Assets/UnityCity/StageB/Catalog.asset");
            room.layout=Object.Instantiate(room.layout);
            room.layout.name="Stage D Interior";
            void Add(string key,string asset,float x,float z,string mat="Oak")=>room.layout.rows.Add(new Placement{
                placementId=key,assetId=asset,surfaceId="Floor1",position=new Vector3(x,0,z),materialId=mat});
            Add("desk","Desk_A",-4,3);
            Add("chair1","Chair_A",-4,2,"Teal");
            Add("chair2","Chair_A",-4.8f,2,"Teal");
            Add("desk2","Desk_A",4,3);
            Add("crate","Crate_A",-3,-1.4f);
            Add("token","Token_A",-3,.7f,"Beacon");
            CityBuilder.Apply(house,house.design,new[]{house});
            var player=Object.FindFirstObjectByType<WalkPlayer>();
            var ground=player.tour.transform;
            var pavement=ground.Find("Paving");
            var road=ground.Find("Road");
            pavement.localScale=new Vector3(200,.3f,200);
            pavement.localPosition=new Vector3(0,-.16f,0);
            road.localScale=new Vector3(200,.04f,8);
            road.localPosition=new Vector3(0,-.022f,-12);
            for(int i=-3;i<=3;i++) if(i!=0)
            {
                var copy=Object.Instantiate(road,ground);
                copy.localPosition=road.localPosition+Vector3.forward*(24*i);
            }
            var street=new GameObject("Stage D Grid").AddComponent<StageDStreet>();
            street.player=player;
            street.seed=house;
            if(!EditorSceneManager.SaveScene(scene,Path)) throw new InvalidOperationException(Path);
            Build();
        }
        public static void Build()
        {
            if(!Application.isBatchMode) throw new InvalidOperationException();
            bool previous=PlayerSettings.enableFrameTimingStats;
            try
            {
                PlayerSettings.enableFrameTimingStats=true;
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Path},target=BuildTarget.StandaloneWindows64,
                    locationPathName="../StageDPlayer/StageD.exe",options=BuildOptions.Development});
                if(report.summary.result!=BuildResult.Succeeded) throw new InvalidOperationException(report.summary.result.ToString());
            }
            finally { PlayerSettings.enableFrameTimingStats=previous; }
        }
    }
}
