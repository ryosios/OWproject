using UnityEngine;

namespace UnityCity
{
    public class InteriorRoom : MonoBehaviour
    {
        public string buildingId;
        public FurnitureCatalog catalog;
        public InteriorLayout layout;
        public Transform door;
        public Vector3 clearSize = new Vector3(8, 3, 6);
    }
}
