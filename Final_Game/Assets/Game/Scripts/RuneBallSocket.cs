using UnityEngine;

namespace SkyIsle
{
    [RequireComponent(typeof(Rigidbody))]
    public class RuneBallSocket : MonoBehaviour
    {
        Rigidbody body;
        Transform socket;
        void Start()
        {
            body = GetComponent<Rigidbody>();
            socket = GameObject.Find("PressurePlate_Gate")?.transform;
        }
        void FixedUpdate()
        {
            if (!socket || body.isKinematic) return;
            var delta = body.position - socket.position;
            if (Mathf.Abs(delta.y - .5f) > .45f || delta.x*delta.x + delta.z*delta.z > .30f) return;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            transform.position = socket.position + Vector3.up * .50f;
            body.position = transform.position;
            GameHUD.Instance?.ShowHint("The rune ball settles into the socket. The grove gate is open.", 5f);
        }
    }
}
