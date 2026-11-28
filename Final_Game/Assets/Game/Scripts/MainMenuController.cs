using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>Main menu: start game, stage select and quit.</summary>
    public class MainMenuController : MonoBehaviour
    {
        public AudioSource sfx;
        public AudioClip clickClip;
        public Text progressLabel;
        public Text modeLabel;
        public Text startLabel;
        public Text controlsLabel;
        public Transform orbitPivot;
        public float orbitSpeed = 4f;

        void Awake()
        {
            Time.timeScale = 1f;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
        }

        void Start()
        {
            DynamicGI.UpdateEnvironment();
            RefreshModeLabels();
            if (progressLabel)
            {
                int best = GameFlow.HighestUnlocked;
                progressLabel.text = best > 1 ? $"Furthest stage reached: {best}" : "";
            }
        }

        void Update()
        {
            if (orbitPivot) orbitPivot.Rotate(0f, orbitSpeed * Time.deltaTime, 0f, Space.World);
        }

        public void StartGame()
        {
            Click();
            GameFlow.LoadStage(1);
        }

        public void PlayStage(int stageNumber)
        {
            Click();
            GameFlow.LoadStage(stageNumber);
        }

        public void ToggleLocalCoop()
        {
            Click();
            GameFlow.LocalCoop = !GameFlow.LocalCoop;
            RefreshModeLabels();
        }

        void RefreshModeLabels()
        {
            if (startLabel) startLabel.text = GameFlow.LocalCoop ? "Play Co-op" : "Play Solo";
            if (modeLabel) modeLabel.text = GameFlow.LocalCoop ? "Switch to Solo" : "Switch to Co-op";
            if (controlsLabel)
                controlsLabel.text = GameFlow.LocalCoop
                    ? "SHARED KEYBOARD\nP1 Ember: WASD · Space · E interact · F test\nP2 Tide: Arrows · Right Ctrl · Right Shift interact · / test"
                    : "SOLO CONTROLS\nWalk with WASD or the arrow keys. Jump with Space.\nE interacts · F tests a unit · Q resets a puzzle";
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

        void Click()
        {
            if (sfx && clickClip) sfx.PlayOneShot(clickClip, 0.6f);
        }
    }
}
