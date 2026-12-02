using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Makes a mushroom (or any soft prop) feel alive: it breathes slowly while idle, and when
    /// poked (a slam nearby, someone landing on it) it squashes down and wobbles back with a
    /// springy overshoot. Scales around its own pivot, so put the pivot at the base.
    /// Optionally pulses a light and an emissive spot material with the breath.
    /// </summary>
    public sealed class MushroomJiggle : MonoBehaviour
    {
        [Tooltip("Idle breathing: vertical scale change (0.02 = 2%).")]
        public float breathe = 0.025f;
        public float breatheSpeed = 1.3f;
        [Tooltip("How hard a poke of strength 1 squashes it.")]
        public float squash = 0.22f;
        public float stiffness = 170f;
        [Range(0.05f, 1f)] public float damping = 0.22f;
        public Light pulseLight;
        public float lightBase = 0.8f, lightPulse = 0.35f;

        Vector3 baseScale;
        float phase, s, v;

        void Awake()
        {
            baseScale = transform.localScale;
            phase = Random.value * 10f;
        }

        /// <summary>Squash it (1 = a big slam right on top, 0.3 = something nearby).</summary>
        public void Poke(float strength)
        {
            v -= squash * 14f * Mathf.Clamp(strength, 0f, 2f);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            // damped spring back to rest
            float c = 2f * damping * Mathf.Sqrt(stiffness);
            v += (-stiffness * s - c * v) * dt;
            s = Mathf.Clamp(s + v * dt, -0.6f, 0.6f);

            float breath = Mathf.Sin(Time.time * breatheSpeed + phase) * breathe;
            float y = 1f + s + breath;
            float xz = 1f - (s + breath) * 0.55f;   // keep the volume: flatter = wider
            transform.localScale = new Vector3(baseScale.x * xz, baseScale.y * y, baseScale.z * xz);

            if (pulseLight)
                pulseLight.intensity = lightBase + lightPulse * (0.5f + 0.5f * Mathf.Sin(Time.time * breatheSpeed * 1.6f + phase)) + Mathf.Abs(s) * 2f;
        }
    }
}
