using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UnityCity
{
    public static class StageC2Setup
    {
        const string Dir="Assets/UnityCity/StageC2/";
        static T Shared<T>(string name) where T:UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>("Assets/UnityCity/StageA/"+name);

        public static void Create()
        {
            if (!Application.isBatchMode || AssetDatabase.IsValidFolder("Assets/UnityCity/StageC2"))
                throw new InvalidOperationException("Batch demo only");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
            AssetDatabase.CreateFolder("Assets/UnityCity","StageC2");
            var template=ScriptableObject.CreateInstance<FacadeTemplate>();
            AssetDatabase.CreateAsset(template,Dir+"Arcade.asset");
            var shader=Shader.Find("UnityCity/Plaster");
            if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Plaster shader");
            var mat=new Material(shader);
            AssetDatabase.CreateAsset(mat,Dir+"Block.mat");
            var tour=new GameObject("Street").AddComponent<InteriorTour>();
            tour.walkMode=true;
            var catalog=Shared<FurnitureCatalog>("Catalog.asset");
            var blocks=new CityBlock[4];
            tour.rooms=new InteriorRoom[4];
            void Add(int index,string name,float x,float width,float taper,float setback,Color color)
            {
                var block=new GameObject(name).AddComponent<CityBlock>();
                blocks[index]=block;
                block.transform.position=Vector3.right*x;
                block.buildingId=Guid.NewGuid().ToString("N");
                block.template=template;
                block.surface=mat;
                block.doorMaterial=Shared<Material>("Teal.mat");
                var p=BlockDesign.Default;
                p.width=width; p.taper=taper; p.setback=setback;
                p.style=template.style;
                p.style.plaster=color;
                p.seed+=index;
                if(index==1) { p.pinColumn=true; p.columnX=-3.65f; }
                if(index==2) p.upper=false;
                block.design=p;
                var room=block.gameObject.AddComponent<InteriorRoom>();
                room.buildingId=block.buildingId;
                room.catalog=catalog;
                room.layout=ScriptableObject.CreateInstance<InteriorLayout>();
                room.layout.buildingId=block.buildingId;
                room.layout.revision=1;
                room.layout.rows.Add(new Placement { placementId="desk01",assetId="Desk_A",
                    position=new Vector3(-2,0,1),surfaceId="Floor1",materialId="Oak" });
                AssetDatabase.CreateAsset(room.layout,Dir+"Interior"+index+".asset");
                tour.rooms[index]=room;
            }
            Add(0,"01 Terrace",0,10,0,3,template.style.plaster);
            Add(1,"02 Narrow",-9,8,0,0,new Color(.58f,.78f,.72f));
            Add(2,"03 Wide",-19,12,0,0,new Color(.93f,.63f,.5f));
            Add(3,"04 Trapezoid",13,10,1,0,new Color(.74f,.82f,.9f));
            CityBuilder.Apply(blocks[0],blocks[0].design,blocks);
            var tower=new GameObject("Manual Tower").transform;
            tower.SetParent(blocks[3].transform,false);
            StageASetup.Block(tower,"Tower",new Vector3(6,4,1),new Vector3(2,8,2),Shared<Material>("Cream.mat"));
            StageASetup.Block(tower,"Crown",new Vector3(6,8,1),new Vector3(2.3f,.4f,2.3f),Shared<Material>("Oak.mat"));
            StageASetup.Block(tour.transform,"Ground",new Vector3(0,-.17f,0),new Vector3(110,.3f,80),Shared<Material>("Blue.mat"));
            StageBSetup.AddPlayer(tour,new Vector3(-1.2f,.03f,-11));
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene,Dir+"StageC2.unity")) throw new InvalidOperationException();
        }
    }
}
