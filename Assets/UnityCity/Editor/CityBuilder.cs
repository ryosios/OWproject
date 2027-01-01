using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UnityCity
{
    public static class CityBuilder
    {
        public static Contact[] Inspect(CityBlock block,BlockDesign p,CityBlock[] all,CityBlock edited,BlockDesign next)
        {
            p.Check();
            if (block.transform.lossyScale!=Vector3.one) throw new ArgumentException("Scaleは1が必要です");
            if (block.TryGetComponent<InteriorRoom>(out var room))
            {
                string error=InteriorRules.Validate(room,room.layout.rows,null,p);
                if (error.Length>0) throw new ArgumentException(block.name+" "+error);
            }
            var result=new List<Contact>();
            foreach(var other in all)
            {
                if (other==block) continue;
                if (other.buildingId==block.buildingId) throw new ArgumentException("建物IDが重複しています");
                var q=other==edited?next:other.design;
                var delta=block.transform.InverseTransformPoint(other.transform.position);
                if (delta.magnitude>p.width+p.depth+q.width+q.depth+(p.HasWing?p.wingDepth:0)+(q.HasWing?q.wingDepth:0)) continue;
                float yaw=Quaternion.Angle(block.transform.rotation,other.transform.rotation);
                if(p.HasWing || q.HasWing)
                {
                    if(yaw>.01f && yaw<179.99f) throw new ArgumentException("L字の隣接判定は同方向・対面のみです");
                    var ours=p.HasWing?new[]{p.MainRect,p.WingRect}:new[]{p.MainRect};
                    var theirs=q.HasWing?new[]{q.MainRect,q.WingRect}:new[]{q.MainRect};
                    foreach(var lhs in ours)
                    foreach(var rhs in theirs)
                    {
                        var r=rhs;
                        r.center=new Vector2(delta.x,delta.z)+(yaw>179.99f?-rhs.center:rhs.center);
                        if(lhs.xMax>r.xMin-.001f && lhs.xMin<r.xMax+.001f &&
                            lhs.yMax>r.yMin-.001f && lhs.yMin<r.yMax+.001f)
                            throw new ArgumentException(block.name+" / "+other.name+" L字の棟間には隙間が必要です");
                    }
                    continue;
                }
                if (yaw>179.99f && Mathf.Abs(delta.z)>(p.depth+q.depth)/2) continue;
                if (yaw>.01f) throw new ArgumentException("隣接判定は同方向の棟、または離れた向かいの棟に対応します");
                float a=Mathf.Max(p.Front,delta.z+q.Front),b=Mathf.Min(-p.Front,delta.z-q.Front);
                if (b-a<=.001f) continue;
                int sign=delta.x>0?1:-1;
                float gap=Mathf.Abs(delta.x)-p.Half(a)-q.Half(a-delta.z);
                if (gap<-.001f) throw new ArgumentException(block.name+" と "+other.name+" の外周が重なります");
                if (gap>.001f || p.taper>0 || q.taper>0) continue;
                if (Mathf.Abs(delta.y)>.001f) throw new ArgumentException("接する側壁の床高が異なります");
                for(int f=0;f<Mathf.Min(p.Levels,q.Levels);f++)
                {
                    if (f>0 && (sign>0?p.Setback:q.Setback)>.001f) continue;
                    if(Mathf.Abs(p.Storey(f)-q.Storey(f))>.001f) throw new ArgumentException("接する側壁の階高が異なります");
                    var contact=new Contact {level=f,sign=sign,from=a,to=b};
                    if (contact.Covers(-.84f,.84f) && (sign<0?p.fixedLeft:p.fixedRight))
                        throw new ArgumentException(block.name+" の固定窓が隣棟と干渉します");
                    result.Add(contact);
                }
            }
            return result.OrderBy(x=>x.sign).ThenBy(x=>x.level).ThenBy(x=>x.from).ToArray();
        }

        public static CityBlock[] Street(CityBlock target) =>
            UnityEngine.Object.FindObjectsByType<CityBlock>(FindObjectsSortMode.None)
                .Where(x=>x.gameObject.scene==target.gameObject.scene).ToArray();

        public static Dictionary<CityBlock,Contact[]> Changes(CityBlock target,BlockDesign design,CityBlock[] all)
        {
            var changes=new Dictionary<CityBlock,Contact[]>();
            foreach(var b in all)
            {
                var c=Inspect(b,b==target?design:b.design,all,target,design);
                if (b==target || !b.generated || !c.SequenceEqual(b.generated.contacts)) changes.Add(b,c);
            }
            return changes;
        }

        public static void Apply(CityBlock target,BlockDesign design,CityBlock[] all)
        {
            design=FloorLayoutGroup.Resolve(target,design);
            var changes=Changes(target,design,all);
            var settings=changes.Keys.ToDictionary(b=>b,b=>ShellSettings.Capture(b,b==target?design:b.design));
            var prepared=new Dictionary<CityBlock,ShellGeometry>();
            foreach(var pair in changes)
            {
                var b=pair.Key;
                var config=settings[b];
                var geometry=new ShellGeometry(b==target?design:b.design,pair.Value,config);
                geometry.Build();
                prepared.Add(b,geometry);
            }
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            try
            {
                foreach(var pair in changes)
                    Replace(pair.Key,pair.Key==target?design:pair.Key.design,pair.Value,settings[pair.Key],prepared[pair.Key]);
                Undo.SetCurrentGroupName("Apply block design");
                Undo.CollapseUndoOperations(group);
            }
            catch { Undo.RevertAllDownToGroup(group); throw; }
        }

        static void Replace(CityBlock house,BlockDesign p,Contact[] contacts,ShellSettings settings,ShellGeometry geometry)
        {
            WallHierarchy.Sync(house,p);
            const string label="Build block";
            var go=new GameObject("Generated");
            go.transform.SetParent(house.transform,false);
            Undo.RegisterCreatedObjectUndo(go,label);
            var shell=Undo.AddComponent<BlockShell>(go);
            Undo.RegisterCompleteObjectUndo(shell,label);
            // Preview maps point at the authoring hierarchy. Only resolved values belong on the shell.
            settings.instances.Clear();
            shell.settings=settings;
            shell.Initialize(p,contacts,house.surface,geometry);
            PathInstances.Build(go.transform,settings.pathInstances,label);
            settings.pathInstances.Clear();
            var hinge=new GameObject("Hinge").transform;
            hinge.SetParent(go.transform,false);
            hinge.localPosition=new Vector3(p.LeafX,0,p.Front+(p.opensIn?.23f:-.03f));
            Undo.RegisterCreatedObjectUndo(hinge.gameObject,label);
            var door=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            door.name="Door";
            door.SetParent(hinge,false);
            door.localPosition=new Vector3(p.hingeRight?-.5f:.5f,1.1f,0);
            door.localScale=new Vector3(1,2.2f,.05f);
            door.GetComponent<Renderer>().sharedMaterial=house.doorMaterial;
            Undo.RegisterCreatedObjectUndo(door.gameObject,label);
            if(settings.customLeaf && settings.leafParts.Count>0)
            {
                door.GetComponent<Renderer>().enabled=false;
                var leaf=new GameObject("Door Panels");
                leaf.transform.SetParent(hinge,false);
                leaf.transform.localPosition=-hinge.localPosition;
                leaf.AddComponent<GeneratedLeaf>();
                leaf.GetComponent<MeshRenderer>().sharedMaterial=house.surface;
                Undo.RegisterCreatedObjectUndo(leaf,label);
            }
            Undo.RegisterCompleteObjectUndo(house,label);
            if (house.generated) Undo.DestroyObjectImmediate(house.generated.gameObject);
            house.generated=shell;
            house.hinge=hinge;
            house.design=p;
            if(house.TryGetComponent<InteriorRoom>(out var room))
            {
                Undo.RegisterCompleteObjectUndo(room,label);
                room.door=hinge;
                room.clearSize=new Vector3(p.width-.4f,p.Storey(0),p.depth-.4f);
            }
        }
    }
}
