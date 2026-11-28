using UnityEngine;

namespace SkyIsle
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class CarryWeight : MonoBehaviour
    {
        public int kilograms = 1;
        public bool IsCarried { get; private set; }
        Rigidbody body;
        Collider shape;
        Transform carrier, grip;
        Vector3 home, lastCarrierPosition;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            shape = GetComponent<Collider>();
        }

        void Start()
        {
            // Dispensers position clones immediately after Instantiate, before Start runs.
            home = transform.position;
        }

        public void PickUp(Transform player)
        {
            // Disabling a collider does not reliably send Unity trigger-exit events.
            foreach (var overlap in Physics.OverlapBox(shape.bounds.center, shape.bounds.extents, Quaternion.identity,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
                if (overlap.isTrigger && overlap.name.StartsWith("PressurePlate"))
                    overlap.SendMessage("OnTriggerExit", shape, SendMessageOptions.DontRequireReceiver);
            IsCarried = true;
            carrier = player;
            grip = player.GetComponentInChildren<TrailKeeper>().transform;
            lastCarrierPosition = player.position;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            shape.enabled = false;
        }

        public void Place(Vector3 point)
        {
            transform.position = point;
            body.position = point;
            body.isKinematic = false;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            shape.enabled = true;
            carrier = null;
            IsCarried = false;
        }

        public void Recall() => Place(home);

        void LateUpdate()
        {
            if (!IsCarried) return;
            if (!carrier || (carrier.position - lastCarrierPosition).sqrMagnitude > 9f)
            {
                Recall();
                return;
            }
            lastCarrierPosition = carrier.position;
            transform.position = carrier.position + Vector3.up * 0.65f + grip.forward * (kilograms > 0 ? 0.55f : 0.85f);
        }

        void FixedUpdate()
        {
            if (!IsCarried && transform.position.y < home.y - 5f) Recall();
        }
    }
}
