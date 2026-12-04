using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Procedural sound effects (the project's own work, no licences), built from physical recipes rather
    /// than tones: impacts are sums of a material's decaying vibration modes (stone, wood, iron, glass…)
    /// struck by a short noise "contact"; stone grinding is stick-slip friction ringing the stone; creaks are
    /// slowing / speeding pulse trains through wood resonances; leaves, sand, debris and shards are many tiny
    /// grains; air is noise through a moving band-pass. Each "variant" seed gives a different take.
    /// </summary>
    public static class SfxSynth
    {
        public const int Rate = AudioSynth.Rate;

        // ================================================================== core helpers

        static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(Rate * seconds)];
        static float Noise(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);
        static float Range(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
        static float Env(float t, float attack, float decay) => Mathf.Clamp01(t / Mathf.Max(0.0001f, attack)) * Mathf.Exp(-t * decay);

        /// <summary>Smooth window over [0, dur]: rises over attack, falls over release.</summary>
        static float Window(float t, float dur, float attack, float release)
        {
            if (t < 0f || t > dur) return 0f;
            float a = attack > 0f ? Mathf.SmoothStep(0f, 1f, t / attack) : 1f;
            float r = release > 0f ? Mathf.SmoothStep(0f, 1f, (dur - t) / release) : 1f;
            return Mathf.Min(a, r);
        }

        /// <summary>
        /// Scales to a peak and adds 2 ms fades so clips never click. <paramref name="drive"/> &gt; 1 rounds the
        /// sharpest transient off (soft saturation), so short knocks carry more body at the same peak.
        /// </summary>
        static float[] Finish(float[] s, float peak, float drive = 1f)
        {
            float max = 0.0001f;
            foreach (var v in s) max = Mathf.Max(max, Mathf.Abs(v));
            if (drive > 1f)
            {
                float norm = 1f / (float)System.Math.Tanh(drive);
                for (int i = 0; i < s.Length; i++) s[i] = (float)System.Math.Tanh(drive * s[i] / max) * norm;
                max = 1f;
            }
            float k = peak / max;
            int fade = Rate / 500;
            for (int i = 0; i < s.Length; i++)
            {
                float f = Mathf.Min(1f, Mathf.Min(i, s.Length - 1 - i) / (float)fade);
                s[i] *= k * f;
            }
            return s;
        }

        struct LowPass
        {
            float y; readonly float a;
            public LowPass(float cutoff) { y = 0f; a = 1f - Mathf.Exp(-2f * Mathf.PI * Mathf.Min(cutoff, Rate * 0.45f) / Rate); }
            public float Run(float x) { y += (x - y) * a; return y; }
        }

        struct BandPass
        {
            LowPass hi, lo;
            public BandPass(float low, float high) { hi = new LowPass(high); lo = new LowPass(low); }
            public float Run(float x) => hi.Run(x) - lo.Run(x);
        }

        /// <summary>
        /// Two-pole resonator (one vibration mode). Pulse-driven it rings with peak ≈ 1 per unit pulse;
        /// noise-driven (<paramref name="forNoise"/>) its output is scaled so long rings don't swamp the mix.
        /// </summary>
        struct Reso
        {
            float y1, y2, x1, x2; readonly float c1, c2, g;
            public Reso(float freq, float decay, bool forNoise = false)
            {
                freq = Mathf.Min(freq, Rate * 0.45f);
                float n = Mathf.Max(0.0015f, decay) * Rate / 6.9f;  // samples to -60 dB / 6.9
                float r = Mathf.Exp(-1f / n);
                c1 = 2f * r * Mathf.Cos(2f * Mathf.PI * freq / Rate); c2 = -r * r;
                g = 0.5f / (forNoise ? Mathf.Sqrt(n) : 1f);
                y1 = y2 = x1 = x2 = 0f;
            }
            public float Run(float x) { float y = g * (x - x2) + c1 * y1 + c2 * y2; x2 = x1; x1 = x; y2 = y1; y1 = y; return y; }
        }

        /// <summary>Chamberlin state-variable filter: a band-pass whose centre can move every sample.</summary>
        struct Svf
        {
            float low, band;
            public float Band(float x, float freq, float damping)
            {
                float f = 2f * Mathf.Sin(Mathf.PI * Mathf.Clamp(freq, 20f, 7000f) / Rate);
                low += f * band;
                float high = x - low - damping * band;
                band += f * high;
                return band;
            }
        }

        // ================================================================== materials & building blocks

        /// <summary>Vibration modes of a material: (frequency ratio, seconds to -60 dB, amplitude).</summary>
        static readonly (float r, float d, float a)[] Stone   = { (1f, 0.09f, 1f), (1.58f, 0.07f, 0.7f), (2.37f, 0.05f, 0.5f), (3.1f, 0.04f, 0.35f), (4.21f, 0.03f, 0.22f) };
        static readonly (float r, float d, float a)[] Slab    = { (1f, 0.35f, 1f), (1.55f, 0.25f, 0.6f), (2.31f, 0.18f, 0.45f), (3.4f, 0.12f, 0.3f), (4.6f, 0.08f, 0.2f) };
        static readonly (float r, float d, float a)[] Wood    = { (1f, 0.16f, 1f), (2.31f, 0.1f, 0.55f), (3.62f, 0.07f, 0.35f), (5.1f, 0.04f, 0.2f) };
        static readonly (float r, float d, float a)[] Iron    = { (1f, 0.9f, 1f), (2.76f, 0.6f, 0.6f), (5.4f, 0.35f, 0.4f), (8.93f, 0.18f, 0.25f) };
        static readonly (float r, float d, float a)[] Glass   = { (1f, 0.5f, 1f), (2.32f, 0.32f, 0.55f), (4.25f, 0.18f, 0.35f), (6.63f, 0.1f, 0.2f) };
        static readonly (float r, float d, float a)[] Litho   = { (1f, 1.3f, 1f), (2.92f, 0.45f, 0.35f), (5.6f, 0.18f, 0.15f) }; // tuned stone bar
        static readonly (float r, float d, float a)[] Fungus  = { (1f, 0.28f, 1f), (1.6f, 0.12f, 0.35f), (2.4f, 0.06f, 0.15f) };

        /// <summary>A strike: the material's modes on <paramref name="f0"/>, plus a contact click whose brightness is the hardness.</summary>
        static void Impact(float[] s, float t0, (float r, float d, float a)[] modes, float f0, float amp, System.Random rng,
            float decayScale = 1f, float click = 0.5f, float hardness = 4000f)
        {
            int start = Mathf.Max(0, (int)(t0 * Rate));
            float longest = 0f;
            foreach (var m in modes) longest = Mathf.Max(longest, m.d * decayScale);
            int n = Mathf.Min(s.Length - start, (int)((longest + 0.02f) * Rate));
            var lp = new LowPass(hardness);
            var ph = new float[modes.Length];
            for (int k = 0; k < ph.Length; k++) ph[k] = Range(rng, 0f, 6.28f) * 0.15f;
            float detune = Range(rng, 0.985f, 1.015f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, v = 0f;
                for (int k = 0; k < modes.Length; k++)
                {
                    float f = f0 * modes[k].r * detune;
                    if (f > Rate * 0.45f) continue;
                    v += modes[k].a * Mathf.Sin(2f * Mathf.PI * f * t + ph[k]) * Mathf.Exp(-6.9f * t / (modes[k].d * decayScale));
                }
                float contact = lp.Run(Noise(rng)) * Mathf.Exp(-t * 900f) * click * 3f;
                s[start + i] += (v * Mathf.Min(1f, t / 0.0008f) + contact) * amp;
            }
        }

        /// <summary>Body-weight thump: a falling low tone with a muffled noise pressure wave.</summary>
        static void Thump(float[] s, float t0, float fFrom, float fTo, float decay, float amp, System.Random rng, float noise = 0.6f)
        {
            int start = Mathf.Max(0, (int)(t0 * Rate));
            int n = Mathf.Min(s.Length - start, (int)(7f / decay * Rate));
            var lp = new LowPass(320f);
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                phase += 2f * Mathf.PI * Mathf.Lerp(fTo, fFrom, Mathf.Exp(-t * 22f)) / Rate;
                s[start + i] += (Mathf.Sin(phase) + lp.Run(Noise(rng)) * noise * 3f) * Env(t, 0.003f, decay) * amp;
            }
        }

        /// <summary>Band of noise with a smooth window (breath, hiss, dust).</summary>
        static void Hiss(float[] s, float t0, float dur, float low, float high, float amp, System.Random rng, float attack = 0.01f, float release = 0.1f)
        {
            int start = Mathf.Max(0, (int)(t0 * Rate));
            int n = Mathf.Min(s.Length - start, (int)(dur * Rate));
            var bp = new BandPass(low, high);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                s[start + i] += bp.Run(Noise(rng)) * Window(t, dur, attack, release) * amp;
            }
        }

        /// <summary>
        /// Many tiny grains (leaves, sand, gravel, dust): each a short burst rung through one random resonance.
        /// <paramref name="density"/> is grains per second at the window's peak.
        /// </summary>
        static void Grains(float[] s, float t0, float dur, float density, float fLow, float fHigh, float amp, System.Random rng,
            float attack = 0.02f, float release = 0.1f, float ring = 0.006f)
        {
            int count = Mathf.CeilToInt(density * dur);
            for (int g = 0; g < count; g++)
            {
                float at = Range(rng, 0f, dur);
                float w = Window(at, dur, attack, release);
                if (rng.NextDouble() > w) continue;
                float f = Mathf.Exp(Range(rng, Mathf.Log(fLow), Mathf.Log(fHigh)));
                var reso = new Reso(f, ring * Range(rng, 0.6f, 1.6f));
                int start = (int)((t0 + at) * Rate), n = (int)((ring * 2.5f + 0.003f) * Rate);
                float a = amp * Mathf.Pow((float)rng.NextDouble(), 1.6f);
                int burst = Mathf.Max(1, (int)(Range(rng, 0.0005f, 0.002f) * Rate));
                for (int i = 0; i < n && start + i < s.Length; i++)
                    s[start + i] += reso.Run(i < burst ? Noise(rng) : 0f) * a;
            }
        }

        /// <summary>
        /// Stone (or metal) grinding: stick-slip pulses at an uneven rate, each one ringing the surface's
        /// resonances, over a rough noise floor.
        /// </summary>
        static void Grind(float[] s, float t0, float dur, float[] freqs, float amp, System.Random rng,
            float rateLow = 35f, float rateHigh = 110f, float attack = 0.05f, float release = 0.15f, float ringTime = 0.02f)
        {
            int start = Mathf.Max(0, (int)(t0 * Rate));
            int n = Mathf.Min(s.Length - start, (int)(dur * Rate));
            var res = new Reso[freqs.Length];
            var resN = new Reso[freqs.Length];
            for (int k = 0; k < freqs.Length; k++) { res[k] = new Reso(freqs[k], ringTime); resN[k] = new Reso(freqs[k] * 1.07f, ringTime * 0.6f, true); }
            float next = 0f, rate = Range(rng, rateLow, rateHigh), wander = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                wander += (Noise(rng) * 0.002f);
                wander = Mathf.Clamp(wander, -0.5f, 0.5f);
                float pulse = 0f;
                if (t >= next)
                {
                    pulse = Range(rng, 0.3f, 1f);
                    rate = Mathf.Clamp(rate * Range(rng, 0.85f, 1.18f), rateLow, rateHigh);
                    next = t + 1f / (rate * (1f + wander));
                }
                float x = Noise(rng), v = 0f;
                for (int k = 0; k < freqs.Length; k++) v += res[k].Run(pulse) * (1f / (k + 1)) + resN[k].Run(x) * 0.6f;
                s[start + i] += v * Window(t, dur, attack, release) * amp;
            }
        }

        /// <summary>Creak: a pulse train whose rate slides (slow = groan, fast = squeak) through wood formants.</summary>
        static void Creak(float[] s, float t0, float dur, float rateFrom, float rateTo, float[] formants, float amp, System.Random rng,
            float attack = 0.06f, float release = 0.12f)
        {
            int start = Mathf.Max(0, (int)(t0 * Rate));
            int n = Mathf.Min(s.Length - start, (int)(dur * Rate));
            var res = new Reso[formants.Length];
            for (int k = 0; k < formants.Length; k++) res[k] = new Reso(formants[k], 0.035f);
            float acc = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, k01 = t / dur;
                float rate = Mathf.Lerp(rateFrom, rateTo, k01) * (1f + 0.12f * Mathf.Sin(t * 13f + rateFrom));
                acc += rate / Rate;
                float pulse = 0f;
                if (acc >= 1f) { acc -= 1f; pulse = Range(rng, 0.6f, 1f); }
                float v = 0f;
                for (int k = 0; k < res.Length; k++) v += res[k].Run(pulse) * (k == 0 ? 1f : 0.6f);
                s[start + i] += v * Window(t, dur, attack, release) * amp;
            }
        }

        /// <summary>Air moving past: noise through a band-pass sweeping from <paramref name="fFrom"/> to <paramref name="fTo"/>.</summary>
        static void Whoosh(float[] s, float t0, float dur, float fFrom, float fTo, float amp, System.Random rng,
            float peakAt = 0.5f, float damping = 1.1f)
        {
            int start = Mathf.Max(0, (int)(t0 * Rate));
            int n = Mathf.Min(s.Length - start, (int)(dur * Rate));
            var a = new Svf(); var b = new Svf();
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, k = t / dur;
                float f = fFrom * Mathf.Pow(fTo / fFrom, k);
                float env = k < peakAt ? Mathf.SmoothStep(0f, 1f, k / peakAt) : Mathf.SmoothStep(0f, 1f, (1f - k) / (1f - peakAt));
                float x = Noise(rng);
                s[start + i] += (a.Band(x, f, damping) + 0.5f * b.Band(x, f * 1.9f, damping)) * env * amp;
            }
        }

        /// <summary>Low rumble (heavy things moving): low-passed noise with a slow, uneven swell.</summary>
        static void Rumble(float[] s, float t0, float dur, float cutoff, float amp, System.Random rng, float attack = 0.1f, float release = 0.3f)
        {
            int start = Mathf.Max(0, (int)(t0 * Rate));
            int n = Mathf.Min(s.Length - start, (int)(dur * Rate));
            var lp1 = new LowPass(cutoff); var lp2 = new LowPass(cutoff);
            float seed = Range(rng, 0f, 10f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float swell = 0.7f + 0.3f * Mathf.Sin(t * 7.1f + seed) * Mathf.Sin(t * 3.3f + seed * 2f);
                s[start + i] += lp2.Run(lp1.Run(Noise(rng))) * 6f * swell * Window(t, dur, attack, release) * amp;
            }
        }

        /// <summary>Scattered small strikes of a material (debris, pebbles, shards, ratchet teeth).</summary>
        static void Scatter(float[] s, float t0, float dur, int count, (float r, float d, float a)[] modes, float fLow, float fHigh,
            float amp, System.Random rng, float decayScale = 1f, bool thinning = true)
        {
            for (int k = 0; k < count; k++)
            {
                float u = (float)rng.NextDouble();
                float at = thinning ? dur * u * u : dur * u;     // thinning: most land early, stragglers later
                float f = Mathf.Exp(Range(rng, Mathf.Log(fLow), Mathf.Log(fHigh)));
                float a = amp * Range(0.25f, 1f, rng) * (thinning ? 1f - 0.6f * at / dur : 1f);
                Impact(s, t0 + at, modes, f, a, rng, decayScale * Range(rng, 0.6f, 1.2f), 0.6f, 6000f);
            }
        }

        static float Range(float a, float b, System.Random r) => Range(r, a, b);

        /// <summary>Makes a loop seamless: the extra tail (beyond <paramref name="seconds"/>) is cross-faded into the head.</summary>
        static float[] LoopOf(float[] s, float seconds)
        {
            int len = Mathf.RoundToInt(seconds * Rate), fade = s.Length - len;
            var o = new float[len];
            for (int i = 0; i < len; i++)
            {
                o[i] = s[i];
                if (i < fade)
                {
                    float k = i / (float)fade;
                    o[i] = s[i] * Mathf.Sin(k * Mathf.PI * 0.5f) + s[len + i] * Mathf.Cos(k * Mathf.PI * 0.5f);
                }
            }
            return o;
        }

        static readonly float[] WoodFormants = { 330f, 820f, 1750f };
        static readonly float[] StoneGrit = { 240f, 640f, 1500f, 3100f };

        // ================================================================== footsteps

        /// <summary>Grass: blades brushing (fine grains) over a soft heel press into soil.</summary>
        public static float[] StepGrass(int variant)
        {
            var r = new System.Random(100 + variant);
            var s = Buffer(0.26f);
            Thump(s, 0f, 110f, 60f, 32f, 0.35f, r, 1.2f);
            Grains(s, 0.004f, 0.18f, 900f, 2200f, 8000f, 0.35f, r, 0.015f, 0.12f, 0.004f);
            Hiss(s, 0f, 0.14f, 900f, 4000f, 0.25f, r, 0.008f, 0.1f);
            return Finish(s, 0.7f);
        }

        /// <summary>Stone: hard heel strike on a flagstone, a gritty scuff, then the toe.</summary>
        public static float[] StepStone(int variant)
        {
            var r = new System.Random(200 + variant);
            var s = Buffer(0.2f);
            float f0 = 360f + 35f * variant;
            Impact(s, 0f, Stone, f0, 0.8f, r, 0.8f, 0.9f, 7000f);
            Grains(s, 0.006f, 0.06f, 1200f, 1800f, 7000f, 0.12f, r, 0.005f, 0.04f, 0.002f);
            Impact(s, 0.045f + 0.008f * variant, Stone, f0 * 1.12f, 0.35f, r, 0.6f, 0.6f, 6000f);
            return Finish(s, 0.7f);
        }

        /// <summary>Wood: hollow plank knock with a short ring, toe tap, and now and then a little creak.</summary>
        public static float[] StepWood(int variant)
        {
            var r = new System.Random(300 + variant);
            var s = Buffer(0.3f);
            float f0 = 150f + 14f * variant;
            Impact(s, 0f, Wood, f0, 0.9f, r, 1f, 0.7f, 4500f);
            Impact(s, 0.05f, Wood, f0 * 1.07f, 0.4f, r, 0.8f, 0.5f, 4000f);
            if (variant % 2 == 1) Creak(s, 0.06f, 0.12f, 55f, 35f, WoodFormants, 0.05f, r, 0.03f, 0.06f);
            return Finish(s, 0.7f);
        }

        /// <summary>Sand: the foot sinks into dry grains — a dense crunch that settles.</summary>
        public static float[] StepSand(int variant)
        {
            var r = new System.Random(400 + variant);
            var s = Buffer(0.32f);
            Thump(s, 0f, 90f, 55f, 26f, 0.25f, r, 1.4f);
            Grains(s, 0f, 0.22f, 2600f, 900f, 5200f, 0.3f, r, 0.03f, 0.15f, 0.003f);
            Hiss(s, 0.005f, 0.2f, 600f, 3200f, 0.18f, r, 0.03f, 0.15f);
            return Finish(s, 0.6f);
        }

        /// <summary>Crystal / light bridges: a glassy heel tap that rings briefly.</summary>
        public static float[] StepCrystal(int variant)
        {
            var r = new System.Random(500 + variant);
            var s = Buffer(0.5f);
            Impact(s, 0f, Glass, 1650f * Mathf.Pow(1.0595f, variant * 3), 0.35f, r, 0.6f, 1f, 9000f);
            Thump(s, 0f, 140f, 90f, 40f, 0.25f, r, 0.4f);
            return Finish(s, 0.6f);
        }

        // ================================================================== jump / land

        /// <summary>Push-off: a gritty foot scuff and a cloth swish as the body lifts.</summary>
        public static float[] Jump(int variant)
        {
            var r = new System.Random(600 + variant);
            var s = Buffer(0.3f);
            Grains(s, 0f, 0.05f, 900f, 1200f, 6000f, 0.25f, r, 0.004f, 0.03f, 0.003f);
            Thump(s, 0f, 120f, 80f, 45f, 0.2f, r, 0.8f);
            Whoosh(s, 0.01f, 0.24f, 500f + 60f * variant, 2400f, 0.5f, r, 0.35f, 1.3f);
            return Finish(s, 0.6f);
        }

        /// <summary>Landing: body-weight thud, a scuff, a little dust and cloth settling.</summary>
        public static float[] Land(int variant)
        {
            var r = new System.Random(700 + variant);
            var s = Buffer(0.42f);
            Thump(s, 0f, 95f + 8f * variant, 48f, 14f, 0.9f, r, 0.9f);
            Grains(s, 0.008f, 0.16f, 1400f, 900f, 5000f, 0.22f, r, 0.01f, 0.12f, 0.004f);
            Whoosh(s, 0f, 0.18f, 1400f, 600f, 0.18f, r, 0.15f);
            return Finish(s, 0.8f);
        }

        // ================================================================== abilities

        /// <summary>
        /// Ember grows (up) or shrinks. Grow: air swells in, a stretching creak rises, and the bigger body
        /// settles with a heavy step. Shrink: air is drawn out, a quick high creak, a light little tap.
        /// </summary>
        public static float[] Size(bool up)
        {
            var r = new System.Random(up ? 801 : 802);
            var s = Buffer(0.95f);
            if (up)
            {
                Whoosh(s, 0f, 0.55f, 260f, 1600f, 0.55f, r, 0.7f, 0.9f);
                Creak(s, 0.04f, 0.4f, 22f, 70f, new[] { 260f, 640f, 1500f }, 0.12f, r, 0.08f, 0.1f);
                Grains(s, 0.02f, 0.4f, 240f, 1800f, 6000f, 0.12f, r, 0.1f, 0.15f, 0.004f);  // cloth stretching
                Thump(s, 0.42f, 85f, 42f, 9f, 1f, r, 1f);
                Grains(s, 0.43f, 0.3f, 500f, 700f, 3500f, 0.12f, r, 0.01f, 0.25f, 0.004f);   // dust
            }
            else
            {
                Whoosh(s, 0f, 0.42f, 2400f, 380f, 0.5f, r, 0.8f, 0.9f);
                Creak(s, 0.03f, 0.32f, 80f, 30f, new[] { 600f, 1400f, 3000f }, 0.09f, r, 0.05f, 0.08f);
                Grains(s, 0.02f, 0.32f, 260f, 2400f, 7000f, 0.1f, r, 0.08f, 0.1f, 0.003f);
                Impact(s, 0.4f, Wood, 520f, 0.2f, r, 0.4f, 0.6f, 6000f);                    // tiny feet land
            }
            return Finish(s, 0.7f);
        }

        /// <summary>Tide turns heavy: a deep stone-and-iron groan as the body densifies, then the ground takes the weight.</summary>
        public static float[] Heavy()
        {
            var r = new System.Random(811);
            var s = Buffer(1.25f);
            Creak(s, 0f, 0.36f, 26f, 9f, new[] { 110f, 250f, 520f, 950f }, 0.16f, r, 0.08f, 0.08f);
            Impact(s, 0.12f, Iron, 140f, 0.18f, r, 0.8f, 0.2f, 1500f);
            Thump(s, 0.32f, 70f, 30f, 5.5f, 1f, r, 1.2f);
            Impact(s, 0.32f, Slab, 72f, 0.45f, r, 1f, 0.8f, 1200f);
            Scatter(s, 0.34f, 0.6f, 9, Stone, 900f, 2600f, 0.07f, r, 0.6f);
            Grains(s, 0.33f, 0.5f, 400f, 500f, 2500f, 0.1f, r, 0.01f, 0.4f, 0.005f);
            return Finish(s, 0.8f);
        }

        /// <summary>Tide turns feather-light: air lifts under the body with a soft flutter, like a feather caught in a draught.</summary>
        public static float[] Light()
        {
            var r = new System.Random(812);
            var s = Buffer(0.9f);
            Whoosh(s, 0f, 0.75f, 420f, 3600f, 0.5f, r, 0.45f, 1.4f);
            int n = s.Length;
            var bp = new BandPass(1500f, 5500f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float flutter = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (24f - 10f * t) * t);
                s[i] += bp.Run(Noise(r)) * flutter * Window(t, 0.7f, 0.12f, 0.4f) * 0.35f;
            }
            Grains(s, 0.05f, 0.6f, 160f, 3000f, 8000f, 0.08f, r, 0.1f, 0.3f, 0.003f);
            return Finish(s, 0.6f);
        }

        /// <summary>Back to normal: a soft cloth puff and a light settle.</summary>
        public static float[] Normal()
        {
            var r = new System.Random(813);
            var s = Buffer(0.36f);
            Whoosh(s, 0f, 0.22f, 700f, 1300f, 0.45f, r, 0.3f, 1.2f);
            Hiss(s, 0f, 0.12f, 200f, 1400f, 0.4f, r, 0.004f, 0.1f);
            Thump(s, 0.05f, 110f, 70f, 28f, 0.35f, r, 0.6f);
            return Finish(s, 0.55f);
        }

        /// <summary>"No room to grow": a strained creak, then a dull bump of a head against stone.</summary>
        public static float[] Blocked()
        {
            var r = new System.Random(814);
            var s = Buffer(0.45f);
            Creak(s, 0f, 0.12f, 30f, 45f, WoodFormants, 0.08f, r, 0.02f, 0.03f);
            Impact(s, 0.1f, Stone, 150f, 0.8f, r, 1.4f, 0.4f, 1600f);
            Thump(s, 0.1f, 120f, 80f, 25f, 0.5f, r, 0.8f);
            Grains(s, 0.12f, 0.2f, 300f, 1200f, 4000f, 0.06f, r, 0.01f, 0.15f, 0.003f);
            return Finish(s, 0.9f, 2.5f);
        }

        // ================================================================== plates, solve, UI

        /// <summary>Pressure plates without their own size (seats, perches) use the medium stone button.</summary>
        public static float[] Plate(bool down) => StoneButton(1, down, 0);

        static readonly float[] StoneFormants = { 140f, 410f, 980f };

        /// <summary>A thick, slow bubble in molten stone: a low tone that rises as it pops, with a soft wet click.</summary>
        static void Bubble(float[] s, float t0, float f0, float dur, float amp, System.Random rng)
        {
            int start = Mathf.Max(0, (int)(t0 * Rate));
            int n = Mathf.Min(s.Length - start, (int)(dur * Rate));
            float phase = 0f;
            var lp = new LowPass(900f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, k = t / dur;
                phase += 2f * Mathf.PI * f0 * (1f + 1.4f * k * k) / Rate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 1.15f)) * (1f - 0.5f * k);
                float pop = k > 0.86f ? lp.Run(Noise(rng)) * (1f - k) * 18f : 0f;
                s[start + i] += (Mathf.Sin(phase) * env + pop) * amp;
            }
        }

        /// <summary>
        /// Lava-stone floor button. Size 0 small switch, 1 plate, 2 heavy plate: bigger stones sound lower and
        /// slower. Down: the thick cap squeezes into its socket (a slow stone groan over a gritty scrape), seats
        /// with a dull slab thud, and the molten seam under it burps a couple of slow bubbles and sizzles.
        /// Up: the stone drags itself back out and knocks against the rim.
        /// </summary>
        public static float[] StoneButton(int size, bool down, int variant)
        {
            size = Mathf.Clamp(size, 0, 2);
            var r = new System.Random((down ? 1201 : 1251) + size * 17 + variant * 101);
            float fs = new[] { 1.45f, 1f, 0.74f }[size];          // pitch: small stones ring higher
            float slow = new[] { 0.75f, 1f, 1.25f }[size];        // big stones take longer
            float[] grit = new float[StoneGrit.Length];
            for (int k = 0; k < grit.Length; k++) grit[k] = StoneGrit[k] * fs * Range(r, 0.94f, 1.06f);
            float[] form = new float[StoneFormants.Length];
            for (int k = 0; k < form.Length; k++) form[k] = StoneFormants[k] * fs * Range(r, 0.95f, 1.05f);

            if (down)
            {
                float squeeze = 0.34f * slow;
                var s = Buffer(squeeze + 1.0f);
                // the viscous drag: slow stick-slip groan that drags on as the cap sinks
                Creak(s, 0f, squeeze, 46f * fs, 17f * fs, form, 0.55f, r, 0.05f, 0.08f);
                Grind(s, 0.02f, squeeze * 0.9f, grit, 0.32f, r, 22f, 60f, 0.06f, 0.08f, 0.03f);
                Rumble(s, 0f, squeeze + 0.1f, 160f * fs, 0.25f, r, 0.08f, 0.12f);
                // seat: dull, heavy, slightly damped by the molten bed
                Impact(s, squeeze, Slab, 82f * fs, 0.85f, r, 0.55f, 0.45f, 1300f);
                Thump(s, squeeze, 74f * fs, 40f * fs, 12f, 0.6f, r, 0.7f);
                // the molten seam answers: two or three slow bubbles and a soft sizzle
                int bubbles = 2 + r.Next(2);
                for (int b = 0; b < bubbles; b++)
                    Bubble(s, squeeze + 0.06f + b * Range(r, 0.09f, 0.16f) * slow, Range(r, 130f, 230f) * fs, Range(r, 0.07f, 0.12f) * slow, 0.16f - b * 0.03f, r);
                Hiss(s, squeeze + 0.03f, 0.55f * slow, 1800f, 6500f, 0.05f, r, 0.03f, 0.4f);
                Grains(s, squeeze, 0.3f, 220f, 700f, 2600f, 0.05f, r, 0.01f, 0.22f, 0.004f);
                return Finish(s, 0.8f, 1.4f);
            }
            else
            {
                float drag = 0.42f * slow;
                var s = Buffer(drag + 0.5f);
                // the cap pulls itself back out of the sticky bed: a suck, then a rising groan
                Bubble(s, 0f, 110f * fs, 0.1f * slow, 0.12f, r);
                Creak(s, 0.04f, drag, 15f * fs, 38f * fs, form, 0.42f, r, 0.1f, 0.1f);
                Grind(s, 0.06f, drag * 0.85f, grit, 0.22f, r, 28f, 75f, 0.1f, 0.1f, 0.025f);
                Impact(s, drag + 0.02f, Stone, 190f * fs, 0.4f, r, 0.9f, 0.5f, 3200f);
                return Finish(s, 0.62f, 1.5f);
            }
        }

        /// <summary>Someone too light stands on a heavy button: the stone shifts a hair in its bed and gives up.</summary>
        public static float[] StoneButtonNudge(int variant)
        {
            var r = new System.Random(1301 + variant * 31);
            var s = Buffer(0.45f);
            float[] form = { 150f * Range(r, 0.95f, 1.05f), 430f, 1000f };
            Creak(s, 0f, 0.16f, 34f, 20f, form, 0.4f, r, 0.03f, 0.06f);
            Grind(s, 0f, 0.14f, StoneGrit, 0.16f, r, 25f, 60f, 0.03f, 0.05f);
            Impact(s, 0.15f, Stone, 150f, 0.25f, r, 0.8f, 0.4f, 2200f);
            Bubble(s, 0.2f, Range(r, 150f, 200f), 0.08f, 0.08f, r);
            return Finish(s, 0.5f, 1.3f);
        }

        /// <summary>A kid's foot touches the hot lava-stone: a short soft sizzle with a tiny wet pop under it.</summary>
        public static float[] FootSizzle(int variant)
        {
            var r = new System.Random(1351 + variant * 37);
            var s = Buffer(0.5f);
            Hiss(s, 0f, Range(r, 0.3f, 0.4f), 2400f, 7500f, 0.32f, r, 0.008f, 0.3f);
            Grains(s, 0.01f, 0.28f, 90f, 2500f, 6000f, 0.12f, r, 0.005f, 0.2f, 0.002f);
            Bubble(s, Range(r, 0.02f, 0.07f), Range(r, 220f, 320f), 0.06f, 0.1f, r);
            return Finish(s, 0.6f, 1.2f);
        }

        /// <summary>The button seats under a kid's feet: embers crackle out of the seam (small bright ticks and a hiss).</summary>
        public static float[] FootSpark(int variant)
        {
            var r = new System.Random(1371 + variant * 41);
            var s = Buffer(0.8f);
            Scatter(s, 0f, 0.45f, 9 + r.Next(4), Glass, 2600f, 6200f, 0.16f, r, 0.35f);
            Grains(s, 0f, 0.5f, 160f, 3000f, 8000f, 0.1f, r, 0.003f, 0.35f, 0.0015f);
            Hiss(s, 0.02f, 0.5f, 3000f, 9000f, 0.12f, r, 0.01f, 0.4f);
            return Finish(s, 0.6f, 1.4f);
        }

        /// <summary>Puzzle solved: a mechanism clunks home and tuned stones ring out a rising chord.</summary>
        public static float[] PuzzleSolve()
        {
            var r = new System.Random(920);
            var s = Buffer(1.8f);
            Impact(s, 0f, Slab, 110f, 0.4f, r, 0.6f, 0.5f, 1500f);
            float[] notes = { 783.99f, 987.77f, 1174.66f, 1567.98f };
            for (int k = 0; k < notes.Length; k++)
                Impact(s, 0.05f + k * 0.085f, Litho, notes[k], 0.5f - 0.05f * k, r, 1f, 0.35f, 6000f);
            Grains(s, 0.35f, 1f, 60f, 4000f, 9000f, 0.06f, r, 0.1f, 0.6f, 0.05f);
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

        /// <summary>Menu / HUD button: a small, clean wooden tick.</summary>
        public static float[] UiClick()
        {
            var r = new System.Random(930);
            var s = Buffer(0.09f);
            Impact(s, 0f, Wood, 1250f, 0.8f, r, 0.18f, 0.8f, 8000f);
            return Finish(s, 0.9f, 3f);
        }

        /// <summary>Collecting a sky crystal: a bright glass ping, its fifth, and a few sparkles.</summary>
        public static float[] Pickup()
        {
            var r = new System.Random(931);
            var s = Buffer(1.1f);
            Impact(s, 0f, Glass, 2093f, 0.7f, r, 1.6f, 0.6f, 9000f);
            Impact(s, 0.07f, Glass, 3136f, 0.45f, r, 1.4f, 0.4f, 9000f);
            Scatter(s, 0.05f, 0.5f, 7, Glass, 3500f, 6500f, 0.08f, r, 0.5f);
            return Finish(s, 0.6f);
        }

        // ================================================================== gates

        /// <summary>Gate unlock: an iron bolt grinds back, the lock drops with a heavy clunk, grit trickles from the seam.</summary>
        public static float[] DoorUnlock()
        {
            var r = new System.Random(940);
            var s = Buffer(1.1f);
            Grind(s, 0f, 0.36f, new[] { 850f, 2100f, 3900f }, 0.35f, r, 70f, 160f, 0.04f, 0.05f, 0.03f);
            Impact(s, 0.36f, Iron, 165f, 0.7f, r, 0.8f, 0.8f, 2500f);
            Thump(s, 0.36f, 75f, 40f, 10f, 0.6f, r, 0.8f);
            Scatter(s, 0.4f, 0.6f, 10, Stone, 1200f, 3500f, 0.06f, r, 0.5f);
            Grains(s, 0.4f, 0.6f, 350f, 1500f, 5000f, 0.06f, r, 0.05f, 0.4f, 0.003f);
            return Finish(s, 0.75f);
        }

        /// <summary>Stone gate leaves swinging: a long heavy grind over a low rumble, with loose pebbles.</summary>
        public static float[] DoorRumble()
        {
            var r = new System.Random(941);
            var s = Buffer(2.1f);
            Rumble(s, 0f, 2.05f, 140f, 0.7f, r, 0.15f, 0.5f);
            Grind(s, 0f, 2.0f, StoneGrit, 0.45f, r, 25f, 80f, 0.2f, 0.5f);
            Scatter(s, 0.2f, 1.6f, 8, Stone, 900f, 2800f, 0.05f, r, 0.6f, false);
            return Finish(s, 0.7f);
        }

        /// <summary>A stone slab slams home: a deep boom, the slab's ring, and debris settling.</summary>
        public static float[] DoorThud()
        {
            var r = new System.Random(942);
            var s = Buffer(1.3f);
            Thump(s, 0f, 60f, 32f, 4.5f, 1f, r, 1.3f);
            Impact(s, 0f, Slab, 82f, 0.8f, r, 1.2f, 1f, 2500f);
            Scatter(s, 0.03f, 0.9f, 16, Stone, 700f, 3000f, 0.1f, r, 0.6f);
            Grains(s, 0.02f, 0.8f, 600f, 600f, 3500f, 0.1f, r, 0.01f, 0.6f, 0.004f);
            return Finish(s, 0.8f);
        }

        // ================================================================== rune glyphs, mirrors, mushrooms, sand

        /// <summary>Stepping on / off the glyph reader: the pedestal shifts in its socket.</summary>
        public static float[] GlyphReader()
        {
            var r = new System.Random(950);
            var s = Buffer(0.4f);
            Grind(s, 0f, 0.08f, StoneGrit, 0.35f, r, 60f, 120f, 0.01f, 0.03f);
            Impact(s, 0.06f, Stone, 260f, 0.7f, r, 1.3f, 0.6f, 3000f);
            return Finish(s, 0.85f, 1.8f);
        }

        /// <summary>A right glyph: a tuned rune stone rings.</summary>
        public static float[] GlyphRight()
        {
            var r = new System.Random(951);
            var s = Buffer(1.2f);
            Impact(s, 0f, Stone, 300f, 0.3f, r, 0.8f, 0.5f, 3000f);
            Impact(s, 0.01f, Litho, 1318.5f, 0.6f, r, 0.9f, 0.3f, 6000f);
            return Finish(s, 0.55f);
        }

        /// <summary>A wrong glyph: the stones clunk back down and grit crumbles.</summary>
        public static float[] GlyphWrong()
        {
            var r = new System.Random(952);
            var s = Buffer(0.7f);
            Impact(s, 0f, Stone, 190f, 0.8f, r, 1.4f, 0.5f, 2000f);
            Impact(s, 0.13f, Stone, 140f, 0.7f, r, 1.6f, 0.5f, 1800f);
            Grains(s, 0.15f, 0.4f, 400f, 700f, 3000f, 0.1f, r, 0.01f, 0.3f, 0.004f);
            return Finish(s, 0.85f, 1.8f);
        }

        /// <summary>A mirror pillar turns a quarter: stone grinds on its pivot past ratchet teeth and stops with a clunk.</summary>
        public static float[] MirrorTurn()
        {
            var r = new System.Random(953);
            var s = Buffer(1f);
            Grind(s, 0f, 0.78f, StoneGrit, 0.4f, r, 30f, 70f, 0.06f, 0.08f);
            for (int k = 0; k < 7; k++) Impact(s, 0.06f + k * 0.1f, Iron, 1900f + 80f * (k % 2), 0.12f, r, 0.07f, 0.8f, 8000f);
            Impact(s, 0.8f, Slab, 130f, 0.6f, r, 0.6f, 0.6f, 2000f);
            return Finish(s, 0.6f);
        }

        /// <summary>A giant mushroom cap is slammed: a rubbery boing, a soft squish and a spore puff.</summary>
        public static float[] MushroomSlam()
        {
            var r = new System.Random(954);
            var s = Buffer(0.8f);
            int n = s.Length;
            float phase = 0f;
            var lp = new LowPass(700f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(70f, 135f, Mathf.Exp(-t * 9f)) * (1f + 0.06f * Mathf.Sin(2f * Mathf.PI * 9f * t) * Mathf.Exp(-t * 4f));
                phase += 2f * Mathf.PI * f / Rate;
                s[i] += Mathf.Sin(phase) * Env(t, 0.004f, 6.5f) * 0.9f
                      + lp.Run(Noise(r)) * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 32f * t)) * Env(t, 0.005f, 14f) * 1.4f;
            }
            Impact(s, 0f, Fungus, 210f, 0.4f, r, 1f, 0.3f, 1200f);
            Hiss(s, 0.04f, 0.4f, 1800f, 7000f, 0.15f, r, 0.03f, 0.3f);
            return Finish(s, 0.7f);
        }

        /// <summary>Sand cistern pump: a wooden plunger thunk, gulping air down the pipe, then sand blasts out.</summary>
        public static float[] SandPump()
        {
            var r = new System.Random(955);
            var s = Buffer(2f);
            Impact(s, 0f, Wood, 115f, 0.9f, r, 1.4f, 0.7f, 2500f);
            Thump(s, 0f, 90f, 50f, 12f, 0.5f, r, 0.8f);
            for (int k = 0; k < 6; k++)                                     // gulps travelling down the pipe
            {
                float at = 0.08f + k * 0.075f + Range(r, -0.01f, 0.01f);
                int start = (int)(at * Rate), len = (int)(0.06f * Rate);
                float f0 = Range(r, 260f, 420f), phase = 0f;
                for (int i = 0; i < len && start + i < s.Length; i++)
                {
                    float t = i / (float)Rate;
                    phase += 2f * Mathf.PI * f0 * (1f + 3f * t / 0.06f) / Rate;
                    s[start + i] += Mathf.Sin(phase) * Env(t, 0.004f, 50f) * 0.25f * (1f - k * 0.1f);
                }
            }
            Rumble(s, 0.55f, 1.3f, 160f, 0.8f, r, 0.03f, 0.9f);
            Hiss(s, 0.55f, 1.3f, 500f, 4500f, 0.5f, r, 0.02f, 1f);
            Grains(s, 0.55f, 1.3f, 2500f, 800f, 5000f, 0.25f, r, 0.02f, 1f, 0.003f);
            return Finish(s, 0.75f);
        }

        // ================================================================== sky-glass, light bridges

        /// <summary>Glass breaks: a sharp crack, then shards burst, bounce and tinkle to rest.</summary>
        public static float[] GlassShatter()
        {
            var r = new System.Random(960);
            var s = Buffer(1.3f);
            Hiss(s, 0f, 0.05f, 2500f, 9000f, 0.9f, r, 0.0005f, 0.045f);
            Impact(s, 0f, Glass, 1400f, 0.6f, r, 0.3f, 1f, 11000f);
            Scatter(s, 0.005f, 0.25f, 26, Glass, 2500f, 7500f, 0.35f, r, 0.35f);
            Scatter(s, 0.2f, 0.9f, 22, Glass, 3200f, 8000f, 0.15f, r, 0.25f);
            Grains(s, 0.01f, 0.5f, 900f, 3000f, 9000f, 0.12f, r, 0.005f, 0.4f, 0.004f);
            return Finish(s, 0.9f, 1.6f);
        }

        /// <summary>Sky-glass assembling: drifting shards gather faster and higher, then lock with a clear ring.</summary>
        public static float[] GlassAssemble()
        {
            var r = new System.Random(961);
            var s = Buffer(2.6f);
            for (int k = 0; k < 46; k++)
            {
                float u = Mathf.Sqrt((float)r.NextDouble());        // denser towards the end
                float at = u * 1.9f;
                float f = Mathf.Lerp(2200f, 5200f, u) * Range(r, 0.9f, 1.1f);
                Impact(s, at, Glass, f, 0.12f + 0.15f * u, r, 0.35f, 0.5f, 9000f);
            }
            Whoosh(s, 0.2f, 1.8f, 900f, 4200f, 0.12f, r, 0.85f, 1.5f);
            Impact(s, 1.95f, Glass, 1318.5f, 0.7f, r, 2.2f, 0.4f, 9000f);
            return Finish(s, 0.7f);
        }

        /// <summary>Sky-glass ready: a clean, slightly beating crystal ring.</summary>
        public static float[] GlassReady()
        {
            var r = new System.Random(962);
            var s = Buffer(2f);
            Impact(s, 0f, Glass, 1318.5f, 0.6f, r, 3f, 0.3f, 9000f);
            Impact(s, 0.004f, Glass, 1321.5f, 0.4f, r, 3f, 0.1f, 9000f);
            Impact(s, 0.09f, Glass, 1975.5f, 0.3f, r, 2.6f, 0.2f, 9000f);
            return Finish(s, 0.55f);
        }

        /// <summary>A shadow-bridge tile hardens: one small crystalline tick (the bridge varies its pitch).</summary>
        public static float[] BridgeHarden()
        {
            var r = new System.Random(963);
            var s = Buffer(0.28f);
            Impact(s, 0f, Glass, 2600f, 0.6f, r, 0.35f, 0.7f, 10000f);
            Grains(s, 0f, 0.04f, 500f, 4000f, 9000f, 0.08f, r, 0.002f, 0.03f, 0.002f);
            return Finish(s, 0.5f);
        }

        /// <summary>A light-bridge segment forms: a short swish of air, then the glassy segment sets with a tone.</summary>
        public static float[] SegmentForm()
        {
            var r = new System.Random(964);
            var s = Buffer(0.9f);
            Whoosh(s, 0f, 0.16f, 1200f, 3200f, 0.2f, r, 0.8f, 1.4f);
            Impact(s, 0.13f, Glass, 1046.5f, 0.6f, r, 1.4f, 0.4f, 9000f);
            Impact(s, 0.13f, Stone, 400f, 0.15f, r, 0.6f, 0.5f, 3000f);
            return Finish(s, 0.55f);
        }

        // ================================================================== vines & updrafts

        /// <summary>The vine seed bursts from its hollow: a woody pop and a rising swish through the air.</summary>
        public static float[] VineLaunch()
        {
            var r = new System.Random(970);
            var s = Buffer(0.9f);
            Hiss(s, 0f, 0.03f, 300f, 3000f, 0.9f, r, 0.001f, 0.025f);
            Impact(s, 0f, Wood, 520f, 0.7f, r, 0.6f, 0.8f, 5000f);
            Whoosh(s, 0.03f, 0.7f, 600f, 3400f, 0.45f, r, 0.35f, 1.3f);
            Grains(s, 0.03f, 0.5f, 300f, 2500f, 8000f, 0.08f, r, 0.05f, 0.3f, 0.003f);
            return Finish(s, 0.85f, 1.4f);
        }

        /// <summary>A vine bridge grows: living wood creaks and stretches while leaves rustle open along it.</summary>
        public static float[] VineGrow()
        {
            var r = new System.Random(971);
            var s = Buffer(2.8f);
            Creak(s, 0f, 1.1f, 12f, 40f, new[] { 260f, 680f, 1500f }, 0.18f, r, 0.15f, 0.25f);
            Creak(s, 0.9f, 1.2f, 30f, 14f, new[] { 300f, 760f, 1700f }, 0.15f, r, 0.15f, 0.4f);
            Grains(s, 0.1f, 2.5f, 900f, 1800f, 7000f, 0.2f, r, 0.3f, 0.8f, 0.004f);
            Rumble(s, 0f, 2.4f, 120f, 0.25f, r, 0.3f, 1f);
            return Finish(s, 0.7f);
        }

        /// <summary>A plank / leaf pops into place: a light wooden knock with a leafy flick.</summary>
        public static float[] VinePop()
        {
            var r = new System.Random(972);
            var s = Buffer(0.3f);
            Impact(s, 0f, Wood, 380f, 0.7f, r, 0.6f, 0.7f, 5000f);
            Grains(s, 0f, 0.1f, 1200f, 2500f, 8000f, 0.2f, r, 0.003f, 0.08f, 0.003f);
            return Finish(s, 0.55f);
        }

        /// <summary>Updraft switch: a stone key drops and pressurised air hisses out.</summary>
        public static float[] WakeLaunch()
        {
            var r = new System.Random(973);
            var s = Buffer(0.9f);
            Impact(s, 0f, Stone, 230f, 0.7f, r, 1.3f, 0.7f, 3000f);
            Hiss(s, 0.03f, 0.75f, 1800f, 7000f, 0.45f, r, 0.01f, 0.6f);
            Whoosh(s, 0.05f, 0.7f, 900f, 2600f, 0.25f, r, 0.2f, 1.2f);
            return Finish(s, 0.65f);
        }

        /// <summary>The vent shudders before it bursts: low rumble and rattling stones, building up.</summary>
        public static float[] WakeRumble()
        {
            var r = new System.Random(974);
            var s = Buffer(1f);
            Rumble(s, 0f, 0.95f, 110f, 1f, r, 0.6f, 0.15f);
            for (int k = 0; k < 18; k++)
            {
                float at = k * 0.045f + Range(r, 0f, 0.02f);
                Impact(s, at, Stone, Range(r, 500f, 1400f), 0.08f + 0.12f * at, r, 0.4f, 0.6f, 4000f);
            }
            return Finish(s, 0.7f);
        }

        /// <summary>The updraft roars up out of the vent, carrying leaves with it.</summary>
        public static float[] WakeWhoosh()
        {
            var r = new System.Random(975);
            var s = Buffer(2.4f);
            Whoosh(s, 0f, 2.3f, 220f, 1300f, 0.8f, r, 0.3f, 0.7f);
            Rumble(s, 0f, 2.2f, 180f, 0.5f, r, 0.1f, 1.2f);
            Grains(s, 0.2f, 1.8f, 700f, 1800f, 7000f, 0.12f, r, 0.3f, 0.9f, 0.004f);
            return Finish(s, 0.75f);
        }

        // ================================================================== sunseal waygate & sunstone stair (Stage 2)

        /// <summary>The sun-seed rolling along its stone rail (seamless loop; the waygate varies its pitch with speed).</summary>
        public static float[] StoneRoll()
        {
            var r = new System.Random(980);
            const float Loop = 2f;
            var s = Buffer(Loop + 0.3f);
            Rumble(s, 0f, s.Length / (float)Rate, 220f, 0.9f, r, 0f, 0f);
            Grind(s, 0f, s.Length / (float)Rate, new[] { 300f, 820f, 1900f }, 0.25f, r, 45f, 90f, 0f, 0f);
            for (int k = 0; k < 7; k++) Impact(s, k * (Loop / 6f) + 0.05f, Stone, 180f, 0.25f, r, 1f, 0.3f, 1500f);  // the seam turning over
            return Finish(LoopOf(s, Loop), 0.6f);
        }

        /// <summary>The waygate winch lets the cradle down: ratchet pawl clicks slowing, a rope creaking.</summary>
        public static float[] SunsealWinch()
        {
            var r = new System.Random(981);
            var s = Buffer(1.5f);
            float at = 0f, gap = 0.06f;
            while (at < 1.15f)
            {
                Impact(s, at, Iron, Range(r, 1700f, 2000f), 0.3f, r, 0.1f, 0.9f, 9000f);
                Impact(s, at, Wood, 240f, 0.15f, r, 0.4f, 0.3f, 2500f);
                at += gap; gap *= 1.12f;
            }
            Creak(s, 0.05f, 1.2f, 40f, 18f, WoodFormants, 0.08f, r, 0.1f, 0.3f);
            return Finish(s, 0.9f, 2.2f);
        }

        /// <summary>The sun-seed knocks against the rail (the waygate scales it by impact strength).</summary>
        public static float[] SunsealKnock()
        {
            var r = new System.Random(982);
            var s = Buffer(0.4f);
            Impact(s, 0f, Stone, 290f, 0.9f, r, 1.4f, 0.8f, 3500f);
            Thump(s, 0f, 110f, 70f, 30f, 0.3f, r, 0.6f);
            return Finish(s, 0.9f, 2.2f);
        }

        /// <summary>The waygate ignites: a deep whoomp of flaring light, crackle, and a warm hum swelling.</summary>
        public static float[] SunsealIgnite()
        {
            var r = new System.Random(983);
            var s = Buffer(2.2f);
            Thump(s, 0f, 70f, 38f, 3.5f, 0.9f, r, 1.5f);
            Whoosh(s, 0f, 0.5f, 300f, 1600f, 0.6f, r, 0.25f, 0.8f);
            Grains(s, 0.05f, 1.2f, 400f, 1500f, 6000f, 0.15f, r, 0.05f, 0.8f, 0.002f);
            int n = s.Length;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float hum = Mathf.Sin(2f * Mathf.PI * 110f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * 165.4f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * 220.6f * t);
                float trem = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 5.5f * t);
                s[i] += hum * trem * Window(t, 2.1f, 0.5f, 0.9f) * 0.12f;
            }
            return Finish(s, 0.75f);
        }

        /// <summary>The turntable rail swings round: a big stone grind that settles with a clunk.</summary>
        public static float[] SunsealTurn()
        {
            var r = new System.Random(984);
            var s = Buffer(1.3f);
            Rumble(s, 0f, 1f, 130f, 0.6f, r, 0.1f, 0.2f);
            Grind(s, 0f, 1f, StoneGrit, 0.45f, r, 25f, 60f, 0.12f, 0.15f);
            Impact(s, 0.98f, Slab, 105f, 0.8f, r, 0.8f, 0.7f, 2000f);
            return Finish(s, 0.9f, 1.4f);
        }

        /// <summary>A light lifts off the switch and flies to the stair top: a rising airy swish and two clear tones.</summary>
        public static float[] StairBeacon()
        {
            var r = new System.Random(985);
            var s = Buffer(1.5f);
            Whoosh(s, 0f, 1.1f, 700f, 3600f, 0.25f, r, 0.6f, 1.5f);
            Impact(s, 0f, Litho, 1046.5f, 0.45f, r, 0.9f, 0.3f, 6000f);
            Impact(s, 0.35f, Litho, 1568f, 0.4f, r, 0.9f, 0.3f, 6000f);
            return Finish(s, 0.6f);
        }

        /// <summary>The sunstone stair builds itself: stones grind and rumble into place, knocking as they seat.</summary>
        public static float[] StairAssemble()
        {
            var r = new System.Random(986);
            var s = Buffer(3f);
            Rumble(s, 0f, 2.8f, 120f, 0.7f, r, 0.3f, 0.8f);
            Grind(s, 0f, 2.6f, StoneGrit, 0.3f, r, 25f, 70f, 0.3f, 0.8f);
            Scatter(s, 0.2f, 2.4f, 16, Slab, 110f, 220f, 0.3f, r, 0.4f, false);
            Grains(s, 0.2f, 2.6f, 500f, 600f, 3500f, 0.08f, r, 0.3f, 0.8f, 0.004f);
            return Finish(s, 0.7f);
        }

        /// <summary>One stair block drops into place.</summary>
        public static float[] StairSettle()
        {
            var r = new System.Random(987);
            var s = Buffer(0.45f);
            Impact(s, 0f, Slab, 190f, 0.8f, r, 0.5f, 0.7f, 2500f);
            Grains(s, 0.01f, 0.25f, 500f, 700f, 3500f, 0.1f, r, 0.01f, 0.2f, 0.004f);
            return Finish(s, 0.6f);
        }

        // ================================================================== studio card (MaNorn logo)

        /// <summary>
        /// A loaded brush dragged across paper: a soft wet press, bristles hissing over the paper's tooth
        /// (swept band of noise with a little arm wobble), fine scratch grains, and a quick flick as it lifts.
        /// </summary>
        public static float[] BrushStroke(int variant)
        {
            var r = new System.Random(2101 + variant * 53);
            float dur = Range(r, 0.36f, 0.46f);
            var s = Buffer(dur + 0.2f);
            // press: the loaded bristles meet the paper
            Thump(s, 0f, 180f, 90f, 40f, 0.18f, r, 1.4f);
            Hiss(s, 0f, 0.09f, 250f, 1100f, 0.35f, r, 0.004f, 0.07f);
            // the drag: a wide band of hiss, brightening as the brush speeds up and dries out
            int start = 0, n = Mathf.Min(s.Length, (int)(dur * Rate));
            var svf = new Svf(); var svf2 = new Svf();
            float f0 = Range(r, 900f, 1200f), f1 = Range(r, 2400f, 3200f), wob = Range(r, 7f, 11f), ph = Range(r, 0f, 6f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, k = t / dur;
                float f = f0 * Mathf.Pow(f1 / f0, k);
                float env = Window(t, dur, 0.035f, 0.13f) * (0.85f + 0.15f * Mathf.Sin(t * wob * 6.283f + ph));
                float x = Noise(r);
                s[start + i] += (svf.Band(x, f, 1.5f) + 0.45f * svf2.Band(x, f * 2.3f, 1.2f)) * env * 0.55f;
            }
            Grains(s, 0.02f, dur, 1600f, 2500f, 9000f, 0.14f, r, 0.04f, 0.12f, 0.0015f);
            // lift-off flick
            Whoosh(s, dur - 0.06f, 0.11f, 2600f, 6000f, 0.25f, r, 0.3f, 1.3f);
            return Finish(s, 0.7f, 1.2f);
        }

        /// <summary>The logo stamps down: a wet slap of paint, a soft body thump and a few droplets landing.</summary>
        public static float[] BrushSplat(int variant)
        {
            var r = new System.Random(2201 + variant * 61);
            var s = Buffer(0.75f);
            Whoosh(s, 0f, 0.07f, 1500f, 500f, 0.35f, r, 0.7f, 1.3f);
            Thump(s, 0.05f, 150f, 55f, 22f, 0.8f, r, 1.2f);
            Hiss(s, 0.05f, 0.16f, 350f, 2600f, 0.6f, r, 0.002f, 0.13f);
            Bubble(s, 0.06f, Range(r, 260f, 340f), 0.08f, 0.15f, r);
            Grains(s, 0.12f, 0.45f, 70f, 700f, 2600f, 0.35f, r, 0.01f, 0.3f, 0.012f);
            return Finish(s, 0.75f, 1.4f);
        }
    }
}
