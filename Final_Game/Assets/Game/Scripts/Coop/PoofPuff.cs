using UnityEngine;

namespace SkyIsle
{
    /// <summary>One cloud puff of an ability change: drifts out and shrinks away.</summary>
    public class PoofPuff : MonoBehaviour
    {
        public Vector3 velocity;
        float age;
        Vector3 start;

        void Start() => start = transform.localScale;

        void Update()
        {
            age += Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            velocity *= Mathf.Exp(-5f * Time.deltaTime);
            float k = 1f - age / 0.45f;
            if (k <= 0f) { Destroy(gameObject); return; }
            transform.localScale = start * (0.4f + 0.6f * Mathf.Sin(k * Mathf.PI * 0.5f));
        }
    }
}
