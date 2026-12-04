using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>Owns the gameplay handoff between the shared view and the two shoulder cameras.</summary>
    [DefaultExecutionOrder(290)] // after both shoulder poses, before other shots
    public sealed class GameplayViewSwitch : MonoBehaviour
    {
        const float RiseSeconds = 1.85f, MeltSeconds = 0.65f;
        const float UnmeltSeconds = 0.5f, DropSeconds = 1.25f, SplitSeconds = 1.0f;
        const float ManualSpeed = 2.35f;
        const float FadeSeconds = 0.15f;

        enum State { Split, ToIso, Iso, ToSplit }
        State state;
        LocalCoopSession coop;
        EclipseIsoView eclipse;
        SplitScreenRig rig;
        Camera cam;
        ViewMode preferred;
        float clock, speed;
        Vector3 fromFocus;
        Quaternion sharedRot, fromRot;
        float fromFov, fromDistance, sharedFocal;
        Image fade;
        float fadeTime;
        bool fadeToIso;
        float? fadeYaw;

        internal string Phase => state.ToString();
        internal bool Locked => eclipse && eclipse.CheckLock();
        internal bool Available => !GameFlow.CinematicPlaying && !PortalEntry.Running &&
            !PortalTunnel.Warping && !LoadingScreen.Busy && Time.timeScale > 0f;
        bool Transitioning => fade || state == State.ToIso || state == State.ToSplit;

        internal void Init(LocalCoopSession session)
        {
            coop = session;
            cam = session.View;
            preferred = GameFlow.Mode;
            state = session.IsoActive ? State.Iso : State.Split;
            eclipse = EclipseIsoView.TryAttach(session, this);
        }

        internal bool TryToggle()
        {
            if (!Available || Locked) return false;
            preferred = state == State.Iso ? ViewMode.SplitThirdPerson : ViewMode.Isometric;
            GameFlow.Mode = preferred;
            Begin(preferred == ViewMode.Isometric, false);
            return true;
        }

        void Update()
        {
            if (!eclipse || !Available) return;
            bool wantIso = Locked || preferred == ViewMode.Isometric;
            if (wantIso != (state == State.Iso)) Begin(wantIso, true);
        }

        void Begin(bool toIso, bool crossing)
        {
            speed = crossing ? 1f : ManualSpeed;
            GameFlow.CinematicPlaying = true;
            float? yaw = crossing ? eclipse.ReturnYaw : (float?)null;
            if (ReduceMotion())
            {
                var cover = new GameObject("View Change Fade", typeof(RectTransform));
                var rect = (RectTransform)cover.transform;
                rect.SetParent(transform, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                fade = cover.AddComponent<Image>();
                fade.raycastTarget = false;
                fade.color = new Color32(44, 31, 57, 0);
                fadeTime = 0f;
                fadeToIso = toIso;
                fadeYaw = yaw;
                return;
            }
            BeginCamera(toIso, yaw);
        }

        void BeginCamera(bool toIso, float? yaw)
        {
            if (toIso)
            {
                rig = coop.Split;
                BeginToIso();
            }
            else BeginToSplit(yaw);
        }

        static bool ReduceMotion()
        {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            const uint getClientAreaAnimation = 0x1042;
            return SystemParametersInfo(getClientAreaAnimation, 0, out int animationsEnabled, 0) && animationsEnabled == 0;
#else
            return false;
#endif
        }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
        static extern bool SystemParametersInfo(uint action, uint param, out int value, uint flags);
#endif

        // ------------------------------------------------------------------ split -> isometric

        void BeginToIso()
        {
            state = State.ToIso;
            clock = 0f;
            rig.EmberView.Driving = false;
            rig.TideView.Driving = false;
            fromRot = cam.transform.rotation;
            fromDistance = Mathf.Max(1f, Vector3.Distance(cam.transform.position, rig.EmberView.FocusPoint));
            fromFocus = cam.transform.position + cam.transform.forward * fromDistance;
            fromFov = cam.fieldOfView;
            cam.orthographic = false;
            coop.IsoActive = true;
            coop.CameraHeld = true;
            coop.SnapIso();
            GameAudio.Play("wake.whoosh");
        }

        void ToIso(float t)
        {
            // 1. The halves close into Ember's picture while the camera cranes up over the isle.
            rig.SetSplit(1f - Smooth(t / (RiseSeconds * 0.38f)));
            coop.IsoPose(out Vector3 isoPos, out Quaternion isoRot, out float size);
            Vector3 focus = isoPos + isoRot * Vector3.forward * coop.IsoDistance;
            float isoFov = Fov(size);
            float u = Mathf.Clamp01(t / RiseSeconds);
            if (u < 1f)
            {
                // Crane: the look point, the angle, the distance and the framed height all move evenly.
                cam.ResetProjectionMatrix();
                Crane(fromFocus, fromRot, fromDistance, Height(fromDistance, fromFov), focus, isoRot, coop.IsoDistance, 2f * size, Smoother(u));
                return;
            }
            cam.transform.SetPositionAndRotation(isoPos, isoRot);
            // 2. The lens melts into the orthographic view (same framing at the players).
            float m = Mathf.Clamp01((t - RiseSeconds) / MeltSeconds);
            cam.projectionMatrix = Blend(isoFov, size, Smoother(m));
            if (m < 1f) return;

            cam.ResetProjectionMatrix();
            cam.orthographic = true;
            cam.orthographicSize = size;
            foreach (var p in new[] { coop.First, coop.Second })
            {
                p.Movement.TankControls = false;
                p.Movement.ViewYaw = 0f; // the isometric view steers by the world axes
            }
            // The third-person cameras would write their yaw into the players' steering.
            rig.EmberView.enabled = false;
            rig.TideView.enabled = false;
            coop.CameraHeld = false;
            if (GameHUD.Instance) GameHUD.Instance.RefreshViewLayout();
            state = State.Iso;
            if (!fade) GameFlow.CinematicPlaying = false;
        }

        // ------------------------------------------------------------------ isometric -> split

        void BeginToSplit(float? crossingYaw)
        {
            state = State.ToSplit;
            rig = coop.EnsureSplitRig();
            clock = 0f;
            coop.CameraHeld = true;
            cam.nearClipPlane = rig.TideCamera.nearClipPlane;
            cam.farClipPlane = rig.TideCamera.farClipPlane;
            cam.orthographic = false;

            float yaw = crossingYaw ?? rig.StartYaw;
            PrepareShoulder(coop.First.Movement, rig.EmberView, crossingYaw ?? coop.First.Movement.Facing);
            PrepareShoulder(coop.Second.Movement, rig.TideView, crossingYaw ?? coop.Second.Movement.Facing);
            Vector3 a = coop.First.transform.position, b = coop.Second.transform.position;
            sharedFocal = 7.5f + Vector3.Distance(a, b) * 0.6f;
            sharedRot = Quaternion.Euler(20f, yaw, 0f);
            GameAudio.Play("wake.whoosh");
        }

        static void PrepareShoulder(TravelerMovement movement, ThirdPersonCamera view, float yaw)
        {
            movement.TankControls = true;
            movement.Facing = yaw;
            movement.ViewYaw = yaw;
            view.FaceYaw(yaw);
            view.Snap();
            view.Driving = false;
            view.enabled = true;
        }

        void ToSplit(float t)
        {
            coop.IsoPose(out Vector3 isoPos, out Quaternion isoRot, out float size);
            float isoFov = Fov(size);
            Vector3 a = coop.First.transform.position, b = coop.Second.transform.position;
            Vector3 mid = (a + b) * 0.5f + Vector3.up * 1.1f;
            Vector3 target = mid - sharedRot * Vector3.forward * sharedFocal;

            if (t < UnmeltSeconds)
            {
                // 1. The orthographic view gains its depth back.
                cam.transform.SetPositionAndRotation(isoPos, isoRot);
                float m = 1f - t / UnmeltSeconds;
                cam.projectionMatrix = Blend(isoFov, size, Smoother(m));
                return;
            }
            if (t < UnmeltSeconds + DropSeconds)
            {
                // 2. It swoops down behind both players.
                cam.ResetProjectionMatrix();
                float u = (t - UnmeltSeconds) / DropSeconds;
                Vector3 focus = isoPos + isoRot * Vector3.forward * coop.IsoDistance;
                Crane(focus, isoRot, coop.IsoDistance, 2f * size, mid, sharedRot, sharedFocal, Height(sharedFocal, SplitScreenRig.FieldOfView), Smoother(u));
                return;
            }
            // 3. The picture splits and each half glides to its own player's shoulder.
            float s = Smooth((t - UnmeltSeconds - DropSeconds) / SplitSeconds);
            rig.SetSplit(s);
            Glide(rig.EmberCamera, rig.EmberView, target, sharedRot, s);
            Glide(rig.TideCamera, rig.TideView, target, sharedRot, s);
            if (s < 1f) return;

            rig.SetSplit(1f);
            rig.EmberView.Driving = true;
            rig.TideView.Driving = true;
            coop.IsoActive = false;
            coop.CameraHeld = false;
            if (GameHUD.Instance) GameHUD.Instance.RefreshViewLayout();
            state = State.Split;
            if (!fade) GameFlow.CinematicPlaying = false;
        }

        static void Glide(Camera c, ThirdPersonCamera view, Vector3 fromPos, Quaternion fromRot, float s)
        {
            c.ResetProjectionMatrix();
            c.orthographic = false;
            c.transform.SetPositionAndRotation(Vector3.Lerp(fromPos, view.PosePosition, s), Quaternion.Slerp(fromRot, view.PoseRotation, s));
            c.fieldOfView = SplitScreenRig.FieldOfView;
        }

        // ------------------------------------------------------------------

        void LateUpdate()
        {
            if (!Transitioning) return;
            if (Time.timeScale == 0f) return;
            if (fade)
            {
                AdvanceFade();
                return;
            }
            clock += Mathf.Min(Time.deltaTime, 0.05f) * speed;
            if (state == State.ToIso) ToIso(clock);
            else ToSplit(clock);
        }

        void AdvanceFade()
        {
            float previous = fadeTime;
            fadeTime += Mathf.Min(Time.deltaTime, 0.05f);
            if (previous < FadeSeconds && fadeTime >= FadeSeconds)
            {
                fadeTime = FadeSeconds;
                BeginCamera(fadeToIso, fadeYaw);
                if (fadeToIso)
                    ToIso(RiseSeconds + MeltSeconds + 1f);
                else
                {
                    rig.EmberView.Evaluate(out _, out _);
                    rig.TideView.Evaluate(out _, out _);
                    ToSplit(UnmeltSeconds + DropSeconds + SplitSeconds + 1f);
                }
            }
            Color tint = fade.color;
            tint.a = Smooth(1f - Mathf.Abs(fadeTime / FadeSeconds - 1f));
            fade.color = tint;
            if (fadeTime < 2f * FadeSeconds) return;
            Destroy(fade.gameObject);
            fade = null;
            GameFlow.CinematicPlaying = false;
        }

        /// <summary>Camera at <paramref name="e"/> between two framings (look point, angle, distance, framed height).</summary>
        void Crane(Vector3 focusA, Quaternion rotA, float distA, float heightA, Vector3 focusB, Quaternion rotB, float distB, float heightB, float e)
        {
            Vector3 focus = Vector3.Lerp(focusA, focusB, e);
            Quaternion rot = Quaternion.Slerp(rotA, rotB, e);
            float dist = Mathf.Exp(Mathf.Lerp(Mathf.Log(distA), Mathf.Log(distB), e));
            float height = Mathf.Exp(Mathf.Lerp(Mathf.Log(heightA), Mathf.Log(heightB), e));
            cam.transform.SetPositionAndRotation(focus - rot * Vector3.forward * dist, rot);
            cam.fieldOfView = 2f * Mathf.Atan(height * 0.5f / dist) * Mathf.Rad2Deg;
        }

        static float Height(float distance, float fov) => 2f * distance * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);

        static float Smoother(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        float Fov(float size) => 2f * Mathf.Atan(size / Mathf.Max(1f, coop.IsoDistance)) * Mathf.Rad2Deg;

        Matrix4x4 Blend(float fov, float size, float k)
        {
            float aspect = cam.aspect, near = cam.nearClipPlane, far = cam.farClipPlane;
            var persp = Matrix4x4.Perspective(fov, aspect, near, far);
            var ortho = Matrix4x4.Ortho(-size * aspect, size * aspect, -size, size, near, far);
            var m = new Matrix4x4();
            // Match both projections' homogeneous scale at the players so the lens blends evenly.
            for (int i = 0; i < 16; i++) m[i] = Mathf.Lerp(persp[i] / coop.IsoDistance, ortho[i], k);
            return m;
        }

        static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        void OnDestroy()
        {
            if (Transitioning) GameFlow.CinematicPlaying = false;
        }
    }
}
