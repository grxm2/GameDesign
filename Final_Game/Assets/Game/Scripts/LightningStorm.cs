using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Distant thunderstorm for the Crystal Sanctuary: every few seconds a jagged bolt flickers in the
    /// sky behind the isles while a soft cool light and the ambient colours flash over the scene.
    /// Built by CozyLook (editor); purely visual, nothing here touches gameplay. Each strike asks the
    /// AmbiencePlayer for thunder, which rolls in after a short distance delay.
    /// </summary>
    public sealed class LightningStorm : MonoBehaviour
    {
        public Light flash;
        public LineRenderer bolt, glow;
        public Camera view;
        [Tooltip("Fallback distance in front of the camera where bolts are drawn.")]
        public float depth = 80f;
        [Tooltip("World height of the bolt's lower end: above the sea of clouds, below the island tops, so " +
                 "clouds never hide the bolt and the islands in front of it still do.")]
        public float cloudCeiling = -5f;
        public Vector2 interval = new Vector2(5f, 11f);
        public float flashIntensity = 0.3f;
        [Range(0f, 1f)] public float ambientFlash = 0.12f;
        public Color flashColor = new Color(0.9f, 0.9f, 1f);
        public Color glowColor = new Color(0.78f, 0.72f, 1f, 0.45f);

        [Header("Colour grade during a flash")]
        public CozyGrade grade;
        public float bloomFlash = 0.45f;
        public Color flashBalance = new Color(0.92f, 0.95f, 1.16f);
        [Tooltip("Faint sheet-lightning glows deep in the clouds between strikes (no bolt).")]
        public Vector2 flickerInterval = new Vector2(2.5f, 6f);
        [Range(0f, 1f)] public float flickerStrength = 0.3f;

        float nextStrike, strikeAt = -10f, nextFlicker, flickerAt = -10f;
        float baseBloom; Color baseBalance;
        bool doubleStrike;
        Color ambSky, ambEquator, ambGround;
        bool cached;
        const int Segments = 14;
        static readonly Vector3[] points = new Vector3[Segments];

        void OnEnable()
        {
            ambSky = RenderSettings.ambientSkyColor;
            ambEquator = RenderSettings.ambientEquatorColor;
            ambGround = RenderSettings.ambientGroundColor;
            if (grade) { baseBloom = grade.bloomIntensity; baseBalance = grade.whiteBalance; }
            cached = true;
            nextStrike = Time.time + Random.Range(1.5f, 3.5f);
            nextFlicker = Time.time + Random.Range(flickerInterval.x, flickerInterval.y);
            Show(0f, 0f);
        }

        void OnDisable()
        {
            if (!cached) return;
            RenderSettings.ambientSkyColor = ambSky;
            RenderSettings.ambientEquatorColor = ambEquator;
            RenderSettings.ambientGroundColor = ambGround;
            if (grade) { grade.bloomIntensity = baseBloom; grade.whiteBalance = baseBalance; }
            if (flash) flash.intensity = 0f;
            if (bolt) bolt.enabled = false;
            if (glow) glow.enabled = false;
        }

        void Update()
        {
            float now = Time.time;
            if (now >= nextStrike)
            {
                strikeAt = now;
                doubleStrike = Random.value < 0.55f;
                nextStrike = now + Random.Range(interval.x, interval.y);
                ShapeBolt();
                AmbiencePlayer.Thunder(doubleStrike ? 1f : 0.7f);
            }
            if (now >= nextFlicker)
            {
                flickerAt = now;
                if (Random.value < 0.3f) AmbiencePlayer.Thunder(0.3f); // sheet lightning: a faint far rumble
                nextFlicker = now + Random.Range(flickerInterval.x, flickerInterval.y);
            }
            float ft = now - flickerAt;
            float flicker = ft < 0f || ft > 0.45f ? 0f : flickerStrength * Mathf.Sin(ft / 0.45f * Mathf.PI) * (ft < 0.12f ? 1f : 0.7f);
            Show(Envelope(now - strikeAt), flicker);
        }

        /// <summary>Fires a bolt right now (also used by the editor's capture menu).</summary>
        [ContextMenu("Strike now")]
        public void Strike()
        {
            strikeAt = Time.time;
            doubleStrike = true;
            nextStrike = Time.time + Random.Range(interval.x, interval.y);
            ShapeBolt();
            Show(1f, 0f);
            if (Application.isPlaying) AmbiencePlayer.Thunder(1f);
        }

        void Show(float k, float sheet)
        {
            bool on = k > 0.05f;
            float light = Mathf.Max(k, sheet);
            if (grade)
            {
                grade.bloomIntensity = baseBloom + bloomFlash * light;
                grade.whiteBalance = Color.Lerp(baseBalance, flashBalance, light * 0.8f);
            }
            if (flash) flash.intensity = flashIntensity * light;
            if (bolt)
            {
                bolt.enabled = on;
                var c = flashColor; c.a = Mathf.Clamp01(k * 1.5f);
                bolt.startColor = c;
                bolt.endColor = new Color(c.r, c.g, c.b, c.a * 0.7f);
            }
            if (glow)
            {
                glow.enabled = on;
                var g = glowColor; g.a *= Mathf.Clamp01(k * 1.3f);
                glow.startColor = g;
                glow.endColor = new Color(g.r, g.g, g.b, 0f);
            }
            float a = ambientFlash * light;
            RenderSettings.ambientSkyColor = Color.Lerp(ambSky, flashColor, a);
            RenderSettings.ambientEquatorColor = Color.Lerp(ambEquator, flashColor, a * 0.8f);
            RenderSettings.ambientGroundColor = Color.Lerp(ambGround, flashColor, a * 0.5f);
        }

        /// <summary>Bright flicker: a quick first flash, a dip, then (sometimes) a second flash that fades.</summary>
        float Envelope(float t)
        {
            if (t < 0f || t > 0.8f) return 0f;
            if (t < 0.08f) return 1f - t / 0.08f * 0.5f;
            if (t < 0.13f) return 0.12f;
            if (doubleStrike) return Mathf.Max(0f, 1f - (t - 0.13f) / 0.6f);
            return Mathf.Max(0f, 0.35f - (t - 0.13f) / 0.5f);
        }

        void ShapeBolt()
        {
            if (!view) view = Camera.main;
            if (!view || !bolt) return;
            // Pick a spot in the upper sky on screen, then draw it far behind the isles.
            float x0 = Random.Range(0.1f, 0.9f);
            float y1 = Random.Range(0.3f, 0.5f);
            float x1 = x0 + Random.Range(-0.08f, 0.08f);
            // Depth at which the bottom of the bolt sits on the cloud ceiling.
            float d = depth;
            Ray ray = view.ViewportPointToRay(new Vector3(x1, y1, 0f));
            if (ray.direction.y < -0.01f)
            {
                float t = (cloudCeiling - ray.origin.y) / ray.direction.y;
                if (t > 0f) d = Mathf.Min(t + view.nearClipPlane, view.farClipPlane - 1f);
            }
            Vector3 top = view.ViewportToWorldPoint(new Vector3(x0, 1.05f, d));
            Vector3 bottom = view.ViewportToWorldPoint(new Vector3(x1, y1, d));
            Vector3 side = view.transform.right;
            float step = Vector3.Distance(top, bottom) / Segments;
            float drift = 0f;
            for (int i = 0; i < Segments; i++)
            {
                float t = i / (float)(Segments - 1);
                if (i > 0 && i < Segments - 1)
                {
                    // alternate the kink direction so the bolt zig-zags instead of drifting off
                    float kink = Random.Range(0.6f, 1.6f) * step * (i % 2 == 0 ? 1f : -1f);
                    drift = Mathf.Clamp(drift + kink + Random.Range(-0.4f, 0.4f) * step, -step * 4f, step * 4f);
                }
                points[i] = Vector3.Lerp(top, bottom, t) + side * (i == Segments - 1 ? drift * 0.6f : drift);
            }
            bolt.positionCount = Segments;
            bolt.SetPositions(points);
            if (glow)
            {
                glow.positionCount = Segments;
                glow.SetPositions(points);
            }
        }
    }
}
