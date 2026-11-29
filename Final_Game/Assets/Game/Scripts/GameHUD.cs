using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>
    /// In-stage HUD: stage label, objective line, contextual hints, pause menu,
    /// restart and stage-complete flow. Keyboard: Esc = pause, R = restart.
    /// Stage completion is triggered by the instructor's HitAndShowHide script on the
    /// exit portal, which shows a panel carrying <see cref="StageCompletePanel"/>.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        public static GameHUD Instance { get; private set; }
        public LocalCoopSession Coop { get; private set; }

        [Header("Stage")]
        public int stageNumber = 1;
        public string stageTitle = "Floating Forest";
        [TextArea] public string objective = "Reach the portal.";

        [Header("Labels")]
        public Text stageLabel;
        public Text objectiveLabel;
        public Text hintLabel;
        public CanvasGroup hintGroup;

        [Header("Panels")]
        public GameObject pausePanel;
        public GameObject stageCompletePanel;
        public GameObject finalCompletePanel;

        [Header("Audio")]
        public AudioSource sfx;
        public AudioClip clickClip;
        public AudioClip chimeClip;
        public AudioClip pickupClip;

        [Header("Timing")]
        [Tooltip("Physics step used by the game. 1/60 keeps the instructor's CanJump input reliable at 60 FPS.")]
        public float fixedTimestep = 1f / 60f;

        float hintTimer;
        bool completed;

        public bool IsPaused => pausePanel != null && pausePanel.activeSelf;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = fixedTimestep;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            if (pausePanel) pausePanel.SetActive(false);
            if (stageCompletePanel) stageCompletePanel.SetActive(false);
            if (finalCompletePanel) finalCompletePanel.SetActive(false);
            if (hintGroup) hintGroup.alpha = 0f;
            if (System.Array.IndexOf(GameFlow.StageScenes, gameObject.scene.name) >= 0)
            {
                // Both characters are always in a stage: co-op splits the keyboard, solo swaps with Tab.
                Coop = gameObject.AddComponent<LocalCoopSession>();
                Coop.StartSession(!GameFlow.LocalCoop);
                var controls = transform.Find("ControlsHint").GetComponent<Text>();
                controls.text = GameFlow.LocalCoop
                    ? "<color=#D9663A>Ember</color>  WASD · Space jump · Q/E height      <color=#2F8C9C>Tide</color>  Arrows · Right Ctrl/Option jump · , / . weight      R restart · Esc pause"
                    : "WASD move · Space jump · Q/E use power · <color=#D9663A>Tab</color> swap Ember / Tide      R restart · Esc pause";
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            DynamicGI.UpdateEnvironment();
            if (stageLabel) stageLabel.text = $"STAGE {stageNumber}  ·  {stageTitle.ToUpperInvariant()}";
            SetObjective(objective);
        }

        void Update()
        {
            if (!completed)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
                {
                    if (IsPaused) Resume(); else Pause();
                }
                if (Input.GetKeyDown(KeyCode.R))
                {
                    Restart();
                }
            }

            if (hintGroup && hintTimer > 0f)
            {
                hintTimer -= Time.unscaledDeltaTime;
                float target = hintTimer > 0f ? 1f : 0f;
                hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, target, Time.unscaledDeltaTime * 3f);
            }
            else if (hintGroup && hintGroup.alpha > 0f)
            {
                hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, 0f, Time.unscaledDeltaTime * 3f);
            }
        }

        public void SetObjective(string text)
        {
            objective = text;
            if (objectiveLabel) objectiveLabel.text = text;
        }

        public void ShowHint(string text, float duration)
        {
            if (!hintLabel) return;
            hintLabel.text = text;
            hintTimer = Mathf.Max(0.5f, duration);
        }

        public void Pause()
        {
            if (completed || pausePanel == null) return;
            PlayClick();
            pausePanel.SetActive(true);
            Time.timeScale = 0f;
        }

        public void Resume()
        {
            PlayClick();
            if (pausePanel) pausePanel.SetActive(false);
            if (!completed) Time.timeScale = 1f;
        }

        public void Restart()
        {
            PlayClick();
            GameFlow.RestartCurrent();
        }

        public void LoadMainMenu()
        {
            PlayClick();
            GameFlow.LoadMainMenu();
        }

        public void LoadNextStage()
        {
            PlayClick();
            if (stageNumber >= GameFlow.StageScenes.Length) GameFlow.LoadMainMenu();
            else GameFlow.LoadStage(stageNumber + 1);
        }

        public void PlayFromFirstStage()
        {
            PlayClick();
            GameFlow.LoadStage(1);
        }

        /// <summary>Called by <see cref="StageCompletePanel"/> when the portal reveals it.</summary>
        public void OnStageComplete(StageCompletePanel panel)
        {
            if (completed) return;
            completed = true;
            if (pausePanel) pausePanel.SetActive(false);
            if (hintGroup) hintGroup.alpha = 0f;
            if (GameFlow.CurrentStage != 0) GameFlow.MarkStageCleared(stageNumber);
            if (sfx && chimeClip) sfx.PlayOneShot(chimeClip);
            Time.timeScale = 0f;
        }

        public bool IsCompleted => completed;

        public void PlayClick()
        {
            if (sfx && clickClip) sfx.PlayOneShot(clickClip, 0.6f);
        }

        public void PlayPickup()
        {
            if (sfx && pickupClip) sfx.PlayOneShot(pickupClip);
        }
    }
}
