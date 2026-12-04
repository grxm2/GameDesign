using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// The player's art root ("The Trail Keeper"). It owns the facing (turning toward the walk direction),
    /// the seesaw somersault and the step camera dip, reads the physics body every frame and hands it to
    /// the active kid's <see cref="KidAnimator"/>, which poses the Sink &amp; Soar rig. Also fires the
    /// footstep / landing hooks (sound, grass bursts).
    /// </summary>
    public class TrailKeeper : MonoBehaviour
    {
        [Tooltip("Bones of the active kid (kept for scripts that look for hands / feet).")]
        public Transform leftArm, rightArm, leftLeg, rightLeg;
        [Tooltip("Distance traveled per left-right stride, in world units.")]
        [Min(0.5f)] public float strideLength = 2.5f;
        [Tooltip("Maximum camera dip at foot contact, in world units. Set to zero for a steady camera.")]
        [Range(0f, 0.08f)] public float stepCameraDip = 0.012f;

        public Vector2 StepCameraOffset { get; private set; }
        public bool IsCarrying { get; set; }
        /// <summary>Extra forward somersault in degrees (set while flying off the mushroom seesaw).</summary>
        public float AirFlip { get; set; }

        /// <summary>Sound hooks (CharacterAudio): a foot touches down (foot, stride strength 0..1).</summary>
        public event System.Action<Transform, float> Footstep;
        /// <summary>Sound hook: landed after being airborne (seconds in the air).</summary>
        public event System.Action<float> Landed;

        /// <summary>The kid currently shown (Soar for the first player, Sink for the second).</summary>
        public KidArt Kid { get; private set; }
        public KidAnimator Animator { get; private set; }

        GrassStepTrail grassTrail;
        Rigidbody motor;
        CanJump footing;
        TravelerMovement mover;
        PlayerAbility ability;
        Vector3 previousPosition, restPosition;
        float heading, prevHeading, prevSpeed;

        void Awake()
        {
            grassTrail = GetComponent<GrassStepTrail>();
            motor = GetComponentInParent<Rigidbody>();
            footing = motor ? motor.GetComponent<CanJump>() : null;
            mover = motor ? motor.GetComponent<TravelerMovement>() : null;
            ability = motor ? motor.GetComponent<PlayerAbility>() : null;
            previousPosition = motor ? motor.transform.position : transform.position;
            restPosition = transform.localPosition;
            heading = prevHeading = transform.eulerAngles.y;
            KidArt first = null;
            foreach (var k in GetComponentsInChildren<KidArt>(true)) if (k.gameObject.activeSelf) { first = k; break; }
            if (!first) first = GetComponentInChildren<KidArt>(true);
            if (first) Show(first);
        }

        /// <summary>Show one kid (hides the other) and drive it.</summary>
        public void Show(KidArt kid)
        {
            if (!kid) return;
            foreach (var k in GetComponentsInChildren<KidArt>(true)) k.gameObject.SetActive(k == kid);
            if (Animator) { Animator.Footstep -= OnStep; Animator.Landed -= OnLand; }
            Kid = kid;
            Animator = kid.GetComponent<KidAnimator>();
            if (Animator)
            {
                Animator.Bind();
                Animator.Footstep += OnStep;
                Animator.Landed += OnLand;
            }
            leftArm = kid.handL ? kid.handL : kid.armL; rightArm = kid.handR ? kid.handR : kid.armR;
            leftLeg = kid.footL ? kid.footL : kid.legL; rightLeg = kid.footR ? kid.footR : kid.legR;
        }

        /// <summary>Show the kid whose ability kind matches (Height = Soar, Weight = Sink).</summary>
        public void Show(AbilityKind kind)
        {
            foreach (var k in GetComponentsInChildren<KidArt>(true)) if (k.kind == kind) { Show(k); return; }
        }

        void OnStep(bool left, float strength)
        {
            var foot = left ? leftLeg : rightLeg;
            Footstep?.Invoke(foot, strength);
            if (grassTrail && grassTrail.isActiveAndEnabled && foot) grassTrail.Plant(foot, strength);
        }

        void OnLand(float airTime)
        {
            float impact = Mathf.Clamp01(airTime / 0.5f);
            if (grassTrail && grassTrail.isActiveAndEnabled) grassTrail.Burst(transform.position, Mathf.RoundToInt(6 + 8 * impact));
            Landed?.Invoke(airTime);
        }

        void LateUpdate()
        {
            if (!motor) return;
            Vector3 position = motor.transform.position;
            Vector3 travel = Vector3.ProjectOnPlane(position - previousPosition, Vector3.up);
            previousPosition = position;
            if (Time.timeScale == 0f || travel.sqrMagnitude > 4f)
            {
                ResetPose();
                return;
            }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 velocity = Vector3.ProjectOnPlane(motor.linearVelocity, Vector3.up);
            float speed = velocity.magnitude;
            bool grounded = footing && footing.TryGetGroundNormal(out _);
            if (mover && mover.TankControls)
                heading = Mathf.MoveTowardsAngle(heading, mover.Facing, 900f * dt);
            else if (speed > 0.12f)
                heading = Mathf.MoveTowardsAngle(heading, Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg, 720f * dt);
            float turnRate = Mathf.DeltaAngle(prevHeading, heading) / dt;
            prevHeading = heading;
            float accel = (speed - prevSpeed) / dt;
            prevSpeed = speed;

            Quaternion facing = Quaternion.Euler(0f, heading, 0f);
            transform.localPosition = restPosition;
            if (AirFlip != 0f)
            {
                // somersault around the body's middle, not the feet
                Vector3 mid = Vector3.up * 0.9f;
                transform.rotation = facing * Quaternion.Euler(AirFlip, 0f, 0f);
                transform.localPosition += mid - transform.localRotation * mid;
            }
            else transform.rotation = facing;

            if (Animator)
            {
                var m = new KidMotion
                {
                    speed = speed,
                    travel = travel.magnitude,
                    stride = strideLength,
                    grounded = grounded,
                    verticalSpeed = motor.linearVelocity.y,
                    turnRate = turnRate,
                    accel = accel,
                    carrying = IsCarrying,
                    airFlip = AirFlip,
                    feather = ability && ability.IsFeather,
                    heavy = ability && ability.IsHeavy,
                    tiny = ability && ability.IsTiny,
                    giant = ability && ability.IsGiant,
                };
                Animator.Drive(m, dt);
                float pulse = Animator.Contact > 0.02f ? Animator.Contact : 0f;
                StepCameraOffset = grounded && speed > 0.12f
                    ? new Vector2(Animator.Phase < 0.5f ? -0.25f : 0.25f, -1f) * (stepCameraDip * pulse)
                    : Vector2.zero;
            }
        }

        void ResetPose()
        {
            StepCameraOffset = Vector2.zero;
            transform.localPosition = restPosition;
            transform.rotation = Quaternion.Euler(0f, heading, 0f);
            if (Animator) Animator.ResetPose();
        }

        void OnDisable()
        {
            if (motor) ResetPose();
        }
    }
}
