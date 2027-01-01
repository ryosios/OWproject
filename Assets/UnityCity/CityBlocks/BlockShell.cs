using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityCity
{
    // Generated mesh is transient. The scene stores the accepted dimensions and contact intervals.
    [ExecuteAlways,RequireComponent(typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider))]
    public class BlockShell : MonoBehaviour
    {
        public BlockDesign plan;
        [HideInInspector] public ShellSettings settings=new();
        public Contact[] contacts=Array.Empty<Contact>();
        public int SideWindows {get; private set;}
        public int ArchCount {get; private set;}
        public int PlantCount {get; private set;}
        public Mesh Surface {get; private set;}
        Mesh collision;

        public void Initialize(BlockDesign design,Contact[] adjacent,Material material,ShellGeometry prepared=null)
        {
            plan=design;
            contacts=adjacent;
            GetComponent<MeshRenderer>().sharedMaterial=material;
            Generate(prepared);
        }

        void OnEnable()=>Generate(null);

        void Generate(ShellGeometry builder)
        {
            if (plan.width==0 || Surface) return;
            if(builder==null)
            {
                builder=new ShellGeometry(plan,contacts,settings);
                builder.Build();
            }
            SideWindows=builder.windows;
            ArchCount=builder.arches;
            PlantCount=builder.plants;
            Surface=builder.Mesh(false);
            collision=builder.Mesh(true);
            GetComponent<MeshFilter>().sharedMesh=Surface;
            GetComponent<MeshCollider>().sharedMesh=collision;
        }

        void OnDisable()
        {
            if (!Surface) return;
            GetComponent<MeshFilter>().sharedMesh=null;
            GetComponent<MeshCollider>().sharedMesh=null;
            if (Application.isPlaying) { Destroy(Surface); Destroy(collision); }
            else { DestroyImmediate(Surface); DestroyImmediate(collision); }
            Surface=collision=null;
        }
    }

    public partial class ShellGeometry
    {
        readonly BlockDesign p;
        readonly FacadeStyle style;
        readonly Contact[] contacts;
        readonly List<Vector3> vertices=new();
        readonly List<Vector2> uv=new();
        readonly List<Vector4> tint=new();
        readonly List<Color> masks=new();
        readonly List<int> faces=new(),solid=new();
        public int windows,arches,plants;
        float front,back;
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;

        readonly ShellSettings rules;
        public ShellGeometry(BlockDesign plan,Contact[] adjacent,ShellSettings settings=null)
        {
            p=plan; contacts=adjacent;
            rules=settings??new ShellSettings();
            var effective=p.style;
            if(rules.overrideRoof) effective.roofShape=rules.roof;
            style=effective;
            front=p.Front; back=-front;
        }

        public Mesh Mesh(bool physics)
        {
            var mesh=new Mesh {name=physics?"Shell Collision":"Shell Surface",
                hideFlags=HideFlags.HideAndDontSave,indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(vertices);
            mesh.SetTriangles(physics?solid:faces,0);
            if (!physics)
            {
                mesh.SetUVs(0,uv);
                mesh.SetUVs(3,tint);
                mesh.SetColors(masks);
                if(rules.customAppearance)
                {
                    var profile=rules.appearance;
                    mesh.SetUVs(2,masks.ConvertAll(profile.Effects));
                    mesh.SetUVs(1,vertices.ConvertAll(_=>new Vector2(1,profile.seed%8192)));
                }
                else
                {
                    mesh.SetUVs(1,new Vector2[vertices.Count]);
                    mesh.SetUVs(2,new Vector4[vertices.Count]);
                }
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        VertexMask[] partLayers;
        float partBase;

        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color,bool collide=true,bool show=true,bool dirt=false)
        {
            var normal=Vector3.Cross(b-a,c-a);
            int n=vertices.Count;
            bool horizontal=Mathf.Abs(normal.y)>Mathf.Max(Mathf.Abs(normal.x),Mathf.Abs(normal.z));
            bool side=Mathf.Abs(normal.x)>Mathf.Abs(normal.z);
            var shade=color*wallTint;
            var linear=(rules.customAppearance?rules.appearance.Tone(shade):shade).linear;
            void Vertex(Vector3 v)
            {
                vertices.Add(v);
                uv.Add(horizontal ? new Vector2(v.x,v.z) : new Vector2(side?v.z:v.x,v.y));
                tint.Add(linear);
                float ground=dirt?Mathf.Clamp01(1-v.y/.2f):0;
                var mask=new Color(0,ground*style.dirt,0,0);
                if(dirt && rules.masks.Count>0)
                {
                    float edge=openingDistance?.Invoke(v)??float.PositiveInfinity;
                    float h=v.y-materialHeight;
                    float top=p.Storey(p.LevelAt(materialHeight));
                    float boundary=Mathf.Min(Mathf.Min(edge,Mathf.Abs(h)),Mathf.Min(Mathf.Abs(h-(top-.2f)),Mathf.Abs(h-(top-.05f))));
                    foreach(var layer in rules.masks) layer.Paint(ref mask,v,p,edge,boundary);
                }
                if(partLayers!=null)
                    foreach(var layer in partLayers) layer.Paint(ref mask,v-Y*partBase,p);
                masks.Add(mask);
            }
            Vertex(a); Vertex(b); Vertex(c); Vertex(d);
            void Triangle(int i,int j,int k)
            {
                if (Vector3.Cross(vertices[j]-vertices[i],vertices[k]-vertices[i]).sqrMagnitude<1e-12f) return;
                if (show) { faces.Add(i); faces.Add(j); faces.Add(k); }
                if (collide) { solid.Add(i); solid.Add(j); solid.Add(k); }
            }
            Triangle(n,n+1,n+2); Triangle(n,n+2,n+3);
        }

        // Lower and upper rings in XZ order: front left, front right, rear right, rear left.
        void Prism(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 e,Vector3 f,Vector3 g,Vector3 h,
            Color color,bool collide=true,int omit=0,bool dirt=false)
        {
            Quad(a,b,c,d,color,collide);
            Quad(e,h,g,f,color,collide);
            Quad(a,e,f,b,color,collide,true,dirt);
            Quad(b,f,g,c,color,collide,omit!=1,dirt);
            Quad(c,g,h,d,color,collide,true,dirt);
            Quad(d,h,e,a,color,collide,omit!=-1,dirt);
        }

        void Slab(float l,float r,float l2,float r2,float z,float z2,float y,float top,Color color,
            bool collide=true,int omit=0,bool dirt=false)
        {
            if (top-y<.0001f || z2-z<.0001f || r-l<.0001f) return;
            Vector3 a=new(l,y,z),b=new(r,y,z),c=new(r2,y,z2),d=new(l2,y,z2);
            if (dirt && y==0 && top>.2f)
            {
                Slab(l,r,l2,r2,z,z2,0,.2f,color,collide,omit,true);
                y=.2f; a.y=b.y=c.y=d.y=y;
            }
            var rise=Y*(top-y);
            Prism(a,b,c,d,a+rise,b+rise,c+rise,d+rise,color,collide,omit,dirt);
        }

        void Box(float l,float r,float y,float top,float z,float z2,Color color,bool collide=true,bool dirt=false) =>
            Slab(l,r,l,r,z,z2,y,top,color,collide,0,dirt);

        void PlanarDeck(int level,float y,float thickness,bool hole)
        {
            var ring=PlanarShape.Footprint(p,level);
            if(y>0) ring=ContourGeometry.Offset(ring,-.035f);
            var shape=new PlanarShape{points=ring};
            if(hole) shape.cuts.Add(new ShapeCut{points=PlanarShape.Rectangle(BlockDesign.Stair-.7f,-p.StairHalfRun,BlockDesign.Stair+.7f,p.StairHalfRun)});
            Vector3 Map(Vector3 v)=>new(v.x,y-v.z,v.y);
            shape.Extrude(thickness,(a,b,c,d)=>Quad(Map(a),Map(b),Map(c),Map(d),style.stone));
        }

        void Deck(int level)
        {
            float y=p.Base(level), inset=p.Inset(level);
            // Keep upper slab ends inside the wall, away from coplanar facade faces.
            float margin=level>0 && (p.Levels>2 || p.HasWing)?.035f:0;
            void Full(float a,float b) => Slab(-p.Half(a)+margin,p.Half(a)-inset-margin,-p.Half(b)+margin,p.Half(b)-inset-margin,
                a,b,y-(level==0?Mathf.Max(.2f,p.foundation):.2f),y,style.stone);
            if(rules.planarFloors)
            {
                PlanarDeck(level,y,level==0?Mathf.Max(.2f,p.foundation):.2f,level>0);
                if(level==0) return;
            }
            else if (level==0) { Full(front,back); return; }
            float a=-p.StairHalfRun,b=p.StairHalfRun,x=BlockDesign.Stair;
            if(!rules.planarFloors) {
            Full(front+margin,a); Full(b,back-margin);
            Slab(-p.Half(a)+margin,x-.7f,-p.Half(b)+margin,x-.7f,a,b,y-.2f,y,style.stone);
            Slab(x+.7f,p.Half(a)-inset-margin,x+.7f,p.Half(b)-inset-margin,a,b,y-.2f,y,style.stone);
            }
            float rise=p.Storey(level-1);
            int steps=p.Steps(level-1);
            var span=new Vector3(0,rise,b-a);
            foreach(var step in ArrayModifier.Divide(span,steps))
            {
                float top=y-rise+step.end.y;
                Box(x-.6f,x+.6f,level==1?0:top-.21f,top,a+step.start.z,a+step.end.z,
                    step.index%2==0?style.stone:style.frames);
            }
            // Guard both sides of the void. Leave the landing open.
            foreach (int sign in new[]{-1,1})
            {
                float rail=x+sign*.74f;
                Box(rail-.04f,rail+.04f,y,y+1,a,b,style.frames);
            }
            if(level==p.Levels-1) Box(x-.78f,x+.78f,y,y+1,a-.1f,a,style.frames);
        }

        void Side(int level,int sign)
        {
            float y=p.Base(level), offset=sign>0?p.Inset(level):0;
            float Outside(float z)=>sign*p.Half(z)-offset;
            void Piece(float a,float b,float low,float high,bool hidden=false)
            {
                float shift=sign<0?0:-p.WallOffset;
                float l=Outside(a)+shift,l2=Outside(b)+shift;
                Slab(l,l+p.WallOffset,l2,l2+p.WallOffset,a,b,y+low,y+high,style.plaster,true,hidden?sign:0,true);
            }
            var spans=Array.FindAll(contacts,c=>c.level==level && c.sign==sign);
            bool blocked=Array.Exists(spans,c=>c.Covers(-.84f,.84f));
            bool locked=sign<0?p.fixedLeft:p.fixedRight;
            var policy=sign<0?p.left:p.right;
            bool window=!blocked && (locked || policy==WindowPolicy.Auto);
            var cuts=new SortedSet<float>{front+.2f,back-.2f};
            if(window) { cuts.Add(-.75f); cuts.Add(.75f); windows++; }
            foreach(var contact in spans)
            {
                cuts.Add(Mathf.Clamp(contact.from,front+.2f,back-.2f));
                cuts.Add(Mathf.Clamp(contact.to,front+.2f,back-.2f));
            }
            float start=front+.2f;
            foreach (float end in cuts)
            {
                if (window && start==-.75f && end==.75f)
                {
                    Piece(start,end,0,.85f); Piece(start,end,2.25f,p.Storey(level));
                    float x1=Outside(start)-sign*.1f,x2=Outside(end)-sign*.1f;
                    Vector3 a=new(x1,y+.85f,start), b=new(x2,y+.85f,end);
                    Quad(a,b,b+Y*1.4f,a+Y*1.4f,style.frames,true,false);
                    Quad(b,a,a+Y*1.4f,b+Y*1.4f,style.frames,true,false);
                    foreach (float at in new[]{start,end})
                    {
                        float x=Outside(at)-sign*.1f;
                        Box(x-.1f,x+.1f,y+.8f,y+2.3f,at-.04f,at+.04f,style.frames,false);
                    }
                }
                else Piece(start,end,0,p.Storey(level),Array.Exists(spans,c=>c.Covers(start,end)));
                start=end;
            }
        }

        Color wallTint=Color.white;
        bool noWindows;
        bool BeginWall(WallFace edge)
        {
            wallTint=Color.white;
            noWindows=false;
            foreach(var spec in rules.walls)
                if(spec.edge==edge)
                {
                    wallTint=spec.tint;
                    noWindows=spec.solid;
                    return !spec.off;
                }
            return true;
        }

        void ApplyPlacement(Matrix4x4 matrix,int start,int face,int collider)
        {
            if(matrix.m33==0 || matrix.isIdentity) return;
            for(int i=start;i<vertices.Count;i++) vertices[i]=matrix.MultiplyPoint3x4(vertices[i]);
            if(matrix.determinant>=0) return;
            for(int i=face;i<faces.Count;i+=3) (faces[i+1],faces[i+2])=(faces[i+2],faces[i+1]);
            for(int i=collider;i<solid.Count;i+=3) (solid[i+1],solid[i+2])=(solid[i+2],solid[i+1]);
        }

        public void Build()
        {
            p.Check();
            // Six quads per box. Reserve once for repeated parts and a conservative shell allowance.
            int reserve=24*Math.Min(LayoutTree.Limit,rules.parts.Count)+4096;
            vertices.Capacity=uv.Capacity=tint.Capacity=masks.Capacity=reserve;
            faces.Capacity=reserve*3/2;
            for(int level=0;level<p.Levels;level++)
            {
                wallTint=rules.floorTint;
                if(!rules.floorOff) Deck(level);
                if(BeginWall(WallFace.Front) && !ModifiedWall(level,WallFace.Front)) FrontWall(level);
                if(BeginWall(WallFace.Left) && !ModifiedWall(level,WallFace.Left)) Side(level,-1);
                if(BeginWall(WallFace.Right) && !ModifiedWall(level,WallFace.Right)) Side(level,1);
                wallTint=Color.white;
                if(p.HasWing) Wing(level);
                else if(BeginWall(WallFace.Back) && !ModifiedWall(level,WallFace.Back))
                    Slab(-p.Half(back-.2f),p.Half(back-.2f)-p.Inset(level),-p.Half(back),p.Half(back)-p.Inset(level),
                    back-.2f,back,p.Base(level),p.Base(level+1),style.plaster,true,0,true);
                wallTint=Color.white;
                if(!rules.customBands) Trim(level);
            }
            if(!rules.floorOff && rules.ceiling)
            {
                wallTint=rules.floorTint;
                PlanarDeck(p.Levels-1,p.Height,.2f,false);
            }
            wallTint=rules.roofTint;
            if(!rules.roofOff) Roof();
            wallTint=Color.white;
            Scatter();
            Contours();
            BuildParts(rules.parts);
            if(rules.pathFaces!=null)
                foreach(var face in rules.pathFaces)
                    Quad(face.a,face.b,face.c,face.d,face.color,face.collision);
        }

        public void BuildParts(List<LayoutPart> parts)
        {
            foreach(var part in parts)
            {
                int start=vertices.Count,face=faces.Count,collider=solid.Count;
                var a=part.bounds.min;
                var b=part.bounds.max;
                partBase=a.y;
                partLayers=part.maskSet>0?rules.partMasks[part.maskSet-1].layers:null;
                if(part.sides>=3) Cylinder(part);
                else if(part.yaw==0) Box(a.x,b.x,a.y,b.y,a.z,b.z,part.color,part.collision);
                else
                {
                    var q=Quaternion.Euler(0,part.yaw,0);
                    var x=q*X*part.bounds.extents.x;
                    var z=q*Z*part.bounds.extents.z;
                    var o=part.bounds.center-Y*part.bounds.extents.y;
                    var h=Y*part.bounds.size.y;
                    Prism(o-x-z,o+x-z,o+x+z,o-x+z,o-x-z+h,o+x-z+h,o+x+z+h,o-x+z+h,part.color,part.collision);
                }
                ApplyPlacement(part.placement,start,face,collider);
                partLayers=null;
            }
        }
    }
}
