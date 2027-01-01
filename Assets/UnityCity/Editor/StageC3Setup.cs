using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace UnityCity.Roads
{
    public static class StageC3Setup
    {
        const string Folder="Assets/UnityCity/StageC3";
        public static RoadPlan Demo()
        {
            var plan=new RoadPlan();
            Route Add(string name,params Vector3[] points)
            {
                var r=new Route{name=name,knots=points.ToList()};
                plan.roads.Add(r);
                return r;
            }
            var main=Add("01 Avenue",new(-50,0,-10),new(50,0,-10));
            main.style.left=main.style.right=2.5f;
            plan.bridges.Add(new Footbridge{route=main.id,distance=58});
            Add("02 North",new(26,0,-29),new(26,0,26));
            Add("03 Spur",new(-33,0,-37),new(-33,0,-11.2f)).style.width=3;
            Add("04 West",new(26,0,-29),new(6,0,-39)).style.width=3;
            Add("05 East",new(26,0,-29),new(45,0,-39)).style.width=4;
            var bend=Add("06 Garden",new(-47,0,13),new(-33,0,16),new(-17,0,23),new(-3,0,24),new(14,0,18));
            bend.smooth=true;
            bend.style.profile=Profile.Standard;
            return plan;
        }

        public static void Create()
        {
            if(!Application.isBatchMode || AssetDatabase.IsValidFolder(Folder)) throw new InvalidOperationException("New demo only");
            var scene=EditorSceneManager.OpenScene("Assets/UnityCity/StageC2/StageC2.unity");
            AssetDatabase.CreateFolder("Assets/UnityCity","StageC3");
            var tour=UnityEngine.Object.FindFirstObjectByType<InteriorTour>();
            for(int i=0;i<tour.rooms.Length;i++)
            {
                var room=tour.rooms[i];
                room.layout=UnityEngine.Object.Instantiate(room.layout);
                room.layout.buildingId=room.buildingId=room.GetComponent<CityBlock>().buildingId=Guid.NewGuid().ToString("N");
                AssetDatabase.CreateAsset(room.layout,Folder+"/Interior"+i+".asset");
            }
            var ground=tour.transform.Find("Ground").gameObject;
            UnityEngine.Object.DestroyImmediate(ground.GetComponent<BoxCollider>());
            ground.transform.localScale=Vector3.one;
            ground.transform.localPosition=Vector3.zero;
            var mesh=new Mesh{name="Slope"};
            mesh.vertices=new Vector3[]{new(-60,1.5f,-46),new(60,1.5f,-46),new(-60,-.025f,-18),new(60,-.025f,-18),
                new(-60,-.025f,45),new(60,-.025f,45)};
            mesh.triangles=new[]{0,2,1,1,2,3,2,4,3,3,4,5};
            mesh.RecalculateNormals();
            AssetDatabase.CreateAsset(mesh,Folder+"/Ground.asset");
            ground.GetComponent<MeshFilter>().sharedMesh=mesh;
            var support=ground.AddComponent<MeshCollider>();
            support.sharedMesh=mesh;
            var groundMat=new Material(ground.GetComponent<Renderer>().sharedMaterial){color=new Color(.38f,.54f,.4f)};
            AssetDatabase.CreateAsset(groundMat,Folder+"/Meadow.mat");
            ground.GetComponent<Renderer>().sharedMaterial=groundMat;
            var net=new GameObject("Road Network").AddComponent<RoadNetwork>();
            net.support=support;
            net.material=AssetDatabase.LoadAssetAtPath<Material>("Assets/UnityCity/StageC2/Block.mat");
            var plan=Demo();
            Physics.SyncTransforms();
            var planner=new RoadPlanner(plan,support);
            foreach(var node in planner.candidates) planner.Approve(node,Decision.Connect);
            if(planner.candidates.Count!=3) throw new Exception("Expected 3 nodes, got "+planner.candidates.Count);
            RoadBuilder.Apply(net,plan);
            var player=UnityEngine.Object.FindFirstObjectByType<WalkPlayer>();
            player.transform.SetPositionAndRotation(new Vector3(-4,.03f,-10),Quaternion.Euler(0,90,0));
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene,Folder+"/StageC3.unity")) throw new InvalidOperationException();
        }
    }
}
