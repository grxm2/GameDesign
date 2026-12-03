using System.Collections;
using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Makes the sleeping wind vent read as a puzzle and wakes it with a show.
    ///  - before: a floating wind marker bobs over the summit switch, and wisps chase from the
    ///    switch down the cliff to the vent, so players see the vent is powered from up there;
    ///    the vent itself sits visible but asleep, breathing faintly.
    ///  - the switch (instructor's HitAndShowHide) turns the updraft on; this then plays the wake:
    ///    a gust orb races down the wisp trail, the vent shudders and bursts, the three wind tubes
    ///    spiral up out of it one by one with leaves flying, and only then the column starts lifting.
    /// </summary>
    public class UpdraftWake : MonoBehaviour
    {
        [Header("Links")]
        public GameObject updraft;            // shown by the switch
        public Transform[] tubes;             // start tiny, grow up out of the vent
        public Vector3[] tubeScale;
        public Collider column;               // disabled until the wind is fully up
        public Transform vent;
        public Renderer[] ventRenderers;      // hidden while asleep; the ghost stands in
        public GameObject ghost;
        public Light ventLight;
        public Transform switchPoint;

        [Header("Cues")]
        public Renderer[] trailDots;           // from the switch down to the vent
        public Transform marker;               // floating marker over the switch
        public Renderer markerRenderer;
        public Renderer ring;
        public Color windColor = new Color(0.62f, 0.93f, 1f);
        public float chasePeriod = 2.4f;

        [Header("Timing")]
        public float raceTime = 1.3f, growTime = 1.1f;

        [Header("Juice")]
        public AudioSource audioSource;
        public AudioClip launchClip, rumbleClip, whooshClip;
        [TextArea] public string wokenHint = "The wind vent is awake! Tide, turn Feather (,) and ride the updraft up.";

        Material[] dotMats;
        Material markerMat, ringMat;
        Material[] ghostMats;
        Vector3 markerBase, ventBase, markerScale = Vector3.one;
        bool started, done;
        const float MinScale = 0.02f;

        void Start()
        {
            dotMats = new Material[trailDots.Length];
            for (int i = 0; i < trailDots.Length; i++) { dotMats[i] = trailDots[i].material; dotMats[i].EnableKeyword("_EMISSION"); }
            if (markerRenderer) { markerMat = markerRenderer.material; markerMat.EnableKeyword("_EMISSION"); }
            if (ghost)
            {
                var rs = ghost.GetComponentsInChildren<Renderer>();
                var list = new System.Collections.Generic.List<Material>();
                foreach (var r in rs) list.AddRange(r.materials);
                ghostMats = list.ToArray();
            }
            if (ring) { ringMat = ring.material; ringMat.EnableKeyword("_EMISSION"); }
            if (marker) { markerBase = marker.localPosition; markerScale = marker.localScale; }
            if (vent) ventBase = vent.localPosition;
            if (!updraft || !updraft.activeInHierarchy) Shrink();
        }

        void Update()
        {
            if (!started && updraft && updraft.activeInHierarchy) { started = true; StartCoroutine(Wake()); }
            if (!started) Idle();
        }

        void Shrink()
        {
            for (int i = 0; i < tubes.Length; i++) if (tubes[i]) tubes[i].localScale = new Vector3(tubeScale[i].x, tubeScale[i].y * MinScale, tubeScale[i].z);
            if (column) column.enabled = false;
        }

        // marker bobbing over the switch, wisps flowing from the switch to the vent, vent dozing
        void Idle()
        {
            float t = (Time.time % chasePeriod) / chasePeriod;
            int n = trailDots.Length;
            for (int i = 0; i < n; i++)
            {
                float pos = n > 1 ? i / (float)(n - 1) : 0f;
                float bump = Mathf.Clamp01(1f - Mathf.Abs(t * 1.25f - pos) * 7f);
                Glow(dotMats[i], 0.3f + 1.6f * bump);
                trailDots[i].transform.localScale = Vector3.one * (1f + 0.4f * bump);
            }
            float arrive = Mathf.Clamp01(1f - Mathf.Abs(t * 1.25f - 1.08f) * 5f);
            SetGhost(0.16f + 0.08f * Mathf.Sin(Time.time * 2.4f) + 0.22f * arrive);
            if (marker)
            {
                marker.localPosition = markerBase + Vector3.up * Mathf.Sin(Time.time * 2.2f) * 0.18f;
                marker.Rotate(0f, 70f * Time.deltaTime, 0f, Space.World);
            }
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
            Glow(markerMat, 0.8f + 0.7f * beat);
            Glow(ringMat, 0.5f + 0.9f * beat);
            if (ring) ring.transform.localScale = Vector3.one * (1f + 0.08f * beat);
            if (ventLight) ventLight.intensity = 0.15f + 0.1f * Mathf.Sin(Time.time * 1.4f);
        }

        // Through GameAudio: mixer bus + heard by whichever player is nearer (split screen).
        static void Sfx(AudioClip clip, float volume, Vector3 at) =>
            GameAudio.PlayAt(clip, at, volume, AudioBus.SFX, GameAudio.Vary(0.05f));

        IEnumerator Wake()
        {
            Shrink();
            Sfx(launchClip, 0.9f, transform.position);

            // 1. a gust orb leaves the switch and races down the wisps to the vent
            var orb = MakeOrb();
            int n = trailDots.Length;
            for (float t = 0; t < raceTime; t += Time.deltaTime)
            {
                float f = t / raceTime * (n - 1);
                int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, Mathf.Max(0, n - 2));
                if (n > 1) orb.position = Vector3.Lerp(trailDots[i].transform.position, trailDots[i + 1].transform.position, f - i) + Vector3.up * 0.3f;
                for (int j = 0; j < n; j++)
                {
                    Glow(dotMats[j], 0.3f + 2.4f * Mathf.Clamp01(f - j + 1f));
                    trailDots[j].transform.localScale = Vector3.one * (1f + 0.5f * Mathf.Clamp01(1f - Mathf.Abs(f - j)));
                }
                if (marker) marker.localScale = markerScale * Mathf.Max(MinScale, 1f - t / (raceTime * 0.5f));
                Glow(ringMat, Mathf.Lerp(2f, 0.3f, t / raceTime));
                SetGhost(0.2f + 0.3f * (t / raceTime));
                if (Random.value < 0.6f) Puffs(orb.position, 1, 1f, windColor, 0.12f);
                yield return null;
            }
            Destroy(orb.gameObject);
            if (marker) marker.gameObject.SetActive(false);

            // 2. the vent shudders and bursts
            Sfx(rumbleClip, 0.8f, vent ? vent.position : transform.position);
            for (float t = 0; t < 0.45f; t += Time.deltaTime)
            {
                if (vent) vent.localPosition = ventBase + new Vector3(Random.Range(-1f, 1f), Random.Range(0f, 1f), Random.Range(-1f, 1f)) * 0.03f * (1f - t / 0.45f);
                if (ventLight) ventLight.intensity = Mathf.Lerp(0.2f, 1.4f, t / 0.45f);
                yield return null;
            }
            if (vent) vent.localPosition = ventBase;
            ShowVent();
            Vector3 c = vent ? vent.position + Vector3.up * 0.3f : transform.position;
            for (int k = 0; k < 14; k++)
            {
                float a = k / 14f * Mathf.PI * 2f;
                var p = Puff(c, new Vector3(Mathf.Cos(a), 0.25f, Mathf.Sin(a)) * 5f, Color.white, 0.32f);
                p.name = "Gust";
            }

            // 3. the wind tubes spiral up out of the vent one by one, leaves flying up with them
            Sfx(whooshClip, 0.9f, c);
            float total = growTime + 0.15f * tubes.Length;
            for (float t = 0; t <= total; t += Time.deltaTime)
            {
                for (int i = 0; i < tubes.Length; i++)
                {
                    if (!tubes[i]) continue;
                    float u = Mathf.Clamp01((t - i * 0.15f) / growTime);
                    tubes[i].localScale = new Vector3(tubeScale[i].x, tubeScale[i].y * Mathf.Max(MinScale, Back(u)), tubeScale[i].z);
                }
                if (Random.value < 0.7f)
                {
                    float a = Random.value * Mathf.PI * 2f;
                    var at = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.7f;
                    Puffs(at, 1, 0f, new Color(0.55f, 0.85f, 0.4f), 0.14f, new Vector3(-Mathf.Sin(a) * 2f, 9f, Mathf.Cos(a) * 2f));
                }
                if (ventLight) ventLight.intensity = Mathf.Lerp(1.4f, 0.7f, t / total);
                SetGhost(Mathf.Lerp(0.5f, 0f, t / total));
                yield return null;
            }
            Finish();
            if (GameHUD.Instance)
            {
                GameAudio.Play("puzzle.solve");
                if (!string.IsNullOrEmpty(wokenHint)) GameHUD.Instance.ShowHint(wokenHint, 5f);
            }
            for (float t = 0; t < 1.2f; t += Time.deltaTime)
            {
                for (int j = 0; j < n; j++) Glow(dotMats[j], Mathf.Lerp(2.7f, 0.5f, t / 1.2f));
                yield return null;
            }
        }

        void Finish()
        {
            done = true;
            for (int i = 0; i < tubes.Length; i++) if (tubes[i]) tubes[i].localScale = tubeScale[i];
            if (column) column.enabled = true;
            if (marker) marker.gameObject.SetActive(false);
            if (vent) vent.localPosition = ventBase;
            ShowVent();
            if (ghost) ghost.SetActive(false);
        }

        void ShowVent()
        {
            if (ventRenderers != null) foreach (var r in ventRenderers) if (r) r.enabled = true;
        }

        void SetGhost(float alpha)
        {
            if (ghostMats == null) return;
            foreach (var m in ghostMats)
            {
                Color c = windColor; c.a = alpha;
                if (m.HasProperty("_Color")) m.SetColor("_Color", c);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", windColor * alpha * 1.2f);
            }
        }

        void OnDisable() { if (started && !done) Finish(); }

        static float Back(float x) { const float c = 1.7f; x -= 1f; return 1f + (c + 1f) * x * x * x + c * x * x; }

        void Glow(Material m, float k)
        {
            if (m && m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", windColor * k);
        }

        Transform MakeOrb()
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(s.GetComponent<Collider>());
            s.name = "GustOrb";
            s.transform.localScale = Vector3.one * 0.32f;
            var r = s.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.material.color = Color.Lerp(windColor, Color.white, 0.5f);
            r.material.EnableKeyword("_EMISSION");
            r.material.SetColor("_EmissionColor", windColor * 2f);
            var l = s.AddComponent<Light>();
            l.type = LightType.Point; l.color = windColor; l.range = 3f; l.intensity = 1.6f; l.shadows = LightShadows.None;
            s.transform.position = switchPoint ? switchPoint.position + Vector3.up * 0.4f : transform.position;
            return s.transform;
        }

        static void Puffs(Vector3 at, int count, float speed, Color c, float size, Vector3? velocity = null)
        {
            for (int i = 0; i < count; i++)
            {
                var v = velocity ?? (Random.onUnitSphere + Vector3.up * 0.6f).normalized * speed * Random.Range(0.6f, 1.2f);
                Puff(at + Random.insideUnitSphere * 0.12f, v, c, size);
            }
        }

        static GameObject Puff(Vector3 at, Vector3 velocity, Color c, float size)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(p.GetComponent<Collider>());
            p.name = "Leaf";
            p.transform.position = at;
            p.transform.rotation = Random.rotation;
            p.transform.localScale = new Vector3(size, size * 0.3f, size * 0.7f);
            var r = p.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.material.color = c;
            p.AddComponent<PoofPuff>().velocity = velocity;
            return p;
        }
    }
}
