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
    public static class StageC614Setup
    {
        public const string Dir="Assets/UnityCity/StageC614";
        public const string Path=Dir+"/StageC614.unity";
        public const string Library=Dir+"/Parts";

        static string Key(BlockTransform node)
        {
            if(node.GetComponent<FacadeAnchor>() is FacadeAnchor anchor)
                return anchor.slot==FacadeSlot.WindowDetails?null:node.name;
            if(node.shape==BlockShape.Footprint && node.GetComponent<ProfileGenerator>()) return "Cornice";
            if(node.name=="Shutter Pair") return node.transform.Find("Panel")?"Tall Shutters":"Shutter Pair";
            return node.name is "Awning" or "Flower Box"?node.name:null;
        }

        static void Link(BlockTransform source,string key)
        {
            string file=Library+"/"+key+".prefab";
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(file);
            if(!asset)
            {
                asset=PrefabUtility.SaveAsPrefabAsset(source.gameObject,file);
                if(!asset) throw new InvalidOperationException(file);
            }
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(asset,source.transform.parent);
            instance.name=source.name;
            instance.transform.SetSiblingIndex(source.transform.GetSiblingIndex());
            var nodes=source.GetComponentsInChildren<BlockTransform>(true);
            var copies=instance.GetComponentsInChildren<BlockTransform>(true);
            if(nodes.Length!=copies.Length) throw new InvalidOperationException(file+" の構成を確認してください");
            for(int i=0;i<nodes.Length;i++)
            {
                var from=nodes[i]; var to=copies[i];
                if(from.name!=to.name) throw new InvalidOperationException(file+" 部材の順序が異なります");
                if(from.tint!=to.tint)
                {
                    to.tint=from.tint;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(to);
                }
                if(from.TryGetComponent<BlockBoxGenerator>(out var box))
                {
                    var copy=to.GetComponent<BlockBoxGenerator>();
                    if(copy.color==box.color) continue;
                    copy.color=box.color;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(copy);
                }
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            Object.DestroyImmediate(source.gameObject);
        }

        public static void Create()
        {
            if(File.Exists(Path)) throw new InvalidOperationException("既存シーンを保護するため作成を中止しました");
            var scene=EditorSceneManager.OpenScene(StageC613Setup.Path);
            if(!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/UnityCity","StageC614");
            if(!AssetDatabase.IsValidFolder(Library)) AssetDatabase.CreateFolder(Dir,"Parts");
            var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CityBlock>()).ToArray();
            foreach(var b in all)
            {
                var room=b.GetComponent<InteriorRoom>();
                string dest=Dir+"/"+b.name+".asset";
                if(!File.Exists(dest) && !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(room.layout),dest)) throw new InvalidOperationException(dest);
                room.layout=AssetDatabase.LoadAssetAtPath<InteriorLayout>(dest);
                foreach(var node in b.GetComponentsInChildren<BlockTransform>(true))
                {
                    if(!node || PrefabUtility.IsPartOfPrefabInstance(node)) continue;
                    string key=Key(node);
                    if(key!=null) Link(node,key);
                }
                CityBuilder.Apply(b,b.design,all);
            }
            if(!EditorSceneManager.SaveScene(scene,Path)) throw new InvalidOperationException(Path);
            GenerationBench.Prefabs();
        }
    }
}
