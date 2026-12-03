using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Procedural sound effects for audio phase 2 (character + puzzle feedback). Everything is made
    /// from sines and filtered noise, so the sounds are the project's own work (no licences).
    /// Each "variant" seed gives a slightly different take, so repeated sounds don't machine-gun.
    /// </summary>
    public static class SfxSynth
    {
        public const int Rate = AudioSynth.Rate;

        // ------------------------------------------------------------------ helpers

        static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(Rate * seconds)];

        static float Noise(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

        /// <summary>Scales to a peak and adds 2 ms fades so clips never click.</summary>
        static float[] Finish(float[] s, float peak)
        {
            float max = 0.0001f;
            foreach (var v in s) max = Mathf.Max(max, Mathf.Abs(v));
            float k = peak / max;
            int fade = Rate / 500;
            for (int i = 0; i < s.Length; i++)
            {
                float f = Mathf.Min(1f, Mathf.Min(i, s.Length - 1 - i) / (float)fade);
                s[i] *= k * f;
            }
            return s;
        }

        /// <summary>One-pole low-pass state machine.</summary>
        struct LowPass
        {
            float y; readonly float a;
            public LowPass(float cutoff) { y = 0f; a = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / Rate); }
            public float Run(float x) { y += (x - y) * a; return y; }
        }

        /// <summary>Band of noise = low-pass(high) − low-pass(low).</summary>
        struct BandPass
        {
            LowPass hi, lo;
            public BandPass(float low, float high) { hi = new LowPass(high); lo = new LowPass(low); }
            public float Run(float x) => hi.Run(x) - lo.Run(x);
        }

        static float Env(float t, float attack, float decay) => Mathf.Clamp01(t / Mathf.Max(0.0001f, attack)) * Mathf.Exp(-t * decay);

        // ------------------------------------------------------------------ footsteps

        /// <summary>Soft leafy brush with a muffled heel.</summary>
        public static float[] StepGrass(int variant)
        {
            var r = new System.Random(100 + variant);
            var s = Buffer(0.22f);
            var band = new BandPass(1400f + 300f * variant, 6500f);
            var heel = new LowPass(260f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, n = Noise(r);
                float crackle = (r.NextDouble() < 0.02 ? Noise(r) * 2f : 0f) * Mathf.Exp(-t * 30f);
                s[i] = band.Run(n + crackle) * Env(t, 0.012f, 22f) * 0.9f
                     + heel.Run(n) * Env(t, 0.004f, 45f) * 2.2f;
            }
            return Finish(s, 0.7f);
        }

        /// <summary>Hard heel click on flagstones with a short low tap.</summary>
        public static float[] StepStone(int variant)
        {
            var r = new System.Random(200 + variant);
            var s = Buffer(0.16f);
            var click = new BandPass(1800f, 5200f + 500f * variant);
            float f = 150f + 18f * variant;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                s[i] = click.Run(Noise(r)) * Env(t, 0.0015f, 70f) * 1.3f
                     + Mathf.Sin(2f * Mathf.PI * f * t) * Env(t, 0.002f, 38f) * 0.55f;
            }
            return Finish(s, 0.7f);
        }

        /// <summary>Hollow knock on planks: two woody partials and a tiny creak.</summary>
        public static float[] StepWood(int variant)
        {
            var r = new System.Random(300 + variant);
            var s = Buffer(0.24f);
            float f1 = 210f + 15f * variant, f2 = f1 * 2.27f;
            var click = new BandPass(900f, 3500f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                s[i] = Mathf.Sin(2f * Mathf.PI * f1 * t) * Env(t, 0.002f, 26f) * 0.7f
                     + Mathf.Sin(2f * Mathf.PI * f2 * t) * Env(t, 0.002f, 44f) * 0.35f
                     + click.Run(Noise(r)) * Env(t, 0.001f, 90f) * 0.9f;
            }
            return Finish(s, 0.7f);
        }

        /// <summary>Grainy crunch: dense little grains that settle.</summary>
        public static float[] StepSand(int variant)
        {
            var r = new System.Random(400 + variant);
            var s = Buffer(0.3f);
            var body = new BandPass(500f, 3800f);
            float grain = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                if (r.NextDouble() < 0.06) grain = (float)r.NextDouble();
                grain *= 0.993f;
                s[i] = body.Run(Noise(r)) * (0.35f + grain) * Env(t, 0.02f, 13f);
            }
            return Finish(s, 0.6f);
        }

        /// <summary>Glassy tap with a faint magical ring (light / star / moon bridges).</summary>
        public static float[] StepCrystal(int variant)
        {
            var r = new System.Random(500 + variant);
            var s = Buffer(0.5f);
            var click = new BandPass(2500f, 8000f);
            float f = 1760f * Mathf.Pow(1.0595f, variant * 3);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                s[i] = click.Run(Noise(r)) * Env(t, 0.001f, 80f) * 1.1f
                     + (Mathf.Sin(2f * Mathf.PI * f * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * f * 2.76f * t)) * Env(t, 0.003f, 11f) * 0.12f;
            }
            return Finish(s, 0.6f);
        }

        // ------------------------------------------------------------------ jump / land

        /// <summary>Quick cloth "fwip" with a little rising lift.</summary>
        public static float[] Jump(int variant)
        {
            var r = new System.Random(600 + variant);
            var s = Buffer(0.26f);
            var air = new BandPass(700f, 4200f);
            float phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(260f, 620f + 40f * variant, Mathf.Clamp01(t / 0.16f));
                phase += 2f * Mathf.PI * f / Rate;
                s[i] = air.Run(Noise(r)) * Env(t, 0.03f, 16f) * 0.9f
                     + Mathf.Sin(phase) * Env(t, 0.01f, 18f) * 0.22f;
            }
            return Finish(s, 0.6f);
        }

        /// <summary>Body landing: soft low thump and a puff of dust.</summary>
        public static float[] Land(int variant)
        {
            var r = new System.Random(700 + variant);
            var s = Buffer(0.4f);
            var dust = new LowPass(1600f);
            float phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(110f + 10f * variant, 48f, Mathf.Clamp01(t / 0.18f));
                phase += 2f * Mathf.PI * f / Rate;
                s[i] = Mathf.Sin(phase) * Env(t, 0.003f, 13f) * 0.9f
                     + dust.Run(Noise(r)) * Env(t, 0.004f, 18f) * 1.4f;
            }
            return Finish(s, 0.8f);
        }

        // ------------------------------------------------------------------ abilities

        /// <summary>Ember grows (up = true) or shrinks: a bouncy pitch slide with sparkle.</summary>
        public static float[] Size(bool up)
        {
            var s = Buffer(0.55f);
            var r = new System.Random(up ? 801 : 802);
            float phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, k = Mathf.Clamp01(t / 0.32f);
                float e = 1f - Mathf.Pow(1f - k, 3f);
                float f = up ? Mathf.Lerp(220f, 660f, e) : Mathf.Lerp(880f, 330f, e);
                f *= 1f + 0.025f * Mathf.Sin(2f * Mathf.PI * 16f * t); // wobble
                phase += 2f * Mathf.PI * f / Rate;
                float tone = (Mathf.Sin(phase) + 0.35f * Mathf.Sin(phase * 2f) + 0.15f * Mathf.Sin(phase * 3f)) * Env(t, 0.01f, 5.5f);
                float sparkle = r.NextDouble() < 0.004 ? 1f : 0f;
                s[i] = tone * 0.4f + sparkle * Mathf.Exp(-t * 4f) * 0.5f;
            }
            return Finish(s, 0.65f);
        }

        /// <summary>Tide turns heavy: a deep metallic "clunk" that sinks.</summary>
        public static float[] Heavy()
        {
            var s = Buffer(0.7f);
            var r = new System.Random(811);
            var grit = new LowPass(900f);
            float phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(190f, 70f, Mathf.Clamp01(t / 0.35f));
                phase += 2f * Mathf.PI * f / Rate;
                float ring = (Mathf.Sin(2f * Mathf.PI * 523f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 741f * t) * 0.3f) * Env(t, 0.002f, 14f);
                s[i] = Mathf.Sin(phase) * Env(t, 0.004f, 6f) * 0.9f + ring * 0.25f + grit.Run(Noise(r)) * Env(t, 0.002f, 30f) * 1.2f;
            }
            return Finish(s, 0.75f);
        }

        /// <summary>Tide turns feather-light: an airy rising whoosh with a soft bell.</summary>
        public static float[] Light()
        {
            var s = Buffer(0.7f);
            var r = new System.Random(812);
            var air = new BandPass(1200f, 7000f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float bell = 0f;
                float[] notes = { 1046.5f, 1318.5f, 1568f };
                for (int k = 0; k < notes.Length; k++)
                {
                    float tt = t - k * 0.07f;
                    if (tt > 0f) bell += Mathf.Sin(2f * Mathf.PI * notes[k] * tt) * Env(tt, 0.004f, 7f);
                }
                s[i] = air.Run(Noise(r)) * Env(t, 0.12f, 6f) * 0.8f + bell * 0.14f;
            }
            return Finish(s, 0.6f);
        }

        /// <summary>Back to normal size / weight: a neutral little pop.</summary>
        public static float[] Normal()
        {
            var s = Buffer(0.25f);
            float phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(700f, 440f, Mathf.Clamp01(t / 0.08f));
                phase += 2f * Mathf.PI * f / Rate;
                s[i] = (Mathf.Sin(phase) + 0.3f * Mathf.Sin(phase * 2f)) * Env(t, 0.003f, 16f);
            }
            return Finish(s, 0.55f);
        }

        /// <summary>"Can't do that": a dull two-step bonk.</summary>
        public static float[] Blocked()
        {
            var s = Buffer(0.32f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float a = Mathf.Sin(2f * Mathf.PI * 233f * t) * Env(t, 0.003f, 22f);
                float t2 = t - 0.1f;
                float b = t2 > 0f ? Mathf.Sin(2f * Mathf.PI * 175f * t2) * Env(t2, 0.003f, 18f) : 0f;
                s[i] = (a + b) * (1f + 0.3f * Mathf.Sin(2f * Mathf.PI * 466f * t));
            }
            return Finish(s, 0.5f);
        }

        // ------------------------------------------------------------------ puzzles & UI

        /// <summary>Pressure plate sinking (down) or springing back (up): stone clunk + latch click.</summary>
        public static float[] Plate(bool down)
        {
            var s = Buffer(0.35f);
            var r = new System.Random(down ? 901 : 902);
            var grit = new LowPass(1200f);
            var latch = new BandPass(2000f, 6000f);
            float phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float f = down ? Mathf.Lerp(160f, 85f, Mathf.Clamp01(t / 0.12f)) : Mathf.Lerp(120f, 210f, Mathf.Clamp01(t / 0.1f));
                phase += 2f * Mathf.PI * f / Rate;
                float tl = t - (down ? 0.05f : 0f);
                float click = tl > 0f ? latch.Run(Noise(r)) * Env(tl, 0.001f, 85f) : 0f;
                s[i] = Mathf.Sin(phase) * Env(t, 0.003f, down ? 18f : 26f) * 0.8f
                     + grit.Run(Noise(r)) * Env(t, 0.003f, 28f) * 0.9f
                     + click * 0.9f;
            }
            return Finish(s, down ? 0.75f : 0.55f);
        }

        /// <summary>A puzzle piece clicks into place: bright three-note bell rising.</summary>
        public static float[] PuzzleSolve()
        {
            var s = Buffer(1.4f);
            float[] notes = { 783.99f, 987.77f, 1174.66f, 1567.98f };
            for (int k = 0; k < notes.Length; k++)
            {
                float start = k * 0.09f;
                for (int i = (int)(start * Rate); i < s.Length; i++)
                {
                    float t = i / (float)Rate - start;
                    float env = Env(t, 0.003f, 3.4f);
                    s[i] += (Mathf.Sin(2f * Mathf.PI * notes[k] * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * notes[k] * 3.01f * t)) * env;
                }
            }
            return Finish(s, 0.6f);
        }

        /// <summary>Barely-there tick when the mouse moves onto a button.</summary>
        public static float[] Hover()
        {
            var s = Buffer(0.05f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                s[i] = (Mathf.Sin(2f * Mathf.PI * 2100f * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * 3150f * t)) * Env(t, 0.002f, 90f);
            }
            return Finish(s, 0.35f);
        }
    }
}
