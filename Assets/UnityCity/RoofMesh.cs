using System;
using UnityEngine;
namespace UnityCity
{
    [ExecuteAlways,RequireComponent(typeof(RoofGenerator),typeof(MeshFilter),typeof(MeshRenderer))]
    public class RoofMesh : MonoBehaviour
    {
        public Vector2 size=new(6,5);
        public EdgeLayoutGroup perimeter;
        public RoofShape shape=RoofShape.Hip;
        [Min(0)] public float rise=1.5f;
        public Color soffit=new(.82f,.72f,.56f);
        Mesh mesh;
        void OnEnable()=>Rebuild();
        public void Rebuild()
        {
            var node=GetComponent<BlockTransform>();
            var roof=GetComponent<RoofGenerator>();
            if(!node.enabled || !roof.enabled) { OnDisable(); return; }
            Vector2[] path;
            float height=0;
            if(perimeter)
            {
                if(perimeter.transform!=transform.parent) throw new ArgumentException("Perimeter は親の Edge Layout Group を指定してください");
                path=perimeter.Path();
                height=perimeter.height;
            }
            else path=node.Path(size);
            path=SetbackModifier.Resolve(this,path);
            var builder=new ShellGeometry(BlockDesign.Default,Array.Empty<Contact>());
            builder.BuildRoofMesh(path,shape,height,rise,roof.Thickness,roof.overhang,node.tint,soffit);
            var next=builder.Mesh(false);
            OnDisable();
            mesh=next;
            GetComponent<MeshFilter>().sharedMesh=mesh;
            if(TryGetComponent<MeshCollider>(out var col)) col.sharedMesh=mesh;
        }
        void OnDisable()
        {
            if(!mesh) return;
            GetComponent<MeshFilter>().sharedMesh=null;
            if(TryGetComponent<MeshCollider>(out var col)) col.sharedMesh=null;
            if(Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
            mesh=null;
        }
    }
    public partial class ShellGeometry
    {
        public void BuildRoofMesh(Vector2[] path,RoofShape shape,float height,float rise,float depth,float eaves,Color top,Color underside)
            =>RoofSurface.Build(path,shape,height,rise,depth,(a,b,c,d,inside)=>Quad(a,b,c,d,inside?underside:top),null,eaves);
    }
}
