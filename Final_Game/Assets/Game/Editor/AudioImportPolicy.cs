using System.IO;
using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Import settings for every clip under Assets/Game/Audio, chosen by what the clip is (audio phase 5):
    ///  • short one-shots (≤ 1.5 s: steps, clicks, jumps) — Decompress On Load + ADPCM: no decode cost when they
    ///    fire many times a second, and still ~3.5× smaller than PCM;
    ///  • longer one-shots and stingers — Compressed In Memory, Vorbis;
    ///  • ambience beds / world loops — Compressed In Memory, Vorbis, loaded in the background;
    ///  • music loops — Streaming, Vorbis: read from disk while playing, so a minute of stereo music costs
    ///    almost no memory.
    /// Applied automatically on import; Tools > Puzzle Game > Audio > Apply import settings fixes existing clips.
    /// </summary>
    public class AudioImportPolicy : AssetPostprocessor
    {
        public const string Folder = AssetIO.Root + "/Audio/";
        public const float ShortSeconds = 1.5f;

        public enum Kind { Short, Medium, Loop, Music, Stinger }

        public static Kind Classify(string path)
        {
            string file = Path.GetFileName(path);
            if (path.Contains("/Music/")) return file.Contains("Stinger") ? Kind.Stinger : Kind.Music;
            if (file.StartsWith("AMB_Bed_") || file.StartsWith("AMB_Loop_")) return Kind.Loop;
            return WavSeconds(path) <= ShortSeconds ? Kind.Short : Kind.Medium;
        }

        static AudioImporterSampleSettings Desired(Kind kind, AudioImporterSampleSettings s)
        {
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            switch (kind)
            {
                case Kind.Short:
                    s.loadType = AudioClipLoadType.DecompressOnLoad;
                    s.compressionFormat = AudioCompressionFormat.ADPCM;
                    break;
                case Kind.Medium:
                case Kind.Stinger:
                    s.loadType = AudioClipLoadType.CompressedInMemory;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = 0.7f;
                    break;
                case Kind.Loop:
                    s.loadType = AudioClipLoadType.CompressedInMemory;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = 0.6f;
                    break;
                case Kind.Music:
                    s.loadType = AudioClipLoadType.Streaming;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = 0.55f;
                    break;
            }
            return s;
        }

        static bool InBackground(Kind kind) => kind == Kind.Loop || kind == Kind.Music;

        /// <summary>True when the importer already has the settings the policy wants.</summary>
        public static bool Matches(AudioImporter imp, string path)
        {
            var kind = Classify(path);
            var have = imp.defaultSampleSettings;
            var want = Desired(kind, have);
            return have.loadType == want.loadType && have.compressionFormat == want.compressionFormat &&
                   Mathf.Abs(have.quality - want.quality) < 0.01f && imp.loadInBackground == InBackground(kind);
        }

        static void Set(AudioImporter imp, string path)
        {
            var kind = Classify(path);
            imp.defaultSampleSettings = Desired(kind, imp.defaultSampleSettings);
            imp.loadInBackground = InBackground(kind);
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Folder) || !(assetImporter is AudioImporter imp)) return;
            if (!Matches(imp, assetPath)) Set(imp, assetPath);
        }

        [MenuItem("Tools/Puzzle Game/Audio/Apply import settings", priority = 63)]
        public static void ApplyAll()
        {
            int changed = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Folder.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is AudioImporter imp) || Matches(imp, path)) continue;
                Set(imp, path);
                imp.SaveAndReimport();
                changed++;
            }
            Debug.Log($"[AudioImportPolicy] Import settings applied ({changed} clips changed).");
        }

        /// <summary>Length of a WAV file from its header (0 if it can't be read).</summary>
        public static float WavSeconds(string assetPath)
        {
            var wav = Wav.Read(assetPath, headerOnly: true);
            return wav != null ? wav.seconds : 0f;
        }
    }

    /// <summary>Minimal reader for the project's PCM WAV files (header, or samples mixed to mono).</summary>
    public sealed class Wav
    {
        public int rate, channels;
        public float seconds;
        public float[] mono;

        public static Wav Read(string assetPath, bool headerOnly = false)
        {
            string file = Path.GetFullPath(assetPath);
            if (!File.Exists(file) || !assetPath.EndsWith(".wav", System.StringComparison.OrdinalIgnoreCase)) return null;
            try
            {
                using (var r = new BinaryReader(File.OpenRead(file)))
                {
                    if (new string(r.ReadChars(4)) != "RIFF") return null;
                    r.ReadInt32();
                    if (new string(r.ReadChars(4)) != "WAVE") return null;
                    int bits = 16, format = 1;
                    var wav = new Wav();
                    while (r.BaseStream.Position + 8 <= r.BaseStream.Length)
                    {
                        string id = new string(r.ReadChars(4));
                        int size = r.ReadInt32();
                        long next = r.BaseStream.Position + size + (size & 1);
                        if (id == "fmt ")
                        {
                            format = r.ReadInt16();
                            wav.channels = r.ReadInt16();
                            wav.rate = r.ReadInt32();
                            r.ReadInt32(); r.ReadInt16();
                            bits = r.ReadInt16();
                        }
                        else if (id == "data")
                        {
                            if (wav.rate <= 0 || wav.channels <= 0) return null;
                            int frames = size / (bits / 8) / wav.channels;
                            wav.seconds = frames / (float)wav.rate;
                            if (headerOnly) return wav;
                            if (format != 1 || bits != 16) return null;
                            wav.mono = new float[frames];
                            for (int i = 0; i < frames; i++)
                            {
                                float sum = 0f;
                                for (int c = 0; c < wav.channels; c++) sum += r.ReadInt16() / 32768f;
                                wav.mono[i] = sum / wav.channels;
                            }
                            return wav;
                        }
                        r.BaseStream.Position = next;
                    }
                }
            }
            catch (IOException) { }
            return null;
        }
    }
}
