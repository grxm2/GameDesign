using UnityEngine;

namespace SkyIsle
{
    /// <summary>Walking through this trigger makes it that character's respawn point after a fall.</summary>
    [RequireComponent(typeof(Collider))]
    public class RespawnCheckpoint : MonoBehaviour
    {
        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            var body = other.attachedRigidbody;
            if (body && body.TryGetComponent<PlayerRespawn>(out var r)) r.checkpoint = transform;
        }
    }
}
