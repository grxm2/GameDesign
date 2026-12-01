using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Makes a weight plate easy to spot and read: a glowing ring with a slow ripple, and
    /// floating gems above it, one per weight point needed, that fill up as players stand on it.
    /// On activation everything flashes green with a little burst; nothing is ever hidden.
    /// </summary>
    public class PlateBeacon : MonoBehaviour
    {
        public WeightPlate plate;
        public Renderer ring, ripple;
        public Transform gemRoot;
        public Renderer[] gems;
        public Color color = new Color(0.44f, 0.85f, 0.94f);
        public Color activeColor = new Color(0.5f, 1f, 0.55f);
        public Color emptyGem = new Color(0.9f, 0.92f, 0.95f);
        public float ripplePeriod = 1.7f, rippleGrow = 0.5f;

        Material ringMat, rippleMat;
        Material[] gemMats;
        Vector3 gemRootBase, rippleBase;
        Vector3[] gemBase;
        float[] pop;
        float shown, flash, rippleT;
        bool wasActive;
        int lastLit;

        void Start()
        {
            if (!plate) plate = GetComponentInChildren<WeightPlate>();
            if (ring) ringMat = ring.material;
            if (ripple) { rippleMat = ripple.material; rippleBase = ripple.transform.localScale; }
            if (gemRoot) gemRootBase = gemRoot.localPosition;
            gemMats = new Material[gems.Length];
            gemBase = new Vector3[gems.Length];
            pop = new float[gems.Length];
            for (int i = 0; i < gems.Length; i++)
            {
                gemMats[i] = gems[i].material;
                gemBase[i] = gems[i].transform.localPosition;
            }
        }

        void Update()
        {
            if (!plate) return;
            float dt = Time.deltaTime, time = Time.time;
            bool act = plate.Active;
            float weight = act ? gems.Length : Mathf.Min(plate.CurrentWeight, gems.Length);
            shown = Mathf.MoveTowards(shown, weight, dt * 5f);

            if (act && !wasActive)
            {
                flash = 1f;
                for (int i = 0; i < pop.Length; i++) pop[i] = 1f + i * 0.15f;
                Burst();
            }
            wasActive = act;
            flash = Mathf.MoveTowards(flash, 0f, dt * 1.4f);

            Color c = act ? activeColor : color;

            // ring: steady glow with a breathing pulse; much brighter while pressed
            if (ringMat)
            {
                float pulse = act ? 1.6f + 0.25f * Mathf.Sin(time * 2f) : 0.9f + 0.45f * Mathf.Sin(time * 3f);
                SetColor(ringMat, c, c * (pulse + flash * 3f));
            }

            // ripple: an outward wave that calls players over (slower and calmer once it is active)
            if (ripple && rippleMat)
            {
                rippleT += dt / (act ? ripplePeriod * 1.6f : ripplePeriod);
                if (rippleT > 1f) rippleT -= 1f;
                float e = 1f - (1f - rippleT) * (1f - rippleT);
                ripple.transform.localScale = new Vector3(rippleBase.x * (1f + rippleGrow * e), rippleBase.y, rippleBase.z * (1f + rippleGrow * e));
                Color rc = c; rc.a = (1f - rippleT) * (act ? 0.45f : 0.7f);
                SetColor(rippleMat, rc, c * (1f - rippleT) * 1.2f);
            }

            // gems: one per weight point, filling as weight arrives
            int lit = Mathf.FloorToInt(shown + 0.001f);
            if (lit > lastLit) for (int i = lastLit; i < lit && i < pop.Length; i++) pop[i] = Mathf.Max(pop[i], 1f);
            lastLit = lit;
            if (gemRoot) gemRoot.localPosition = gemRootBase + Vector3.up * (Mathf.Sin(time * 2.1f) * 0.1f + flash * 0.25f);
            for (int i = 0; i < gems.Length; i++)
            {
                float fill = Mathf.Clamp01(shown - i);
                pop[i] = Mathf.MoveTowards(pop[i], 0f, dt * 2.5f);
                float p = Mathf.Min(pop[i], 1f);
                float s = Mathf.Lerp(0.75f, 1f, fill) * (1f + Mathf.Sin(p * Mathf.PI) * 0.55f);
                var tr = gems[i].transform;
                tr.localScale = Vector3.one * s;
                tr.localPosition = gemBase[i] + Vector3.up * (Mathf.Sin(time * 2.6f + i * 1.3f) * 0.05f + Mathf.Sin(p * Mathf.PI) * 0.18f);
                tr.localRotation = Quaternion.Euler(0f, time * (fill > 0.99f ? 120f : 40f) + i * 40f, 0f);
                Color body = Color.Lerp(emptyGem, c, fill);
                SetColor(gemMats[i], body, c * (fill * (act ? 1.8f : 1.3f) + flash * 2f) + emptyGem * 0.12f * (1f - fill));
            }
        }

        static void SetColor(Material m, Color albedo, Color emission)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", albedo);
            if (m.HasProperty("_Color")) m.SetColor("_Color", albedo);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission);
        }

        void Burst()
        {
            Vector3 at = transform.position + Vector3.up * 0.3f;
            for (int i = 0; i < 12; i++)
            {
                var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(spark.GetComponent<Collider>());
                spark.name = "PlateSpark";
                spark.transform.position = at;
                spark.transform.localScale = Vector3.one * 0.2f;
                var r = spark.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.material.color = Color.Lerp(activeColor, Color.white, 0.4f);
                r.material.EnableKeyword("_EMISSION");
                r.material.SetColor("_EmissionColor", activeColor * 1.5f);
                float a = i * Mathf.PI * 2f / 12f;
                spark.AddComponent<PoofPuff>().velocity = new Vector3(Mathf.Cos(a), 1.1f, Mathf.Sin(a)) * 3.2f;
            }
        }
    }
}
