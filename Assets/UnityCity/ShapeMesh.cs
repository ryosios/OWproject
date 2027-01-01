using System.Collections.Generic;
using UnityEngine;
namespace UnityCity
{
    // Standalone XY surface. The component owns only its transient mesh.
    [ExecuteAlways,RequireComponent(typeof(SurfaceGenerator),typeof(MeshFilter),typeof(MeshRenderer))]
    public class ShapeMesh : MonoBehaviour
    {
        public Vector2 size=new(3,2);
        public bool collision=true;
        Mesh mesh;
        void OnEnable()=>Rebuild();
        void OnDisable()
        {
            if(!mesh) return;
            if(GetComponent<MeshFilter>().sharedMesh==mesh) GetComponent<MeshFilter>().sharedMesh=null;
            if(TryGetComponent<MeshCollider>(out var c) && c.sharedMesh==mesh) c.sharedMesh=null;
            if(Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
        }
        public void Rebuild()
        {
            var node=GetComponent<BlockTransform>();
            if(!(size.x>0 && size.y>0)) throw new System.ArgumentException("面の寸法が不正です");
            if(!node.enabled || !GetComponent<SurfaceGenerator>().enabled) { OnDisable(); return; }
            var offset=GetComponent<OffsetModifier>();
            bool shifted=offset && offset.enabled;
            var shape=SurfaceGenerator.Resolve(node,new Vector3(size.x,size.y,.2f),1,shifted?offset.contour:0);
            var vertices=new List<Vector3>();
            var triangles=new List<int>();
            var shift=shifted?Vector3.back*offset.normal:Vector3.zero;
            shape.Extrude(SurfaceGenerator.Depth(node),(a,b,c,d)=>{
                int n=vertices.Count;
                vertices.Add(a+shift); vertices.Add(b+shift); vertices.Add(c+shift); vertices.Add(d+shift);
                void Triangle(int i,int j,int k)
                {
                    if(Vector3.Cross(vertices[j]-vertices[i],vertices[k]-vertices[i]).sqrMagnitude<1e-12f) return;
                    triangles.Add(i); triangles.Add(j); triangles.Add(k);
                }
                Triangle(n,n+1,n+2); Triangle(n,n+2,n+3);
            });
            if(!mesh) mesh=new Mesh{name="Generated surface",hideFlags=HideFlags.HideAndDontSave,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles,0);
            mesh.SetUVs(0,vertices.ConvertAll(v=>(Vector2)v));
            mesh.SetUVs(1,new Vector2[vertices.Count]);
            mesh.SetUVs(2,new Vector4[vertices.Count]);
            mesh.SetUVs(3,vertices.ConvertAll(v=>(Vector4)node.tint.linear));
            mesh.SetColors(new Color[vertices.Count]);
            mesh.RecalculateNormals();
            GetComponent<MeshFilter>().sharedMesh=mesh;
            if(TryGetComponent<MeshCollider>(out var collider)) collider.sharedMesh=collision && triangles.Count>0?mesh:null;
        }
    }
}
