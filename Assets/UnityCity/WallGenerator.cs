using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityCity
{
    [Serializable] public struct WallSpec
    {
        public WallFace edge;
        public Color tint;
        public bool off,solid;
    }

    [AddComponentMenu("Unity City/Wall Generator")]
    public class WallGenerator : BlockGenerator
    {
        [HideInInspector] public WallFace edge;
        [HideInInspector] public string edgeId;
        public bool suppressAutomaticWindows;
        public override void Generate(ShellSettings output,Bounds bounds,Color color,int maskSet,float yaw)
        {
            output.walls.Add(new WallSpec{edge=edge,tint=color,solid=suppressAutomaticWindows,
                off=!isActiveAndEnabled || !GetComponent<BlockTransform>().enabled});
        }
    }

    // Bottom centre of the outer face. +X follows the contour and +Z points indoors.
    public struct WallFrame
    {
        public WallFace edge;
        public Vector3 origin,axis;
        public float length,height;
        public bool Side=>edge==WallFace.Left || edge==WallFace.Right || edge==WallFace.Return;
        public float Yaw=>Mathf.Atan2(-axis.z,axis.x)*Mathf.Rad2Deg;
        public Vector3 Inward=>Vector3.Cross(axis,Vector3.up);
        public Bounds Slot=>new Bounds(new Vector3(0,height/2,.1f),new Vector3(length,height,.2f));
        public Vector3 Map(Vector3 v)=>origin+axis*v.x+Vector3.up*v.y+Inward*v.z;
        public float U(float x)=>Side?origin.z+axis.z*x:origin.x+axis.x*x;
        public float Scale=>Mathf.Abs(Side?axis.z:axis.x);
        public float Local(float u)=>(u-(Side?origin.z:origin.x))/(Side?axis.z:axis.x);

        public static IEnumerable<WallFrame> All(BlockDesign p)
        {
            return EdgeLayoutGroup.Walls(p);
        }
    }
}
