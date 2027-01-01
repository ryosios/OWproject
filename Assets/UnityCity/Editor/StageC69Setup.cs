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
    public static class StageC69Setup
    {
        static CityBlock[] Buildings(Scene scene)=>scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CityBlock>()).ToArray();
        public static void Create()
        {
            foreach(string stage in new[]{"StageC69","StageC610"})
            {
                bool solid=stage=="StageC610";
                var scene=EditorSceneManager.OpenScene("Assets/UnityCity/StageC68/StageC68.unity");
                string dir="Assets/UnityCity/"+stage;
                if(!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/UnityCity",stage);
                var all=Buildings(scene);
                foreach(var b in all)
                {
                    var room=b.GetComponent<InteriorRoom>();
                    string dest=dir+"/"+b.name+".asset";
                    if(!File.Exists(dest) && !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(room.layout),dest)) throw new InvalidOperationException(dest);
                    room.layout=AssetDatabase.LoadAssetAtPath<InteriorLayout>(dest);
                    var floor=b.GetComponentInChildren<FloorGenerator>();
                    floor.planarFloors=solid;
                    floor.ceiling=solid;
                    CityBuilder.Apply(b,b.design,all);
                }
                var house=all.Single(b=>b.name=="Maison");
                var root=new GameObject("Polygon Pavilion");
                root.transform.position=house.transform.position+new Vector3(0,.05f,-13);
                var group=root.AddComponent<EdgeLayoutGroup>();
                group.material=house.surface;
                group.size=new Vector2(6,5);
                group.height=3;
                var shape=root.GetComponent<BlockTransform>();
                shape.shape=BlockShape.Polygon;
                shape.polygon=new Vector2[]{new(-.31f,-.5f),new(.31f,-.5f),new(.5f,-.26f),new(.5f,.26f),
                    new(.31f,.5f),new(-.31f,.5f),new(-.5f,.26f),new(-.5f,-.26f)};
                EdgeEditor.Sync(group);
                foreach(var edge in root.GetComponentsInChildren<EdgeSlot>())
                {
                    var surface=edge.GetComponent<ShapeMesh>();
                    edge.GetComponent<BlockTransform>().tint=new Color(.24f,.56f,.54f);
                    if(solid)
                    {
                        var cut=new GameObject("Cutout");
                        cut.transform.SetParent(edge.transform,false);
                        var block=cut.AddComponent<BlockTransform>();
                        block.shape=edge.index==0?BlockShape.Arch:BlockShape.Circle;
                        block.rect=new BlockRect{anchorMin=Vector3.one*.5f,anchorMax=Vector3.one*.5f,pivot=Vector3.one*.5f,
                            sizeDelta=edge.index==0?new Vector3(1.6f,1.8f,.2f):new Vector3(1,1,.2f),
                            anchoredPosition=edge.index==0?Vector3.down*.6f:Vector3.zero};
                        cut.AddComponent<BooleanModifier>().surfaceOperand=true;
                    }
                    surface.Rebuild();
                }
                var basePlate=new GameObject("Plinth");
                basePlate.transform.SetParent(root.transform,false);
                basePlate.transform.localRotation=Quaternion.Euler(90,0,0);
                var baseShape=basePlate.AddComponent<BlockTransform>();
                baseShape.shape=BlockShape.Reference;
                baseShape.reference=shape;
                baseShape.tint=new Color(.78f,.71f,.57f);
                basePlate.AddComponent<ExtrudeModifier>().distance=.15f;
                basePlate.AddComponent<MeshCollider>();
                var slab=basePlate.AddComponent<ShapeMesh>();
                slab.size=group.size*1.08f;
                basePlate.GetComponent<MeshRenderer>().sharedMaterial=house.surface;
                slab.Rebuild();
                var lid=new GameObject("Cap");
                lid.transform.SetParent(root.transform,false);
                lid.transform.localPosition=Vector3.up*3;
                lid.transform.localRotation=Quaternion.Euler(90,0,0);
                var source=lid.AddComponent<BlockTransform>();
                source.shape=BlockShape.Reference;
                source.reference=shape;
                source.tint=new Color(.84f,.65f,.35f);
                lid.AddComponent<ExtrudeModifier>().distance=-.18f;
                var cap=lid.AddComponent<ShapeMesh>();
                cap.size=group.size*1.06f;
                lid.GetComponent<MeshRenderer>().sharedMaterial=house.surface;
                cap.Rebuild();
                if(!EditorSceneManager.SaveScene(scene,dir+"/"+stage+".unity")) throw new InvalidOperationException(stage);
            }
            Preview();
        }
public static void Preview()
        {
            if(!Application.isBatchMode) return;
            var scene=EditorSceneManager.OpenScene("Assets/UnityCity/StageC610/StageC610.unity");
            
            var b=Buildings(scene).Single(x=>x.name=="Maison");
            foreach(var other in Buildings(scene)) if(other!=b) other.gameObject.SetActive(false);
            b.gameObject.SetActive(false);
            var cam=Camera.main;
            var origin=GameObject.Find("Polygon Pavilion").transform.position;
            cam.transform.position=origin+new Vector3(6,5,-13);
            cam.transform.LookAt(origin+new Vector3(0,1.5f,0));
            cam.fieldOfView=28;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.77f,.87f,.94f);
            var rt=RenderTexture.GetTemporary(1440,900,24);
            var old=RenderTexture.active;
            var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try
            {
                cam.targetTexture=rt;
                cam.Render();
                RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                image.Apply();
                File.WriteAllBytes("Docs/StageC610.png",image.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture=null;
                RenderTexture.active=old;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(image);
            }
        }
    }
}


