using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Player settings, saved in PlayerPrefs and applied on every start-up: master / music / effects volume
    /// (stored and applied by GameAudio's mixer), graphics quality, frame-rate cap, V-Sync, in-world hints and an FPS counter.
    /// </summary>
    public static class GameSettings
    {
        const string K = "SkyIsle.";
        public static readonly int[] FpsCaps = { 30, 60, 120, -1 };

        // Volumes live in GameAudio (mixer buses); these keep the settings UI's API.
        public static float Master { get => GameAudio.GetVolume(AudioBus.Master); set => GameAudio.SetVolume(AudioBus.Master, value); }
        public static float Music { get => GameAudio.GetVolume(AudioBus.Music); set => GameAudio.SetVolume(AudioBus.Music, value); }
        /// <summary>Sound effects bus (UI clicks ride on it too).</summary>
        public static float Effects { get => GameAudio.GetVolume(AudioBus.SFX); set => GameAudio.SetVolume(AudioBus.SFX, value); }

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
            // Volume is handled by the GameAudio mixer; this driver only draws the FPS counter.
            float dtAvg = 1f / 60f;
            GUIStyle style;

            void Update()
            {
                dtAvg = Mathf.Lerp(dtAvg, Time.unscaledDeltaTime, 0.05f);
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
