using UnityEngine;

namespace SkyIsle
{
    public class WaygatePad : MonoBehaviour
    {
        public int station;
        void OnTriggerEnter(Collider other)
        {
            if (station >= 0 || !other.CompareTag("Player")) return;
            GetComponentInParent<WaygateChapter>().Arrive();
        }
    }
}
