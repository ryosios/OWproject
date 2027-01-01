using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityCity.Roads;

namespace UnityCity
{
    public static class StageC4Setup
    {
        public const string Path="Assets/UnityCity/StageC4/StageC4.unity";
        public static void Create()
        {
            if(!Application.isBatchMode || System.IO.File.Exists(Path)) throw new InvalidOperationException(Path);
            AssetDatabase.CreateFolder("Assets/UnityCity","StageC4");
            var scene=EditorSceneManager.OpenScene("Assets/UnityCity/StageC3/StageC3.unity");
            var network=UnityEngine.Object.FindFirstObjectByType<RoadNetwork>();
            Physics.SyncTransforms();
            var node=new RoadPlanner(network.plan.Copy(),network.support).candidates.First(n=>n.arms.Count==4);
            var junction=new GameObject("Junction C4").AddComponent<IntersectionModifier>();
            junction.transform.SetParent(network.transform,false);
            junction.transform.position=node.center;
            junction.Bind(node);
            RoadBuilder.Apply(network,network.plan);
            var house=UnityEngine.Object.FindObjectsByType<CityBlock>(FindObjectsSortMode.None)
                .Where(b=>b.design.upper).OrderByDescending(b=>b.design.width).First();
            var child=new GameObject("Facade C4");
            child.transform.SetParent(house.transform,false);
            child.AddComponent<OpeningModifier>().floor=1;
            child.AddComponent<RoofModifier>().shape=RoofShape.Flat;
            child.AddComponent<VertexColorModifier>().mask.source=MaskSource.Corner;
            var area=child.AddComponent<ExcludeModifier>();
            area.offset=new Vector3(-house.design.width/2+1,0,house.design.Front-.5f);
            CityBuilder.Apply(house,house.design,CityBuilder.Street(house));
            if(!EditorSceneManager.SaveScene(scene,Path)) throw new InvalidOperationException(Path);
        }
    }
}
