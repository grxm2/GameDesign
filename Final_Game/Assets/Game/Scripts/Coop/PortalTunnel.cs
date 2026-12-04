using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>
    /// The view from inside the portal, drawn over the whole screen. Opens as an iris from the
    /// portal's place on screen when the players pass through (the stage-clear card sits on top of
    /// it), then on "Next Stage" warps: the tunnel speeds into streaks, takes on the next waygate's
    /// colour and flashes into the sky-dive cloud bank, under which the next stage loads and its
    /// opening shot flies out (<see cref="SkyDiveTransition"/>, <see cref="StageIntroShot"/>).
    /// </summary>
    public sealed class PortalTunnel : MonoBehaviour
    {
        public static PortalTunnel Active { get; private set; }
        public static bool Warping => Active && Active.warping;

        static readonly Color CloudColor = new Color(0.95f, 0.975f, 0.985f, 1f);

        Canvas canvas;
        RawImage image;
        Material mat;
        PortalPalette palette;
        float phase, speed = 1f;
        bool warping;

        public float Open { get; set; }
        public float Warp { get; set; }
        public float Flash { get; set; }
        public float Fade { get; set; } = 1f;
        public Vector2 Center { get; set; } = new Vector2(0.5f, 0.5f);
        public float Speed { get => speed; set => speed = value; }

        public static PortalTunnel Create(PortalPalette colours, int sortingOrder)
        {
            if (Active) Destroy(Active.gameObject);
            var go = new GameObject("PortalTunnel", typeof(RectTransform));
            var t = go.AddComponent<PortalTunnel>();
            Active = t;
            t.palette = colours;
            t.Build(sortingOrder);
            return t;
        }

        void Build(int sortingOrder)
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var go = new GameObject("Tunnel", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            image = go.AddComponent<RawImage>();
            var rt = image.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            image.raycastTarget = false;
            var asset = Resources.Load<Material>("PortalFx/PortalTunnel");
            mat = asset ? new Material(asset) : new Material(Shader.Find("SkyIsle/Portal Tunnel"));
            image.material = mat;
            mat.SetColor("_FlashColor", CloudColor);
            Push();
        }

        void Update()
        {
            phase += Mathf.Min(Time.unscaledDeltaTime, 0.05f) * speed;
            Shader.SetGlobalFloat("_PortalTime", Time.unscaledTime);
            Push();
        }

        void Push()
        {
            if (!mat) return;
            palette.Apply(mat);
            mat.SetVector("_Center", new Vector4(Center.x, Center.y, 0f, 0f));
            mat.SetFloat("_Aspect", Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f);
            mat.SetFloat("_Open", Open);
            mat.SetFloat("_Phase", phase);
            mat.SetFloat("_Warp", Warp);
            mat.SetFloat("_Flash", Flash);
            mat.SetFloat("_Fade", Fade);
            // Swallow clicks once the tunnel fills the screen (the card above still takes them).
            image.raycastTarget = Open > 1f || Flash > 0.1f;
        }

        /// <summary>Iris opens from <paramref name="from"/> (viewport point) until the tunnel fills the screen.</summary>
        public IEnumerator OpenFrom(Vector2 from, float seconds)
        {
            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f;
            float full = Mathf.Sqrt(aspect * aspect + 1f) * 0.5f + Mathf.Max(Mathf.Abs(from.x - 0.5f) * aspect, Mathf.Abs(from.y - 0.5f)) + 0.15f;
            Center = from;
            speed = 3f;
            yield return Animate(seconds, t =>
            {
                float e = 1f - Mathf.Pow(1f - t, 3f);
                Open = Mathf.Lerp(0.02f, full, EaseIn(t) * 0.35f + e * 0.65f);
                Center = Vector2.Lerp(from, new Vector2(0.5f, 0.5f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 1f, t)));
                speed = Mathf.Lerp(3f, 0.9f, t);
            });
            Open = 3f;
            Center = new Vector2(0.5f, 0.5f);
        }

        /// <summary>Warp to the next stage (or any play scene) through the tunnel.</summary>
        public void WarpTo(string scene)
        {
            if (warping) return;
            warping = true;
            DontDestroyOnLoad(gameObject);
            StartCoroutine(WarpRoutine(scene));
        }

        IEnumerator WarpRoutine(string scene)
        {
            canvas.sortingOrder = 960; // over the cloud bank (950) and the HUD
            var dive = SkyDiveTransition.Create();
            dive.Cover = 0f;
            dive.Density = 0f;
            dive.Preload(scene);

            // The stage-clear card lifts away.
            var card = GameHUD.Instance ? GameHUD.Instance.ActiveCompletePanel : null;
            CanvasGroup cardGroup = null;
            RectTransform box = null;
            if (card)
            {
                cardGroup = card.GetComponent<CanvasGroup>();
                if (!cardGroup) cardGroup = card.AddComponent<CanvasGroup>();
                cardGroup.interactable = false;
                box = card.transform.Find("Box") as RectTransform;
            }
            GameAudio.Play("wake.launch");

            var from = palette;
            var to = PortalPalette.ForScene(scene);
            const float Seconds = 2.5f;
            yield return Animate(Seconds, t =>
            {
                if (cardGroup) cardGroup.alpha = 1f - Mathf.SmoothStep(0f, 1f, t / 0.18f);
                if (box) box.localScale = Vector3.one * (1f + 0.12f * EaseIn(Mathf.Clamp01(t / 0.18f)));
                float accel = EaseIn(t);
                speed = Mathf.Lerp(0.9f, 11f, accel);
                Warp = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.75f, t));
                palette = PortalPalette.Lerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.85f, t)));
                Flash = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 1f, t));
                if (t > 0.9f) { dive.Cover = 1f; dive.Density = 1f; dive.Rush = 1.8f; }
            });
            if (card) card.SetActive(false);
            dive.Cover = 1f;
            dive.Density = 1f;
            Flash = 1f;

            while (!dive.ReadyToActivate) yield return null;
            GameFlow.IntroPending = true;
            Time.timeScale = 1f;
            dive.BeginActivate();
            while (SceneManager.GetActiveScene().name != scene) yield return null;
            yield return null;

            // Out of the white: the cloud bank is underneath, the opening shot flies out of it.
            yield return Animate(0.45f, t => Fade = 1f - t);
            Destroy(gameObject);
        }

        /// <summary>
        /// Into a story scene (the ending): the tunnel rushes faster and faster into a white flash, the scene
        /// loads under the white, and the story fades in from that same white (its data's fadeInColor).
        /// </summary>
        public void FlashTo(string scene)
        {
            if (warping) return;
            warping = true;
            DontDestroyOnLoad(gameObject);
            StartCoroutine(FlashRoutine(scene));
        }

        IEnumerator FlashRoutine(string scene)
        {
            canvas.sortingOrder = 960;
            var load = SceneManager.LoadSceneAsync(scene);
            if (load != null) load.allowSceneActivation = false;
            GameAudio.Play("wake.launch");
            yield return Animate(2.2f, t =>
            {
                speed = Mathf.Lerp(0.9f, 12f, EaseIn(t));
                Warp = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.7f, t));
                Flash = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, t));
            });
            Flash = 1f;
            Time.timeScale = 1f;
            if (load != null)
            {
                load.allowSceneActivation = true;
                while (!load.isDone) yield return null;
            }
            else SceneManager.LoadScene(scene);
            // the story starts under a white cover of its own; hold one frame so nothing pops, then leave
            yield return null;
            yield return null;
            Destroy(gameObject);
        }

        static IEnumerator Animate(float duration, System.Action<float> step)
        {
            float t = 0f;
            step(0f);
            while (t < duration)
            {
                yield return null;
                t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                step(Mathf.Clamp01(t / duration));
            }
        }

        static float EaseIn(float x) => x * x * x;

        void OnDestroy()
        {
            if (Active == this) Active = null;
            if (mat) Destroy(mat);
        }
    }
}
