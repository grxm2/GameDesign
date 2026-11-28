using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// The instructor's HitAndSetTransform moves a transform but does not clear its Rigidbody
    /// velocity. When a respawn teleport is detected (a large jump in position between physics
    /// steps) this component zeroes the velocity so the ball/crate does not keep its falling speed.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class TeleportGuard : MonoBehaviour
    {
        [Tooltip("Movement larger than this in one physics step is treated as a teleport.")]
        public float teleportDistance = 3f;

        Rigidbody body;
        Vector3 lastPosition;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            lastPosition = transform.position;
        }

        void FixedUpdate()
        {
            Vector3 now = transform.position;
            if ((now - lastPosition).sqrMagnitude > teleportDistance * teleportDistance && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                if (TryGetComponent<CanJump>(out var jumper)) jumper.ClearGround();
            }
            lastPosition = now;
        }
    }
}
