using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>Procedural texture generation (portal swirl, barrier streaks, UI sprites).</summary>
    public static class TextureSynth
    {
        public static Texture2D PortalSwirl(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Atan2(v, u);
                    float spiral = 0.5f + 0.5f * Mathf.Sin(a * 3f - r * 13f);
                    float spiral2 = 0.5f + 0.5f * Mathf.Sin(a * 5f + r * 7f);
                    float core = Mathf.Exp(-r * r * 7f);
                    float edge = 1f - Mathf.SmoothStep(0.86f, 1f, r);
                    float intensity = Mathf.Clamp01(0.3f + 0.55f * spiral * spiral + 0.15f * spiral2 + core * 0.4f);
                    float alpha = edge * Mathf.Clamp01(0.4f + 0.45f * spiral + core * 0.45f);
                    float g = Mathf.Lerp(0.55f, 1f, intensity);
                    px[y * size + x] = new Color(g, g, g, alpha);
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D BarrierStreaks(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w, v = y / (float)h;
                    float streak = 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 2f * 6f + Mathf.Sin(v * 9f) * 0.9f);
                    float glowBottom = Mathf.Exp(-v * 10f) * 0.5f;
                    float hex = 0.5f + 0.5f * Mathf.Sin(u * 60f) * Mathf.Sin(v * 40f);
                    float alpha = Mathf.Clamp01((0.22f + 0.45f * streak * streak + 0.1f * hex) * (1f - v * 0.55f) + glowBottom);
                    float g = Mathf.Lerp(0.75f, 1f, streak);
                    px[y * w + x] = new Color(g, g, g, alpha);
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        /// <summary>White rounded rectangle with anti-aliased edge; optional darker rim for buttons.</summary>
        public static Texture2D RoundedRect(int size, int radius, float rimDarken)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px0 = Mathf.Abs(x + 0.5f - half) - (half - radius);
                    float py0 = Mathf.Abs(y + 0.5f - half) - (half - radius);
                    float outside = new Vector2(Mathf.Max(px0, 0f), Mathf.Max(py0, 0f)).magnitude + Mathf.Min(Mathf.Max(px0, py0), 0f) - radius;
                    float alpha = Mathf.Clamp01(0.5f - outside);
                    float rim = Mathf.Clamp01(1f - (-outside) / 3f);
                    float g = 1f - rimDarken * rim;
                    px[y * size + x] = new Color(g, g, g, alpha);
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }
    }

    /// <summary>Tiny additive synthesiser for the game's original sound effects.</summary>
    public static class AudioSynth
    {
        public const int Rate = 44100;

        public static float[] Click()
        {
            int n = (int)(Rate * 0.07f);
            var s = new float[n];
            var rng = new System.Random(5);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                s[i] = (Mathf.Sin(2f * Mathf.PI * 1300f * t) * 0.45f + (float)(rng.NextDouble() - 0.5) * 0.08f) * Mathf.Exp(-t * 65f);
            }
            return s;
        }

        public static float[] Chime()
        {
            float dur = 2.0f;
            int n = (int)(Rate * dur);
            var s = new float[n];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int k = 0; k < notes.Length; k++)
            {
                float start = k * 0.13f;
                for (int i = (int)(start * Rate); i < n; i++)
                {
                    float t = i / (float)Rate - start;
                    float env = Mathf.Exp(-t * 2.6f) * Mathf.Clamp01(t * 200f);
                    s[i] += (Mathf.Sin(2f * Mathf.PI * notes[k] * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * notes[k] * 2f * t)) * env * 0.22f;
                }
            }
            return s;
        }

        public static float[] Pickup()
        {
            float dur = 0.55f;
            int n = (int)(Rate * dur);
            var s = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(620f, 1500f, Mathf.Clamp01(t / 0.25f));
                phase += 2f * Mathf.PI * f / Rate;
                float env = Mathf.Exp(-t * 6f) * Mathf.Clamp01(t * 300f);
                s[i] = (Mathf.Sin(phase) * 0.35f + Mathf.Sin(phase * 2.01f) * 0.12f) * env;
            }
            return s;
        }
    }
}
