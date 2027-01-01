using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace UnityCity
{
    public static class StudioWalk
    {
        public static WalkPlayer Add(CityBlock b)
        {
            if(!b || !b.generated || Application.isPlaying || b.gameObject.scene!=SceneManager.GetActiveScene())
                throw new ArgumentException("アクティブなシーン内の生成済み建物を選択してください");
            var roots=b.gameObject.scene.GetRootGameObjects();
            bool Has<T>() where T:Component=>roots.Any(g=>g.GetComponentInChildren<T>(true));
            if(roots.SelectMany(g=>g.GetComponentsInChildren<CityBlock>(true)).Count()!=1 ||
                Has<InteriorTour>() || Has<InteriorRoom>() || Has<WalkPlayer>() || Has<Camera>())
                throw new ArgumentException("建物1棟、カメラ・室内・プレイヤーなしのシーンで使用してください");
            var catalog=AssetDatabase.LoadAssetAtPath<FurnitureCatalog>("Assets/UnityCity/StageA/Catalog.asset");
            var paving=AssetDatabase.LoadAssetAtPath<Material>("Assets/UnityCity/StageC5/Paving.mat");
            var road=AssetDatabase.LoadAssetAtPath<Material>("Assets/UnityCity/StageC5/Road.mat");
            if(!catalog || !paving || !road) throw new ArgumentException("室内カタログまたは地面の素材がありません");
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            try
            {
                var layout=ScriptableObject.CreateInstance<InteriorLayout>();
                layout.name=b.name+" Interior";
                layout.buildingId=b.buildingId;
                layout.revision=1;
                Undo.RegisterCreatedObjectUndo(layout,"Create interior");
                var room=Undo.AddComponent<InteriorRoom>(b.gameObject);
                Undo.RegisterCompleteObjectUndo(room,"Connect room");
                room.layout=layout;
                room.buildingId=b.buildingId;
                room.catalog=catalog;
                CityBuilder.Apply(b,b.design,new[]{b});
                var p=b.design;
                var tour=new GameObject("Walk Preview").AddComponent<InteriorTour>();
                tour.walkMode=true;
                tour.rooms=new[]{room};
                tour.transform.SetPositionAndRotation(b.transform.position,b.transform.rotation);
                float street=p.Front-5;
                StageASetup.Block(tour.transform,"Paving",new Vector3(0,-.16f,(street+p.Rear+8)/2),
                    new Vector3(p.width+36,.3f,p.Rear+8-street),paving);
                StageASetup.Block(tour.transform,"Road",new Vector3(0,-.21f,street-14),
                    new Vector3(p.width+36,.3f,28),road);
                Undo.RegisterCreatedObjectUndo(tour.gameObject,"Create walk space");
                var cam=new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag="MainCamera";
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=new Color(.77f,.87f,.94f);
                if(!Has<AudioListener>()) cam.gameObject.AddComponent<AudioListener>();
                var player=StageBSetup.AddPlayer(tour,b.transform.TransformPoint(p.entry,.04f,p.Front-9),cam);
                player.transform.rotation=b.transform.rotation;
                Undo.RegisterCreatedObjectUndo(player.gameObject,"Create player");
                Undo.CollapseUndoOperations(group);
                return player;
            }
            catch { Undo.RevertAllDownToGroup(group); throw; }
        }
    }
}
