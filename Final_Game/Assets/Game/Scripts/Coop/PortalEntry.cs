using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>
    /// What happens when both players stand in the exit portal: the vortex surges, the two kids are
    /// lifted and spiral into it one after the other on glowing trails, the gate flares with a
    /// shockwave, the camera dives at the light, and an iris opens from the portal into the
    /// full-screen tunnel (<see cref="PortalTunnel"/>) where the stage-clear card appears.
    /// Works in both view modes (the split screen merges into one shot).
    /// </summary>
    [DefaultExecutionOrder(300)] // after the session / third-person cameras have placed themselves
    public sealed class PortalEntry : MonoBehaviour
    {
        public static bool Running { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Running = false;

        static readonly Color SoarColor = new Color(1f, 0.72f, 0.35f);
        static readonly Color SinkColor = new Color(0.45f, 0.85f, 1f);

        class Traveler
        {
            public Transform t;
            public Rigidbody body;
            public bool wasKinematic, usedGravity;
            public Vector3 start, scale0;
            public Quaternion rot0;
            public float begin, duration, side, spin;
            public bool inside;
            public TrailRenderer trail;
        }

        LocalCoopSession coop;
        GameObject panel;
        PortalVortex vortex;
        SplitScreenRig rig;
        Camera cam;
        Vector3 centre, normal;
        float halfH = 1.4f;
        float clock;
        readonly List<Traveler> travelers = new List<Traveler>();
        readonly List<Material> temp = new List<Material>();

        // camera
        Vector3 camPos0;
        Quaternion camRot0;
        float size0, fov0, camSide = 1f;

        public static void Begin(LocalCoopSession coop, Collider exit, GameObject panel)
        {
            if (Running || !coop) return;
            Running = true;
            var e = coop.gameObject.AddComponent<PortalEntry>();
            e.Init(coop, exit, panel);
        }

        void Init(LocalCoopSession session, Collider exit, GameObject completePanel)
        {
            coop = session;
            panel = completePanel;
            vortex = PortalVortex.Find(exit);
            if (vortex)
            {
                centre = vortex.CenterWorld;
                normal = vortex.NormalWorld;
                halfH = vortex.HalfHeight;
            }
            else
            {
                var b = exit.bounds;
                centre = b.center + Vector3.up * 0.3f;
                normal = exit.transform.forward;
            }
            normal.y = 0f;
            normal = normal.sqrMagnitude > 1e-4f ? normal.normalized : Vector3.forward;

            GameFlow.CinematicPlaying = true;
            rig = coop.IsoActive ? null : coop.Split; // the Eclipse Isle keeps split screen in the isometric view
            cam = rig ? rig.EmberCamera : coop.View;
            camPos0 = cam.transform.position;
            camRot0 = cam.transform.rotation;
            size0 = cam.orthographicSize;
            fov0 = cam.fieldOfView;
            float d = Vector3.Dot(camPos0 - centre, normal);
            camSide = Mathf.Abs(d) > 0.01f ? Mathf.Sign(d) : 1f;
            if (rig)
            {
                rig.EmberView.Driving = false;
                rig.TideView.Driving = false;
            }
            else coop.CameraHeld = true;

            AddTraveler(coop.First, 0.1f, SoarColor, 1f);
            AddTraveler(coop.Second, 0.32f, SinkColor, -1f);
            StartCoroutine(Run());
        }

        void AddTraveler(PlayerCarry who, float begin, Color color, float spin)
        {
            if (!who) return;
            if (who.Held && who.Held.IsCarried) who.Held.Recall();
            var tr = new Traveler
            {
                t = who.transform,
                body = who.GetComponent<Rigidbody>(),
                start = who.transform.position,
                rot0 = who.transform.rotation,
                scale0 = who.transform.localScale,
                begin = begin,
                duration = 1.25f,
                spin = spin
            };
            float s = Vector3.Dot(tr.start - centre, normal);
            tr.side = Mathf.Abs(s) > 0.05f ? Mathf.Sign(s) : camSide;
            if (tr.body)
            {
                tr.wasKinematic = tr.body.isKinematic;
                tr.usedGravity = tr.body.useGravity;
                tr.body.linearVelocity = Vector3.zero;
                tr.body.angularVelocity = Vector3.zero;
                tr.body.isKinematic = true;
                tr.body.useGravity = false;
            }

            var glow = GlowMaterial(3f, color, 1.8f);
            tr.trail = who.gameObject.AddComponent<TrailRenderer>();
            tr.trail.sharedMaterial = glow;
            tr.trail.time = 0.5f;
            tr.trail.minVertexDistance = 0.04f;
            tr.trail.widthMultiplier = 0.55f;
            tr.trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.Lerp(color, Color.white, 0.3f), 0f), new GradientColorKey(color, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            tr.trail.colorGradient = g;
            tr.trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.trail.emitting = false;
            travelers.Add(tr);
        }

        Material GlowMaterial(float mode, Color color, float intensity)
        {
            var asset = Resources.Load<Material>("PortalFx/PortalGlow");
            var m = asset ? new Material(asset) : new Material(Shader.Find("SkyIsle/Portal Glow"));
            m.SetFloat("_Mode", mode);
            m.SetColor("_Color", color);
            m.SetFloat("_Intensity", intensity);
            temp.Add(m);
            return m;
        }

        IEnumerator Run()
        {
            if (vortex) vortex.Surge = 1f;
            GameAudio.Play("wake.whoosh");
            StartCoroutine(HideHud());

            // The kids are pulled in (driven in Update); wait for both.
            while (travelers.Exists(t => !t.inside)) yield return null;

            // Flare.
            if (vortex) vortex.Burst(140, 1.7f);
            GameAudio.Play("glass.ready");
            StartCoroutine(Shockwave());
            yield return Wait(0.2f);

            // Iris into the portal's own dimension.
            var hudCanvas = GameHUD.Instance ? GameHUD.Instance.GetComponentInParent<Canvas>() : null;
            int order = hudCanvas ? hudCanvas.rootCanvas.sortingOrder - 1 : -1;
            var tunnel = PortalTunnel.Create(vortex ? vortex.Palette : PortalPalette.ForScene(gameObject.scene.name), order);
            Vector3 vp = cam.WorldToViewportPoint(centre);
            Vector2 from = vp.z > 0f ? new Vector2(Mathf.Clamp01(vp.x), Mathf.Clamp01(vp.y)) : new Vector2(0.5f, 0.5f);
            yield return tunnel.OpenFrom(from, 1.0f);

            // The last stage: no card — the tunnel rushes on into the ending story.
            var finalCard = panel ? panel.GetComponent<StageCompletePanel>() : null;
            bool lastStage = (finalCard && finalCard.isFinal) || GameFlow.CurrentStage == GameFlow.StageScenes.Length;
            if (lastStage && StoryIntroPlayer.EndingAvailable)
            {
                GameFlow.CinematicPlaying = false;
                if (GameHUD.Instance) GameHUD.Instance.OnStageComplete(finalCard); // progress + final-clear stinger
                yield return Wait(1.1f);
                tunnel.FlashTo(StoryIntroPlayer.EndingSceneName);
                yield break;
            }

            // The stage-clear card appears inside the tunnel.
            GameFlow.CinematicPlaying = false;
            if (panel)
            {
                if (panel.TryGetComponent<Image>(out var backdrop))
                {
                    var c = backdrop.color;
                    backdrop.color = new Color(c.r, c.g, c.b, Mathf.Min(c.a, 0.18f));
                }
                panel.SetActive(true);
            }
            else if (GameHUD.Instance) GameHUD.Instance.OnStageComplete(null);
        }

        IEnumerator HideHud()
        {
            var groups = new List<CanvasGroup>();
            var hud = GameHUD.Instance;
            var ownCanvas = hud ? hud.GetComponentInParent<Canvas>() : null;
            var hudCanvas = ownCanvas ? ownCanvas.rootCanvas : null;
            // Everything on screen except the stage-clear card(s) fades away (split-screen moves
            // ability cards between canvases, so go through every canvas's own children).
            var keep = new List<Transform>();
            foreach (var go in new[] { panel, hud ? hud.stageCompletePanel : null, hud ? hud.finalCompletePanel : null })
                if (go) keep.Add(go.transform);
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            {
                if (c.gameObject.scene != gameObject.scene) continue;
                if (c.isRootCanvas && c != hudCanvas && !keep.Exists(k => k.IsChildOf(c.transform))) { groups.Add(Group(c.gameObject)); continue; }
                foreach (Transform child in c.transform)
                {
                    if (keep.Exists(k => k == child || k.IsChildOf(child) || child.IsChildOf(k))) continue;
                    if (child.GetComponent<Canvas>()) continue; // handled as its own canvas
                    var g = Group(child.gameObject);
                    if (!groups.Contains(g)) groups.Add(g);
                }
            }
            float t = 0f;
            var start = groups.ConvertAll(g => g.alpha);
            while (t < 0.45f)
            {
                t += Time.unscaledDeltaTime;
                float k = 1f - Mathf.SmoothStep(0f, 1f, t / 0.45f);
                for (int i = 0; i < groups.Count; i++) if (groups[i]) groups[i].alpha = start[i] * k;
                yield return null;
            }
            foreach (var g in groups) if (g) { g.alpha = 0f; g.blocksRaycasts = false; }
        }

        static CanvasGroup Group(GameObject go)
        {
            var g = go.GetComponent<CanvasGroup>();
            return g ? g : go.AddComponent<CanvasGroup>();
        }

        IEnumerator Shockwave()
        {
            var go = new GameObject("PortalShockwave");
            var mf = go.AddComponent<MeshFilter>();
            var mesh = new Mesh { name = "ShockQuad" };
            mesh.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            mf.sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            var m = GlowMaterial(2f, vortex ? vortex.Palette.rim : Color.white, 1.4f);
            m.SetFloat("_Ring", 0.82f);
            m.SetFloat("_Width", 0.05f);
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.SetPositionAndRotation(centre, Quaternion.LookRotation(normal));

            // A second, flat ring that rolls out across the ground.
            var ground = Instantiate(go);
            var gm = GlowMaterial(2f, vortex ? vortex.Palette.mid : Color.white, 2f);
            gm.SetFloat("_Ring", 0.82f);
            gm.SetFloat("_Width", 0.04f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = gm;
            Vector3 floor = centre - Vector3.up * (halfH * 0.95f);
            ground.transform.SetPositionAndRotation(floor + Vector3.up * 0.05f, Quaternion.LookRotation(Vector3.up));

            float t = 0f;
            const float Seconds = 0.8f;
            while (t < Seconds)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / Seconds);
                float e = 1f - Mathf.Pow(1f - k, 3f);
                go.transform.localScale = Vector3.one * Mathf.Lerp(halfH * 1.4f, halfH * 7f, e);
                ground.transform.localScale = Vector3.one * Mathf.Lerp(1f, 14f, e);
                m.SetFloat("_Intensity", 1.4f * (1f - k));
                gm.SetFloat("_Intensity", 1.6f * (1f - k));
                yield return null;
            }
            Destroy(go);
            Destroy(ground);
            Destroy(mesh);
        }

        static IEnumerator Wait(float seconds)
        {
            float end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end) yield return null;
        }

        void Update()
        {
            clock += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            foreach (var tr in travelers) Pull(tr);
        }

        void Pull(Traveler tr)
        {
            if (!tr.t || tr.inside) return;
            float k = Mathf.Clamp01((clock - tr.begin) / tr.duration);
            if (k <= 0f) return;
            if (tr.trail && !tr.trail.emitting && k > 0.12f) tr.trail.emitting = true;

            float e = k * k * (3f - 2f * k);
            Vector3 right = Vector3.Cross(Vector3.up, normal).normalized;
            Vector3 lift = tr.start + Vector3.up * 1.0f;
            Vector3 front = centre + normal * tr.side * 1.3f + Vector3.up * 0.1f;
            Vector3 end = centre - normal * tr.side * 0.15f;
            Vector3 pos = Bezier(tr.start, lift, front, end, e);
            float ang = e * Mathf.PI * 2.6f * tr.spin;
            float radius = 0.45f * Mathf.Sin(e * Mathf.PI);
            pos += (right * Mathf.Cos(ang) + Vector3.up * Mathf.Sin(ang)) * radius;

            tr.t.position = pos;
            if (tr.body) tr.body.position = pos;
            tr.t.rotation = tr.rot0 * Quaternion.Euler(0f, 1000f * e * e * tr.spin, 0f);
            float shrink = Mathf.Lerp(1f, 0.06f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, k)));
            tr.t.localScale = tr.scale0 * shrink;
            if (vortex) vortex.Pulse(0.25f * k);

            if (k >= 1f)
            {
                tr.inside = true;
                foreach (var r in tr.t.GetComponentsInChildren<Renderer>())
                    if (!(r is TrailRenderer)) r.enabled = false;
                tr.t.localScale = tr.scale0 * 0.0001f;
                if (tr.trail) tr.trail.emitting = false;
                if (vortex) vortex.Burst(45, 1.1f);
                GameAudio.PlayAt("vine.pop", centre);
            }
        }

        void LateUpdate()
        {
            if (!cam) return;
            float t = clock;
            if (rig)
            {
                rig.SetSplit(1f - Mathf.SmoothStep(0f, 1f, t / 0.9f));
                Front(4.4f, out Vector3 fp, out Quaternion fr);
                Vector3 pos;
                Quaternion rot;
                if (t < 1.3f)
                {
                    float e = Mathf.SmoothStep(0f, 1f, t / 1.3f);
                    pos = Vector3.Lerp(camPos0, fp, e);
                    rot = Quaternion.Slerp(camRot0, fr, e);
                }
                else
                {
                    float k = Mathf.Clamp01((t - 1.3f) / 1.3f);
                    Front(Mathf.Lerp(4.4f, 0.5f, k * k * k), out pos, out rot);
                }
                cam.transform.SetPositionAndRotation(pos, rot);
                cam.fieldOfView = Mathf.Lerp(fov0, 72f, Mathf.SmoothStep(0f, 1f, t / 2.6f));
            }
            else
            {
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 1.8f));
                Vector3 target = centre - cam.transform.forward * coop.IsoDistance;
                cam.transform.SetPositionAndRotation(Vector3.Lerp(camPos0, target, e), camRot0);
                float near = halfH * 1.25f;
                float size = Mathf.Lerp(size0, near, e);
                if (t > 1.6f) size = Mathf.Lerp(near, halfH * 0.8f, Mathf.Pow(Mathf.Clamp01((t - 1.6f) / 1.1f), 2.2f));
                cam.orthographicSize = size;
            }
        }

        void Front(float distance, out Vector3 pos, out Quaternion rot)
        {
            pos = centre + normal * camSide * distance + Vector3.up * (0.25f + distance * 0.08f);
            rot = Quaternion.LookRotation(centre - pos);
        }

        static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float u = 1f - t;
            return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
        }

        void OnDestroy()
        {
            Running = false;
            foreach (var m in temp) if (m) Destroy(m);
        }
    }
}
