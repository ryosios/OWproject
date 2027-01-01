using UnityEngine;
namespace UnityCity
{
    [AddComponentMenu("Unity City/Floor Generator")]
    public class FloorGenerator : BlockGenerator
    {
        public bool planarFloors,ceiling;
        public override void Generate(ShellSettings output,Bounds bounds,Color tint,int maskSet,float yaw)
        {
            output.floorOff=!isActiveAndEnabled || !GetComponent<BlockTransform>().enabled;
            output.floorTint=tint;
            output.planarFloors=planarFloors;
            output.ceiling=ceiling;
        }
    }
}
