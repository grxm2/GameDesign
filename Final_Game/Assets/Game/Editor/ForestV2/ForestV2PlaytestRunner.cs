using System.IO;
using System.Text;
using SkyIsle.Testing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Runs <see cref="ForestV2Playtest"/> on Stage 1 in co-op play mode and writes Reports/Forest_V2/PlaytestReport.md.
    /// Batch (no -quit): Unity.exe -batchmode -projectPath ... -executeMethod SkyIsle.EditorTools.ForestV2PlaytestRunner.RunBatch
    /// </summary>
    [InitializeOnLoad]
    public static class ForestV2PlaytestRunner
    {
        const string Key = "SkyIsle.ForestV2.Playtest";
        const string BatchKey = "SkyIsle.ForestV2.Batch";

        static ForestV2PlaytestRunner()
        {
            EditorApplication.playModeStateChanged -= OnChange;
            EditorApplication.playModeStateChanged += OnChange;
        }

        [MenuItem("Tools/Puzzle Game/Forest V2/Run co-op playtest", priority = 91)]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetBool(Key, true);
            SessionState.SetBool(BatchKey, Application.isBatchMode);
            SessionState.SetBool(Key + ".prevEnabled", EditorSettings.enterPlayModeOptionsEnabled);
            SessionState.SetInt(Key + ".prevOpts", (int)EditorSettings.enterPlayModeOptions);
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[0]), OpenSceneMode.Single);
            SessionState.EraseBool(GameFlow.SoloPlaytestSessionKey);   // co-op: two players
            EditorApplication.isPlaying = true;
        }

        public static void RunBatch() => Run();

        static void OnChange(PlayModeStateChange s)
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (s == PlayModeStateChange.EnteredPlayMode)
                new GameObject("ForestV2Playtest").AddComponent<ForestV2Playtest>();
            else if (s == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Key, false);
                EditorSettings.enterPlayModeOptionsEnabled = SessionState.GetBool(Key + ".prevEnabled", false);
                EditorSettings.enterPlayModeOptions = (EnterPlayModeOptions)SessionState.GetInt(Key + ".prevOpts", 0);
                if (!ForestV2Playtest.Finished) { ForestV2Playtest.Log.Add("FAIL Play mode ended before the test finished"); ForestV2Playtest.Passed = false; }
                int pass = 0, fail = 0;
                var sb = new StringBuilder();
                sb.AppendLine("# Forest V2 co-op playtest");
                sb.AppendLine();
                sb.AppendLine($"Unity {Application.unityVersion}, {System.DateTime.Now:yyyy-MM-dd HH:mm}. Two players (Ember + Tide) steered with the movement input the keyboard uses; powers changed with PlayerAbility.SetLevel, jumps through CanJump; real physics.");
                sb.AppendLine();
                foreach (var l in ForestV2Playtest.Log)
                {
                    sb.AppendLine("- " + l);
                    if (l.StartsWith("PASS")) pass++;
                    if (l.StartsWith("FAIL")) fail++;
                }
                sb.AppendLine();
                sb.AppendLine($"**Result: {pass} passed, {fail} failed.**");
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", "Forest_V2"));
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "PlaytestReport.md"), sb.ToString());
                Debug.Log(sb.ToString());
                if (SessionState.GetBool(BatchKey, false)) EditorApplication.Exit(ForestV2Playtest.Passed ? 0 : 3);
            }
        }
    }
}
