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
    public static class StageC613Setup
    {
        public const string Path="Assets/UnityCity/StageC613/StageC613.unity";
        public static void Create()
        {
            var scene=EditorSceneManager.OpenScene(StageC612Setup.Path);
            string dir="Assets/UnityCity/StageC613";
            if(!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/UnityCity","StageC613");
            var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CityBlock>()).ToArray();
            foreach(var b in all)
            {
                var room=b.GetComponent<InteriorRoom>();
                string dest=dir+"/"+b.name+".asset";
                if(!File.Exists(dest) && !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(room.layout),dest)) throw new InvalidOperationException(dest);
                room.layout=AssetDatabase.LoadAssetAtPath<InteriorLayout>(dest);
                var roof=b.GetComponentInChildren<RoofGenerator>();
                roof.useContour=true;
                roof.overhang=.28f;
                if(b.name=="Maison")
                {
                    var columns=b.GetComponentsInChildren<BlockLayoutGroup>().Single(g=>g.name=="Storey");
                    columns.mode=Distribution.FixedCount;
                    columns.count=4;
                    b.gameObject.AddComponent<SetbackModifier>().distance=.75f;
                    var low=new GameObject("Lower Roof");
                    low.transform.SetParent(b.transform,false);
                    var slope=low.AddComponent<RoofModifier>();
                    slope.lowerRoof=true;
                    slope.profile.rise=.42f;
                }
                CityBuilder.Apply(b,b.design,all);
            }
            var group=GameObject.Find("Polygon Pavilion").GetComponent<EdgeLayoutGroup>();
            var cap=group.transform.Find("Cap").gameObject;
            Object.DestroyImmediate(cap);
            var go=new GameObject("Octagonal Roof");
            go.transform.SetParent(group.transform,false);
            var node=go.AddComponent<BlockTransform>();
            node.tint=new Color(.23f,.34f,.46f);
            var generator=go.AddComponent<RoofGenerator>();
            generator.overhang=.35f;
            go.AddComponent<ExtrudeModifier>().distance=.14f;
            go.AddComponent<MeshCollider>();
            var mesh=go.AddComponent<RoofMesh>();
            mesh.perimeter=group;
            mesh.shape=RoofShape.Mansard;
            mesh.rise=1.75f;
            go.GetComponent<MeshRenderer>().sharedMaterial=group.material;
            mesh.Rebuild();
            if(!EditorSceneManager.SaveScene(scene,Path)) throw new InvalidOperationException(Path);
            Preview();
        }
        public static void Preview()
        {
            var scene=EditorSceneManager.OpenScene(Path);
            var pavilion=GameObject.Find("Polygon Pavilion");
            var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CityBlock>()).ToArray();
            var cam=Camera.main;
            var b=all.Single(x=>x.name=="Maison");
            foreach(var other in all) if(other!=b) other.gameObject.SetActive(false);
            pavilion.SetActive(false);
            var origin=b.transform.position;
            cam.transform.position=origin+new Vector3(23,28,-30);
            cam.transform.LookAt(origin+Vector3.up*(b.design.Height*.55f));
            Save(cam,"StageC613");
            b.gameObject.SetActive(false);
            pavilion.SetActive(true);
            origin=pavilion.transform.position;
            cam.transform.position=origin+new Vector3(6,7,-13);
            cam.transform.LookAt(origin+Vector3.up*2.2f);
            Save(cam,"StageC613Roof");
        }
        static void Save(Camera cam,string label)
        {
            cam.fieldOfView=34;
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





