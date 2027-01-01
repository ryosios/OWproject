using System;
using UnityEngine;

namespace UnityCity
{
    [Serializable] public struct BlockRect
    {
        public Vector3 anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta;

        public Bounds Resolve(Bounds slot)
        {
            var span = anchorMax - anchorMin;
            var size = Vector3.Scale(slot.size, span) + sizeDelta;
            BlockLayout.Validate(size);
            var position = slot.min + Vector3.Scale(slot.size, anchorMin + Vector3.Scale(span, pivot))
                           + anchoredPosition;
            return new Bounds(position - Vector3.Scale(size, pivot) + size * .5f, size);
        }
    }

    public static class BlockLayout
    {
        public static void Validate(Vector3 size)
        {
            for (int i = 0; i < 3; i++)
                if (!(size[i] > 0) || float.IsInfinity(size[i]))
                    throw new ArgumentException("Dimensions must be finite and positive.");
        }

        public static Bounds Vertical(Bounds parent,int index,int count,float gap=0)
        {
            var rotated=new Bounds(new Vector3(parent.center.y,parent.center.x,parent.center.z),
                new Vector3(parent.size.y,parent.size.x,parent.size.z));
            var slot=Horizontal(rotated,index,count,0,gap);
            return new Bounds(new Vector3(slot.center.y,slot.center.x,slot.center.z),
                new Vector3(slot.size.y,slot.size.x,slot.size.z));
        }

        public static int RepeatCount(float span,float pitch)
        {
            if(!(pitch>=.1f && span>0)) throw new ArgumentException("配置幅と反復間隔を確認してください");
            return Mathf.Max(1,Mathf.FloorToInt(span/pitch));
        }

        public static System.Collections.Generic.IEnumerable<float> Path(float length,float pitch)
        {
            if(!(pitch>=.1f && length>0)) throw new ArgumentException("経路と間隔を確認してください");
            for(float s=pitch/2;s<length;s+=pitch) yield return s;
        }

        public static Bounds Horizontal(Bounds parent, int index, int count, float padding, float spacing)
        {
            if (count < 1 || index < 0 || index >= count)
                throw new ArgumentOutOfRangeException(nameof(index));
            var size = parent.size;
            size.x = (size.x - 2 * padding - (count - 1) * spacing) / count;
            Validate(size);
            var center = parent.center;
            center.x = parent.min.x + padding + index * (size.x + spacing) + size.x / 2;
            return new Bounds(center, size);
        }

        // Clockwise edges. Local +Z faces outward. Side walls fit between front and rear.
        public static Bounds Edge(Vector3 size, int index, float thickness)
        {
            Validate(size);
            if (index < 0 || index > 3) throw new ArgumentOutOfRangeException(nameof(index));
            bool side = index % 2 != 0;
            var wall = new Vector3(side ? size.z - 2 * thickness : size.x, size.y, thickness);
            Validate(wall);
            var center = Vector3.up * (size.y / 2) + Rotation(index) * Vector3.forward *
                         (((side ? size.x : size.z) - thickness) / 2);
            return new Bounds(center, wall);
        }

        public static Quaternion Rotation(int index) => Quaternion.Euler(0, index * 90, 0);

        public static Bounds[] Plan(Vector3 size)
        {
            var parts = new Bounds[7];
            for (int i = 0; i < 4; i++) parts[i] = Edge(size, i, .2f);
            var stretch = new BlockRect {
                anchorMax = Vector3.one, pivot = Vector3.one * .5f,
                sizeDelta = new Vector3(-.2f, 0, 0)
            };
            var face = new Bounds(parts[0].center + Vector3.forward * .175f,
                                  new Vector3(size.x, size.y * .6f, .15f));
            for (int i = 0; i < 3; i++)
                parts[4 + i] = stretch.Resolve(Horizontal(face, i, 3, .5f, 1));
            return parts;
        }
    }
}
