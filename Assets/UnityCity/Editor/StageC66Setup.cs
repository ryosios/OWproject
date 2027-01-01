using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace UnityCity
{
    public static class StageC66Setup
    {
        const string Root="Assets/UnityCity/";
        public const string Path=Root+"StageC66/StageC66.unity";
        public static readonly string[] Targets={"StageC2/StageC2","StageC3/StageC3","StageC4/StageC4",
            "StageC4/ModifierExamples","StageC5/StageC5","StageC6/StageC6","StageC65/StageC65"};

        static void ValidateScene(Scene scene)
        {
            foreach(var t in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)))
                if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0 ||
                    PrefabUtility.GetPrefabInstanceStatus(t.gameObject)==PrefabInstanceStatus.MissingAsset)
                    throw new InvalidOperationException(scene.name+" 未解決の参照 "+t.name);
        }

        static float Compare(Mesh before,Mesh after,string label)
        {
            var vertices=before.vertices;
            var next=after.vertices;
            if(vertices.Length!=next.Length || !before.triangles.SequenceEqual(after.triangles))
                throw new InvalidOperationException(label+" トポロジー変更 "+vertices.Length+" / "+next.Length);
            float deviation=0;
            for(int i=0;i<vertices.Length;i++) deviation=Mathf.Max(deviation,Vector3.Distance(vertices[i],next[i]));
            if(!(deviation<.00001f)) throw new InvalidOperationException(label+" 頂点差 "+deviation);
            return deviation;
        }

        static CityBlock[] Buildings(Scene scene)=>scene.GetRootGameObjects()
            .SelectMany(o=>o.GetComponentsInChildren<CityBlock>(true)).ToArray();

        public static void Migrate()
        {
            if(!Application.isBatchMode) throw new InvalidOperationException();
            foreach(bool save in new[]{false,true})
            foreach(string target in Targets)
            {
                var scene=EditorSceneManager.OpenScene(Root+target+".unity");
                ValidateScene(scene);
                var blocks=Buildings(scene);
                if(blocks.Length==0) throw new InvalidOperationException(target);
                float delta=0;
                foreach(var b in blocks)
                {
                    var shell=b.generated;
                    int prefabs=b.GetComponentsInChildren<Transform>(true).Count(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject));
                    // Original C4 predates roof fitting. Keep the accepted flat roof at its original height.
                    if(target=="StageC4/StageC4" && shell.settings.overrideRoof && shell.settings.profile.mode==RoofFit.None)
                    {
                        var roof=b.GetComponentsInChildren<RoofModifier>().Single(x=>!x.lowerRoof);
                        roof.profile=shell.settings.profile;
                        EditorUtility.SetDirty(roof);
                    }
                    WallHierarchy.Sync(b,b.design);
                    var settings=ShellSettings.Capture(b,b.design);
                    var builder=new ShellGeometry(b.design,shell.contacts,settings);
                    builder.Build();
                    var mesh=builder.Mesh(false);
                    var collider=builder.Mesh(true);
                    try
                    {
                        delta=Mathf.Max(delta,Compare(shell.Surface,mesh,b.name),
                            Compare(shell.GetComponent<MeshCollider>().sharedMesh,collider,b.name+" Collider"));
                    }
                    finally { Object.DestroyImmediate(mesh); Object.DestroyImmediate(collider); }
                    if(prefabs!=b.GetComponentsInChildren<Transform>(true).Count(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)))
                        throw new InvalidOperationException(b.name+" Prefab 数が変化しました");
                    shell.settings=settings;
                    EditorUtility.SetDirty(shell);
                }
                ValidateScene(scene);
                Debug.Log($"C66 {target} save={save} buildings={blocks.Length} maxDelta={delta:G7}");
                if(save && !EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException(target);
            }
        }

        public static void Create()
        {
            if(!Application.isBatchMode || File.Exists(Path)) throw new InvalidOperationException(Path);
            var scene=EditorSceneManager.OpenScene(StageC65Setup.Path);
            if(!AssetDatabase.IsValidFolder(Root+"StageC66")) AssetDatabase.CreateFolder(Root.TrimEnd('/'),"StageC66");
            var all=Buildings(scene);
            foreach(var b in all)
            {
                var room=b.GetComponent<InteriorRoom>();
                string dest=Root+"StageC66/"+b.name+".asset";
                if(!File.Exists(dest) && !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(room.layout),dest))
                    throw new InvalidOperationException(dest);
                room.layout=AssetDatabase.LoadAssetAtPath<InteriorLayout>(dest);
                foreach(var wall in b.GetComponentsInChildren<WallGenerator>())
                {
                    if(wall.edge==WallFace.Front) continue;
                    var strip=LayoutTools.WindowStrip(wall.transform);
                    strip.transform.localPosition=Vector3.up*3;
                    var opening=strip.GetComponentInChildren<OpeningModifier>();
                    LayoutTools.AttachRailing(opening.transform);
                }
                CityBuilder.Apply(b,b.design,all);
            }
            ValidateScene(scene);
            if(!EditorSceneManager.SaveScene(scene,Path)) throw new InvalidOperationException(Path);
            Preview();
        }

        public static void Preview()
        {
            if(!Application.isBatchMode) return;
            var scene=EditorSceneManager.OpenScene(Path);
            ValidateScene(scene);
            var b=Buildings(scene).Single(x=>x.name=="Courtyard");
            foreach(var other in Buildings(scene)) if(other!=b) other.gameObject.SetActive(false);
            var cam=Camera.main;
            var origin=b.transform.position;
            cam.transform.position=origin+new Vector3(19,16,26);
            cam.transform.LookAt(origin+new Vector3(-1,4.6f,3.5f));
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
                File.WriteAllBytes("Docs/StageC66.png",image.EncodeToPNG());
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
