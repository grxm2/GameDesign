using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>
    /// Split-screen third-person mode (It Takes Two style): Ember on the left half, Tide on the
    /// right, each with an over-the-shoulder camera. The main camera becomes Ember's view and a
    /// copy of it (same post effects) becomes Tide's. A thin cream divider runs down the middle.
    /// </summary>
    public sealed class SplitScreenRig : MonoBehaviour
    {
        public const float FieldOfView = 58f;

        public ThirdPersonCamera EmberView { get; private set; }
        public ThirdPersonCamera TideView { get; private set; }
        public Camera EmberCamera { get; private set; }
        public Camera TideCamera { get; private set; }
        /// <summary>Yaw both cameras face when the stage starts (the isometric view's facing).</summary>
        public float StartYaw { get; private set; }

        CanvasGroup divider;
        GameObject dividerRoot;
        Renderer emberLabel, tideLabel;

        internal void Begin(LocalCoopSession coop, Camera main, float startYaw)
        {
            StartYaw = startYaw;
            emberLabel = coop.FirstLabel ? coop.FirstLabel.GetComponent<Renderer>() : null;
            tideLabel = coop.SecondLabel ? coop.SecondLabel.GetComponent<Renderer>() : null;
            Camera.onPreCull += HideOwnLabel;
            var tideGo = Instantiate(main.gameObject, main.transform.position, main.transform.rotation);
            tideGo.name = "Tide Camera";
            tideGo.tag = "Untagged";
            foreach (var c in tideGo.GetComponentsInChildren<AudioListener>(true)) Destroy(c);
            foreach (var c in tideGo.GetComponentsInChildren<CameraFollow>(true)) Destroy(c);
            foreach (var c in tideGo.GetComponentsInChildren<LightningStorm>(true)) Destroy(c);

            EmberCamera = main;
            TideCamera = tideGo.GetComponent<Camera>();
            Prepare(EmberCamera);
            Prepare(TideCamera);

            // No gamepad to aim a camera with: each camera is locked behind its character, and
            // left / right turn the character instead (classic third-person keyboard controls).
            foreach (var p in new[] { coop.First, coop.Second })
            {
                p.Movement.TankControls = true;
                p.Movement.Facing = startYaw;
                p.Movement.ViewYaw = startYaw;
            }
            var bodies = new[] { coop.First.GetComponent<Rigidbody>(), coop.Second.GetComponent<Rigidbody>() };
            EmberView = main.gameObject.AddComponent<ThirdPersonCamera>();
            EmberView.fieldOfView = FieldOfView;
            EmberView.Init(coop.First.transform, startYaw, KeyCode.None, KeyCode.None, bodies);
            TideView = tideGo.AddComponent<ThirdPersonCamera>();
            TideView.fieldOfView = FieldOfView;
            TideView.Init(coop.Second.transform, startYaw, KeyCode.None, KeyCode.None, bodies);

            BuildDivider();
            SetSplit(1f);
        }

        static void Prepare(Camera c)
        {
            c.orthographic = false;
            c.fieldOfView = FieldOfView;
            c.nearClipPlane = 0.1f;
            c.farClipPlane = Mathf.Max(c.farClipPlane, 260f);
        }

        /// <summary>0 = Ember's camera fills the screen, 1 = two halves with the divider.</summary>
        public void SetSplit(float t)
        {
            t = Mathf.Clamp01(t);
            EmberCamera.rect = new Rect(0f, 0f, 1f - 0.5f * t, 1f);
            TideCamera.enabled = t > 0.02f;
            TideCamera.rect = new Rect(1f - 0.5f * t, 0f, Mathf.Max(0.01f, 0.5f * t), 1f);
            if (divider) divider.alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 1f, t));
        }

        void Start()
        {
            // HUD: one ability card in each half, and the camera keys in the controls strip.
            var hud = FindAnyObjectByType<AbilityHUD>();
            if (hud && hud.tideCard && hud.emberCard)
            {
                var canvas = hud.GetComponentInParent<Canvas>().transform;
                var tide = (RectTransform)hud.tideCard.transform;
                tide.SetParent(canvas, false);
                tide.anchorMin = tide.anchorMax = new Vector2(1f, 0f);
                tide.pivot = new Vector2(1f, 0f);
                tide.anchoredPosition = new Vector2(-30f, 80f);
                ((RectTransform)hud.emberCard.transform).anchoredPosition = Vector2.zero;
            }
            var controls = GameHUD.Instance ? GameHUD.Instance.transform.Find("ControlsHint") : null;
            if (controls && controls.TryGetComponent<Text>(out var text))
                text.text = "<color=#D9663A>Ember</color>  W/S walk · A/D turn · Space · Q/E height      <color=#2F8C9C>Tide</color>  Up/Down walk · Left/Right turn · Right Ctrl · , / . weight      R restart · Esc pause";
        }

        // Each half shows the partner's name tag but not your own (it would sit right in your face).
        void HideOwnLabel(Camera cam)
        {
            if (cam.cameraType != CameraType.Game) return;
            bool ember = cam == EmberCamera, tide = cam == TideCamera;
            bool split = TideCamera && TideCamera.enabled;
            if (emberLabel) emberLabel.enabled = !(ember && split);
            if (tideLabel) tideLabel.enabled = !tide;
        }

        void OnDestroy()
        {
            Camera.onPreCull -= HideOwnLabel;
            if (dividerRoot) Destroy(dividerRoot);
        }

        void BuildDivider()
        {
            // A root canvas of its own (nested under the HUD it would not fill the screen).
            var go = new GameObject("SplitDivider", typeof(RectTransform));
            dividerRoot = go;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -20; // under the HUD
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            divider = go.AddComponent<CanvasGroup>();
            divider.blocksRaycasts = false;
            divider.interactable = false;

            Bar(go.transform, "Ink", 12f, new Color(0.294f, 0.2f, 0.157f));
            Bar(go.transform, "Cream", 4f, new Color(1f, 0.957f, 0.875f));
        }

        static void Bar(Transform parent, string name, float width, Color color)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, 0f);
            rt.anchoredPosition = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }
    }
}
