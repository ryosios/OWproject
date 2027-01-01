using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UnityCity
{
    public static class StageC6Setup
    {
        const string Dir="Assets/UnityCity/StageC6/";
        public const string Path=Dir+"StageC6.unity";
        public static void Create()
        {
            if(!Application.isBatchMode || AssetDatabase.IsValidFolder("Assets/UnityCity/StageC6"))
                throw new InvalidOperationException("StageC6 already exists");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
            AssetDatabase.CreateFolder("Assets/UnityCity","StageC6");
            var tour=new GameObject("C6 Walk").AddComponent<InteriorTour>();
            tour.walkMode=true;
            tour.rooms=new InteriorRoom[3];
            for(int i=0;i<3;i++)
            {
                var b=BuildingStudio.Create((BuildingPreset)(i+3),new Vector3((i-1)*18,0,i==1?1:0));
                var room=b.gameObject.AddComponent<InteriorRoom>();
                room.buildingId=b.buildingId;
                room.catalog=AssetDatabase.LoadAssetAtPath<FurnitureCatalog>("Assets/UnityCity/StageA/Catalog.asset");
                room.layout=ScriptableObject.CreateInstance<InteriorLayout>();
                room.layout.buildingId=b.buildingId;
                room.layout.revision=1;
                AssetDatabase.CreateAsset(room.layout,Dir+b.name+".asset");
                tour.rooms[i]=room;
                CityBuilder.Apply(b,b.design,CityBuilder.Street(b));
            }
            Material Ground(string name,Color color)
            {
                var mat=new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=color};
                AssetDatabase.CreateAsset(mat,Dir+name+".mat");
                return mat;
            }
            var pavement=Ground("Paving",new Color(.75f,.71f,.64f));
            var road=Ground("Road",new Color(.33f,.38f,.42f));
            var curb=Ground("Curb",new Color(.9f,.87f,.8f));
            StageASetup.Block(tour.transform,"Ground",new Vector3(0,-.17f,12),new Vector3(100,.3f,40),pavement);
            StageASetup.Block(tour.transform,"Street",new Vector3(0,-.24f,-28),new Vector3(100,.3f,40),road);
            StageASetup.Block(tour.transform,"Edge",new Vector3(0,-.14f,-8),new Vector3(100,.25f,.25f),curb);
            StageBSetup.AddPlayer(tour,new Vector3(0,.03f,-30));
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene,Path)) throw new InvalidOperationException(Path);
            Preview();
        }

        public static void Preview()
        {
            if(!Application.isBatchMode) return;
            EditorSceneManager.OpenScene(Path);
            var cam=Camera.main;
            cam.transform.position=new Vector3(7,42,-58);
            cam.transform.LookAt(new Vector3(0,6,2));
            cam.fieldOfView=25;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.75f,.86f,.91f);
            var rt=RenderTexture.GetTemporary(1680,840,24);
            cam.targetTexture=rt;
            cam.Render();
            var previous=RenderTexture.active;
            RenderTexture.active=rt;
            var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            image.Apply();
            File.WriteAllBytes("Docs/StageC6.png",image.EncodeToPNG());
            RenderTexture.active=previous;
            cam.targetTexture=null;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.DestroyImmediate(image);
        }
    }
}

