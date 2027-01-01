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
    public static class StageC611Setup
    {
        public const string Path="Assets/UnityCity/StageC611/StageC611.unity";
        static CityBlock[] Buildings(Scene scene)=>scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CityBlock>()).ToArray();
        public static void Create()
        {
            var scene=EditorSceneManager.OpenScene("Assets/UnityCity/StageC610/StageC610.unity");
            string dir="Assets/UnityCity/StageC611";
            if(!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/UnityCity","StageC611");
            var all=Buildings(scene);
            foreach(var b in all)
            {
                var room=b.GetComponent<InteriorRoom>();
                string dest=dir+"/"+b.name+".asset";
                if(!File.Exists(dest) && !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(room.layout),dest)) throw new InvalidOperationException(dest);
                room.layout=AssetDatabase.LoadAssetAtPath<InteriorLayout>(dest);
                if(b.name=="Maison")
                {
                    var stairs=b.GetComponentInChildren<FloorGenerator>().gameObject.AddComponent<ArrayModifier>();
                    stairs.count=18;
                    stairs.maxPitch=.17f;
                    var schedule=b.GetComponentInChildren<FloorLayoutGroup>();
                    foreach(var old in b.GetComponentsInChildren<BlockLayoutGroup>().Where(g=>g.mode==Distribution.Storeys))
                    {
                        var link=old.gameObject.AddComponent<ReferenceLayoutGroup>();
                        link.source=schedule;
                        link.first=old.firstFloor;
                        link.last=old.lastFloor;
                        Object.DestroyImmediate(old);
                    }
                    var window=b.GetComponentInChildren<BooleanModifier>().transform;
                    var shutter=LayoutTools.Node(window,"Shutter Pair");
                    shutter.rect=new BlockRect{anchorMax=Vector3.up,pivot=Vector3.one*.5f,
                        anchoredPosition=new Vector3(-.195f,0,-.035f),sizeDelta=new Vector3(.19f,0,.06f)};
                    shutter.gameObject.AddComponent<MirrorModifier>();
                    var t=shutter.transform;
                    var green=new Color(.08f,.26f,.25f);
                    LayoutTools.Box(t,"Panel",Vector3.zero,Vector3.one,Vector3.zero,Vector3.zero,green);
                    var slat=LayoutTools.Box(t,"Slats",Vector3.right*.5f,Vector3.right*.5f,
                        new Vector3(.16f,.067f,.04f),new Vector3(0,.085f,-.01f),new Color(.21f,.48f,.44f));
                    var array=slat.gameObject.AddComponent<ArrayModifier>();
                    array.count=12;
                    array.offset=Vector3.up*.108f;
                    var hinge=LayoutTools.Box(t,"Hinges",Vector3.right*.5f,Vector3.right*.5f,
                        new Vector3(.205f,.047f,.045f),new Vector3(0,.16f,-.04f),new Color(.93f,.62f,.25f));
                    var hinges=hinge.gameObject.AddComponent<ArrayModifier>();
                    hinges.count=2;
                    hinges.offset=Vector3.up*1.04f;
                }
                CityBuilder.Apply(b,b.design,all);
            }
            if(!EditorSceneManager.SaveScene(scene,Path)) throw new InvalidOperationException(Path);
            Preview();
        }
public static void Preview()
        {
            if(!Application.isBatchMode) return;
            var scene=EditorSceneManager.OpenScene("Assets/UnityCity/StageC611/StageC611.unity");
            
            var b=Buildings(scene).Single(x=>x.name=="Maison");
            foreach(var other in Buildings(scene)) if(other!=b) other.gameObject.SetActive(false);
            GameObject.Find("Polygon Pavilion").SetActive(false);
            var cam=Camera.main;
            var origin=b.transform.position;
            cam.transform.position=origin+new Vector3(7,11,-24);
            cam.transform.LookAt(origin+new Vector3(0,10,-4));
            cam.fieldOfView=32;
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
                File.WriteAllBytes("Docs/StageC611.png",image.EncodeToPNG());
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



