using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Makes a rope bridge feel alive once it exists: lanterns on the posts swing and flicker, a
    /// string of bunting flutters along each rope, and the planks dip and bounce under the players'
    /// feet (visual only; the walkable deck collider never moves). Lanterns and flags pop in one by
    /// one after <see cref="appearDelay"/> so they arrive with the growing bridge.
    /// </summary>
    public class BridgeLife : MonoBehaviour
    {
        public Transform[] planks;
        public Transform[] lanterns;      // pivot at the hook
        public Light[] lanternLights;
        public Transform[] flags;         // pivot on the rope
        public float appearDelay = 3.2f;
        public float popTime = 0.9f;

        [Header("Feel")]
        public float dipDepth = 0.09f;
        public float dipRadius = 1.1f;
        public float windSwing = 7f;

        readonly List<Rigidbody> players = new List<Rigidbody>();
        Vector3[] plankBase, lanternScale, flagScale;
        Quaternion[] lanternRot, flagRot;
        float[] plankY, plankV, lightBase;
        float alive = -1f;
        float lastSearch = -10f;

        void Awake()
        {
            plankBase = new Vector3[planks.Length];
            plankY = new float[planks.Length];
            plankV = new float[planks.Length];
            for (int i = 0; i < planks.Length; i++) if (planks[i]) plankBase[i] = planks[i].localPosition;
            lanternScale = Cache(lanterns, out lanternRot);
            flagScale = Cache(flags, out flagRot);
            lightBase = new float[lanternLights.Length];
            for (int i = 0; i < lanternLights.Length; i++) if (lanternLights[i]) lightBase[i] = lanternLights[i].intensity;
            Pop(0f);
        }

        static Vector3[] Cache(Transform[] ts, out Quaternion[] rots)
        {
            var s = new Vector3[ts.Length];
            rots = new Quaternion[ts.Length];
            for (int i = 0; i < ts.Length; i++) if (ts[i]) { s[i] = ts[i].localScale; rots[i] = ts[i].localRotation; }
            return s;
        }

        void OnEnable() { alive = 0f; }

        void Update()
        {
            float dt = Time.deltaTime, t = Time.time;
            alive += dt;
            Pop(Mathf.Clamp01((alive - appearDelay) / popTime));
            if (Time.time - lastSearch > 2f) FindPlayers();

            // planks: a soft spring pulled down under anyone standing on them, plus a lazy idle sway
            for (int i = 0; i < planks.Length; i++)
            {
                var p = planks[i];
                if (!p) continue;
                Vector3 w = p.parent ? p.parent.TransformPoint(plankBase[i]) : plankBase[i];
                float target = Mathf.Sin(t * 1.3f + i * 0.45f) * 0.012f;
                foreach (var rb in players)
                {
                    if (!rb) continue;
                    Vector3 d = rb.position - w;
                    if (d.y < -0.6f || d.y > 2.2f) continue;
                    float h = new Vector2(d.x, d.z).magnitude;
                    target -= dipDepth * Mathf.Exp(-(h * h) / (dipRadius * dipRadius * 0.5f));
                }
                plankV[i] += (target - plankY[i]) * 120f * dt;
                plankV[i] *= Mathf.Exp(-9f * dt);
                plankY[i] += plankV[i] * dt;
                p.localPosition = plankBase[i] + Vector3.up * plankY[i];
            }

            // lanterns swing on their hooks and flicker
            for (int i = 0; i < lanterns.Length; i++)
            {
                if (!lanterns[i]) continue;
                float a = Mathf.Sin(t * 1.7f + i * 1.9f) * windSwing + Mathf.Sin(t * 3.1f + i) * 2f;
                float b = Mathf.Sin(t * 1.2f + i * 0.7f) * windSwing * 0.5f;
                lanterns[i].localRotation = lanternRot[i] * Quaternion.Euler(b, 0f, a);
            }
            for (int i = 0; i < lanternLights.Length; i++)
            {
                if (!lanternLights[i]) continue;
                float f = 0.85f + 0.1f * Mathf.Sin(t * 9f + i * 3f) + 0.05f * Mathf.Sin(t * 23f + i);
                lanternLights[i].intensity = lightBase[i] * f;
            }

            // bunting flutters in a travelling gust
            for (int i = 0; i < flags.Length; i++)
            {
                if (!flags[i]) continue;
                float gust = 0.6f + 0.4f * Mathf.Sin(t * 0.7f);
                float a = Mathf.Sin(t * 5.5f - i * 0.6f) * 18f * gust + 10f * gust;
                float twist = Mathf.Sin(t * 3.7f + i * 1.3f) * 9f;
                flags[i].localRotation = flagRot[i] * Quaternion.Euler(0f, twist, a);
            }
        }

        void Pop(float k)
        {
            Grow(lanterns, lanternScale, k, 0f);
            Grow(flags, flagScale, k, 0.25f);
            for (int i = 0; i < lanternLights.Length; i++)
                if (lanternLights[i]) lanternLights[i].enabled = k > 0.3f;
        }

        // pops in one after another along the array, with a little overshoot; never exactly zero
        static void Grow(Transform[] ts, Vector3[] baseScale, float k, float lag)
        {
            for (int i = 0; i < ts.Length; i++)
            {
                if (!ts[i]) continue;
                float start = (ts.Length > 1 ? i / (float)(ts.Length - 1) : 0f) * (0.6f - lag * 0.5f) + lag;
                float u = Mathf.Clamp01((k - start) / 0.35f);
                float c = 2.2f, x = u - 1f;
                float s = u <= 0f ? 0f : 1f + (c + 1f) * x * x * x + c * x * x;
                ts[i].localScale = baseScale[i] * Mathf.Max(0.02f, s);
            }
        }

        void FindPlayers()
        {
            lastSearch = Time.time;
            players.Clear();
            foreach (var a in FindObjectsByType<PlayerAbility>(FindObjectsSortMode.None))
            {
                var rb = a.GetComponent<Rigidbody>();
                if (rb) players.Add(rb);
            }
        }
    }
}
