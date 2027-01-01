using System;
using UnityEditor;
using UnityEngine;

namespace UnityCity
{
    public static class HouseBuilder
    {
        public static void Validate(PlotHouse house,HousePlan plan)
        {
            plan.Check();
            if (house.transform.lossyScale!=Vector3.one) throw new ArgumentException("Scale は 1 が必要です");
            if (house.generated && house.generated.parent!=house.transform)
                throw new ArgumentException("Generated の親が変わっています");
            if (house.TryGetComponent<InteriorRoom>(out var room))
            {
                var error=InteriorRules.Validate(room,room.layout.rows,plan);
                if (error.Length>0) throw new ArgumentException(error);
            }
        }

        public static void Apply(PlotHouse house,HousePlan plan)
        {
            Validate(house,plan);
            const string label="Generate single storey";
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(label);
            try
            {
                var root=new GameObject("Generated").transform;
                Undo.RegisterCreatedObjectUndo(root.gameObject,label);
                Undo.SetTransformParent(root,house.transform,label);
                Undo.RegisterCompleteObjectUndo(root,label);
                root.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                root.localScale=Vector3.one;
                var hinge=Build(root,house,plan);
                Undo.RegisterCompleteObjectUndo(house,label);
                if (house.generated) Undo.DestroyObjectImmediate(house.generated.gameObject);
                house.generated=root;
                house.plan=plan;
                if (house.TryGetComponent<InteriorRoom>(out var room))
                {
                    Undo.RegisterCompleteObjectUndo(room,label);
                    room.clearSize=plan.Clear;
                    room.door=hinge;
                }
                Undo.CollapseUndoOperations(group);
            }
            catch { Undo.RevertAllDownToGroup(group); throw; }
        }

        static Transform Build(Transform root,PlotHouse house,HousePlan p)
        {
            float w=p.size.x, h=p.size.y, d=p.size.z, z=p.Front+.1f;
            const float frame=HousePlan.Frame;
            Transform Box(string name,Vector3 center,Vector3 size,Material mat,Transform parent=null)
            {
                BlockLayout.Validate(size);
                var t=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                t.SetParent(parent ? parent : root,false);
                t.name=name;
                t.localPosition=center;
                t.localScale=size;
                t.GetComponent<Renderer>().sharedMaterial=mat;
                if (mat==house.grid || name=="Floor")
                {
                    var mapping=t.gameObject.AddComponent<MetricUV>();
                    mapping.Configure(p.size);
                }
                Undo.RegisterCreatedObjectUndo(t.gameObject,"Create "+name);
                return t;
            }

            Box("Floor",new Vector3(0,-.1f,0),new Vector3(w,.2f,d),house.floor);
            Box("FlatRoof",new Vector3(0,h+.1f,0),new Vector3(w,.2f,d),house.trim);
            foreach (int i in new[]{0,1,3})
            {
                var edge=BlockLayout.Edge(p.size,i,.2f);
                var size=i==0 ? edge.size : new Vector3(edge.size.z,h,edge.size.x);
                Box(i==0?"Rear":i==1?"Right":"Left",edge.center,size,house.grid);
            }

            float cursor=-w/2;
            void Wall(float left,float right,float bottom,float top)
            {
                if (right<=left || top<=bottom) return;
                Box("Front",new Vector3((left+right)/2,(bottom+top)/2,z),
                    new Vector3(right-left,top-bottom,.2f),house.grid);
            }
            void Opening(string key,float x,float width,float bottom,float height,bool entry)
            {
                float half=width/2, a=x-half-frame,b=x+half+frame,top=bottom+height;
                Wall(cursor,a,0,h);
                Wall(a,b,top+frame,h);
                if (!entry) Wall(a,b,0,bottom-frame);
                cursor=b;
                foreach (int sign in new[]{-1,1})
                    Box(key+" jamb",new Vector3(x+sign*(half+frame/2),bottom+height/2,z),
                        new Vector3(frame,height,.24f),house.trim);
                Box(key+" head",new Vector3(x,top+frame/2,z),new Vector3(b-a,frame,.24f),house.trim);
                if (!entry)
                {
                    Box(key+" sill",new Vector3(x,bottom-frame/2,z),new Vector3(b-a,frame,.28f),house.trim);
                    var glass=new GameObject(key+" glass collider").transform;
                    glass.SetParent(root,false);
                    glass.localPosition=new Vector3(x,bottom+height/2,z);
                    glass.gameObject.AddComponent<BoxCollider>().size=new Vector3(width,height,.02f);
                    Undo.RegisterCreatedObjectUndo(glass.gameObject,"Window collider");
                }
            }
            if (!p.plainFront) Opening("West", -p.WindowX,1.5f,.8f,1.5f,false);
            Opening("Entry",p.doorX,HousePlan.DoorWidth,0,HousePlan.DoorHeight,true);
            if (!p.plainFront) Opening("East",p.WindowX,1.5f,.8f,1.5f,false);
            Wall(cursor,w/2,0,h);
            foreach (int sign in new[]{-1,1})
                Box(sign<0?"PierL":"PierR",new Vector3(p.doorX+sign*.69f,1.2f,p.Front-.09f),
                    new Vector3(.2f,2.4f,.18f),house.accent);
            var hinge=new GameObject("Hinge").transform;
            hinge.SetParent(root,false);
            hinge.localPosition=new Vector3(p.doorX-.5f,0,p.Front-.03f);
            Undo.RegisterCreatedObjectUndo(hinge.gameObject,"Door hinge");
            Box("Door",new Vector3(.5f,1.1f,0),new Vector3(1,2.2f,.05f),house.accent,hinge);
            return hinge;
        }
    }
}
