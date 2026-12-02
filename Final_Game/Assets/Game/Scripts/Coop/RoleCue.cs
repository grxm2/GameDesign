using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// "Who does this?" highlight on a puzzle spot: a soft glowing ring on the ground with a ripple
    /// that calls the right player over, a faint light column and a small gem floating above,
    /// in the player's colour (Ember = amber, Tide = blue; both = the two colours turning together).
    /// It calms down while the right player stands in it and fades away once its puzzle is solved.
    /// Visuals are built at runtime (unlit, no colliders), so it never touches gameplay.
    /// </summary>
    public sealed class RoleCue : MonoBehaviour
    {
        public enum Role { Ember, Tide, Both }

        public Role role = Role.Ember;
        public float radius = 0.85f;
        public float columnHeight = 1.45f;
        public bool showColumn = true;
        public bool showGem = true;
        [Tooltip("The cue fades out for good once this link turns on.")]
        public PuzzleLink doneLink;
        [Tooltip("The cue fades out for good once this object becomes active.")]
        public GameObject doneWhenActive;
        [Tooltip("The cue fades out for good once this object is hidden (e.g. a barrier field).")]
        public GameObject doneWhenInactive;

        public static readonly Color EmberColor = new Color(1f, 0.6f, 0.22f);
        public static readonly Color TideColor = new Color(0.3f, 0.72f, 1f);

        const int Segments = 48;
        Transform ringA, ringB, ripple, column, gem;
        MeshRenderer ringARenderer, ringBRenderer, rippleRenderer, columnRenderer, gemRenderer;
        MaterialPropertyBlock block;
        float fade = 1f, rippleT, seed;
        bool retired;
        static Material shared;
        static Mesh fullRing, halfRing, columnMesh, gemMesh;

        void Start()
        {
            block = new MaterialPropertyBlock();
            seed = Random.value * 10f;
            if (!shared)
            {
                var shader = Shader.Find("Sprites/Default");
                shared = new Material(shader) { name = "RoleCue (runtime)" };
            }
            fullRing = fullRing ? fullRing : RingMesh(1f);
            halfRing = halfRing ? halfRing : RingMesh(0.5f);
            columnMesh = columnMesh ? columnMesh : ColumnMesh();
            gemMesh = gemMesh ? gemMesh : GemMesh();

            bool both = role == Role.Both;
            ringA = Part("Ring", both ? halfRing : fullRing, out ringARenderer);
            if (both) ringB = Part("Ring (second colour)", halfRing, out ringBRenderer);
            ripple = Part("Ripple", fullRing, out rippleRenderer);
            if (showColumn) column = Part("Light column", columnMesh, out columnRenderer);
            if (showGem) gem = Part("Gem", gemMesh, out gemRenderer);

            float r = radius;
            ringA.localPosition = Vector3.up * 0.04f;
            ringA.localScale = new Vector3(r, 1f, r);
            if (ringB) { ringB.localPosition = ringA.localPosition; ringB.localScale = ringA.localScale; ringB.localRotation = Quaternion.Euler(0f, 180f, 0f); }
            ripple.localPosition = Vector3.up * 0.03f;
            if (column) { column.localPosition = Vector3.up * 0.05f; column.localScale = new Vector3(r * 0.72f, columnHeight, r * 0.72f); }
            if (gem) { gem.localPosition = Vector3.up * (columnHeight + 0.15f); gem.localScale = Vector3.one * 0.42f; }
        }

        Transform Part(string name, Mesh mesh, out MeshRenderer renderer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = shared;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go.transform;
        }

        void Update()
        {
            if (!ringA) return;
            float dt = Time.deltaTime, t = Time.time + seed;

            if (!retired && Done()) retired = true;
            float target = retired ? 0f : RightPlayerInside() ? 0.35f : 1f;
            fade = Mathf.MoveTowards(fade, target, dt * (retired ? 0.8f : 1.6f));
            bool visible = fade > 0.01f;
            ringA.gameObject.SetActive(visible);
            if (ringB) ringB.gameObject.SetActive(visible);
            ripple.gameObject.SetActive(visible);
            if (column) column.gameObject.SetActive(visible);
            if (gem) gem.gameObject.SetActive(visible);
            if (!visible) { if (retired) enabled = false; return; }

            // colour: one player's colour, or both turning round the ring and swapping on the gem
            float swap = 0.5f + 0.5f * Mathf.Sin(t * 1.6f);
            Color a = role == Role.Tide ? TideColor : EmberColor;
            Color b = role == Role.Both ? TideColor : a;
            Color mixed = role == Role.Both ? Color.Lerp(EmberColor, TideColor, swap) : a;

            float breathe = 0.75f + 0.25f * Mathf.Sin(t * 2.4f);
            Tint(ringARenderer, Bright(a), breathe * fade);
            if (ringB) Tint(ringBRenderer, Bright(b), breathe * fade);
            if (role == Role.Both)
            {
                float spin = t * 40f;
                ringA.localRotation = Quaternion.Euler(0f, spin, 0f);
                ringB.localRotation = Quaternion.Euler(0f, spin + 180f, 0f);
            }

            // ripple: a soft wave rolling outward every ~1.6 s
            rippleT += dt / 1.6f;
            if (rippleT > 1f) rippleT -= 1f;
            float e = 1f - (1f - rippleT) * (1f - rippleT);
            float rr = radius * (1f + 0.55f * e);
            ripple.localScale = new Vector3(rr, 1f, rr);
            Tint(rippleRenderer, Bright(mixed), (1f - rippleT) * 0.55f * fade);

            if (column) Tint(columnRenderer, mixed, (0.34f + 0.1f * Mathf.Sin(t * 1.7f)) * fade);
            if (gem)
            {
                gem.localPosition = Vector3.up * (columnHeight + 0.15f + 0.12f * Mathf.Sin(t * 2f));
                gem.localRotation = Quaternion.Euler(0f, t * 70f, 0f);
                Tint(gemRenderer, Bright(mixed), 0.95f * fade);
            }
        }

        static Color Bright(Color c) => Color.Lerp(c, Color.white, 0.18f);

        void Tint(MeshRenderer r, Color c, float alpha)
        {
            c.a = Mathf.Clamp01(alpha);
            if (block == null) block = new MaterialPropertyBlock();   // lost on a script reload during play
            r.GetPropertyBlock(block);
            block.SetColor("_Color", c);
            r.SetPropertyBlock(block);
        }

        bool Done()
        {
            if (doneLink && doneLink.IsOn) return true;
            if (doneWhenActive && doneWhenActive.activeInHierarchy) return true;
            if (doneWhenInactive && !doneWhenInactive.activeInHierarchy) return true;
            return false;
        }

        bool RightPlayerInside()
        {
            var coop = GameHUD.Instance ? GameHUD.Instance.Coop : null;
            if (!coop) return false;
            float reach = radius + 0.35f;
            bool Near(PlayerAbility p)
            {
                if (!p) return false;
                Vector3 d = p.transform.position - transform.position;
                return Mathf.Abs(d.y) < 2.5f && new Vector2(d.x, d.z).sqrMagnitude < reach * reach;
            }
            switch (role)
            {
                case Role.Ember: return Near(coop.Height);
                case Role.Tide: return Near(coop.Weight);
                default: return Near(coop.Height) || Near(coop.Weight);
            }
        }

        // ---------------------------------------------------------------- meshes (unit size, vertex alpha for soft edges)
        static Mesh RingMesh(float turns)
        {
            int n = Mathf.Max(4, Mathf.RoundToInt(Segments * turns));
            float[] radii = { 0.72f, 0.86f, 1f };
            float[] alpha = { 0f, 1f, 0f };
            var v = new Vector3[(n + 1) * 3];
            var c = new Color[v.Length];
            var tris = new int[n * 12];
            for (int i = 0; i <= n; i++)
            {
                float ang = i / (float)n * turns * Mathf.PI * 2f;
                // half rings fade at their ends so the two colours blend instead of meeting in a hard seam
                float endFade = turns < 1f ? Mathf.Clamp01(Mathf.Min(i, n - i) / (n * 0.18f)) : 1f;
                for (int k = 0; k < 3; k++)
                {
                    v[i * 3 + k] = new Vector3(Mathf.Cos(ang) * radii[k], 0f, Mathf.Sin(ang) * radii[k]);
                    c[i * 3 + k] = new Color(1f, 1f, 1f, alpha[k] * endFade);
                }
            }
            int ti = 0;
            for (int i = 0; i < n; i++)
                for (int k = 0; k < 2; k++)
                {
                    int a = i * 3 + k, b = a + 1, d = a + 3, e = d + 1;
                    tris[ti++] = a; tris[ti++] = d; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = d; tris[ti++] = e;
                }
            var m = new Mesh { name = turns < 1f ? "RoleCue half ring" : "RoleCue ring", vertices = v, colors = c, triangles = tris };
            m.RecalculateBounds();
            return m;
        }

        static Mesh ColumnMesh()
        {
            const int n = 24;
            var v = new Vector3[(n + 1) * 2];
            var c = new Color[v.Length];
            var tris = new int[n * 6];
            for (int i = 0; i <= n; i++)
            {
                float ang = i / (float)n * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                v[i * 2] = dir;                                 // bottom (bright)
                v[i * 2 + 1] = dir * 0.8f + Vector3.up;         // top (fades out, slightly narrower)
                c[i * 2] = new Color(1f, 1f, 1f, 1f);
                c[i * 2 + 1] = new Color(1f, 1f, 1f, 0f);
            }
            int ti = 0;
            for (int i = 0; i < n; i++)
            {
                int a = i * 2, b = a + 1, d = a + 2, e = a + 3;
                tris[ti++] = a; tris[ti++] = b; tris[ti++] = d;
                tris[ti++] = d; tris[ti++] = b; tris[ti++] = e;
            }
            var m = new Mesh { name = "RoleCue column", vertices = v, colors = c, triangles = tris };
            m.RecalculateBounds();
            return m;
        }

        static Mesh GemMesh()
        {
            // a downward-pointing diamond: "here"
            var top = new Vector3(0f, 0.55f, 0f);
            var tip = new Vector3(0f, -0.9f, 0f);
            const int n = 6;
            var ring = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float ang = i / (float)n * Mathf.PI * 2f;
                ring[i] = new Vector3(Mathf.Cos(ang) * 0.55f, 0f, Mathf.Sin(ang) * 0.55f);
            }
            var v = new System.Collections.Generic.List<Vector3>();
            var c = new System.Collections.Generic.List<Color>();
            var tris = new System.Collections.Generic.List<int>();
            for (int i = 0; i < n; i++)
            {
                Vector3 a = ring[i], b = ring[(i + 1) % n];
                // faceted shading baked into vertex brightness so the unlit gem still reads as 3D
                float shade = 0.78f + 0.22f * Mathf.Cos(i / (float)n * Mathf.PI * 2f);
                foreach (var (p, q, r, s) in new[] { (top, b, a, shade), (tip, a, b, shade * 0.82f) })
                {
                    int start = v.Count;
                    v.Add(p); v.Add(q); v.Add(r);
                    var col = new Color(s, s, s, 1f);
                    c.Add(Color.white); c.Add(col); c.Add(col);
                    tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
                }
            }
            var m = new Mesh { name = "RoleCue gem" };
            m.SetVertices(v);
            m.SetColors(c);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
