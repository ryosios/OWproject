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
    public static class StageC67Setup
    {
        static GameObject Child(Transform parent,string name)
        {
            var go=new GameObject(name);
            go.transform.SetParent(parent,false);
            return go;
        }
        static CityBlock[] Buildings(Scene scene)=>scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CityBlock>()).ToArray();
        public static void Create()
        {
            foreach(string stage in new[]{"StageC67","StageC68"})
            {
                var scene=EditorSceneManager.OpenScene(StageC66Setup.Path);
                string dir="Assets/UnityCity/"+stage;
                if(!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/UnityCity",stage);
                var all=Buildings(scene);
                foreach(var b in all)
                {
                    var room=b.GetComponent<InteriorRoom>();
                    string dest=dir+"/"+b.name+".asset";
                    if(!File.Exists(dest) && !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(room.layout),dest)) throw new InvalidOperationException(dest);
                    room.layout=AssetDatabase.LoadAssetAtPath<InteriorLayout>(dest);
                    var bands=Child(b.transform,"Cornice").AddComponent<BlockTransform>();
                    bands.shape=BlockShape.Footprint;
                    bands.tint=new Color(.95f,.85f,.63f);
                    bands.gameObject.AddComponent<ProfileGenerator>().width=.065f;
                    if(b.name=="Maison")
                    {
                        if(stage=="StageC68")
                        {
                            b.design.depth=11;
                            var floors=Child(b.transform,"Floor Schedule").AddComponent<FloorLayoutGroup>();
                            Child(floors.transform,"Ground").AddComponent<BlockLayoutElement>().preferred=4.5f;
                            var middle=Child(floors.transform,"Typical").AddComponent<BlockLayoutElement>();
                            middle.repeat=3;
                            middle.mode=ElementSize.Flexible;
                            Child(floors.transform,"Top").AddComponent<BlockLayoutElement>().preferred=3.5f;
                        }
                        foreach(var t in b.GetComponentsInChildren<BlockTransform>())
                        {
                            if(t.name=="Window Strip")
                            {
                                var holder=Child(t.transform.parent,"Second Floor").AddComponent<BlockLayoutGroup>();
                                holder.axis=LayoutAxis.Y;
                                holder.mode=Distribution.Storeys;
                                holder.firstFloor=holder.lastFloor=2;
                                t.transform.SetParent(holder.transform,false);
                                t.transform.localPosition=Vector3.zero;
                            }
                            if(t.name!="Upper Wall") continue;
                            t.rect.sizeDelta=Vector3.zero;
                            var g=t.GetComponent<BlockLayoutGroup>();
                            g.mode=Distribution.Storeys;
                            g.firstFloor=2;
                            var old=t.GetComponentInChildren<OpeningModifier>();
                            var window=old.GetComponent<BlockTransform>();
                            Object.DestroyImmediate(old);
                            window.shape=BlockShape.Arch;
                            window.rect.sizeDelta.y=1.36f;
                            window.gameObject.AddComponent<BooleanModifier>();
                            var frame=Child(window.transform,"Frame").AddComponent<ProfileGenerator>();
                            frame.GetComponent<BlockTransform>().tint=bands.tint;
                            frame.gameObject.AddComponent<OffsetModifier>().normal=.1f;
                            var glass=Child(window.transform,"Glass").AddComponent<SurfaceGenerator>();
                            glass.GetComponent<BlockTransform>().tint=new Color(.17f,.37f,.43f);
                            glass.gameObject.AddComponent<OffsetModifier>().normal=.025f;
                        }
                    }
                    CityBuilder.Apply(b,b.design,all);
                }
                if(!EditorSceneManager.SaveScene(scene,dir+"/"+stage+".unity")) throw new InvalidOperationException(stage);
            }
            Preview();
        }

public static void Preview()
        {
            if(!Application.isBatchMode) return;
            var scene=EditorSceneManager.OpenScene("Assets/UnityCity/StageC68/StageC68.unity");
            
            var b=Buildings(scene).Single(x=>x.name=="Maison");
            foreach(var other in Buildings(scene)) if(other!=b) other.gameObject.SetActive(false);
            var cam=Camera.main;
            var origin=b.transform.position;
            cam.transform.position=origin+new Vector3(14,13,-33);
            cam.transform.LookAt(origin+new Vector3(0,8,0));
            cam.fieldOfView=36;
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
                File.WriteAllBytes("Docs/StageC68.png",image.EncodeToPNG());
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

