using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
namespace UnityCity
{
    public static class StageC615Setup
    {
        public const string Path="Assets/UnityCity/StageC615/StageC615.unity";
        public static void Create()
        {
            if(!Application.isBatchMode || File.Exists(Path)) throw new InvalidOperationException("既存シーンを保護するため作成を中止しました");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            if(scene.rootCount!=0) throw new InvalidOperationException("空シーンが必要です");
            var house=BuildingStudio.CreateFromPlan(new StudioPlan(),Vector3.zero);
            StudioWalk.Add(house);
            if(!AssetDatabase.IsValidFolder("Assets/UnityCity/StageC615")) AssetDatabase.CreateFolder("Assets/UnityCity","StageC615");
            if(!EditorSceneManager.SaveScene(scene,Path)) throw new InvalidOperationException(Path);
            Preview();
        }
        public static void Preview()
        {
            EditorSceneManager.OpenScene(Path);
            var cam=Camera.main;
            cam.transform.position=new Vector3(13,10,-28);
            cam.transform.LookAt(new Vector3(0,5.7f,-1));
            string label="StageC615";
            cam.fieldOfView=33;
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
                File.WriteAllBytes("Docs/"+label+".png",image.EncodeToPNG());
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






