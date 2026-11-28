using UnityEngine;

namespace SkyIsle
{
    public class TrailKeeper : MonoBehaviour
    {
        public Transform leftArm, rightArm, leftLeg, rightLeg;
        [Tooltip("Distance traveled per left-right stride, in world units.")]
        [Min(0.5f)] public float strideLength = 2.65f;
        [Tooltip("Maximum camera dip at foot contact, in world units. Set to zero for a steady camera.")]
        [Range(0f, 0.08f)] public float stepCameraDip = 0.012f;

        // One leg passes through heel strike, weight bearing, toe-off and recovery.
        static readonly AnimationCurve LegPitch = new AnimationCurve(
            new Keyframe(0f, -36f), new Keyframe(0.12f, -30f),
            new Keyframe(0.36f, 12f), new Keyframe(0.54f, 38f),
            new Keyframe(0.68f, 46f), new Keyframe(0.88f, -27f), new Keyframe(1f, -36f));

        public Vector2 StepCameraOffset { get; private set; }

        public bool IsCarrying { get; set; }

        GrassStepTrail grassTrail;
        Rigidbody motor;
        CanJump footing;
        Vector3 previousPosition, restPosition, leftHip, rightHip;
        float phase, strength, heading;

        void Awake()
        {
            grassTrail = GetComponent<GrassStepTrail>();
            motor = GetComponentInParent<Rigidbody>();
            footing = motor.GetComponent<CanJump>();
            previousPosition = motor.transform.position;
            restPosition = transform.localPosition;
            leftHip = leftLeg.localPosition;
            rightHip = rightLeg.localPosition;
            heading = transform.eulerAngles.y;
        }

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

            Vector3 velocity = Vector3.ProjectOnPlane(motor.linearVelocity, Vector3.up);
            float speed = velocity.magnitude;
            bool grounded = footing.TryGetGroundNormal(out _);
            bool walking = grounded && speed > 0.12f;
            if (speed > 0.12f)
                heading = Mathf.MoveTowardsAngle(heading, Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg, 720f * Time.deltaTime);

            float previousPhase = phase;
            if (walking)
                phase = Mathf.Repeat(phase + travel.magnitude / Mathf.Max(0.5f, strideLength), 1f);
            float targetStrength = walking ? Mathf.Clamp01(speed / 3f) : 0f;
            strength = Mathf.MoveTowards(strength, targetStrength, Time.deltaTime * 10f);
            if (strength == 0f) phase = 0f;

            float strideAngle = phase * Mathf.PI * 2f;
            float side = Mathf.Cos(strideAngle);
            float bounce = (0.033f * Mathf.Sin(2f * strideAngle - 1.1f)) * strength;
            Quaternion facing = Quaternion.Euler(0f, heading, 0f);
            transform.localPosition = restPosition + facing * new Vector3(0.035f * side * strength, bounce, 0f);
            transform.rotation = facing * Quaternion.Euler(3.5f * strength, 0f, -3.2f * side * strength);

            PoseLeg(leftLeg, leftHip, phase, bounce);
            PoseLeg(rightLeg, rightHip, Mathf.Repeat(phase + 0.5f, 1f), bounce);
            if (walking && grassTrail && grassTrail.isActiveAndEnabled)
            {
                if (phase < previousPhase) grassTrail.Plant(leftLeg);
                else if (previousPhase < 0.5f && phase >= 0.5f) grassTrail.Plant(rightLeg);
            }
            // Broad shoulder swing slightly trails the weight change.
            float shoulder = Mathf.Cos(strideAngle - 0.22f) * strength;
            leftArm.localRotation = Quaternion.Euler(38f * shoulder, -7f * shoulder, -5f * strength);
            rightArm.localRotation = Quaternion.Euler(-38f * shoulder, 7f * shoulder, 5f * strength);

            if (IsCarrying)
            {
                leftArm.localRotation = Quaternion.Euler(-65f, -8f, -6f);
                rightArm.localRotation = Quaternion.Euler(-65f, 8f, 6f);
            }

            // A short, eased dip just after each foot lands. No noise between steps.
            float sinceContact = Mathf.Repeat(phase * 2f, 1f);
            float pulse = sinceContact < 0.32f ? Mathf.Pow(Mathf.Sin(Mathf.PI * sinceContact / 0.32f), 2f) : 0f;
            StepCameraOffset = walking
                ? new Vector2(phase < 0.5f ? -0.25f : 0.25f, -1f) * (stepCameraDip * strength * pulse)
                : Vector2.zero;
        }

        void PoseLeg(Transform leg, Vector3 hip, float legPhase, float bounce)
        {
            float pitch = LegPitch.Evaluate(legPhase) * strength;
            float lift = 0f;
            if (legPhase > 0.54f)
                lift = 0.14f * Mathf.Sin(Mathf.PI * (legPhase - 0.54f) / 0.46f) * strength;
            float reach = hip.y * (1f - Mathf.Cos(pitch * Mathf.Deg2Rad));
            leg.localPosition = hip + Vector3.up * (lift - reach - bounce);
            leg.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void ResetPose()
        {
            phase = strength = 0f;
            StepCameraOffset = Vector2.zero;
            transform.localPosition = restPosition;
            transform.rotation = Quaternion.Euler(0f, heading, 0f);
            leftLeg.localPosition = leftHip;
            rightLeg.localPosition = rightHip;
            leftLeg.localRotation = rightLeg.localRotation = Quaternion.identity;
            leftArm.localRotation = rightArm.localRotation = Quaternion.identity;
        }

        void OnDisable()
        {
            if (motor) ResetPose();
        }
    }
}
