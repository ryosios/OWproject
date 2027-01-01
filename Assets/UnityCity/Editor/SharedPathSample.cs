using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace UnityCity
{
    public static class SharedPathSample
    {
        public const string Scene="Assets/UnityCity/StageC615/SharedPath.unity";
        public static void Create()
        {
            if(!Application.isBatchMode || System.IO.File.Exists(Scene)) throw new InvalidOperationException(Scene);
            var scene=EditorSceneManager.OpenScene(StageC615Setup.Path);
            var house=UnityEngine.Object.FindFirstObjectByType<CityBlock>();
            T Child<T>(Transform parent,string name) where T:Component
            {
                var go=new GameObject(name);
                go.transform.SetParent(parent,false);
                return go.AddComponent<T>();
            }
            var path=Child<FootprintPath>(house.transform,"Footprint Path");
            var band=Child<SweepGenerator>(path.transform,"Stone Belt");
            float y=house.design.Base(1);
            band.profile=new[]{new Vector2(-.02f,y),new Vector2(.18f,y),new Vector2(.18f,y-.16f),new Vector2(-.02f,y-.16f)};
            band.color=new Color(.64f,.56f,.43f);
            var posts=Child<PathLayoutGroup>(path.transform,"Perimeter Posts");
            posts.prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityCity/StageC3/StreetPost.prefab");
            posts.lateral=1.5f;
            posts.spacing=3.5f;
            posts.clearance=new Vector3(.3f,.9f,.3f);
            var space=Child<ExcludeModifier>(path.transform,"Entrance Clearance");
            space.offset=new Vector3(house.design.entry,1,house.design.Front-1.5f);
            space.size=new Vector3(2.5f,2,.8f);
            CityBuilder.Apply(house,house.design,new[]{house});
            if(!EditorSceneManager.SaveScene(scene,Scene)) throw new InvalidOperationException(Scene);
        }
    }
}
