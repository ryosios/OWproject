using UnityEngine;

namespace UnityCity
{
    public enum WindowPolicy { Auto, ManualOnly, NoWindows }
    public enum RoofShape { Flat, Gable, Hip, Mansard }
    [System.Serializable]
    public struct FacadeStyle
    {
        public int version;
        public Color plaster, stone, roof, frames;
        [Range(0,1)] public float dirt;
        public bool arches;
        public RoofShape roofShape;
        [Range(0,15)] public int trimEdges;
        [Range(0,40)] public int plants;

        public static FacadeStyle Default => new FacadeStyle {
            version=1, plaster=new Color(.93f,.77f,.51f),stone=new Color(.94f,.89f,.76f),
            roof=new Color(.57f,.18f,.09f),frames=new Color(.08f,.27f,.27f),
            dirt=.7f,arches=true,roofShape=RoofShape.Gable,trimEdges=15,plants=18
        };
    }

    [CreateAssetMenu(menuName="UnityCity/Facade Template")]
    public class FacadeTemplate : ScriptableObject
    {
        public FacadeStyle style=FacadeStyle.Default;
    }
}
