using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyIsle
{
    /// <summary>How the two players see the stage.</summary>
    public enum ViewMode
    {
        /// <summary>One shared orthographic camera that frames both players (the original view).</summary>
        Isometric = 0,
        /// <summary>Two third-person cameras side by side, one per player.</summary>
        SplitThirdPerson = 1
    }

    /// <summary>
    /// Scene names and stage progression helpers shared by the menu and the in-game HUD.
    /// </summary>
    public static class GameFlow
    {
        public const string GameTitle = "Sink & Soar";

        const string ModeKey = "SkyIsle.ViewMode";
        const string IntroOnPlayKey = "SkyIsle.IntroOnPlay";

        /// <summary>The view chosen on the mode select screen (saved between sessions).</summary>
        public static ViewMode Mode
        {
            get => (ViewMode)Mathf.Clamp(PlayerPrefs.GetInt(ModeKey, 0), 0, 1);
            set { PlayerPrefs.SetInt(ModeKey, (int)value); PlayerPrefs.Save(); }
        }

        /// <summary>Set by the menu's sky-dive transition: the next stage opens with its fly-in shot.</summary>
        public static bool IntroPending;

        /// <summary>True while a camera shot plays: players can't move and the HUD waits.</summary>
        public static bool CinematicPlaying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            IntroPending = false;
            CinematicPlaying = false;
#if UNITY_EDITOR
            // Tools > Puzzle Game > View mode > "Play the fly-in shot when entering Play mode".
            IntroPending = PlayerPrefs.GetInt(IntroOnPlayKey, 0) == 1;
#endif
        }

        public const string MainMenuScene = "MainMenu";

        /// <summary>The playable How to Play island.</summary>
        public const string TutorialScene = "TrainingIsle";
        public const string TutorialTitle = "Training Isle";

        /// <summary>Scenes where the two kids play (stages and the Training Isle).</summary>
        public static bool IsPlayScene(string scene) => scene == TutorialScene || System.Array.IndexOf(StageScenes, scene) >= 0;

        public static void LoadTutorial()
        {
            Time.timeScale = 1f;
            if (LoadingScreen.Load(TutorialScene, "How to Play", TutorialTitle)) return;
            SceneManager.LoadScene(TutorialScene);
        }

        public static readonly string[] StageScenes =
        {
            "Stage1_FloatingForest",
            "Stage2_AncientRuins",
            "Stage3_CrystalSanctuary"
        };

        public static readonly string[] StageTitles =
        {
            "Floating Forest",
            "Ancient Ruins",
            "Crystal Sanctuary"
        };

        const string UnlockKey = "SkyIsle.HighestStage";

        /// <summary>1-based stage number of the active scene, or 0 when not in a stage.</summary>
        public static int CurrentStage
        {
            get
            {
                string active = SceneManager.GetActiveScene().name;
                for (int i = 0; i < StageScenes.Length; i++)
                    if (StageScenes[i] == active) return i + 1;
                return 0;
            }
        }

        public static void LoadStage(int stageNumber)
        {
            stageNumber = Mathf.Clamp(stageNumber, 1, StageScenes.Length);
            Time.timeScale = 1f;
            if (LoadingScreen.Load(StageScenes[stageNumber - 1], $"Stage {stageNumber}", StageTitles[stageNumber - 1])) return;
            SceneManager.LoadScene(StageScenes[stageNumber - 1]);
        }

        public static void LoadMainMenu()
        {
            Time.timeScale = 1f;
            if (LoadingScreen.Load(MainMenuScene, "Back to", GameTitle, 1.1f)) return;
            SceneManager.LoadScene(MainMenuScene);
        }

        public static void RestartCurrent()
        {
            Time.timeScale = 1f;
            var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(scene.path) && !System.Array.Exists(UnityEditor.EditorBuildSettings.scenes,
                entry => entry.enabled && entry.path == scene.path))
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                    scene.path, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            int stage = CurrentStage;
            if (LoadingScreen.Load(scene.name, "Restarting", stage > 0 ? StageTitles[stage - 1] : scene.name == TutorialScene ? TutorialTitle : GameTitle, 0.8f)) return;
            SceneManager.LoadScene(scene.name);
        }

        public static void MarkStageCleared(int stageNumber)
        {
            int best = PlayerPrefs.GetInt(UnlockKey, 1);
            if (stageNumber + 1 > best)
            {
                PlayerPrefs.SetInt(UnlockKey, Mathf.Min(stageNumber + 1, StageScenes.Length));
                PlayerPrefs.Save();
            }
        }

        public static int HighestUnlocked => PlayerPrefs.GetInt(UnlockKey, 1);

        /// <summary>Settings > Reset progress: back to stage 1 unlocked.</summary>
        public static void ResetProgress() { PlayerPrefs.SetInt(UnlockKey, 1); PlayerPrefs.Save(); }
    }
}
