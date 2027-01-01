using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace UnityCity
{
    public static class StageC65Setup
    {
        const string Dir="Assets/UnityCity/StageC65/";
        public const string Path=Dir+"StageC65.unity";

        public static void Create()
        {
            if(!Application.isBatchMode || File.Exists(Path)) throw new InvalidOperationException(Path);
            var scene=EditorSceneManager.OpenScene(StageC6Setup.Path);
            if(!AssetDatabase.IsValidFolder("Assets/UnityCity/StageC65"))
                AssetDatabase.CreateFolder("Assets/UnityCity","StageC65");
            if(!File.Exists(LayoutTools.Template))
            {
                var proto=LayoutTools.Railing(null);
                if(!PrefabUtility.SaveAsPrefabAsset(proto.gameObject,LayoutTools.Template))
                    throw new InvalidOperationException("Railing prefab");
                UnityEngine.Object.DestroyImmediate(proto.gameObject);
            }
            var blocks=scene.GetRootGameObjects().SelectMany(go=>go.GetComponentsInChildren<CityBlock>())
                .OrderBy(b=>b.transform.position.x).ToArray();
            for(int i=0;i<blocks.Length;i++)
            {
                var b=blocks[i];
                var room=b.GetComponent<InteriorRoom>();
                string asset=Dir+b.name+".asset";
                if(!File.Exists(asset) && !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(room.layout),asset))
                    throw new InvalidOperationException(asset);
                room.layout=AssetDatabase.LoadAssetAtPath<InteriorLayout>(asset);
                var row=b.GetComponentsInChildren<FacadeLayoutGroup>().Single(g=>g.floors==FloorScope.AboveGround);
                if(i==1)
                {
                    row.gameObject.SetActive(false);
                    LayoutTools.UpperWall(b.transform);
                }
                else
                {
                    row.detail=WindowDetail.Mullions;
                    var railing=LayoutTools.AttachRailing(row.GetComponentInChildren<OpeningModifier>().transform);
                    if(i==2)
                    {
                        var group=railing.GetComponentInChildren<BlockLayoutGroup>();
                        group.mode=Distribution.FixedCount;
                        group.count=6;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(group);
                        var bar=group.GetComponentInChildren<BlockBoxGenerator>().GetComponent<BlockTransform>();
                        bar.rect.anchorMin.x=bar.rect.anchorMax.x=.5f;
                        bar.rect.sizeDelta.x=.055f;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(bar);
                    }
                }
                CityBuilder.Apply(b,b.design,blocks);
            }
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene,Path)) throw new InvalidOperationException(Path);
            Preview();
        }

        public static void Preview()
        {
            if(!Application.isBatchMode) return;
            EditorSceneManager.OpenScene(Path);
            var b=GameObject.Find("Maison").GetComponent<CityBlock>();
            var cam=Camera.main;
            var wall=b.transform.position;
            cam.transform.position=wall+new Vector3(4.7f,8.5f,-15);
            cam.transform.LookAt(wall+new Vector3(.2f,6.6f,-4.8f));
            cam.fieldOfView=31;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.77f,.87f,.94f);
            var rt=RenderTexture.GetTemporary(1440,810,24);
            var old=RenderTexture.active;
            var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try
            {
                cam.targetTexture=rt;
                cam.Render();
                RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                image.Apply();
                File.WriteAllBytes("Docs/StageC65.png",image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=old;
                cam.targetTexture=null;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.DestroyImmediate(image);
            }
        }
    }
}
