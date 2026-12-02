using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SkyIsle
{
    /// <summary>Small helpers for the glowing line effects (rings, outlines, flowing light) used by the Stage 3 pieces.</summary>
    public static class GlowLines
    {
        public static Material MakeMaterial(Shader shader)
        {
            if (!shader) shader = Shader.Find("Sprites/Default");
            return new Material(shader);
        }

        public static LineRenderer Make(Transform parent, string name, Material material, int points = 41)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.positionCount = points;
            line.startWidth = line.endWidth = 1f;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.numCapVertices = 2;
            line.numCornerVertices = 2;
            line.enabled = false;
            return line;
        }

        public static void Solid(LineRenderer line, Color color, float width)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(color.a, 0f), new GradientAlphaKey(color.a, 1f) });
            line.colorGradient = g;
            line.widthMultiplier = width;
            line.enabled = width > 0.001f && color.a > 0.005f;
        }

        public static void Ring(LineRenderer line, Vector3 center, Vector3 right, Vector3 forward, float radius, Color color, float width)
        {
            const int steps = 40;
            line.loop = false;
            line.positionCount = steps + 1;
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.PI * 2f * i / steps;
                line.SetPosition(i, center + radius * (right * Mathf.Cos(a) + forward * Mathf.Sin(a)));
            }
            Solid(line, color, width);
        }

        /// <summary>A regular polygon outline (a hexagon for sides = 6).</summary>
        public static void Polygon(LineRenderer line, Vector3 center, Vector3 right, Vector3 forward, float radius, int sides, float turnDegrees, Color color, float width)
        {
            line.loop = false;
            line.positionCount = sides + 1;
            for (int i = 0; i <= sides; i++)
            {
                float a = (turnDegrees + 360f * i / sides) * Mathf.Deg2Rad;
                line.SetPosition(i, center + radius * (right * Mathf.Cos(a) + forward * Mathf.Sin(a)));
            }
            Solid(line, color, width);
        }

        /// <summary>A rectangle outline in the plane spanned by right/forward.</summary>
        public static void Rect(LineRenderer line, Vector3 center, Vector3 right, Vector3 forward, Vector2 half, Color color, float width)
        {
            line.loop = false;
            line.positionCount = 5;
            line.SetPosition(0, center - right * half.x - forward * half.y);
            line.SetPosition(1, center + right * half.x - forward * half.y);
            line.SetPosition(2, center + right * half.x + forward * half.y);
            line.SetPosition(3, center - right * half.x + forward * half.y);
            line.SetPosition(4, center - right * half.x - forward * half.y);
            Solid(line, color, width);
        }

        public static void Segment(LineRenderer line, Vector3 a, Vector3 b, int points = 41)
        {
            line.positionCount = points;
            for (int i = 0; i < points; i++) line.SetPosition(i, Vector3.Lerp(a, b, (float)i / (points - 1)));
        }

        /// <summary>Two bright pulses running from the line's start to its end over a dim base.</summary>
        public static void Flow(LineRenderer line, Color color, float baseAlpha, float peakAlpha, float phase, float width)
        {
            const float w = 0.07f;
            float p1 = w + Mathf.Repeat(phase, 1f) * (1f - 2f * w);
            float p2 = w + Mathf.Repeat(phase + 0.5f, 1f) * (1f - 2f * w);
            if (p2 < p1) { float s = p1; p1 = p2; p2 = s; }
            p2 = Mathf.Max(p2, p1 + 2.01f * w);
            var keys = new List<GradientAlphaKey> { new GradientAlphaKey(baseAlpha * 0.5f, 0f) };
            void Bump(float p)
            {
                keys.Add(new GradientAlphaKey(baseAlpha, Mathf.Clamp01(p - w)));
                keys.Add(new GradientAlphaKey(peakAlpha, Mathf.Clamp01(p)));
                keys.Add(new GradientAlphaKey(baseAlpha, Mathf.Clamp01(p + w)));
            }
            Bump(p1);
            if (p2 + w < 1f) Bump(p2);
            keys.Add(new GradientAlphaKey(baseAlpha * 0.5f, 1f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) }, keys.ToArray());
            line.colorGradient = g;
            line.widthMultiplier = width;
            line.enabled = true;
        }

        /// <summary>A long thin double pyramid (a crystal shard) pointing down -Y, 1 unit long, 1 unit wide.</summary>
        public static Mesh ShardMesh()
        {
            var m = new Mesh { name = "Glow shard" };
            var v = new List<Vector3>();
            var t = new List<int>();
            Vector3 top = new Vector3(0, 0.12f, 0), tip = new Vector3(0, -1f, 0);
            var ring = new Vector3[6];
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                ring[i] = new Vector3(Mathf.Cos(a) * 0.5f, -0.08f, Mathf.Sin(a) * 0.5f);
            }
            for (int i = 0; i < 6; i++)
            {
                Vector3 a = ring[i], b = ring[(i + 1) % 6];
                int k = v.Count; v.Add(top); v.Add(b); v.Add(a); t.Add(k); t.Add(k + 1); t.Add(k + 2);
                k = v.Count; v.Add(tip); v.Add(a); v.Add(b); t.Add(k); t.Add(k + 1); t.Add(k + 2);
            }
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        public static float BackOut(float u, float overshoot = 1.6f)
        {
            u = Mathf.Clamp01(u) - 1f;
            return u * u * ((overshoot + 1f) * u + overshoot) + 1f;
        }
    }
}
