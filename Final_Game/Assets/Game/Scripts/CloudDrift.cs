using UnityEngine;

namespace SkyIsle
{
    /// <summary>Slowly drifts and bobs every child cloud, wrapping them across the layer's width.</summary>
    public class CloudDrift : MonoBehaviour
    {
        public Vector3 wind = new Vector3(0.25f, 0f, 0.04f);
        public float minX = -40f, maxX = 40f;
        public float bob = 0.18f;

        Transform[] clouds;
        Vector3[] basePos;
        float[] speed, seed;

        void Start()
        {
            int n = transform.childCount;
            clouds = new Transform[n];
            basePos = new Vector3[n];
            speed = new float[n];
            seed = new float[n];
            for (int i = 0; i < n; i++)
            {
                clouds[i] = transform.GetChild(i);
                basePos[i] = clouds[i].localPosition;
                speed[i] = 0.7f + 0.6f * Mathf.Repeat(i * 0.618f, 1f);
                seed[i] = i * 1.73f;
            }
        }

        void Update()
        {
            if (clouds == null) return;
            float t = Time.time;
            float width = maxX - minX;
            for (int i = 0; i < clouds.Length; i++)
            {
                if (!clouds[i]) continue;
                Vector3 p = basePos[i] + wind * (t * speed[i]);
                p.x = minX + Mathf.Repeat(p.x - minX, width);
                p.y += Mathf.Sin(t * 0.35f + seed[i]) * bob;
                clouds[i].localPosition = p;
            }
        }
    }
}
