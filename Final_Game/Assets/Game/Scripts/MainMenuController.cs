using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>Main menu: Start Game (always from stage 1), Settings and Quit.</summary>
    public class MainMenuController : MonoBehaviour
    {
        public AudioSource sfx;
        public AudioClip clickClip;
        public Text progressLabel;
        public Text startLabel;
        public Text controlsLabel;
        public Transform orbitPivot;
        public float orbitSpeed = 4f;

        [Header("View mode")]
        [Tooltip("Isometric / split-screen picker shown by Start Game (Tools > Puzzle Game > Build view mode select).")]
        public ModeSelectScreen modeSelect;

        [Header("Settings")]
        public GameObject settingsPanel;
        public Text fullscreenLabel;
        public Slider volumeSlider;
        public Slider musicSlider, effectsSlider;
        public Text qualityLabel, fpsLabel, vsyncLabel, hintsLabel, showFpsLabel, resetLabel;
        float resetArmedUntil;

        void Awake()
        {
            Time.timeScale = 1f;
            GameSettings.Apply();
        }

        void Start()
        {
            // title screen life (logo layers, shine, rays, motes) and, once per launch, the cinematic intro
            if (!GetComponent<TitleScreenFX>()) gameObject.AddComponent<TitleScreenFX>();
            if (!LaunchIntro.Played && !StoryIntroPlayer.Playing) gameObject.AddComponent<LaunchIntro>();
            DynamicGI.UpdateEnvironment();
            if (settingsPanel) settingsPanel.SetActive(false);
            GameSettings.Apply();
            if (volumeSlider) volumeSlider.SetValueWithoutNotify(GameSettings.Master);
            if (musicSlider) musicSlider.SetValueWithoutNotify(GameSettings.Music);
            if (effectsSlider) effectsSlider.SetValueWithoutNotify(GameSettings.Effects);
            RefreshLabels(Screen.fullScreen);
            if (progressLabel) progressLabel.text = "";
        }

        void Update()
        {
            if (orbitPivot) orbitPivot.Rotate(0f, orbitSpeed * Time.deltaTime, 0f, Space.World);
            if (LaunchIntro.Running) return;
            if (settingsPanel && settingsPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape)) CloseSettings();
            if (resetArmedUntil > 0f && Time.unscaledTime > resetArmedUntil) { resetArmedUntil = 0f; RefreshLabels(Screen.fullScreen); }
        }

        /// <summary>How to Play: the playable Training Isle.</summary>
        public void PlayTutorial()
        {
            if (LoadingScreen.Busy || SkyDiveTransition.Busy) return;
            Click();
            GameFlow.LoadTutorial();
        }

        public void StartGame()
        {
            if (LoadingScreen.Busy || SkyDiveTransition.Busy) return;
            if (modeSelect)
            {
                if (modeSelect.IsOpen) return;
                Click();
                modeSelect.Open();
                return;
            }
            Click();
            GameFlow.LoadStage(1);
        }

        // Kept for older scenes that still wire stage buttons; stages are played in order now.
        public void PlayStage(int stageNumber) => StartGame();

        public void OpenSettings()
        {
            Click();
            if (settingsPanel) settingsPanel.SetActive(true);
        }

        public void CloseSettings()
        {
            Click();
            PlayerPrefs.Save();
            if (settingsPanel) settingsPanel.SetActive(false);
        }

        public void ToggleFullscreen()
        {
            Click();
            bool next = !Screen.fullScreen;
            Screen.fullScreen = next;
            RefreshLabels(next);
        }

        public void SetVolume(float value) => GameSettings.Master = value;
        public void SetMusic(float value) => GameSettings.Music = value;
        public void SetEffects(float value) => GameSettings.Effects = value;

        public void CycleQuality()
        {
            Click();
            int n = Mathf.Max(1, QualitySettings.names.Length);
            GameSettings.Quality = (GameSettings.Quality + 1) % n;
            RefreshLabels(Screen.fullScreen);
        }

        public void CycleFps() { Click(); GameSettings.FpsIndex = (GameSettings.FpsIndex + 1) % GameSettings.FpsCaps.Length; RefreshLabels(Screen.fullScreen); }
        public void ToggleVSync() { Click(); GameSettings.VSync = !GameSettings.VSync; RefreshLabels(Screen.fullScreen); }
        public void ToggleHints() { Click(); GameSettings.ShowHints = !GameSettings.ShowHints; RefreshLabels(Screen.fullScreen); }
        public void ToggleShowFps() { Click(); GameSettings.ShowFps = !GameSettings.ShowFps; RefreshLabels(Screen.fullScreen); }

        /// <summary>Two taps: the first arms it, the second wipes stage progress.</summary>
        public void ResetProgress()
        {
            Click();
            if (resetArmedUntil <= 0f) { resetArmedUntil = Time.unscaledTime + 3f; RefreshLabels(Screen.fullScreen); return; }
            resetArmedUntil = 0f;
            GameFlow.ResetProgress();
            RefreshLabels(Screen.fullScreen);
            if (resetLabel) resetLabel.text = "Progress reset!";
            resetArmedUntil = Time.unscaledTime + 2f;
        }

        void RefreshLabels(bool fullscreen)
        {
            if (startLabel) startLabel.text = "Start Game";
            if (fullscreenLabel) fullscreenLabel.text = fullscreen ? "On" : "Off";
            if (qualityLabel) qualityLabel.text = GameSettings.QualityName;
            if (fpsLabel) fpsLabel.text = GameSettings.FpsName;
            if (vsyncLabel) vsyncLabel.text = GameSettings.VSync ? "On" : "Off";
            if (hintsLabel) hintsLabel.text = GameSettings.ShowHints ? "On" : "Off";
            if (showFpsLabel) showFpsLabel.text = GameSettings.ShowFps ? "On" : "Off";
            if (resetLabel) resetLabel.text = resetArmedUntil > 0f ? "Tap again to confirm" : "Reset";
            if (controlsLabel)
                controlsLabel.text = "<color=#9661BF>Two players · one keyboard</color>\n<color=#D9663A>Soar</color>   WASD · Space jump · Q / E height\n<color=#2F8C9C>Sink</color>   Arrows · Right Ctrl jump · , / . weight";
        }

        public void Quit()
        {
            Click();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        internal void Click()
        {
            GameAudio.Play("ui.click");
        }
    }
}
