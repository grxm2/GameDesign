using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// The light bridge forming (Stage 3). When it turns on, a beam leaves the receiver and streaks across
    /// the gap, then each segment unfurls sideways out of a line of light with a flash and a rising chime.
    /// Each segment (and its collider) is active from the moment it starts to unfurl, exactly as before.
    /// Once built, light runs along its edges, motes drift beneath, and footsteps ripple across the deck.
    /// </summary>
    public class SegmentReveal : MonoBehaviour
    {
        public GameObject[] segments;
        public float interval = 0.12f;
        [Tooltip("Where the light comes from (the receiver's crystal). Optional.")]
        public Transform origin;
        [Tooltip("Unlit additive shader for the glowing lines (optional).")]
        public Shader lightShader;
        public AudioClip chime;

        const float BeamTime = 0.42f, UnfurlTime = 0.34f;
        static readonly Color Light = new Color(0.78f, 0.95f, 1f);
        static readonly Color Rune = new Color(0.42f, 0.82f, 1f);
        static readonly Color Lilac = new Color(0.82f, 0.72f, 1f);

        Material lineMaterial;
        LineRenderer beam, edgeLeft, edgeRight;
        readonly List<LineRenderer> flashes = new List<LineRenderer>();
        readonly List<LineRenderer> runes = new List<LineRenderer>();
        float[] runeLit;
        readonly List<LineRenderer> ripples = new List<LineRenderer>();
        readonly List<Transform> motes = new List<Transform>();
        readonly Dictionary<PlayerAbility, Vector3> lastStep = new Dictionary<PlayerAbility, Vector3>();
        Vector3[] segmentCentres;
        float halfLength = 3f, halfWidth = 1.04f, built, time;
        AudioSource voice;
        bool prepared;

        public bool Built => built >= 1f;
        internal float DeckHalfLength => halfLength;

        void Prepare()
        {
            if (prepared) return;
            prepared = true;
            lineMaterial = GlowLines.MakeMaterial(lightShader);
            beam = GlowLines.Make(transform, "Forming beam", lineMaterial);
            edgeLeft = GlowLines.Make(transform, "Light edge left", lineMaterial);
            edgeRight = GlowLines.Make(transform, "Light edge right", lineMaterial);
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            GameAudio.Route(voice, AudioBus.SFX);

            segmentCentres = new Vector3[segments.Length];
            float minZ = float.MaxValue, maxZ = float.MinValue;
            for (int i = 0; i < segments.Length; i++)
            {
                var r = segments[i] ? segments[i].GetComponentInChildren<MeshRenderer>(true) : null;
                var mf = r ? r.GetComponent<MeshFilter>() : null;
                Vector3 c = mf && mf.sharedMesh ? mf.sharedMesh.bounds.center : new Vector3(0, 0, -segments.Length * 0.5f + 0.5f + i);
                segmentCentres[i] = new Vector3(0f, 0f, c.z);
                minZ = Mathf.Min(minZ, c.z - 0.5f); maxZ = Mathf.Max(maxZ, c.z + 0.5f);
                flashes.Add(GlowLines.Make(transform, "Unfurl flash " + (i + 1), lineMaterial, 5));
                runes.Add(GlowLines.Make(transform, "Hex rune " + (i + 1), lineMaterial, 7));
            }
            if (segments.Length > 0) halfLength = (maxZ - minZ) * 0.5f;
            runeLit = new float[segments.Length];
            for (int i = 0; i < 4; i++) ripples.Add(GlowLines.Make(transform, "Step ripple " + (i + 1), lineMaterial));

            // a few motes of light drifting under the deck, made from the bridge's own glowing material
            var glowRenderer = segments.Length > 0 && segments[0] ? segments[0].GetComponentInChildren<MeshRenderer>(true) : null;
            Material glowMat = glowRenderer && glowRenderer.sharedMaterials.Length > 1 ? glowRenderer.sharedMaterials[1] : null;
            if (glowMat)
            {
                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                var mesh = sphere.GetComponent<MeshFilter>().sharedMesh;
                Destroy(sphere);
                for (int i = 0; i < 12; i++)
                {
                    var m = new GameObject("Light mote " + (i + 1)).transform;
                    m.SetParent(transform, false);
                    m.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = m.gameObject.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = glowMat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    m.gameObject.SetActive(false);
                    motes.Add(m);
                }
            }
        }

        void OnEnable()
        {
            Prepare();
            foreach (var s in segments) if (s) s.SetActive(false);
            built = 0f;
            StartCoroutine(Reveal());
        }

        Vector3 Local(float x, float y, float z) => transform.TransformPoint(new Vector3(x, y, z));

        IEnumerator Reveal()
        {
            // 1. the light leaves the receiver and streaks across the gap
            Vector3 from = origin ? origin.position : Local(0f, 0.3f, -halfLength - 1f);
            Vector3 near = Local(0f, 0.12f, -halfLength), far = Local(0f, 0.12f, halfLength);
            for (float t = 0f; t < BeamTime; t += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0f, 1f, t / BeamTime);
                DrawBeam(from, near, far, u, 1f);
                yield return null;
            }

            // 2. each segment unfurls out of the beam, nearest first
            for (int i = 0; i < segments.Length; i++)
            {
                StartCoroutine(Unfurl(i));
                float wait = Mathf.Max(interval, 0.15f);
                for (float t = 0f; t < wait; t += Time.deltaTime)
                {
                    DrawBeam(from, near, far, 1f, 1f - (i + t / wait) / segments.Length * 0.6f);
                    yield return null;
                }
            }
            for (float t = 0f; t < UnfurlTime + 0.25f; t += Time.deltaTime)
            {
                DrawBeam(from, near, far, 1f, Mathf.Lerp(0.4f, 0f, t / (UnfurlTime + 0.25f)));
                yield return null;
            }
            beam.enabled = false;
            built = 1f;
            foreach (var m in motes) m.gameObject.SetActive(true);
        }

        void DrawBeam(Vector3 from, Vector3 near, Vector3 far, float reach, float strength)
        {
            // receiver -> start of the bridge -> along the deck, as far as the light has got
            Vector3 tip = Vector3.Lerp(near, far, reach);
            beam.positionCount = 3;
            beam.SetPosition(0, from);
            beam.SetPosition(1, near);
            beam.SetPosition(2, tip);
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Light, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.5f * strength, 0f), new GradientAlphaKey(0.95f * strength, 1f) });
            beam.colorGradient = g;
            beam.widthMultiplier = 0.16f * strength + 0.02f;
            beam.enabled = strength > 0.01f;
        }

        IEnumerator Unfurl(int i)
        {
            var seg = segments[i];
            if (!seg) yield break;
            var t0 = seg.transform;
            Vector3 rest = t0.localScale;
            seg.SetActive(true);                 // solid from the first frame, as before
            GameAudio.PlayAt("segment.form", t0.position, 1f, 0.9f + 0.09f * i);
            var flash = flashes[i];
            Vector3 c = transform.TransformPoint(segmentCentres[i] + Vector3.up * 0.04f);
            for (float t = 0f; t < UnfurlTime; t += Time.deltaTime)
            {
                float u = t / UnfurlTime;
                float wide = GlowLines.BackOut(u, 1.4f);
                t0.localScale = new Vector3(rest.x * Mathf.Max(0.02f, wide), rest.y * Mathf.Lerp(0.35f, 1f, Mathf.SmoothStep(0f, 1f, u)), rest.z);
                GlowLines.Rect(flash, c, transform.right, transform.forward, new Vector2(halfWidth * Mathf.Max(0.05f, wide), 0.5f),
                    new Color(1f, 1f, 1f, 0.95f * (1f - u * 0.6f)), 0.06f);
                yield return null;
            }
            t0.localScale = rest;
            runeLit[i] = 1f;
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                float u = t / 0.35f;
                GlowLines.Rect(flash, c, transform.right, transform.forward, new Vector2(halfWidth * (1f + 0.12f * u), 0.5f + 0.06f * u),
                    new Color(Light.r, Light.g, Light.b, 0.6f * (1f - u)), 0.05f);
                yield return null;
            }
            flash.enabled = false;
        }

        void Update()
        {
            if (!prepared) return;
            DrawRunes();
            if (built < 1f) return;
            time += Time.deltaTime;

            // light running along both edges, toward the islet
            GlowLines.Segment(edgeLeft, Local(-halfWidth, 0.05f, -halfLength), Local(-halfWidth, 0.05f, halfLength));
            GlowLines.Segment(edgeRight, Local(halfWidth, 0.05f, -halfLength), Local(halfWidth, 0.05f, halfLength));
            GlowLines.Flow(edgeLeft, Rune, 0.35f, 1f, time * 0.45f, 0.08f);
            GlowLines.Flow(edgeRight, Rune, 0.35f, 1f, time * 0.45f + 0.5f, 0.08f);

            // motes drift slowly beneath the deck
            for (int i = 0; i < motes.Count; i++)
            {
                float k = i / (float)motes.Count;
                float z = Mathf.Lerp(-halfLength, halfLength, Mathf.Repeat(k + time * 0.04f, 1f));
                float x = Mathf.Sin(time * 0.6f + i * 2.1f) * 0.8f;
                float y = -0.5f - 0.6f * Mathf.Repeat(k * 3.7f, 1f) + Mathf.Sin(time * 1.1f + i) * 0.12f;
                motes[i].localPosition = new Vector3(x, y, z);
                motes[i].localScale = Vector3.one * (0.06f + 0.03f * Mathf.Sin(time * 2f + i));
            }

            // footsteps send a ripple across the deck
            foreach (var who in FindObjectsByType<PlayerAbility>(FindObjectsSortMode.None))
            {
                Vector3 l = transform.InverseTransformPoint(who.transform.position);
                if (Mathf.Abs(l.x) > halfWidth + 0.1f || Mathf.Abs(l.z) > halfLength + 0.1f || l.y < -0.6f || l.y > 1.2f) { lastStep.Remove(who); continue; }
                if (!lastStep.TryGetValue(who, out var was) || (who.transform.position - was).sqrMagnitude > 0.55f * 0.55f)
                {
                    lastStep[who] = who.transform.position;
                    Ripple(Local(l.x, 0.06f, l.z), who.kind == AbilityKind.Weight ? Rune : Lilac);
                    int under = Mathf.Clamp(Mathf.RoundToInt((l.z + halfLength - 0.5f)), 0, runeLit.Length - 1);
                    runeLit[under] = 1f;
                }
            }
        }

        /// <summary>A glowing hexagon set into each segment; a slow wave of light travels along them, and they flare underfoot.</summary>
        void DrawRunes()
        {
            for (int i = 0; i < runes.Count; i++)
            {
                if (!segments[i] || !segments[i].activeSelf) { runes[i].enabled = false; continue; }
                runeLit[i] = Mathf.Max(0f, runeLit[i] - Time.deltaTime * 1.4f);
                float wave = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(time * 2.2f - i * 0.9f), 3f);
                float a = Mathf.Clamp01(0.3f + 0.45f * wave + 0.6f * runeLit[i]);
                Vector3 c = transform.TransformPoint(segmentCentres[i] + Vector3.up * 0.05f);
                GlowLines.Polygon(runes[i], c, transform.right, transform.forward, 0.3f + 0.08f * runeLit[i], 6, 30f + time * 12f,
                    new Color(Rune.r, Rune.g, Rune.b, a), 0.045f + 0.03f * runeLit[i]);
            }
        }

        void Ripple(Vector3 at, Color color)
        {
            foreach (var line in ripples)
                if (!line.enabled) { StartCoroutine(RippleRun(line, at, color)); return; }
        }

        IEnumerator RippleRun(LineRenderer line, Vector3 at, Color color)
        {
            line.enabled = true;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                float u = t / 0.6f;
                GlowLines.Ring(line, at, transform.right, transform.forward, Mathf.Lerp(0.15f, 0.95f, 1f - (1f - u) * (1f - u)),
                    new Color(color.r, color.g, color.b, 0.9f * (1f - u)), 0.08f * (1f - u) + 0.015f);
                yield return null;
            }
            line.enabled = false;
        }

        void OnDestroy()
        {
            if (lineMaterial) Destroy(lineMaterial);
        }
    }
}
