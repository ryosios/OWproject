using UnityEngine;
namespace UnityCity
{
    public enum WallFace { Front,Right,Back,Left,Nearest,Parent,Return,Tip }
    public enum OpeningKind { Through,Recess,Decoration }

    // Stable local wall address, independent of transient mesh objects.
    public class WallTarget : MonoBehaviour
    {
        public WallFace face;
        [Range(0,11)] public int floor;
    }
}
