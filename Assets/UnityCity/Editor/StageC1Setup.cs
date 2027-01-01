using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UnityCity
{
    public static class StageC1Setup
    {
        const string Dir="Assets/UnityCity/StageC1/";
        static T Shared<T>(string path) where T:UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>("Assets/UnityCity/StageA/"+path);

        static Material Grid()
        {
            var tex=new Texture2D(256,256,TextureFormat.RGBA32,true){name="Grid",wrapMode=TextureWrapMode.Repeat};
            var pixels=new Color32[256*256];
            for(int y=0;y<256;y++)
                for(int x=0;x<256;x++)
                    pixels[y*256+x]=(x%64<2 || y%64<2) ? new Color32(131,107,83,255) : new Color32(240,215,174,255);
            tex.SetPixels32(pixels);
            tex.Apply();
            AssetDatabase.CreateAsset(tex,Dir+"Grid.asset");
            var mat=new Material(Shared<Material>("Cream.mat")) {name="Grid",color=Color.white,mainTexture=tex};
            AssetDatabase.CreateAsset(mat,Dir+"Grid.mat");
            return mat;
        }

        public static void Create()
        {
            if (!Application.isBatchMode || AssetDatabase.IsValidFolder("Assets/UnityCity/StageC1"))
                throw new InvalidOperationException("New batch demo only");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
            AssetDatabase.CreateFolder("Assets/UnityCity","StageC1");
            var house=new GameObject("Single Plot").AddComponent<PlotHouse>();
            house.plotId=Guid.NewGuid().ToString("N");
            house.buildingId=Guid.NewGuid().ToString("N");
            house.grid=Grid();
            house.trim=Shared<Material>("Oak.mat");
            house.accent=Shared<Material>("Teal.mat");
            house.floor=Shared<Material>("Floor.mat");
            var room=house.gameObject.AddComponent<InteriorRoom>();
            room.buildingId=house.buildingId;
            room.catalog=Shared<FurnitureCatalog>("Catalog.asset");
            room.layout=ScriptableObject.CreateInstance<InteriorLayout>();
            room.layout.buildingId=house.buildingId;
            room.layout.revision=1;
            AssetDatabase.CreateAsset(room.layout,Dir+"Interior.asset");
            HouseBuilder.Apply(house,HousePlan.Default);
            var strip=new GameObject("Multi Plot").AddComponent<PlotStrip>();
            strip.palette=house;
            strip.transform.position=Vector3.forward*16;
            var tour=new GameObject("Tour").AddComponent<InteriorTour>();
            tour.walkMode=true;
            tour.rooms=new[]{room};
            StageBSetup.AddPlayer(tour,new Vector3(0,.03f,-9));
            StageASetup.Block(tour.transform,"Ground",new Vector3(0,-.17f,7),new Vector3(80,.3f,66),Shared<Material>("Blue.mat"));
            var light=new GameObject("Interior light").AddComponent<Light>();
            light.transform.SetParent(house.transform,false);
            light.transform.localPosition=Vector3.up*2.7f;
            light.range=9;
            light.intensity=6;
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene,Dir+"StageC1.unity")) throw new InvalidOperationException();
        }
    }
}
