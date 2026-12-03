using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Procedural music for audio phase 4: one quiet, seamless loop per place plus two stage-clear
    /// stingers. All original (no samples, no licences). Each loop is a 16-bar piece: an 8-bar chord
    /// progression played twice, a 4-bar intro of pad + accompaniment, then a lead melody composed from
    /// the chords (phrase A, contrasting phrase B, A again with a new cadence).
    /// Loops are rendered twice in a row and the second pass is kept, so the release / reverb tails of the
    /// last bar already ring into the first: the loop point is inaudible.
    /// </summary>
    public static class MusicSynth
    {
        public const int Rate = 32000;
        const int Bars = 16;

        // ------------------------------------------------------------------ mixing

        sealed class Mix
        {
            public readonly float[] L, R, Send;
            public Mix(int n) { L = new float[n]; R = new float[n]; Send = new float[n]; }
            public void Add(int i, float v, Voice p)
            {
                if ((uint)i >= (uint)L.Length) return;
                L[i] += v * p.gl; R[i] += v * p.gr; Send[i] += v * p.send;
            }
        }

        /// <summary>Equal-power pan and reverb send of one voice.</summary>
        struct Voice
        {
            public float gl, gr, send;
            public Voice(float pan, float send)
            {
                float a = (Mathf.Clamp(pan, -1f, 1f) + 1f) * 0.25f * Mathf.PI;
                gl = Mathf.Cos(a); gr = Mathf.Sin(a); this.send = send;
            }
        }

        struct LowPass
        {
            float y; readonly float a;
            public LowPass(float cutoff) { y = 0f; a = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / Rate); }
            public float Run(float x) { y += (x - y) * a; return y; }
        }

        static float Hz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);
        static float N(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);
        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        // ------------------------------------------------------------------ instruments

        /// <summary>Warm pad: three detuned saws through a soft low-pass, slow attack, long release.</summary>
        static void Pad(Mix m, double t0, double dur, int midi, float vel, Voice v, float bright = 1f, float attack = 1.1f, float release = 1.6f)
        {
            float f = Hz(midi);
            attack = Mathf.Min(attack, (float)dur * 0.45f);
            int s0 = (int)(t0 * Rate), n = (int)((dur + release) * Rate);
            var lp1 = new LowPass(Mathf.Min(3800f, (450f + f * 2.2f) * bright));
            var lp2 = new LowPass(Mathf.Min(3800f, (450f + f * 2.2f) * bright));
            double p1 = 0.13, p2 = 0.51, p3 = 0.77;
            double d1 = f * 0.9966 / Rate, d2 = (double)f / Rate, d3 = f * 1.0034 / Rate;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Smooth(t / attack);
                if (t > dur) env *= Mathf.Exp(-(t - (float)dur) * 4.6f / release);
                p1 += d1; if (p1 >= 1.0) p1 -= 1.0;
                p2 += d2; if (p2 >= 1.0) p2 -= 1.0;
                p3 += d3; if (p3 >= 1.0) p3 -= 1.0;
                float saw = (float)(p1 + p2 + p3) * (2f / 3f) - 1f;
                m.Add(s0 + i, lp2.Run(lp1.Run(saw)) * env * vel, v);
            }
        }

        /// <summary>Sum of decaying sine partials (ratio, amplitude, seconds to -40 dB): plucks, bells, kalimba.</summary>
        static void Partials(Mix m, double t0, float f, float vel, Voice v, (float ratio, float amp, float decay)[] parts, float attack = 0.002f, float length = -1f)
        {
            int s0 = (int)(t0 * Rate);
            float longest = 0f;
            int count = 0;
            foreach (var p in parts) if (f * p.ratio < Rate * 0.45f) { longest = Mathf.Max(longest, p.decay); count++; }
            if (length > 0f) longest = Mathf.Min(longest, length);
            int n = (int)((longest + 0.02f) * Rate);
            var re = new double[count]; var im = new double[count];
            var cr = new double[count]; var ci = new double[count];
            var g = new double[count]; var k = new double[count];
            int j = 0;
            foreach (var p in parts)
            {
                if (f * p.ratio >= Rate * 0.45f) continue;
                double w = 2.0 * System.Math.PI * f * p.ratio / Rate;
                re[j] = 1.0; im[j] = 0.0; cr[j] = System.Math.Cos(w); ci[j] = System.Math.Sin(w);
                g[j] = p.amp; k[j] = System.Math.Exp(-4.6 / (p.decay * Rate));
                j++;
            }
            int atk = Mathf.Max(1, (int)(attack * Rate));
            int tail = (int)(0.02f * Rate);
            for (int i = 0; i < n; i++)
            {
                double sum = 0.0;
                for (int q = 0; q < count; q++)
                {
                    double r = re[q] * cr[q] - im[q] * ci[q];
                    im[q] = re[q] * ci[q] + im[q] * cr[q];
                    re[q] = r;
                    g[q] *= k[q];
                    sum += im[q] * g[q];
                }
                float env = Mathf.Min(1f, i / (float)atk) * Mathf.Min(1f, (n - i) / (float)tail);
                m.Add(s0 + i, (float)sum * env * vel, v);
            }
        }

        static readonly (float, float, float)[] KalimbaParts = { (1f, 1f, 2.4f), (2f, 0.06f, 1.2f), (5.95f, 0.22f, 0.3f), (8.9f, 0.05f, 0.12f) };
        static readonly (float, float, float)[] BellParts = { (1f, 1f, 4.2f), (2f, 0.38f, 3f), (3f, 0.16f, 2f), (4.07f, 0.22f, 1.5f), (5.43f, 0.1f, 1f), (6.8f, 0.05f, 0.6f) };
        static readonly (float, float, float)[] MarimbaParts = { (1f, 1f, 1.1f), (3.93f, 0.3f, 0.3f), (9.2f, 0.06f, 0.08f) };
        static readonly (float, float, float)[] CelestaParts = { (1f, 1f, 2.2f), (2f, 0.25f, 1.4f), (4.07f, 0.12f, 0.7f) };

        /// <summary>Plucked string (harp / oud): harmonics that fade faster the higher they are.</summary>
        static void Pluck(Mix m, double t0, int midi, float vel, Voice v, float decay = 1.6f, float bright = 1f, float position = 0.18f)
        {
            float f = Hz(midi);
            int h = Mathf.Clamp((int)(6500f / f), 1, 14);
            var parts = new (float, float, float)[h];
            for (int k = 1; k <= h; k++)
            {
                float amp = Mathf.Pow(k, -(1.9f - 0.7f * bright)) * (Mathf.Abs(Mathf.Sin(Mathf.PI * k * position)) + 0.12f);
                parts[k - 1] = (k * (1f + 0.0004f * k * k), amp, decay / (1f + 0.45f * (k - 1) / bright));
            }
            Partials(m, t0, f, vel, v, parts, 0.0015f);
        }

        /// <summary>Breathy wooden flute: sine-ish tone, gentle vibrato that grows into long notes, breath noise.</summary>
        static void Flute(Mix m, double t0, double dur, int midi, float vel, Voice v, System.Random rng)
        {
            float f = Hz(midi);
            const float attack = 0.07f, release = 0.22f;
            int s0 = (int)(t0 * Rate), n = (int)((dur + release) * Rate);
            var bl = new LowPass(f * 3f); var bh = new LowPass(f * 1.2f);
            double ph = 0.0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float vib = t > 0.25f ? 0.0045f * Mathf.Min(1f, (t - 0.25f) / 0.5f) * Mathf.Sin(2f * Mathf.PI * 5.1f * t) : 0f;
                ph += 2.0 * System.Math.PI * f * (1f + vib) / Rate;
                float tone = Mathf.Sin((float)ph) + 0.16f * Mathf.Sin(2f * (float)ph) + 0.05f * Mathf.Sin(3f * (float)ph);
                float nz = N(rng);
                float breath = (bl.Run(nz) - bh.Run(nz)) * (0.35f + 1.6f * Mathf.Exp(-t * 18f));
                float env = Smooth(t / attack) * (0.85f + 0.15f * Smooth(t / 0.6f));
                if (t > dur) env *= Mathf.Exp(-(t - (float)dur) * 4.6f / release);
                m.Add(s0 + i, (tone + breath) * env * vel, v);
            }
        }

        static void Bass(Mix m, double t0, double dur, int midi, float vel, Voice v)
        {
            float f = Hz(midi);
            const float release = 0.25f;
            int s0 = (int)(t0 * Rate), n = (int)((dur + release) * Rate);
            double ph = 0.0, d = 2.0 * System.Math.PI * f / Rate;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                ph += d;
                float tone = Mathf.Sin((float)ph) + 0.28f * Mathf.Sin(2f * (float)ph) + 0.08f * Mathf.Sin(3f * (float)ph);
                float env = Mathf.Min(1f, t / 0.012f) * (0.55f + 0.45f * Mathf.Exp(-t * 3f));
                if (t > dur) env *= Mathf.Exp(-(t - (float)dur) * 4.6f / release);
                m.Add(s0 + i, tone * env * vel, v);
            }
        }

        static void Shaker(Mix m, double t0, float vel, Voice v, System.Random rng)
        {
            int s0 = (int)(t0 * Rate), n = (int)(0.16f * Rate);
            var lp = new LowPass(5000f); var top = new LowPass(11000f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float x = N(rng);
                float hp = top.Run(x) - lp.Run(x);
                float env = t < 0.015f ? t / 0.015f : Mathf.Exp(-(t - 0.015f) * 32f);
                m.Add(s0 + i, hp * env * vel, v);
            }
        }

        /// <summary>Soft frame drum: a low pitch-dropping body and a muffled thump.</summary>
        static void Drum(Mix m, double t0, float vel, Voice v, System.Random rng)
        {
            int s0 = (int)(t0 * Rate), n = (int)(0.7f * Rate);
            var lp = new LowPass(500f);
            double ph = 0.0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                ph += 2.0 * System.Math.PI * (62f + 48f * Mathf.Exp(-t * 20f)) / Rate;
                float body = Mathf.Sin((float)ph) * Mathf.Exp(-t * 6.5f);
                float thump = lp.Run(N(rng)) * Mathf.Exp(-t * 28f) * 2.2f;
                m.Add(s0 + i, (body + thump) * Mathf.Min(1f, t / 0.002f) * vel, v);
            }
        }

        /// <summary>
        /// Endless drone over the whole buffer (no envelope). Frequencies are nudged so every oscillator completes
        /// whole cycles in one loop, and the slow swell's period divides the loop: it joins without a click.
        /// </summary>
        static void Drone(Mix m, float loopSeconds, int midi, float vel, Voice v)
        {
            double Fit(double hz) => System.Math.Max(1.0, System.Math.Round(hz * loopSeconds)) / loopSeconds;
            double f = Hz(midi);
            double[] d = { Fit(f) / Rate, Fit(f * 1.003) / Rate, Fit(f * 1.5) / Rate, Fit(f * 2.0) / Rate };
            float[] a = { 1f, 0.8f, 0.45f, 0.25f };
            double[] p = { 0.0, 0.3, 0.6, 0.15 };
            var lp1 = new LowPass(420f); var lp2 = new LowPass(420f);
            double swell = 2.0 * System.Math.PI * 4.0 / loopSeconds; // 4 swells per loop
            for (int i = 0; i < m.L.Length; i++)
            {
                float s = 0f;
                for (int q = 0; q < 4; q++)
                {
                    p[q] += d[q]; if (p[q] >= 1.0) p[q] -= 1.0;
                    s += a[q] * (float)(2.0 * p[q] - 1.0);
                }
                float env = 0.75f + 0.25f * (float)System.Math.Sin(swell * i / Rate);
                m.Add(i, lp2.Run(lp1.Run(s)) * env * vel, v);
            }
        }

        // ------------------------------------------------------------------ reverb (Freeverb-style, mono send → stereo)

        static void Reverb(Mix m, float wet, float size = 0.84f, float damp = 0.3f)
        {
            int[] combs = { 1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617 };
            int[] allpasses = { 556, 441, 341, 225 };
            float scale = Rate / 44100f;
            for (int side = 0; side < 2; side++)
            {
                int spread = side * 23;
                var cb = new float[combs.Length][]; var ci = new int[combs.Length]; var cf = new float[combs.Length];
                for (int c = 0; c < combs.Length; c++) cb[c] = new float[Mathf.RoundToInt((combs[c] + spread) * scale)];
                var ab = new float[allpasses.Length][]; var ai = new int[allpasses.Length];
                for (int c = 0; c < allpasses.Length; c++) ab[c] = new float[Mathf.RoundToInt((allpasses[c] + spread) * scale)];
                var outBuf = side == 0 ? m.L : m.R;
                for (int i = 0; i < m.Send.Length; i++)
                {
                    float input = m.Send[i] * 0.015f, o = 0f;
                    for (int c = 0; c < combs.Length; c++)
                    {
                        var b = cb[c];
                        float y = b[ci[c]];
                        cf[c] = y * (1f - damp) + cf[c] * damp;
                        b[ci[c]] = input + cf[c] * size;
                        if (++ci[c] >= b.Length) ci[c] = 0;
                        o += y;
                    }
                    for (int c = 0; c < allpasses.Length; c++)
                    {
                        var b = ab[c];
                        float bo = b[ai[c]];
                        b[ai[c]] = o + bo * 0.5f;
                        if (++ai[c] >= b.Length) ai[c] = 0;
                        o = bo - o;
                    }
                    outBuf[i] += o * wet * 3f;
                }
            }
        }

        // ------------------------------------------------------------------ songs

        enum Lead { Kalimba, Flute, Bell, Oud, Marimba }
        enum Arp { None, Harp8, Kalimba4, Celesta4, Marimba8 }

        sealed class Song
        {
            public float bpm = 80f;
            public int seed = 1;
            public int[][] chords;   // 8 bars of pad voicings (MIDI), played twice
            public int[] scale;      // pitch classes the melody may use
            public int low = 64, high = 84;
            public Lead lead = Lead.Kalimba;
            public Arp arp = Arp.Harp8;
            public bool bass = true, shaker, drum;
            public int drone = -1;   // MIDI note of a held drone, or -1
            public float reverb = 0.45f, pad = 0.11f, leadLevel = 0.42f, arpLevel = 0.2f, bassLevel = 0.32f;
            public bool slowMelody;  // longer notes (Sanctuary)
            public float BarSeconds => 240f / bpm;
        }

        struct Note { public float beat, beats; public int midi; public float vel; }

        static readonly int[][] Rhythms =   // eighth notes per bar (sum 8)
        {
            new[] { 2, 2, 4 }, new[] { 4, 2, 2 }, new[] { 3, 1, 4 }, new[] { 2, 2, 2, 2 },
            new[] { 2, 1, 1, 4 }, new[] { 6, 2 }, new[] { 2, 4, 2 }, new[] { 1, 1, 2, 4 },
        };
        static readonly int[][] SlowRhythms = { new[] { 4, 4 }, new[] { 6, 2 }, new[] { 8 }, new[] { 2, 6 }, new[] { 4, 2, 2 } };
        static readonly int[][] Cadences = { new[] { 2, 6 }, new[] { 8 }, new[] { 4, 4 } };

        /// <summary>Melody for one loop: bars 4-7 phrase A, 8-11 phrase B (higher), 12-15 A again with its own cadence.</summary>
        static List<Note> Compose(Song s)
        {
            var rng = new System.Random(s.seed);
            var pool = new List<int>();
            for (int n = s.low; n <= s.high; n++)
                if (System.Array.IndexOf(s.scale, ((n % 12) + 12) % 12) >= 0) pool.Add(n);
            int center = pool.Count / 2;
            var notes = new List<Note>();
            int idx = center - 1;
            var a = Phrase(s, pool, rng, 4, ref idx, center - 1, true);
            idx = center + 1;
            var b = Phrase(s, pool, rng, 8, ref idx, center + 2, true);
            notes.AddRange(a);
            notes.AddRange(b);
            // A': first two bars of A again, then a fresh ending on the tonic
            foreach (var n in a)
                if (n.beat < 4 * 6) notes.Add(new Note { beat = n.beat + 8 * 4, beats = n.beats, midi = n.midi, vel = n.vel });
            idx = pool.IndexOf(a.FindLast(n => n.beat < 4 * 6).midi);
            if (idx < 0) idx = center;
            notes.AddRange(Phrase(s, pool, rng, 14, ref idx, center - 1, true, 2));
            return notes;
        }

        static List<Note> Phrase(Song s, List<int> pool, System.Random rng, int firstBar, ref int idx, int home, bool cadence, int bars = 4)
        {
            var list = new List<Note>();
            var sets = s.slowMelody ? SlowRhythms : Rhythms;
            for (int b = 0; b < bars; b++)
            {
                int bar = firstBar + b;
                bool last = b == bars - 1;
                var chord = s.chords[bar % 8];
                var rhythm = last && cadence ? Cadences[rng.Next(Cadences.Length)] : sets[rng.Next(sets.Length)];
                int pos = 0;
                for (int j = 0; j < rhythm.Length; j++)
                {
                    bool finalNote = last && j == rhythm.Length - 1;
                    bool strong = pos % 4 == 0;
                    if (finalNote)
                        idx = Nearest(pool, idx, n => (n - Tonic(s)) % 12 == 0 || (n - chord[0]) % 12 == 0);
                    else if (strong || j == 0)
                        idx = Nearest(pool, idx + (idx < home - 2 ? 1 : idx > home + 3 ? -1 : 0), n => InChord(chord, n), rng);
                    else
                    {
                        float r = (float)rng.NextDouble();
                        int step = r < 0.62f ? 1 : r < 0.85f ? 2 : r < 0.93f ? 0 : 3;
                        int dir = idx > home + 2 ? -1 : idx < home - 2 ? 1 : (rng.Next(2) == 0 ? -1 : 1);
                        idx = Mathf.Clamp(idx + step * dir, 0, pool.Count - 1);
                    }
                    bool rest = !finalNote && j > 0 && rng.NextDouble() < 0.12;
                    if (!rest)
                        list.Add(new Note
                        {
                            beat = bar * 4 + pos * 0.5f, beats = rhythm[j] * 0.5f, midi = pool[idx],
                            vel = (strong ? 1f : 0.82f) * (finalNote ? 0.95f : 1f),
                        });
                    pos += rhythm[j];
                }
            }
            return list;
        }

        static int Tonic(Song s) => s.chords[0][0];
        static bool InChord(int[] chord, int n) { foreach (var c in chord) if (((n - c) % 12 + 12) % 12 == 0) return true; return false; }

        static int Nearest(List<int> pool, int from, System.Func<int, bool> ok, System.Random rng = null)
        {
            from = Mathf.Clamp(from, 0, pool.Count - 1);
            var found = new List<int>();
            for (int d = 0; d < pool.Count && found.Count < 2; d++)
            {
                if (from - d >= 0 && ok(pool[from - d])) found.Add(from - d);
                if (d > 0 && from + d < pool.Count && ok(pool[from + d])) found.Add(from + d);
                if (found.Count > 0 && rng == null) break;
            }
            if (found.Count == 0) return from;
            return rng != null && found.Count > 1 && rng.NextDouble() < 0.35 ? found[1] : found[0];
        }

        static float[][] Render(Song s)
        {
            float bar = s.BarSeconds, cycle = Bars * bar;
            int cycleSamples = Mathf.RoundToInt(cycle * Rate);
            cycle = cycleSamples / (float)Rate;
            bar = cycle / Bars;
            float beat = bar / 4f;
            var m = new Mix(2 * cycleSamples + 6 * Rate);
            var melody = Compose(s);

            if (s.drone >= 0) Drone(m, cycle, s.drone, 0.09f, new Voice(0f, 0.35f));

            for (int c = 0; c < 2; c++)
            {
                double off = c * (double)cycle;
                var human = new System.Random(s.seed * 31 + 7);   // same feel in both passes
                var noise = new System.Random(s.seed * 17 + 3);
                // only ever late: a note pulled early on beat 1 would lose its attack at the loop point
                float Swing() => (float)human.NextDouble() * 0.012f;

                for (int b = 0; b < Bars; b++)
                {
                    double t = off + b * bar;
                    var ch = s.chords[b % 8];
                    for (int k = 0; k < ch.Length; k++)
                        Pad(m, t, bar, ch[k], s.pad, new Voice(-0.5f + k / (float)Mathf.Max(1, ch.Length - 1), 0.45f));

                    if (s.bass)
                    {
                        int root = ch[0];
                        while (root > 47) root -= 12;
                        while (root < 36) root += 12;
                        var bv = new Voice(0f, 0.08f);
                        Bass(m, t, beat * 1.8f, root, s.bassLevel, bv);
                        Bass(m, t + 2 * beat, beat * 1.6f, b % 2 == 0 ? root + 7 : root, s.bassLevel * 0.8f, bv);
                    }

                    var upper = new List<int>();
                    for (int k = 1; k < ch.Length; k++) upper.Add(ch[k] + 12);
                    switch (s.arp)
                    {
                        case Arp.Harp8:
                        {
                            int[] order = { 0, 1, 2, 1, 0, 1, 2, 1 };
                            for (int e = 0; e < 8; e++)
                                Pluck(m, t + e * beat * 0.5f + Swing(), upper[order[e] % upper.Count], s.arpLevel * (e % 2 == 0 ? 1f : 0.7f),
                                    new Voice(0.35f, 0.4f), 1.5f, 0.8f);
                            break;
                        }
                        case Arp.Marimba8:
                        {
                            int[] order = { 0, 2, 1, 2, 0, 2, 1, 2 };
                            for (int e = 0; e < 8; e++)
                                Partials(m, t + e * beat * 0.5f + Swing(), Hz(upper[order[e] % upper.Count]), s.arpLevel * (e % 2 == 0 ? 1f : 0.65f),
                                    new Voice(0.3f, 0.3f), MarimbaParts);
                            break;
                        }
                        case Arp.Kalimba4:
                            for (int e = 0; e < 4; e++)
                                Partials(m, t + e * beat + Swing(), Hz(upper[(e * 2 + b) % upper.Count]), s.arpLevel * (e == 0 ? 1f : 0.75f),
                                    new Voice(0.3f, 0.45f), KalimbaParts);
                            break;
                        case Arp.Celesta4:
                            for (int e = 0; e < 4; e += (b % 2 == 0 ? 1 : 2))
                                Partials(m, t + e * beat + Swing(), Hz(upper[(e + b) % upper.Count] + 12), s.arpLevel * (e == 0 ? 1f : 0.7f),
                                    new Voice(e % 2 == 0 ? 0.45f : -0.2f, 0.7f), CelestaParts);
                            break;
                    }

                    if (s.shaker && b >= 4)
                        for (int e = 0; e < 8; e++)
                            Shaker(m, t + e * beat * 0.5f + Swing(), (e % 2 == 1 ? 0.06f : 0.035f), new Voice(-0.35f, 0.15f), noise);
                    if (s.drum && b >= 2)
                    {
                        var dv = new Voice(0f, 0.2f);
                        Drum(m, t + Swing(), 0.4f, dv, noise);
                        Drum(m, t + 2.5f * beat + Swing(), 0.22f, dv, noise);
                        if (b % 4 == 3) Drum(m, t + 3.5f * beat + Swing(), 0.18f, dv, noise);
                    }
                }

                foreach (var n in melody)
                {
                    double t = off + n.beat * beat + Swing();
                    double dur = n.beats * beat * 0.92;
                    float vel = s.leadLevel * n.vel;
                    var lv = new Voice(-0.12f, 0.5f);
                    switch (s.lead)
                    {
                        case Lead.Kalimba: Partials(m, t, Hz(n.midi), vel, lv, KalimbaParts); break;
                        case Lead.Bell: Partials(m, t, Hz(n.midi), vel * 0.8f, new Voice(-0.12f, 0.8f), BellParts); break;
                        case Lead.Marimba: Partials(m, t, Hz(n.midi), vel, lv, MarimbaParts); break;
                        case Lead.Oud: Pluck(m, t, n.midi, vel, lv, 1.3f + (float)dur * 0.3f, 1.3f, 0.12f); break;
                        case Lead.Flute: Flute(m, t, dur, n.midi, vel * 0.55f, lv, noise); break;
                    }
                }
            }

            Reverb(m, s.reverb);
            var l = new float[cycleSamples]; var r = new float[cycleSamples];
            System.Array.Copy(m.L, cycleSamples, l, 0, cycleSamples);
            System.Array.Copy(m.R, cycleSamples, r, 0, cycleSamples);
            Master(l, r, 0.8f);
            return new[] { l, r };
        }

        /// <summary>Normalise to a peak and round the loudest moments off gently.</summary>
        static void Master(float[] l, float[] r, float peak)
        {
            float mx = 0.0001f;
            for (int i = 0; i < l.Length; i++) mx = Mathf.Max(mx, Mathf.Abs(l[i]), Mathf.Abs(r[i]));
            float k = 1.15f / mx, norm = peak / Tanh(1.15f);
            for (int i = 0; i < l.Length; i++)
            {
                l[i] = Tanh(l[i] * k) * norm;
                r[i] = Tanh(r[i] * k) * norm;
            }
        }

        static float Tanh(float x) => (float)System.Math.Tanh(x);

        // ------------------------------------------------------------------ the tracks

        /// <summary>Main menu, "Sink &amp; Soar": warm D major, kalimba over a harp, unhurried.</summary>
        public static float[][] Menu() => Render(new Song
        {
            bpm = 80f, seed = 11,
            chords = new[]
            {
                new[] { 50, 57, 62, 66 }, new[] { 49, 57, 61, 64 }, new[] { 47, 54, 59, 62 }, new[] { 43, 55, 59, 62 },
                new[] { 50, 57, 62, 66 }, new[] { 47, 54, 59, 62 }, new[] { 52, 55, 59, 64 }, new[] { 45, 57, 61, 64 },
            },
            scale = new[] { 2, 4, 6, 9, 11 }, low = 66, high = 86,
            lead = Lead.Kalimba, arp = Arp.Harp8, reverb = 0.45f,
        });

        /// <summary>Training Isle: light F major, marimba lead, kalimba quarter notes and a shaker.</summary>
        public static float[][] Training() => Render(new Song
        {
            bpm = 96f, seed = 23,
            chords = new[]
            {
                new[] { 53, 57, 60, 65 }, new[] { 52, 55, 60, 64 }, new[] { 50, 57, 60, 65 }, new[] { 46, 58, 62, 65 },
                new[] { 53, 57, 60, 65 }, new[] { 45, 57, 60, 64 }, new[] { 46, 58, 62, 65 }, new[] { 48, 55, 60, 64 },
            },
            scale = new[] { 5, 7, 9, 0, 2 }, low = 65, high = 84,
            lead = Lead.Marimba, arp = Arp.Kalimba4, shaker = true, reverb = 0.35f, leadLevel = 0.5f,
        });

        /// <summary>Floating Forest: G major, wooden flute over harp, a shaker like leaves.</summary>
        public static float[][] Forest() => Render(new Song
        {
            bpm = 86f, seed = 37,
            chords = new[]
            {
                new[] { 43, 55, 59, 62 }, new[] { 52, 55, 59, 64 }, new[] { 48, 55, 60, 64 }, new[] { 50, 57, 62, 66 },
                new[] { 43, 55, 59, 62 }, new[] { 47, 54, 59, 62 }, new[] { 48, 55, 60, 64 }, new[] { 50, 57, 60, 62 },
            },
            scale = new[] { 7, 9, 11, 2, 4 }, low = 67, high = 86,
            lead = Lead.Flute, arp = Arp.Harp8, shaker = true, reverb = 0.42f,
        });

        /// <summary>Ancient Ruins: D minor, an oud-like pluck over a held drone and a soft frame drum.</summary>
        public static float[][] Ruins() => Render(new Song
        {
            bpm = 72f, seed = 53,
            chords = new[]
            {
                new[] { 50, 57, 62, 65 }, new[] { 48, 55, 60, 64 }, new[] { 46, 53, 58, 62 }, new[] { 48, 55, 60, 64 },
                new[] { 50, 57, 62, 65 }, new[] { 53, 57, 60, 65 }, new[] { 48, 55, 60, 64 }, new[] { 45, 52, 57, 64 },
            },
            scale = new[] { 2, 5, 7, 9, 0 }, low = 62, high = 81,
            lead = Lead.Oud, arp = Arp.Marimba8, drum = true, drone = 38, bass = false,
            reverb = 0.4f, pad = 0.07f, arpLevel = 0.12f,
        });

        /// <summary>Crystal Sanctuary: E major / lydian colour, slow glass bells and celesta in a big hall.</summary>
        public static float[][] Sanctuary() => Render(new Song
        {
            bpm = 64f, seed = 71,
            chords = new[]
            {
                new[] { 52, 59, 63, 68 }, new[] { 54, 58, 61, 66 }, new[] { 49, 56, 59, 64 }, new[] { 45, 56, 61, 64 },
                new[] { 52, 59, 63, 68 }, new[] { 47, 54, 59, 63 }, new[] { 49, 56, 59, 64 }, new[] { 45, 57, 59, 64 },
            },
            scale = new[] { 4, 6, 8, 11, 1 }, low = 68, high = 88,
            lead = Lead.Bell, arp = Arp.Celesta4, slowMelody = true, bassLevel = 0.22f,
            reverb = 0.7f, pad = 0.12f, arpLevel = 0.14f, leadLevel = 0.36f,
        });

        // ------------------------------------------------------------------ stingers

        static float[][] Cut(Mix m, float seconds)
        {
            Reverb(m, 0.55f);
            int n = Mathf.Min(m.L.Length, Mathf.RoundToInt(seconds * Rate));
            var l = new float[n]; var r = new float[n];
            System.Array.Copy(m.L, l, n); System.Array.Copy(m.R, r, n);
            int fade = Rate / 2;
            for (int i = 0; i < fade; i++) { float k = i / (float)fade; l[n - 1 - i] *= k; r[n - 1 - i] *= k; }
            Master(l, r, 0.85f);
            return new[] { l, r };
        }

        /// <summary>Stage clear: a rising harp sweep that blooms into a C major chord with bells.</summary>
        public static float[][] StageClear()
        {
            var m = new Mix(7 * Rate);
            int[] sweep = { 60, 62, 64, 67, 69, 72, 74, 76, 79, 84 };
            for (int i = 0; i < sweep.Length; i++)
                Pluck(m, 0.05 + i * 0.055, sweep[i], 0.32f, new Voice(-0.6f + i * 0.12f, 0.5f), 1.8f, 1f);
            foreach (var n in new[] { 48, 55, 64, 71, 74 })
                Pad(m, 0.5, 2.3, n, 0.12f, new Voice((n % 5) * 0.2f - 0.4f, 0.5f), 1.2f, 0.25f, 1.8f);
            Bass(m, 0.55, 2.2, 36, 0.35f, new Voice(0f, 0.1f));
            Partials(m, 0.6, Hz(84), 0.35f, new Voice(0.25f, 0.8f), BellParts);
            Partials(m, 0.62, Hz(88), 0.25f, new Voice(-0.25f, 0.8f), BellParts);
            Partials(m, 1.05, Hz(91), 0.2f, new Voice(0.4f, 0.9f), BellParts);
            return Cut(m, 5.5f);
        }

        /// <summary>All stages cleared: F - G - C cadence with a bell melody, then a long shimmering C.</summary>
        public static float[][] FinalClear()
        {
            var m = new Mix(11 * Rate);
            const float bar = 1.3f;
            int[][] chords = { new[] { 41, 53, 57, 60, 64 }, new[] { 43, 55, 59, 62, 65 }, new[] { 36, 48, 55, 64, 67, 71 } };
            for (int c = 0; c < chords.Length; c++)
            {
                float dur = c == 2 ? 4.2f : bar;
                foreach (var n in chords[c])
                    Pad(m, c * bar, dur, n, 0.1f, new Voice((n % 7) * 0.15f - 0.45f, 0.5f), 1.1f, 0.2f, 2f);
                Bass(m, c * bar, dur * 0.9f, chords[c][0], 0.3f, new Voice(0f, 0.1f));
            }
            (float at, int note)[] tune = { (0f, 81), (0.65f, 79), (1.3f, 83), (1.95f, 86), (2.6f, 84), (3.25f, 88) };
            foreach (var (at, note) in tune)
                Partials(m, at, Hz(note), 0.38f, new Voice(-0.1f, 0.8f), BellParts);
            int[] sweep = { 60, 64, 67, 72, 76, 79, 84, 88 };
            for (int i = 0; i < sweep.Length; i++)
                Pluck(m, 2.6 + i * 0.06, sweep[i], 0.26f, new Voice(-0.6f + i * 0.17f, 0.6f), 2.2f, 1f);
            return Cut(m, 9.5f);
        }
    }
}
