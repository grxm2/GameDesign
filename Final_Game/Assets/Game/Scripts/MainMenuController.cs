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

        const string VolumeKey = "SkyIsle.Volume";

        void Awake()
        {
            Time.timeScale = 1f;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
        }

        void Start()
        {
            DynamicGI.UpdateEnvironment();
            if (settingsPanel) settingsPanel.SetActive(false);
            float volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
            AudioListener.volume = volume;
            if (volumeSlider) volumeSlider.SetValueWithoutNotify(volume);
            RefreshLabels(Screen.fullScreen);
            if (progressLabel) progressLabel.text = "";
        }

        void Update()
        {
            if (orbitPivot) orbitPivot.Rotate(0f, orbitSpeed * Time.deltaTime, 0f, Space.World);
            if (settingsPanel && settingsPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape)) CloseSettings();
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

        public void SetVolume(float value)
        {
            AudioListener.volume = value;
            PlayerPrefs.SetFloat(VolumeKey, value);
        }

        void RefreshLabels(bool fullscreen)
        {
            if (startLabel) startLabel.text = "Start Game";
            if (fullscreenLabel) fullscreenLabel.text = fullscreen ? "On" : "Off";
            if (controlsLabel)
                controlsLabel.text = "<color=#B8743F>Two players · one keyboard</color>\n<color=#D9663A>Ember</color>   WASD · Space jump · Q / E height\n<color=#2F8C9C>Tide</color>   Arrows · Right Ctrl jump · , / . weight";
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
            if (sfx && clickClip) sfx.PlayOneShot(clickClip, 0.6f);
        }
    }
}
