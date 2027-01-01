using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityCity
{
    [Serializable]
    public struct HousePlan
    {
        public Vector2 plot;
        public Vector3 size;
        public float doorX;
        public const float Wall=.2f, Frame=.08f, DoorWidth=1, DoorHeight=2.2f;
        public static HousePlan Default => new HousePlan {plot=new Vector2(12,10),size=new Vector3(10,3,7)};
        public bool plainFront;
        public float WindowX => Mathf.Max(1.7f,size.x/2-2);
        public float Front => -size.z/2;
        public Vector3 Clear => size-new Vector3(.4f,0,.4f);
        public Bounds KeepOut => new Bounds(new Vector3(doorX,1.1f,Front+Wall+.6f),new Vector3(1.2f,2.2f,1.2f));

        public void Check()
        {
            BlockLayout.Validate(size);
            BlockLayout.Validate(new Vector3(plot.x,1,plot.y));
            if (size.x>plot.x || size.z+.4f>plot.y) throw new ArgumentException("建物または付柱が敷地を越えます");
            if (size.y<2.5f || size.z<2) throw new ArgumentException("必要な階高・奥行きが不足しています");
            if (!(Mathf.Abs(doorX)+.8f < size.x/2)) throw new ArgumentException("玄関が壁の範囲外です");
            if (!plainFront && (WindowX-Mathf.Abs(doorX)<1.65f || WindowX+.83f>=size.x/2))
                throw new ArgumentException("玄関または付柱が窓枠と重なります");
        }

        public bool Blocks(InteriorRules.Box box)
        {
            var limit = new InteriorRules.Box { bottom=KeepOut.center-Vector3.up*1.1f,
                size=KeepOut.size, rotation=Quaternion.identity };
            return limit.Intersects(box);
        }
    }

    [DisallowMultipleComponent]
    public class PlotHouse : MonoBehaviour
    {
        public string plotId, buildingId;
        public HousePlan plan=HousePlan.Default;
        public Transform generated;
        public Material grid, floor, trim, accent;
    }
}
