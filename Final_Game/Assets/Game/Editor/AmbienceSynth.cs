using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Procedural ambience for audio phase 3: seamless stereo beds (one per place) and short
    /// "spot" sounds the AmbiencePlayer scatters around the listener. All original, no licences.
    /// Beds are made at <see cref="BedRate"/> (ambience is mostly low/mid content) to keep files small.
    /// </summary>
    public static class AmbienceSynth
    {
        public const int BedRate = 22050;
        public const int Rate = SfxSynth.Rate;
        const float BedSeconds = 24f, Crossfade = 3f;

        // ------------------------------------------------------------------ helpers

        struct LowPass
        {
            float y; readonly float a;
            public LowPass(float cutoff, int rate) { y = 0f; a = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / rate); }
            public float Run(float x) { y += (x - y) * a; return y; }
        }

        struct BandPass
        {
            LowPass hi, lo;
            public BandPass(float low, float high, int rate) { hi = new LowPass(high, rate); lo = new LowPass(low, rate); }
            public float Run(float x) => hi.Run(x) - lo.Run(x);
        }

        /// <summary>Two-pole resonant band-pass (state-variable filter) for whistles and hums.</summary>
        struct Resonator
        {
            float low, band; readonly float f, q;
            public Resonator(float freq, float damping, int rate) { low = band = 0f; f = 2f * Mathf.Sin(Mathf.PI * freq / rate); q = damping; }
            public float Run(float x)
            {
                low += f * band;
                float high = x - low - q * band;
                band += f * high;
                return band;
            }
        }

        static float N(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

        /// <summary>Slow smooth random wander in 0..1 (sum of incommensurate sines, seamless if periods divide the loop).</summary>
        static float Wander(float t, float seed, float speed)
        {
            float v = Mathf.Sin(t * speed * 0.71f + seed) * 0.5f + Mathf.Sin(t * speed * 1.37f + seed * 2.3f) * 0.3f + Mathf.Sin(t * speed * 2.91f + seed * 0.7f) * 0.2f;
            return 0.5f + 0.5f * v;
        }

        /// <summary>Make a stereo loop seamless: the tail is cross-faded into the head (equal power).</summary>
        static float[][] Loop(float[] l, float[] r, int rate)
        {
            int len = Mathf.RoundToInt(BedSeconds * rate), fade = Mathf.RoundToInt(Crossfade * rate);
            var outL = new float[len];
            var outR = new float[len];
            for (int i = 0; i < len; i++)
            {
                outL[i] = l[i]; outR[i] = r[i];
                if (i < fade)
                {
                    float k = i / (float)fade;
                    float a = Mathf.Sin(k * Mathf.PI * 0.5f), b = Mathf.Cos(k * Mathf.PI * 0.5f);
                    outL[i] = l[i] * a + l[len + i] * b;
                    outR[i] = r[i] * a + r[len + i] * b;
                }
            }
            Normalize(outL, outR, 0.5f);
            return new[] { outL, outR };
        }

        static void Normalize(float[] l, float[] r, float peak)
        {
            float m = 0.0001f;
            for (int i = 0; i < l.Length; i++) m = Mathf.Max(m, Mathf.Abs(l[i]), Mathf.Abs(r[i]));
            float k = peak / m;
            for (int i = 0; i < l.Length; i++) { l[i] *= k; r[i] *= k; }
        }

        static float[] Finish(float[] s, float peak)
        {
            float m = 0.0001f;
            foreach (var v in s) m = Mathf.Max(m, Mathf.Abs(v));
            float k = peak / m;
            int fade = Rate / 200;
            for (int i = 0; i < s.Length; i++)
                s[i] *= k * Mathf.Min(1f, Mathf.Min(i, s.Length - 1 - i) / (float)fade);
            return s;
        }

        static int BedLength => Mathf.RoundToInt((BedSeconds + Crossfade) * BedRate);

        // ------------------------------------------------------------------ beds (stereo, seamless)

        /// <summary>Floating Forest: breeze through leaves, swelling and settling, with a soft low air.</summary>
        public static float[][] ForestBed()
        {
            int n = BedLength;
            var l = new float[n]; var r = new float[n];
            var rng = new System.Random(1001);
            var leavesL = new BandPass(900f, 6000f, BedRate); var leavesR = new BandPass(900f, 6000f, BedRate);
            var airL = new LowPass(300f, BedRate); var airR = new LowPass(300f, BedRate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)BedRate;
                float shared = N(rng), a = N(rng), b = N(rng);
                float gustL = 0.25f + 0.75f * Mathf.Pow(Wander(t, 1.3f, 0.35f), 2f);
                float gustR = 0.25f + 0.75f * Mathf.Pow(Wander(t, 2.9f, 0.33f), 2f);
                l[i] = leavesL.Run(0.5f * shared + a) * gustL * 0.35f + airL.Run(shared + a * 0.3f) * 1.4f;
                r[i] = leavesR.Run(0.5f * shared + b) * gustR * 0.35f + airR.Run(shared + b * 0.3f) * 1.4f;
            }
            return Loop(l, r, BedRate);
        }

        /// <summary>Ancient Ruins: dry desert wind with a hollow whistle and fine sand hiss.</summary>
        public static float[][] RuinsBed()
        {
            int n = BedLength;
            var l = new float[n]; var r = new float[n];
            var rng = new System.Random(2002);
            var lowL = new LowPass(420f, BedRate); var lowR = new LowPass(420f, BedRate);
            var hissL = new BandPass(3000f, 9000f, BedRate); var hissR = new BandPass(3000f, 9000f, BedRate);
            var whistle = new Resonator(640f, 0.04f, BedRate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)BedRate;
                float shared = N(rng), a = N(rng), b = N(rng);
                float gust = 0.3f + 0.7f * Wander(t, 0.4f, 0.28f);
                float w = whistle.Run(shared) * Mathf.Pow(Wander(t, 5.1f, 0.21f), 3f) * 0.6f;
                float hissAmt = 0.08f + 0.12f * gust;
                l[i] = lowL.Run(shared + 0.4f * a) * gust * 1.6f + hissL.Run(a) * hissAmt + w * 0.8f;
                r[i] = lowR.Run(shared + 0.4f * b) * gust * 1.6f + hissR.Run(b) * hissAmt + w * 0.6f;
            }
            return Loop(l, r, BedRate);
        }

        /// <summary>Crystal Sanctuary: high airy wind over a soft shimmering crystal drone.</summary>
        public static float[][] SanctuaryBed()
        {
            int n = BedLength;
            var l = new float[n]; var r = new float[n];
            var rng = new System.Random(3003);
            var airL = new BandPass(400f, 2500f, BedRate); var airR = new BandPass(400f, 2500f, BedRate);
            // A-major-ish open chord; each partial beats slowly against a detuned twin (shimmer).
            float[] f = { 220f, 329.63f, 440f, 554.37f, 659.25f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)BedRate;
                float a = N(rng), b = N(rng), shared = N(rng);
                float drone = 0f, droneR = 0f;
                for (int k = 0; k < f.Length; k++)
                {
                    float amp = (0.16f / (1f + k * 0.4f)) * (0.55f + 0.45f * Wander(t, k * 1.7f, 0.18f));
                    drone += amp * (Mathf.Sin(2f * Mathf.PI * f[k] * t) + Mathf.Sin(2f * Mathf.PI * (f[k] + 0.37f + k * 0.11f) * t));
                    droneR += amp * (Mathf.Sin(2f * Mathf.PI * f[k] * t + 1.1f) + Mathf.Sin(2f * Mathf.PI * (f[k] - 0.29f - k * 0.13f) * t));
                }
                float gust = 0.35f + 0.65f * Wander(t, 3.3f, 0.3f);
                l[i] = airL.Run(0.5f * shared + a) * gust * 0.5f + drone * 0.35f;
                r[i] = airR.Run(0.5f * shared + b) * gust * 0.5f + droneR * 0.35f;
            }
            return Loop(l, r, BedRate);
        }

        /// <summary>Gentle high-altitude breeze: menu and Training Isle.</summary>
        public static float[][] SkyBed()
        {
            int n = BedLength;
            var l = new float[n]; var r = new float[n];
            var rng = new System.Random(4004);
            var airL = new LowPass(650f, BedRate); var airR = new LowPass(650f, BedRate);
            var topL = new BandPass(1500f, 5000f, BedRate); var topR = new BandPass(1500f, 5000f, BedRate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)BedRate;
                float shared = N(rng), a = N(rng), b = N(rng);
                float gust = 0.3f + 0.7f * Wander(t, 0.9f, 0.25f);
                l[i] = airL.Run(shared + 0.5f * a) * gust + topL.Run(a) * 0.06f * gust;
                r[i] = airR.Run(shared + 0.5f * b) * gust + topR.Run(b) * 0.06f * gust;
            }
            return Loop(l, r, BedRate);
        }

        /// <summary>Strong side wind (WindStream causeways), mono loop played at the wind's place.</summary>
        public static float[] WindLoop()
        {
            var lr = WindyBed(5005, 520f, 0.5f, 0.1f);
            return lr[0];
        }

        /// <summary>Blowing sand (Stage 2 sandstorm): gritty, hissy, gusty mono loop.</summary>
        public static float[] SandstormLoop()
        {
            var lr = WindyBed(6006, 380f, 0.7f, 0.35f);
            return lr[0];
        }

        static float[][] WindyBed(int seed, float lowCut, float speed, float grit)
        {
            int n = BedLength;
            var l = new float[n]; var r = new float[n];
            var rng = new System.Random(seed);
            var low = new LowPass(lowCut, BedRate);
            var hiss = new BandPass(2000f, 8000f, BedRate);
            var howl = new Resonator(lowCut * 1.6f, 0.08f, BedRate);
            float grain = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)BedRate;
                float x = N(rng);
                float gust = 0.45f + 0.55f * Wander(t, seed * 0.001f, speed);
                if (rng.NextDouble() < 0.02) grain = (float)rng.NextDouble();
                grain *= 0.995f;
                float s = low.Run(x) * 1.8f * gust + howl.Run(x) * 0.25f * gust * gust + hiss.Run(x) * (0.1f + grit * grain) * gust;
                l[i] = s; r[i] = s;
            }
            return Loop(l, r, BedRate);
        }

        // ------------------------------------------------------------------ spots (mono one-shots)

        /// <summary>Little songbird phrase: a few FM chirps (variants change the tune).</summary>
        public static float[] Bird(int variant)
        {
            var rng = new System.Random(7000 + variant);
            int notes = 2 + rng.Next(4);
            float gap = 0.06f + (float)rng.NextDouble() * 0.08f;
            float noteLen = 0.07f + (float)rng.NextDouble() * 0.06f;
            float baseF = 2600f + (float)rng.NextDouble() * 1600f;
            var s = new float[Mathf.CeilToInt(Rate * (notes * (noteLen + gap) + 0.1f))];
            for (int k = 0; k < notes; k++)
            {
                float start = k * (noteLen + gap);
                float f0 = baseF * (1f + (float)(rng.NextDouble() - 0.5) * 0.35f);
                float sweep = (float)(rng.NextDouble() - 0.4) * 1800f;
                float phase = 0f;
                for (int i = (int)(start * Rate); i < (int)((start + noteLen) * Rate) && i < s.Length; i++)
                {
                    float t = i / (float)Rate - start, u = t / noteLen;
                    float f = f0 + sweep * u + 120f * Mathf.Sin(2f * Mathf.PI * 38f * t);
                    phase += 2f * Mathf.PI * f / Rate;
                    float env = Mathf.Sin(Mathf.PI * u);
                    s[i] += (Mathf.Sin(phase) + 0.15f * Mathf.Sin(phase * 2f)) * env * env;
                }
            }
            return Finish(s, 0.5f);
        }

        /// <summary>A gust running through nearby leaves.</summary>
        public static float[] Leaves(int variant)
        {
            var rng = new System.Random(7100 + variant);
            float dur = 1.6f + variant * 0.3f;
            var s = new float[Mathf.CeilToInt(Rate * dur)];
            var band = new BandPass(1200f, 7000f, Rate);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, u = t / dur;
                float env = Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.7f));
                float flutter = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * (11f + variant * 3f) * t);
                s[i] = band.Run(N(rng)) * env * flutter;
            }
            return Finish(s, 0.45f);
        }

        /// <summary>A stone shifting somewhere in the ruins: knock and its echo off old walls.</summary>
        public static float[] StoneKnock(int variant)
        {
            var rng = new System.Random(7200 + variant);
            float dur = 1.4f;
            var dry = new float[Mathf.CeilToInt(Rate * dur)];
            var lp = new LowPass(1400f, Rate);
            float f = 120f + variant * 25f;
            for (int i = 0; i < (int)(0.25f * Rate); i++)
            {
                float t = i / (float)Rate;
                dry[i] = (Mathf.Sin(2f * Mathf.PI * f * t) * 0.8f + lp.Run(N(rng)) * 1.2f) * Mathf.Exp(-t * 22f);
            }
            var s = new float[dry.Length];
            float delay = 0.17f + variant * 0.03f;
            for (int e = 0; e < 4; e++)
            {
                int off = (int)(e * delay * Rate);
                float g = Mathf.Pow(0.42f, e);
                for (int i = 0; i + off < s.Length; i++) s[i + off] += dry[i] * g;
            }
            var soft = new LowPass(2200f, Rate);
            for (int i = 0; i < s.Length; i++) s[i] = soft.Run(s[i]);
            return Finish(s, 0.45f);
        }

        /// <summary>Wind finding a gap in the ruins: a hollow whistle swelling and fading.</summary>
        public static float[] Whistle(int variant)
        {
            var rng = new System.Random(7300 + variant);
            float dur = 3.2f;
            var s = new float[Mathf.CeilToInt(Rate * dur)];
            float f0 = 560f + variant * 140f;
            for (int i = 0; i < s.Length; i++) s[i] = N(rng);
            // state-variable band-pass whose centre glides slowly (a fixed Resonator can't glide)
            var outp = new float[s.Length];
            float low = 0f, band = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, u = t / dur;
                float fc = f0 * (1f + 0.08f * Mathf.Sin(u * Mathf.PI * 2f));
                float ff = 2f * Mathf.Sin(Mathf.PI * fc / Rate);
                low += ff * band;
                float high = s[i] - low - 0.025f * band;
                band += ff * high;
                outp[i] = band * Mathf.Pow(Mathf.Sin(Mathf.PI * u), 2f);
            }
            return Finish(outp, 0.35f);
        }

        /// <summary>Sand trickling off a ledge.</summary>
        public static float[] Trickle(int variant)
        {
            var rng = new System.Random(7400 + variant);
            float dur = 2f;
            var s = new float[Mathf.CeilToInt(Rate * dur)];
            var band = new BandPass(1500f, 7000f, Rate);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, u = t / dur;
                float dens = Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.6f));
                float g = rng.NextDouble() < 0.08 * dens ? N(rng) : 0f;
                s[i] = band.Run(g * 3f + N(rng) * 0.08f * dens) * dens;
            }
            return Finish(s, 0.35f);
        }

        /// <summary>A crystal chiming on its own: one pentatonic bell note with inharmonic shimmer.</summary>
        public static float[] Chime(int variant)
        {
            float[] scale = { 880f, 987.77f, 1108.73f, 1318.51f, 1479.98f, 1760f };
            float f = scale[variant % scale.Length];
            float dur = 3f;
            var s = new float[Mathf.CeilToInt(Rate * dur)];
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t * 400f) * Mathf.Exp(-t * 1.6f);
                s[i] = (Mathf.Sin(2f * Mathf.PI * f * t) + 0.45f * Mathf.Sin(2f * Mathf.PI * f * 2.76f * t) * Mathf.Exp(-t * 2f)
                        + 0.25f * Mathf.Sin(2f * Mathf.PI * f * 5.4f * t) * Mathf.Exp(-t * 4f)) * env
                     * (1f + 0.15f * Mathf.Sin(2f * Mathf.PI * 4.5f * t));
            }
            return Finish(s, 0.4f);
        }

        /// <summary>Distant thunder: a crack softened by distance rolling into a long low rumble.</summary>
        public static float[] Thunder(int variant)
        {
            var rng = new System.Random(7500 + variant);
            float dur = 4.5f + variant * 0.6f;
            var s = new float[Mathf.CeilToInt(Rate * dur)];
            var rumble = new LowPass(140f, Rate);
            var body = new LowPass(500f, Rate);
            var crack = new BandPass(400f, 2500f, Rate);
            float roll = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, u = t / dur;
                if (rng.NextDouble() < 0.0004) roll = 0.6f + (float)rng.NextDouble() * 0.6f; // rolling bursts
                roll *= 0.99993f;
                float x = N(rng);
                float env = Mathf.Clamp01(t / 0.15f) * Mathf.Pow(1f - u, 1.6f);
                s[i] = rumble.Run(x) * 6f * env * (0.5f + roll)
                     + body.Run(x) * 0.8f * env * Mathf.Exp(-t * 1.2f)
                     + crack.Run(x) * 0.35f * Mathf.Exp(-t * 6f) * Mathf.Clamp01(t / 0.02f);
            }
            return Finish(s, 0.8f);
        }
    }
}
