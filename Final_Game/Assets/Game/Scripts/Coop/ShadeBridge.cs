using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Shadow bridge (Stage 3). The moon crystal lights the gap from a fixed direction; the bridge tiles
    /// (<see cref="ShadeTile"/>) are only solid inside the shadow a Giant Ember casts while walking the
    /// moon ledge above. The shadow is the projection of Ember's body along the light direction onto
    /// the deck. A dark pool with a moonlit rim shows where it falls.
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
        [Tooltip("Unlit additive shader for the glowing lines (optional).")]
        public Shader lightShader;
        [Tooltip("Soft crystal tick when a tile hardens (optional).")]
        public AudioClip hardenSound;

        static readonly Color Moon = new Color(0.62f, 0.9f, 1f);
        static readonly Color Dusk = new Color(0.72f, 0.62f, 1f);

        PlayerAbility ember;
        Collider emberBody;
        Vector3 emberCentre;
        LineRenderer rim, rimInner, railLeft, railRight;
        AudioSource tick;
        float glow, time, lastTick;

        public bool HasShadow { get; private set; }
        public Vector3 ShadowPoint { get; private set; }
        public float DeckY => transform.position.y;
        public Material LineMaterial { get; private set; }

        void Awake()
        {
            LineMaterial = GlowLines.MakeMaterial(lightShader);
            rim = GlowLines.Make(transform, "Shadow rim", LineMaterial);
            rimInner = GlowLines.Make(transform, "Shadow rim inner", LineMaterial);
            railLeft = GlowLines.Make(transform, "Moon edge left", LineMaterial);
            railRight = GlowLines.Make(transform, "Moon edge right", LineMaterial);
            tick = gameObject.AddComponent<AudioSource>();
            tick.playOnAwake = false;
            tick.spatialBlend = 0f;
            GameAudio.Route(tick, AudioBus.SFX);
        }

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
                    emberCentre = c;
                    HasShadow = true;
                }
            }
            bool show = HasShadow && NearDeck(ShadowPoint);
            if (shadowBlob)
            {
                if (shadowBlob.gameObject.activeSelf != show) shadowBlob.gameObject.SetActive(show);
                if (show) shadowBlob.position = new Vector3(ShadowPoint.x, DeckY + 0.24f, ShadowPoint.z);
            }
            DrawLight(show);
        }

        void DrawLight(bool show)
        {
            time += Time.deltaTime;
            glow = Mathf.MoveTowards(glow, show ? 1f : 0f, Time.deltaTime * (show ? 5f : 2.5f));
            float pulse = 0.5f + 0.5f * Mathf.Sin(time * 3.2f);

            // the bridge's outline stays visible even while every tile is see-through
            Vector3 right = transform.right, forward = transform.forward;
            float half = length * 0.5f;
            Vector3 y = Vector3.up * 0.04f;
            GlowLines.Segment(railLeft, transform.position - right * 1.03f - forward * half + y, transform.position - right * 1.03f + forward * half + y);
            GlowLines.Segment(railRight, transform.position + right * 1.03f - forward * half + y, transform.position + right * 1.03f + forward * half + y);
            float flowBase = Mathf.Lerp(0.18f, 0.4f, glow), flowPeak = Mathf.Lerp(0.6f, 0.95f, glow);
            GlowLines.Flow(railLeft, Moon, flowBase, flowPeak, time * 0.35f, 0.06f);
            GlowLines.Flow(railRight, Moon, flowBase, flowPeak, time * 0.35f + 0.25f, 0.06f);

            if (glow <= 0.01f)
            {
                rim.enabled = rimInner.enabled = false;
                return;
            }
            Vector3 pool = new Vector3(ShadowPoint.x, DeckY + 0.07f, ShadowPoint.z);
            if (shadowBlob) shadowBlob.localScale = new Vector3(2.3f, 0.004f, 2.3f) * (0.96f + 0.04f * pulse);


            GlowLines.Ring(rim, pool, right, forward, shadowRadius * (0.97f + 0.03f * pulse), new Color(Moon.r, Moon.g, Moon.b, 0.85f * glow), 0.07f);
            GlowLines.Ring(rimInner, pool + Vector3.up * 0.005f, right, forward, shadowRadius * (0.55f + 0.35f * Mathf.Repeat(time * 0.8f, 1f)),
                new Color(Dusk.r, Dusk.g, Dusk.b, 0.45f * glow * (1f - Mathf.Repeat(time * 0.8f, 1f))), 0.05f);
        }

        /// <summary>A quiet crystal tick, rate-limited so a moving shadow does not rattle.</summary>
        public void Tick(float pitch)
        {
            if (!hardenSound || Time.time - lastTick < 0.07f) return;
            lastTick = Time.time;
            tick.pitch = pitch;
            tick.PlayOneShot(hardenSound, 0.16f);
        }

        bool NearDeck(Vector3 p)
        {
            var l = transform.InverseTransformPoint(p);
            return Mathf.Abs(l.x) < 2.5f && Mathf.Abs(l.z) < length * 0.5f + 1.5f;
        }

        void OnDestroy()
        {
            if (LineMaterial) Destroy(LineMaterial);
        }

        [HideInInspector] public float length = 8f;
    }
}
