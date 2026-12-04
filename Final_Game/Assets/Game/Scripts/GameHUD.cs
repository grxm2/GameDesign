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
        AbilityHUD abilityHud;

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
            if (GameFlow.IsPlayScene(gameObject.scene.name))
            {
                // Both characters are always in a stage and share one keyboard.
                Coop = gameObject.AddComponent<LocalCoopSession>();
                Coop.StartSession();
                abilityHud = GetComponentInChildren<AbilityHUD>(true);
                if (transform.Find("PauseButton") is RectTransform pause)
                    ViewSwitchButton.Attach(this, pause, abilityHud && abilityHud.emberRing ? abilityHud.emberRing.sprite : null);
            }
        }

        public const string IsoControlsText = "<color=#D9663A>Soar</color>  WASD · Space jump · Q/E height      <color=#2F8C9C>Sink</color>  Arrows · Right Ctrl/Option jump · , / . weight      R restart · Esc pause";

        /// <summary>The controls strip along the bottom of the HUD (changes with the view).</summary>
        public void SetControlsText(string value)
        {
            var controls = transform.Find("ControlsHint");
            if (controls && controls.TryGetComponent<Text>(out var text)) text.text = value;
        }

        internal void RefreshViewLayout()
        {
            SetControlsText(Coop.IsoActive ? IsoControlsText : SplitScreenRig.ControlsText);
            if (abilityHud) abilityHud.SetSplitLayout(!Coop.IsoActive);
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
            if (Coop) RefreshViewLayout();
        }

        void Update()
        {
            // The opening camera shot owns Esc / Space / Enter (they speed it up).
            if (!completed && !GameFlow.CinematicPlaying)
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
            objective = CastNames.Apply(text);
            if (objectiveLabel) objectiveLabel.text = objective;
        }

        public void ShowHint(string text, float duration)
        {
            if (!hintLabel || !GameSettings.ShowHints) return;
            hintLabel.text = CastNames.Apply(text);
            hintTimer = Mathf.Max(0.5f, duration);
        }

        public void Pause()
        {
            if (completed || pausePanel == null || GameFlow.CinematicPlaying) return;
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
            if (PortalTunnel.Warping) return;
            PlayClick();
            if (stageNumber >= GameFlow.StageScenes.Length) GameFlow.LoadMainMenu();
            else if (PortalTunnel.Active) PortalTunnel.Active.WarpTo(GameFlow.StageScenes[stageNumber]);
            else GameFlow.LoadStage(stageNumber + 1);
        }

        public void PlayFromFirstStage()
        {
            if (PortalTunnel.Warping) return;
            PlayClick();
            if (PortalTunnel.Active) PortalTunnel.Active.WarpTo(GameFlow.StageScenes[0]);
            else GameFlow.LoadStage(1);
        }

        /// <summary>The stage-clear (or final) card currently showing, if any.</summary>
        public GameObject ActiveCompletePanel =>
            stageCompletePanel && stageCompletePanel.activeSelf ? stageCompletePanel :
            finalCompletePanel && finalCompletePanel.activeSelf ? finalCompletePanel : null;

        /// <summary>Called by <see cref="StageCompletePanel"/> when the portal reveals it.</summary>
        public void OnStageComplete(StageCompletePanel panel)
        {
            if (completed) return;
            completed = true;
            if (pausePanel) pausePanel.SetActive(false);
            if (hintGroup) hintGroup.alpha = 0f;
            if (GameFlow.CurrentStage != 0) GameFlow.MarkStageCleared(stageNumber);
            MusicPlayer.StageClear(panel != null && panel.isFinal);
            Time.timeScale = 0f;
        }

        public bool IsCompleted => completed;

        public void PlayClick()
        {
            GameAudio.Play("ui.click");
        }

        public void PlayPickup()
        {
            GameAudio.Play("pickup");
        }
    }
}
