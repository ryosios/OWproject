using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace UnityCity.Roads
{
    public static class RoadHierarchy
    {
        public static RoadSectionLayoutGroup Create(RoadNetwork net,Route route)
        {
            if(!net.plan.roads.Any(r=>r.id==route.id)) throw new ArgumentException("道路を先に一括適用してください");
            var existing=net.GetComponentsInChildren<RoadSectionLayoutGroup>(true).FirstOrDefault(g=>g.Owner==net && g.routeId==route.id);
            if(existing) return existing;
            var root=new GameObject(route.name+" Section");
            root.transform.SetParent(net.transform,false);
            var group=root.AddComponent<RoadSectionLayoutGroup>();
            group.routeId=route.id;
            var widths=new[]{route.style.left,route.style.width,route.style.right};
            for(int i=0;i<3;i++)
            {
                var child=new GameObject(new[]{"Left sidewalk","Carriageway","Right sidewalk"}[i]);
                child.transform.SetParent(root.transform,false);
                var band=child.AddComponent<RoadBandGenerator>();
                band.band=(RoadBand)i;
                band.width=widths[i];
            }
            Undo.RegisterCreatedObjectUndo(root,"Create road section");
            return group;
        }

        public const string Sample="Assets/UnityCity/StageC3/RoadHierarchy.unity";
        public static void BuildSample()
        {
            if(!Application.isBatchMode || System.IO.File.Exists(Sample)) throw new InvalidOperationException(Sample);
            var scene=EditorSceneManager.OpenScene("Assets/UnityCity/StageC3/StageC3.unity");
            var net=UnityEngine.Object.FindFirstObjectByType<RoadNetwork>();
            const string path="Assets/UnityCity/StageC3/StreetPost.prefab";
            var post=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!post)
            {
                var model=new GameObject("StreetPost");
                var body=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                body.transform.SetParent(model.transform,false);
                body.transform.localScale=new Vector3(.16f,.4f,.16f);
                body.transform.localPosition=Vector3.up*.4f;
                body.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/UnityCity/StageB/Blue.mat");
                if(!body.GetComponent<Renderer>().sharedMaterial) body.GetComponent<Renderer>().sharedMaterial=net.material;
                post=PrefabUtility.SaveAsPrefabAsset(model,path);
                UnityEngine.Object.DestroyImmediate(model);
            }
            foreach(var route in net.plan.roads)
            {
                var bands=Create(net,route).Bands();
                if(!route.smooth) continue;
                bands[2].overrideColor=true;
                bands[2].color=new Color(.75f,.56f,.4f);
                var stripe=bands[1].gameObject.AddComponent<SweepGenerator>();
                stripe.profile=new[]{new Vector2(1.1f,.015f),new Vector2(1.2f,.015f)};
                var markers=bands[2].gameObject.AddComponent<PathLayoutGroup>();
                markers.prefab=post;
                markers.spacing=5;
                markers.lateral=.45f;
            }
            RoadBuilder.Apply(net,net.plan);
            if(!EditorSceneManager.SaveScene(scene,Sample)) throw new InvalidOperationException(Sample);
        }
    }
}
