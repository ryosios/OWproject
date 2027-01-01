using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UnityCity
{
    public static class StageASetup
    {
        const string Dir="Assets/UnityCity/StageA/";
        static Material Finish(string id,Color color)
        {
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")) { name=id, color=color };
            AssetDatabase.CreateAsset(mat,Dir+id+".mat");
            return mat;
        }

        internal static void Block(Transform parent,string name,Vector3 center,Vector3 size,Material mat)
        {
            var t=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            t.name=name;
            t.SetParent(parent,false);
            t.localPosition=center;
            t.localScale=size;
            t.GetComponent<Renderer>().sharedMaterial=mat;
        }

        internal static InteriorRoom Build(string name,bool shop,FurnitureCatalog catalog,Material wall,Material floor,
            string directory=Dir, List<Placement> placements=null)
        {
            var room=new GameObject(name).AddComponent<InteriorRoom>();
            var t=room.transform;
            t.SetPositionAndRotation(Vector3.right*(shop?5.5f:-5.5f),Quaternion.Euler(0,shop?37:0,0));
            room.catalog=catalog;
            room.buildingId=Guid.NewGuid().ToString("N");
            var layout=ScriptableObject.CreateInstance<InteriorLayout>();
            layout.buildingId=room.buildingId;
            layout.revision=1;
            layout.rows=placements ?? new List<Placement> {
                new Placement { placementId="desk01",assetId="Desk_A",surfaceId="Floor1",locked=true,
                    position=new Vector3(shop?1:-1,0,.8f),yaw=shop?90:0,materialId="Oak" },
                new Placement { placementId="clock01",assetId="Clock_A",parentId="desk01",surfaceId="Top",
                    position=Vector3.right*.25f,yaw=15,materialId="Brass",rust=.3f },
                new Placement { placementId="chair01",assetId="Chair_A",surfaceId="Floor1",
                    position=new Vector3(shop?-.45f:-1,0,shop?.8f:-.5f),yaw=shop?90:0,materialId=shop?"Teal":"Oak" }
            };
            room.layout=layout;
            var errors=InteriorRules.Validate(room,layout.rows);
            if (errors.Length>0) throw new InvalidOperationException(errors);
            AssetDatabase.CreateAsset(layout,directory+name+".asset");
            Block(t,"Floor1",new Vector3(0,-.1f,0),new Vector3(8.4f,.2f,6.4f),floor);
            Block(t,"Back",new Vector3(0,1.5f,3.1f),new Vector3(8.4f,3,.2f),wall);
            foreach (int sign in new[]{-1,1})
            {
                Block(t,"Side",new Vector3(sign*4.1f,1.5f,0),new Vector3(.2f,3,6),wall);
                Block(t,"Front",new Vector3(sign*2.4f,1.5f,-3.1f),new Vector3(3.6f,3,.2f),wall);
            }
            Block(t,"Lintel",new Vector3(0,2.7f,-3.1f),new Vector3(1.2f,.6f,.2f),wall);
            room.door=new GameObject("Hinge").transform;
            room.door.SetParent(t,false);
            room.door.localPosition=new Vector3(-.6f,0,-3.1f);
            Block(room.door,"Door",new Vector3(.6f,1.2f,0),new Vector3(1.2f,2.4f,.08f),catalog.finishes[0]);
            return room;
        }

        public static void Create()
        {
            if (!Application.isBatchMode || AssetDatabase.IsValidFolder("Assets/UnityCity/StageA"))
                throw new InvalidOperationException("New batch demo only");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
            AssetDatabase.CreateFolder("Assets/UnityCity","StageA");
            var catalog=ScriptableObject.CreateInstance<FurnitureCatalog>();
            catalog.items=new[]{
                new FurnitureCatalog.Item { id="Chair_A",size=new Vector3(.5f,.8f,.5f) },
                new FurnitureCatalog.Item { id="Desk_A",size=new Vector3(1.6f,.8f,.8f),hasTop=true },
                new FurnitureCatalog.Item { id="Clock_A",size=new Vector3(.3f,.35f,.15f),decoration=true }
            };
            catalog.finishes=new[]{Finish("Oak",new Color(.57f,.28f,.12f)),Finish("Teal",new Color(.05f,.47f,.49f)),
                Finish("Brass",new Color(.95f,.65f,.14f))};
            AssetDatabase.CreateAsset(catalog,Dir+"Catalog.asset");
            var floor=Finish("Floor",new Color(.73f,.68f,.58f));
            var tour=new GameObject("Tour").AddComponent<InteriorTour>();
            tour.rooms=new[]{Build("House",false,catalog,Finish("Cream",new Color(.94f,.83f,.69f)),floor),
                Build("ClockShop",true,catalog,Finish("Blue",new Color(.42f,.62f,.74f)),floor)};
            var cam=Camera.main;
            cam.orthographic=true;
            cam.orthographicSize=8.5f;
            cam.transform.SetPositionAndRotation(new Vector3(0,26,-8),Quaternion.Euler(73,0,0));
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene,Dir+"StageA.unity")) throw new InvalidOperationException();
        }
    }
}
