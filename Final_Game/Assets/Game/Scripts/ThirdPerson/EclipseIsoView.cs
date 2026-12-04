using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Split screen only: the Eclipse Isle (Stage 3) is played in the shared isometric view, where both
    /// kids can see the orrery, the moon wheel, the balance pan and the dial above the waygate at once.
    ///
    /// A player stepping onto the star bridge starts the change: the two halves close into one picture,
    /// the camera cranes up and swings round over the isle, the lens narrows and the perspective melts
    /// into the orthographic view; controls switch to world axes. Both walking back off the bridge plays
    /// it in reverse and the picture splits again behind them.
    /// Added at runtime by <see cref="LocalCoopSession"/> when the stage has an <see cref="EclipseOrrery"/>.
    /// </summary>
    [DefaultExecutionOrder(300)] // after the session and the third-person cameras
    public sealed class EclipseIsoView : MonoBehaviour
    {
        const float RiseSeconds = 1.85f, MeltSeconds = 0.65f;
        const float UnmeltSeconds = 0.5f, DropSeconds = 1.25f, SplitSeconds = 1.0f;
        const float EnterPast = 1.0f;   // metres onto the bridge from its near end
        const float LeavePast = 1.2f;   // metres back off the bridge onto the islet

        enum State { Split, ToIso, Iso, ToSplit }

        LocalCoopSession coop;
        SplitScreenRig rig;
        Camera cam;
        Transform bridge, orrery;
        Vector3 axis;
        float halfLength = 3f;
        bool measured;

        State state = State.Split;
        public string Phase => state.ToString();
        public Transform Bridge => bridge;
        public Vector3 Axis => axis;
        float clock;
        Vector3 fromFocus;
        Quaternion sharedRot, fromRot;
        float fromFov, sharedFocal;

        internal static void TryAttach(LocalCoopSession session)
        {
            var o = FindAnyObjectByType<EclipseOrrery>(FindObjectsInactive.Include);
            if (!o) return;
            var b = FindNamed(o.transform.root, "StarBridge");
            if (!b) return;
            var view = session.gameObject.AddComponent<EclipseIsoView>();
            view.coop = session;
            view.rig = session.Split;
            view.cam = session.View;
            view.orrery = o.transform;
            view.bridge = b;
            Vector3 d = o.transform.position - b.position;
            d.y = 0f;
            view.axis = d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward;
        }

        static Transform FindNamed(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var f = FindNamed(root.GetChild(i), name);
                if (f) return f;
            }
            return null;
        }

        /// <summary>Metres along the bridge (0 = its middle, + towards the isle) for a player standing on it or beyond.</summary>
        float Along(Transform who, out bool grounded)
        {
            Vector3 p = who.position;
            grounded = p.y > bridge.position.y - 3f; // falling off does not count
            Vector3 d = p - bridge.position;
            return Vector3.Dot(new Vector3(d.x, 0f, d.z), axis);
        }

        void Measure()
        {
            if (measured || !bridge.gameObject.activeInHierarchy) return;
            // The walkable deck (its renderers are mostly reveal effects with loose bounds).
            float len = 0f;
            foreach (var c in bridge.GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger || !c.enabled) continue;
                Bounds b = c.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, ((i & 4) >> 1) - 1));
                    Vector3 d = corner - bridge.position;
                    len = Mathf.Max(len, Mathf.Abs(d.x * axis.x + d.z * axis.z));
                }
            }
            if (len > 0.5f && len < 15f) halfLength = len;
            measured = true;
        }

        void Update()
        {
            if (state != State.Split && state != State.Iso) return;
            if (Time.timeScale == 0f || PortalEntry.Running || GameFlow.CinematicPlaying || !coop.First || !coop.Second) return;
            Measure();
            float a = Along(coop.First.transform, out bool ga);
            float b = Along(coop.Second.transform, out bool gb);
            if (state == State.Split)
            {
                float enter = -halfLength + EnterPast;
                if ((ga && a > enter) || (gb && b > enter)) BeginToIso();
            }
            else
            {
                float leave = -halfLength - LeavePast;
                if (a < leave && b < leave) BeginToSplit();
            }
        }

        // ------------------------------------------------------------------ split -> isometric

        void BeginToIso()
        {
            state = State.ToIso;
            clock = 0f;
            GameFlow.CinematicPlaying = true;
            rig.EmberView.Driving = false;
            rig.TideView.Driving = false;
            fromRot = cam.transform.rotation;
            fromFocus = cam.transform.position + cam.transform.forward * FromDistance;
            fromFov = cam.fieldOfView;
            cam.orthographic = false;
            coop.IsoOverride = true;
            coop.CameraHeld = true;
            coop.SnapIso();
            GameAudio.Play("wake.whoosh");
        }

        void ToIso(float t)
        {
            // 1. The halves close into Ember's picture while the camera cranes up over the isle.
            rig.SetSplit(1f - Smooth(t / 0.7f));
            coop.IsoPose(out Vector3 isoPos, out Quaternion isoRot, out float size);
            Vector3 focus = isoPos + isoRot * Vector3.forward * coop.IsoDistance;
            float isoFov = Fov(size);
            float u = Mathf.Clamp01(t / RiseSeconds);
            if (u < 1f)
            {
                // Crane: the look point, the angle, the distance and the framed height all move evenly.
                cam.ResetProjectionMatrix();
                Crane(fromFocus, fromRot, FromDistance, Height(FromDistance, fromFov), focus, isoRot, coop.IsoDistance, 2f * size, Smoother(u));
                return;
            }
            cam.transform.SetPositionAndRotation(isoPos, isoRot);
            // 2. The lens melts into the orthographic view (same framing at the players).
            float m = Mathf.Clamp01((t - RiseSeconds) / MeltSeconds);
            cam.projectionMatrix = Blend(isoFov, size, Mathf.Pow(Smooth(m), 3f));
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
            if (GameHUD.Instance) GameHUD.Instance.SetControlsText(GameHUD.IsoControlsText);
            GameFlow.CinematicPlaying = false;
            state = State.Iso;
        }

        // ------------------------------------------------------------------ isometric -> split

        void BeginToSplit()
        {
            state = State.ToSplit;
            clock = 0f;
            GameFlow.CinematicPlaying = true;
            coop.CameraHeld = true;
            cam.orthographic = false;

            // Back over the bridge: both face the islet with the cameras behind them.
            float yaw = Mathf.Atan2(-axis.x, -axis.z) * Mathf.Rad2Deg;
            foreach (var p in new[] { coop.First, coop.Second })
            {
                p.Movement.TankControls = true;
                p.Movement.Facing = yaw;
                p.Movement.ViewYaw = yaw;
            }
            foreach (var v in new[] { rig.EmberView, rig.TideView })
            {
                v.FaceYaw(yaw);
                v.Snap();
                v.Driving = false;
                v.enabled = true;
            }
            Vector3 a = coop.First.transform.position, b = coop.Second.transform.position;
            sharedFocal = 7.5f + Vector3.Distance(a, b) * 0.6f;
            sharedRot = Quaternion.Euler(20f, yaw, 0f);
            GameAudio.Play("wake.whoosh");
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
                cam.projectionMatrix = Blend(isoFov, size, Mathf.Pow(Smooth(m), 3f));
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
            coop.IsoOverride = false;
            coop.CameraHeld = false;
            if (GameHUD.Instance) GameHUD.Instance.SetControlsText(SplitScreenRig.ControlsText);
            GameFlow.CinematicPlaying = false;
            state = State.Split;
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
            if (state != State.ToIso && state != State.ToSplit) return;
            if (Time.timeScale == 0f) return;
            clock += Mathf.Min(Time.deltaTime, 0.05f);
            if (state == State.ToIso) ToIso(clock);
            else ToSplit(clock);
        }

        const float FromDistance = 7f; // the over-the-shoulder camera's distance to its player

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
            for (int i = 0; i < 16; i++) m[i] = Mathf.Lerp(persp[i], ortho[i], k);
            return m;
        }

        static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        void OnDestroy()
        {
            if (state == State.ToIso || state == State.ToSplit) GameFlow.CinematicPlaying = false;
        }
    }
}
