using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// One tile of the shadow bridge: solid (collider on, stone look) while the Giant's shadow covers it,
    /// see-through and walk-through otherwise. It lingers solid a moment after the shadow moves on, so
    /// Tide can keep pace with Ember.
    /// </summary>
    public class ShadeTile : MonoBehaviour
    {
        public ShadeBridge bridge;
        public Collider solidCollider;
        public GameObject solidLook, ghostLook;
        public Vector2 halfSize = new Vector2(1f, 0.5f);
        public float linger = 0.45f;

        float lastShade = -10f;
        bool solid = true;

        public bool Solid => solid;

        void Start() => Apply(false);

        void Update()
        {
            if (bridge && bridge.HasShadow)
            {
                var l = transform.InverseTransformPoint(bridge.ShadowPoint);
                float r = bridge.shadowRadius;
                // closest point of the tile rectangle to the shadow centre
                float dx = Mathf.Max(0f, Mathf.Abs(l.x) - halfSize.x), dz = Mathf.Max(0f, Mathf.Abs(l.z) - halfSize.y);
                if (dx * dx + dz * dz < r * r) lastShade = Time.time;
            }
            bool now = Time.time - lastShade < linger;
            if (now != solid) Apply(now);
        }

        void Apply(bool value)
        {
            solid = value;
            if (solidCollider) solidCollider.enabled = value;
            if (solidLook) solidLook.SetActive(value);
            if (ghostLook) ghostLook.SetActive(!value);
        }
    }
}
