using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Procedural walk in a "Fresh Animations" style: limbs snap between key poses (quick through
    /// the middle, a little hold at each end), the body pops up mid-stride and squashes down on
    /// every footfall, sways and twists into each step, leans with speed, squashes on landing and
    /// breathes while idle. Also triggers the grass bursts at each foot contact.
    /// </summary>
    public class TrailKeeper : MonoBehaviour
    {
        public Transform leftArm, rightArm, leftLeg, rightLeg;
        [Tooltip("Distance traveled per left-right stride, in world units.")]
        [Min(0.5f)] public float strideLength = 2.65f;
        [Tooltip("Maximum camera dip at foot contact, in world units. Set to zero for a steady camera.")]
        [Range(0f, 0.08f)] public float stepCameraDip = 0.012f;

        [Header("Fresh-style feel")]
        [Tooltip("Leg swing angle at each end of the stride.")]
        public float legSwing = 34f;
        public float armSwing = 46f;
        [Tooltip("How long limbs hold at each end of the swing. 1 = smooth sine, lower = snappier.")]
        [Range(0.2f, 1f)] public float snappiness = 0.45f;
        [Tooltip("Body pop height mid-stride.")]
        public float bobHeight = 0.075f;
        [Tooltip("Squash amount at each footfall.")]
        public float stepSquash = 0.06f;
        public float swayDegrees = 4.5f;
        public float twistDegrees = 6f;
        public float leanDegrees = 7f;
        public float landSquash = 0.16f;

        public Vector2 StepCameraOffset { get; private set; }

        public bool IsCarrying { get; set; }

        /// <summary>Extra forward somersault in degrees (set while flying off the mushroom seesaw).</summary>
        public float AirFlip { get; set; }

        /// <summary>Sound hooks (CharacterAudio): a foot touches down (foot, stride strength 0..1).</summary>
        public event System.Action<Transform, float> Footstep;
        /// <summary>Sound hook: landed after being airborne (seconds in the air).</summary>
        public event System.Action<float> Landed;

        GrassStepTrail grassTrail;
        Rigidbody motor;
        CanJump footing;
        TravelerMovement mover;
        Transform body;
        Vector3 previousPosition, restPosition, leftHip, rightHip, leftShoulder, rightShoulder, bodyScale;
        float phase, strength, heading, air, idleTime;
        float land, landVel, lean, prevSpeed;
        bool wasGrounded = true;

        void Awake()
        {
            grassTrail = GetComponent<GrassStepTrail>();
            motor = GetComponentInParent<Rigidbody>();
            footing = motor.GetComponent<CanJump>();
            mover = motor.GetComponent<TravelerMovement>();
            body = transform.Find("Traveler_Coat_Head");
            bodyScale = body ? body.localScale : Vector3.one;
            previousPosition = motor.transform.position;
            restPosition = transform.localPosition;
            leftHip = leftLeg.localPosition;
            rightHip = rightLeg.localPosition;
            leftShoulder = leftArm.localPosition;
            rightShoulder = rightArm.localPosition;
            heading = transform.eulerAngles.y;
        }

        static float Snap(float x, float p) => Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), p);

        void LateUpdate()
        {
            Vector3 position = motor.transform.position;
            Vector3 travel = Vector3.ProjectOnPlane(position - previousPosition, Vector3.up);
            previousPosition = position;
            if (Time.timeScale == 0f || travel.sqrMagnitude > 4f)
            {
                ResetPose();
                return;
            }
            float dt = Time.deltaTime;

            Vector3 velocity = Vector3.ProjectOnPlane(motor.linearVelocity, Vector3.up);
            float speed = velocity.magnitude;
            bool grounded = footing.TryGetGroundNormal(out _);
            bool walking = grounded && speed > 0.12f;
            if (mover && mover.TankControls)
                heading = Mathf.MoveTowardsAngle(heading, mover.Facing, 900f * dt); // backing up keeps facing forward
            else if (speed > 0.12f)
                heading = Mathf.MoveTowardsAngle(heading, Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg, 900f * dt);

            // Landing: squash spring + a burst of grass.
            if (grounded && !wasGrounded)
            {
                float impact = Mathf.Clamp01(air / 0.5f);
                landVel -= 6f + 10f * impact;
                if (grassTrail && grassTrail.isActiveAndEnabled) grassTrail.Burst(transform.position, Mathf.RoundToInt(6 + 8 * impact));
                Landed?.Invoke(air);
            }
            wasGrounded = grounded;
            air = grounded ? 0f : air + dt;
            landVel += (0f - land) * 260f * dt;
            landVel *= Mathf.Exp(-14f * dt);
            land += landVel * dt;

            float previousPhase = phase;
            if (walking)
                phase = Mathf.Repeat(phase + travel.magnitude / Mathf.Max(0.5f, strideLength), 1f);
            float targetStrength = walking ? Mathf.Clamp01(speed / 3f) : 0f;
            strength = Mathf.MoveTowards(strength, targetStrength, dt * (walking ? 9f : 7f));
            if (strength == 0f) phase = 0f;

            // Lean follows speed and leans harder when accelerating.
            float accel = (speed - prevSpeed) / Mathf.Max(dt, 0.0001f);
            prevSpeed = speed;
            float targetLean = grounded ? leanDegrees * strength + Mathf.Clamp(accel * 0.6f, -4f, 6f) : 0f;
            lean = Mathf.Lerp(lean, targetLean, 1f - Mathf.Exp(-12f * dt));

            float a = phase * Mathf.PI * 2f;
            float swing = Snap(Mathf.Cos(a), snappiness);          // -1..1, holds at the ends
            float stepWave = Mathf.Abs(Mathf.Sin(a));               // 0 at each footfall, 1 mid-stride
            float pop = Mathf.Pow(stepWave, 0.6f) * strength;        // sharp V at contact = "clicky" bounce
            float contact = Mathf.Pow(1f - stepWave, 6f) * strength; // spike at each footfall

            idleTime += dt;
            float idle = 1f - strength;
            float breathe = Mathf.Sin(idleTime * 2.4f) * idle;

            // Root: pop up mid-stride, sway towards the planted foot, twist with the hips.
            float bob = bobHeight * pop;
            Quaternion facing = Quaternion.Euler(0f, heading, 0f);
            transform.localPosition = restPosition + facing * new Vector3(0.03f * swing * strength, bob, 0f);
            float twist = -twistDegrees * swing * strength;
            float sway = -swayDegrees * swing * strength;
            if (AirFlip != 0f)
            {
                // somersault around the body's middle, not the feet
                Vector3 mid = Vector3.up * 0.9f;
                transform.rotation = facing * Quaternion.Euler(lean + AirFlip, twist, sway);
                transform.localPosition += mid - transform.localRotation * mid;
            }
            else transform.rotation = facing * Quaternion.Euler(lean, twist, sway);

            // Body squash & stretch (pivot is at the feet).
            float squash = stepSquash * contact + landSquash * Mathf.Clamp(-land * 0.08f, -0.6f, 1f) - 0.012f * breathe;
            if (!grounded) squash -= 0.05f;
            float sy = 1f - squash;
            float sxz = 1f + squash * 0.55f;
            if (body) body.localScale = Vector3.Scale(bodyScale, new Vector3(sxz, sy, sxz));

            // Legs.
            if (grounded)
            {
                PoseLeg(leftLeg, leftHip, a, bob, sy);
                PoseLeg(rightLeg, rightHip, a + Mathf.PI, bob, sy);
            }
            else
            {
                // Mid-air: one knee forward, one back.
                leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, Quaternion.Euler(-28f, 0f, -4f), 1f - Mathf.Exp(-18f * dt));
                rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, Quaternion.Euler(18f, 0f, 4f), 1f - Mathf.Exp(-18f * dt));
                leftLeg.localPosition = leftHip + Vector3.up * 0.06f;
                rightLeg.localPosition = rightHip + Vector3.up * 0.02f;
            }

            if (walking && Footstep != null)
            {
                if (phase < previousPhase) Footstep(leftLeg, strength);
                else if (previousPhase < 0.5f && phase >= 0.5f) Footstep(rightLeg, strength);
            }
            if (walking && grassTrail && grassTrail.isActiveAndEnabled)
            {
                if (phase < previousPhase) grassTrail.Plant(leftLeg, strength);
                else if (previousPhase < 0.5f && phase >= 0.5f) grassTrail.Plant(rightLeg, strength);
            }

            // Arms: opposite the legs, slightly late, snapping like the legs. Shoulders ride the squash.
            leftArm.localPosition = new Vector3(leftShoulder.x * sxz, leftShoulder.y * sy, leftShoulder.z);
            rightArm.localPosition = new Vector3(rightShoulder.x * sxz, rightShoulder.y * sy, rightShoulder.z);
            if (IsCarrying)
            {
                float jiggle = 4f * pop;
                leftArm.localRotation = Quaternion.Euler(-65f + jiggle, -8f, -6f);
                rightArm.localRotation = Quaternion.Euler(-65f + jiggle, 8f, 6f);
            }
            else if (!grounded)
            {
                leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(-20f, 0f, -38f), 1f - Mathf.Exp(-16f * dt));
                rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(-20f, 0f, 38f), 1f - Mathf.Exp(-16f * dt));
            }
            else
            {
                float arm = Snap(Mathf.Cos(a - 0.35f), snappiness) * strength;
                float flare = 7f * strength + 3f * breathe;
                leftArm.localRotation = Quaternion.Euler(armSwing * arm, -6f * arm, -flare);
                rightArm.localRotation = Quaternion.Euler(-armSwing * arm, 6f * arm, flare);
            }

            float pulse = contact > 0.02f ? contact : 0f;
            StepCameraOffset = walking
                ? new Vector2(phase < 0.5f ? -0.25f : 0.25f, -1f) * (stepCameraDip * pulse)
                : Vector2.zero;
        }

        void PoseLeg(Transform leg, Vector3 hip, float angle, float bob, float sy)
        {
            float swing = Snap(Mathf.Cos(angle), snappiness);
            float pitch = -legSwing * swing * strength;
            // Lift the foot while it swings forward (sin < 0 for this leg's forward swing).
            float lift = 0.11f * Mathf.Pow(Mathf.Max(0f, -Mathf.Sin(angle)), 0.7f) * strength;
            float reach = hip.y * (1f - Mathf.Cos(pitch * Mathf.Deg2Rad));
            leg.localPosition = new Vector3(hip.x, hip.y * sy, hip.z) + Vector3.up * (lift - reach - bob);
            leg.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void ResetPose()
        {
            phase = strength = 0f;
            land = landVel = lean = 0f;
            StepCameraOffset = Vector2.zero;
            transform.localPosition = restPosition;
            transform.rotation = Quaternion.Euler(0f, heading, 0f);
            if (body) body.localScale = bodyScale;
            leftLeg.localPosition = leftHip;
            rightLeg.localPosition = rightHip;
            leftArm.localPosition = leftShoulder;
            rightArm.localPosition = rightShoulder;
            leftLeg.localRotation = rightLeg.localRotation = Quaternion.identity;
            leftArm.localRotation = rightArm.localRotation = Quaternion.identity;
        }

        void OnDisable()
        {
            if (motor) ResetPose();
        }
    }
}
