using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Carved kid faces for the lava-stone floor buttons, so a player can see at a glance whose button it is:
    /// Soar (curly hair, no hat) or Sink (hard hat with the H badge), or both side by side.
    /// The head, hair and hat are raised stone (slot 0) with chamfered, faceted tops like a hand-cut relief;
    /// the eyes, brows, mouth and badge are lava inlays (slot 1) that glow in the button's colour, and a thin
    /// molten seam traces the silhouette so it reads against the cap. Built in "face units": the head is
    /// 2 wide, +Z is the top of the face (it gets turned to look up the screen).
    /// </summary>
    public static class ButtonFaceKit
    {
        public enum Who { None, Soar, Sink, Both }

        const float SeamWidth = 0.13f;     // face units: how far the glowing seam shows round the silhouette
        const float Lift = 0.026f;         // metres the head stands off the cap

        /// <summary>One raised convex piece: outline (counter-clockwise seen from above), extra height, chamfer.</summary>
        struct Piece { public Vector2[] pts; public float h, chamfer; public bool seam; }
        /// <summary>One flat lava inlay on top of a piece.</summary>
        struct Inlay { public Vector2[] pts; public float onTopOf; }

        /// <summary>The face mesh for a cap of top radius <paramref name="capR"/>; slot 0 stone, slot 1 glow.</summary>
        public static Mesh Build(Who who, float capR, float capTop)
        {
            var pieces = new List<Piece>();
            var inlays = new List<Inlay>();
            if (who == Who.Both)
            {
                Add(pieces, inlays, Who.Soar, new Vector2(-1.75f, 0f));
                Add(pieces, inlays, Who.Sink, new Vector2(1.75f, 0f));
            }
            else Add(pieces, inlays, who, Vector2.zero);

            // fit inside the cap's flat top (the outer 20% is the bevel and the seam)
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = -min;
            foreach (var p in pieces) foreach (var v in p.pts) { min = Vector2.Min(min, v); max = Vector2.Max(max, v); }
            Vector2 centre = (min + max) * 0.5f;
            float reach = 0f;
            foreach (var p in pieces) foreach (var v in p.pts) reach = Mathf.Max(reach, (v - centre).magnitude + SeamWidth);
            float s = capR * (who == Who.Both ? 0.78f : 0.74f) / reach;

            var mb = new MeshBuilder();
            // the cap's top wobbles by about +-4 mm: the relief starts below it, the seam floats just above it
            float y0 = capTop - 0.01f;
            foreach (var p in pieces)
                if (p.seam) Flat(mb, Grow(p.pts, SeamWidth), centre, s, capTop + 0.007f, 1);
            // raised stone
            foreach (var p in pieces) Prism(mb, p.pts, centre, s, y0, capTop + Lift + p.h * s, p.chamfer * s, 0);
            // lava inlays sit on the face like poured into shallow cuts
            foreach (var i in inlays) Flat(mb, i.pts, centre, s, capTop + Lift + i.onTopOf * s + 0.005f, 1);
            var mesh = mb.ToMesh();
            mesh.name = "ButtonFace_" + who;
            return mesh;
        }

        // ================================================================== the two kids (face units)

        static void Add(List<Piece> pieces, List<Inlay> inlays, Who who, Vector2 at)
        {
            Vector2[] T(params Vector2[] v) { var r = new Vector2[v.Length]; for (int i = 0; i < v.Length; i++) r[i] = v[i] + at; return r; }
            Vector2[] Rect(float cx, float cz, float w, float h) => T(new Vector2(cx - w / 2, cz - h / 2), new Vector2(cx + w / 2, cz - h / 2), new Vector2(cx + w / 2, cz + h / 2), new Vector2(cx - w / 2, cz + h / 2));
            Vector2[] Cut(float x0, float z0, float x1, float z1, float c) => T(
                new Vector2(x0 + c, z0), new Vector2(x1 - c, z0), new Vector2(x1, z0 + c), new Vector2(x1, z1 - c),
                new Vector2(x1 - c, z1), new Vector2(x0 + c, z1), new Vector2(x0, z1 - c), new Vector2(x0, z0 + c));
            Vector2[] Blob(float cx, float cz, float r, int n, float spin, float squash = 1f)
            {
                var v = new Vector2[n];
                for (int i = 0; i < n; i++)
                {
                    float a = spin + i * Mathf.PI * 2f / n;
                    v[i] = new Vector2(cx + Mathf.Cos(a) * r, cz + Mathf.Sin(a) * r * squash) + at;
                }
                return v;
            }
            void P(Vector2[] pts, float h, float chamfer = 0.12f, bool seam = true) => pieces.Add(new Piece { pts = pts, h = h, chamfer = chamfer, seam = seam });
            void I(Vector2[] pts, float on) => inlays.Add(new Inlay { pts = pts, onTopOf = on });

            // ears, then the blocky head (chamfered square, a little taller than wide)
            P(Rect(-1.1f, -0.15f, 0.3f, 0.5f), 0f, 0.05f);
            P(Rect(1.1f, -0.15f, 0.3f, 0.5f), 0f, 0.05f);
            P(Cut(-1f, -1f, 1f, 0.95f, 0.28f), 0.02f, 0.14f);
            // the mouth: a short flat slot
            I(Rect(0f, -0.6f, 0.42f, 0.11f), 0.02f);

            if (who == Who.Soar)
            {
                // a mop of chunky curls, each lump its own height so the top looks hand-cut
                P(Blob(-0.78f, 0.95f, 0.42f, 6, 0.3f), 0.07f, 0.16f);
                P(Blob(-0.15f, 1.2f, 0.5f, 7, 0.1f, 0.85f), 0.1f, 0.18f);
                P(Blob(0.55f, 1.12f, 0.46f, 6, 0.6f), 0.08f, 0.16f);
                P(Blob(1.0f, 0.72f, 0.32f, 5, 0.2f), 0.06f, 0.12f);
                P(Blob(-1.08f, 0.55f, 0.28f, 5, 0.9f), 0.05f, 0.1f);
                P(Blob(0.12f, 0.78f, 0.42f, 6, 0.0f, 0.8f), 0.09f, 0.16f);
                // the curl that falls on the forehead
                P(T(new Vector2(0.22f, 0.62f), new Vector2(0.62f, 0.7f), new Vector2(0.4f, 0.28f)), 0.09f, 0.05f, false);
                // calm face: level brows, tall eyes
                I(Rect(-0.5f, 0.3f, 0.46f, 0.1f), 0.02f);
                I(Rect(0.5f, 0.3f, 0.46f, 0.1f), 0.02f);
                I(Rect(-0.5f, -0.12f, 0.22f, 0.34f), 0.02f);
                I(Rect(0.5f, -0.12f, 0.22f, 0.34f), 0.02f);
            }
            else
            {
                // hard hat: brim wider than the head, the band, a faceted dome
                P(Cut(-1.45f, 0.3f, 1.45f, 0.62f, 0.12f), 0.05f, 0.08f);
                P(Cut(-0.95f, 0.55f, 0.95f, 0.85f, 0.06f), 0.08f, 0.05f, false);
                P(T(new Vector2(-0.86f, 0.8f), new Vector2(0.86f, 0.8f), new Vector2(0.82f, 1.2f), new Vector2(0.45f, 1.52f),
                    new Vector2(-0.45f, 1.52f), new Vector2(-0.82f, 1.2f)), 0.1f, 0.2f);
                // the H badge on the band
                I(Rect(-0.12f, 0.7f, 0.07f, 0.2f), 0.08f);
                I(Rect(0.12f, 0.7f, 0.07f, 0.2f), 0.08f);
                I(Rect(0f, 0.7f, 0.24f, 0.06f), 0.08f);
                // determined face: brows slanting down to the middle, square eyes
                I(T(new Vector2(-0.78f, 0.12f), new Vector2(-0.26f, 0.0f), new Vector2(-0.26f, -0.1f), new Vector2(-0.78f, 0.02f)), 0.02f);
                I(T(new Vector2(0.26f, 0.0f), new Vector2(0.78f, 0.12f), new Vector2(0.78f, 0.02f), new Vector2(0.26f, -0.1f)), 0.02f);
                I(Rect(-0.5f, -0.3f, 0.22f, 0.3f), 0.02f);
                I(Rect(0.5f, -0.3f, 0.22f, 0.3f), 0.02f);
            }
        }

        // ================================================================== geometry

        /// <summary>Pushes a convex polygon's edges out by d (corners follow the averaged normal).</summary>
        static Vector2[] Grow(Vector2[] p, float d)
        {
            int n = p.Length;
            var r = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 a = p[(i + n - 1) % n], b = p[i], c = p[(i + 1) % n];
                Vector2 n0 = new Vector2(b.y - a.y, a.x - b.x).normalized, n1 = new Vector2(c.y - b.y, b.x - c.x).normalized;
                Vector2 m = (n0 + n1).normalized;
                float k = Mathf.Max(0.5f, Vector2.Dot(m, n0));
                r[i] = b + m * (d / k);
            }
            return r;
        }

        static Vector2 Centroid(Vector2[] p) { Vector2 c = Vector2.zero; foreach (var v in p) c += v; return c / p.Length; }

        static Vector3 To3(Vector2 v, Vector2 centre, float s, float y) => new Vector3((v.x - centre.x) * s, y, (v.y - centre.y) * s);

        static void Flat(MeshBuilder mb, Vector2[] p, Vector2 centre, float s, float y, int slot)
        {
            var c = To3(Centroid(p), centre, s, y);
            for (int i = 0; i < p.Length; i++)
                mb.Tri(c, To3(p[i], centre, s, y), To3(p[(i + 1) % p.Length], centre, s, y), Vector3.up, slot);
        }

        /// <summary>A convex prism from y0 to y1 whose top is shrunk toward its middle by 'chamfer' (sloped sides = carved look).</summary>
        static void Prism(MeshBuilder mb, Vector2[] p, Vector2 centre, float s, float y0, float y1, float chamfer, int slot)
        {
            Vector2 c2 = Centroid(p);
            int n = p.Length;
            var top = new Vector3[n];
            var bot = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 v = p[i];
                Vector2 toward = c2 - v;
                float len = toward.magnitude * s;
                Vector2 inset = len > 1e-4f ? v + toward * Mathf.Min(0.45f, chamfer / len) : v;
                top[i] = To3(inset, centre, s, y1);
                bot[i] = To3(v, centre, s, y0);
            }
            var ct = To3(c2, centre, s, y1 + (y1 - y0) * 0.04f);   // a faint peak: facets catch the light differently
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                mb.Tri(ct, top[i], top[j], Vector3.up, slot);
                Vector3 mid = (bot[i] + bot[j]) * 0.5f - To3(c2, centre, s, y0);
                mb.Quad(bot[i], bot[j], top[j], top[i], mid.normalized + Vector3.up * 0.3f, slot);
            }
        }

        /// <summary>Flat-shaded triangles in two material slots (winding fixed toward 'outward').</summary>
        class MeshBuilder
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<int>[] sub = { new List<int>(), new List<int>() };

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, int s)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) { var t = b; b = c; c = t; }
                int k = v.Count; v.Add(a); v.Add(b); v.Add(c);
                sub[s].Add(k); sub[s].Add(k + 1); sub[s].Add(k + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, int s) { Tri(a, b, c, outward, s); Tri(a, c, d, outward, s); }

            public Mesh ToMesh()
            {
                var m = new Mesh();
                m.SetVertices(v);
                m.SetUVs(0, new List<Vector2>(new Vector2[v.Count]));
                m.subMeshCount = 2;
                m.SetTriangles(sub[0], 0);
                m.SetTriangles(sub[1], 1);
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
