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

        /// <summary>Lock releasing: a low clunk, then a bright little ping.</summary>
        public static float[] DoorUnlock()
        {
            int n = (int)(Rate * 0.7f);
            var s = new float[n];
            var rng = new System.Random(11);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float clunk = (Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.6f + (float)(rng.NextDouble() - 0.5) * 0.35f) * Mathf.Exp(-t * 28f);
                float t2 = t - 0.12f;
                float ping = t2 > 0f ? (Mathf.Sin(2f * Mathf.PI * 1180f * t2) * 0.22f + Mathf.Sin(2f * Mathf.PI * 1770f * t2) * 0.1f) * Mathf.Exp(-t2 * 9f) : 0f;
                s[i] = clunk + ping;
            }
            return s;
        }

        /// <summary>Heavy stone leaves grinding on their hinges.</summary>
        public static float[] DoorRumble()
        {
            float dur = 1.4f;
            int n = (int)(Rate * dur);
            var s = new float[n];
            var rng = new System.Random(23);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (noise - lp) * 0.035f;          // low rumble
                lp2 += (noise - lp2) * 0.22f;         // gritty scrape
                float grit = lp2 * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 13f * t)) * 0.18f;
                float env = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((dur - t) / 0.45f);
                s[i] = (lp * 2.6f + grit + Mathf.Sin(2f * Mathf.PI * 52f * t) * 0.18f) * env;
            }
            return s;
        }

        /// <summary>Stone slab landing: a deep thump with a dusty tail.</summary>
        public static float[] DoorThud()
        {
            float dur = 0.8f;
            int n = (int)(Rate * dur);
            var s = new float[n];
            var rng = new System.Random(31);
            float phase = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(95f, 38f, Mathf.Clamp01(t / 0.25f));
                phase += 2f * Mathf.PI * f / Rate;
                lp += ((float)(rng.NextDouble() * 2.0 - 1.0) - lp) * 0.08f;
                s[i] = (Mathf.Sin(phase) * 0.85f * Mathf.Exp(-t * 7f) + lp * 1.6f * Mathf.Exp(-t * 12f)) * Mathf.Clamp01(t * 400f);
            }
            return s;
        }

        /// <summary>Leafy rustle under a rising, sparkly arpeggio: something magical growing.</summary>
        public static float[] VineGrow()
        {
            float dur = 2.2f;
            int n = (int)(Rate * dur);
            var s = new float[n];
            var rng = new System.Random(41);
            float hp = 0f, prev = 0f;
            float[] notes = { 392f, 493.88f, 587.33f, 739.99f, 783.99f, 987.77f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                hp = 0.92f * (hp + noise - prev); prev = noise;            // bright rustle
                float rustle = hp * 0.09f * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 9f * t)) * Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((1.9f - t) / 0.5f);
                float tone = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float st = k * 0.26f, tt = t - st;
                    if (tt <= 0f) continue;
                    float env = Mathf.Exp(-tt * 3.2f) * Mathf.Clamp01(tt * 150f);
                    tone += (Mathf.Sin(2f * Mathf.PI * notes[k] * tt) + 0.25f * Mathf.Sin(2f * Mathf.PI * notes[k] * 2f * tt)) * env * 0.16f;
                }
                s[i] = rustle + tone;
            }
            return s;
        }
    }
}
