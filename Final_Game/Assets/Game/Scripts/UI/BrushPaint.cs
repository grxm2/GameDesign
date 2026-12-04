using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Procedural brush-stroke textures for the MaNorn studio card (used with the SkyIsle/BrushReveal shader):
    /// timing masks that say when the brush reaches each pixel, and a paint-smear shape with bristle streaks.
    /// Everything is generated at runtime, so there are no extra art files to keep in step.
    /// </summary>
    public static class BrushPaint
    {
        static Shader shader;
        public static Shader Shader => shader ? shader : (shader = Shader.Find("SkyIsle/BrushReveal"));

        public static Material Material(Texture mask)
        {
            if (!Shader) return null;
            var m = new Material(Shader) { name = "BrushReveal (runtime)" };
            m.SetTexture("_Mask", mask);
            m.SetFloat("_Progress", 0f);
            return m;
        }

        // ------------------------------------------------------------------ noise

        static float Hash(int i, int seed)
        {
            unchecked
            {
                uint h = (uint)(i * 374761393 + seed * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffffff) / 16777215f;
            }
        }

        /// <summary>Smooth 1D value noise, 0..1.</summary>
        static float Noise(float x, int seed)
        {
            int i = Mathf.FloorToInt(x);
            float f = x - i;
            f = f * f * (3f - 2f * f);
            return Mathf.Lerp(Hash(i, seed), Hash(i + 1, seed), f);
        }

        static float Fbm(float x, int seed) =>
            Noise(x, seed) * 0.55f + Noise(x * 2.3f, seed + 7) * 0.3f + Noise(x * 5.1f, seed + 13) * 0.15f;

        // ------------------------------------------------------------------ logo strokes

        /// <summary>
        /// Zig-zag strokes, top to bottom, alternating direction, like a wide brush painting a sign.
        /// Each pixel stores (stroke index + how far along that stroke the brush is) / strokes.
        /// </summary>
        public static Texture2D StrokeMask(int w, int h, int strokes, int seed)
        {
            var px = new byte[w * h];
            var best = new float[w * h];
            for (int i = 0; i < best.Length; i++) best[i] = 1f;
            float bandH = 1f / strokes;
            float halfH = bandH * 0.5f * 1.45f;
            var bristle = new float[h];
            var edge = new float[w];
            for (int k = 0; k < strokes; k++)
            {
                bool right = k % 2 == 0;
                int s = seed + k * 101;
                for (int y = 0; y < h; y++) bristle[y] = Fbm(y / (float)h * 140f, s + 1);
                for (int x = 0; x < w; x++) edge[x] = Fbm(x / (float)w * 26f, s + 2);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (w - 1f);
                    float centre = 1f - (k + 0.5f) * bandH + (right ? 1f : -1f) * 0.05f * (u - 0.5f)
                                   + 0.018f * Mathf.Sin(u * 7f + k * 2.1f);
                    float reach = halfH * (0.9f + 0.28f * edge[x]);
                    float along = right ? u : 1f - u;
                    for (int y = 0; y < h; y++)
                    {
                        float v = y / (h - 1f);
                        float d = Mathf.Abs(v - centre) / reach;
                        if (d > 1f) continue;
                        // bristles drag behind unevenly; the band's rims trail the middle a little
                        float local = Mathf.Clamp01(along * 0.84f + 0.1f * bristle[y] + 0.05f * d * d);
                        float t = (k + local) / strokes;
                        int idx = y * w + x;
                        if (t < best[idx]) best[idx] = t;
                    }
                }
            }
            for (int i = 0; i < px.Length; i++) px[i] = (byte)Mathf.RoundToInt(best[i] * 255f);
            return Make(w, h, px);
        }

        /// <summary>Where the brush is (in the mask's uv) at overall progress p of a <see cref="StrokeMask"/>.</summary>
        public static Vector2 StrokeHead(int strokes, float p)
        {
            p = Mathf.Clamp(p, 0f, 0.9999f) * strokes;
            int k = Mathf.FloorToInt(p);
            float local = p - k;
            float along = Mathf.Clamp01((local - 0.05f) / 0.84f);
            bool right = k % 2 == 0;
            float u = right ? along : 1f - along;
            float v = 1f - (k + 0.5f) / strokes + (right ? 1f : -1f) * 0.05f * (u - 0.5f) + 0.018f * Mathf.Sin(u * 7f + k * 2.1f);
            return new Vector2(u, v);
        }

        /// <summary>Left-to-right sweep with a bristly leading edge, for a single <see cref="Smear"/>.</summary>
        public static Texture2D SweepMask(int w, int h, int seed)
        {
            var px = new byte[w * h];
            for (int y = 0; y < h; y++)
            {
                float b = Fbm(y / (float)h * 60f, seed);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (w - 1f);
                    px[y * w + x] = (byte)Mathf.RoundToInt(Mathf.Clamp01(u * 0.88f + 0.1f * b) * 255f);
                }
            }
            return Make(w, h, px);
        }

        /// <summary>
        /// One fat paint stroke (white, tint it with the RawImage colour): round loaded start, ragged rims,
        /// bristle streaks in the paint, and (if <paramref name="dry"/>) a dry-brush break-up at the end.
        /// </summary>
        public static Texture2D Smear(int w, int h, int seed, bool dry)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "BrushSmear" };
            var px = new Color32[w * h];
            var streak = new float[h];
            var shade = new float[h];
            for (int y = 0; y < h; y++)
            {
                streak[y] = Fbm(y / (float)h * 70f, seed + 3);
                shade[y] = Fbm(y / (float)h * 120f, seed + 5);
            }
            for (int x = 0; x < w; x++)
            {
                float u = x / (w - 1f);
                float centre = 0.5f + 0.04f * Mathf.Sin(u * 3.1f + seed);
                float start = Mathf.Sqrt(Mathf.Clamp01(u / 0.05f));
                float half = 0.42f * start * (1f - 0.18f * u);
                float top = half * (0.86f + 0.16f * Fbm(u * 22f, seed + 11));
                float bottom = half * (0.86f + 0.16f * Fbm(u * 22f, seed + 17));
                float dryness = dry ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 1f, u)) : 0f;
                for (int y = 0; y < h; y++)
                {
                    float v = y / (h - 1f);
                    float off = v - centre;
                    float lim = off > 0f ? top : bottom;
                    float a = 1f - Mathf.SmoothStep(0.9f, 1f, Mathf.Abs(off) / Mathf.Max(0.0001f, lim));
                    // dry brush: thinner bristles run out of paint first
                    if (dryness > 0f) a *= Mathf.SmoothStep(dryness * 0.95f - 0.05f, dryness * 0.95f + 0.05f, streak[y]);
                    if (!dry && u > 0.97f) a *= Mathf.InverseLerp(1f, 0.97f, u);
                    byte c = (byte)Mathf.RoundToInt((0.72f + 0.28f * shade[y]) * 255f);
                    px[y * w + x] = new Color32(c, c, c, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        static Texture2D Make(int w, int h, byte[] px)
        {
            var t = new Texture2D(w, h, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "BrushMask" };
            t.SetPixelData(px, 0);
            t.Apply(false, true);
            return t;
        }
    }
}
