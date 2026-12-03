using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>
    /// The cloud bank of the one-take transition from the menu into a stage. The menu camera flies
    /// up into it (soft puffs rush past the lens and thicken into a bright veil), the stage loads
    /// behind the veil, and the stage's opening shot flies back out of it. Built in code, survives
    /// the scene load and removes itself once the clouds have cleared.
    /// </summary>
    public sealed class SkyDiveTransition : MonoBehaviour
    {
        public static SkyDiveTransition Active { get; private set; }
        public static bool Busy => Active;

        /// <summary>0 = clear, 1 = the screen is solid cloud.</summary>
        public float Cover { get; set; }
        /// <summary>How many puffs stream past (0..1).</summary>
        public float Density { get; set; }
        /// <summary>How fast the puffs rush outwards (flying speed feel).</summary>
        public float Rush { get; set; } = 1f;

        const int PuffCount = 34;
        RectTransform root;
        Image veil;
        Puff[] puffs;
        AsyncOperation loading;
        string sceneName;

        struct Puff
        {
            public RectTransform rt;
            public Image img;
            public Vector2 dir;
            public float depth, size, spin, alpha;
            public Color tint;
        }

        static Sprite softSprite;

        public static SkyDiveTransition Create()
        {
            if (Active) return Active;
            var go = new GameObject("SkyDiveTransition", typeof(RectTransform));
            DontDestroyOnLoad(go);
            Active = go.AddComponent<SkyDiveTransition>();
            Active.Build();
            return Active;
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 950;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            root = (RectTransform)transform;

            veil = NewImage("Veil", null);
            var vr = veil.rectTransform;
            vr.anchorMin = Vector2.zero; vr.anchorMax = Vector2.one;
            vr.offsetMin = vr.offsetMax = Vector2.zero;
            veil.raycastTarget = true; // swallow clicks while flying

            if (!softSprite) softSprite = MakeSoftSprite();
            puffs = new Puff[PuffCount];
            for (int i = 0; i < PuffCount; i++)
            {
                var img = NewImage("Puff" + i, softSprite);
                img.raycastTarget = false;
                puffs[i] = new Puff { rt = img.rectTransform, img = img };
                Respawn(ref puffs[i], Random.value);
            }
            Apply();
        }

        Image NewImage(string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            return img;
        }

        static Sprite MakeSoftSprite()
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SoftPuff" };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // three overlapping soft blobs = a cauliflower cloud puff
                    float a = Blob(x, y, 64, 60, 46) + Blob(x, y, 40, 54, 30) + Blob(x, y, 88, 56, 32) + Blob(x, y, 62, 80, 30);
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        static float Blob(float x, float y, float cx, float cy, float r)
        {
            float d = new Vector2(x - cx, y - cy).magnitude / r;
            return Mathf.Clamp01(1f - d * d) * 0.85f;
        }

        void Respawn(ref Puff p, float depth)
        {
            float a = Random.value * Mathf.PI * 2f;
            p.dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.75f);
            p.depth = depth;
            p.size = Random.Range(380f, 820f);
            p.spin = Random.Range(-12f, 12f);
            p.alpha = Random.Range(0.55f, 1f);
            float shade = Random.Range(0.86f, 1f);
            p.tint = Color.Lerp(new Color(0.84f, 0.9f, 0.93f), new Color(1f, 0.98f, 0.95f), shade);
            p.rt.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            for (int i = 0; i < puffs.Length; i++)
            {
                // Perspective rush: puffs start small near the centre and grow as they fly past.
                puffs[i].depth += dt * 0.55f * Rush;
                if (puffs[i].depth >= 1f) Respawn(ref puffs[i], 0f);
                puffs[i].rt.localEulerAngles += new Vector3(0f, 0f, puffs[i].spin * dt);
            }
            Apply();
        }

        void Apply()
        {
            if (veil) veil.color = new Color(0.95f, 0.975f, 0.985f, Mathf.Clamp01(Cover));
            float half = Mathf.Max(960f, root.rect.width * 0.5f);
            for (int i = 0; i < puffs.Length; i++)
            {
                ref var p = ref puffs[i];
                float d = p.depth;
                float z = d * d * d;                      // accelerate outwards
                p.rt.anchoredPosition = p.dir * (60f + z * half * 1.9f);
                float s = p.size * (0.15f + z * 2.6f);
                p.rt.sizeDelta = new Vector2(s, s * 0.78f);
                float fade = Mathf.SmoothStep(0f, 1f, d * 5f) * (1f - Mathf.SmoothStep(0.75f, 1f, d));
                bool shown = i < Mathf.RoundToInt(PuffCount * Mathf.Clamp01(Density));
                var c = p.tint;
                c.a = shown ? p.alpha * fade * Mathf.Clamp01(Density * 1.4f) : 0f;
                p.img.color = c;
            }
            veil.raycastTarget = Cover > 0.02f || Density > 0.02f;
        }

        /// <summary>Starts loading the scene in the background; it activates on <see cref="Activate"/>.</summary>
        public void Preload(string scene)
        {
            sceneName = scene;
            loading = SceneManager.LoadSceneAsync(scene);
            if (loading != null) loading.allowSceneActivation = false;
        }

        public bool ReadyToActivate => loading == null || loading.progress >= 0.9f;

        /// <summary>
        /// Swaps to the loaded scene (call when the veil is solid). Runs on this persistent object,
        /// so it keeps going after the menu that called it is unloaded.
        /// </summary>
        public void BeginActivate() => StartCoroutine(Activate());

        IEnumerator Activate()
        {
            if (loading == null)
            {
                SceneManager.LoadScene(sceneName);
                yield return null;
                yield break;
            }
            loading.allowSceneActivation = true;
            while (!loading.isDone) yield return null;
            activatedAt = Time.unscaledTime;
        }

        float activatedAt = -1f;
        bool revealing;

        void LateUpdate()
        {
            // Safety net: a scene without an opening shot still gets its clouds cleared.
            if (!revealing && activatedAt > 0f && Time.unscaledTime - activatedAt > 1.2f)
            {
                GameFlow.IntroPending = false;
                Reveal(1.2f);
            }
        }

        /// <summary>Clears the clouds over <paramref name="seconds"/> while the stage camera flies out.</summary>
        public void Reveal(float seconds)
        {
            if (revealing) return;
            revealing = true;
            StartCoroutine(RevealRoutine(seconds));
        }

        IEnumerator RevealRoutine(float seconds)
        {
            float startCover = Cover, startDensity = Density;
            float t = 0f;
            while (t < seconds)
            {
                t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float k = Mathf.Clamp01(t / seconds);
                Cover = startCover * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 1.6f)));
                Density = startDensity * (1f - Mathf.SmoothStep(0.25f, 1f, k));
                Rush = 1.6f - 0.8f * k;
                yield return null;
            }
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (Active == this) Active = null;
        }
    }
}
