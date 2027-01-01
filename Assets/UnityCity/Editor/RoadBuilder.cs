using System;
using UnityEditor;
using UnityEngine;

namespace UnityCity.Roads
{
    public static class RoadBuilder
    {
        public static RoadPlanner Preview(RoadNetwork network,RoadPlan plan)
        {
            if (!network.support || !network.material || network.support.GetComponentInParent<RoadSurface>())
                throw new ArgumentException("元の地面Colliderと道路用素材を指定してください");
            if(network.transform.position!=Vector3.zero || network.transform.rotation!=Quaternion.identity ||
               network.transform.lossyScale!=Vector3.one) throw new ArgumentException("Road Network のTransformは原点・等倍にしてください");
            Physics.SyncTransforms();
            var result=RoadSectionLayoutGroup.Prepare(network,plan.Copy());
            result.Build();
            foreach(var b in UnityEngine.Object.FindObjectsByType<CityBlock>(FindObjectsSortMode.None))
            {
                if(b.gameObject.scene!=network.gameObject.scene) continue;
                var threshold=b.transform.TransformPoint(new Vector3(b.design.entry,0,b.design.Front-.65f));
                var design=b.design;
                float height=b.generated && b.generated.Surface?b.generated.Surface.bounds.max.y:design.Height+1.8f;
                var footprints=design.HasWing?new[]{design.MainRect,design.WingRect}:new[]{design.MainRect};
                foreach(var part in result.outputs)
                {
                    if(part.name!="Bridge" && !part.name.EndsWith("stairs")) continue;
                    var bounds=new Bounds(part.mesh.positions[0],Vector3.zero);
                    foreach(var p in part.mesh.positions)bounds.Encapsulate(p);
                    if(bounds.Intersects(new Bounds(threshold+Vector3.up*1.1f,new Vector3(1.4f,2.2f,1.3f))))
                        throw new ArgumentException(part.name+" / "+b.name+" 玄関の通行帯と干渉");
                    foreach(var rect in footprints)
                    {
                        var body=new Bounds(b.transform.TransformPoint(rect.center.x,height/2,rect.center.y),Vector3.zero);
                        foreach(float x in new[]{rect.xMin,rect.xMax})
                        foreach(float z in new[]{rect.yMin,rect.yMax})
                        {
                            body.Encapsulate(b.transform.TransformPoint(x,0,z));
                            body.Encapsulate(b.transform.TransformPoint(x,height,z));
                        }
                        if(bounds.Intersects(body))
                        {
                            result.warnings.Add(part.name+" / "+b.name+" 屋根・壁の範囲と重なります");
                            break;
                        }
                    }
                }
                foreach(var t in result.tracks)
                {
                    var style=t.route.style;
                    float radius=style.width/2+Mathf.Max(style.left,style.right);
                    foreach(var p in t.samples)
                    {
                        var v=b.transform.InverseTransformPoint(p);
                        if(v.y<height && Array.Exists(footprints,r=>
                            Mathf.Abs(v.x-r.center.x)<r.width/2+radius-.01f &&
                            Mathf.Abs(v.z-r.center.y)<r.height/2+radius-.01f))
                        {
                            result.warnings.Add(t.route.name+" / "+b.name+" 建物外周に接近・干渉の可能性");
                            break;
                        }
                    }
                }
            }
            return result;
        }

        public static void Apply(RoadNetwork network,RoadPlan draft)
        {
            var preview=Preview(network,draft);
            var applied=preview.ResolvedPlan.Copy();
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            const string label="Apply road network";
            try
            {
                var root=new GameObject("Generated Roads").transform;
                root.SetParent(network.transform,false);
                Undo.RegisterCreatedObjectUndo(root.gameObject,label);
                foreach(var output in preview.outputs)
                {
                    if(output.mesh.positions.Count==0) continue;
                    var go=new GameObject(output.name);
                    go.transform.SetParent(root,false);
                    var surface=go.AddComponent<RoadSurface>();
                    surface.Init(output.mesh,network.material,output.id,output.links);
                    Undo.RegisterCreatedObjectUndo(go,label);
                }
                PathInstances.Build(root,preview.placements,label);
                Undo.RegisterCompleteObjectUndo(network,label);
                if(network.generated) Undo.DestroyObjectImmediate(network.generated.gameObject);
                network.generated=root;
                network.plan=applied;
                Undo.CollapseUndoOperations(group);
            }
            catch {Undo.RevertAllDownToGroup(group); throw;}
        }
    }
}
