using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityCity.Roads;

namespace UnityCity
{
    public static class StageC4Extension
    {
        public const string Path="Assets/UnityCity/StageC4/ModifierExamples.unity";
        public static void Create()
        {
            if(!Application.isBatchMode || System.IO.File.Exists(Path)) throw new InvalidOperationException(Path);
            var scene=EditorSceneManager.OpenScene(StageC4Setup.Path);
            var net=UnityEngine.Object.FindFirstObjectByType<RoadNetwork>();
            var block=UnityEngine.Object.FindObjectsByType<CityBlock>(FindObjectsSortMode.None)
                .First(b=>b.design.LowerWidth==3);
            var demo=new GameObject("C4 Extended").transform;
            demo.SetParent(block.transform,false);
            var wall=demo.gameObject.AddComponent<WallTarget>();
            wall.face=WallFace.Back;
            var opening=demo.gameObject.AddComponent<OpeningModifier>();
            opening.kind=OpeningKind.Recess;
            opening.offsetX=-1;
            var lower=demo.gameObject.AddComponent<RoofModifier>();
            lower.lowerRoof=true;
            lower.profile.offset=.12f;
            lower.profile.rise=.53f;
            var mask=demo.gameObject.AddComponent<VertexColorModifier>();
            mask.mask.source=MaskSource.OpeningEdge;
            mask.mask.width=.2f;
            mask.priority=5;
            demo.gameObject.AddComponent<AppearanceModifier>().profile.fade=.15f;
            var garden=new GameObject("Garden").AddComponent<ScatterModifier>();
            garden.transform.SetParent(demo,false);
            garden.transform.localPosition=new Vector3(0,0,block.design.Front-.65f);
            garden.size=new Vector2(block.design.width,1);
            garden.support=net.support;
            garden.maxDrop=.5f;
            CityBuilder.Apply(block,block.design,CityBuilder.Street(block));
            if(block.generated.PlantCount==0) throw new InvalidOperationException("No plants");
            var exclusion=new GameObject("Road exclusion").AddComponent<ExcludeModifier>();
            exclusion.transform.SetParent(net.transform,false);
            exclusion.transform.position=new Vector3(-12,0,-10);
            exclusion.size=new Vector3(12,4,12);
            RoadBuilder.Apply(net,net.plan);
            if(!EditorSceneManager.SaveScene(scene,Path)) throw new InvalidOperationException(Path);
        }
    }
}
