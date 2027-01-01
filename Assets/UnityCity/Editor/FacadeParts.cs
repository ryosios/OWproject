using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace UnityCity
{
    public static class FacadeParts
    {
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward,O=Vector3.zero,C=Vector3.one*.5f;
        static readonly Color Gold=new(.92f,.62f,.21f),Dark=new(.08f,.24f,.23f);
        static BlockTransform Root(Transform parent,string name,FacadeSlot slot,bool crown=false)
        {
            var node=LayoutTools.Node(parent,name);
            var anchor=node.gameObject.AddComponent<FacadeAnchor>();
            anchor.slot=slot;
            anchor.includeCrown=crown;
            Undo.RegisterCreatedObjectUndo(node.gameObject,"Add facade parts");
            return node;
        }
        static BlockTransform Box(Transform parent,string name,Vector3 min,Vector3 max,Vector3 size,Vector3 pos,Color color)
            =>LayoutTools.Box(parent,name,min,max,size,pos,color);

        static void Column(Transform parent,Color stone,bool pair)
        {
            var node=LayoutTools.Node(parent,"Pilaster");
            node.rect=new BlockRect{anchorMin=X*.5f+Z*.5f,anchorMax=X*.5f+Y+Z*.5f,pivot=C,
                sizeDelta=new Vector3(.3f,0,.22f),anchoredPosition=new Vector3(pair?-.68f:0,0,-.11f)};
            if(pair) node.gameObject.AddComponent<MirrorModifier>();
            var layout=node.gameObject.AddComponent<BlockLayoutGroup>();
            layout.axis=LayoutAxis.Y;
            layout.mode=Distribution.Elements;
            void Segment(string name,float height,float width,float depth,bool flex=false)
            {
                var part=Box(node.transform,name,O,Vector3.one,new Vector3(width-.3f,0,depth-.22f),Z*((.22f-depth)/2),stone);
                var size=part.gameObject.AddComponent<BlockLayoutElement>();
                size.preferred=height;
                if(flex) { size.mode=ElementSize.Flexible; size.min=.1f; }
            }
            Segment("Base",.3f,.3f,.22f);
            Segment("Shaft",2.2f,.2f,.16f,true);
            Segment("Neck",.08f,.26f,.2f);
            Segment("Capital",.3f,.3f,.22f);
            Segment("Crown",.12f,.35f,.26f);
        }

        static void Entry(Transform parent,Color stone)
        {
            var root=Root(parent,"Entrance",FacadeSlot.Entrance);
            Column(root.transform,stone,true);
            Box(root.transform,"Lintel",O+Z*.5f,X+Z*.5f,new Vector3(.07f,.14f,.2f),new Vector3(0,2.29f,-.1f),stone);
            Box(root.transform,"Cornice",Z*.5f,X+Z*.5f,new Vector3(.7f,.08f,.34f),new Vector3(0,2.4f,-.17f),stone);
        }

        static void Door(Transform parent)
        {
            var leaf=Root(parent,"Door Leaf",FacadeSlot.DoorLeaf);
            var t=leaf.transform;
            Box(t,"Slab",O,Vector3.one,O,O,Dark);
            var panels=LayoutTools.Node(t,"Panels");
            panels.rect.sizeDelta=new Vector3(-.18f,-.22f,0);
            var rows=panels.gameObject.AddComponent<BlockLayoutGroup>();
            rows.axis=LayoutAxis.Y;
            rows.mode=Distribution.FixedCount;
            rows.count=3; rows.gap=.105f;
            Box(panels.transform,"Border",O,X+Y,new Vector3(0,0,.018f),-Z*.01f,new Color(.45f,.61f,.49f));
            Box(panels.transform,"Inset",O,X+Y,new Vector3(-.06f,-.06f,.02f),-Z*.024f,new Color(.12f,.34f,.32f));
            Box(t,"Handle",X+Y*.47f,X+Y*.47f,new Vector3(.06f,.22f,.08f),new Vector3(-.06f,0,-.04f),Gold);
        }

        static void Shutters(Transform parent,Color color)
        {
            var pair=LayoutTools.Node(parent,"Shutter Pair");
            pair.rect=new BlockRect{anchorMax=Y,pivot=C,sizeDelta=new Vector3(.3f,0,.07f),anchoredPosition=new Vector3(-.26f,0,-.055f)};
            pair.gameObject.AddComponent<MirrorModifier>();
            Box(pair.transform,"Board",O,Vector3.one,O,O,color);
            var slats=LayoutTools.Node(pair.transform,"Slats");
            var group=slats.gameObject.AddComponent<BlockLayoutGroup>();
            group.axis=LayoutAxis.Y; group.mode=Distribution.FixedPitch;
            group.thickness=.04f; group.pitch=.13f; group.padding=.04f;
            Box(slats.transform,"Slat",O,X+Y,new Vector3(-.025f,0,.04f),-Z*.02f,color*.7f);
        }

        static void Flowers(Transform parent,Color color,Color stone)
        {
            var planter=LayoutTools.Node(parent,"Flower Box");
            var t=planter.transform;
            Box(t,"Box",O,X,new Vector3(0,.2f,.31f),new Vector3(0,-.08f,-.275f),color);
            Box(t,"Rim",O,X,new Vector3(.06f,.07f,.36f),new Vector3(0,-.005f,-.28f),stone);
            var plants=LayoutTools.Node(t,"Plants");
            var group=plants.gameObject.AddComponent<BlockLayoutGroup>();
            group.mode=Distribution.AutoFit; group.pitch=.18f;
            Box(plants.transform,"Foliage",O,X,new Vector3(0,.12f,.22f),new Vector3(0,.09f,-.29f),new Color(.23f,.46f,.25f));
            Box(plants.transform,"Bloom",X*.5f,X*.5f,new Vector3(.1f,.09f,.13f),new Vector3(0,.195f,-.285f),new Color(.96f,.33f,.31f));
        }

        static void Awning(Transform parent,Color stripe,Color stone)
        {
            var t=LayoutTools.Node(parent,"Awning");
            t.rect.sizeDelta=X*.24f;
            var group=t.gameObject.AddComponent<BlockLayoutGroup>();
            group.mode=Distribution.Children;
            for(int i=0;i<9;i++)
            {
                var lane=LayoutTools.Node(t.transform,"Stripe "+(i+1));
                lane.tint=i%2==0?stripe:stone;
                var cloth=Box(lane.transform,"Canvas",Y,X+Y,new Vector3(0,.055f,1.018f),new Vector3(0,-.068f,-.485f),Color.white);
                cloth.partRotation=new Vector3(-17.72f,0,0);
                Box(lane.transform,"Valance",Y,X+Y,new Vector3(0,.16f,.05f),new Vector3(0,-.33f,-.945f),Color.white);
            }
        }

        public static GameObject Part(string key,Transform parent)
        {
            var path=StageC614Setup.Library+"/"+key+".prefab";
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!asset) throw new ArgumentException("部材が見つかりません "+path);
            var go=(GameObject)PrefabUtility.InstantiatePrefab(asset,parent);
            Undo.RegisterCreatedObjectUndo(go,"Add "+key);
            return go;
        }

        public static void Add(CityBlock house,bool shade=false,bool shared=false)
        {
            var front=house.GetComponentsInChildren<WallGenerator>().SingleOrDefault(w=>w.edge==WallFace.Front && w.transform.parent==house.transform);
            if(!front) throw new ArgumentException("先に City Block を適用し、有効な正面壁を用意してください");
            var wall=front.transform;
            var stone=house.design.style.stone;
            bool Has(FacadeSlot slot)=>wall.GetComponentsInChildren<FacadeAnchor>(true).Any(a=>a.transform.parent==wall && a.slot==slot);
            if(shared)
            {
                if(!Has(FacadeSlot.Pillar)) Part("Column",wall);
                if(!Has(FacadeSlot.Entrance)) Part("Entrance",wall);
                if(!Has(FacadeSlot.DoorLeaf)) Part("Door Leaf",wall);
            }
            else
            {
            if(!Has(FacadeSlot.Pillar)) Column(Root(wall,"Column",FacadeSlot.Pillar).transform,stone,false);
            if(!Has(FacadeSlot.Entrance)) Entry(wall,stone);
            if(!Has(FacadeSlot.DoorLeaf)) Door(wall);
            }
            foreach(var opening in house.GetComponentsInChildren<OpeningModifier>())
            {
                var row=opening.GetComponentInParent<FacadeLayoutGroup>();
                if(!row || opening.GetComponent<BlockTransform>() || opening.GetComponentsInChildren<FacadeAnchor>(true).Any(a=>a.slot==FacadeSlot.WindowDetails)) continue;
                var flags=row.detail;
                if(shade && row.floors==FloorScope.Ground) flags|=WindowDetail.Awning;
                if(flags==0) continue;
                bool Use(WindowDetail d)=>(flags&d)!=0;
                var t=Root(opening.transform,"Window Details",FacadeSlot.WindowDetails).transform;
                if(Use(WindowDetail.Mullions))
                {
                    Box(t,"Transom",Y,X+Y,new Vector3(0,.05f,.06f),new Vector3(0,-.315f,-.05f),stone);
                    Box(t,"Sill",O,X,new Vector3(.2f,.09f,.21f),new Vector3(0,-.045f,-.105f),stone);
                }
                if(Use(WindowDetail.Shutters)) { if(shared) Part("Shutter Pair",t); else Shutters(t,row.accent); }
                if(Use(WindowDetail.Flowers)) { if(shared) Part("Flower Box",t); else Flowers(t,row.accent,stone); }
                if(Use(WindowDetail.Rail))
                {
                    var railing=LayoutTools.AttachRailing(t);
                    Undo.RegisterCreatedObjectUndo(railing.gameObject,"Add railing");
                }
                if(Use(WindowDetail.Awning) || Use(WindowDetail.Mullions))
                {
                    var crown=Root(opening.transform,"Window Crown",FacadeSlot.WindowDetails,true).transform;
                    if(Use(WindowDetail.Mullions)) Box(crown,"Mullion",X*.5f,X*.5f+Y,new Vector3(.06f,0,.06f),-Z*.05f,stone);
                    if(Use(WindowDetail.Awning)) { if(shared) Part("Awning",crown); else Awning(crown,row.accent,stone); }
                }
            }
        }

        [MenuItem("GameObject/Unity City/Expand Facade Parts",false,32)]
        static void Expand()
        {
            var b=Selection.activeGameObject.GetComponentInParent<CityBlock>();
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            try
            {
                Add(b);
                CityBuilder.Apply(b,b.design,CityBuilder.Street(b));
                Undo.CollapseUndoOperations(group);
            }
            catch { Undo.RevertAllDownToGroup(group); throw; }
        }
        [MenuItem("GameObject/Unity City/Expand Facade Parts",true)]
        static bool CanExpand()=>!Application.isPlaying && Selection.activeGameObject &&
            !EditorUtility.IsPersistent(Selection.activeGameObject) && Selection.activeGameObject.GetComponentInParent<CityBlock>();
    }
}
