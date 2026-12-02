using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Two platforms on one rope. A platform rises only when the other side is heavier by at
    /// least <see cref="requiredDifference"/> weight points, e.g. Heavy Tide (3) on one side sends a
    /// Normal Ember (1) up to the terrace. Riders are carried smoothly.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class CounterweightLift : MonoBehaviour
    {
        public Rigidbody platformA, platformB;
        public WeightZone zoneA, zoneB;
        public float travel = 3.2f;
        public float speed = 1.8f;
        public float requiredDifference = 2f;
        [Min(0f), Tooltip("How far the heavier platform settles below its lower dock.")]
        public float counterweightDrop;
        public LiftBoardingRamp boardingA, boardingB;
        public Transform ropeA, ropeB;   // optional visuals stretched between beam and platform
        public float beamHeight = 5f;
        [Tooltip("Optional rope pivots at the beam (model ropes): stretched down to their platform.")]
        public Transform hangA, hangB;
        [Tooltip("Height of the rope attachment above each platform pivot.")]
        public float hangAnchorHeight;
        float restA, restB;

        Vector3 baseA, baseB;
        float liftA, liftB;
        Collider deckA, deckB;

        void Start()
        {
            baseA = platformA.position;
            baseB = platformB.position;
            deckA = platformA.GetComponent<Collider>();
            deckB = platformB.GetComponent<Collider>();
            if (hangA) restA = Mathf.Max(0.05f, hangA.position.y - baseA.y - hangAnchorHeight);
            if (hangB) restB = Mathf.Max(0.05f, hangB.position.y - baseB.y - hangAnchorHeight);
        }

        void FixedUpdate()
        {
            float wa = zoneA.TotalWeight, wb = zoneB.TotalWeight;
            bool raiseA = wb - wa >= requiredDifference - 0.01f;
            bool raiseB = wa - wb >= requiredDifference - 0.01f;
            float targetA = raiseA ? travel : raiseB ? -counterweightDrop : 0f;
            float targetB = raiseB ? travel : raiseA ? -counterweightDrop : 0f;
            Move(platformA, zoneA, deckA, boardingA, baseA, ref liftA, targetA);
            Move(platformB, zoneB, deckB, boardingB, baseB, ref liftB, targetB);
            Rope(ropeA, platformA.position);
            Rope(ropeB, platformB.position);
        }

        void LateUpdate()
        {
            // Match the interpolated deck height so the rope stays attached between physics ticks.
            Hang(hangA, platformA.transform.position.y, restA);
            Hang(hangB, platformB.transform.position.y, restB);
        }

        void Move(Rigidbody platform, WeightZone zone, Collider deck, LiftBoardingRamp boarding,
            Vector3 basePos, ref float lift, float target)
        {
            float before = lift;
            bool atLowerDock = lift < 0f || (lift == 0f && target < 0f);
            float destination = atLowerDock ? Mathf.Min(0f, target) : Mathf.Max(0f, target);
            float moveSpeed = atLowerDock ? counterweightDrop / 0.55f : speed;
            lift = Mathf.MoveTowards(lift, destination, moveSpeed * Time.fixedDeltaTime);
            float dy = lift - before;
            platform.MovePosition(basePos + Vector3.up * lift);
            if (Mathf.Abs(dy) < 1e-5f) return;
            if (boarding && (before < 0f || lift < 0f)) boarding.Align(lift);
            Vector3 v = Vector3.up * (dy / Time.fixedDeltaTime);
            foreach (var rider in zone.Occupants)
            {
                if (!rider.TryGetComponent<TravelerMovement>(out var movement)) continue;
                // A traveler beside a sinking deck can touch its trigger from the shore.
                if (counterweightDrop > 0f && dy < 0f && !rider.GetComponent<CanJump>().IsSupportedBy(deck)) continue;
                movement.Carry(v);
            }
        }

        void Hang(Transform hang, float platformY, float rest)
        {
            if (!hang || rest <= 0f) return;
            var s = hang.localScale;
            hang.localScale = new Vector3(s.x, Mathf.Max(0.04f, (hang.position.y - platformY - hangAnchorHeight) / rest), s.z);
        }

        void Rope(Transform rope, Vector3 platformPos)
        {
            if (!rope) return;
            float top = transform.position.y + beamHeight;
            float bottom = platformPos.y;
            rope.position = new Vector3(rope.position.x, (top + bottom) * 0.5f, rope.position.z);
            var s = rope.localScale;
            rope.localScale = new Vector3(s.x, Mathf.Max(0.01f, top - bottom), s.z);
        }
    }
}
