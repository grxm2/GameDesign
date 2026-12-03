using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Visual-only extension of an island under something that must stay where it is (puzzle pieces, bridge ends,
    /// lift frames) but whose base hangs past the rim: a low-poly shelf whose top is flush with the island top and
    /// whose sides drop away like the island's own cliff, using the island's own grass + cliff materials.
    /// No collider: walkable ground, edge guards and puzzle colliders are unchanged.
    /// </summary>
    internal static class RimPatch
    {
        static Transform Group(StageContext ctx)
        {
            var g = ctx.environment.Find("Rim patches");
            return g ? g : StageKit.Group(ctx.environment, "Rim patches");
        }

        /// <summary>Builds a shelf under the given world points (base points hanging over the void). Returns null if
        /// no island ground is near enough to tie it to.</summary>
        internal static GameObject Under(StageContext ctx, string name, IList<Vector3> overhang, float baseY)
        {
            var pts = new List<Vector3>();
            MeshCollider land = null;
            RaycastHit top = default;
            var inSum = Vector3.zero;
            foreach (var p in overhang)
            {
                var island = Nearest(ctx, p);
                if (!island) continue;
                var col = island.GetComponentInChildren<MeshCollider>();
                var inward = col.bounds.center - p; inward.y = 0f; inward.Normalize();
                for (float d = 0.15f; d <= 3.01f; d += 0.15f)
                {
                    var q = p + inward * d;
                    if (!Ground(col, q, baseY, out var hit)) continue;
                    inSum += inward;
                    pts.Add(p);
                    // reach well into the island so the shelf reads as part of its rim, not a loose stub
                    pts.Add(hit.point + inward * 0.9f);
                    if (!land) { land = col; top = hit; }
                    break;
                }
            }
            if (!land) return null;

            float topY = pts.Where((_, i) => i % 2 == 1).Average(p => p.y) - 0.02f;
            var hull = Hull(pts.Select(p => new Vector2(p.x, p.z)).ToList());
            var c = hull.Aggregate(Vector2.zero, (a, v) => a + v) / hull.Count;
            // a little margin all round, and never a sliver
            hull = hull.Select(v => { var d = v - c; float m = d.magnitude; return c + d * ((m + 0.35f) / Mathf.Max(m, 0.01f)); }).ToList();
            float span = hull.Max(v => (v - c).magnitude);
            if (span < 0.6f) hull = hull.Select(v => c + (v - c) * (0.6f / span)).ToList();

            var mats = Materials(land, top, c, topY);
            var go = new GameObject("Rim patch - " + name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(Group(ctx), false);
            go.transform.SetPositionAndRotation(new Vector3(c.x, topY, c.y), Quaternion.identity);
            // the underside tucks back into the island's cliff instead of tapering to a free-hanging spike
            var inDir = new Vector2(inSum.x, inSum.z).normalized;
            float reach = hull.Max(v => Vector2.Dot(v - c, inDir));
            var anchor = inDir * Mathf.Max(reach, 0.5f);
            float depth = Mathf.Clamp(span * 0.9f, 0.7f, 1.6f);
            var mesh = Build(hull.Select(v => v - c).ToList(), anchor, depth, name.GetHashCode());
            string path = $"{AssetIO.Root}/Generated/RimPatches/S{ctx.stage}_{Safe(name)}.asset";
            go.GetComponent<MeshFilter>().sharedMesh = Save(mesh, path);
            go.GetComponent<MeshRenderer>().sharedMaterials = mats;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        static bool Ground(MeshCollider col, Vector3 p, float baseY, out RaycastHit hit)
        {
            var ray = new Ray(new Vector3(p.x, baseY + 0.8f, p.z), Vector3.down);
            return col.Raycast(ray, out hit, 1.4f) && hit.normal.y > 0.75f;
        }

        static Transform Nearest(StageContext ctx, Vector3 p)
        {
            Transform best = null; float bestD = float.MaxValue;
            foreach (Transform island in ctx.islands)
            {
                var col = island.GetComponentInChildren<MeshCollider>();
                if (!col) continue;
                float d = (col.ClosestPointOnBounds(p) - p).sqrMagnitude + Mathf.Abs(col.bounds.max.y - p.y) * 4f;
                if (d < bestD) { bestD = d; best = island; }
            }
            return best;
        }

        /// <summary>grass top, grass lip, upper cliff band, lower cliff band: read off the island mesh itself.</summary>
        static Material[] Materials(MeshCollider land, RaycastHit top, Vector2 c, float topY)
        {
            var r = land.GetComponent<MeshRenderer>();
            var mats = r ? r.sharedMaterials : new Material[0];
            Material At(RaycastHit h)
            {
                var mesh = land.sharedMesh;
                int idx = h.triangleIndex * 3;
                for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
                {
                    var sm = mesh.GetSubMesh(s);
                    if (idx >= sm.indexStart && idx < sm.indexStart + sm.indexCount) return mats[s];
                }
                return mats.Length > 0 ? mats[0] : null;
            }
            var grass = At(top);
            Material Side(float drop)
            {
                // shoot at the island's cliff from outside, at this depth below the top
                var centre = land.bounds.center;
                var from = new Vector3(c.x, topY - drop, c.y);
                var dir = new Vector3(centre.x, topY - drop, centre.z) - from;
                from -= dir.normalized * 4f;
                return land.Raycast(new Ray(from, dir.normalized), out var h, dir.magnitude + 8f) ? At(h) : grass;
            }
            return new[] { grass, grass, Side(0.6f), Side(1.4f) };
        }

        static Mesh Build(List<Vector2> hull, Vector2 anchor, float depth, int seed)
        {
            var rng = new System.Random(seed);
            float J() => ((float)rng.NextDouble() - 0.5f) * 0.1f;
            int n = hull.Count;
            // ring 0 = top edge, then the grass lip, two cliff bands and a blunt point underneath; lower rings
            // shrink towards an anchor inside the island so the bottom disappears into its cliff
            var rings = new List<Vector3[]>();
            float[] ys = { 0f, -0.25f, -0.55f * depth, -0.85f * depth };
            float[] k = { 1f, 0.88f, 0.55f, 0.25f };
            for (int r = 0; r < ys.Length; r++)
                rings.Add(hull.Select(v => { var w = anchor + (v - anchor) * k[r]; return new Vector3(w.x + (r > 0 ? J() : 0f), ys[r] + (r > 0 ? J() : 0f), w.y + (r > 0 ? J() : 0f)); }).ToArray());
            var tip = new Vector3(anchor.x, -depth, anchor.y);

            var verts = new List<Vector3>();
            var subs = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
            void Tri(int sub, Vector3 a, Vector3 b, Vector3 cc, Vector3 want)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, cc - a), want) < 0f) (b, cc) = (cc, b);
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(cc);
                subs[sub].Add(i); subs[sub].Add(i + 1); subs[sub].Add(i + 2);
            }
            for (int j = 0; j < n; j++) Tri(0, Vector3.zero, rings[0][j], rings[0][(j + 1) % n], Vector3.up);
            for (int r = 0; r < rings.Count - 1; r++)
                for (int j = 0; j < n; j++)
                {
                    int j1 = (j + 1) % n;
                    Vector3 a = rings[r][j], b = rings[r][j1], cc = rings[r + 1][j1], d = rings[r + 1][j];
                    var outward = (a + b) * 0.5f - new Vector3(anchor.x, 0f, anchor.y); outward.y = 0f;
                    int sub = r == 0 ? 1 : r == 1 ? 2 : 3;
                    Tri(sub, a, b, cc, outward);
                    Tri(sub, a, cc, d, outward);
                }
            var last = rings[rings.Count - 1];
            for (int j = 0; j < n; j++)
            {
                var outward = (last[j] + last[(j + 1) % n]) * 0.5f - new Vector3(anchor.x, 0f, anchor.y); outward.y = -0.5f;
                Tri(3, last[j], last[(j + 1) % n], tip, outward);
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.subMeshCount = 4;
            for (int s = 0; s < 4; s++) mesh.SetTriangles(subs[s], s);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static List<Vector2> Hull(List<Vector2> p)
        {
            p = p.Distinct().OrderBy(v => v.x).ThenBy(v => v.y).ToList();
            if (p.Count < 3) return p.Count == 2 ? new List<Vector2> { p[0], p[1], (p[0] + p[1]) * 0.5f + Vector2.Perpendicular(p[1] - p[0]).normalized * 0.3f } : p;
            float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
            var h = new List<Vector2>();
            foreach (var pass in new[] { p, Enumerable.Reverse(p).ToList() })
            {
                int start = h.Count;
                foreach (var v in pass)
                {
                    while (h.Count >= start + 2 && Cross(h[h.Count - 2], h[h.Count - 1], v) <= 0f) h.RemoveAt(h.Count - 1);
                    h.Add(v);
                }
                h.RemoveAt(h.Count - 1);
            }
            return h;
        }

        static Mesh Save(Mesh mesh, string path)
        {
            AssetIO.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            mesh.name = System.IO.Path.GetFileNameWithoutExtension(path);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!existing) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        static string Safe(string s) => new string(s.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());
    }
}
