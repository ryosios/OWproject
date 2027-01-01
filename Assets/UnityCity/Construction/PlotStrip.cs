using System;
using UnityEngine;

namespace UnityCity
{
    public class PlotStrip : MonoBehaviour
    {
        public PlotHouse palette;
        public float frontage=50, depth=15, minimum=5, maximum=10, alley;
        public int seed=1;
        public Transform generated;

        public float[] Split()
        {
            if (!(minimum>=5 && maximum>=minimum && frontage>=minimum && frontage<=1000 &&
                depth>=4 && depth<=1000 && alley>=0 && alley<=frontage && maximum<=1000))
                throw new ArgumentException("間口は5m以上、奥行きは4m以上にしてください");
            int low=Mathf.CeilToInt((frontage+alley)/(maximum+alley));
            int high=Mathf.FloorToInt((frontage+alley)/(minimum+alley));
            if (high<low) throw new ArgumentException("指定された間口と路地では分割できません");
            var random=new System.Random(seed);
            int count=random.Next(low,high+1);
            var widths=new float[count];
            float left=frontage-alley*(count-1);
            for(int i=0;i<count;i++)
            {
                int rest=count-i-1;
                widths[i]=Mathf.Lerp(Mathf.Max(minimum,left-rest*maximum),
                    Mathf.Min(maximum,left-rest*minimum),(float)random.NextDouble());
                left-=widths[i];
            }
            return widths;
        }
    }
}
