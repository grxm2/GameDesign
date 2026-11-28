using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    public struct IslandStyle
    {
        public Pal grass, grassDeep, dirt, rock, rockDark;

        public static IslandStyle Forest => new IslandStyle { grass = Pal.Grass, grassDeep = Pal.GrassDeep, dirt = Pal.Dirt, rock = Pal.Rock, rockDark = Pal.RockDark };
        public static IslandStyle Ruins => new IslandStyle { grass = Pal.GrassOlive, grassDeep = Pal.Moss, dirt = Pal.Dirt, rock = Pal.RockWarm, rockDark = Pal.Rock };
        public static IslandStyle Crystal => new IslandStyle { grass = Pal.GrassTeal, grassDeep = Pal.LeafTeal, dirt = Pal.Dirt, rock = Pal.RockCool, rockDark = Pal.RockDark };
    }

    public class IslandData
    {
        public Mesh mesh;
        public Vector3[] top;
        public float hx, hz, exponent;
    }

    /// <summary>
    /// Procedural generators for every original 3D asset used by the game. Each function is
    /// deterministic for a given seed so regenerating never changes the art unexpectedly.
    /// Units are metres; the player ball is 1 m in diameter.
    /// </summary>
    public static class ModelLibrary
    {
        static Vector2 UV(Pal p, int s) => Palette.UV(p, Mathf.Clamp(s, 0, 7));
        static Vector3 Horiz(Vector3 v) => new Vector3(v.x, 0f, v.z);

        // =====================================================================================
        // FLOATING ISLANDS
        // =====================================================================================
        /// <summary>
        /// Floating island: flat walkable grass top (superellipse outline with outward-only noise),
        /// overhanging turf lip, dirt band and a faceted rock cliff that tapers into several
        /// stalactite tips. The top is exactly y = 0 so gameplay physics stay predictable.
        /// </summary>
        public static IslandData Island(string name, float hx, float hz, int seed, IslandStyle st, float exponent = 3.2f, float depthMul = 1f)
        {
            var b = new MeshBuilder(seed);
            float per = 2f * Mathf.PI * Mathf.Sqrt((hx * hx + hz * hz) * 0.5f);
            int N = Mathf.Clamp(Mathf.RoundToInt(per / 0.85f), 28, 110);

            var noise = new float[N];
            for (int i = 0; i < N; i++) noise[i] = b.R(0f, 1f);
            for (int pass = 0; pass < 2; pass++)
            {
                var tmp = (float[])noise.Clone();
                for (int i = 0; i < N; i++) noise[i] = (tmp[(i - 1 + N) % N] + 2f * tmp[i] + tmp[(i + 1) % N]) * 0.25f;
            }

            var top = new Vector3[N];
            var outw = new Vector3[N];
            float pe = 2f / exponent, pg = 2f * (exponent - 1f) / exponent;
            for (int i = 0; i < N; i++)
            {
                float th = i * Mathf.PI * 2f / N + 0.0001f;
                float c = Mathf.Cos(th), s = Mathf.Sin(th);
                float px = hx * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), pe);
                float pz = hz * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), pe);
                Vector3 o = new Vector3(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), pg) / hx, 0f, Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), pg) / hz).normalized;
                outw[i] = o;
                top[i] = new Vector3(px, 0f, pz) + o * noise[i] * 0.55f;
            }

            System.Func<Vector2> grassUV = () =>
            {
                float r = b.R(0f, 1f);
                int shade = r < 0.6f ? 4 : r < 0.95f ? 5 : 3;
                return UV(st.grass, shade);
            };

            // --- top surface (flat, three rings for subtle colour variation)
            float[] scales = { 0.36f, 0.7f, 1f };
            var rings = new Vector3[3][];
            for (int r = 0; r < 3; r++)
            {
                rings[r] = new Vector3[N];
                for (int i = 0; i < N; i++)
                    rings[r][i] = r == 2 ? top[i] : top[i] * scales[r] + new Vector3(b.R(-0.15f, 0.15f), 0f, b.R(-0.15f, 0.15f));
            }
            for (int i = 0; i < N; i++)
                b.Tri(Vector3.zero, rings[0][i], rings[0][(i + 1) % N], grassUV(), Vector3.up);
            for (int r = 0; r < 2; r++)
                for (int i = 0; i < N; i++)
                {
                    int i1 = (i + 1) % N;
                    b.Tri(rings[r][i], rings[r][i1], rings[r + 1][i1], grassUV(), Vector3.up);
                    b.Tri(rings[r][i], rings[r + 1][i1], rings[r + 1][i], grassUV(), Vector3.up);
                }

            // --- turf lip and dirt band
            var L1 = new Vector3[N];
            var L2 = new Vector3[N];
            for (int i = 0; i < N; i++)
            {
                L1[i] = top[i] + outw[i] * 0.22f + Vector3.down * (0.3f + b.R(-0.05f, 0.05f));
                L2[i] = top[i] + outw[i] * 0.06f + Vector3.down * (0.58f + b.R(-0.06f, 0.06f));
            }
            RingQuads(b, top, L1, (i) => UV(st.grassDeep, b.RI(3, 6)), 0f);
            RingQuads(b, L1, L2, (i) => UV(st.dirt, b.RI(2, 5)), 0f);

            // --- rock cliff
            int K = 5;
            float depth = (2.8f + 0.36f * Mathf.Min(hx, hz)) * depthMul;
            var prev = L2;
            int colSeed = b.RI(0, 1000);
            for (int r = 1; r <= K; r++)
            {
                float t = r / (float)K;
                float s = 1f - 0.84f * Mathf.Pow(t, 1.45f);
                var ring = new Vector3[N];
                for (int i = 0; i < N; i++)
                {
                    float jx = b.R(-0.35f, 0.35f) * (0.3f + t);
                    float jz = b.R(-0.35f, 0.35f) * (0.3f + t);
                    float vj = t > 0.55f ? b.R(-0.12f, 0.5f) * t : b.R(-0.06f, 0.06f);
                    ring[i] = new Vector3(top[i].x * s + jx, -0.58f - depth * t * (1f + vj), top[i].z * s + jz);
                }
                for (int i = 0; i < N; i++)
                {
                    int i1 = (i + 1) % N;
                    bool darkCol = (i * 7 + colSeed) % 4 == 0;
                    Pal fam = darkCol ? st.rockDark : st.rock;
                    int shade = 5 - (r * 3) / K + ((i + colSeed) % 3 == 0 ? -1 : 0);
                    Vector3 mid = (prev[i] + prev[i1] + ring[i] + ring[i1]) * 0.25f;
                    b.Quad(prev[i], prev[i1], ring[i1], ring[i],
                        UV(fam, shade + b.RI(-1, 1)), UV(fam, shade + b.RI(-1, 2)),
                        Horiz(mid) + Vector3.down * 0.25f * t);
                }
                prev = ring;
            }

            // --- jagged bottom: the last ring is split into arcs that each end in a stalactite tip
            int tipsCount = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(hx, hz) / 1.6f), 3, 5);
            var tips = new Vector3[tipsCount];
            var arcStart = new int[tipsCount];
            float avgY = 0f;
            foreach (var p in prev) avgY += p.y;
            avgY /= N;
            int off = b.RI(0, N);
            for (int k = 0; k < tipsCount; k++)
            {
                arcStart[k] = (off + k * N / tipsCount) % N;
                int arcEnd = (off + (k + 1) * N / tipsCount) % N;
                Vector3 cen = Vector3.zero;
                int count = 0;
                for (int i = arcStart[k]; i != arcEnd; i = (i + 1) % N) { cen += prev[i]; count++; }
                cen /= Mathf.Max(1, count);
                tips[k] = new Vector3(cen.x * 0.45f, avgY - depth * b.R(0.35f, 0.8f), cen.z * 0.45f);
            }
            for (int k = 0; k < tipsCount; k++)
            {
                int arcEnd = arcStart[(k + 1) % tipsCount];
                for (int i = arcStart[k]; i != arcEnd; i = (i + 1) % N)
                {
                    int i1 = (i + 1) % N;
                    Vector3 mid = (prev[i] + prev[i1]) * 0.5f;
                    b.Tri(prev[i], prev[i1], tips[k], UV(st.rockDark, b.RI(1, 4)), Horiz(mid - tips[k]) + Vector3.down * 0.6f);
                }
                Vector3 v = prev[arcEnd];
                Vector3 tA = tips[k], tB = tips[(k + 1) % tipsCount];
                b.Tri(v, tA, tB, UV(st.rockDark, 2), Horiz(v) + Vector3.down * 0.5f);
            }
            for (int k = 1; k < tipsCount - 1; k++)
                b.Tri(tips[0], tips[k], tips[k + 1], UV(st.rockDark, 1), Vector3.down);

            return new IslandData { mesh = b.ToMesh(name), top = top, hx = hx, hz = hz, exponent = exponent };
        }

        static void RingQuads(MeshBuilder b, Vector3[] A, Vector3[] B, System.Func<int, Vector2> uv, float down)
        {
            int N = A.Length;
            for (int i = 0; i < N; i++)
            {
                int i1 = (i + 1) % N;
                Vector3 mid = (A[i] + A[i1] + B[i] + B[i1]) * 0.25f;
                b.Quad(A[i], A[i1], B[i1], B[i], uv(i), uv(i), Horiz(mid) + Vector3.down * down);
            }
        }

        /// <summary>
        /// Invisible collision ribbon that follows the island rim so the ball does not roll off by
        /// accident. Openings (x, z, radius) leave gaps where bridges attach.
        /// </summary>
        public static Mesh EdgeGuard(string name, Vector3[] top, float inset, float height, IList<Vector3> openings)
        {
            var b = new MeshBuilder(1);
            int N = top.Length;
            Vector2 uv = UV(Pal.Stone, 4);
            for (int i = 0; i < N; i++)
            {
                Vector3 a = Inset(top[i], inset), c = Inset(top[(i + 1) % N], inset);
                Vector3 mid = (a + c) * 0.5f;
                bool skip = false;
                if (openings != null)
                    foreach (var o in openings)
                    {
                        float dx = mid.x - o.x, dz = mid.z - o.y;
                        if (dx * dx + dz * dz < o.z * o.z) { skip = true; break; }
                    }
                if (skip) continue;
                b.DoubleQuad(a + Vector3.down * 0.6f, c + Vector3.down * 0.6f, c + Vector3.up * height, a + Vector3.up * height, uv);
            }
            return b.ToMesh(name);
        }

        static Vector3 Inset(Vector3 p, float inset)
        {
            Vector3 h = Horiz(p);
            return p - h.normalized * inset;
        }

        // =====================================================================================
        // TREES
        // =====================================================================================
        static void Trunk(MeshBuilder b, Vector3[] path, float[] radii, int seg = 6)
        {
            b.Tube(path, radii, seg, (i, s) => s < 0 ? UV(Pal.WoodDark, 3) : UV(Pal.Bark, 3 + ((s + i) % 2) + (i == 0 ? -1 : 0)), false, true, b.R(0f, 1f));
        }

        static void Roots(MeshBuilder b, int count, float spread, float r)
        {
            float rot = b.R(0f, 6.283f);
            for (int k = 0; k < count; k++)
            {
                float ang = rot + k * Mathf.PI * 2f / count + b.R(-0.3f, 0.3f);
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                float sp = spread * b.R(0.75f, 1.15f);
                var path = new[] { Vector3.up * 0.55f, dir * sp * 0.45f + Vector3.up * 0.12f, dir * sp + Vector3.down * 0.12f };
                b.Tube(path, new[] { r, r * 0.65f, r * 0.15f }, 5, (i, s) => UV(Pal.Bark, 2 + (s % 2)), false, true);
            }
        }

        static void Branch(MeshBuilder b, Vector3 from, Vector3 to, float r0, float r1)
        {
            var mid = (from + to) * 0.5f + Vector3.up * 0.18f;
            b.Tube(new[] { from, mid, to }, new[] { r0, (r0 + r1) * 0.5f, r1 }, 5, (i, s) => UV(Pal.Bark, 3 + (s % 2)), false, true);
        }

        /// <summary>
        /// Stylised trees: 0 broadleaf, 1 tall layered, 2 round, 3 pine, 4 twisted.
        /// Canopies are built from several stacked serrated leaf shells – never a single sphere.
        /// </summary>
        public static Mesh Tree(string name, int variant, int seed, Pal leaf, Pal leaf2)
        {
            var b = new MeshBuilder(seed);
            switch (variant)
            {
                case 0: // Broadleaf
                    Trunk(b, new[] { new Vector3(0, -0.3f, 0), new Vector3(0.05f, 0.7f, 0.05f), new Vector3(0.22f, 1.5f, -0.08f), new Vector3(0.12f, 2.3f, 0.02f), new Vector3(0.05f, 2.9f, 0) },
                        new[] { 0.34f, 0.27f, 0.22f, 0.17f, 0.12f });
                    Roots(b, 4, 0.95f, 0.16f);
                    Branch(b, new Vector3(0.2f, 1.7f, -0.05f), new Vector3(-0.95f, 2.5f, 0.45f), 0.13f, 0.07f);
                    Branch(b, new Vector3(0.18f, 1.9f, 0f), new Vector3(1.05f, 2.55f, -0.5f), 0.12f, 0.06f);
                    Branch(b, new Vector3(0.1f, 2.2f, 0f), new Vector3(0.35f, 2.55f, 0.9f), 0.1f, 0.05f);
                    b.LeafCluster(new Vector3(-0.95f, 2.6f, 0.45f), 1.15f, leaf);
                    b.LeafCluster(new Vector3(1.05f, 2.65f, -0.5f), 1.05f, leaf);
                    b.LeafCluster(new Vector3(0.35f, 2.7f, 0.9f), 0.9f, leaf2);
                    b.LeafCluster(new Vector3(0.05f, 3.05f, 0f), 1.3f, leaf);
                    b.LeafCluster(new Vector3(-0.3f, 3.45f, -0.5f), 0.85f, leaf2);
                    break;
                case 1: // Tall layered
                    Trunk(b, new[] { new Vector3(0, -0.3f, 0), new Vector3(0.1f, 1.2f, 0), new Vector3(-0.1f, 2.4f, 0.05f), new Vector3(0.05f, 3.6f, 0), new Vector3(0, 4.4f, 0) },
                        new[] { 0.3f, 0.24f, 0.19f, 0.14f, 0.08f });
                    Roots(b, 5, 1.0f, 0.15f);
                    b.LeafCluster(new Vector3(0f, 2.1f, 0f), 1.55f, leaf, 2);
                    b.LeafCluster(new Vector3(0.15f, 2.95f, -0.1f), 1.3f, leaf, 2);
                    b.LeafCluster(new Vector3(-0.1f, 3.7f, 0.1f), 1.0f, leaf2, 2);
                    b.LeafCluster(new Vector3(0f, 4.35f, 0f), 0.7f, leaf2, 2);
                    b.LeafCluster(new Vector3(0.9f, 2.5f, 0.5f), 0.7f, leaf2, 2);
                    break;
                case 2: // Round
                    Trunk(b, new[] { new Vector3(0, -0.3f, 0), new Vector3(0f, 0.8f, 0f), new Vector3(0.1f, 1.4f, 0f) }, new[] { 0.28f, 0.22f, 0.18f });
                    Roots(b, 4, 0.8f, 0.14f);
                    Branch(b, new Vector3(0.1f, 1.3f, 0), new Vector3(-0.65f, 2.0f, 0.2f), 0.12f, 0.06f);
                    Branch(b, new Vector3(0.1f, 1.3f, 0), new Vector3(0.65f, 2.1f, -0.3f), 0.12f, 0.06f);
                    Branch(b, new Vector3(0.1f, 1.3f, 0), new Vector3(0.1f, 2.3f, 0.65f), 0.11f, 0.05f);
                    b.LeafCluster(new Vector3(-0.65f, 2.05f, 0.2f), 0.95f, leaf, 3, 0.9f);
                    b.LeafCluster(new Vector3(0.65f, 2.15f, -0.3f), 0.95f, leaf2, 3, 0.9f);
                    b.LeafCluster(new Vector3(0.1f, 2.3f, 0.65f), 0.85f, leaf, 3, 0.9f);
                    b.LeafCluster(new Vector3(0.05f, 2.65f, -0.05f), 1.1f, leaf2, 3, 0.9f);
                    b.LeafCluster(new Vector3(-0.35f, 2.4f, -0.6f), 0.8f, leaf, 2, 0.9f);
                    break;
                case 3: // Pine
                    Trunk(b, new[] { new Vector3(0, -0.3f, 0), new Vector3(0, 1.0f, 0), new Vector3(0.03f, 2.2f, 0), new Vector3(0, 3.4f, 0), new Vector3(0, 4.3f, 0) },
                        new[] { 0.26f, 0.21f, 0.16f, 0.11f, 0.05f });
                    Roots(b, 4, 0.7f, 0.13f);
                    for (int l = 0; l < 5; l++)
                    {
                        float y = 1.05f + 0.66f * l;
                        b.LeafLayer(new Vector3(0, y, 0), 1.75f - 0.3f * l, 0.55f, 9, 0.75f, b.R(0f, 6.28f), leaf, 3 + l / 2, 1);
                    }
                    b.LeafLayer(new Vector3(0, 4.35f, 0), 0.4f, 0.45f, 6, 0.3f, 0f, leaf2, 5, 2);
                    break;
                default: // Twisted / sanctuary
                    Trunk(b, new[] { new Vector3(0, -0.3f, 0), new Vector3(0.25f, 0.8f, 0.1f), new Vector3(-0.1f, 1.6f, 0.2f), new Vector3(0.3f, 2.4f, -0.1f), new Vector3(0.6f, 3.0f, -0.2f) },
                        new[] { 0.3f, 0.24f, 0.2f, 0.15f, 0.1f });
                    Roots(b, 5, 1.0f, 0.15f);
                    Branch(b, new Vector3(-0.05f, 1.7f, 0.2f), new Vector3(-1.4f, 2.3f, 0.6f), 0.12f, 0.06f);
                    Branch(b, new Vector3(0.3f, 2.4f, -0.1f), new Vector3(1.5f, 2.7f, -0.7f), 0.1f, 0.05f);
                    b.LeafCluster(new Vector3(-1.4f, 2.35f, 0.6f), 1.15f, leaf, 2, 0.6f);
                    b.LeafCluster(new Vector3(1.5f, 2.75f, -0.7f), 1.0f, leaf, 2, 0.6f);
                    b.LeafCluster(new Vector3(0.6f, 3.1f, -0.2f), 1.25f, leaf2, 2, 0.6f);
                    b.LeafCluster(new Vector3(-0.3f, 2.6f, -0.5f), 0.75f, leaf2, 2, 0.6f);
                    break;
            }
            return b.ToMesh(name);
        }

        // =====================================================================================
        // ROCKS
        // =====================================================================================
        public static Mesh Rock(string name, int variant, int seed, Pal fam, Pal dark)
        {
            var b = new MeshBuilder(seed);
            System.Func<Vector3, Vector3, Vector2> col = (n, c) => n.y < -0.35f
                ? UV(dark, b.RI(1, 3))
                : UV(fam, 3 + Mathf.RoundToInt(n.y * 2.2f) + b.RI(-1, 2));
            switch (variant)
            {
                case 0: b.Blob(new Vector3(0, 0.45f, 0), new Vector3(0.95f, 0.7f, 0.85f), 14, col); break;
                case 1: b.Blob(new Vector3(0, 0.6f, 0), new Vector3(1.35f, 0.95f, 1.15f), 18, col); break;
                case 2: b.Blob(new Vector3(0, 0.22f, 0), new Vector3(0.45f, 0.34f, 0.4f), 10, col); break;
                case 3: b.Blob(new Vector3(0, 0.15f, 0), new Vector3(1.2f, 0.32f, 1.0f), 14, col); break;
                case 4:
                    b.Blob(new Vector3(0, 1.2f, 0), new Vector3(0.6f, 1.45f, 0.48f), 16, col, 0.1f);
                    b.Blob(new Vector3(0.55f, 0.15f, 0.3f), new Vector3(0.4f, 0.25f, 0.35f), 9, col);
                    break;
                default:
                    b.Blob(new Vector3(0, 0.5f, 0), new Vector3(0.85f, 0.65f, 0.75f), 14, col);
                    b.Blob(new Vector3(0.95f, 0.25f, 0.4f), new Vector3(0.5f, 0.35f, 0.45f), 10, col);
                    b.Blob(new Vector3(-0.7f, 0.2f, -0.6f), new Vector3(0.4f, 0.3f, 0.35f), 9, col);
                    break;
            }
            return b.ToMesh(name);
        }

        // =====================================================================================
        // GROUND COVER
        // =====================================================================================
        public static Mesh GrassTuft(string name, int variant, int seed, Pal fam)
        {
            var b = new MeshBuilder(seed);
            int count = variant == 0 ? 18 : 11;
            float radius = variant == 0 ? 0.32f : 0.42f;
            float hMin = variant == 0 ? 0.2f : 0.35f, hMax = variant == 0 ? 0.38f : 0.62f;
            for (int k = 0; k < count; k++)
            {
                float a = b.R(0f, 6.283f), r = Mathf.Sqrt(b.R(0f, 1f)) * radius;
                Vector3 p = new Vector3(Mathf.Cos(a) * r, -0.02f, Mathf.Sin(a) * r);
                float face = b.R(0f, 6.283f);
                Vector3 side = new Vector3(Mathf.Cos(face), 0f, Mathf.Sin(face));
                Vector3 lean = new Vector3(p.x, 0f, p.z).normalized * b.R(0.05f, 0.18f) + new Vector3(b.R(-0.05f, 0.05f), 0, b.R(-0.05f, 0.05f));
                float h = b.R(hMin, hMax), w = b.R(0.035f, 0.06f);
                Vector3 b0 = p - side * w, b1 = p + side * w;
                Vector3 m0 = p - side * w * 0.65f + Vector3.up * h * 0.5f + lean * 0.4f;
                Vector3 m1 = p + side * w * 0.65f + Vector3.up * h * 0.5f + lean * 0.4f;
                Vector3 tip = p + Vector3.up * h + lean;
                b.DoubleQuad(b0, b1, m1, m0, UV(fam, b.RI(2, 4)));
                b.DoubleTri(m0, m1, tip, UV(fam, b.RI(5, 7)));
            }
            return b.ToMesh(name);
        }

        public static Mesh FlowerPatch(string name, int colorIndex, int seed)
        {
            var b = new MeshBuilder(seed);
            int flowers = b.RI(3, 6);
            for (int f = 0; f < flowers; f++)
            {
                float a = b.R(0f, 6.283f), r = b.R(0f, 0.35f);
                Vector3 p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                float h = b.R(0.22f, 0.42f);
                Vector3 top = p + new Vector3(b.R(-0.04f, 0.04f), h, b.R(-0.04f, 0.04f));
                b.Tube(new[] { p + Vector3.down * 0.02f, (p + top) * 0.5f + new Vector3(0.02f, 0, 0), top }, new[] { 0.018f, 0.015f, 0.012f }, 3,
                    (i, s) => UV(Pal.GrassDeep, 3), false, false);
                // leaves at base
                for (int l = 0; l < 2; l++)
                {
                    float la = b.R(0f, 6.283f);
                    Vector3 d = new Vector3(Mathf.Cos(la), 0.35f, Mathf.Sin(la));
                    Vector3 sd = Vector3.Cross(d, Vector3.up).normalized * 0.04f;
                    Vector3 lb = p + Vector3.up * 0.03f;
                    b.DoubleQuad(lb, lb + d * 0.08f + sd, lb + d * 0.17f, lb + d * 0.08f - sd, UV(Pal.Leaf, b.RI(3, 5)));
                }
                // petals
                int petals = 5;
                float rot = b.R(0f, 6.283f);
                float pr = b.R(0.07f, 0.1f);
                Vector2 petalUV = UV(Pal.Flower, colorIndex);
                for (int k = 0; k < petals; k++)
                {
                    float pa = rot + k * Mathf.PI * 2f / petals;
                    Vector3 d = new Vector3(Mathf.Cos(pa), 0.3f, Mathf.Sin(pa));
                    Vector3 sd = Vector3.Cross(d, Vector3.up).normalized * pr * 0.45f;
                    b.DoubleQuad(top, top + d * pr * 0.55f + sd, top + d * pr, top + d * pr * 0.55f - sd, petalUV);
                }
                b.Blob(top + Vector3.up * 0.01f, new Vector3(0.03f, 0.025f, 0.03f), 6, MeshBuilder.Flat(Pal.Flower, colorIndex == 3 ? 4 : 7), 0.05f);
            }
            return b.ToMesh(name);
        }

        public static Mesh Bush(string name, int variant, int seed, Pal leaf, Pal leaf2)
        {
            var b = new MeshBuilder(seed);
            int blobs = variant == 0 ? 5 : 4;
            float spread = variant == 0 ? 0.55f : 0.4f;
            for (int k = 0; k < blobs; k++)
            {
                float a = k * Mathf.PI * 2f / blobs + b.R(-0.3f, 0.3f);
                float r = k == 0 ? 0f : spread * b.R(0.7f, 1f);
                float s = k == 0 ? 0.6f : b.R(0.38f, 0.5f);
                Vector3 c = new Vector3(Mathf.Cos(a) * r, s * 0.7f, Mathf.Sin(a) * r);
                Pal fam = k % 2 == 0 ? leaf : leaf2;
                b.Blob(c, new Vector3(s, s * 0.85f, s), 13, (n, cc) => UV(n.y < -0.3f ? Pal.GrassDeep : fam, 3 + Mathf.RoundToInt(n.y * 2f) + b.RI(-1, 2)), 0.18f);
            }
            if (variant == 0)
                b.LeafLayer(new Vector3(0, 1.05f, 0), 0.55f, 0.25f, 7, 0.2f, b.R(0f, 6.28f), leaf2, 5, 2);
            return b.ToMesh(name);
        }

        public static Mesh Fern(string name, int seed, Pal fam)
        {
            var b = new MeshBuilder(seed);
            int fronds = 7;
            float rot = b.R(0f, 6.283f);
            for (int f = 0; f < fronds; f++)
            {
                float a = rot + f * Mathf.PI * 2f / fronds + b.R(-0.2f, 0.2f);
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 side = Vector3.Cross(dir, Vector3.up).normalized;
                float len = b.R(0.6f, 0.85f);
                int segs = 5;
                Vector3 prevC = Vector3.zero;
                float prevW = 0.02f;
                for (int s = 1; s <= segs; s++)
                {
                    float t = s / (float)segs;
                    Vector3 c = dir * len * t + Vector3.up * (Mathf.Sin(t * Mathf.PI * 0.85f) * 0.45f * len);
                    float w = Mathf.Lerp(0.12f, 0.02f, t);
                    Vector2 uv = UV(fam, 3 + (s % 2) + (t > 0.6f ? 1 : 0));
                    b.DoubleQuad(prevC - side * prevW, prevC + side * prevW, c + side * w, c - side * w, uv);
                    // serrations
                    b.DoubleTri(c + side * w, (prevC + c) * 0.5f + side * (w + 0.06f), prevC + side * prevW, UV(fam, 4 + b.RI(0, 2)));
                    b.DoubleTri(c - side * w, (prevC + c) * 0.5f - side * (w + 0.06f), prevC - side * prevW, UV(fam, 4 + b.RI(0, 2)));
                    prevC = c; prevW = w;
                }
            }
            return b.ToMesh(name);
        }

        // =====================================================================================
        // PROPS
        // =====================================================================================
        public static Mesh Crate(string name, int seed)
        {
            var b = new MeshBuilder(seed);
            b.BevelBox(Vector3.zero, Vector3.one * 0.9f, 0.03f, b.Faceted(Pal.Wood, 4, 1, 0.8f));
            float e = 0.43f, t = 0.15f;
            for (int axis = 0; axis < 3; axis++)
                for (int s1 = -1; s1 <= 1; s1 += 2)
                    for (int s2 = -1; s2 <= 1; s2 += 2)
                    {
                        Vector3 pos, size;
                        if (axis == 0) { pos = new Vector3(0, s1 * e, s2 * e); size = new Vector3(1.0f, t, t); }
                        else if (axis == 1) { pos = new Vector3(s1 * e, 0, s2 * e); size = new Vector3(t, 1.0f, t); }
                        else { pos = new Vector3(s1 * e, s2 * e, 0); size = new Vector3(t, t, 1.0f); }
                        b.BevelBox(pos, size, 0.025f, b.Faceted(Pal.WoodDark, 4, 1, 0.8f), 0.004f);
                    }
            Vector3[] normals = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            for (int k = 0; k < normals.Length; k++)
            {
                b.Push(normals[k] * 0.455f, Quaternion.LookRotation(normals[k]) * Quaternion.Euler(0, 0, k % 2 == 0 ? 45f : -45f));
                b.BevelBox(Vector3.zero, new Vector3(0.95f, 0.12f, 0.05f), 0.02f, b.Faceted(Pal.WoodDark, 3, 1, 0.5f));
                b.Pop();
            }
            foreach (float k in new[] { -0.15f, 0.15f })
                b.Box(new Vector3(0, 0.452f, k), new Vector3(0.7f, 0.006f, 0.025f), MeshBuilder.Flat(Pal.WoodDark, 2));
            return b.ToMesh(name);
        }

        public static Mesh Barrel(string name, int seed)
        {
            var b = new MeshBuilder(seed);
            float[] ys = { 0f, 0.15f, 0.33f, 0.52f, 0.71f, 0.89f, 1.04f };
            float[] rs = { 0.36f, 0.415f, 0.45f, 0.46f, 0.45f, 0.415f, 0.36f };
            var path = new List<Vector3>();
            foreach (float y in ys) path.Add(Vector3.up * y);
            int seg = 12;
            b.Tube(path, rs, seg, (i, s) => s < 0 ? UV(Pal.Wood, 3) : UV(Pal.Wood, (s % 2 == 0 ? 3 : 5) + (i == 3 ? 1 : 0)), true, true);
            foreach (float y in new[] { 0.17f, 0.87f })
            {
                float r = Mathf.Lerp(0.415f, 0.45f, 0.3f) + 0.018f;
                b.Tube(new[] { Vector3.up * (y - 0.04f), Vector3.up * (y + 0.04f) }, new[] { r, r }, seg, (i, s) => UV(Pal.Metal, 2 + (s % 2)), false, false);
            }
            // lid planks
            b.Box(new Vector3(0, 1.045f, 0), new Vector3(0.5f, 0.01f, 0.03f), MeshBuilder.Flat(Pal.WoodDark, 2));
            return b.ToMesh(name);
        }

        public static Mesh FenceSegment(string name, int seed)
        {
            var b = new MeshBuilder(seed);
            foreach (float x in new[] { -0.95f, 0.95f }) FencePostInto(b, new Vector3(x, 0, 0));
            b.Push(new Vector3(0, 0.42f, 0), Quaternion.Euler(0, b.R(-1.5f, 1.5f), b.R(-2f, 2f)));
            b.BevelBox(Vector3.zero, new Vector3(2.0f, 0.1f, 0.07f), 0.02f, b.Faceted(Pal.Wood, 4, 1, 1f), 0.005f);
            b.Pop();
            b.Push(new Vector3(0, 0.78f, 0), Quaternion.Euler(0, b.R(-1.5f, 1.5f), b.R(-2f, 2f)));
            b.BevelBox(Vector3.zero, new Vector3(2.0f, 0.1f, 0.07f), 0.02f, b.Faceted(Pal.Wood, 5, 1, 1f), 0.005f);
            b.Pop();
            return b.ToMesh(name);
        }

        public static Mesh FencePost(string name, int seed)
        {
            var b = new MeshBuilder(seed);
            FencePostInto(b, Vector3.zero);
            return b.ToMesh(name);
        }

        static void FencePostInto(MeshBuilder b, Vector3 p)
        {
            b.Push(p, Quaternion.Euler(b.R(-2f, 2f), b.R(0f, 20f), b.R(-2f, 2f)));
            var pts = new List<Vector3>();
            float w = 0.08f;
            foreach (float y in new[] { -0.1f, 0.95f })
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        pts.Add(new Vector3(sx * w, y, sz * w));
            pts.Add(new Vector3(0, 1.1f, 0));
            b.Hull(pts, b.Faceted(Pal.WoodDark, 4, 1, 1f));
            b.Pop();
        }

        public static Mesh GatePosts(string name, int seed)
        {
            var b = new MeshBuilder(seed);
            foreach (float x in new[] { -1.45f, 1.45f })
            {
                b.BevelBox(new Vector3(x, 0.9f, 0), new Vector3(0.48f, 1.8f, 0.48f), 0.05f, b.Faceted(Pal.Stone, 4), 0.01f);
                b.BevelBox(new Vector3(x, 1.88f, 0), new Vector3(0.6f, 0.18f, 0.6f), 0.04f, b.Faceted(Pal.StoneGray, 4), 0.01f);
                b.Blob(new Vector3(x, 2.05f, 0), new Vector3(0.14f, 0.14f, 0.14f), 8, MeshBuilder.Flat(Pal.Gold, 5));
            }
            return b.ToMesh(name);
        }

        /// <summary>One gate door, hinge at local x = 0, extending to +x (1.2 m wide).</summary>
        public static Mesh GateDoor(string name, int seed)
        {
            var b = new MeshBuilder(seed);
            int planks = 5;
            float pw = 1.2f / planks;
            for (int k = 0; k < planks; k++)
            {
                float x = pw * (k + 0.5f);
                float h = 1.45f + Mathf.Sin((k + 0.5f) / planks * Mathf.PI) * 0.12f + b.R(-0.03f, 0.03f);
                b.BevelBox(new Vector3(x, h * 0.5f + 0.05f, 0), new Vector3(pw - 0.02f, h, 0.09f), 0.02f, b.Faceted(Pal.Wood, k % 2 == 0 ? 4 : 5, 1, 0.5f), 0.004f);
            }
            foreach (float y in new[] { 0.4f, 1.15f })
                b.BevelBox(new Vector3(0.6f, y, -0.07f), new Vector3(1.18f, 0.13f, 0.06f), 0.02f, b.Faceted(Pal.WoodDark, 4, 1, 0.5f));
            b.Push(new Vector3(0.6f, 0.78f, -0.07f), Quaternion.Euler(0, 0, -50f));
            b.BevelBox(Vector3.zero, new Vector3(1.0f, 0.11f, 0.05f), 0.02f, b.Faceted(Pal.WoodDark, 3, 1, 0.5f));
            b.Pop();
            b.Torus(new Vector3(1.0f, 0.85f, -0.13f), Quaternion.Euler(90, 0, 0), 0.09f, 0.022f, 10, 4, UV(Pal.Metal, 3));
            b.Blob(new Vector3(1.0f, 0.95f, -0.11f), new Vector3(0.04f, 0.04f, 0.03f), 6, MeshBuilder.Flat(Pal.Metal, 2));
            return b.ToMesh(name);
        }

        public static Mesh FloorTile(string name, int variant, int seed)
        {
            var b = new MeshBuilder(seed);
            Pal fam = variant == 1 ? Pal.StoneGray : variant == 2 ? Pal.Sand : variant == 4 ? Pal.StoneWarm : Pal.Stone;
            b.BevelBox(new Vector3(0, -0.04f, 0), new Vector3(0.96f, 0.14f, 0.96f), 0.05f, b.Faceted(fam, 4, 1, 1f), 0.012f);
            if (variant == 3)
            {
                // carved spiral rune
                var path = new List<Vector3>();
                var radii = new List<float>();
                for (int i = 0; i <= 22; i++)
                {
                    float th = i / 22f * Mathf.PI * 3.6f;
                    float r = 0.04f + 0.03f * th;
                    path.Add(new Vector3(Mathf.Cos(th) * r, 0.032f, Mathf.Sin(th) * r));
                    radii.Add(0.022f);
                }
                b.Tube(path, radii, 4, (i, s) => UV(Pal.StoneGray, 2), true, true);
            }
            return b.ToMesh(name);
        }

        public static Mesh PlateBase(string name, int seed)
        {
            var b = new MeshBuilder(seed);
            var col = b.Faceted(Pal.StoneGray, 3);
            b.BevelBox(new Vector3(0, 0.0f, 0.75f), new Vector3(1.7f, 0.14f, 0.2f), 0.04f, col);
            b.BevelBox(new Vector3(0, 0.0f, -0.75f), new Vector3(1.7f, 0.14f, 0.2f), 0.04f, col);
            b.BevelBox(new Vector3(0.75f, 0.0f, 0), new Vector3(0.2f, 0.14f, 1.3f), 0.04f, col);
            b.BevelBox(new Vector3(-0.75f, 0.0f, 0), new Vector3(0.2f, 0.14f, 1.3f), 0.04f, col);
            b.Box(new Vector3(0, -0.04f, 0), new Vector3(1.3f, 0.04f, 1.3f), MeshBuilder.Flat(Pal.RockDark, 1));
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                b.Blob(new Vector3(Mathf.Cos(a) * 1.06f, 0.08f, Mathf.Sin(a) * 1.06f), new Vector3(0.07f, 0.05f, 0.07f), 6, MeshBuilder.Flat(Pal.Gold, 4));
            }
            return b.ToMesh(name);
        }

        public static Mesh PlateTop(string name, int seed, int gemShade)
        {
            var b = new MeshBuilder(seed);
            b.BevelBox(new Vector3(0, 0.02f, 0), new Vector3(1.24f, 0.12f, 1.24f), 0.04f, b.Faceted(Pal.Stone, 4, 1, 1f), 0.005f);
            b.Torus(new Vector3(0, 0.085f, 0), Quaternion.identity, 0.38f, 0.035f, 16, 4, UV(Pal.Gold, 5));
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI * 0.5f;
                b.Box(new Vector3(Mathf.Cos(a) * 0.5f, 0.085f, Mathf.Sin(a) * 0.5f), new Vector3(0.08f, 0.02f, 0.08f), MeshBuilder.Flat(Pal.Gold, 4));
            }
            b.Blob(new Vector3(0, 0.1f, 0), new Vector3(0.13f, 0.06f, 0.13f), 8, MeshBuilder.Flat(Pal.Magic, gemShade));
            return b.ToMesh(name);
        }

        public static Mesh SwitchBase(string name, int seed)
        {
            var b = new MeshBuilder(seed);
            b.Lathe(Vector3.zero, new[] { new Vector2(0.85f, -0.1f), new Vector2(0.82f, 0.08f), new Vector2(0.7f, 0.12f) }, 8,
                (i, s) => s < 0 ? UV(Pal.StoneGray, 5) : UV(Pal.StoneGray, 3 + (s % 2)), false, true, 0.2f);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI * 0.25f + 0.2f;
                b.Box(new Vector3(Mathf.Cos(a) * 0.74f, 0.13f, Mathf.Sin(a) * 0.74f), new Vector3(0.06f, 0.02f, 0.06f), MeshBuilder.Flat(Pal.Gold, 4));
            }
            return b.ToMesh(name);
        }

        public static Mesh SwitchCap(string name, int seed)
        {
            var b = new MeshBuilder(seed);
            b.Lathe(Vector3.zero, new[] { new Vector2(0.5f, 0.05f), new Vector2(0.48f, 0.15f), new Vector2(0.32f, 0.22f) }, 8,
                (i, s) => UV(Pal.Magic, 0), false, true, 0.2f);
            return b.ToMesh(name);
        }

        public static Mesh Archway(string name, int seed, Pal stone, Pal accent)
        {
            var b = new MeshBuilder(seed);
            System.Func<Vector3, Vector3, Vector2> col = (n, c) => n.y > 0.7f && b.Chance(0.45f) ? UV(Pal.Moss, b.RI(3, 6)) : UV(stone, 3 + Mathf.RoundToInt(n.y * 1.5f) + b.RI(-1, 2));
            foreach (float x in new[] { -1.6f, 1.6f })
            {
                for (int k = 0; k < 3; k++)
                {
                    b.Push(new Vector3(x + b.R(-0.04f, 0.04f), 0.38f + k * 0.75f, b.R(-0.04f, 0.04f)), Quaternion.Euler(0, b.R(-6f, 6f), 0));
                    b.BevelBox(Vector3.zero, new Vector3(0.72f, 0.72f, 0.72f), 0.07f, col, 0.02f);
                    b.Pop();
                }
            }
            ArcBlocks(b, new Vector3(0, 2.25f, 0), 1.25f, 1.9f, 0.36f, 0f, 180f, 7, 2.5f, col, accent);
            return b.ToMesh(name);
        }

        static void ArcBlocks(MeshBuilder b, Vector3 c, float rIn, float rOut, float halfDepth, float a0, float a1, int count, float gapDeg,
            System.Func<Vector3, Vector3, Vector2> col, Pal accent)
        {
            float step = (a1 - a0) / count;
            for (int k = 0; k < count; k++)
            {
                float s0 = (a0 + k * step + gapDeg * 0.5f) * Mathf.Deg2Rad;
                float s1 = (a0 + (k + 1) * step - gapDeg * 0.5f) * Mathf.Deg2Rad;
                bool key = count % 2 == 1 && k == count / 2;
                float ro = key ? rOut + 0.12f : rOut + b.R(-0.05f, 0.05f);
                var pts = new List<Vector3>();
                foreach (float a in new[] { s0, s1 })
                    foreach (float r in new[] { rIn, ro })
                        foreach (float z in new[] { -halfDepth, halfDepth })
                            pts.Add(c + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z + b.R(-0.02f, 0.02f)));
                b.Hull(pts, key ? b.Faceted(accent, 4) : col);
            }
        }

        public static Mesh PortalFrame(string name, int seed, Pal stone, Pal gemFamily, int gemShade)
        {
            var b = new MeshBuilder(seed);
            System.Func<Vector3, Vector3, Vector2> col = (n, c) => n.y > 0.75f && b.Chance(0.35f) ? UV(Pal.Moss, b.RI(3, 6)) : UV(stone, 3 + Mathf.RoundToInt(n.y * 1.5f) + b.RI(-1, 2));
            b.BevelBox(new Vector3(0, 0.06f, 0), new Vector3(3.6f, 0.16f, 1.4f), 0.05f, b.Faceted(Pal.StoneGray, 3), 0.01f);
            foreach (float x in new[] { -1.5f, 1.5f })
                b.BevelBox(new Vector3(x, 0.45f, 0), new Vector3(0.7f, 0.7f, 0.8f), 0.07f, col, 0.02f);
            ArcBlocks(b, new Vector3(0, 1.95f, 0), 1.3f, 1.85f, 0.32f, -35f, 215f, 11, 2.5f, col, stone);
            b.Hull(new List<Vector3>
            {
                new Vector3(0, 3.65f, -0.36f), new Vector3(0, 3.65f, 0.36f), new Vector3(-0.22f, 3.95f, 0), new Vector3(0.22f, 3.95f, 0),
                new Vector3(0, 4.25f, 0), new Vector3(0, 3.55f, 0)
            }, MeshBuilder.Flat(gemFamily, gemShade));
            return b.ToMesh(name);
        }

        /// <summary>Swirling portal disc in the local XZ plane with real 0..1 UVs (two-sided).</summary>
        public static Mesh Disc(string name, float radius, int seg)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            v.Add(Vector3.zero); uv.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                v.Add(new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
                uv.Add(new Vector2(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = 1 + i, c = 1 + (i + 1) % seg;
                t.Add(0); t.Add(c); t.Add(a);
                t.Add(0); t.Add(a); t.Add(c);
            }
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Vertical energy field (barrier) with real UVs, two-sided, slightly wavy.</summary>
        public static Mesh EnergyField(string name, float width, float height, int seed)
        {
            var rng = new System.Random(seed);
            int nx = 8, ny = 5;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            for (int y = 0; y <= ny; y++)
                for (int x = 0; x <= nx; x++)
                {
                    float u = x / (float)nx, vv = y / (float)ny;
                    float wave = Mathf.Sin(u * Mathf.PI * 3f + vv * 2f) * 0.06f + (float)(rng.NextDouble() - 0.5) * 0.03f;
                    v.Add(new Vector3((u - 0.5f) * width, vv * height, wave));
                    uv.Add(new Vector2(u, vv));
                }
            for (int y = 0; y < ny; y++)
                for (int x = 0; x < nx; x++)
                {
                    int i0 = y * (nx + 1) + x, i1 = i0 + 1, i2 = i0 + nx + 1, i3 = i2 + 1;
                    t.Add(i0); t.Add(i2); t.Add(i1); t.Add(i1); t.Add(i2); t.Add(i3);
                    t.Add(i0); t.Add(i1); t.Add(i2); t.Add(i1); t.Add(i3); t.Add(i2);
                }
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        public static Mesh CrystalCluster(string name, int seed, int count, float scale)
        {
            var b = new MeshBuilder(seed);
            for (int k = 0; k < count; k++)
            {
                float a = b.R(0f, 6.283f);
                float tilt = k == 0 ? b.R(0f, 8f) : b.R(15f, 40f);
                float h = (k == 0 ? b.R(1.1f, 1.4f) : b.R(0.5f, 1.0f)) * scale;
                float r = (k == 0 ? 0.24f : b.R(0.12f, 0.19f)) * scale;
                Vector3 basePos = k == 0 ? Vector3.zero : new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * b.R(0.15f, 0.35f) * scale;
                b.Push(basePos + Vector3.down * 0.1f, Quaternion.AngleAxis(tilt, new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a))));
                b.Tube(new[] { Vector3.zero, Vector3.up * h, Vector3.up * (h + r * 1.6f) }, new[] { r * 0.85f, r, 0f }, 6,
                    (i, s) => UV(Pal.Magic, 7), true, false, b.R(0f, 1f));
                b.Pop();
            }
            return b.ToMesh(name);
        }

        public static Mesh CrystalBase(string name, int seed, Pal rock)
        {
            var b = new MeshBuilder(seed);
            b.Blob(new Vector3(0, 0.05f, 0), new Vector3(0.6f, 0.25f, 0.55f), 11, b.Faceted(rock, 3));
            b.Blob(new Vector3(0.45f, 0.02f, -0.3f), new Vector3(0.3f, 0.15f, 0.25f), 8, b.Faceted(rock, 3));
            return b.ToMesh(name);
        }

        public static Mesh Bipyramid(string name, float radius, float height)
        {
            var b = new MeshBuilder(7);
            b.Tube(new[] { Vector3.zero, Vector3.up * height * 0.3f, Vector3.up * height * 0.7f, Vector3.up * height },
                new[] { 0f, radius, radius * 0.92f, 0f }, 6, (i, s) => UV(Pal.Magic, 7), false, false);
            return b.ToMesh(name);
        }

        public static Mesh Orb(string name, float radius)
        {
            var b = new MeshBuilder(3);
            b.IcoSphere(Vector3.zero, radius, 1, MeshBuilder.Flat(Pal.Magic, 7));
            return b.ToMesh(name);
        }

        /// <summary>Rope bridge along +z from z = 0 to z = length, deck top at y = 0.</summary>
        public static Mesh RopeBridge(string name, float length, int seed)
        {
            var b = new MeshBuilder(seed);
            int count = Mathf.Max(4, Mathf.RoundToInt(length / 0.34f));
            float sag = Mathf.Min(0.08f, length * 0.012f);
            for (int i = 0; i < count; i++)
            {
                float z = (i + 0.5f) * length / count;
                float y = -sag * Mathf.Sin(Mathf.PI * z / length);
                b.Push(new Vector3(b.R(-0.04f, 0.04f), y - 0.05f, z), Quaternion.Euler(b.R(-1f, 1f), b.R(-3f, 3f), b.R(-2f, 2f)));
                b.BevelBox(Vector3.zero, new Vector3(1.75f + b.R(-0.1f, 0.08f), 0.08f, length / count - 0.05f), 0.02f,
                    b.Faceted(Pal.Wood, b.RI(3, 6), 0, 0.8f), 0.006f);
                b.Pop();
            }
            // under-ropes and hand ropes
            foreach (float x in new[] { -0.82f, 0.82f })
            {
                var under = new List<Vector3>();
                var hand = new List<Vector3>();
                var rr = new List<float>();
                var rh = new List<float>();
                int n = 14;
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n;
                    float z = t * length;
                    under.Add(new Vector3(x, -0.1f - sag * Mathf.Sin(Mathf.PI * t), z));
                    hand.Add(new Vector3(x * 1.08f, 1.02f - 0.22f * Mathf.Sin(Mathf.PI * t), z));
                    rr.Add(0.035f); rh.Add(0.04f);
                }
                b.Tube(under, rr, 4, (i, s) => UV(Pal.Rope, 3 + (s % 2)), false, false);
                b.Tube(hand, rh, 5, (i, s) => UV(Pal.Rope, 4 + (s % 2)), false, false);
                int hangers = Mathf.Max(2, Mathf.RoundToInt(length / 0.7f));
                for (int k = 1; k < hangers; k++)
                {
                    float t = k / (float)hangers;
                    Vector3 top = new Vector3(x * 1.08f, 1.02f - 0.22f * Mathf.Sin(Mathf.PI * t), t * length);
                    Vector3 bot = new Vector3(x, -0.08f - sag * Mathf.Sin(Mathf.PI * t), t * length);
                    b.Tube(new[] { bot, top }, new[] { 0.018f, 0.018f }, 3, (i, s) => UV(Pal.Rope, 3), false, false);
                }
                foreach (float z in new[] { -0.05f, length + 0.05f })
                {
                    b.BevelBox(new Vector3(x * 1.12f, 0.55f, z), new Vector3(0.2f, 1.3f, 0.2f), 0.03f, b.Faceted(Pal.WoodDark, 4), 0.01f);
                    b.Torus(new Vector3(x * 1.12f, 1.0f, z), Quaternion.identity, 0.13f, 0.04f, 8, 4, UV(Pal.Rope, 4));
                    b.Hull(new List<Vector3>
                    {
                        new Vector3(x * 1.12f - 0.1f, 1.2f, z - 0.1f), new Vector3(x * 1.12f + 0.1f, 1.2f, z - 0.1f),
                        new Vector3(x * 1.12f - 0.1f, 1.2f, z + 0.1f), new Vector3(x * 1.12f + 0.1f, 1.2f, z + 0.1f),
                        new Vector3(x * 1.12f, 1.33f, z)
                    }, b.Faceted(Pal.WoodDark, 4));
                }
            }
            return b.ToMesh(name);
        }

        /// <summary>Stone bridge / mechanical platform along +z, deck top at y = 0, width 2.4.</summary>
        public static Mesh StoneBridge(string name, float length, int seed, Pal stone, Pal trim)
        {
            var b = new MeshBuilder(seed);
            int rows = Mathf.Max(2, Mathf.RoundToInt(length / 0.8f));
            float rl = length / rows;
            for (int r = 0; r < rows; r++)
            {
                float z = (r + 0.5f) * rl;
                int cols = 3;
                for (int c = 0; c < cols; c++)
                {
                    float x = (c - 1) * 0.68f + (r % 2 == 0 ? 0.1f : -0.1f);
                    b.BevelBox(new Vector3(x, -0.12f + b.R(-0.01f, 0.01f), z), new Vector3(0.66f, 0.24f, rl - 0.04f), 0.04f, b.Faceted(stone, 4, 1, 1f), 0.01f);
                }
            }
            // supporting slab underneath (darker, chunky)
            b.BevelBox(new Vector3(0, -0.55f, length * 0.5f), new Vector3(2.3f, 0.62f, length), 0.08f, b.Faceted(Pal.StoneGray, 2), 0.02f);
            foreach (float x in new[] { -1.12f, 1.12f })
            {
                b.BevelBox(new Vector3(x, 0.12f, length * 0.5f), new Vector3(0.2f, 0.3f, length), 0.04f, b.Faceted(trim, 4), 0.01f);
            }
            // underside rubble
            int lumps = Mathf.Max(2, Mathf.RoundToInt(length / 1.5f));
            for (int k = 0; k < lumps; k++)
            {
                float z = (k + 0.5f) * length / lumps;
                b.Blob(new Vector3(b.R(-0.4f, 0.4f), -1.0f, z), new Vector3(0.6f, 0.4f, 0.5f), 9, b.Faceted(Pal.RockDark, 3));
            }
            return b.ToMesh(name);
        }

        public static Mesh Pillar(string name, bool broken, int seed, Pal stone)
        {
            var b = new MeshBuilder(seed);
            System.Func<Vector3, Vector3, Vector2> col = (n, c) => n.y > 0.7f && b.Chance(0.35f) ? UV(Pal.Moss, b.RI(3, 6)) : UV(stone, 3 + Mathf.RoundToInt(n.y * 1.5f) + b.RI(-1, 2));
            b.BevelBox(new Vector3(0, 0.15f, 0), new Vector3(1.15f, 0.3f, 1.15f), 0.06f, col, 0.01f);
            int drums = broken ? 2 : 3;
            float y = 0.3f;
            for (int d = 0; d < drums; d++)
            {
                float h = 0.85f;
                float r = 0.42f + b.R(-0.02f, 0.02f);
                bool last = broken && d == drums - 1;
                if (!last)
                {
                    b.Lathe(new Vector3(b.R(-0.02f, 0.02f), y, b.R(-0.02f, 0.02f)), new[] { new Vector2(r, 0f), new Vector2(r * 0.97f, h) }, 8,
                        (i, s) => s < 0 ? UV(stone, 5) : UV(stone, 3 + (s % 2) + b.RI(0, 2)), true, true, b.R(0f, 0.6f));
                }
                else
                {
                    var pts = new List<Vector3>();
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI / 4f + 0.2f;
                        pts.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
                        pts.Add(new Vector3(Mathf.Cos(a) * r * 0.97f, y + h * b.R(0.25f, 0.85f), Mathf.Sin(a) * r * 0.97f));
                    }
                    b.Hull(pts, col);
                }
                y += h + 0.02f;
            }
            if (!broken)
            {
                b.BevelBox(new Vector3(0, y + 0.12f, 0), new Vector3(1.05f, 0.25f, 1.05f), 0.06f, col, 0.01f);
                b.BevelBox(new Vector3(0, y + 0.3f, 0), new Vector3(0.85f, 0.12f, 0.85f), 0.04f, b.Faceted(Pal.Gold, 4), 0.005f);
            }
            else
            {
                b.Blob(new Vector3(0.75f, 0.12f, 0.4f), new Vector3(0.3f, 0.2f, 0.28f), 8, col);
                b.Blob(new Vector3(-0.6f, 0.1f, 0.65f), new Vector3(0.22f, 0.15f, 0.2f), 7, col);
            }
            return b.ToMesh(name);
        }

        public static Mesh TreasureChest(string name, int seed)
        {
            var b = new MeshBuilder(seed);
            b.BevelBox(new Vector3(0, 0.3f, 0), new Vector3(1.0f, 0.6f, 0.66f), 0.03f, b.Faceted(Pal.Wood, 4, 1, 0.8f), 0.004f);
            var lid = new List<Vector3>();
            var band = new List<Vector3>();
            for (int k = 0; k <= 8; k++)
            {
                float a = k * Mathf.PI / 8f;
                Vector3 p = new Vector3(0, 0.6f + Mathf.Sin(a) * 0.3f, Mathf.Cos(a) * 0.33f);
                lid.Add(p + Vector3.right * 0.5f); lid.Add(p + Vector3.left * 0.5f);
            }
            b.Hull(lid, b.Faceted(Pal.WoodDark, 4, 1, 1f));
            foreach (float x in new[] { -0.33f, 0.33f })
            {
                b.Box(new Vector3(x, 0.3f, 0), new Vector3(0.09f, 0.62f, 0.68f), b.Faceted(Pal.Gold, 4));
                var bp = new List<Vector3>();
                for (int k = 0; k <= 8; k++)
                {
                    float a = k * Mathf.PI / 8f;
                    Vector3 p = new Vector3(x, 0.6f + Mathf.Sin(a) * 0.32f, Mathf.Cos(a) * 0.345f);
                    bp.Add(p + Vector3.right * 0.045f); bp.Add(p + Vector3.left * 0.045f);
                }
                b.Hull(bp, b.Faceted(Pal.Gold, 4));
            }
            b.BevelBox(new Vector3(0, 0.58f, -0.35f), new Vector3(0.18f, 0.22f, 0.06f), 0.02f, MeshBuilder.Flat(Pal.Gold, 5));
            b.Box(new Vector3(0, 0.55f, -0.385f), new Vector3(0.05f, 0.07f, 0.02f), MeshBuilder.Flat(Pal.Metal, 1));
            return b.ToMesh(name);
        }

        public static Mesh ShrinePlatform(string name, int seed)
        {
            var b = new MeshBuilder(seed);
            b.Lathe(Vector3.zero, new[] { new Vector2(2.1f, -0.15f), new Vector2(2.05f, 0.25f), new Vector2(1.95f, 0.3f) }, 10,
                (i, s) => s < 0 ? UV(Pal.StoneGray, 5) : UV(Pal.StoneGray, 3 + (s % 2)), false, true, 0.1f);
            b.Lathe(new Vector3(0, 0.3f, 0), new[] { new Vector2(1.45f, 0f), new Vector2(1.4f, 0.28f) }, 10,
                (i, s) => s < 0 ? UV(Pal.Stone, 5) : UV(Pal.Stone, 3 + (s % 2)), false, true, 0.25f);
            b.Lathe(new Vector3(0, 0.58f, 0), new[] { new Vector2(0.5f, 0f), new Vector2(0.38f, 0.2f), new Vector2(0.3f, 0.95f), new Vector2(0.45f, 1.15f), new Vector2(0.4f, 1.25f) }, 8,
                (i, s) => s < 0 ? UV(Pal.Stone, 6) : UV(Pal.Stone, 4 + (s % 2)), false, true);
            // armillary rings
            b.Torus(new Vector3(0, 2.25f, 0), Quaternion.Euler(70, 20, 0), 0.75f, 0.045f, 18, 4, UV(Pal.Gold, 4));
            b.Torus(new Vector3(0, 2.25f, 0), Quaternion.Euler(20, 0, 60), 0.62f, 0.04f, 18, 4, UV(Pal.Gold, 5));
            b.Tube(new[] { new Vector3(0, 1.8f, 0), new Vector3(0, 1.55f, 0) }, new[] { 0.05f, 0.08f }, 5, (i, s) => UV(Pal.Gold, 3), true, true);
            // two curved stone fins at the back (as in the reference composition)
            System.Func<Vector3, Vector3, Vector2> col = (n, c) => UV(Pal.Stone, 3 + Mathf.RoundToInt(n.y * 1.5f) + b.RI(-1, 2));
            b.Push(new Vector3(0, 0.3f, 1.1f));
            ArcBlocks(b, new Vector3(0, 0f, 0), 1.6f, 2.0f, 0.22f, 15f, 75f, 3, 2.5f, col, Pal.Stone);
            ArcBlocks(b, new Vector3(0, 0f, 0), 1.6f, 2.0f, 0.22f, 105f, 165f, 3, 2.5f, col, Pal.Stone);
            b.Pop();
            return b.ToMesh(name);
        }

        public static Mesh RuinWall(string name, int seed, Pal stone)
        {
            var b = new MeshBuilder(seed);
            System.Func<Vector3, Vector3, Vector2> col = (n, c) => n.y > 0.7f && b.Chance(0.5f) ? UV(Pal.Moss, b.RI(3, 6)) : UV(stone, 3 + Mathf.RoundToInt(n.y * 1.5f) + b.RI(-1, 2));
            float y = 0f;
            for (int row = 0; row < 3; row++)
            {
                float h = b.R(0.45f, 0.55f);
                float x = -1f + (row % 2 == 0 ? 0f : b.R(0.1f, 0.3f));
                while (x < 0.98f)
                {
                    float len = Mathf.Min(b.R(0.5f, 0.85f), 1f - x);
                    if (len < 0.18f) break;
                    bool missing = row == 2 && b.Chance(0.35f);
                    if (!missing)
                        b.BevelBox(new Vector3(x + len * 0.5f, y + h * 0.5f, b.R(-0.03f, 0.03f)), new Vector3(len - 0.03f, h - 0.02f, 0.55f), 0.05f, col, 0.015f);
                    x += len;
                }
                y += h;
            }
            return b.ToMesh(name);
        }

        public static Mesh RuneSeal(string name, int seed)
        {
            var b = new MeshBuilder(seed);
            b.BevelBox(new Vector3(0, 1.3f, 0), new Vector3(2.3f, 2.6f, 0.5f), 0.1f, b.Faceted(Pal.RuneStone, 3, 1, 1f), 0.02f);
            b.BevelBox(new Vector3(0, 2.65f, 0), new Vector3(2.5f, 0.2f, 0.62f), 0.05f, b.Faceted(Pal.StoneGray, 4), 0.01f);
            foreach (float z in new[] { -0.26f, 0.26f })
            {
                Vector2 glow = UV(Pal.Magic, 3);
                b.Box(new Vector3(0, 1.3f, z), new Vector3(0.1f, 1.5f, 0.03f), (n, c) => glow);
                b.Box(new Vector3(0, 1.65f, z), new Vector3(0.9f, 0.1f, 0.03f), (n, c) => glow);
                b.Box(new Vector3(0, 0.95f, z), new Vector3(0.6f, 0.1f, 0.03f), (n, c) => glow);
                b.Torus(new Vector3(0, 1.3f, z), Quaternion.Euler(90, 0, 0), 0.45f, 0.04f, 12, 4, glow);
            }
            return b.ToMesh(name);
        }

        public static Mesh Pylon(string name, int seed, Pal stone)
        {
            var b = new MeshBuilder(seed);
            b.BevelBox(new Vector3(0, 0.8f, 0), new Vector3(0.45f, 1.6f, 0.45f), 0.06f, b.Faceted(stone, 4), 0.01f);
            b.BevelBox(new Vector3(0, 1.65f, 0), new Vector3(0.6f, 0.15f, 0.6f), 0.04f, b.Faceted(Pal.Gold, 4));
            b.Blob(new Vector3(0, 1.95f, 0), new Vector3(0.2f, 0.25f, 0.2f), 8, MeshBuilder.Flat(Pal.Magic, 5));
            return b.ToMesh(name);
        }

        public static Mesh Dispenser(string name, int seed)
        {
            var b = new MeshBuilder(seed);
            var col = b.Faceted(Pal.StoneWarm, 4);
            b.BevelBox(new Vector3(0, 1.4f, 0), new Vector3(1.6f, 2.8f, 1.6f), 0.08f, col, 0.02f);
            b.BevelBox(new Vector3(0, 2.9f, 0), new Vector3(1.9f, 0.25f, 1.9f), 0.06f, b.Faceted(Pal.StoneGray, 4), 0.01f);
            b.Lathe(new Vector3(0, 3.0f, 0), new[] { new Vector2(0.55f, 0f), new Vector2(0.85f, 0.5f), new Vector2(0.9f, 0.6f) }, 8,
                (i, s) => UV(Pal.Gold, 3 + (s % 2)), false, false, 0.39f);
            // chute spout on the front (-z)
            b.BevelBox(new Vector3(0, 2.35f, -0.95f), new Vector3(1.3f, 0.15f, 0.5f), 0.03f, b.Faceted(Pal.Gold, 4));
            b.BevelBox(new Vector3(-0.6f, 2.55f, -0.95f), new Vector3(0.12f, 0.45f, 0.5f), 0.02f, b.Faceted(Pal.Gold, 4));
            b.BevelBox(new Vector3(0.6f, 2.55f, -0.95f), new Vector3(0.12f, 0.45f, 0.5f), 0.02f, b.Faceted(Pal.Gold, 4));
            b.Torus(new Vector3(0, 1.3f, -0.81f), Quaternion.Euler(90, 0, 0), 0.4f, 0.05f, 12, 4, UV(Pal.Gold, 5));
            b.Blob(new Vector3(0, 1.3f, -0.82f), new Vector3(0.16f, 0.16f, 0.06f), 8, MeshBuilder.Flat(Pal.Magic, 5));
            return b.ToMesh(name);
        }

        /// <summary>Gentle stone ramp along +z from (y 0, z 0) up to (y height, z length).</summary>
        public static Mesh Ramp(string name, float length, float height, float width, int seed, Pal stone)
        {
            var b = new MeshBuilder(seed);
            float hw = width * 0.5f;
            var pts = new List<Vector3>
            {
                new Vector3(-hw, -0.05f, -0.2f), new Vector3(hw, -0.05f, -0.2f),
                new Vector3(-hw, height, length), new Vector3(hw, height, length),
                new Vector3(-hw, -0.8f, length), new Vector3(hw, -0.8f, length),
                new Vector3(-hw, -0.8f, 0.4f), new Vector3(hw, -0.8f, 0.4f)
            };
            b.Hull(pts, b.Faceted(stone, 4, 1, 1f));
            foreach (float x in new[] { -hw - 0.1f, hw + 0.1f })
            {
                var cp = new List<Vector3>
                {
                    new Vector3(x - 0.1f, -0.05f, -0.2f), new Vector3(x + 0.1f, -0.05f, -0.2f),
                    new Vector3(x - 0.1f, 0.3f, -0.2f), new Vector3(x + 0.1f, 0.3f, -0.2f),
                    new Vector3(x - 0.1f, height, length), new Vector3(x + 0.1f, height, length),
                    new Vector3(x - 0.1f, height + 0.3f, length), new Vector3(x + 0.1f, height + 0.3f, length)
                };
                b.Hull(cp, b.Faceted(Pal.Gold, 4));
            }
            return b.ToMesh(name);
        }

        public static Mesh Plinth(string name, float size, float height, int seed, Pal stone)
        {
            var b = new MeshBuilder(seed);
            System.Func<Vector3, Vector3, Vector2> col = (n, c) => n.y > 0.7f && b.Chance(0.3f) ? UV(Pal.Moss, b.RI(3, 6)) : UV(stone, 3 + Mathf.RoundToInt(n.y * 1.5f) + b.RI(-1, 2));
            int blocks = 2;
            float bs = size / blocks;
            for (int x = 0; x < blocks; x++)
                for (int z = 0; z < blocks; z++)
                    b.BevelBox(new Vector3((x + 0.5f) * bs - size * 0.5f, height * 0.5f, (z + 0.5f) * bs - size * 0.5f),
                        new Vector3(bs - 0.03f, height, bs - 0.03f), 0.07f, col, 0.01f);

            b.BevelBox(new Vector3(0f, 0.04f, 0f), new Vector3(size + 0.12f, 0.20f, size + 0.12f),
                0.05f, MeshBuilder.Flat(Pal.PortalDark, 5));
            b.BevelBox(new Vector3(0f, 0.19f, 0f), new Vector3(size + 0.04f, 0.12f, size + 0.04f),
                0.03f, MeshBuilder.Flat(stone, 5));

            for (int face = 0; face < 4; face++)
            {
                b.Push(Vector3.zero, Quaternion.Euler(0f, 90f * face, 0f));
                foreach (float side in new[] { -1f, 1f })
                {
                    var center = new Vector3(side * size * 0.25f, height * 0.52f, size * 0.5f);
                    b.BevelBox(center, new Vector3(size * 0.42f, 0.16f, 0.06f), 0.025f,
                        MeshBuilder.Flat(Pal.PortalDark, 6));
                    b.Box(center + Vector3.forward * 0.034f, new Vector3(size * 0.32f, 0.034f, 0.01f),
                        MeshBuilder.Flat(Pal.Magic, 3));
                    b.Push(center + Vector3.forward * 0.044f, Quaternion.Euler(0f, 0f, 45f));
                    b.Box(Vector3.zero, new Vector3(0.092f, 0.092f, 0.012f), MeshBuilder.Flat(Pal.Gold, 5));
                    b.Pop();
                }
                b.Pop();
            }
            return b.ToMesh(name);
        }

        public static Mesh RuneBall(string name)
        {
            var b = new MeshBuilder(11);
            b.IcoSphere(Vector3.zero, 0.5f, 2, (n, c) =>
            {
                Vector3 d = c.normalized;
                if (Mathf.Abs(d.z) < 0.2f) return UV(Pal.Magic, 0);
                if (Mathf.Abs(d.x) < 0.16f) return UV(Pal.Gold, 5);
                return UV(Pal.StoneWarm, 4 + Mathf.RoundToInt(d.y * 1.5f));
            });
            return b.ToMesh(name);
        }

        public static Mesh Signpost(string name, int seed)
        {
            var b = new MeshBuilder(seed);
            b.BevelBox(new Vector3(0, 0.7f, 0), new Vector3(0.14f, 1.4f, 0.14f), 0.02f, b.Faceted(Pal.WoodDark, 4));
            b.Push(new Vector3(0.25f, 1.15f, 0), Quaternion.Euler(0, 0, 4f));
            b.BevelBox(Vector3.zero, new Vector3(0.8f, 0.24f, 0.06f), 0.02f, b.Faceted(Pal.Wood, 5));
            b.Pop();
            return b.ToMesh(name);
        }
    }
}
