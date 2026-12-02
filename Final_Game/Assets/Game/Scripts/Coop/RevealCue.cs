using System.Collections;
using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Stage 1 style "this switch does that" cue: a marker bobbing over the switch, a pulsing ring
    /// round it, a trail of glowing seeds with light chasing towards what it wakes, and an optional
    /// see-through ghost of the thing itself. When the target wakes the whole cue fades away and
    /// leaves the real reveal (SkyGlassReveal, SunstoneStair, ...) to play.
    /// </summary>
    public class RevealCue : MonoBehaviour
    {
        [Tooltip("Done when this object becomes active.")] public GameObject target;
        [Tooltip("Or done when this link turns on.")] public PuzzleLink link;
        public Transform marker;
        public Renderer markerRenderer, ring;
        public Renderer[] trailDots;
        public Renderer[] ghost;
        public Color color = new Color(1f, 0.8f, 0.4f);
        public float chasePeriod = 2.2f;
        public float ghostAlpha = 0.22f;

        MaterialPropertyBlock block;
        Material ghostMat;
        Vector3 markerBase, markerScale;
        Vector3[] dotScale;
        bool done;
        float fade = 1f;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        void Start()
        {
            block = new MaterialPropertyBlock();
            if (marker) { markerBase = marker.localPosition; markerScale = marker.localScale; }
            if (trailDots != null)
            {
                dotScale = new Vector3[trailDots.Length];
                for (int i = 0; i < trailDots.Length; i++) if (trailDots[i]) dotScale[i] = trailDots[i].transform.localScale;
            }
            if (ghost != null && ghost.Length > 0 && ghost[0])
            {
                ghostMat = new Material(ghost[0].sharedMaterial);
                foreach (var r in ghost)
                {
                    if (!r) continue;
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = ghostMat;
                    r.sharedMaterials = mats;
                }
            }
            if (IsDone()) { done = true; fade = 0f; Apply(0f); gameObject.SetActive(false); }
        }

        bool IsDone() => (target && target.activeInHierarchy) || (link && link.IsOn);

        void Update()
        {
            if (!done && IsDone()) { done = true; StartCoroutine(FadeOut()); }
            Apply(Time.time);
        }

        void Apply(float t)
        {
            // marker: bob + slow turn
            if (marker)
            {
                marker.localPosition = markerBase + Vector3.up * (Mathf.Sin(t * 2.2f) * 0.18f);
                marker.localRotation = Quaternion.Euler(0f, t * 50f, 0f);
                marker.localScale = markerScale * fade;
            }
            if (markerRenderer) Glow(markerRenderer, 0.7f + 0.5f * (0.5f + 0.5f * Mathf.Sin(t * 4.4f)));
            if (ring)
            {
                float p = 0.5f + 0.5f * Mathf.Sin(t * 3f);
                ring.transform.localScale = Vector3.one * (0.92f + 0.14f * p) * Mathf.Max(0.02f, fade);
                Glow(ring, 0.4f + 0.7f * p);
            }

            // light chases along the trail towards the target
            float head = Mathf.Repeat(t / chasePeriod, 1f);
            if (trailDots != null)
                for (int i = 0; i < trailDots.Length; i++)
                {
                    var r = trailDots[i];
                    if (!r) continue;
                    float u = trailDots.Length > 1 ? i / (float)(trailDots.Length - 1) : 0f;
                    float d = Mathf.Repeat(head - u, 1f);
                    float pulse = Mathf.Exp(-d * d * 60f) + Mathf.Exp(-(1f - d) * (1f - d) * 60f);
                    Glow(r, 0.35f + 1.8f * pulse);
                    r.transform.localScale = dotScale[i] * (1f + 0.45f * pulse) * Mathf.Max(0.02f, fade);
                }

            // ghost breathes, brightening when the chase reaches the end
            if (ghostMat)
            {
                float arrive = Mathf.Exp(-Mathf.Pow(Mathf.Repeat(head, 1f) - 1f, 2f) * 40f) + Mathf.Exp(-head * head * 40f);
                float a = (ghostAlpha + 0.07f * Mathf.Sin(t * 2.4f) + 0.18f * arrive) * fade;
                var c = color; c.a = a;
                ghostMat.SetColor(ColorId, c);
                ghostMat.SetColor(EmissionId, color * a * 1.2f);
            }
        }

        void Glow(Renderer r, float k)
        {
            r.GetPropertyBlock(block);
            block.SetColor(EmissionId, color * k * fade);
            r.SetPropertyBlock(block);
        }

        IEnumerator FadeOut()
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 1.2f;
                fade = 1f - Mathf.SmoothStep(0f, 1f, t);
                yield return null;
            }
            fade = 0f;
            Apply(Time.time);
            gameObject.SetActive(false);
            foreach (var r in ghost ?? new Renderer[0]) if (r) r.gameObject.SetActive(false);
        }
    }
}
