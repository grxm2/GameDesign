using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Shadow bridge (Stage 3). The moon crystal lights the gap from a fixed direction; the bridge tiles
    /// (<see cref="ShadeTile"/>) are only solid inside the shadow a Giant Ember casts while walking the
    /// moon ledge above. The shadow is the projection of Ember's body along the light direction onto
    /// the deck. A dark disc shows where it falls.
    /// </summary>
    public class ShadeBridge : MonoBehaviour
    {
        [Tooltip("World direction the moonlight travels (pointing down).")]
        public Vector3 lightDirection = new Vector3(0.6f, -0.8f, 0f);
        [Tooltip("Shadow radius cast by a Giant (the body is ~1.75 m wide).")]
        public float shadowRadius = 1.15f;
        [Tooltip("Ember's body centre must be at least this far above the deck (i.e. up on the ledge).")]
        public float minHeight = 3.0f;
        public Transform shadowBlob;
        public Light moonGlow;

        PlayerAbility ember;
        Collider emberBody;

        public bool HasShadow { get; private set; }
        public Vector3 ShadowPoint { get; private set; }
        public float DeckY => transform.position.y;

        void Update()
        {
            if (!ember)
            {
                foreach (var a in FindObjectsByType<PlayerAbility>(FindObjectsSortMode.None))
                    if (a.kind == AbilityKind.Height) { ember = a; emberBody = a.GetComponentInChildren<Collider>(); break; }
            }
            HasShadow = false;
            if (ember && ember.isActiveAndEnabled && ember.IsGiant)
            {
                Vector3 c = emberBody ? emberBody.bounds.center : ember.transform.position;
                Vector3 d = lightDirection.normalized;
                float h = c.y - DeckY;
                if (h > minHeight && d.y < -0.05f)
                {
                    ShadowPoint = c + d * (h / -d.y);
                    HasShadow = true;
                }
            }
            if (shadowBlob)
            {
                bool show = HasShadow && NearDeck(ShadowPoint);
                if (shadowBlob.gameObject.activeSelf != show) shadowBlob.gameObject.SetActive(show);
                if (show) shadowBlob.position = new Vector3(ShadowPoint.x, DeckY + 0.24f, ShadowPoint.z);
            }
        }

        bool NearDeck(Vector3 p)
        {
            var l = transform.InverseTransformPoint(p);
            return Mathf.Abs(l.x) < 2.5f && Mathf.Abs(l.z) < length * 0.5f + 1.5f;
        }

        [HideInInspector] public float length = 8f;
    }
}
