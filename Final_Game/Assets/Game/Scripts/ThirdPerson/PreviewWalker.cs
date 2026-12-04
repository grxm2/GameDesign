using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// A look-alike of Ember or Tide strolling back and forth across the menu diorama, so the
    /// view mode previews have someone to follow. Pure animation: no physics, no input.
    /// The path is in the parent's space (the diorama turns, the puppets turn with it).
    /// </summary>
    public sealed class PreviewWalker : MonoBehaviour
    {
        public Transform art, body, leftArm, rightArm, leftLeg, rightLeg;
        public Vector3[] path = { new Vector3(0f, 0f, -2.2f), new Vector3(0f, 0f, 3.9f), new Vector3(0f, -0.3f, 8.9f), new Vector3(0f, -0.6f, 10.6f) };
        [Tooltip("Sideways offset from the path so the two puppets pass each other.")]
        public float lane = 0.35f;
        public float speed = 1.7f;
        [Range(0f, 1f)] public float startAt;
        public bool startBackwards;
        public float stride = 1.25f;

        float along, direction = 1f, pause, heading, phase, hopTimer, hop;
        float[] lengths;
        float total;
        Vector3 artRest, bodyRest = Vector3.one;
        readonly RaycastHit[] hits = new RaycastHit[8];

        KidAnimator kid;
        float lastHop;

        void Awake()
        {
            kid = art ? art.GetComponentInChildren<KidAnimator>(true) : null;
            lengths = new float[path.Length];
            for (int i = 1; i < path.Length; i++)
            {
                lengths[i] = Vector3.Distance(Flat(path[i - 1]), Flat(path[i]));
                total += lengths[i];
            }
            along = startAt * total;
            direction = startBackwards ? -1f : 1f;
            if (art) artRest = art.localPosition;
            if (body) bodyRest = body.localScale;
            hopTimer = Random.Range(2.5f, 5f);
            Sample(along, out _, out Vector3 tangent);
            heading = Mathf.Atan2(tangent.x * direction, tangent.z * direction) * Mathf.Rad2Deg;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void Update()
        {
            float dt = Time.deltaTime;
            bool walking = pause <= 0f;
            if (walking)
            {
                along += direction * speed * dt;
                if (along >= total || along <= 0f)
                {
                    along = Mathf.Clamp(along, 0f, total);
                    direction = -direction;
                    pause = Random.Range(0.7f, 1.3f);
                }
                phase = Mathf.Repeat(phase + speed * dt / stride, 1f);
            }
            else pause -= dt;

            Sample(along, out Vector3 point, out Vector3 tangent);
            Vector3 side = new Vector3(tangent.z, 0f, -tangent.x);
            point += side * lane;
            point.y = Ground(point);
            transform.localPosition = point;

            float wanted = Mathf.Atan2(tangent.x * direction, tangent.z * direction) * Mathf.Rad2Deg;
            heading = Mathf.MoveTowardsAngle(heading, wanted, (walking ? 360f : 260f) * dt);
            transform.localRotation = Quaternion.Euler(0f, heading, 0f);

            // Every few seconds a happy little hop.
            hopTimer -= dt;
            if (hopTimer <= 0f && hop <= 0f) { hop = 1f; hopTimer = Random.Range(3.5f, 7f); }
            float hopHeight = 0f;
            if (hop > 0f)
            {
                hop = Mathf.Max(0f, hop - dt * 2.2f);
                hopHeight = Mathf.Sin((1f - hop) * Mathf.PI) * 0.45f;
            }
            if (kid)
            {
                // the Sink & Soar rig animates itself; we only move the whole kid for the hop
                if (art) art.localPosition = artRest + Vector3.up * hopHeight;
                float vy = (hopHeight - lastHop) / Mathf.Max(dt, 0.0001f);
                lastHop = hopHeight;
                var m = new KidMotion { speed = walking ? speed : 0f, travel = walking ? speed * dt : 0f, stride = stride * 1.9f, grounded = hopHeight <= 0.001f, verticalSpeed = vy };
                kid.Drive(m, dt);
                return;
            }
            Pose(walking ? 1f : 0f, hopHeight);
        }

        void Pose(float strength, float hopHeight)
        {
            float a = phase * Mathf.PI * 2f;
            float swing = Mathf.Sin(a) * strength;
            float bob = Mathf.Abs(Mathf.Sin(a)) * 0.07f * strength;
            if (art) art.localPosition = artRest + Vector3.up * (bob + hopHeight);
            if (body)
            {
                float squash = 1f - 0.05f * (1f - Mathf.Abs(Mathf.Sin(a))) * strength + 0.012f * Mathf.Sin(Time.time * 2.4f) * (1f - strength);
                body.localScale = Vector3.Scale(bodyRest, new Vector3(2f - squash, squash, 2f - squash));
            }
            if (leftLeg) leftLeg.localRotation = Quaternion.Euler(-32f * swing + (hopHeight > 0f ? -20f : 0f), 0f, 0f);
            if (rightLeg) rightLeg.localRotation = Quaternion.Euler(32f * swing + (hopHeight > 0f ? 14f : 0f), 0f, 0f);
            float arm = hopHeight > 0f ? 0f : 44f * swing;
            float flare = hopHeight > 0f ? 38f : 7f * strength;
            if (leftArm) leftArm.localRotation = Quaternion.Euler(arm, 0f, -flare);
            if (rightArm) rightArm.localRotation = Quaternion.Euler(-arm, 0f, flare);
        }

        void Sample(float distance, out Vector3 point, out Vector3 tangent)
        {
            point = path[0];
            tangent = Vector3.forward;
            for (int i = 1; i < path.Length; i++)
            {
                if (distance <= lengths[i] || i == path.Length - 1)
                {
                    float k = lengths[i] > 0f ? Mathf.Clamp01(distance / lengths[i]) : 0f;
                    point = Vector3.Lerp(path[i - 1], path[i], k);
                    tangent = Flat(path[i] - path[i - 1]).normalized;
                    return;
                }
                distance -= lengths[i];
            }
        }

        /// <summary>Height of the island / bridge under a local point (falls back to the path height).</summary>
        float Ground(Vector3 local)
        {
            var parent = transform.parent;
            if (!parent) return local.y;
            Vector3 top = parent.TransformPoint(local + Vector3.up * 1.2f);
            int count = Physics.RaycastNonAlloc(top, Vector3.down, hits, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            float y = local.y;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].distance < best)
                {
                    best = hits[i].distance;
                    y = parent.InverseTransformPoint(hits[i].point).y;
                }
            }
            return y;
        }
    }
}
