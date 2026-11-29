using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Rising column of wind. Only a Feather is light enough to ride it; it carries Tide up to
    /// the top of the column and lets them hover there so they can drift onto a ledge.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Updraft : MonoBehaviour
    {
        public float riseSpeed = 4.2f;
        public float acceleration = 22f;
        [Tooltip("Hover this far below the top of the trigger.")] public float hoverBand = 0.8f;
        static bool hinted;

        Collider column;

        void Awake()
        {
            column = GetComponent<Collider>();
            column.isTrigger = true;
        }

        void OnTriggerStay(Collider other)
        {
            var body = other.attachedRigidbody;
            if (!body || !body.TryGetComponent<PlayerAbility>(out var ability)) return;
            if (!ability.IsFeather)
            {
                if (!hinted && ability.kind == AbilityKind.Weight && GameHUD.Instance)
                {
                    hinted = true;
                    GameHUD.Instance.ShowHint("The updraft tugs at Tide... only a feather could ride it.", 4f);
                }
                return;
            }
            float top = column.bounds.max.y;
            float y = body.position.y;
            float target = y < top - hoverBand ? riseSpeed : Mathf.Lerp(riseSpeed, 0f, (y - (top - hoverBand)) / hoverBand);
            var v = body.linearVelocity;
            v.y = Mathf.MoveTowards(v.y, target, acceleration * Time.fixedDeltaTime);
            body.linearVelocity = v;
            if (body.TryGetComponent<TravelerMovement>(out var m)) m.ForceAirborne(0.12f);
        }
    }
}
