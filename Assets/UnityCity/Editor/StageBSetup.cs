using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static UnityCity.StageASetup;

namespace UnityCity
{
    public static class StageBSetup
    {
        const string Dir="Assets/UnityCity/StageB/";
        const string Source="Assets/UnityCity/StageA/";
        static Material Mat(string id) => AssetDatabase.LoadAssetAtPath<Material>(Source+id+".mat");

        static Placement Floor(string id,string asset,float x,float z,string material) =>
            new Placement { placementId=id,assetId=asset,surfaceId="Floor1",position=new Vector3(x,0,z),materialId=material };

        static InteriorRoom Room(bool shop,FurnitureCatalog catalog)
        {
            var rows=new List<Placement> {
                Floor("desk01","Desk_A",-1.5f,.45f,"Oak"),
                new Placement { placementId="clock01",assetId="Clock_A",parentId="desk01",surfaceId="Top",
                    position=Vector3.right*.25f,materialId="Brass" },
                Floor("chair01","Chair_A",-.7f,-1.4f,shop?"Teal":"Oak"),
                Floor("chair02","Chair_A",.7f,-1.4f,shop?"Teal":"Oak"),
                Floor("crate01","Crate_A",-3,-1.4f,"Oak"),
                Floor("token01","Token_A",-3,.7f,"Beacon")
            };
            var wall=Mat(shop?"Blue":"Cream");
            var room=Build(shop?"ClockShop":"House",shop,catalog,wall,Mat("Floor"),Dir,rows);
            var t=room.transform;
            room.clearSize=new Vector3(8,4.2f,6);
            for(int i=0;i<10;i++)
            {
                float h=.17f*(i+1);
                Block(t,"Step "+(i+1),new Vector3(2.8f,h/2,-1.65f+i*.3f),
                    new Vector3(1.2f,h,.3f),i%2==0?Mat("Oak"):Mat("Floor"));
            }
            Block(t,"Landing",new Vector3(2.8f,.85f,2.1f),new Vector3(1.2f,1.7f,1.8f),Mat("Teal"));
            foreach(int sign in new[]{-1,1})
            {
                Block(t,"Upper",new Vector3(4.1f*sign,3.6f,0),new Vector3(.2f,1.2f,6),wall);
                Block(t,"Upper",new Vector3(0,3.6f,3.1f*sign),new Vector3(8.4f,1.2f,.2f),wall);
            }
            Block(t,"Ceiling",new Vector3(0,4.3f,0),new Vector3(8.4f,.2f,6.4f),wall);
            var light=new GameObject("Room light").AddComponent<Light>();
            light.transform.SetParent(t,false);
            light.transform.localPosition=new Vector3(0,3.6f,0);
            light.range=10;
            light.intensity=6;
            return room;
        }

        public static void Create()
        {
            if (!Application.isBatchMode || AssetDatabase.IsValidFolder("Assets/UnityCity/StageB"))
                throw new InvalidOperationException("New batch demo only");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
            AssetDatabase.CreateFolder("Assets/UnityCity","StageB");
            var catalog=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(Source+"Catalog.asset"));
            var beacon=new Material(Mat("Brass")) {name="Beacon",color=Color.cyan};
            beacon.EnableKeyword("_EMISSION");
            beacon.SetColor("_EmissionColor",Color.cyan*3);
            AssetDatabase.CreateAsset(beacon,Dir+"Beacon.mat");
            var items=new List<FurnitureCatalog.Item>(catalog.items) {
                new FurnitureCatalog.Item {id="Crate_A",size=Vector3.one*.85f,action=FurnitureCatalog.ActionKind.Crate},
                new FurnitureCatalog.Item {id="Token_A",size=new Vector3(.25f,1,.25f),action=FurnitureCatalog.ActionKind.Pickup}
            };
            catalog.items=items.ToArray();
            catalog.finishes=new List<Material>(catalog.finishes){beacon}.ToArray();
            AssetDatabase.CreateAsset(catalog,Dir+"Catalog.asset");
            var tour=new GameObject("Walk Tour").AddComponent<InteriorTour>();
            tour.walkMode=true;
            tour.rooms=new[]{Room(false,catalog),Room(true,catalog)};
            Block(tour.transform,"Ground",new Vector3(0,-.17f,0),new Vector3(60,.3f,60),Mat("Blue"));
            AddPlayer(tour,new Vector3(-5.5f,.03f,-8));
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene,Dir+"StageB.unity")) throw new InvalidOperationException();
        }

        internal static WalkPlayer AddPlayer(InteriorTour tour,Vector3 spawn,Camera camera=null)
        {
            var player=new GameObject("Player");
            player.transform.position=spawn;
            var motor=player.AddComponent<CharacterController>();
            motor.height=2;
            motor.center=Vector3.up;
            motor.radius=.3f;
            motor.skinWidth=.025f;
            motor.stepOffset=.2f;
            var walk=player.AddComponent<WalkPlayer>();
            walk.tour=tour;
            var cam=camera?camera:Camera.main;
            cam.nearClipPlane=.04f;
            cam.fieldOfView=75;
            walk.eyes=cam.transform;
            walk.eyes.SetParent(player.transform,false);
            walk.eyes.SetLocalPositionAndRotation(Vector3.up*1.86f,Quaternion.identity);
            return walk;
        }
    }
}
