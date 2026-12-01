using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Builds the swinging double door for gates (splits the modeler's one-piece door down the
    /// middle, caps the cut, hinges each leaf on its post) and the glow ring + weight gems that
    /// make pressure plates stand out.
    /// </summary>
    public static class DoorPlateKit
    {
        const string Gen = AssetIO.Root + "/Generated/DoorPlate";

        // ================================================================== gate door
        public static GateDoor DoubleDoor(StageContext ctx, GameObject gate, Transform door, float yaw)
        {
            var space = gate.transform;
            var b = BiomeKit.LocalBounds(door.gameObject, space);
            float cx = b.center.x;
            // swing toward level -z (the camera / approach side) so the opening reads clearly
            float s = Mathf.Cos(yaw * Mathf.Deg2Rad) >= -0.01f ? -1f : 1f;
            float zFace = s < 0 ? b.min.z : b.max.z;
            // slim the leaves toward their front face so they stand out of the way when open
            // (the full 0.84 m slab would leave too narrow a gap for a Giant)
            const float slim = 0.55f;

            // gather every triangle of the door in gate space, then cut at x = cx
            var mats = new List<Material>();
            var left = new Half(); var right = new Half();
            var segs = new List<(Vector3 a, Vector3 b, int mat)>();
            foreach (var mf in door.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh; var mr = mf.GetComponent<MeshRenderer>();
                if (!mesh || !mr) continue;
                var v = mesh.vertices; var n = mesh.normals; var uv = mesh.uv;
                bool hasN = n != null && n.Length == v.Length, hasUV = uv != null && uv.Length == v.Length;
                var toSpace = space.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                var shared = mr.sharedMaterials;
                for (int sm = 0; sm < mesh.subMeshCount; sm++)
                {
                    var mat = shared[Mathf.Min(sm, shared.Length - 1)];
                    int mi = mats.IndexOf(mat);
                    if (mi < 0) { mats.Add(mat); mi = mats.Count - 1; }
                    var tri = mesh.GetTriangles(sm);
                    for (int t = 0; t < tri.Length; t += 3)
                    {
                        var vs = new Vert[3];
                        for (int k = 0; k < 3; k++)
                        {
                            int id = tri[t + k];
                            vs[k] = new Vert
                            {
                                p = Slim(toSpace.MultiplyPoint3x4(v[id]), zFace, slim),
                                n = hasN ? SlimN(toSpace.MultiplyVector(n[id]), slim) : Vector3.up,
                                uv = hasUV ? uv[id] : Vector2.zero
                            };
                        }
                        Clip(vs, cx, -1f, left, mi);
                        Clip(vs, cx, +1f, right, mi);
                        var cut = CutSegment(vs, cx);
                        if (cut.HasValue) segs.Add((cut.Value.a, cut.Value.b, mi));
                    }
                }
            }

            // cap the cut face so the leaves look solid when they swing open
            if (segs.Count > 0)
            {
                var count = new int[mats.Count];
                foreach (var sg in segs) count[sg.mat]++;
                // the cut face uses the most common plain stone material (never a glowing / see-through one)
                bool Plain(int i) { var nm = mats[i] ? mats[i].name : ""; return !(nm.Contains("emit") || nm.Contains("veil") || nm.Contains("wind")); }
                int capMat = -1;
                for (int i = 0; i < count.Length; i++) if (Plain(i) && (capMat < 0 || count[i] > count[capMat])) capMat = i;
                if (capMat < 0) capMat = 0;
                BiomeKit.Log("door cap material: " + (mats[capMat] ? mats[capMat].name : "none"));
                var loops = Loops(segs);
                BiomeKit.Log("door cut: " + segs.Count + " segments, " + loops.Count + " loops");
                foreach (var poly in loops)
                {
                    var tris = EarClip(poly);
                    if (tris == null) { BiomeKit.Log("door cap: could not triangulate a loop of " + poly.Count + " points, left open"); continue; }
                    for (int i = 0; i < tris.Count; i += 3)
                    {
                        Vector3 a = poly[tris[i]], c1 = poly[tris[i + 1]], c2 = poly[tris[i + 2]];
                        left.AddTri(a, c1, c2, Vector3.right, capMat);    // left leaf's cut faces +x
                        right.AddTri(a, c1, c2, Vector3.left, capMat);    // right leaf's cut faces -x
                    }
                }
            }

            // hinges at the outer edges, on the swing face
            var hingeL = new Vector3(b.min.x, b.min.y, zFace);
            var hingeR = new Vector3(b.max.x, b.min.y, zFace);
            var leafL = MakeLeaf(gate, "DoorLeaf_L", left, hingeL, mats, ctx.stage);
            var leafR = MakeLeaf(gate, "DoorLeaf_R", right, hingeR, mats, ctx.stage);
            Object.DestroyImmediate(door.gameObject);

            // doorway blocker while closed
            var blockerGo = new GameObject("DoorwayBlocker");
            blockerGo.transform.SetParent(space, false);
            var blocker = BiomeKit.Box(blockerGo, b.center, new Vector3(b.size.x, b.size.y, Mathf.Max(b.size.z, 0.6f)));

            var gd = gate.AddComponent<GateDoor>();
            gd.leftLeaf = leafL.pivot; gd.rightLeaf = leafR.pivot;
            gd.leftSign = -s; gd.rightSign = s;
            gd.openAngle = 100f;
            gd.doorwayBlocker = blocker;
            gd.leafColliders = new Collider[] { leafL.col, leafR.col };
            float halfW = b.size.x * 0.5f, thick = b.size.z * slim;
            gd.leftTip = new Vector3(halfW, 0.1f, -s * thick * 0.5f);
            gd.rightTip = new Vector3(-halfW, 0.1f, -s * thick * 0.5f);
            gd.frame = BiomeKit.Part(gate, "Gate_Posts");

            var glow = BiomeKit.Glow(gate, new Vector3(cx, b.min.y + b.size.y * 0.5f, zFace + s * 0.35f), new Color(0.78f, 1f, 0.88f), 4.5f, 0f);
            glow.name = "SeamGlow";
            gd.seamGlow = glow;

            var src = gate.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 0f; src.volume = 0.85f;
            gd.audioSource = src;
            gd.unlockClip = ctx.lib.doorUnlock; gd.rumbleClip = ctx.lib.doorRumble; gd.thudClip = ctx.lib.doorThud;
            return gd;
        }

        static Vector3 Slim(Vector3 p, float zFace, float k) => new Vector3(p.x, p.y, zFace + (p.z - zFace) * k);
        static Vector3 SlimN(Vector3 n, float k) => new Vector3(n.x, n.y, n.z / k).normalized;

        struct Vert { public Vector3 p, n; public Vector2 uv; }

        class Half
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly Dictionary<int, List<int>> tris = new Dictionary<int, List<int>>();

            public void Add(Vert a, int mat)
            {
                if (!tris.TryGetValue(mat, out var l)) tris[mat] = l = new List<int>();
                l.Add(v.Count); v.Add(a.p); n.Add(a.n); uv.Add(a.uv);
            }

            public void AddTri(Vector3 a, Vector3 b, Vector3 c, Vector3 normal, int mat)
            {
                // wind so the face points along 'normal'
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f) { var tmp = b; b = c; c = tmp; }
                foreach (var p in new[] { a, b, c }) Add(new Vert { p = p, n = normal, uv = Vector2.zero }, mat);
            }
        }

        /// <summary>Keeps the part of a triangle on one side (side -1: x &lt;= cx, +1: x &gt;= cx).</summary>
        static void Clip(Vert[] tri, float cx, float side, Half into, int mat)
        {
            var poly = new List<Vert>(4);
            for (int i = 0; i < 3; i++)
            {
                Vert a = tri[i], b = tri[(i + 1) % 3];
                float da = (a.p.x - cx) * side, db = (b.p.x - cx) * side;
                if (da >= 0f) poly.Add(a);
                if ((da >= 0f) != (db >= 0f)) poly.Add(Lerp(a, b, da / (da - db)));
            }
            for (int i = 1; i + 1 < poly.Count; i++)
            {
                into.Add(poly[0], mat); into.Add(poly[i], mat); into.Add(poly[i + 1], mat);
            }
        }

        static Vert Lerp(Vert a, Vert b, float t) => new Vert { p = Vector3.Lerp(a.p, b.p, t), n = Vector3.Lerp(a.n, b.n, t).normalized, uv = Vector2.Lerp(a.uv, b.uv, t) };

        static (Vector3 a, Vector3 b)? CutSegment(Vert[] tri, float cx)
        {
            var pts = new List<Vector3>(2);
            for (int i = 0; i < 3; i++)
            {
                Vector3 a = tri[i].p, b = tri[(i + 1) % 3].p;
                float da = a.x - cx, db = b.x - cx;
                if ((da < 0f && db > 0f) || (da > 0f && db < 0f)) pts.Add(Vector3.Lerp(a, b, da / (da - db)));
                else if (da == 0f && db != 0f) pts.Add(a);
            }
            if (pts.Count < 2 || (pts[0] - pts[1]).sqrMagnitude < 1e-10f) return null;
            return (pts[0], pts[1]);
        }

        /// <summary>Chains cut segments into closed loops (points welded at 1 mm).</summary>
        static List<List<Vector3>> Loops(List<(Vector3 a, Vector3 b, int mat)> segs)
        {
            Vector2Int Key(Vector3 p) => new Vector2Int(Mathf.RoundToInt(p.y * 1000f), Mathf.RoundToInt(p.z * 1000f));
            var adj = new Dictionary<Vector2Int, List<Vector2Int>>();
            var pos = new Dictionary<Vector2Int, Vector3>();
            foreach (var s in segs)
            {
                var ka = Key(s.a); var kb = Key(s.b);
                if (ka == kb) continue;
                pos[ka] = s.a; pos[kb] = s.b;
                if (!adj.TryGetValue(ka, out var la)) adj[ka] = la = new List<Vector2Int>();
                if (!adj.TryGetValue(kb, out var lb)) adj[kb] = lb = new List<Vector2Int>();
                if (!la.Contains(kb)) la.Add(kb);
                if (!lb.Contains(ka)) lb.Add(ka);
            }
            var used = new HashSet<(Vector2Int, Vector2Int)>();
            var loops = new List<List<Vector3>>();
            foreach (var start in adj.Keys)
            {
                foreach (var first in adj[start])
                {
                    if (used.Contains((start, first))) continue;
                    var loop = new List<Vector3> { pos[start] };
                    Vector2Int prev = start, cur = first;
                    used.Add((start, first)); used.Add((first, start));
                    int guard = 0;
                    while (cur != start && guard++ < 10000)
                    {
                        loop.Add(pos[cur]);
                        Vector2Int next = default; bool found = false;
                        foreach (var c in adj[cur]) if (c != prev && !used.Contains((cur, c))) { next = c; found = true; break; }
                        if (!found) break;
                        used.Add((cur, next)); used.Add((next, cur));
                        prev = cur; cur = next;
                    }
                    if (cur == start && loop.Count >= 3) loops.Add(loop);
                }
            }
            return loops;
        }

        /// <summary>Ear clipping in the (z, y) plane. Returns indices into poly, or null.</summary>
        static List<int> EarClip(List<Vector3> poly)
        {
            var pts = new List<Vector2>(); foreach (var p in poly) pts.Add(new Vector2(p.z, p.y));
            float area = 0f; for (int i = 0; i < pts.Count; i++) { var a = pts[i]; var b = pts[(i + 1) % pts.Count]; area += a.x * b.y - b.x * a.y; }
            var idx = new List<int>(); for (int i = 0; i < pts.Count; i++) idx.Add(i);
            if (area < 0f) idx.Reverse();
            var result = new List<int>();
            float Cross(int i0, int i1, int i2) { Vector2 a = pts[i0], b = pts[i1], c = pts[i2]; return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x); }
            int guard = 0;
            while (idx.Count > 3 && guard++ < 20000)
            {
                int n = idx.Count, best = -1;
                for (int i = 0; i < n; i++)
                {
                    int i0 = idx[(i + n - 1) % n], i1 = idx[i], i2 = idx[(i + 1) % n];
                    // drop collinear / duplicate points: they never form a real ear
                    if (Mathf.Abs(Cross(i0, i1, i2)) < 1e-7f) { best = -2 - i; break; }
                }
                if (best <= -2) { idx.RemoveAt(-2 - best); continue; }
                for (int i = 0; i < n && best < 0; i++)
                {
                    int i0 = idx[(i + n - 1) % n], i1 = idx[i], i2 = idx[(i + 1) % n];
                    if (Cross(i0, i1, i2) <= 0f) continue;
                    bool inside = false;
                    foreach (int j in idx)
                    {
                        if (j == i0 || j == i1 || j == i2) continue;
                        var pj = pts[j];
                        if ((pj - pts[i0]).sqrMagnitude < 1e-10f || (pj - pts[i1]).sqrMagnitude < 1e-10f || (pj - pts[i2]).sqrMagnitude < 1e-10f) continue;
                        if (InTri(pj, pts[i0], pts[i1], pts[i2])) { inside = true; break; }
                    }
                    if (!inside) best = i;
                }
                if (best < 0)
                {
                    // slightly self-touching outline: clip the most convex corner anyway
                    float bestCross = 0f;
                    for (int i = 0; i < n; i++) { float c = Cross(idx[(i + n - 1) % n], idx[i], idx[(i + 1) % n]); if (c > bestCross) { bestCross = c; best = i; } }
                    if (best < 0) return result.Count > 0 ? result : null;
                }
                result.Add(idx[(best + n - 1) % n]); result.Add(idx[best]); result.Add(idx[(best + 1) % n]);
                idx.RemoveAt(best);
            }
            if (idx.Count == 3 && Mathf.Abs(Cross(idx[0], idx[1], idx[2])) > 1e-9f) { result.Add(idx[0]); result.Add(idx[1]); result.Add(idx[2]); }
            return result;
        }

        static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        static (Transform pivot, Collider col) MakeLeaf(GameObject gate, string name, Half h, Vector3 hinge, List<Material> mats, int stage)
        {
            var pivot = new GameObject(name + " (hinge)").transform;
            pivot.SetParent(gate.transform, false);
            pivot.localPosition = hinge;
            var leaf = new GameObject(name);
            leaf.transform.SetParent(pivot, false);

            var mesh = new Mesh();
            var verts = new List<Vector3>(); foreach (var p in h.v) verts.Add(p - hinge);
            mesh.SetVertices(verts); mesh.SetNormals(h.n); mesh.SetUVs(0, h.uv);
            var used = new List<Material>();
            var keys = new List<int>(h.tris.Keys); keys.Sort();
            mesh.subMeshCount = keys.Count;
            for (int i = 0; i < keys.Count; i++) { mesh.SetTriangles(h.tris[keys[i]], i); used.Add(mats[keys[i]]); }
            mesh.RecalculateBounds();
            mesh = AssetIO.SaveMesh(mesh, Gen + "/Stage" + stage + "_" + name + ".asset", false);

            leaf.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = leaf.AddComponent<MeshRenderer>();
            mr.sharedMaterials = used.ToArray();
            var col = BiomeKit.Box(leaf, mesh.bounds.center, mesh.bounds.size);
            col.enabled = false;
            return (pivot, col);
        }

        // ================================================================== plate beacon
        public static PlateBeacon Beacon(StageContext ctx, GameObject plateRoot, WeightPlate wp, Color color, int points, Vector3 gemAnchor, float radius, float ringY)
        {
            var ringMesh = AssetIO.SaveMesh(Annulus(radius, radius + 0.14f, 56), Gen + "/Beacon_Ring_" + Mathf.RoundToInt(radius * 100) + ".asset", false);
            var gemMesh = AssetIO.SaveMesh(Gem(0.16f, 0.26f), Gen + "/Beacon_Gem.asset", false);
            string tag = ColorUtility.ToHtmlStringRGB(color);
            var ringMat = AssetIO.SaveMaterial(AssetIO.Root + "/Materials/Beacon_Ring_" + tag + ".mat", color, null, 0.2f, color * 1.2f, false);
            var rippleMat = AssetIO.SaveMaterial(AssetIO.Root + "/Materials/Beacon_Ripple_" + tag + ".mat", new Color(color.r, color.g, color.b, 0.6f), null, 0.1f, color, true);
            var gemMat = AssetIO.SaveMaterial(AssetIO.Root + "/Materials/Beacon_Gem.mat", new Color(0.9f, 0.92f, 0.95f), null, 0.85f, new Color(0.12f, 0.12f, 0.13f), false);

            var root = new GameObject("Beacon");
            root.transform.SetParent(plateRoot.transform, false);

            var ring = Flat(root.transform, "GlowRing", ringMesh, ringMat, ringY);
            var ripple = Flat(root.transform, "Ripple", ringMesh, rippleMat, ringY + 0.01f);

            var gemRoot = new GameObject("WeightGems").transform;
            gemRoot.SetParent(root.transform, false);
            gemRoot.localPosition = gemAnchor;
            var gems = new Renderer[points];
            float spacing = 0.46f;
            for (int i = 0; i < points; i++)
            {
                var g = new GameObject("Gem_" + (i + 1));
                g.transform.SetParent(gemRoot, false);
                g.transform.localPosition = new Vector3((i - (points - 1) * 0.5f) * spacing, 0f, 0f);
                g.AddComponent<MeshFilter>().sharedMesh = gemMesh;
                var r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = gemMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                gems[i] = r;
            }

            var pb = plateRoot.AddComponent<PlateBeacon>();
            pb.plate = wp; pb.ring = ring; pb.ripple = ripple; pb.gemRoot = gemRoot; pb.gems = gems; pb.color = color;
            pb.activeColor = wp.activeColor;
            return pb;
        }

        static Renderer Flat(Transform parent, string name, Mesh mesh, Material mat, float y)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0, y, 0);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        static Mesh Annulus(float rIn, float rOut, int seg)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var n = new List<Vector3>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Add(d * rIn); v.Add(d * rOut); n.Add(Vector3.up); n.Add(Vector3.up);
                if (i < seg) { int k = i * 2; t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
            }
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        public static Mesh Gem(float r, float h)
        {
            // low poly octahedron-ish gem (6 sides), flat shaded
            var ring = new List<Vector3>();
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; ring.Add(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r)); }
            Vector3 top = Vector3.up * h, bot = Vector3.down * h * 0.9f;
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < 6; i++)
            {
                Vector3 a = ring[i], b = ring[(i + 1) % 6];
                int k = v.Count; v.AddRange(new[] { top, b, a }); t.AddRange(new[] { k, k + 1, k + 2 });
                k = v.Count; v.AddRange(new[] { bot, a, b }); t.AddRange(new[] { k, k + 1, k + 2 });
            }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }
}
