using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UnityCity
{
    public static class LayoutTools
    {
        public const string Template="Assets/UnityCity/StageC65/Railing.prefab";

        public static BlockTransform Node(Transform parent,string label)
        {
            var go=new GameObject(label);
            if(parent) go.transform.SetParent(parent,false);
            return go.AddComponent<BlockTransform>();
        }

        public static BlockTransform Box(Transform parent,string label,Vector3 min,Vector3 max,
            Vector3 size,Vector3 offset,Color color)
        {
            var node=Node(parent,label);
            node.rect=new BlockRect{anchorMin=min,anchorMax=max,pivot=Vector3.one*.5f,
                sizeDelta=size,anchoredPosition=offset};
            node.gameObject.AddComponent<BlockBoxGenerator>().color=color;
            return node;
        }

        public static BlockTransform Railing(Transform parent)
        {
            var rail=Node(parent,"Railing");
            // A window slot starts at the outside face and sill. Negative Z points out.
            rail.rect=new BlockRect{anchorMax=Vector3.right,pivot=new Vector3(.5f,0,1),
                sizeDelta=new Vector3(.16f,.76f,.6f)};
            Color iron=new(.11f,.18f,.22f),brass=new(.88f,.58f,.21f);
            Vector3 x=Vector3.right,y=Vector3.up,z=Vector3.forward;
            Box(rail.transform,"Deck",z,x+z,new Vector3(.12f,.13f,.72f),new Vector3(0,-.065f,-.36f),new Color(.9f,.83f,.69f));
            Box(rail.transform,"Cap",y,x+y,new Vector3(.08f,.075f,.105f),Vector3.zero,brass);
            Box(rail.transform,"Bottom",Vector3.zero,x,new Vector3(0,.055f,.07f),y*.08f,iron);
            foreach(bool right in new[]{false,true})
            {
                var edge=right?x:Vector3.zero;
                Box(rail.transform,right?"Right return":"Left return",edge+y,edge+y+z,
                    new Vector3(.065f,.065f,0),Vector3.zero,brass);
                Box(rail.transform,right?"Right post":"Left post",edge,edge+y,
                    new Vector3(.07f,0,.07f),Vector3.zero,iron);
            }
            var field=Node(rail.transform,"Balusters");
            field.rect=new BlockRect{anchorMax=x+y,pivot=Vector3.one*.5f,
                sizeDelta=new Vector3(-.16f,-.08f,.04f),anchoredPosition=y*.04f};
            var repeat=field.gameObject.AddComponent<BlockLayoutGroup>();
            repeat.mode=Distribution.FixedPitch;
            repeat.pitch=.135f;
            repeat.thickness=.034f;
            var bar=Box(field.transform,"Bar",Vector3.zero,Vector3.one,Vector3.zero,Vector3.zero,iron);
            Box(bar.transform,"Collar",y*.57f,x+y*.57f+z,new Vector3(.025f,.085f,.024f),Vector3.zero,brass);
            return rail;
        }

        public static BlockTransform AttachRailing(Transform parent)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Template);
            if(!prefab) return Railing(parent);
            return ((GameObject)PrefabUtility.InstantiatePrefab(prefab,parent)).GetComponent<BlockTransform>();
        }

        public static BlockTransform WindowStrip(Transform parent)
        {
            var row=Node(parent,"Window Strip");
            row.rect.anchorMax=Vector3.right+Vector3.forward;
            row.rect.pivot=Vector3.zero;
            row.rect.sizeDelta=Vector3.up*3;
            var group=row.gameObject.AddComponent<BlockLayoutGroup>();
            group.mode=Distribution.AutoFit;
            group.gap=.24f;
            group.padding=.45f;
            group.pitch=2.2f;
            var window=Node(row.transform,"Window");
            window.rect=new BlockRect{anchorMax=Vector3.right+Vector3.forward,pivot=new Vector3(.5f,0,.5f),
                sizeDelta=new Vector3(-.48f,1.35f,0),anchoredPosition=Vector3.up*.82f};
            window.gameObject.AddComponent<OpeningModifier>().arch=false;
            Box(window.transform,"Mullion",Vector3.right*.5f,new Vector3(.5f,1,0),
                new Vector3(.05f,0,.06f),Vector3.zero,new Color(.94f,.89f,.8f));
            return row;
        }

        [MenuItem("GameObject/Unity City/Window Strip",false,16)]
        static void AddStrip()=>Add(WindowStrip);

        public static BlockTransform UpperWall(Transform parent)
        {
            var wall=Node(parent,"Upper Wall");
            wall.rect.sizeDelta=Vector3.zero;
            wall.rect.pivot=Vector3.up;
            var levels=wall.gameObject.AddComponent<BlockLayoutGroup>();
            levels.axis=LayoutAxis.Y;
            levels.mode=Distribution.Storeys;
            levels.firstFloor=2;
            levels.pitch=levels.thickness=3;
            var floor=Node(wall.transform,"Storey");
            var columns=floor.gameObject.AddComponent<BlockLayoutGroup>();
            columns.mode=Distribution.AutoFit;
            columns.pitch=2.1f;
            columns.padding=.25f;
            columns.gap=.15f;
            var opening=Node(floor.transform,"Window");
            opening.rect=new BlockRect{anchorMax=new Vector3(1,0,1),pivot=new Vector3(.5f,0,.5f),
                sizeDelta=new Vector3(-.53f,1.72f,0),anchoredPosition=Vector3.up*.56f};
            opening.gameObject.AddComponent<OpeningModifier>().arch=false;
            Box(opening.transform,"Mullion",Vector3.right*.5f,new Vector3(.5f,1,0),
                new Vector3(.055f,0,.06f),Vector3.zero,new Color(.95f,.88f,.74f));
            AttachRailing(opening.transform);
            return wall;
        }

        [MenuItem("GameObject/Unity City/Block Transform",false,12)]
        static void AddBlock()=>Add(t=>Node(t,"Block"));
        [MenuItem("GameObject/Unity City/Cylinder",false,17)]
        static void AddCylinder()=>Add(t=>
        {
            var node=Node(t,"Cylinder");
            node.gameObject.AddComponent<BlockCylinderGenerator>();
            return node;
        });
        [MenuItem("GameObject/Unity City/Box",false,13)]
        static void AddBox()=>Add(t=>Box(t,"Box",Vector3.zero,Vector3.one,Vector3.zero,Vector3.zero,Color.white));
        [MenuItem("GameObject/Unity City/Railing",false,14)]
        static void AddRail()=>Add(AttachRailing);
        [MenuItem("GameObject/Unity City/Upper Wall",false,15)]
        static void AddWall()
        {
            var t=Selection.activeTransform;
            if(!t || !t.TryGetComponent<CityBlock>(out var owner) || !owner.design.upper || owner.design.Setback!=0)
            {
                Debug.LogWarning("後退なしの2階建て以上の CityBlock を選択してください");
                return;
            }
            if(owner.GetComponentsInChildren<FacadeLayoutGroup>().Any(g=>g.enabled && g.floors!=FloorScope.Ground))
            {
                Debug.LogWarning("同じ面に開口が重複しないよう、既存の上階 Row を無効にしてから追加してください");
                return;
            }
            Add(UpperWall);
        }

        public static void Add(Func<Transform,BlockTransform> make)
        {
            var t=Selection.activeTransform;
            if(!t || EditorUtility.IsPersistent(t) || Application.isPlaying ||
                !(t.GetComponent<CityBlock>() || t.GetComponent<BlockTransform>() || t.GetComponent<OpeningModifier>()))
            {
                Debug.LogWarning("建物、Opening Modifier、または Block Transform を選択してください");
                return;
            }
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            if(t.TryGetComponent<CityBlock>(out _) && t.Find("Wall_Front")) t=t.Find("Wall_Front");
            var node=make(t);
            Undo.RegisterCreatedObjectUndo(node.gameObject,"Add layout");
            if(t.TryGetComponent<OpeningModifier>(out _) && node.name=="Railing" &&
                t.GetComponentInParent<FacadeLayoutGroup>() is FacadeLayoutGroup row)
            {
                Undo.RecordObject(row,"Replace rail");
                row.detail&=~WindowDetail.Rail;
                PrefabUtility.RecordPrefabInstancePropertyModifications(row);
            }
            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject=node.gameObject;
        }
    }
}
