using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Side wind across a causeway. Pushes everyone sideways (harder the lighter they are);
    /// only Heavy Tide is planted firmly enough to walk straight through.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class WindStream : MonoBehaviour
    {
        [Tooltip("Local direction the wind blows towards.")] public Vector3 localDirection = Vector3.right;
        public float strength = 7f;
        public float maxPush = 13f;
        public float anchoredWeight = 3f;
        static bool hinted;

        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerStay(Collider other)
        {
            var body = other.attachedRigidbody;
            if (!body || !body.TryGetComponent<PlayerAbility>(out var ability)) return;
            if (ability.Weight >= anchoredWeight - 0.01f) return;
            Vector3 dir = transform.TransformDirection(localDirection).normalized;
            float push = Mathf.Min(maxPush, strength / Mathf.Max(0.4f, ability.Weight));
            if (body.TryGetComponent<TravelerMovement>(out var m)) m.Push(dir * push);
            if (!hinted && GameHUD.Instance)
            {
                hinted = true;
                GameHUD.Instance.ShowHint("The wind is too strong! Only someone very heavy can stand firm.", 4f);
            }
        }
    }
}
