using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>
    /// Film-style "look what you opened" shot. When a puzzle is solved and something new appears (a bridge
    /// forms, a barrier drops, a waygate wakes), the players freeze, black letterbox bars slide in, and the
    /// camera leaves them: it cranes across to the new thing, holds on it with a slow drift while it builds,
    /// then flies home and hands control back.
    ///  - Isometric (and the Eclipse Isle's isometric override): the orthographic lens melts into a
    ///    perspective one for the flight and melts back at the end.
    ///  - Split screen: the two halves close into one picture for the shot and split again afterwards.
    /// Space / Enter speeds it up. Requests made while another cinematic plays wait for it.
    /// </summary>
    [DefaultExecutionOrder(310)] // after the session, the third-person cameras and EclipseIsoView
    public sealed class RevealShot : MonoBehaviour
    {
        struct Request
        {
            public Bounds area;
            public float hold;
            public string caption;
            public float asked;
            public System.Action arrive;
        }

        const float MeltSeconds = 0.45f, OutSeconds = 1.35f, BackSeconds = 1.15f, SplitSeconds = 0.55f;
        const float BarHeight = 0.115f;   // of the screen height
        const float ShotFov = 42f;

        static readonly List<Request> queue = new List<Request>();

        /// <summary>True while a reveal shot owns the camera.</summary>
        public static bool Playing { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { queue.Clear(); Playing = false; }

        /// <summary>Show off the given objects (renderers inside them make up the framing).</summary>
        public static bool Show(IEnumerable<GameObject> targets, float hold = 2.6f, string caption = null, System.Action onArrive = null)
        {
            bool any = false;
            var area = new Bounds();
            foreach (var go in targets)
            {
                if (!go) continue;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                    if (!WorldBounds(r, out Bounds b)) continue;
                    if (!any) { area = b; any = true; }
                    else area.Encapsulate(b);
                }
                if (!any) { area = new Bounds(go.transform.position, Vector3.one * 2f); any = true; }
            }
            return any && Show(area, hold, caption, onArrive);
        }

        /// <summary>Show off a region of the world.</summary>
        public static bool Show(Bounds area, float hold = 2.6f, string caption = null, System.Action onArrive = null)
        {
            var hud = GameHUD.Instance;
            if (!hud || hud.Coop == null || !hud.Coop.First) return false;
            if (Time.timeSinceLevelLoad < 1.5f) return false; // the stage's starting state, not a solve
            // a huge or degenerate area would frame nothing useful
            if (area.extents.magnitude < 0.5f) area.Expand(2f);
            if (area.extents.magnitude > 40f) area = new Bounds(area.center, Vector3.one * 20f);

            // several things opening at once (barrier + bridge) become one shot
            for (int i = 0; i < queue.Count; i++)
                if (Time.time - queue[i].asked < 0.6f)
                {
                    var merged = queue[i];
                    merged.area.Encapsulate(area);
                    merged.hold = Mathf.Max(merged.hold, hold);
                    if (string.IsNullOrEmpty(merged.caption)) merged.caption = caption;
                    merged.arrive += onArrive;
                    queue[i] = merged;
                    return true;
                }
            queue.Add(new Request { area = area, hold = hold, caption = caption, asked = Time.time, arrive = onArrive });
            if (!hud.Coop.GetComponent<RevealShot>()) hud.Coop.gameObject.AddComponent<RevealShot>();
            return true;
        }

        // ------------------------------------------------------------------ state

        LocalCoopSession coop;
        SplitScreenRig rig;
        Camera cam;
        CanvasGroup hud;
        GameObject barsRoot;
        RectTransform topBar, bottomBar;
        Text captionText;
        CanvasGroup captionGroup;

        Request shot;
        bool running, iso;
        float clock, speed, startAlpha;
        Vector3 homeFocus, shotFocus;
        Quaternion homeRot, shotRot;
        float homeDist, homeHeight, shotDist, shotHeight, total;

        void Awake()
        {
            coop = GetComponent<LocalCoopSession>();
            cam = coop.View;
            hud = GetComponent<CanvasGroup>();
            if (!hud) hud = gameObject.AddComponent<CanvasGroup>();
        }

        void Update()
        {
            if (running)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                    speed = 3f;
                return;
            }
            if (queue.Count == 0) return;
            // wait for the stage intro, the Eclipse Isle view change, the portal...
            if (Time.timeScale == 0f || GameFlow.CinematicPlaying || PortalEntry.Running || (GameHUD.Instance && GameHUD.Instance.IsCompleted)) return;
            if (Time.time - queue[0].asked > 8f) { var stale = queue[0]; queue.RemoveAt(0); stale.arrive?.Invoke(); return; } // never leave a puzzle shut
            shot = queue[0];
            queue.RemoveAt(0);
            Begin();
        }

        // ------------------------------------------------------------------ begin / end

        void Begin()
        {
            running = true;
            Playing = true;
            clock = 0f;
            speed = 1f;
            GameFlow.CinematicPlaying = true;
            iso = coop.IsoActive;
            rig = iso ? null : coop.Split;

            if (iso)
            {
                coop.CameraHeld = true;
                coop.IsoPose(out Vector3 pos, out homeRot, out float size);
                homeDist = coop.IsoDistance;
                homeFocus = pos + homeRot * Vector3.forward * homeDist;
                homeHeight = 2f * size;
            }
            else
            {
                rig.EmberView.Driving = false;
                rig.TideView.Driving = false;
                homeRot = cam.transform.rotation;
                homeDist = 7f;
                homeFocus = cam.transform.position + homeRot * Vector3.forward * homeDist;
                homeHeight = Height(homeDist, cam.fieldOfView);
            }

            // Frame the new thing three-quarters on, looking from the players' side.
            Vector3 players = (coop.First.transform.position + coop.Second.transform.position) * 0.5f;
            shotFocus = shot.area.center;
            Vector3 toward = shotFocus - players;
            toward.y = 0f;
            if (toward.sqrMagnitude < 1f) toward = homeRot * Vector3.forward;
            toward.y = 0f;
            float yaw = Mathf.Atan2(toward.x, toward.z) * Mathf.Rad2Deg;
            // swing to whichever side keeps the view closest to the current one
            float homeYaw = homeRot.eulerAngles.y;
            yaw += Mathf.DeltaAngle(yaw, homeYaw) >= 0f ? 28f : -28f;
            shotRot = Quaternion.Euler(30f, yaw, 0f);
            float radius = Mathf.Max(2.2f, new Vector2(shot.area.extents.x, shot.area.extents.z).magnitude, shot.area.extents.y);
            shotHeight = Mathf.Max(5.5f, radius * 1.9f);
            shotDist = shotHeight * 0.5f / Mathf.Tan(ShotFov * 0.5f * Mathf.Deg2Rad);

            total = (iso ? MeltSeconds : SplitSeconds) + OutSeconds + shot.hold + BackSeconds + (iso ? MeltSeconds : SplitSeconds);
            startAlpha = hud.alpha;
            BuildBars();
            GameAudio.Play("wake.whoosh");
        }

        void End()
        {
            running = false;
            Playing = false;
            if (iso)
            {
                cam.ResetProjectionMatrix();
                cam.orthographic = true;
                coop.CameraHeld = false;
            }
            else
            {
                rig.SetSplit(1f);
                rig.EmberView.Driving = true;
                rig.TideView.Driving = true;
            }
            hud.alpha = 1f;
            if (barsRoot) Destroy(barsRoot);
            GameFlow.CinematicPlaying = false;
            if (!string.IsNullOrEmpty(shot.caption) && GameHUD.Instance) GameHUD.Instance.ShowHint(shot.caption, 3f);
        }

        void OnDestroy()
        {
            Arrive();
            foreach (var q in queue) q.arrive?.Invoke();
            queue.Clear();
            if (!running) return;
            Playing = false;
            GameFlow.CinematicPlaying = false;
            if (hud) hud.alpha = 1f;
            if (barsRoot) Destroy(barsRoot);
        }

        // ------------------------------------------------------------------ the shot

        void LateUpdate()
        {
            if (!running || Time.timeScale == 0f) return;
            clock += Mathf.Min(Time.deltaTime, 0.05f) * speed;
            float edge = iso ? MeltSeconds : SplitSeconds;
            float t = clock;

            // letterbox, HUD and caption
            float barsIn = Smooth(t / 0.5f) * (1f - Smooth((t - (total - 0.5f)) / 0.5f));
            SetBars(barsIn);
            hud.alpha = startAlpha * (1f - barsIn);
            float capT = t - edge - OutSeconds * 0.6f;
            if (captionGroup) captionGroup.alpha = Smooth(capT / 0.5f) * (1f - Smooth((capT - (OutSeconds * 0.4f + shot.hold - 0.3f)) / 0.4f));

            // live home framing (the players are frozen, but the iso zoom still settles)
            if (iso)
            {
                coop.IsoPose(out Vector3 pos, out homeRot, out float size);
                homeFocus = pos + homeRot * Vector3.forward * homeDist;
                homeHeight = 2f * size;
            }

            if (t < edge)
            {
                // 1. iso: the lens gains depth / split: the halves close
                Home();
                if (iso) Melt(t / edge);
                else rig.SetSplit(1f - Smooth(t / edge));
                return;
            }
            t -= edge;
            if (iso && cam.orthographic) cam.orthographic = false;
            cam.ResetProjectionMatrix();
            if (!iso) rig.SetSplit(0f);

            if (t < OutSeconds)
            {
                // 2. crane out to the new thing
                float e = Smoother(t / OutSeconds);
                Crane(homeFocus, homeRot, homeDist, homeHeight, shotFocus, Drift(0f), shotDist * 1.08f, shotHeight * 1.04f, e, Arc(e));
                if (t > OutSeconds - 0.3f) Arrive(); // the new thing starts forming as the camera settles
                return;
            }
            t -= OutSeconds;
            if (t < shot.hold)
            {
                Arrive();
                // 3. hold: a slow drift around it and a gentle push in
                float h = t / shot.hold;
                Crane(shotFocus, Drift(h), Mathf.Lerp(shotDist * 1.08f, shotDist * 0.94f, Smooth(h)), Mathf.Lerp(shotHeight * 1.04f, shotHeight * 0.97f, Smooth(h)), shotFocus, Drift(h), 1f, 1f, 0f, 0f);
                return;
            }
            t -= shot.hold;
            if (t < BackSeconds)
            {
                // 4. fly home
                float e = Smoother(t / BackSeconds);
                Crane(shotFocus, Drift(1f), shotDist * 0.94f, shotHeight * 0.97f, homeFocus, homeRot, homeDist, homeHeight, e, Arc(e));
                return;
            }
            t -= BackSeconds;
            if (t < edge)
            {
                // 5. iso: back to the flat lens / split: the halves open again
                if (iso) { Home(); Melt(1f - t / edge); }
                else
                {
                    float s = Smooth(t / edge);
                    rig.SetSplit(s);
                    Glide(rig.EmberCamera, rig.EmberView, s);
                    Glide(rig.TideCamera, rig.TideView, s);
                }
                return;
            }
            End();
        }

        void Arrive()
        {
            var a = shot.arrive;
            shot.arrive = null;
            a?.Invoke();
        }

        /// <summary>World bounds of a renderer, also while it is inactive (things not yet revealed).</summary>
        static bool WorldBounds(Renderer r, out Bounds b)
        {
            b = default;
            if (r.gameObject.activeInHierarchy && r.enabled) { b = r.bounds; return b.size.sqrMagnitude > 1e-6f; }
            var mf = r.GetComponent<MeshFilter>();
            if (!mf || !mf.sharedMesh) return false;
            var lb = mf.sharedMesh.bounds;
            var m = r.transform.localToWorldMatrix;
            b = new Bounds(m.MultiplyPoint3x4(lb.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
                b.Encapsulate(m.MultiplyPoint3x4(lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, ((i & 4) >> 1) - 1))));
            return true;
        }
        Quaternion Drift(float h) => shotRot * Quaternion.Euler(0f, Mathf.Lerp(-6f, 6f, Smooth(h)), 0f);

        /// <summary>Extra lift mid-flight so long moves arc over the islands instead of skimming them.</summary>
        float Arc(float e)
        {
            float span = Vector3.Distance(homeFocus, shotFocus);
            return Mathf.Sin(e * Mathf.PI) * Mathf.Clamp(span * 0.18f, 1f, 7f);
        }

        void Home()
        {
            cam.transform.SetPositionAndRotation(homeFocus - homeRot * Vector3.forward * homeDist, homeRot);
            if (!iso) cam.fieldOfView = 2f * Mathf.Atan(homeHeight * 0.5f / homeDist) * Mathf.Rad2Deg;
        }

        void Glide(Camera c, ThirdPersonCamera view, float s)
        {
            Vector3 from = homeFocus - homeRot * Vector3.forward * homeDist;
            c.transform.SetPositionAndRotation(Vector3.Lerp(from, view.PosePosition, s), Quaternion.Slerp(homeRot, view.PoseRotation, s));
            c.fieldOfView = SplitScreenRig.FieldOfView;
        }

        /// <summary>k = 0: orthographic, 1: perspective with the same framing at the focus.</summary>
        void Melt(float k)
        {
            cam.orthographic = false;
            float size = homeHeight * 0.5f;
            float fov = 2f * Mathf.Atan(size / Mathf.Max(1f, homeDist)) * Mathf.Rad2Deg;
            float aspect = cam.aspect, near = cam.nearClipPlane, far = cam.farClipPlane;
            var persp = Matrix4x4.Perspective(fov, aspect, near, far);
            var ortho = Matrix4x4.Ortho(-size * aspect, size * aspect, -size, size, near, far);
            float w = Mathf.Pow(Smooth(1f - k), 3f);
            var m = new Matrix4x4();
            for (int i = 0; i < 16; i++) m[i] = Mathf.Lerp(persp[i], ortho[i], w);
            cam.projectionMatrix = m;
        }

        void Crane(Vector3 focusA, Quaternion rotA, float distA, float heightA, Vector3 focusB, Quaternion rotB, float distB, float heightB, float e, float lift)
        {
            Vector3 focus = Vector3.Lerp(focusA, focusB, e) + Vector3.up * lift;
            Quaternion rot = Quaternion.Slerp(rotA, rotB, e);
            float dist = Mathf.Exp(Mathf.Lerp(Mathf.Log(distA), Mathf.Log(distB), e));
            float height = Mathf.Exp(Mathf.Lerp(Mathf.Log(heightA), Mathf.Log(heightB), e));
            cam.transform.SetPositionAndRotation(focus - rot * Vector3.forward * dist, rot);
            cam.fieldOfView = Mathf.Clamp(2f * Mathf.Atan(height * 0.5f / dist) * Mathf.Rad2Deg, 4f, 80f);
        }

        static float Height(float distance, float fov) => 2f * distance * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);

        static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        static float Smoother(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        // ------------------------------------------------------------------ letterbox

        void BuildBars()
        {
            // a root canvas of its own, over the HUD and under the portal / cloud transitions
            barsRoot = new GameObject("RevealLetterbox", typeof(RectTransform));
            var canvas = barsRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            var scaler = barsRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            topBar = Bar("Top", new Vector2(0.5f, 1f));
            bottomBar = Bar("Bottom", new Vector2(0.5f, 0f));

            if (string.IsNullOrEmpty(shot.caption)) return;
            var capGo = new GameObject("Caption", typeof(RectTransform));
            var rt = (RectTransform)capGo.transform;
            rt.SetParent(bottomBar, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(160f, 0f);
            rt.offsetMax = new Vector2(-160f, 0f);
            captionGroup = capGo.AddComponent<CanvasGroup>();
            captionGroup.alpha = 0f;
            captionText = capGo.AddComponent<Text>();
            var hudLabel = GameHUD.Instance ? GameHUD.Instance.hintLabel : null;
            captionText.font = hudLabel && hudLabel.font ? hudLabel.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            captionText.fontSize = 40;
            captionText.fontStyle = FontStyle.Italic;
            captionText.alignment = TextAnchor.MiddleCenter;
            captionText.horizontalOverflow = HorizontalWrapMode.Wrap;
            captionText.verticalOverflow = VerticalWrapMode.Overflow;
            captionText.color = new Color(1f, 0.95f, 0.85f);
            captionText.raycastTarget = false;
            captionText.text = CastNames.Apply(shot.caption);
        }

        RectTransform Bar(string name, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(barsRoot.transform, false);
            rt.anchorMin = new Vector2(0f, anchor.y);
            rt.anchorMax = new Vector2(1f, anchor.y);
            rt.pivot = new Vector2(0.5f, anchor.y);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, 0f);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.04f, 0.03f, 0.06f, 1f);
            img.raycastTarget = false;
            return rt;
        }

        void SetBars(float k)
        {
            if (!topBar) return;
            float h = BarHeight * k;
            topBar.anchorMin = new Vector2(0f, 1f - h);
            bottomBar.anchorMax = new Vector2(1f, h);
        }
    }
}
