using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityCity.Roads
{
    public enum Profile { Flat, Standard, DecorationOnly }
    public enum Elevation { Ground, Elevated }
    public enum Decision { Pending, Connect, Overpass, Ignore }

    [Serializable] public class RoadStyle
    {
        public Profile profile;
        public float width=5,left=1.5f,right=1.5f,curb=.1f,spacing=9;
        public float Rise => profile==Profile.Standard?curb:0;
    }

    [Serializable] public class Route
    {
        public string id=Guid.NewGuid().ToString("N"),name="Road";
        public RoadStyle style=new();
        public Elevation elevation;
        public bool smooth;
        public float offset;
        public List<Vector3> knots=new();
        public void Reverse()
        {
            knots.Reverse();
            (style.left,style.right)=(style.right,style.left);
        }
    }

    [Serializable] public class Crossing
    {
        public string id=Guid.NewGuid().ToString("N");
        public string branches;
        public Vector3 center;
        public Decision decision;
        public float rounding=1;
    }

    [Serializable] public class Footbridge
    {
        public string route;
        public float distance=20, height=3, run=5.4f;
        public bool left=true,right=true;
    }

    [Serializable] public class RoadPlan
    {
        public List<Route> roads=new();
        public List<Crossing> choices=new();
        public List<Footbridge> bridges=new();
        public RoadPlan Copy()=>JsonUtility.FromJson<RoadPlan>(JsonUtility.ToJson(this));
    }

    public class RoadNetwork : MonoBehaviour
    {
        public Collider support;
        public Material material;
        public RoadPlan plan=new();
        public Transform generated;
    }
}
