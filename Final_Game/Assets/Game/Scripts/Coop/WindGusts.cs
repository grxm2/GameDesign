using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SkyIsle
{
    /// <summary>
    /// Look of the gale across the Stage 3 causeway (visual only; the push lives in <see cref="WindStream"/>).
    /// Soft white wind ribbons with a lilac under-stroke race across the gap, wave as they go and some
    /// end in a curl; small crystal flakes tumble along with them. When the harp stills the wind
    /// (the WindStream object is switched off) the gusts slow and fade into a few lazy wisps, and they
    /// build back up if the wind returns.
    /// </summary>
    public class WindGusts : MonoBehaviour
    {
        public GameObject windStream;
        [Tooltip("Extent of the wind volume: x along the wind, y height, z along the causeway.")]
        public Vector3 size = new Vector3(3.4f, 4.5f, 8f);
        public Vector3 localDirection = Vector3.right;
        public Shader lineShader;
        public int ribbonCount = 14;
        public int flakeCount = 24;

        static readonly Color Core = new Color(0.97f, 0.99f, 1f);
        static readonly Color Under = new Color(0.42f, 0.38f, 0.78f);

        class Ribbon
        {
            public LineRenderer core, under;
            public List<Vector3> pts = new List<Vector3>();
            public List<float> cum = new List<float>();
            public float total, head, len, speed, amp, phase, delay, scale;
        }

        class Flake
        {
            public Transform t;
            public Vector3 pos, spinAxis;
            public float speed, bob, phase, spin, size;
        }

        readonly List<Ribbon> ribbons = new List<Ribbon>();
        readonly List<Flake> flakes = new List<Flake>();
        Material material;
        Vector3 origin, R, U, F;
        float intensity = 1f, time;
        const int Samples = 26;

        void Start()
        {
            Transform frame = windStream ? windStream.transform : transform;
            origin = frame.position;
            R = frame.TransformDirection(localDirection).normalized;
            U = Vector3.up;
            F = Vector3.Cross(R, U).normalized;
            material = GlowLines.MakeMaterial(lineShader);
            material.renderQueue = 3100;
            intensity = windStream && windStream.activeInHierarchy ? 1f : 0f;

            for (int i = 0; i < ribbonCount; i++)
            {
                var r = new Ribbon
                {
                    under = Line("Gust shade " + i),
                    core = Line("Gust " + i),
                };
                Respawn(r, true);
                ribbons.Add(r);
            }

            var mesh = FlakeMesh();
            for (int i = 0; i < flakeCount; i++)
            {
                var go = new GameObject("Wind flake " + i);
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = material;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                var f = new Flake
                {
                    t = go.transform,
                    pos = new Vector3(Random.Range(-Half - 2f, Half + 2f), Random.Range(0.3f, 2.8f), Random.Range(-size.z * 0.5f, size.z * 0.5f)),
                    spinAxis = Random.onUnitSphere,
                    speed = Random.Range(5.5f, 8.5f),
                    bob = Random.Range(0.15f, 0.45f),
                    phase = Random.Range(0f, 10f),
                    spin = Random.Range(240f, 520f),
                    size = Random.Range(0.12f, 0.2f),
                };
                flakes.Add(f);
            }
        }

        float Half => size.x * 0.5f;

        LineRenderer Line(string name)
        {
            var line = GlowLines.Make(transform, name, material, Samples);
            line.numCapVertices = 4;
            line.textureMode = LineTextureMode.Stretch;
            line.alignment = LineAlignment.View;
            return line;
        }

        Vector3 World(Vector3 local) => origin + R * local.x + U * local.y + F * local.z;

        // A gust path in local wind space (x along the wind): a long gentle wave, and sometimes a curl at the end.
        void Respawn(Ribbon r, bool first)
        {
            r.pts.Clear();
            r.cum.Clear();
            float z = Random.Range(-size.z * 0.5f + 0.4f, size.z * 0.5f - 0.4f);
            float y = Random.Range(0.35f, 2.7f);
            float x0 = -Half - 2.4f, x1 = Half + Random.Range(1.4f, 3.2f);
            float rise = Random.Range(-0.35f, 0.55f);
            for (int i = 0; i <= 40; i++)
            {
                float u = i / 40f;
                r.pts.Add(new Vector3(Mathf.Lerp(x0, x1, u), y + rise * u * u, z + Mathf.Sin(u * 2.4f + z) * 0.25f));
            }
            if (Random.value < 0.4f)
            {
                // the classic storybook curl: loop up and back over itself, tightening
                Vector3 end = r.pts[r.pts.Count - 1];
                float rad = Random.Range(0.32f, 0.5f);
                Vector3 c = end + Vector3.up * rad;
                for (int i = 1; i <= 26; i++)
                {
                    float u = i / 26f;
                    float a = -Mathf.PI * 0.5f + u * Mathf.PI * 1.75f;
                    float rr = rad * Mathf.Lerp(1f, 0.45f, u);
                    r.pts.Add(new Vector3(c.x + Mathf.Cos(a) * rr, c.y + Mathf.Sin(a) * rr, end.z));
                }
            }
            r.total = 0f;
            r.cum.Add(0f);
            for (int i = 1; i < r.pts.Count; i++)
            {
                r.total += Vector3.Distance(r.pts[i - 1], r.pts[i]);
                r.cum.Add(r.total);
            }
            r.len = Random.Range(2.2f, 3.4f);
            r.speed = Random.Range(6.5f, 9f);
            r.amp = Random.Range(0.08f, 0.22f);
            r.phase = Random.Range(0f, 10f);
            r.scale = Random.Range(0.75f, 1.15f);
            r.head = first ? Random.Range(0f, r.total + r.len) : 0f;
            r.delay = first ? 0f : Random.Range(0f, 0.7f);
        }

        Vector3 Sample(Ribbon r, float s)
        {
            s = Mathf.Clamp(s, 0f, r.total);
            int i = 1;
            while (i < r.cum.Count - 1 && r.cum[i] < s) i++;
            float seg = r.cum[i] - r.cum[i - 1];
            float u = seg > 1e-5f ? (s - r.cum[i - 1]) / seg : 0f;
            Vector3 p = Vector3.Lerp(r.pts[i - 1], r.pts[i], u);
            // the ribbon ripples as it travels
            float w = Mathf.Sin(p.x * 1.7f - time * 5f + r.phase);
            p.y += w * r.amp;
            p.z += Mathf.Cos(p.x * 1.1f - time * 3.4f + r.phase) * r.amp * 0.6f;
            return World(p);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            time += dt;
            bool on = windStream && windStream.activeInHierarchy;
            intensity = Mathf.MoveTowards(intensity, on ? 1f : 0f, dt / (on ? 0.9f : 1.3f));
            float k = intensity * intensity * (3f - 2f * intensity);

            float speedScale = Mathf.Lerp(0.13f, 1f, k);
            float alphaScale = Mathf.Lerp(0.28f, 1f, k);
            int active = Mathf.RoundToInt(Mathf.Lerp(3, ribbonCount, k));

            for (int n = 0; n < ribbons.Count; n++)
            {
                var r = ribbons[n];
                if (r.delay > 0f) { r.delay -= dt; Hide(r); continue; }
                r.head += r.speed * speedScale * dt;
                if (r.head > r.total + r.len) { Respawn(r, false); if (n >= active) r.delay += 1.5f; Hide(r); continue; }
                Draw(r, alphaScale, Mathf.Lerp(0.75f, 1f, k));
            }

            foreach (var f in flakes)
            {
                f.pos.x += f.speed * speedScale * dt;
                if (f.pos.x > Half + 2.6f)
                {
                    f.pos.x = -Half - 2.4f;
                    f.pos.y = Random.Range(0.3f, 2.8f);
                    f.pos.z = Random.Range(-size.z * 0.5f, size.z * 0.5f);
                }
                Vector3 p = f.pos;
                p.y += Mathf.Sin(time * 3.1f + f.phase) * f.bob;
                p.z += Mathf.Sin(time * 1.7f + f.phase * 1.3f) * f.bob * 0.6f;
                f.t.position = World(p);
                f.t.rotation = Quaternion.AngleAxis(time * f.spin * speedScale + f.phase * 40f, f.spinAxis);
                float edge = Mathf.Clamp01((p.x + Half + 2.4f) / 1.2f) * Mathf.Clamp01((Half + 2.6f - p.x) / 1.2f);
                f.t.localScale = Vector3.one * f.size * edge * Mathf.Lerp(0f, 1f, k);
            }
        }

        static void Hide(Ribbon r) { r.core.enabled = false; r.under.enabled = false; }

        void Draw(Ribbon r, float alphaScale, float widthScale)
        {
            float headS = Mathf.Min(r.head, r.total);
            float tailS = Mathf.Max(0f, r.head - r.len);
            if (headS - tailS < 0.05f) { Hide(r); return; }
            for (int i = 0; i < Samples; i++)
            {
                Vector3 p = Sample(r, Mathf.Lerp(tailS, headS, i / (Samples - 1f)));
                r.core.SetPosition(i, p);
                r.under.SetPosition(i, p - U * 0.025f);
            }
            // fade in as it enters the gap and out as it leaves (or finishes its curl)
            float enter = Mathf.Clamp01(r.head / 1.2f);
            float leave = Mathf.Clamp01((r.total + r.len - r.head) / 1.4f);
            float a = enter * leave * alphaScale;

            var width = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.6f, 1f), new Keyframe(0.9f, 0.8f), new Keyframe(1f, 0.15f));
            r.core.widthCurve = width;
            r.under.widthCurve = width;
            r.core.widthMultiplier = 0.14f * r.scale * widthScale;
            r.under.widthMultiplier = 0.26f * r.scale * widthScale;

            r.core.colorGradient = Fade(Core, 0.9f * a);
            r.under.colorGradient = Fade(Under, 0.42f * a);
            r.core.enabled = r.under.enabled = a > 0.01f;
        }

        static Gradient Fade(Color c, float a)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(a * 0.8f, 0.35f), new GradientAlphaKey(a, 0.8f), new GradientAlphaKey(a * 0.7f, 1f) });
            return g;
        }

        // a small four-pointed crystal flake, white at the centre fading to lilac tips
        static Mesh FlakeMesh()
        {
            var m = new Mesh { name = "Wind flake" };
            var tip = new Color(0.78f, 0.74f, 1f, 0.85f);
            var mid = new Color(1f, 1f, 1f, 0.95f);
            m.vertices = new[]
            {
                Vector3.zero, new Vector3(0, 1f, 0), new Vector3(0.45f, 0, 0), new Vector3(0, -1f, 0), new Vector3(-0.45f, 0, 0),
            };
            m.colors = new[] { mid, tip, tip, tip, tip };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 1 };
            m.RecalculateBounds();
            return m;
        }
    }
}
