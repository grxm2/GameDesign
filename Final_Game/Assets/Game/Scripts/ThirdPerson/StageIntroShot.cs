using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Opening shot of a stage, the second half of the one-take transition from the menu.
    /// The camera bursts out of the cloud bank high behind the island, swoops down along one
    /// curve and lands exactly on the gameplay view:
    ///  - Isometric: the lens narrows on the way in and the perspective melts into the
    ///    orthographic view.
    ///  - Split screen: it lands behind both players, then the picture splits down the middle
    ///    and each half glides to its own player's shoulder.
    /// Space / Enter / Esc speeds it up. Players can't move until it ends.
    /// </summary>
    [DefaultExecutionOrder(300)] // after the third-person cameras have evaluated their poses
    public sealed class StageIntroShot : MonoBehaviour
    {
        const float FlightSeconds = 4.3f;
        const float SplitSeconds = 1.15f;
        const float IsoSettleSeconds = 0.75f;

        LocalCoopSession coop;
        SplitScreenRig rig;
        Camera cam;
        CanvasGroup hud;
        Vector3 startPos;
        Quaternion startRot;
        float clock, speed = 1f, startFov, originalFar;
        int phase;

        void Awake()
        {
            coop = GetComponent<LocalCoopSession>();
            rig = coop.Split;
            cam = coop.View;
            GameFlow.CinematicPlaying = true;

            hud = GetComponent<CanvasGroup>();
            if (!hud) hud = gameObject.AddComponent<CanvasGroup>();
            hud.alpha = 0f;

            originalFar = cam.farClipPlane;
            cam.farClipPlane = Mathf.Max(originalFar, 320f);
            if (rig)
            {
                rig.EmberView.Driving = false;
                rig.TideView.Driving = false;
                rig.SetSplit(0f);
                startFov = 66f;
            }
            else
            {
                coop.CameraHeld = true;
                cam.orthographic = false;
                startFov = 60f;
            }
            cam.fieldOfView = startFov;

            // Start high up and far behind the landing pose, flying level into the island.
            EndPose(out Vector3 endPos, out Quaternion endRot, out _);
            Vector3 flat = Flat(endRot * Vector3.forward);
            startPos = endPos - flat * 64f + Vector3.up * 30f;
            startRot = Quaternion.LookRotation(flat) * Quaternion.Euler(4f, 0f, 0f);
            cam.transform.SetPositionAndRotation(startPos, startRot);

            if (SkyDiveTransition.Active) SkyDiveTransition.Active.Reveal(1.8f);
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        /// <summary>Landing pose of the flight; focal = distance to the point it looks at.</summary>
        void EndPose(out Vector3 position, out Quaternion rotation, out float focal)
        {
            if (rig)
            {
                // One shared shot behind both players, wide enough for the two of them.
                Vector3 a = coop.First.transform.position, b = coop.Second.transform.position;
                Vector3 mid = (a + b) * 0.5f + Vector3.up * 1.1f;
                focal = 7.5f + Vector3.Distance(a, b) * 0.6f;
                rotation = Quaternion.Euler(20f, rig.StartYaw, 0f);
                position = mid - rotation * Vector3.forward * focal;
                return;
            }
            coop.IsoPose(out position, out rotation, out _);
            focal = coop.IsoDistance;
        }

        float IsoFov()
        {
            coop.IsoPose(out _, out _, out float size);
            return 2f * Mathf.Atan(size / Mathf.Max(1f, coop.IsoDistance)) * Mathf.Rad2Deg;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) ||
                Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Escape))
                speed = 4f;
        }

        void LateUpdate()
        {
            clock += Mathf.Min(Time.unscaledDeltaTime, 0.05f) * speed;
            if (phase == 0) Fly(Mathf.Clamp01(clock / FlightSeconds));
            else if (rig) SplitOpen(Mathf.Clamp01(clock / SplitSeconds));
            else IsoSettle(Mathf.Clamp01(clock / IsoSettleSeconds));
        }

        void Fly(float t)
        {
            EndPose(out Vector3 endPos, out Quaternion endRot, out float focal);
            Vector3 endFwd = endRot * Vector3.forward;
            Vector3 flat = Flat(endFwd);

            // Already flying fast out of the clouds, braking into the landing.
            float u = 1f - Mathf.Pow(1f - t, 2.3f);
            Vector3 p1 = startPos + flat * 30f - Vector3.up * 2f;
            Vector3 p2 = endPos - endFwd * 18f + Vector3.up * 5f;
            Vector3 pos = Bezier(startPos, p1, p2, endPos, u);

            Vector3 focus = endPos + endFwd * focal;
            Quaternion look = Quaternion.LookRotation(focus - pos);
            Quaternion rot = Quaternion.Slerp(startRot, look, Mathf.SmoothStep(0f, 1f, t / 0.55f));
            rot = Quaternion.Slerp(rot, endRot, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1f, t)));
            cam.transform.SetPositionAndRotation(pos, rot);

            float endFov = rig ? SplitScreenRig.FieldOfView : IsoFov();
            cam.fieldOfView = Mathf.Lerp(startFov, endFov, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 1f, t)));

            if (t >= 1f) { phase = 1; clock = 0f; }
        }

        void SplitOpen(float t)
        {
            float s = Mathf.SmoothStep(0f, 1f, t);
            EndPose(out Vector3 sharedPos, out Quaternion sharedRot, out _);
            rig.SetSplit(s);
            Glide(rig.EmberCamera, rig.EmberView, sharedPos, sharedRot, s);
            Glide(rig.TideCamera, rig.TideView, sharedPos, sharedRot, s);
            if (t >= 1f) Finish();
        }

        static void Glide(Camera c, ThirdPersonCamera view, Vector3 fromPos, Quaternion fromRot, float s)
        {
            c.transform.SetPositionAndRotation(
                Vector3.Lerp(fromPos, view.PosePosition, s),
                Quaternion.Slerp(fromRot, view.PoseRotation, s));
            c.fieldOfView = SplitScreenRig.FieldOfView;
        }

        void IsoSettle(float t)
        {
            coop.IsoPose(out Vector3 pos, out Quaternion rot, out float size);
            cam.transform.SetPositionAndRotation(pos, rot);
            // Melt the perspective lens into the orthographic one (same framing at the focus).
            float aspect = cam.aspect, near = cam.nearClipPlane, far = cam.farClipPlane;
            var persp = Matrix4x4.Perspective(IsoFov(), aspect, near, far);
            var ortho = Matrix4x4.Ortho(-size * aspect, size * aspect, -size, size, near, far);
            float k = t * t * (3f - 2f * t);
            var m = new Matrix4x4();
            for (int i = 0; i < 16; i++) m[i] = Mathf.Lerp(persp[i], ortho[i], Mathf.Pow(k, 3f));
            cam.projectionMatrix = m;
            if (t >= 1f) Finish();
        }

        void Finish()
        {
            cam.farClipPlane = rig ? Mathf.Max(originalFar, 260f) : originalFar;
            if (rig)
            {
                rig.SetSplit(1f);
                rig.EmberView.Driving = true;
                rig.TideView.Driving = true;
            }
            else
            {
                cam.ResetProjectionMatrix();
                cam.orthographic = true;
                coop.CameraHeld = false;
            }
            hud.alpha = 1f;
            GameFlow.CinematicPlaying = false;
            Destroy(this);
        }

        void OnDestroy()
        {
            // Leaving mid-shot (restart / menu) must never leave the game locked.
            GameFlow.CinematicPlaying = false;
            if (hud) hud.alpha = 1f;
        }

        static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float u = 1f - t;
            return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
        }
    }
}
