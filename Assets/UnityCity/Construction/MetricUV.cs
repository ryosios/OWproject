using UnityEngine;

namespace UnityCity
{
    // Project in building metres before the building's world rotation or translation.
    [ExecuteAlways,RequireComponent(typeof(MeshFilter))]
    public class MetricUV : MonoBehaviour
    {
        [SerializeField] Vector3 dimensions;
        [SerializeField] Mesh source;
        Mesh projected;

        public void Configure(Vector3 size)
        {
            dimensions=size;
            source=GetComponent<MeshFilter>().sharedMesh;
            OnEnable();
        }

        void OnEnable()
        {
            if (!source || projected) return;
            projected=Instantiate(source);
            projected.hideFlags=HideFlags.HideAndDontSave;
            var vertices=source.vertices;
            var normals=source.normals;
            var uv=new Vector2[vertices.Length];
            for (int i=0;i<vertices.Length;i++)
            {
                Vector3 v=transform.localPosition+Vector3.Scale(vertices[i],transform.localScale)+dimensions.x*Vector3.right/2+dimensions.z*Vector3.forward/2;
                var n=normals[i];
                uv[i]=(Mathf.Abs(n.y)>.5f ? new Vector2(v.x,v.z)
                    : Mathf.Abs(n.z)>.5f ? new Vector2(v.x,v.y) : new Vector2(v.z,v.y))/2;
            }
            projected.uv=uv;
            projected.RecalculateTangents();
            GetComponent<MeshFilter>().sharedMesh=projected;
        }

        void OnDisable()
        {
            if (!projected) return;
            GetComponent<MeshFilter>().sharedMesh=source;
            if (Application.isPlaying) Destroy(projected); else DestroyImmediate(projected);
        }
    }
}
