using UnityEngine;
namespace UnityCity
{
    public class ProfileGenerator : BlockGenerator
    {
        [Min(.001f)] public float width=.08f,depth=.055f;
        public float[] floorOffsets={-.2f,-.05f};
        public override void Generate(ShellSettings output,Bounds bounds,Color color,int maskSet,float yaw)
            =>ContourGeometry.Emit(this,output,bounds,color,yaw,width,depth);
    }
}
