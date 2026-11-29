using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Works with the course HitAndSetTransform fall zone: that script returns a fallen character
    /// to the stage start; if the character has reached a checkpoint since, this moves them on
    /// to it in the same moment so they don't have to redo solved puzzles.
    /// </summary>
    public class PlayerRespawn : MonoBehaviour
    {
        public Transform checkpoint;
        Rigidbody body;
        Vector3 last;
        bool ready;

        void Awake() => body = GetComponent<Rigidbody>();

        void FixedUpdate()
        {
            Vector3 p = body.position;
            if (ready && checkpoint && (p - last).sqrMagnitude > 25f && p.y > last.y + 5f)
            {
                // a big upward jump in one step = the fall zone teleported us to the start
                Vector3 target = checkpoint.position + Vector3.up * (0.55f * transform.localScale.y);
                body.position = target;
                transform.position = target;
                body.linearVelocity = Vector3.zero;
                if (TryGetComponent<CanJump>(out var j)) j.ClearGround();
                p = target;
            }
            last = p;
            ready = true;
        }
    }
}
