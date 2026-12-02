using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Slow, occasional light "events" that colour a whole map without pulling the eye:
    /// a passing cloud that softly dims the forest sun, or a desert sand gust that turns the light
    /// dusty amber, thickens the haze and stirs up more blowing sand, then clears again.
    /// Built by CozyLook (editor); purely visual. Values are restored when disabled.
    /// </summary>
    public sealed class WeatherLight : MonoBehaviour
    {
        public Light sun;
        public CozyGrade grade;
        [Tooltip("Optional particles whose emission rises during an event (e.g. blowing sand).")]
        public ParticleSystem stirred;
        public float stirredBoost = 1.5f;

        [Header("Timing (seconds)")]
        public Vector2 interval = new Vector2(10f, 16f);
        public float rise = 2.5f, hold = 2.5f, fall = 4f;

        [Header("At the peak of an event")]
        public Color sunColor = new Color(1f, 0.72f, 0.45f);
        [Range(0f, 1f)] public float sunColorAmount = 0.6f;
        public float sunIntensity = 0.85f;           // multiplier
        public Color whiteBalance = new Color(1.12f, 0.98f, 0.84f);
        public float saturation = 0.92f;             // multiplier
        public Color fogColor = new Color(0.9f, 0.73f, 0.53f);
        [Range(0f, 1f)] public float fogAmount = 0.35f;
        public float fogPull = 6f;                   // metres the haze moves closer

        Color baseSun, baseBalance, baseFog;
        float baseIntensity, baseSaturation, baseFogStart, baseFogEnd, baseRate = 1f;
        float eventAt = -100f, nextEvent;
        bool cached;

        void OnEnable()
        {
            if (sun) { baseSun = sun.color; baseIntensity = sun.intensity; }
            if (grade) { baseBalance = grade.whiteBalance; baseSaturation = grade.saturation; }
            baseFog = RenderSettings.fogColor;
            baseFogStart = RenderSettings.fogStartDistance;
            baseFogEnd = RenderSettings.fogEndDistance;
            if (stirred) baseRate = stirred.emission.rateOverTimeMultiplier;
            cached = true;
            nextEvent = Time.time + Random.Range(3f, interval.x);
        }

        void OnDisable()
        {
            if (cached) Apply(0f);
        }

        void Update()
        {
            float now = Time.time;
            if (now >= nextEvent)
            {
                eventAt = now;
                nextEvent = now + rise + hold + fall + Random.Range(interval.x, interval.y);
            }
            Apply(Envelope(now - eventAt));
        }

        float Envelope(float t)
        {
            if (t < 0f) return 0f;
            if (t < rise) return Mathf.SmoothStep(0f, 1f, t / rise);
            t -= rise;
            if (t < hold) return 1f;
            t -= hold;
            if (t < fall) return Mathf.SmoothStep(1f, 0f, t / fall);
            return 0f;
        }

        void Apply(float k)
        {
            if (sun)
            {
                sun.color = Color.Lerp(baseSun, sunColor, sunColorAmount * k);
                sun.intensity = baseIntensity * Mathf.Lerp(1f, sunIntensity, k);
            }
            if (grade)
            {
                grade.whiteBalance = Color.Lerp(baseBalance, whiteBalance, k);
                grade.saturation = baseSaturation * Mathf.Lerp(1f, saturation, k);
            }
            RenderSettings.fogColor = Color.Lerp(baseFog, fogColor, fogAmount * k);
            RenderSettings.fogStartDistance = baseFogStart - fogPull * k;
            RenderSettings.fogEndDistance = baseFogEnd - fogPull * 1.5f * k;
            if (stirred)
            {
                var emission = stirred.emission;
                emission.rateOverTimeMultiplier = baseRate * (1f + stirredBoost * k);
            }
        }
    }
}
