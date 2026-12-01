using System.Collections;
using UnityEngine;

namespace SkyIsle
{
    /// <summary>Shows its segments one after another when the object turns on (the light bridge forming).</summary>
    public class SegmentReveal : MonoBehaviour
    {
        public GameObject[] segments;
        public float interval = 0.12f;

        void OnEnable()
        {
            foreach (var s in segments) if (s) s.SetActive(false);
            StartCoroutine(Reveal());
        }

        IEnumerator Reveal()
        {
            foreach (var s in segments)
            {
                if (s) s.SetActive(true);
                yield return new WaitForSeconds(interval);
            }
        }
    }
}
