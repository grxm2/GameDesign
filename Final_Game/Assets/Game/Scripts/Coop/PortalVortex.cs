using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle
{
    /// <summary>Four colours of a portal's light (rim seam, swirl, deep tunnel, white-hot core).</summary>
    [System.Serializable]
    public struct PortalPalette
    {
        public Color rim, mid, deep, core;

        public static PortalPalette From(Color c)
        {
            c.a = 1f;
            Color.RGBToHSV(c, out float h, out float s, out float v);
            return new PortalPalette
            {
                rim = Color.Lerp(Color.HSVToRGB(h, Mathf.Clamp01(s * 1.2f), 1f), Color.white, 0.35f),
                mid = Color.HSVToRGB(h, Mathf.Clamp01(s * 1.35f + 0.08f), Mathf.Clamp01(v * 0.92f)),
                deep = Color.HSVToRGB(Mathf.Repeat(h + 0.06f, 1f), Mathf.Clamp01(s * 1.2f + 0.2f), v * 0.46f),
                core = Color.Lerp(c, Color.white, 0.82f)
            };
        }

        public static PortalPalette Lerp(PortalPalette a, PortalPalette b, float t) => new PortalPalette
        {
            rim = Color.Lerp(a.rim, b.rim, t),
            mid = Color.Lerp(a.mid, b.mid, t),
            deep = Color.Lerp(a.deep, b.deep, t),
            core = Color.Lerp(a.core, b.core, t)
        };

        public void Apply(Material m)
        {
            if (!m) return;
            m.SetColor("_ColorRim", rim);
            m.SetColor("_ColorMid", mid);
            m.SetColor("_ColorDeep", deep);
            m.SetColor("_ColorCore", core);
        }

        /// <summary>The waygate colour of a play scene (the next stage's tint for the warp).</summary>
        public static PortalPalette ForScene(string scene)
        {
            if (scene == GameFlow.StageScenes[0]) return From(new Color32(0x85, 0xE9, 0xAB, 255));
            if (scene == GameFlow.StageScenes[1]) return From(new Color32(0xFF, 0xC4, 0x6D, 255));
            if (scene == GameFlow.StageScenes[2]) return From(new Color32(0xAE, 0x8C, 0xFA, 255));
            return From(new Color32(0xAE, 0x8C, 0xFA, 255));
        }
    }

    /// <summary>
    /// The living surface of an exit portal, built at runtime for every stage. The frame mesh is
    /// rasterised into a mask of its real opening, so the dimensional light fills the arch right
    /// up to (and under) the stones. Adds an aura on both faces, a light pool on the ground,
    /// motes pulled into the vortex and sparks rising around the frame, and pulses the gate light.
    /// Follows the original surface's visibility, so puzzle-locked gates bloom open when solved.
    /// </summary>
    public sealed class PortalVortex : MonoBehaviour
    {
        const float Cell = 0.025f;
        const float Margin = 0.9f;
        const float Range = 1f;

        Transform gate, source;
        Texture2D mask;
        Mesh vortexMesh, auraMesh, poolMesh, haloMesh;
        Material vortexMat, auraMat, poolMat, moteMat, haloMat;
        readonly List<Renderer> renderers = new List<Renderer>();
        ParticleSystem motes;
        Light gateLight;
        float lightBase;
        readonly List<Vector2> rim = new List<Vector2>();
        Vector2 centre, halfSize;
        float planeZ, frontZ, backZ, floorY;
        bool shown;
        float open, surge, pulse, moteDebt, sparkDebt;

        public PortalPalette Palette { get; private set; }
        /// <summary>0..1, raised while the players are pulled in: faster swirl, brighter light, more motes.</summary>
        public float Surge { get; set; }
        public bool IsOpen => shown && open > 0.5f;
        public Vector3 CenterWorld => gate.TransformPoint(new Vector3(centre.x, centre.y, planeZ));
        /// <summary>The gate's facing (either side works; compare with the viewer).</summary>
        public Vector3 NormalWorld => gate.forward;
        public float HalfHeight => halfSize.y;
        public float HalfWidth => halfSize.x;
        public Transform Gate => gate;

        static int lastTimeFrame = -1;

        public static Transform GateRoot(Transform exit)
        {
            if (!exit) return null;
            foreach (var mf in exit.GetComponentsInChildren<MeshFilter>(true))
                if (mf.transform != exit) return exit;
            return exit.parent ? exit.parent : exit;
        }

        public static PortalVortex Find(Component exit)
        {
            var gate = exit ? GateRoot(exit.transform) : null;
            return gate ? gate.GetComponentInChildren<PortalVortex>(true) : null;
        }

        public static PortalVortex Attach(GameObject exit)
        {
            var gate = GateRoot(exit.transform);
            if (!gate) return null;
            var existing = gate.GetComponentInChildren<PortalVortex>(true);
            if (existing) return existing;
            var frame = FindFrame(gate);
            if (!frame || !frame.sharedMesh || !frame.sharedMesh.isReadable) return null;
            var go = new GameObject("PortalVortex");
            go.transform.SetParent(gate, false);
            var v = go.AddComponent<PortalVortex>();
            if (!v.Build(gate, frame)) { Discard(go); return null; }
            return v;
        }

        static void Discard(Object o)
        {
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

        static MeshFilter FindFrame(Transform gate)
        {
            var named = gate.Find("Frame");
            if (named && named.TryGetComponent<MeshFilter>(out var f)) return f;
            MeshFilter best = null;
            float size = 0f;
            foreach (var mf in gate.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh || mf.name.Contains("Surface") || mf.name.StartsWith("Star")) continue;
                float s = mf.sharedMesh.bounds.size.sqrMagnitude;
                if (s > size) { size = s; best = mf; }
            }
            return best;
        }

        static Transform FindSurface(Transform gate)
        {
            var swirl = gate.Find("Swirl");
            if (swirl) return swirl;
            return gate.Find("Surface");
        }

        static Material NewMaterial(string resource, string shader)
        {
            var asset = Resources.Load<Material>("PortalFx/" + resource);
            if (asset) return new Material(asset);
            var sh = Shader.Find(shader);
            return sh ? new Material(sh) : null;
        }

        // ------------------------------------------------------------------ build
        bool Build(Transform gateRoot, MeshFilter frame)
        {
            gate = gateRoot;
            source = FindSurface(gate);

            Color tint = new Color(0.55f, 0.9f, 0.75f);
            Bounds? surfaceBounds = null;
            if (source)
            {
                foreach (var r in source.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.sharedMaterial) { tint = r.sharedMaterial.color; break; }
                }
                foreach (var mf in source.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!mf.sharedMesh) continue;
                    var m = gate.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                    var b = mf.sharedMesh.bounds;
                    var lb = new Bounds(m.MultiplyPoint3x4(b.center), Vector3.zero);
                    foreach (var sx in new[] { -1f, 1f })
                        foreach (var sy in new[] { -1f, 1f })
                            lb.Encapsulate(m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3(sx, sy, 0f))));
                    surfaceBounds = lb;
                }
                foreach (var r in source.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            }
            Palette = PortalPalette.From(tint);

            if (!BakeMask(frame, surfaceBounds, out int nx, out int ny, out Vector2 origin)) return false;

            vortexMat = NewMaterial("PortalVortex", "SkyIsle/Portal Vortex");
            auraMat = NewMaterial("PortalGlow", "SkyIsle/Portal Glow");
            poolMat = NewMaterial("PortalGlow", "SkyIsle/Portal Glow");
            moteMat = NewMaterial("PortalGlow", "SkyIsle/Portal Glow");
            if (!vortexMat || !auraMat) return false;

            Vector2 size = new Vector2(nx * Cell, ny * Cell);
            vortexMat.SetTexture("_Mask", mask);
            vortexMat.SetVector("_Center", new Vector4((centre.x - origin.x) / size.x, (centre.y - origin.y) / size.y, halfSize.x, halfSize.y));
            vortexMat.SetVector("_Size", new Vector4(size.x, size.y, 0f, 0f));
            vortexMat.SetFloat("_Range", Range);
            Palette.Apply(vortexMat);

            auraMat.SetTexture("_Mask", mask);
            auraMat.SetFloat("_Mode", 0f);
            auraMat.SetFloat("_Range", Range);
            auraMat.SetColor("_Color", Color.Lerp(Palette.mid, Palette.rim, 0.35f));
            auraMat.SetFloat("_Intensity", 0.55f);

            poolMat.SetFloat("_Mode", 1f);
            poolMat.SetColor("_Color", Palette.mid);
            poolMat.SetFloat("_Intensity", 0.45f);

            moteMat.SetFloat("_Mode", 1f);
            moteMat.SetColor("_Color", Color.white);
            moteMat.SetFloat("_Intensity", 1.6f);

            vortexMesh = Quad("PortalVortexQuad", origin, size, planeZ);
            auraMesh = DoubleQuad("PortalAuraQuads", origin, size, frontZ, backZ);
            Part("Surface", vortexMesh, vortexMat);
            Part("Aura", auraMesh, auraMat);

            float poolW = Mathf.Max(2.2f, halfSize.x * 2.8f);
            poolMesh = FlatQuad("PortalPool", new Vector3(centre.x, floorY + 0.04f, planeZ), new Vector2(poolW, 3.4f));
            Part("GroundGlow", poolMesh, poolMat);

            // A soft halo that faces the camera, so the gate glows even seen edge-on (iso view).
            haloMat = NewMaterial("PortalGlow", "SkyIsle/Portal Glow");
            haloMat.SetFloat("_Mode", 4f);
            haloMat.SetColor("_Color", Palette.mid);
            haloMesh = Quad("PortalHalo", new Vector2(-0.5f, -0.5f), Vector2.one, 0f);
            Part("Halo", haloMesh, haloMat);
            var halo = renderers[renderers.Count - 1].transform;
            halo.localPosition = new Vector3(centre.x, centre.y, planeZ);
            halo.localScale = new Vector3(halfSize.y * 4.2f, halfSize.y * 4.2f, 1f);

            BuildMotes();

            foreach (var l in gate.GetComponentsInChildren<Light>(true))
            {
                gateLight = l;
                lightBase = l.intensity;
                l.color = Color.Lerp(Palette.mid, Color.white, 0.25f);
                break;
            }

            shown = !source || source.gameObject.activeInHierarchy;
            // Built mid-stage (a gate that has just been unlocked): bloom open.
            open = shown && (!Application.isPlaying || Time.timeSinceLevelLoad < 1f) ? 1f : 0f;
            SetVisible(shown);
            Apply();
            return true;
        }

        void Part(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            renderers.Add(r);
        }

        static Mesh Quad(string name, Vector2 origin, Vector2 size, float z)
        {
            var m = new Mesh { name = name };
            m.vertices = new[]
            {
                new Vector3(origin.x, origin.y, z), new Vector3(origin.x + size.x, origin.y, z),
                new Vector3(origin.x, origin.y + size.y, z), new Vector3(origin.x + size.x, origin.y + size.y, z)
            };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.RecalculateBounds();
            return m;
        }

        static Mesh DoubleQuad(string name, Vector2 origin, Vector2 size, float z0, float z1)
        {
            var a = Quad(name, origin, size, z0);
            var verts = new List<Vector3>(a.vertices);
            var uvs = new List<Vector2>(a.uv);
            foreach (var v in a.vertices) verts.Add(new Vector3(v.x, v.y, z1));
            uvs.AddRange(a.uv);
            a.SetVertices(verts);
            a.SetUVs(0, uvs);
            a.triangles = new[] { 0, 2, 1, 1, 2, 3, 4, 6, 5, 5, 6, 7 };
            a.RecalculateBounds();
            return a;
        }

        static Mesh FlatQuad(string name, Vector3 c, Vector2 size)
        {
            var m = new Mesh { name = name };
            float hx = size.x * 0.5f, hz = size.y * 0.5f;
            m.vertices = new[]
            {
                c + new Vector3(-hx, 0, -hz), c + new Vector3(hx, 0, -hz),
                c + new Vector3(-hx, 0, hz), c + new Vector3(hx, 0, hz)
            };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------ the opening mask
        bool BakeMask(MeshFilter frame, Bounds? surface, out int nx, out int ny, out Vector2 origin)
        {
            var mesh = frame.sharedMesh;
            var toGate = gate.worldToLocalMatrix * frame.transform.localToWorldMatrix;
            var verts = mesh.vertices;
            var pts = new Vector3[verts.Length];
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            for (int i = 0; i < verts.Length; i++)
            {
                var p = toGate.MultiplyPoint3x4(verts[i]);
                pts[i] = p;
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
                minZ = Mathf.Min(minZ, p.z); maxZ = Mathf.Max(maxZ, p.z);
            }
            floorY = minY;
            planeZ = surface.HasValue ? Mathf.Clamp(surface.Value.center.z, minZ, maxZ) : (minZ + maxZ) * 0.5f;
            frontZ = minZ - 0.05f;
            backZ = maxZ + 0.05f;

            origin = new Vector2(minX - Margin, minY - 0.1f);
            nx = Mathf.CeilToInt((maxX - minX + 2f * Margin) / Cell);
            ny = Mathf.CeilToInt((maxY - minY + Margin + 0.1f) / Cell);
            int w = nx, h = ny;
            var solid = new bool[w * h];

            int[] tris = mesh.triangles;
            for (int t = 0; t < tris.Length; t += 3)
            {
                Vector2 a = pts[tris[t]], b = pts[tris[t + 1]], c = pts[tris[t + 2]];
                float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                if (Mathf.Abs(area) < 1e-7f) continue;
                int x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - origin.x) / Cell));
                int x1 = Mathf.Min(w - 1, Mathf.CeilToInt((Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - origin.x) / Cell));
                int y0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - origin.y) / Cell));
                int y1 = Mathf.Min(h - 1, Mathf.CeilToInt((Mathf.Max(a.y, Mathf.Max(b.y, c.y)) - origin.y) / Cell));
                float sign = Mathf.Sign(area);
                for (int y = y0; y <= y1; y++)
                {
                    float py = origin.y + (y + 0.5f) * Cell;
                    for (int x = x0; x <= x1; x++)
                    {
                        float px = origin.x + (x + 0.5f) * Cell;
                        float e0 = ((b.x - a.x) * (py - a.y) - (b.y - a.y) * (px - a.x)) * sign;
                        float e1 = ((c.x - b.x) * (py - b.y) - (c.y - b.y) * (px - b.x)) * sign;
                        float e2 = ((a.x - c.x) * (py - c.y) - (a.y - c.y) * (px - c.x)) * sign;
                        if (e0 >= 0f && e1 >= 0f && e2 >= 0f) solid[y * w + x] = true;
                    }
                }
            }

            // Close hairline gaps between the stones, and the ground line.
            const int Grow = 2;
            var wall = new bool[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (origin.y + (y + 0.5f) * Cell < minY + 0.03f) { wall[y * w + x] = true; continue; }
                    bool hit = false;
                    for (int dy = -Grow; dy <= Grow && !hit; dy++)
                        for (int dx = -Grow; dx <= Grow && !hit; dx++)
                        {
                            int xx = x + dx, yy = y + dy;
                            if (xx >= 0 && yy >= 0 && xx < w && yy < h && solid[yy * w + xx]) hit = true;
                        }
                    wall[y * w + x] = hit;
                }

            // Flood the opening from the middle of the old surface.
            Vector2 seed = surface.HasValue ? (Vector2)surface.Value.center : new Vector2((minX + maxX) * 0.5f, minY + (maxY - minY) * 0.4f);
            int sx = Mathf.Clamp(Mathf.FloorToInt((seed.x - origin.x) / Cell), 0, w - 1);
            int sy = Mathf.Clamp(Mathf.FloorToInt((seed.y - origin.y) / Cell), 0, h - 1);
            for (int step = 0; step < 40 && wall[sy * w + sx]; step++) sy = Mathf.Clamp(sy + (step % 2 == 0 ? step : -step), 1, h - 2);

            var hole = new bool[w * h];
            int count = 0;
            bool leaked = wall[sy * w + sx];
            if (!leaked)
            {
                var queue = new Queue<int>();
                queue.Enqueue(sy * w + sx);
                hole[sy * w + sx] = true;
                while (queue.Count > 0 && !leaked)
                {
                    int i = queue.Dequeue();
                    count++;
                    int x = i % w, y = i / w;
                    if (x == 0 || x == w - 1 || y == h - 1) { leaked = true; break; }
                    Visit(x + 1, y); Visit(x - 1, y); Visit(x, y + 1); Visit(x, y - 1);
                    void Visit(int xx, int yy)
                    {
                        if (xx < 0 || yy < 0 || xx >= w || yy >= h) return;
                        int j = yy * w + xx;
                        if (wall[j] || hole[j]) return;
                        hole[j] = true;
                        queue.Enqueue(j);
                    }
                }
            }
            float offset = Grow * Cell;
            if (leaked || count < 60)
            {
                // Open-topped frame: fall back to the old surface's outline, as an arch.
                System.Array.Clear(hole, 0, hole.Length);
                Bounds b = surface ?? new Bounds(new Vector3((minX + maxX) * 0.5f, minY + (maxY - minY) * 0.42f, 0f), new Vector3((maxX - minX) * 0.62f, (maxY - minY) * 0.84f, 0f));
                float hw = b.extents.x + 0.08f, top = b.max.y + 0.08f;
                Vector2 arc = new Vector2(b.center.x, top - hw);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Vector2 p = origin + new Vector2((x + 0.5f) * Cell, (y + 0.5f) * Cell);
                        if (p.y < minY + 0.03f) continue;
                        hole[y * w + x] = p.y <= arc.y ? Mathf.Abs(p.x - arc.x) <= hw : (p - arc).sqrMagnitude <= hw * hw;
                    }
                offset = 0.04f;
            }

            // Signed distance to the opening's edge (metres, + inside) and the aura falloff.
            var inside = Chamfer(hole, w, h, false);
            var outside = Chamfer(hole, w, h, true);
            var px32 = new Color32[w * h];
            float sumX = 0f, sumY = 0f;
            int n = 0;
            float hx0 = float.MaxValue, hx1 = float.MinValue, hy0 = float.MaxValue, hy1 = float.MinValue;
            rim.Clear();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    float s = hole[i] ? (inside[i] - 0.5f) * Cell : -(outside[i] - 0.5f) * Cell;
                    s += offset;
                    byte r = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f + s / (2f * Range)) * 255f);
                    byte g = (byte)Mathf.RoundToInt((s > 0f ? 1f : Mathf.Exp(s / 0.5f)) * 255f);
                    px32[i] = new Color32(r, g, 0, 255);
                    if (!hole[i]) continue;
                    Vector2 p = origin + new Vector2((x + 0.5f) * Cell, (y + 0.5f) * Cell);
                    sumX += p.x; sumY += p.y; n++;
                    hx0 = Mathf.Min(hx0, p.x); hx1 = Mathf.Max(hx1, p.x);
                    hy0 = Mathf.Min(hy0, p.y); hy1 = Mathf.Max(hy1, p.y);
                    if (inside[i] < 1.5f && (x + y) % 3 == 0) rim.Add(p);
                }
            if (n == 0) return false;
            halfSize = new Vector2((hx1 - hx0) * 0.5f + offset, (hy1 - hy0) * 0.5f + offset);
            centre = new Vector2(sumX / n, sumY / n + halfSize.y * 0.12f);

            mask = new Texture2D(w, h, TextureFormat.RGBA32, false, true)
            {
                name = "PortalMask",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            mask.SetPixels32(px32);
            mask.Apply(false, true);
            return true;
        }

        /// <summary>Distance in cells from each cell to the nearest cell whose hole value equals <paramref name="target"/>.</summary>
        static float[] Chamfer(bool[] hole, int w, int h, bool target)
        {
            const float Far = 1e6f, D = 1.41421f;
            var d = new float[w * h];
            for (int i = 0; i < d.Length; i++) d[i] = hole[i] == target ? 0f : Far;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    float v = d[i];
                    if (x > 0) v = Mathf.Min(v, d[i - 1] + 1f);
                    if (y > 0)
                    {
                        v = Mathf.Min(v, d[i - w] + 1f);
                        if (x > 0) v = Mathf.Min(v, d[i - w - 1] + D);
                        if (x < w - 1) v = Mathf.Min(v, d[i - w + 1] + D);
                    }
                    d[i] = v;
                }
            for (int y = h - 1; y >= 0; y--)
                for (int x = w - 1; x >= 0; x--)
                {
                    int i = y * w + x;
                    float v = d[i];
                    if (x < w - 1) v = Mathf.Min(v, d[i + 1] + 1f);
                    if (y < h - 1)
                    {
                        v = Mathf.Min(v, d[i + w] + 1f);
                        if (x < w - 1) v = Mathf.Min(v, d[i + w + 1] + D);
                        if (x > 0) v = Mathf.Min(v, d[i + w - 1] + D);
                    }
                    d[i] = v;
                }
            return d;
        }

        // ------------------------------------------------------------------ particles
        void BuildMotes()
        {
            var go = new GameObject("Motes");
            go.transform.SetParent(transform, false);
            motes = go.AddComponent<ParticleSystem>();
            motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = motes.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 5f;
            main.startLifetime = 1.4f;
            main.startSpeed = 0f;
            main.maxParticles = 900;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.useUnscaledTime = true;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = motes.emission;
            emission.rateOverTime = 0f;
            var shape = motes.shape;
            shape.enabled = false;
            var col = motes.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var sizeOver = motes.sizeOverLifetime;
            sizeOver.enabled = true;
            sizeOver.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.25f)));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = moteMat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingFudge = -2f;
            renderers.Add(r);
            motes.Play();
        }

        void EmitMote()
        {
            if (rim.Count == 0) return;
            Vector2 p = rim[Random.Range(0, rim.Count)];
            Vector2 toCentre = (centre - p);
            float dist = toCentre.magnitude;
            Vector2 dir = dist > 0.01f ? toCentre / dist : Vector2.up;
            Vector2 swirl = new Vector2(-dir.y, dir.x);
            float side = Random.value < 0.5f ? -1f : 1f;
            float life = Random.Range(0.9f, 1.6f);
            float speed = dist * Random.Range(0.55f, 0.9f) / life;
            var e = new ParticleSystem.EmitParams
            {
                position = new Vector3(p.x, p.y, planeZ + side * Random.Range(0.05f, 0.4f)),
                velocity = (Vector3)(dir * speed + swirl * Random.Range(0.15f, 0.55f)) + new Vector3(0f, 0f, -side * Random.Range(0.05f, 0.25f)),
                startLifetime = life,
                startSize = Random.Range(0.05f, 0.13f),
                startColor = Color.Lerp(Palette.rim, Palette.core, Random.value)
            };
            motes.Emit(e, 1);
        }

        void EmitSpark()
        {
            if (rim.Count == 0) return;
            Vector2 p = rim[Random.Range(0, rim.Count)];
            Vector2 away = p - centre;
            away = away.sqrMagnitude > 1e-4f ? away.normalized : Vector2.up;
            Vector2 at = p + away * Random.Range(0.3f, 0.75f);
            var e = new ParticleSystem.EmitParams
            {
                position = new Vector3(at.x, Mathf.Max(floorY + 0.1f, at.y), planeZ + Random.Range(-0.6f, 0.6f)),
                velocity = new Vector3(Random.Range(-0.08f, 0.08f), Random.Range(0.18f, 0.45f), Random.Range(-0.08f, 0.08f)),
                startLifetime = Random.Range(1.6f, 2.6f),
                startSize = Random.Range(0.05f, 0.1f),
                startColor = Palette.rim
            };
            motes.Emit(e, 1);
        }

        /// <summary>A flash of light bursting out of the vortex (when someone passes through).</summary>
        public void Burst(int count, float strength = 1f)
        {
            pulse = Mathf.Max(pulse, strength);
            if (!motes) return;
            for (int i = 0; i < count; i++)
            {
                Vector2 d = Random.insideUnitCircle.normalized;
                float sp = Random.Range(1.2f, 3.6f) * strength;
                var e = new ParticleSystem.EmitParams
                {
                    position = new Vector3(centre.x, centre.y, planeZ),
                    velocity = new Vector3(d.x * sp, d.y * sp, Random.Range(-1.5f, 1.5f)),
                    startLifetime = Random.Range(0.5f, 1.1f),
                    startSize = Random.Range(0.06f, 0.16f),
                    startColor = Color.Lerp(Palette.core, Palette.rim, Random.value * 0.6f)
                };
                motes.Emit(e, 1);
            }
        }

        public void Pulse(float strength) => pulse = Mathf.Max(pulse, strength);

        // ------------------------------------------------------------------ update
        void SetVisible(bool on)
        {
            foreach (var r in renderers) if (r) r.enabled = on;
            if (gateLight) gateLight.enabled = on;
        }

        void Update()
        {
            if (!gate) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (lastTimeFrame != Time.frameCount)
            {
                lastTimeFrame = Time.frameCount;
                Shader.SetGlobalFloat("_PortalTime", Time.unscaledTime);
            }

            bool want = !source || source.gameObject.activeInHierarchy;
            if (want != shown)
            {
                shown = want;
                if (shown) { SetVisible(true); Burst(40, 0.8f); }
            }
            open = Mathf.MoveTowards(open, shown ? 1f : 0f, dt / 1.4f);
            if (!shown && open <= 0f) SetVisible(false);

            surge = Mathf.MoveTowards(surge, Mathf.Clamp01(Surge), dt * 1.6f);
            pulse = Mathf.MoveTowards(pulse, 0f, dt * 1.8f);
            Apply();

            if (!shown || !motes) return;
            moteDebt += dt * (26f + surge * 110f) * open;
            sparkDebt += dt * (7f + surge * 14f) * open;
            while (moteDebt >= 1f) { moteDebt -= 1f; EmitMote(); }
            while (sparkDebt >= 1f) { sparkDebt -= 1f; EmitSpark(); }
        }

        void Apply()
        {
            float o = Ease(open);
            if (vortexMat)
            {
                vortexMat.SetFloat("_Open", o);
                vortexMat.SetFloat("_Surge", surge);
                vortexMat.SetFloat("_Pulse", pulse);
            }
            float p = Mathf.Clamp01(pulse);
            float glow = o * (1f + surge * 0.6f + p * 0.5f);
            if (auraMat) auraMat.SetFloat("_Intensity", 0.5f * o * (1f + surge * 0.25f + p * 0.2f));
            if (poolMat) poolMat.SetFloat("_Intensity", 0.45f * glow);
            if (haloMat) haloMat.SetFloat("_Intensity", 0.42f * o * (1f + surge * 0.3f + p * 0.3f));
            if (gateLight)
            {
                float wobble = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 2.3f) + 0.06f * Mathf.Sin(Time.unscaledTime * 5.1f);
                gateLight.intensity = lightBase * wobble * o * (1f + surge * 0.5f + p * 0.4f);
            }
        }

        static float Ease(float x) => x * x * (3f - 2f * x);

        /// <summary>Editor check shots: freeze the look at a moment with particles already flowing.</summary>
        public void EditorPreview(float time)
        {
            Shader.SetGlobalFloat("_PortalTime", time);
            shown = true;
            open = 1f;
            SetVisible(true);
            Apply();
            if (!motes) return;
            motes.Simulate(0f, true, true, false);
            for (int i = 0; i < 40; i++)
            {
                for (int k = 0; k < 2; k++) EmitMote();
                if (i % 3 == 0) EmitSpark();
                motes.Simulate(0.05f, true, false, false);
            }
        }

        void OnDestroy()
        {
            foreach (var o in new Object[] { mask, vortexMesh, auraMesh, poolMesh, haloMesh, vortexMat, auraMat, poolMat, moteMat, haloMat })
                if (o) Discard(o);
            if (source) foreach (var r in source.GetComponentsInChildren<Renderer>(true)) if (r) r.enabled = true;
        }
    }
}
