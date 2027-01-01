using UnityEngine;
namespace UnityCity
{
    public class SurfaceGenerator : BlockGenerator
    {
        public static float Depth(Component node)=>node.TryGetComponent<ExtrudeModifier>(out var extrude) && extrude.enabled?extrude.distance:0;
        public static PlanarShape Resolve(BlockTransform node,Vector3 size,float scale=1,float offset=0)
        {
            var range=new LayoutRange(new Bounds(Vector3.zero,size),Color.white);
            return ResolveContour(node,range,range.Contour(node,scale),scale,offset);
        }

        internal static PlanarShape ResolveContour(BlockTransform node,LayoutRange range,Vector2[] points,float scale,float offset)
        {
            var shape=new PlanarShape{points=ContourGeometry.Offset(points,offset)};
            var local=new LayoutRange(new Bounds(Vector3.zero,range.bounds.size),range.tint);
            foreach(Transform child in node.transform)
            {
                if(!child.TryGetComponent<BooleanModifier>(out var op) || !op.surfaceOperand || !op.enabled || !child.gameObject.activeSelf) continue;
                var b=child.GetComponent<BlockTransform>();
                if(!b.enabled) continue;
                var rect=local.Child(b).bounds;
                shape.cuts.Add(new ShapeCut{operation=op.operation,points=System.Array.ConvertAll(b.Path(rect.size,scale),p=>p+(Vector2)rect.center)});
            }
            return shape;
        }
        public override void Generate(ShellSettings output,Bounds bounds,Color color,int maskSet,float yaw)
            =>ContourGeometry.Emit(this,output,bounds,color,yaw,0,0);
    }
}
