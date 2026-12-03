using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Player settings, saved in PlayerPrefs and applied on every start-up: master / music / effects volume,
    /// graphics quality, frame-rate cap, V-Sync, in-world hints and an FPS counter.
    /// A hidden driver rescales every AudioSource (long loops count as music, everything else as effects).
    /// </summary>
    public static class GameSettings
    {
        const string K = "SkyIsle.";
        public static readonly int[] FpsCaps = { 30, 60, 120, -1 };

        public static float Master { get => PlayerPrefs.GetFloat(K + "Volume", 1f); set { PlayerPrefs.SetFloat(K + "Volume", Mathf.Clamp01(value)); Apply(); } }
        public static float Music { get => PlayerPrefs.GetFloat(K + "Music", 1f); set { PlayerPrefs.SetFloat(K + "Music", Mathf.Clamp01(value)); } }
        public static float Effects { get => PlayerPrefs.GetFloat(K + "Effects", 1f); set { PlayerPrefs.SetFloat(K + "Effects", Mathf.Clamp01(value)); } }

        public static int Quality
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(K + "Quality", QualitySettings.GetQualityLevel()), 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            set { PlayerPrefs.SetInt(K + "Quality", value); Apply(); }
        }
        public static string QualityName => QualitySettings.names.Length > 0 ? QualitySettings.names[Quality] : "Default";

        public static int FpsIndex { get => Mathf.Clamp(PlayerPrefs.GetInt(K + "FpsCap", 1), 0, FpsCaps.Length - 1); set { PlayerPrefs.SetInt(K + "FpsCap", value); Apply(); } }
        public static string FpsName => FpsCaps[FpsIndex] < 0 ? "Unlimited" : FpsCaps[FpsIndex] + " FPS";

        public static bool VSync { get => PlayerPrefs.GetInt(K + "VSync", 0) == 1; set { PlayerPrefs.SetInt(K + "VSync", value ? 1 : 0); Apply(); } }
        public static bool ShowHints { get => PlayerPrefs.GetInt(K + "Hints", 1) == 1; set => PlayerPrefs.SetInt(K + "Hints", value ? 1 : 0); }
        public static bool ShowFps { get => PlayerPrefs.GetInt(K + "ShowFps", 0) == 1; set => PlayerPrefs.SetInt(K + "ShowFps", value ? 1 : 0); }

        public static void Apply()
        {
            AudioListener.volume = Master;
            if (QualitySettings.names.Length > 0 && QualitySettings.GetQualityLevel() != Quality) QualitySettings.SetQualityLevel(Quality, true);
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = FpsCaps[FpsIndex];
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Apply();
            if (Object.FindAnyObjectByType<Driver>()) return;
            var go = new GameObject("GameSettingsDriver") { hideFlags = HideFlags.HideInHierarchy };
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Driver>();
        }

        class Driver : MonoBehaviour
        {
            readonly Dictionary<AudioSource, float[]> seen = new Dictionary<AudioSource, float[]>();   // source -> { base volume, volume we set }
            float next, dtAvg = 1f / 60f;
            GUIStyle style;

            void Update()
            {
                dtAvg = Mathf.Lerp(dtAvg, Time.unscaledDeltaTime, 0.05f);
                if (Time.unscaledTime < next) return;
                next = Time.unscaledTime + 0.1f;
                float music = Music, fx = Effects;
                int liveCount = 0;
                foreach (var s in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                {
                    liveCount++;
                    if (!seen.TryGetValue(s, out var v)) { v = new[] { s.volume, -1f }; seen[s] = v; }
                    else if (!Mathf.Approximately(s.volume, v[1])) v[0] = s.volume;   // somebody else changed it: new base
                    bool isMusic = s.loop && s.clip && s.clip.length > 15f;
                    float applied = v[0] * (isMusic ? music : fx);
                    s.volume = applied; v[1] = applied;
                }
                if (seen.Count > liveCount + 64) { var drop = new List<AudioSource>(); foreach (var k in seen.Keys) if (!k) drop.Add(k); foreach (var k in drop) seen.Remove(k); }
            }

            void OnGUI()
            {
                if (!ShowFps) return;
                if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperRight, normal = { textColor = new Color(1f, 0.97f, 0.85f) } };
                float s = Screen.height / 1080f;
                GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
                var r = new Rect(Screen.width / s - 180f, 14f, 164f, 34f);
                GUI.color = new Color(0.23f, 0.16f, 0.29f, 0.9f);
                GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), Mathf.RoundToInt(1f / Mathf.Max(0.0001f, dtAvg)) + " FPS", style);
                GUI.color = Color.white;
                GUI.Label(r, Mathf.RoundToInt(1f / Mathf.Max(0.0001f, dtAvg)) + " FPS", style);
            }
        }
    }
}
