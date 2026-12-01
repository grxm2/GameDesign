using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyIsle
{
    /// <summary>
    /// Scene names and stage progression helpers shared by the menu and the in-game HUD.
    /// </summary>
    public static class GameFlow
    {
        public const string MainMenuScene = "MainMenu";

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
            if (LoadingScreen.Load(MainMenuScene, "Back to", "Waygate Isles", 1.1f)) return;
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
            if (LoadingScreen.Load(scene.name, "Restarting", stage > 0 ? StageTitles[stage - 1] : "Waygate Isles", 0.8f)) return;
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
    }
}
