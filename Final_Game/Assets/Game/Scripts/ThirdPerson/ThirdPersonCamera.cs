using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Over-the-shoulder orbit camera for one player (split-screen mode, also the menu previews).
    /// Keyboard friendly: it drifts in behind the direction the player walks, two keys swing it
    /// around by hand, and it pulls in instead of clipping through islands and walls.
    /// Writes its yaw into <see cref="TravelerMovement.ViewYaw"/> so movement is camera-relative.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        public Transform target;
        public KeyCode orbitLeft = KeyCode.None, orbitRight = KeyCode.None;

        [Header("Framing")]
        public float distance = 6.4f;
        public float pitch = 17f;
        [Tooltip("Pivot height above the target's origin, scaled with the target.")]
        public float pivotHeight = 1.05f;
        public float fieldOfView = 58f;

        [Header("Feel")]
        public float orbitSpeed = 150f;
        [Tooltip("How quickly the camera swings in behind the walking direction.")]
        public float followRate = 1.5f;
        [Tooltip("Also swing behind a target that walks towards the camera (menu puppets).")]
        public bool followAnyDirection;

        /// <summary>When false the camera only tracks (pose is still evaluated for cinematics).</summary>
        public bool Driving { get; set; } = true;
        public float Yaw => yaw;
        internal Vector3 FocusPoint => pivot;

        TravelerMovement mover;
        Rigidbody body;
        Camera cam;
        float yaw, yawSpeed, manualTimer, currentDistance, distanceVelocity;
        Vector3 pivot, pivotVelocity, lastTarget;
        bool initialised;
        Rigidbody[] ignored = new Rigidbody[0];
        readonly RaycastHit[] hits = new RaycastHit[16];

        public void Init(Transform follow, float startYaw, KeyCode left, KeyCode right, params Rigidbody[] ignore)
        {
            target = follow;
            orbitLeft = left;
            orbitRight = right;
            yaw = startYaw;
            ignored = ignore ?? new Rigidbody[0];
            mover = follow ? follow.GetComponent<TravelerMovement>() : null;
            body = follow ? follow.GetComponent<Rigidbody>() : null;
            if (mover && mover.TankControls) yaw = mover.Facing;
            cam = GetComponent<Camera>();
            Snap();
        }

        /// <summary>Jump straight to the resting pose (after a teleport or at start).</summary>
        public void Snap()
        {
            if (!target) return;
            pivot = PivotPoint();
            pivotVelocity = Vector3.zero;
            lastTarget = target.position;
            currentDistance = WantedDistance();
            distanceVelocity = 0f;
            initialised = true;
        }

        float Scale => target ? Mathf.Max(0.3f, target.lossyScale.y) : 1f;
        float WantedDistance() => distance * Mathf.Lerp(1f, Scale, 0.55f);
        Vector3 PivotPoint() => target.position + Vector3.up * (pivotHeight * Scale);

        void LateUpdate()
        {
            if (!target) return;
            Evaluate(out Vector3 position, out Quaternion rotation);
            if (!Driving) return;
            transform.SetPositionAndRotation(position, rotation);
            if (cam && !cam.orthographic) cam.fieldOfView = fieldOfView;
        }

        /// <summary>Advances the follow state one frame and returns where the camera wants to be.</summary>
        public void Evaluate(out Vector3 position, out Quaternion rotation)
        {
            if (!initialised) Snap();
            float dt = Time.deltaTime;
            Vector3 now = target.position;
            Vector3 moved = now - lastTarget;
            lastTarget = now;

            Vector3 wantedPivot = PivotPoint();
            if (moved.sqrMagnitude > 64f)
            {
                // Respawn / rally teleport: cut instead of sweeping across the map.
                pivot = wantedPivot;
                pivotVelocity = Vector3.zero;
            }
            else if (dt > 0f)
            {
                // Tight horizontally, softer vertically so jumps don't bounce the view.
                Vector3 flat = Vector3.SmoothDamp(new Vector3(pivot.x, 0f, pivot.z), new Vector3(wantedPivot.x, 0f, wantedPivot.z), ref pivotVelocity, 0.07f);
                float y = Mathf.Lerp(pivot.y, wantedPivot.y, 1f - Mathf.Exp(-6f * dt));
                pivot = new Vector3(flat.x, y, flat.z);
            }

            if (mover && mover.TankControls)
            {
                // Locked behind the character: it turns, the camera swings with it (it owns ViewYaw).
                if (dt > 0f) yaw = Mathf.LerpAngle(yaw, mover.Facing, 1f - Mathf.Exp(-9f * dt));
            }
            else
            {
                if (dt > 0f && Time.timeScale > 0f) Steer(moved, dt);
                if (mover) mover.ViewYaw = yaw;
            }

            Quaternion look = Quaternion.Euler(pitch, yaw, 0f);
            float wanted = Clearance(pivot, look, WantedDistance());
            // Pull in at once when something blocks the view, ease back out afterwards.
            currentDistance = wanted < currentDistance
                ? wanted
                : Mathf.SmoothDamp(currentDistance, wanted, ref distanceVelocity, 0.35f);
            position = pivot - look * Vector3.forward * currentDistance;
            rotation = look;
            PosePosition = position;
            PoseRotation = rotation;
        }

        /// <summary>The pose from the latest <see cref="Evaluate"/> (read by the opening shot).</summary>
        public Vector3 PosePosition { get; private set; }
        public Quaternion PoseRotation { get; private set; } = Quaternion.identity;

        void Steer(Vector3 moved, float dt)
        {
            // During the opening shot nobody steers and the view keeps the stage's facing.
            bool cinematic = GameFlow.CinematicPlaying;
            float input = 0f;
            if (!cinematic)
            {
                if (orbitLeft != KeyCode.None && Input.GetKey(orbitLeft)) input -= 1f;
                if (orbitRight != KeyCode.None && Input.GetKey(orbitRight)) input += 1f;
            }
            yawSpeed = Mathf.MoveTowards(yawSpeed, input * orbitSpeed, orbitSpeed * 6f * dt);
            yaw += yawSpeed * dt;
            if (input != 0f) manualTimer = 1.1f;
            else manualTimer -= dt;
            if (manualTimer > 0f || cinematic) return;

            // Auto-follow: swing in behind the walking direction, never towards the camera.
            Vector3 velocity = body ? body.linearVelocity : moved / dt;
            velocity.y = 0f;
            float speed = velocity.magnitude;
            if (speed < 0.6f) return;
            Vector3 dir = velocity / speed;
            Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            float along = Vector3.Dot(dir, forward);
            float weight = followAnyDirection ? 1f : Mathf.Clamp01(along * 1.2f + 0.25f);
            if (weight <= 0f) return;
            float heading = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float k = followRate * weight * Mathf.Clamp01(speed / 4f);
            yaw = Mathf.LerpAngle(yaw, heading, 1f - Mathf.Exp(-k * dt));
        }

        /// <summary>Distance the camera can back away from the pivot before hitting scenery.</summary>
        float Clearance(Vector3 from, Quaternion look, float wanted)
        {
            Vector3 back = -(look * Vector3.forward);
            int count = Physics.SphereCastNonAlloc(from, 0.28f, back, hits, wanted, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = wanted;
            for (int i = 0; i < count; i++)
            {
                var h = hits[i];
                if (h.distance <= 0f) continue;
                var rb = h.collider.attachedRigidbody;
                if (rb && (!rb.isKinematic || System.Array.IndexOf(ignored, rb) >= 0)) continue; // players, crates, balls
                if (h.distance < best) best = h.distance;
            }
            return Mathf.Max(1.1f * Mathf.Lerp(1f, Scale, 0.5f), best - 0.15f);
        }

        /// <summary>Turn so the camera looks the given way (used when a stage starts).</summary>
        public void FaceYaw(float value)
        {
            yaw = value;
            yawSpeed = 0f;
            manualTimer = 0f;
        }
    }
}
