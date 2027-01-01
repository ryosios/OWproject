using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityCity.Roads
{
    [System.Serializable]
    public class Pavement
    {
        public List<Vector3> positions=new();
        public List<Vector4> colors=new();
        public List<int> visible=new(),collision=new();
        public void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint,bool physical=true)
        {
            var normal=Vector3.Cross(b-a,c-a);
            if (normal.sqrMagnitude<1e-11f) return;
            if(normal.y<0) (b,c)=(c,b);
            int i=positions.Count;
            positions.Add(a);positions.Add(b);positions.Add(c);
            Vector4 color=tint.linear;
            for(int j=0;j<3;j++)
            {
                colors.Add(color);
                visible.Add(i+j);
                if(physical) collision.Add(i+j);
            }
        }
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,bool physical=true)
        {
            Tri(a,b,c,tint,physical); Tri(a,c,d,tint,physical);
        }
        public void Box(Vector3 center,Vector3 along,float length,float width,float height,Color tint,bool physical=true)
        {
            var x=Vector3.Cross(Vector3.up,along)*width*.5f;
            var z=along*length*.5f;
            var y=Vector3.up*height;
            var o=center-y*.5f;
            var a=o-x-z; var b=o+x-z; var c=o+x+z; var d=o-x+z;
            Quad(a+y,b+y,c+y,d+y,tint,physical);
            Quad(a,a+y,b+y,b,tint,physical); Quad(b,b+y,c+y,c,tint,physical);
            Quad(c,c+y,d+y,d,tint,physical); Quad(d,d+y,a+y,a,tint,physical);
            int start=visible.Count;
            Quad(a,b,c,d,tint,physical);
            for(int i=start;i<visible.Count;i+=3)
            {
                (visible[i],visible[i+1])=(visible[i+1],visible[i]);
                if(physical)
                {
                    int j=collision.Count-(visible.Count-i);
                    (collision[j],collision[j+1])=(collision[j+1],collision[j]);
                }
            }
        }

        public Mesh Make(bool physics)
        {
            var mesh=new Mesh {name=physics?"Walkable":"Paving",hideFlags=HideFlags.HideAndDontSave,
                indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(positions);
            mesh.SetTriangles(physics?collision:visible,0);
            if(!physics)
            {
                mesh.SetUVs(0,positions.ConvertAll(v=>new Vector2(v.x,v.z)));
                mesh.SetUVs(3,colors);
                mesh.SetColors(positions.ConvertAll(v=>Color.clear));
                mesh.SetUVs(1,new Vector2[positions.Count]);
                mesh.SetUVs(2,new Vector4[positions.Count]);
                mesh.RecalculateNormals();
            }
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    [ExecuteAlways,RequireComponent(typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider))]
    public class RoadSurface:MonoBehaviour
    {
        [HideInInspector] public Pavement data;
        public string sourceId;
        public string[] links;
        Mesh display,physics;
        public void Init(Pavement source,Material mat,string id,string[] endpoints)
        {
            data=source; sourceId=id; links=endpoints;
            GetComponent<MeshRenderer>().sharedMaterial=mat;
            OnEnable();
        }
        void OnEnable()
        {
            if(display || data==null || data.positions.Count==0) return;
            display=data.Make(false);
            GetComponent<MeshFilter>().sharedMesh=display;
            if(data.collision.Count>0)
            {
                physics=data.Make(true);
                GetComponent<MeshCollider>().sharedMesh=physics;
            }
        }
        void OnDisable()
        {
            if(!display) return;
            GetComponent<MeshFilter>().sharedMesh=null;
            GetComponent<MeshCollider>().sharedMesh=null;
            if(Application.isPlaying){Destroy(display); if(physics) Destroy(physics);}
            else {DestroyImmediate(display); if(physics) DestroyImmediate(physics);}
            display=physics=null;
        }
    }
}
