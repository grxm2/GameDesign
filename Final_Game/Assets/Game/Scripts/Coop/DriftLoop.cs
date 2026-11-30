using UnityEngine;

namespace SkyIsle
{
    /// <summary>Slides a part along a local direction and wraps around: wind streaks blowing across the causeway.</summary>
    public class DriftLoop : MonoBehaviour
    {
        public Vector3 direction = Vector3.right;
        public float speed = 2.5f;
        public float distance = 3f;
        public float phase;
        Vector3 start;

        void Awake() => start = transform.localPosition;

        void Update()
        {
            float t = Mathf.Repeat(Time.time * speed + phase, distance) - distance * 0.5f;
            transform.localPosition = start + direction.normalized * t;
        }
    }
}
