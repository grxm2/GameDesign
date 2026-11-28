using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Trigger volume that shows a short interaction hint on the HUD when the player rolls in.
    /// Uses the same name-based check as the instructor's HitAnd* scripts.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class HintZone : MonoBehaviour
    {
        [TextArea] public string message = "Hint";
        public float duration = 5f;
        [Tooltip("Object name to check (same convention as the instructor scripts)")]
        public string objectName = "Player";
        public bool showOnce = false;

        bool shown;

        void Reset()
        {
            var col = GetComponent<Collider>();
            if (col) col.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.gameObject.name != objectName) return;
            if (showOnce && shown) return;
            shown = true;
            if (GameHUD.Instance != null) GameHUD.Instance.ShowHint(message, duration);
        }
    }
}
