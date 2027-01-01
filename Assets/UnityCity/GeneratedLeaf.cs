using UnityEngine;
namespace UnityCity
{
    [ExecuteAlways,RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
    public class GeneratedLeaf : MonoBehaviour
    {
        Mesh mesh;
        void OnEnable()
        {
            var shell=GetComponentInParent<BlockShell>();
            if(!shell || mesh) return;
            var geometry=new ShellGeometry(shell.plan,shell.contacts,shell.settings);
            geometry.BuildParts(shell.settings.leafParts);
            mesh=geometry.Mesh(false);
            GetComponent<MeshFilter>().sharedMesh=mesh;
        }
        void OnDisable()
        {
            if(!mesh) return;
            GetComponent<MeshFilter>().sharedMesh=null;
            if(Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
            mesh=null;
        }
    }
}
