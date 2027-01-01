using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace UnityCity
{
    public static class StageC612Setup
    {
        public const string Path="Assets/UnityCity/StageC612/StageC612.unity";
        static CityBlock[] Buildings(Scene scene)=>scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CityBlock>()).ToArray();
        public static void Create()
        {
            var scene=EditorSceneManager.OpenScene("Assets/UnityCity/StageC611/StageC611.unity");
            string dir="Assets/UnityCity/StageC612";
            if(!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/UnityCity","StageC612");
            var all=Buildings(scene);
            foreach(var b in all)
            {
                var room=b.GetComponent<InteriorRoom>();
                string dest=dir+"/"+b.name+".asset";
                if(!File.Exists(dest) && !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(room.layout),dest)) throw new InvalidOperationException(dest);
                room.layout=AssetDatabase.LoadAssetAtPath<InteriorLayout>(dest);
                FacadeParts.Add(b,b.name=="Maison");
                CityBuilder.Apply(b,b.design,all);
            }
            if(!EditorSceneManager.SaveScene(scene,Path)) throw new InvalidOperationException(Path);
            Preview();
        }
public static void Preview()
        {
            if(!Application.isBatchMode) return;
            var scene=EditorSceneManager.OpenScene("Assets/UnityCity/StageC612/StageC612.unity");
            
            var b=Buildings(scene).Single(x=>x.name=="Maison");
            foreach(var other in Buildings(scene)) if(other!=b) other.gameObject.SetActive(false);
            GameObject.Find("Polygon Pavilion").SetActive(false);
            var cam=Camera.main;
            var origin=b.transform.position;
            cam.transform.position=origin+new Vector3(2,3.6f,-18);
            cam.transform.LookAt(origin+new Vector3(0,2.45f,-5));
            cam.fieldOfView=28;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.77f,.87f,.94f);
            var rt=RenderTexture.GetTemporary(1440,900,24);
            var old=RenderTexture.active;
            var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try
            {
                cam.targetTexture=rt;
                cam.Render();
                RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                image.Apply();
                File.WriteAllBytes("Docs/StageC612.png",image.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture=null;
                RenderTexture.active=old;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(image);
            }
        }
    }
}




