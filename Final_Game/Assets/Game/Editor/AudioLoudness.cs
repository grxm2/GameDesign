using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Loudness pass (audio phase 5). Measures every SoundBank clip — the loudest 400 ms window, low end
    /// trimmed (a rough stand-in for perceived loudness; whole-clip RMS for clips shorter than that) — and sets
    /// each sound's bank volume so it lands on a target for its kind: footsteps sit low, feedback in the
    /// middle, puzzle solves and stingers on top, beds and music under everything.
    /// Writes Reports/Audio/Loudness.md. Run from Tools > Puzzle Game > Audio > Level sounds.
    /// </summary>
    public static class AudioLoudness
    {
        const string ReportPath = "Reports/Audio/Loudness.md";

        /// <summary>Targets in dBFS (loudest moment, after bank volume, before the player's sliders). First match wins.</summary>
        static readonly (string match, float target)[] Targets =
        {
            ("ui.",               -26f),
            ("step.",             -32f),
            ("jump",              -28f),
            ("land",              -28f),
            ("ability.",          -24f),
            ("plate.",            -26f),
            ("button.nudge",      -30f),
            ("foot.sizzle",       -33f),
            ("foot.spark",        -30f),
            ("button.up.",        -28f),
            ("button.",           -25f),
            ("puzzle.solve",      -19f),
            ("stage.clear",       -19f),
            ("door.",             -23f),
            ("vine.pop",          -30f),
            ("vine.",             -24f),
            ("pickup",            -23f),
            ("wake.",             -22f),
            ("glyph.right",       -23f),
            ("glyph.",            -26f),
            ("mirror.turn",       -25f),
            ("mushroom.slam",     -22f),
            ("sand.pump",         -22f),
            ("glass.shatter",     -21f),
            ("glass.",            -23f),
            ("bridge.harden",     -33f),
            ("segment.form",      -28f),
            ("stone.roll",        -24f),
            ("sunseal.knock",     -25f),
            ("sunseal.",          -22f),
            ("stair.settle",      -30f),
            ("stair.",            -23f),
            // wind sits well back: it is heard for minutes at a time
            ("amb.bed.",          -35f),
            ("amb.loop.wind",     -38f),
            ("amb.loop.",         -34f),
            ("amb.thunder",       -22f),
            ("amb.",              -32f),
            ("music.stage_clear", -16f),
            ("music.final_clear", -16f),
            ("music.",            -22f),
        };

        public static float? Target(string id)
        {
            foreach (var (match, target) in Targets)
                if (id == match || id.StartsWith(match)) return target;
            return null;
        }

        /// <summary>Loudest-moment level of a clip in dBFS, or null if it can't be read.</summary>
        public static float? ClipLevel(AudioClip clip)
        {
            if (!clip) return null;
            var wav = Wav.Read(AssetDatabase.GetAssetPath(clip));
            if (wav == null || wav.mono == null || wav.mono.Length == 0) return null;
            var x = wav.mono;
            // one-pole high-pass at 100 Hz: rumble counts less, as it does to the ear
            float a = Mathf.Exp(-2f * Mathf.PI * 100f / wav.rate), prevIn = 0f, prevOut = 0f;
            var sq = new double[x.Length + 1];
            for (int i = 0; i < x.Length; i++)
            {
                float y = a * (prevOut + x[i] - prevIn);
                prevIn = x[i]; prevOut = y;
                sq[i + 1] = sq[i] + y * y;
            }
            int win = Mathf.Min(x.Length, Mathf.RoundToInt(0.4f * wav.rate));
            int hop = Mathf.Max(1, win / 4);
            double best = 0.0;
            for (int s = 0; s + win <= x.Length; s += hop) best = System.Math.Max(best, (sq[s + win] - sq[s]) / win);
            return best <= 1e-12 ? -120f : (float)(10.0 * System.Math.Log10(best));
        }

        [MenuItem("Tools/Puzzle Game/Audio/Level sounds (loudness pass)", priority = 64)]
        public static void LevelBank() => Run(true);

        [MenuItem("Tools/Puzzle Game/Audio/Loudness report only", priority = 65)]
        public static void ReportOnly() => Run(false);

        public static void Run(bool apply)
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(AudioSetup.BankAsset);
            if (!bank) { Debug.LogWarning("[AudioLoudness] No sound bank — build the audio system first."); return; }
            var sb = new StringBuilder();
            sb.AppendLine("# Loudness pass").AppendLine();
            sb.AppendLine("Level = loudest 400 ms of the clip (dBFS, low end trimmed), averaged over variations. Result = level + bank volume.").AppendLine();
            sb.AppendLine("| sound | bus | clip level | target | volume before | volume after | result | note |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|");
            int changed = 0, warnings = 0;
            foreach (var s in bank.sounds)
            {
                var levels = new List<float>();
                if (s.clips != null) foreach (var c in s.clips) { var l = ClipLevel(c); if (l.HasValue) levels.Add(l.Value); }
                var target = Target(s.id);
                if (levels.Count == 0 || !target.HasValue)
                {
                    sb.AppendLine($"| {s.id} | {s.bus} | – | – | {s.volume:0.00} | {s.volume:0.00} | – | {(levels.Count == 0 ? "clip not measurable" : "no target")} |");
                    continue;
                }
                double power = 0; foreach (var l in levels) power += System.Math.Pow(10, l / 10.0);
                float level = (float)(10.0 * System.Math.Log10(power / levels.Count));
                float want = Mathf.Pow(10f, (target.Value - level) / 20f);
                float vol = Mathf.Clamp(want, 0.03f, 1f);
                string note = want > 1.001f ? $"clip too quiet by {20f * Mathf.Log10(want):0.0} dB" : "";
                if (note.Length > 0) warnings++;
                float before = s.volume;
                if (apply && Mathf.Abs(vol - s.volume) > 0.005f) { s.volume = vol; changed++; }
                float after = apply ? s.volume : before;
                sb.AppendLine($"| {s.id} | {s.bus} | {level:0.0} | {target.Value:0} | {before:0.00} | {after:0.00} | {level + 20f * Mathf.Log10(Mathf.Max(0.0001f, after)):0.0} | {note} |");
            }
            if (apply) { EditorUtility.SetDirty(bank); AssetDatabase.SaveAssets(); }
            sb.AppendLine().AppendLine($"{bank.sounds.Count} sounds, {changed} volumes changed, {warnings} too quiet at full volume.");
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ReportPath));
            System.IO.File.WriteAllText(ReportPath, sb.ToString());
            Debug.Log($"[AudioLoudness] {(apply ? "Levelled" : "Measured")} {bank.sounds.Count} sounds ({changed} changed, {warnings} too quiet) → {ReportPath}");
        }
    }
}
