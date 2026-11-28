using System.IO;
using System.Text;
using SkyIsle.Testing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Runs <see cref="AutoPlaytest"/> on all three stages in play mode and writes
    /// Reports/PlaytestReport.md. Batch: -executeMethod SkyIsle.EditorTools.PlaytestRunner.RunBatch (no -quit).
    /// </summary>
    [InitializeOnLoad]
    public static class PlaytestRunner
    {
        const string StateKey = "SkyIsle.Playtest.Stage";
        const string BatchKey = "SkyIsle.Playtest.Batch";
        static bool prevOptsEnabled;
        static EnterPlayModeOptions prevOpts;

        static PlaytestRunner()
        {
            EditorApplication.playModeStateChanged -= OnChange;
            EditorApplication.playModeStateChanged += OnChange;
        }

        [MenuItem("Tools/Puzzle Game/Run Automated Playtest (all stages)", priority = 81)]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.EraseString("Waygate.TestHistory");
            SessionState.SetBool("Waygate.AllPassed", true);
            AutoPlaytest.Log.Clear();
            AutoPlaytest.Passed = true;
            prevOptsEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            prevOpts = EditorSettings.enterPlayModeOptions;
            // keep static test state alive across play mode entry
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            SessionState.SetInt(StateKey, 0);
            SessionState.SetBool(BatchKey, Application.isBatchMode);
            NextStage();
        }

        public static void RunBatch() => Run();

        static void NextStage()
        {
            int stage = SessionState.GetInt(StateKey, 0) + 1;
            SessionState.SetInt(StateKey, stage);
            if (stage > GameFlow.StageScenes.Length) { Finish(); return; }
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[stage - 1]), OpenSceneMode.Single);
            AutoPlaytest.Stage = stage;
            AutoPlaytest.Finished = false;
            SessionState.SetBool(GameFlow.SoloPlaytestSessionKey, true);
            EditorApplication.isPlaying = true;
        }

        static void OnChange(PlayModeStateChange s)
        {
            int stage = SessionState.GetInt(StateKey, 0);
            if (stage <= 0) return;
            if (s == PlayModeStateChange.EnteredPlayMode)
            {
                AutoPlaytest.Stage = stage;
                AutoPlaytest.Log.Clear();
                AutoPlaytest.Passed = true;
                new GameObject("AutoPlaytest").AddComponent<AutoPlaytest>();
            }
            else if (s == PlayModeStateChange.EnteredEditMode)
            {
                if (!AutoPlaytest.Finished)
                {
                    AutoPlaytest.Log.Add($"FAIL [Stage {stage}] Play mode ended before the test finished");
                    AutoPlaytest.Passed = false;
                }
                SessionState.SetString("Waygate.TestHistory", SessionState.GetString("Waygate.TestHistory", "") + string.Join("\n", AutoPlaytest.Log) + "\n");
                SessionState.SetBool("Waygate.AllPassed", SessionState.GetBool("Waygate.AllPassed", true) && AutoPlaytest.Passed);
                EditorApplication.delayCall += NextStage;
            }
        }

        static void Finish()
        {
            SessionState.SetInt(StateKey, 0);
            EditorSettings.enterPlayModeOptionsEnabled = prevOptsEnabled;
            EditorSettings.enterPlayModeOptions = prevOpts;
            var sb = new StringBuilder();
            sb.AppendLine("# Automated playtest report");
            sb.AppendLine();
            sb.AppendLine("Run " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " in the Unity editor (play mode, real physics).");
            sb.AppendLine("The test drives TravelerMovement and requests jumps through CanJump. Contacts, pushing and stage triggers use real physics.");
            sb.AppendLine();
            AutoPlaytest.Passed = SessionState.GetBool("Waygate.AllPassed", false);
            foreach (var l in SessionState.GetString("Waygate.TestHistory", "").Split('\n')) if (l.Length > 0) sb.AppendLine("- " + l);
            sb.AppendLine();
            sb.AppendLine("**Result: " + (AutoPlaytest.Passed ? "ALL CHECKS PASSED" : "SOME CHECKS FAILED") + "**");
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports"));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "PlaytestReport.md"), sb.ToString());
            Debug.Log(sb.ToString());
            if (SessionState.GetBool(BatchKey, false)) EditorApplication.Exit(AutoPlaytest.Passed ? 0 : 3);
        }
    }
}
