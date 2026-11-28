using UnityEngine;

namespace SkyIsle
{
    /// <summary>Gentle idle bobbing for decorative floating islets, orbs and crystals.</summary>
    public class FloatBob : MonoBehaviour
    {
        public float amplitude = 0.25f;
        public float speed = 0.6f;
        public float yawSpeed = 0f;

        Vector3 basePos;
        float phase;

        void Start()
        {
            basePos = transform.localPosition;
            Vector3 p = transform.position;
            phase = (p.x * 0.37f + p.z * 0.61f) % 6.283f;
        }

        void Update()
        {
            float t = Time.time * speed + phase;
            transform.localPosition = basePos + Vector3.up * (Mathf.Sin(t) * amplitude);
            if (yawSpeed != 0f) transform.Rotate(0f, yawSpeed * Time.deltaTime, 0f, Space.Self);
        }
    }
}
