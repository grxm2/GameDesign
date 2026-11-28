using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Small procedural modelling kit used to author every original mesh in the game.
    /// All triangles get their own vertices (flat shading) and a UV pointing at a palette cell.
    /// Geometry is deterministic: all randomness comes from the seeded RNG.
    /// </summary>
    public class MeshBuilder
    {
        public readonly List<Vector3> verts = new List<Vector3>();
        public readonly List<Vector2> uvs = new List<Vector2>();
        public readonly List<int> tris = new List<int>();
        public Matrix4x4 xf = Matrix4x4.identity;

        readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();
        readonly System.Random rng;

        public MeshBuilder(int seed) { rng = new System.Random(seed); }

        // ---------------------------------------------------------------- random helpers
        public float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        public int RI(int minInclusive, int maxExclusive) => rng.Next(minInclusive, maxExclusive);
        public bool Chance(float p) => rng.NextDouble() < p;
        public Vector3 RandomOnSphere()
        {
            float z = R(-1f, 1f), a = R(0f, Mathf.PI * 2f), r = Mathf.Sqrt(1f - z * z);
            return new Vector3(r * Mathf.Cos(a), z, r * Mathf.Sin(a));
        }

        // ---------------------------------------------------------------- transform stack
        public void Push(Matrix4x4 m) { stack.Push(xf); xf = xf * m; }
        public void Push(Vector3 pos, Quaternion rot, Vector3 scale) => Push(Matrix4x4.TRS(pos, rot, scale));
        public void Push(Vector3 pos, Quaternion rot) => Push(Matrix4x4.TRS(pos, rot, Vector3.one));
        public void Push(Vector3 pos) => Push(Matrix4x4.Translate(pos));
        public void Pop() { xf = stack.Pop(); }

        // ---------------------------------------------------------------- primitives
        public void TriRaw(Vector3 a, Vector3 b, Vector3 c, Vector2 uv)
        {
            int i = verts.Count;
            verts.Add(xf.MultiplyPoint3x4(a));
            verts.Add(xf.MultiplyPoint3x4(b));
            verts.Add(xf.MultiplyPoint3x4(c));
            uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }

        /// <summary>Adds a triangle whose front face points along <paramref name="outward"/>.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector2 uv, Vector3 outward)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(n, outward) < 0f) TriRaw(a, c, b, uv);
            else TriRaw(a, b, c, uv);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv, Vector3 outward)
        {
            Tri(a, b, c, uv, outward);
            Tri(a, c, d, uv, outward);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv1, Vector2 uv2, Vector3 outward)
        {
            Tri(a, b, c, uv1, outward);
            Tri(a, c, d, uv2, outward);
        }

        /// <summary>Two-sided triangle (for blades of grass, petals, fronds, energy fields).</summary>
        public void DoubleTri(Vector3 a, Vector3 b, Vector3 c, Vector2 uv)
        {
            TriRaw(a, b, c, uv);
            TriRaw(a, c, b, uv);
        }

        public void DoubleQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv)
        {
            DoubleTri(a, b, c, uv);
            DoubleTri(a, c, d, uv);
        }

        // ---------------------------------------------------------------- convex hull
        /// <summary>
        /// Builds the convex hull of a small point set (brute force, fine for &lt; ~50 points).
        /// Coplanar points are merged into polygons so faces stay clean. colorFn receives the
        /// local face normal and face centre and returns the palette UV for that face.
        /// </summary>
        public void Hull(IList<Vector3> input, Func<Vector3, Vector3, Vector2> colorFn)
        {
            var pts = new List<Vector3>();
            foreach (var p in input)
            {
                bool dup = false;
                foreach (var q in pts) if ((p - q).sqrMagnitude < 1e-8f) { dup = true; break; }
                if (!dup) pts.Add(p);
            }
            int n = pts.Count;
            if (n < 4) return;

            Vector3 cen = Vector3.zero;
            foreach (var p in pts) cen += p;
            cen /= n;
            float size = 0f;
            foreach (var p in pts) size = Mathf.Max(size, (p - cen).magnitude);
            float eps = size * 1e-3f + 1e-6f;

            var planes = new List<Vector4>();
            var setKeys = new HashSet<string>();
            var idx = new List<int>();

            for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
            for (int k = j + 1; k < n; k++)
            {
                Vector3 nrm = Vector3.Cross(pts[j] - pts[i], pts[k] - pts[i]);
                if (nrm.sqrMagnitude < 1e-12f) continue;
                nrm.Normalize();
                float d = Vector3.Dot(nrm, pts[i]);
                if (Vector3.Dot(nrm, cen) > d) { nrm = -nrm; d = -d; }

                bool ok = true;
                for (int m = 0; m < n; m++)
                {
                    if (Vector3.Dot(nrm, pts[m]) - d > eps) { ok = false; break; }
                }
                if (!ok) continue;

                bool dupPlane = false;
                foreach (var pl in planes)
                {
                    if (Vector3.Dot(new Vector3(pl.x, pl.y, pl.z), nrm) > 0.99999f && Mathf.Abs(pl.w - d) < eps)
                    { dupPlane = true; break; }
                }
                if (dupPlane) continue;

                idx.Clear();
                for (int m = 0; m < n; m++)
                    if (Mathf.Abs(Vector3.Dot(nrm, pts[m]) - d) <= eps) idx.Add(m);
                string key = string.Join(",", idx);
                if (!setKeys.Add(key)) continue;
                planes.Add(new Vector4(nrm.x, nrm.y, nrm.z, d));

                var poly = new List<Vector3>();
                foreach (int m in idx) poly.Add(pts[m]);
                Vector3 pc = Vector3.zero;
                foreach (var p in poly) pc += p;
                pc /= poly.Count;
                Vector3 u = (poly[0] - pc).normalized;
                Vector3 v = Vector3.Cross(nrm, u);
                poly.Sort((p1, p2) =>
                    Mathf.Atan2(Vector3.Dot(p1 - pc, v), Vector3.Dot(p1 - pc, u))
                        .CompareTo(Mathf.Atan2(Vector3.Dot(p2 - pc, v), Vector3.Dot(p2 - pc, u))));
                Vector2 uv = colorFn(nrm, pc);
                for (int t = 1; t < poly.Count - 1; t++) Tri(poly[0], poly[t], poly[t + 1], uv, nrm);
            }
        }

        public void Box(Vector3 c, Vector3 size, Func<Vector3, Vector3, Vector2> colorFn)
        {
            BevelBox(c, size, 0f, colorFn);
        }

        /// <summary>Chamfered box built as the hull of 24 corner points (bevel 0 = plain box).</summary>
        public void BevelBox(Vector3 c, Vector3 size, float bevel, Func<Vector3, Vector3, Vector2> colorFn, float jitter = 0f)
        {
            Vector3 h = size * 0.5f;
            bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.9f);
            var pts = new List<Vector3>(24);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 corner = new Vector3(sx * h.x, sy * h.y, sz * h.z);
                if (bevel <= 0f)
                {
                    pts.Add(corner + Jit(jitter));
                }
                else
                {
                    pts.Add(corner - new Vector3(sx * bevel, 0, 0) + Jit(jitter));
                    pts.Add(corner - new Vector3(0, sy * bevel, 0) + Jit(jitter));
                    pts.Add(corner - new Vector3(0, 0, sz * bevel) + Jit(jitter));
                }
            }
            for (int i = 0; i < pts.Count; i++) pts[i] += c;
            Hull(pts, colorFn);
        }

        Vector3 Jit(float j) => j <= 0f ? Vector3.zero : new Vector3(R(-j, j), R(-j, j), R(-j, j));

        /// <summary>Low-poly ellipsoid "blob" (rocks, bushes) from random points on a sphere.</summary>
        public void Blob(Vector3 c, Vector3 radii, int count, Func<Vector3, Vector3, Vector2> colorFn, float irregular = 0.15f)
        {
            var pts = new List<Vector3>();
            // golden-spiral distribution + jitter keeps blobs well rounded but irregular
            float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
            float rot = R(0f, 6.283f);
            for (int i = 0; i < count; i++)
            {
                float y = 1f - (i / (float)(count - 1)) * 2f;
                float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                float th = golden * i + rot;
                Vector3 p = new Vector3(Mathf.Cos(th) * r, y, Mathf.Sin(th) * r);
                p += new Vector3(R(-irregular, irregular), R(-irregular, irregular), R(-irregular, irregular));
                p = Vector3.Scale(p, radii) * R(1f - irregular, 1f + irregular * 0.5f);
                pts.Add(c + p);
            }
            Hull(pts, colorFn);
        }

        /// <summary>Icosphere points (subdivided icosahedron) hulled – used for orbs and the player ball.</summary>
        public void IcoSphere(Vector3 c, float radius, int subdivisions, Func<Vector3, Vector3, Vector2> colorFn)
        {
            Hull(IcoPoints(subdivisions, radius, c), colorFn);
        }

        public static List<Vector3> IcoPoints(int subdivisions, float radius, Vector3 c)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            var f = new List<int[]>
            {
                new[]{0,11,5}, new[]{0,5,1}, new[]{0,1,7}, new[]{0,7,10}, new[]{0,10,11},
                new[]{1,5,9}, new[]{5,11,4}, new[]{11,10,2}, new[]{10,7,6}, new[]{7,1,8},
                new[]{3,9,4}, new[]{3,4,2}, new[]{3,2,6}, new[]{3,6,8}, new[]{3,8,9},
                new[]{4,9,5}, new[]{2,4,11}, new[]{6,2,10}, new[]{8,6,7}, new[]{9,8,1}
            };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            for (int s = 0; s < subdivisions; s++)
            {
                var cache = new Dictionary<long, int>();
                var nf = new List<int[]>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (cache.TryGetValue(key, out int r)) return r;
                    v.Add(((v[a] + v[b]) * 0.5f).normalized);
                    cache[key] = v.Count - 1;
                    return v.Count - 1;
                }
                foreach (var tri in f)
                {
                    int a = Mid(tri[0], tri[1]), b = Mid(tri[1], tri[2]), cc = Mid(tri[2], tri[0]);
                    nf.Add(new[] { tri[0], a, cc }); nf.Add(new[] { tri[1], b, a });
                    nf.Add(new[] { tri[2], cc, b }); nf.Add(new[] { a, b, cc });
                }
                f = nf;
            }
            var result = new List<Vector3>();
            foreach (var p in v) result.Add(c + p * radius);
            return result;
        }

        // ---------------------------------------------------------------- tubes & lathes
        /// <summary>
        /// Sweeps a polygonal ring along a path (trunks, branches, ropes, barrels, pillars).
        /// uvFn(ringIndex, segmentIndex) returns the palette UV for each quad; segmentIndex -1 = caps.
        /// </summary>
        public void Tube(IList<Vector3> path, IList<float> radii, int seg, Func<int, int, Vector2> uvFn,
            bool capStart = true, bool capEnd = true, float angleOffset = 0f)
        {
            int n = path.Count;
            if (n < 2) return;
            var rings = new Vector3[n][];
            Vector3 prevNormal = Vector3.zero;
            Vector3 firstT = Vector3.up, lastT = Vector3.up;
            for (int i = 0; i < n; i++)
            {
                Vector3 t = (i == 0 ? path[1] - path[0] : i == n - 1 ? path[n - 1] - path[n - 2] : path[i + 1] - path[i - 1]).normalized;
                if (i == 0) firstT = t;
                if (i == n - 1) lastT = t;
                Vector3 nrm;
                if (i == 0) nrm = Vector3.Cross(t, Mathf.Abs(t.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                else
                {
                    nrm = prevNormal - Vector3.Dot(prevNormal, t) * t;
                    if (nrm.sqrMagnitude < 1e-6f) nrm = Vector3.Cross(t, Vector3.right);
                    nrm.Normalize();
                }
                prevNormal = nrm;
                Vector3 bin = Vector3.Cross(t, nrm);
                rings[i] = new Vector3[seg];
                for (int s = 0; s < seg; s++)
                {
                    float a = angleOffset + s * Mathf.PI * 2f / seg;
                    rings[i][s] = path[i] + (Mathf.Cos(a) * nrm + Mathf.Sin(a) * bin) * radii[i];
                }
            }
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 axis = (path[i] + path[i + 1]) * 0.5f;
                for (int s = 0; s < seg; s++)
                {
                    Vector3 a = rings[i][s], b = rings[i][(s + 1) % seg], c = rings[i + 1][(s + 1) % seg], d = rings[i + 1][s];
                    Vector3 mid = (a + b + c + d) * 0.25f;
                    Quad(a, b, c, d, uvFn(i, s), mid - axis);
                }
            }
            if (capStart && radii[0] > 1e-4f)
                for (int s = 0; s < seg; s++) Tri(path[0], rings[0][s], rings[0][(s + 1) % seg], uvFn(0, -1), -firstT);
            if (capEnd && radii[n - 1] > 1e-4f)
                for (int s = 0; s < seg; s++) Tri(path[n - 1], rings[n - 1][s], rings[n - 1][(s + 1) % seg], uvFn(n - 1, -1), lastT);
        }

        /// <summary>Vertical lathe: profile entries are (radius, height).</summary>
        public void Lathe(Vector3 c, IList<Vector2> profile, int seg, Func<int, int, Vector2> uvFn, bool capStart = true, bool capEnd = true, float angleOffset = 0f)
        {
            var path = new List<Vector3>();
            var radii = new List<float>();
            foreach (var p in profile) { path.Add(c + Vector3.up * p.y); radii.Add(p.x); }
            Tube(path, radii, seg, uvFn, capStart, capEnd, angleOffset);
        }

        /// <summary>Closed ring (torus) – armillary rings, rope knots, door handles.</summary>
        public void Torus(Vector3 c, Quaternion rot, float radius, float tubeRadius, int seg, int tubeSeg, Vector2 uv)
        {
            var path = new List<Vector3>();
            var radii = new List<float>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                path.Add(c + rot * new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
                radii.Add(tubeRadius);
            }
            Tube(path, radii, tubeSeg, (i, s) => uv, false, false);
        }

        // ---------------------------------------------------------------- foliage
        /// <summary>
        /// One serrated, drooping foliage shell (star-shaped disc). Several stacked shells make the
        /// layered stylised canopy seen in the reference art.
        /// </summary>
        public void LeafLayer(Vector3 c, float radius, float thickness, int points, float droop, float rot,
            Pal family, int shadeTop, int shadeBottom)
        {
            int n = points * 2;
            var ring = new Vector3[n];
            for (int k = 0; k < n; k++)
            {
                float ang = rot + k * Mathf.PI * 2f / n;
                float r = (k % 2 == 0) ? radius * R(0.88f, 1.1f) : radius * R(0.5f, 0.66f);
                float f = r / radius;
                float dy = -droop * f * f + R(-0.05f, 0.05f) * radius;
                ring[k] = c + new Vector3(Mathf.Cos(ang) * r, dy, Mathf.Sin(ang) * r);
            }
            Vector3 top = c + Vector3.up * thickness * 0.6f;
            Vector3 bot = c - Vector3.up * thickness * 0.35f;
            for (int k = 0; k < n; k++)
            {
                Vector3 a = ring[k], b = ring[(k + 1) % n];
                int st = Mathf.Clamp(shadeTop + RI(-1, 2), 0, 7);
                Tri(top, a, b, Palette.UV(family, st), Vector3.up);
                Tri(bot, b, a, Palette.UV(family, shadeBottom), Vector3.down);
            }
        }

        /// <summary>A foliage cluster made of 2-3 stacked leaf layers.</summary>
        public void LeafCluster(Vector3 c, float size, Pal family, int layers = 3, float flatten = 1f)
        {
            float rot = R(0f, 6.283f);
            for (int l = 0; l < layers; l++)
            {
                Vector3 lc = c + Vector3.up * (size * 0.36f * l * flatten);
                float rad = size * (1f - 0.27f * l) * R(0.92f, 1.06f);
                LeafLayer(lc, rad, size * 0.42f * flatten, RI(7, 10), size * 0.42f * flatten, rot + l * 0.37f,
                    family, 3 + l, 1);
            }
        }

        // ---------------------------------------------------------------- output
        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (verts.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            m.RecalculateTangents();
            return m;
        }

        // ---------------------------------------------------------------- colour helpers
        public Func<Vector3, Vector3, Vector2> Faceted(Pal fam, int baseShade, int jitter = 1, float topBoost = 1.5f)
        {
            return (n, c) => Palette.UV(fam, Mathf.Clamp(baseShade + Mathf.RoundToInt(n.y * topBoost) + RI(-jitter, jitter + 1), 0, 7));
        }

        public Func<Vector3, Vector3, Vector2> FacetedTwo(Pal top, Pal side, int baseShade, float topThreshold = 0.6f)
        {
            return (n, c) => n.y > topThreshold
                ? Palette.UV(top, Mathf.Clamp(baseShade + RI(-1, 2), 0, 7))
                : Palette.UV(side, Mathf.Clamp(baseShade + Mathf.RoundToInt(n.y * 1.5f) + RI(-1, 2), 0, 7));
        }

        public static Func<Vector3, Vector3, Vector2> Flat(Pal fam, int shade)
        {
            Vector2 uv = Palette.UV(fam, shade);
            return (n, c) => uv;
        }
    }
}
