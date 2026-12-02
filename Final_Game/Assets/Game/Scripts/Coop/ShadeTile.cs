using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// One tile of the shadow bridge: solid (collider on, stone look) while the Giant's shadow covers it,
    /// see-through and walk-through otherwise. It lingers solid a moment after the shadow moves on, so
    /// Tide can keep pace with Ember. The collider switches at once (the rules); the look crystallises
    /// in quickly (stone grows out of the glass, a crystal keel grows beneath) and melts back slowly.
    /// </summary>
    public class ShadeTile : MonoBehaviour
    {
        public ShadeBridge bridge;
        public Collider solidCollider;
        public GameObject solidLook, ghostLook;
        public Vector2 halfSize = new Vector2(1f, 0.5f);
        public float linger = 0.45f;

        const float HardenTime = 0.16f, MeltTime = 0.32f;
        static readonly Color Frost = new Color(0.75f, 0.95f, 1f);
        static readonly Color Melt = new Color(0.72f, 0.6f, 1f);
        static Mesh shardMesh;

        float lastShade = -10f;
        bool solid = true;
        float form, flash, phase, keelLength;
        bool meltFlash;
        Vector3 solidScale, ghostScale, ghostPos;
        Transform keel;
        LineRenderer outline;

        public bool Solid => solid;

        void Start()
        {
            phase = transform.GetSiblingIndex() * 0.7f;
            if (solidLook) solidScale = solidLook.transform.localScale;
            if (ghostLook) { ghostScale = ghostLook.transform.localScale; ghostPos = ghostLook.transform.localPosition; }
            BuildKeel();
            if (bridge && bridge.LineMaterial) outline = GlowLines.Make(transform, "Frost outline", bridge.LineMaterial, 5);
            Apply(false);
            form = 0f;
            flash = 0f;
            Pose();
        }

        void BuildKeel()
        {
            var ghostRenderer = ghostLook ? ghostLook.GetComponentInChildren<MeshRenderer>() : null;
            if (!ghostRenderer) return;
            if (!shardMesh) shardMesh = GlowLines.ShardMesh();
            var mats = ghostRenderer.sharedMaterials;
            var crystal = mats.Length > 1 ? mats[1] : mats[0];
            keel = new GameObject("Crystal keel").transform;
            keel.SetParent(transform, false);
            keel.localPosition = new Vector3(0f, 0.02f, 0f);
            keel.gameObject.AddComponent<MeshFilter>().sharedMesh = shardMesh;
            var r = keel.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = crystal;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            keelLength = 0.55f + 0.35f * Mathf.PerlinNoise(transform.position.x * 1.7f, transform.position.z * 1.3f);
        }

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

            form = Mathf.MoveTowards(form, solid ? 1f : 0f, Time.deltaTime / (solid ? HardenTime : MeltTime));
            flash = Mathf.Max(0f, flash - Time.deltaTime * 2.6f);
            Pose();
        }

        void Apply(bool value)
        {
            bool changed = value != solid;
            solid = value;
            if (solidCollider) solidCollider.enabled = value;
            if (!changed) return;
            flash = 1f;
            meltFlash = !value;
            if (value && bridge) bridge.Tick(1.1f + 0.05f * transform.GetSiblingIndex());
        }

        void Pose()
        {
            float t = Time.time;
            float grown = solid ? GlowLines.BackOut(form, 1.8f) : form * form;
            if (solidLook)
            {
                bool show = form > 0.01f;
                if (solidLook.activeSelf != show) solidLook.SetActive(show);
                if (show)
                    solidLook.transform.localScale = new Vector3(solidScale.x * Mathf.Lerp(0.92f, 1f, grown),
                        solidScale.y * Mathf.Max(0.04f, grown), solidScale.z * Mathf.Lerp(0.92f, 1f, grown));
            }
            if (ghostLook)
            {
                bool show = form < 0.98f;
                if (ghostLook.activeSelf != show) ghostLook.SetActive(show);
                if (show)
                {
                    // the glass breathes gently while it waits for a shadow
                    float bob = Mathf.Sin(t * 1.6f + phase) * 0.018f * (1f - form);
                    ghostLook.transform.localPosition = ghostPos + Vector3.up * bob;
                    ghostLook.transform.localScale = new Vector3(ghostScale.x, ghostScale.y * Mathf.Max(0.05f, 1f - form), ghostScale.z);
                }
            }
            if (keel)
            {
                float k = Mathf.Max(0.02f, grown);
                bool show = form > 0.02f;
                if (keel.gameObject.activeSelf != show) keel.gameObject.SetActive(show);
                keel.localScale = new Vector3(0.5f * k, keelLength * k, 0.32f * k);
                keel.localRotation = Quaternion.Euler(0f, 30f + Mathf.Sin(t * 0.7f + phase) * 4f, 0f);
            }
            if (outline)
            {
                if (flash > 0.01f)
                {
                    float spread = meltFlash ? Mathf.Lerp(1f, 0.85f, 1f - flash) : Mathf.Lerp(1.18f, 1f, flash);
                    Color c = meltFlash ? Melt : Frost;
                    GlowLines.Rect(outline, transform.position + Vector3.up * 0.26f, transform.right, transform.forward,
                        new Vector2(halfSize.x * spread, halfSize.y * spread), new Color(c.r, c.g, c.b, 0.9f * flash), 0.05f + 0.05f * flash);
                }
                else outline.enabled = false;
            }
        }
    }
}
