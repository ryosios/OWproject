using System.Collections.Generic;
using UnityEngine;

namespace UnityCity
{
    public class InteriorTour : MonoBehaviour
    {
        public InteriorRoom[] rooms;
        public bool walkMode;
        public int Collected { get; private set; }
        readonly HashSet<(string building, string placement, FurnitureCatalog.ActionKind kind)> consumed = new();
        public InteriorRoom Current { get; private set; }
        public float OpenAmount { get; private set; }
        public int Created { get; private set; }
        public readonly Dictionary<string,Transform> active = new Dictionary<string,Transform>();
        sealed class Instance
        {
            public (string id,GameObject prefab) key;
            public Transform root;
            public BoxCollider collider;
            public Renderer[] renderers;
            public Material[][] original;
            public bool changed;
        }
        readonly Dictionary<(string id,GameObject prefab),Stack<Instance>> pool=new();
        readonly Dictionary<Transform,Instance> instances=new();
        InteriorRoom requested;
        readonly List<(Vector3 origin, Mesh mesh, Material material, float time)> bursts = new();

        static void Lighting(InteriorRoom room,bool enabled)
        {
            foreach (var light in room.GetComponentsInChildren<Light>()) light.enabled=enabled;
        }

        void Start()
        {
            Prewarm();
            if (walkMode) foreach (var room in rooms) Lighting(room,room==Current);
        }

        public void Visit(InteriorRoom room) => requested = room;

        void Rent(InteriorRoom room)
        {
            var rows = room.layout.rows;
            string errors = InteriorRules.Validate(room, rows);
            if (errors.Length > 0) { Debug.LogError(errors); requested=null; return; }
            Current=room;
            if (walkMode) Lighting(room,true);
            foreach (var p in rows)
            {
                var item = room.catalog.ItemFor(p.assetId);
                if (consumed.Contains((room.buildingId,p.placementId,item.action))) continue;
                var box=InteriorRules.Resolve(room,rows,p);
                var free=Free(item);
                var instance=free.Count>0?free.Pop():Create(item);
                var t=instance.root;
                t.SetParent(room.transform,false);
                new PrefabPlacement(item.prefab,item.prefab?box.bottom:box.Center,box.rotation).Apply(t);
                t.name=p.placementId;
                if(item.prefab)
                {
                    instance.collider.size=box.size;
                    instance.collider.center=Vector3.up*(box.size.y*.5f);
                    if(item.useFinish)
                    {
                        var finish=room.catalog.Finish(p.materialId);
                        foreach(var renderer in instance.renderers)
                        {
                            var slots=renderer.sharedMaterials;
                            for(int j=0;j<slots.Length;j++) slots[j]=finish;
                            renderer.sharedMaterials=slots;
                        }
                        instance.changed=true;
                    }
                }
                else
                {
                    t.localScale=box.size;
                    instance.renderers[0].sharedMaterial=room.catalog.Finish(p.materialId);
                }
                instance.collider.enabled=!item.decoration && item.action!=FurnitureCatalog.ActionKind.Pickup;
                t.gameObject.SetActive(true);
                active.Add(p.placementId,t);
            }
        }

        Stack<Instance> Free(FurnitureCatalog.Item item)
        {
            var key=(item.id,item.prefab);
            if(!pool.TryGetValue(key,out var free)) pool[key]=free=new Stack<Instance>();
            return free;
        }

        Instance Create(FurnitureCatalog.Item item)
        {
            var go=item.prefab?new GameObject(item.id):GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.SetActive(false);
            go.transform.SetParent(transform,false);
            if(item.prefab)
            {
                var model=Instantiate(item.prefab,go.transform,false);
                model.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                foreach(var c in model.GetComponentsInChildren<Collider>(true)) c.enabled=false;
                go.AddComponent<BoxCollider>();
            }
            var instance=new Instance{key=(item.id,item.prefab),root=go.transform,
                collider=go.GetComponent<BoxCollider>(),renderers=go.GetComponentsInChildren<Renderer>(true)};
            instance.original=System.Array.ConvertAll(instance.renderers,r=>r.sharedMaterials);
            instance.collider.enabled=false;
            instances.Add(go.transform,instance);
            Created++;
            return instance;
        }

        public void Prewarm()
        {
            if(Current || rooms==null) return;
            var seen=new HashSet<FurnitureCatalog>();
            foreach(var room in rooms)
            {
                if(!room || !room.catalog || !seen.Add(room.catalog) || room.catalog.items==null) continue;
                foreach(var item in room.catalog.items)
                {
                    if(item.prewarm<=0 || (item.prefab && (!item.prefab.activeSelf || item.prefab.scene.IsValid() ||
                        item.prefab.GetComponentInChildren<Rigidbody>(true)))) continue;
                    var free=Free(item);
                    while(free.Count<item.prewarm) free.Push(Create(item));
                }
            }
        }

