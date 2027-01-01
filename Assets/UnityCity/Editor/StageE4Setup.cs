using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace UnityCity
{
    public static class StageE4Setup
    {
        public const string Folder="Assets/UnityCity/StageE4";
        public const string Scene=Folder+"/StageE4.unity";

        static GameObject Model(FurnitureCatalog catalog,string id)
        {
            string path=Folder+"/"+id+".prefab";
            if(System.IO.File.Exists(path)) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var root=new GameObject(id);
            void Piece(string name,Vector3 position,Vector3 size,string material="Oak")
            {
                var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.name=name;
                part.transform.SetParent(root.transform,false);
                part.transform.localPosition=position;
                part.transform.localScale=size;
                part.GetComponent<Renderer>().sharedMaterial=catalog.Finish(material);
                Object.DestroyImmediate(part.GetComponent<Collider>());
            }
            var size=catalog.ItemFor(id).size;
            if(id=="Chair_A" || id=="Desk_A")
            {
                bool chair=id=="Chair_A";
                float h=chair?.45f:size.y;
                Piece("Top",new Vector3(0,h-.04f,0),new Vector3(size.x,.08f,size.z),chair?"Teal":"Oak");
                foreach(int x in new[]{-1,1})
                foreach(int z in new[]{-1,1})
                    Piece("Leg",new Vector3(x*(size.x/2-.055f),(h-.08f)/2,z*(size.z/2-.055f)),new Vector3(.065f,h-.08f,.065f));
                if(chair)
                {
                    foreach(int x in new[]{-1,1}) Piece("Upright",new Vector3(.2f*x,.625f,-.21f),new Vector3(.06f,.35f,.06f));
                    Piece("Back",new Vector3(0,.73f,-.21f),new Vector3(.48f,.14f,.065f),"Teal");
                }
            }
            else if(id=="Crate_A")
            {
                Piece("Box",Vector3.up*.425f,new Vector3(.79f,.85f,.79f));
                foreach(float y in new[]{.07f,.78f}) Piece("Rim",Vector3.up*y,new Vector3(.85f,.09f,.85f),"Teal");
            }
            else Piece("Beacon",Vector3.up*.5f,size,"Beacon");
            var box=root.AddComponent<BoxCollider>();
            box.size=size;box.center=Vector3.up*size.y/2;
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        public static void Create()
        {
            if(!Application.isBatchMode || System.IO.File.Exists(Scene)) throw new InvalidOperationException(Scene);
            var scene=EditorSceneManager.OpenScene(StageDSetup.Path);
            if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/UnityCity","StageE4");
            var street=Object.FindFirstObjectByType<StageDStreet>();
            street.radius=1;
            var room=street.seed.GetComponent<InteriorRoom>();
            var catalog=Object.Instantiate(room.catalog);
            for(int i=0;i<catalog.items.Length;i++)
            {
                var item=catalog.items[i];
                if(item.id=="Clock_A") continue;
                item.prefab=Model(catalog,item.id);
                item.prewarm=item.id=="Chair_A" || item.id=="Desk_A"?2:1;
                catalog.items[i]=item;
            }
            string asset=Folder+"/Catalog.asset";
            if(System.IO.File.Exists(asset)) throw new InvalidOperationException(asset);
            AssetDatabase.CreateAsset(catalog,asset);
            room.catalog=catalog;
            var path=new GameObject("Street seating");
            path.transform.SetParent(street.seed.transform,false);
            path.AddComponent<FootprintPath>();
            var strip=path.AddComponent<PathTransform>();
            strip.trimEnd=2*street.seed.design.depth+street.seed.design.width;
            strip.lateral=1;
            var group=path.AddComponent<PathLayoutGroup>();
            group.catalog=catalog;group.assetId="Chair_A";group.spacing=7;group.yaw=90;
            CityBuilder.Apply(street.seed,street.seed.design,new[]{street.seed});
            if(!EditorSceneManager.SaveScene(scene,Scene)) throw new InvalidOperationException(Scene);
        }
    }
}
