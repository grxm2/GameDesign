using System.Collections;
using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Ties the hedge-hollow switch to the vine bridge so players can see the link:
    ///  - before: a trail of glowing seeds runs from the hedge hollow to a pulsing "ghost" bridge,
    ///    with a light chasing along it toward the gap;
    ///  - when the course HitAndShowHide switch shows the bridge: a seed of light leaps out of the
    ///    hollow, races along the trail, and the bridge grows plank by plank with vines unrolling,
    ///    leaf puffs and a final bloom. The gap stays closed until the bridge is fully grown.
    /// </summary>
    public class VineBridgeGrow : MonoBehaviour
    {
        [Header("Link")]
        public GameObject bridge;
        public Transform switchPoint;
        public GameObject[] gapBlockers;

        [Header("Trail (hollow -> bridge head)")]
        public Renderer[] trailDots;
        public Color trailColor = new Color(0.55f, 1f, 0.5f);
        public float chasePeriod = 2.2f;

        [Header("Bridge parts (all start shrunk)")]
        public Transform[] planks;          // grove end first
        public Vector3[] plankScale;
        public Transform posts;
        public Transform unroll;            // ropes, knots and vines, pivot at the grove end
        public GameObject ghost;

        [Header("Timing")]
        public float leapTime = 0.9f, trailTime = 1.1f, growTime = 1.8f;

        [Header("Juice")]
        public AudioSource audioSource;
        public AudioClip launchClip, growClip, popClip;
        public Color leafColor = new Color(0.45f, 0.82f, 0.38f);
        [TextArea] public string grownHint = "Ember's hedge switch grew the vine bridge! Tide, you can cross now.";

        Material[] dotMats, ghostMats;
        bool started, grown;
        float glowAll;
        public bool IsGrown => grown;

        void Start()
        {
            dotMats = new Material[trailDots.Length];
            for (int i = 0; i < trailDots.Length; i++) dotMats[i] = trailDots[i].material;
            if (ghost)
            {
                var rs = ghost.GetComponentsInChildren<Renderer>();
                ghostMats = new Material[rs.Length];
                for (int i = 0; i < rs.Length; i++) ghostMats[i] = rs[i].material;
            }
        }

        void Update()
        {
            if (!started && bridge && bridge.activeInHierarchy) { started = true; StartCoroutine(Grow()); }
            if (!started) IdlePulse();
        }

        // light chasing from the hollow to the gap, and the ghost bridge breathing when it arrives
        void IdlePulse()
        {
            float t = (Time.time % chasePeriod) / chasePeriod;
            int n = trailDots.Length;
            for (int i = 0; i < n; i++)
            {
                float pos = n > 1 ? i / (float)(n - 1) : 0f;
                float d = Mathf.Abs(t * 1.25f - pos);
                float bump = Mathf.Clamp01(1f - d * 7f);
                SetGlow(dotMats[i], 0.35f + 1.8f * bump);
                trailDots[i].transform.localScale = Vector3.one * (1f + 0.35f * bump);
            }
            float arrive = Mathf.Clamp01(1f - Mathf.Abs(t * 1.25f - 1.08f) * 5f);
            SetGhost(0.16f + 0.08f * Mathf.Sin(Time.time * 2.4f) + 0.22f * arrive);
        }

        // Through GameAudio: mixer bus + heard by whichever player is nearer (split screen).
        static void Sfx(string sound, float volume, Vector3 at) =>
            GameAudio.PlayAt(sound, at, volume);

        IEnumerator Grow()
        {
            // keep everything shrunk for the first frame the bridge is active
            ShrinkAll();
            RevealShot.Show(new[] { bridge }, leapTime + trailTime + growTime - 1.2f);
            Sfx("vine.launch", 1f, switchPoint ? switchPoint.position : transform.position);

            // 1. seed of light leaps out of the hollow and over the hedge
            var seed = MakeSeed();
            Vector3 a = switchPoint ? switchPoint.position + Vector3.up * 0.3f : transform.position;
            Vector3 b = trailDots.Length > 0 ? trailDots[0].transform.position + Vector3.up * 0.25f : a;
            for (float t = 0; t < leapTime; t += Time.deltaTime)
            {
                float k = t / leapTime;
                seed.position = Vector3.Lerp(a, b, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 3.2f;
                if (Random.value < 0.5f) Sparkle(seed.position, 1, 0.8f, trailColor);
                yield return null;
            }

            // 2. it races along the trail, lighting every seed it passes
            int n = trailDots.Length;
            for (float t = 0; t < trailTime; t += Time.deltaTime)
            {
                float f = t / trailTime * (n - 1);
                int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, Mathf.Max(0, n - 2));
                if (n > 1) seed.position = Vector3.Lerp(trailDots[i].transform.position, trailDots[i + 1].transform.position, f - i) + Vector3.up * 0.3f;
                for (int j = 0; j < n; j++)
                {
                    float lit = Mathf.Clamp01(f - j + 1f);
                    SetGlow(dotMats[j], 0.35f + 2.6f * lit);
                    trailDots[j].transform.localScale = Vector3.one * (1f + 0.5f * Mathf.Clamp01(1f - Mathf.Abs(f - j)));
                }
                if (Random.value < 0.6f) Sparkle(seed.position, 1, 1f, trailColor);
                SetGhost(0.2f + 0.3f * (t / trailTime));
                yield return null;
            }
            Sparkle(seed.position, 10, 2.6f, trailColor);
            Destroy(seed.gameObject);

            // 3. the bridge grows from the grove end: posts sprout, vines unroll, planks drop in
            Sfx("vine.grow", 1f, posts ? posts.position : transform.position);
            int pc = planks.Length;
            var popped = new bool[pc];
            for (float t = 0; t <= growTime + 0.45f; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / growTime);
                if (posts) posts.localScale = new Vector3(1f, Mathf.Max(MinScale, Back(Mathf.Clamp01(t / 0.45f))), 1f);
                if (unroll) unroll.localScale = new Vector3(1f, Mathf.Lerp(0.3f, 1f, Smooth(k)), Mathf.Max(MinScale, Smooth(k)));
                for (int i = 0; i < pc; i++)
                {
                    float start = (pc > 1 ? i / (float)(pc - 1) : 0f) * growTime * 0.85f;
                    float u = Mathf.Clamp01((t - start) / 0.32f);
                    var p = planks[i];
                    p.localScale = plankScale[i] * Mathf.Max(MinScale, Back(u));
                    p.localRotation = Quaternion.Euler((1f - u) * 35f, 0f, (1f - u) * (i % 2 == 0 ? 20f : -20f));
                    if (u > 0f && !popped[i])
                    {
                        popped[i] = true;
                        Sparkle(p.position + Vector3.up * 0.1f, 2, 1.4f, leafColor);
                        if (i % 2 == 0) Sfx("vine.pop", 1f, p.position);
                    }
                }
                SetGhost(Mathf.Lerp(0.5f, 0f, k));
                yield return null;
            }

            // 4. bloom: open the gap, fade the trail to a calm glow, tell the players
            Finish();
            if (bridge) Sparkle(bridge.transform.position + Vector3.up * 0.5f, 18, 3.2f, leafColor);
            if (GameHUD.Instance)
            {
                GameAudio.Play("puzzle.solve");
                if (!string.IsNullOrEmpty(grownHint)) GameHUD.Instance.ShowHint(grownHint, 4.5f);
            }
            for (float t = 0; t < 1.2f; t += Time.deltaTime)
            {
                for (int j = 0; j < n; j++) SetGlow(dotMats[j], Mathf.Lerp(2.9f, 0.6f, t / 1.2f));
                yield return null;
            }
        }

        void ShrinkAll()
        {
            for (int i = 0; i < planks.Length; i++) planks[i].localScale = plankScale[i] * MinScale;
            if (posts) posts.localScale = new Vector3(1f, MinScale, 1f);
            if (unroll) unroll.localScale = new Vector3(1f, 0.3f, MinScale);
        }

        void Finish()
        {
            grown = true;
            for (int i = 0; i < planks.Length; i++) { planks[i].localScale = plankScale[i]; planks[i].localRotation = Quaternion.identity; }
            if (posts) posts.localScale = Vector3.one;
            if (unroll) unroll.localScale = Vector3.one;
            if (ghost) ghost.SetActive(false);
            if (gapBlockers != null) foreach (var g in gapBlockers) if (g) g.SetActive(false);
        }

        void OnDisable() { if (started && !grown) Finish(); }

        // Never squash a part to exactly zero: a zero-height mesh gets infinite lighting normals,
        // and the camera bloom spreads those broken pixels into a big white blob over the bridge.
        const float MinScale = 0.02f;

        static float Smooth(float x) => x * x * (3f - 2f * x);
        static float Back(float x) { const float c = 1.9f; x -= 1f; return 1f + (c + 1f) * x * x * x + c * x * x; }

        void SetGlow(Material m, float k)
        {
            if (!m) return;
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", trailColor * k);
        }

        void SetGhost(float alpha)
        {
            if (ghostMats == null) return;
            foreach (var m in ghostMats)
            {
                Color c = trailColor; c.a = alpha;
                if (m.HasProperty("_Color")) m.SetColor("_Color", c);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", trailColor * alpha * 1.4f);
            }
        }

        Transform MakeSeed()
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(s.GetComponent<Collider>());
            s.name = "VineSeed";
            s.transform.localScale = Vector3.one * 0.35f;
            var r = s.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.material.color = Color.Lerp(trailColor, Color.white, 0.5f);
            r.material.EnableKeyword("_EMISSION");
            r.material.SetColor("_EmissionColor", trailColor * 2.5f);
            var l = s.AddComponent<Light>();
            l.type = LightType.Point; l.color = trailColor; l.range = 4f; l.intensity = 2.2f; l.shadows = LightShadows.None;
            return s.transform;
        }

        static void Sparkle(Vector3 at, int count, float speed, Color c)
        {
            for (int i = 0; i < count; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(p.GetComponent<Collider>());
                p.name = "Leaf";
                p.transform.position = at + Random.insideUnitSphere * 0.15f;
                p.transform.rotation = Random.rotation;
                p.transform.localScale = new Vector3(0.16f, 0.04f, 0.1f);
                var r = p.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.material.color = c;
                r.material.EnableKeyword("_EMISSION");
                r.material.SetColor("_EmissionColor", c * 0.6f);
                p.AddComponent<PoofPuff>().velocity = (Random.onUnitSphere + Vector3.up * 0.8f).normalized * speed * Random.Range(0.6f, 1.2f);
            }
        }
    }
}