        void Release(Transform t)
        {
            var instance=instances[t];
            t.gameObject.SetActive(false);
            t.SetParent(transform,false);
            t.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            t.localScale=Vector3.one;
            if(instance.changed)
            {
                for(int i=0;i<instance.renderers.Length;i++)
                    instance.renderers[i].sharedMaterials=instance.original[i];
                instance.changed=false;
            }
            if(!instance.key.prefab) instance.renderers[0].sharedMaterial=null;
            instance.collider.enabled=false;
            t.name=instance.key.id;
            pool[instance.key].Push(instance);
        }

        public int VisibleCount(Transform t)
        {
            int count=0;
            foreach(var r in instances[t].renderers) if(r.enabled && r.isVisible) count++;
            return count;
        }

        public string Nearby(Vector3 feet, out FurnitureCatalog.ActionKind kind)
        {
            kind=FurnitureCatalog.ActionKind.Fixed;
            string id=null;
            if (!Current || OpenAmount<1) return null;
            float best=1.6f;
            foreach (var pair in active)
            {
                var instance=instances[pair.Value];
                var action=Current.catalog.ItemFor(instance.key.id).action;
                var center=pair.Value.TransformPoint(instance.collider.center);
                if (action==FurnitureCatalog.ActionKind.Fixed) continue;
                var delta=center-(feet+Vector3.up*.6f);
                if (delta.magnitude>=best || Physics.Linecast(feet+Vector3.up*1.3f,center,out var hit)
                    && hit.transform!=pair.Value) continue;
                best=delta.magnitude;
                id=pair.Key;
                kind=action;
            }
            return id;
        }

        public bool Interact(string id,Vector3 feet)
        {
            if (id==null || Nearby(feet,out var kind)!=id ||
                !consumed.Add((Current.buildingId,id,kind))) return false;
            if (kind==FurnitureCatalog.ActionKind.Pickup) Collected++;
            else if (kind==FurnitureCatalog.ActionKind.Crate)
            {
                var crate=active[id];
                var mesh=crate.GetComponentInChildren<MeshFilter>();
                if(mesh && mesh.sharedMesh && mesh.TryGetComponent<Renderer>(out var renderer) && renderer.sharedMaterial)
                    bursts.Add((crate.TransformPoint(instances[crate].collider.center),mesh.sharedMesh,renderer.sharedMaterial,Time.time));
            }
            Release(active[id]);
            active.Remove(id);
            return true;
        }

        void ReturnAll()
        {
            if (walkMode) Lighting(Current,false);
            bursts.Clear();
            foreach (var t in active.Values) Release(t);
            active.Clear();
            Current=null;
        }

        public void Tick(float seconds)
        {
            if (!Current && requested) Rent(requested);
            if (!Current) return;
            OpenAmount=Mathf.MoveTowards(OpenAmount,Current==requested ? 1 : 0,seconds*2);
            float angle=Current.TryGetComponent<CityBlock>(out var city) ? city.design.Angle : 95;
            Current.door.localRotation=Quaternion.Euler(0,angle * OpenAmount,0);
            if (OpenAmount==0 && Current!=requested) ReturnAll();
        }

        void Update() { if (!walkMode) Tick(Time.deltaTime); }

        // Render fragments without creating physics bodies or retaining a pooled crate.
        void LateUpdate()
        {
            for (int i=bursts.Count-1;i>=0;i--)
            {
                var burst=bursts[i];
                float t=Time.time-burst.time;
                if (t>=.48f) { bursts.RemoveAt(i); continue; }
                for(int j=0;j<8;j++)
                {
                    var rotation=Quaternion.Euler(0,45*j,0);
                    var velocity=rotation*Vector3.forward*1.35f+Vector3.up*(1.2f+.4f*(j%3));
                    var position=burst.origin+velocity*t+Physics.gravity*(.5f*t*t);
                    position.y=Mathf.Max(.08f,position.y);
                    var matrix=Matrix4x4.TRS(position,rotation*Quaternion.Euler(620*t,0,0),
                        Vector3.one*(.17f*(1-t/.48f)));
                    Graphics.DrawMesh(burst.mesh,matrix,burst.material,0);
                }
            }
        }

        void OnGUI()
        {
            if (walkMode) return;
            GUILayout.BeginArea(new Rect(16,16,220,200),GUI.skin.box);
            foreach (var room in rooms)
                if (GUILayout.Button(room.name,GUILayout.Height(32))) Visit(room);
            if (GUILayout.Button("Close",GUILayout.Height(32))) Visit(null);
            GUILayout.Label($"Active {active.Count}   Created {Created}");
            GUILayout.EndArea();
        }
    }
}
