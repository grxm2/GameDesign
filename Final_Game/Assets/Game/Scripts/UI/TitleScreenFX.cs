using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>Small runtime UI helpers shared by the title screen and the launch intro.</summary>
    public static class TitleArt
    {
        static Texture2D soft, rays, vignette, streak;
        static Texture2D[] logo;

        /// <summary>The three logo layers (SOAR, SINK, &amp;), the same size as the full logo so they line up.</summary>
        public static Texture2D[] Logo => logo ??= new[]
        {
            Resources.Load<Texture2D>("SinkSoar/SS_Logo_SOAR"),
            Resources.Load<Texture2D>("SinkSoar/SS_Logo_SINK"),
            Resources.Load<Texture2D>("SinkSoar/SS_Logo_Amp"),
        };
        public static bool HasLogo => Logo[0] && Logo[1] && Logo[2];

        public static Texture2D Soft => soft ??= Radial(64, (d) => Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f));
        public static Texture2D Vignette => vignette ??= Radial(128, (d) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.05f, d)));

        public static Texture2D Rays
        {
            get
            {
                if (rays) return rays;
                const int n = 256;
                rays = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x - n / 2f) / (n / 2f), dy = (y - n / 2f) / (n / 2f);
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Atan2(dy, dx);
                        float beams = Mathf.Pow(Mathf.Abs(Mathf.Sin(a * 6f)), 6f) * 0.7f + Mathf.Pow(Mathf.Abs(Mathf.Sin(a * 11f + 1.3f)), 10f) * 0.5f;
                        float fall = Mathf.Clamp01(1f - d) * Mathf.Clamp01(d * 3f);
                        rays.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(beams * fall)));
                    }
                rays.Apply();
                return rays;
            }
        }

        /// <summary>Horizontal soft band (for shine sweeps and speed streaks).</summary>
        public static Texture2D Streak
        {
            get
            {
                if (streak) return streak;
                streak = new Texture2D(64, 8, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int x = 0; x < 64; x++)
                {
                    float u = x / 63f;
                    float a = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 2f);
                    for (int y = 0; y < 8; y++) streak.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                streak.Apply();
                return streak;
            }
        }

        static Texture2D Radial(int n, System.Func<float, float> f)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f - n / 2f) / (n / 2f), dy = (y + 0.5f - n / 2f) / (n / 2f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, f(Mathf.Sqrt(dx * dx + dy * dy))));
                }
            t.Apply();
            return t;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static RawImage Raw(string name, Transform parent, Texture tex, Color color)
        {
            var r = Rect(name, parent).gameObject.AddComponent<RawImage>();
            r.texture = tex; r.color = color; r.raycastTarget = false;
            return r;
        }

        public static Transform Find(string name)
        {
            foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name == name) return t;
            return null;
        }

        public static float EaseOutBack(float x, float s = 1.70158f) { x = Mathf.Clamp01(x) - 1f; return 1f + (s + 1f) * x * x * x + s * x * x; }
        public static float EaseOutCubic(float x) { x = 1f - Mathf.Clamp01(x); return 1f - x * x * x; }
        public static float EaseInOut(float x) { x = Mathf.Clamp01(x); return x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) / 2f; }
        public static float EaseInQuad(float x) { x = Mathf.Clamp01(x); return x * x; }
    }

    /// <summary>
    /// Brings the title screen to life without moving anything: the logo becomes three live layers (SINK bobs
    /// heavily, SOAR floats up, the "&amp;" wiggles) with a glow behind it and a shine that sweeps across every few
    /// seconds; sun rays, drifting sparkle motes and a soft vignette sit over the island, under the menu.
    /// Added at runtime by the main menu.
    /// </summary>
    public sealed class TitleScreenFX : MonoBehaviour
    {
        public RectTransform LogoHost { get; private set; }
        public RectTransform LogoArt { get; private set; }
        RawImage[] pieces;
        RectTransform shine, glow, rayRt;
        RawImage glowImg;
        float shineTimer = 2.5f, shineT = -1f;
        RectTransform[] motes;
        Vector2[] moteVel;
        float[] motePhase;
        RectTransform canvasRt;

        void Start()
        {
            var col = TitleArt.Find("MenuColumn");
            if (!col) { enabled = false; return; }
            var canvas = col.GetComponentInParent<Canvas>().rootCanvas;
            canvasRt = (RectTransform)canvas.transform;
            BuildAtmosphere();
            LogoHost = (RectTransform)col.Find("fx_Logo");
            if (LogoHost) BuildLogo();
        }

        void BuildAtmosphere()
        {
            var atmo = TitleArt.Fill(TitleArt.Rect("fx_Atmosphere", canvasRt));
            atmo.SetSiblingIndex(0);
            // sun rays from the top-right, slowly turning
            rayRt = TitleArt.Raw("Rays", atmo, TitleArt.Rays, new Color(1f, 0.95f, 0.82f, 0.22f)).rectTransform;
            rayRt.anchorMin = rayRt.anchorMax = new Vector2(1f, 1f);
            rayRt.sizeDelta = new Vector2(1900f, 1900f);
            rayRt.anchoredPosition = new Vector2(-260f, -120f);
            // vignette
            var vig = TitleArt.Raw("Vignette", atmo, TitleArt.Vignette, new Color(0.36f, 0.24f, 0.45f, 0.38f));
            TitleArt.Fill(vig.rectTransform);
            vig.rectTransform.offsetMin = new Vector2(-260f, -200f); vig.rectTransform.offsetMax = new Vector2(260f, 200f);
            // sparkle motes drifting up
            int n = 34;
            motes = new RectTransform[n]; moteVel = new Vector2[n]; motePhase = new float[n];
            for (int i = 0; i < n; i++)
            {
                var m = TitleArt.Raw("Mote", atmo, TitleArt.Soft, i % 3 == 0 ? new Color(1f, 0.9f, 0.6f, 0.8f) : new Color(1f, 1f, 1f, 0.75f));
                float s = Random.Range(6f, 18f);
                m.rectTransform.sizeDelta = new Vector2(s, s);
                m.rectTransform.anchorMin = m.rectTransform.anchorMax = Vector2.zero;
                m.rectTransform.anchoredPosition = new Vector2(Random.Range(0f, 1920f), Random.Range(0f, 1080f));
                motes[i] = m.rectTransform;
                moteVel[i] = new Vector2(Random.Range(-8f, 8f), Random.Range(12f, 34f));
                motePhase[i] = Random.Range(0f, 10f);
            }
        }

        void BuildLogo()
        {
            LogoArt = (RectTransform)LogoHost.Find("Art");
            if (!LogoArt) return;
            // soft glow behind the logo
            glowImg = TitleArt.Raw("fx_Glow", LogoHost, TitleArt.Soft, new Color(1f, 0.93f, 0.75f, 0.55f));
            glow = glowImg.rectTransform;
            glow.SetSiblingIndex(0);
            glow.anchorMin = glow.anchorMax = new Vector2(0.5f, 0.5f);
            glow.sizeDelta = new Vector2(900f, 640f);
            if (!TitleArt.HasLogo) return;
            var img = LogoArt.GetComponent<Image>();
            // the logo itself becomes three layers stacked on the same rect (SOAR at the back, then SINK, then &)
            pieces = new RawImage[3];
            string[] names = { "SOAR", "SINK", "Amp" };
            for (int i = 0; i < 3; i++)
            {
                pieces[i] = TitleArt.Raw("Logo_" + names[i], LogoArt, TitleArt.Logo[i], Color.white);
                TitleArt.Fill(pieces[i].rectTransform);
            }
            if (img) img.color = new Color(1f, 1f, 1f, 0f);   // keep it as the mask shape for the shine
            // shine sweep, masked to the logo's silhouette
            if (img)
            {
                var maskRt = TitleArt.Fill(TitleArt.Rect("fx_ShineMask", LogoArt));
                var maskImg = maskRt.gameObject.AddComponent<Image>();
                maskImg.sprite = img.sprite; maskImg.raycastTarget = false;
                maskRt.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                var s = TitleArt.Raw("Shine", maskRt, TitleArt.Streak, new Color(1f, 1f, 1f, 0.75f));
                shine = s.rectTransform;
                shine.anchorMin = shine.anchorMax = new Vector2(0f, 0.5f);
                shine.sizeDelta = new Vector2(200f, 900f);
                shine.localEulerAngles = new Vector3(0f, 0f, -22f);
                shine.gameObject.SetActive(false);
            }
        }

        /// <summary>Show / hide the menu's own logo (the launch intro flies its own copy in).</summary>
        public void SetLogoVisible(bool on)
        {
            if (!LogoHost) return;
            var g = LogoHost.GetComponent<CanvasGroup>();
            if (!g) g = LogoHost.gameObject.AddComponent<CanvasGroup>();
            g.alpha = on ? 1f : 0f;
        }

        public void Shine() { shineT = 0f; if (shine) shine.gameObject.SetActive(true); }

        void Update()
        {
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            if (rayRt) { rayRt.localEulerAngles = new Vector3(0f, 0f, t * 3f); }
            if (motes != null)
                for (int i = 0; i < motes.Length; i++)
                {
                    var p = motes[i].anchoredPosition + moteVel[i] * dt + new Vector2(Mathf.Sin(t * 0.8f + motePhase[i]) * 10f * dt, 0f);
                    if (p.y > 1120f) p = new Vector2(Random.Range(0f, 1920f), -30f);
                    motes[i].anchoredPosition = p;
                    var img = motes[i].GetComponent<RawImage>();
                    var c = img.color; c.a = 0.35f + 0.45f * Mathf.Abs(Mathf.Sin(t * 1.7f + motePhase[i])); img.color = c;
                }
            if (glowImg)
            {
                var c = glowImg.color; c.a = 0.42f + 0.14f * Mathf.Sin(t * 1.6f); glowImg.color = c;
                glow.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(t * 1.1f));
            }
            if (pieces != null)
            {
                // SINK: heavy, drops and settles; SOAR: light, floats up; &: playful wiggle
                pieces[1].rectTransform.anchoredPosition = new Vector2(0f, -7f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 1.1f)), 2f));
                pieces[0].rectTransform.anchoredPosition = new Vector2(0f, 6f * Mathf.Sin(t * 1.4f + 1f));
                var amp = pieces[2].rectTransform;
                amp.localEulerAngles = new Vector3(0f, 0f, 4.5f * Mathf.Sin(t * 2.1f));
                amp.localScale = Vector3.one * (1f + 0.035f * Mathf.Sin(t * 3.2f));
            }
            if (shine)
            {
                shineTimer -= dt;
                if (shineTimer <= 0f && shineT < 0f) { Shine(); shineTimer = Random.Range(4.5f, 7f); }
                if (shineT >= 0f)
                {
                    shineT += dt / 0.95f;
                    float w = LogoArt ? LogoArt.rect.width : 640f;
                    shine.anchoredPosition = new Vector2(Mathf.Lerp(-200f, w + 200f, TitleArt.EaseInOut(shineT)), 0f);
                    if (shineT >= 1f) { shineT = -1f; shine.gameObject.SetActive(false); }
                }
            }
        }
    }
}
