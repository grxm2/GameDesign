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
        public static void Run() => RunStage(1);

        [MenuItem("Tools/Puzzle Game/Forest V2/Run Ruins co-op playtest", priority = 94)]
        public static void RunRuins() => RunStage(2);

        public static void RunRuinsBatch() => RunStage(2);

        /// <summary>Stage 2 alternate route: Heavy Tide sends Ember up the lift. Writes Reports/Ruins_V2/HeavyLiftReport.md.</summary>
        [MenuItem("Tools/Puzzle Game/Forest V2/Run Ruins heavy-lift playtest", priority = 95)]
        public static void RunRuinsHeavyLift() => RunStage(2, heavyLift: true);

        public static void RunRuinsHeavyLiftBatch() => RunRuinsHeavyLift();

        [MenuItem("Tools/Puzzle Game/Forest V2/Run Sanctuary co-op playtest", priority = 96)]
        public static void RunSanctuary() => RunStage(3);

        public static void RunSanctuaryBatch() => RunStage(3);

        static void RunStage(int stage, bool heavyLift = false)
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetBool(Key, true);
            SessionState.SetInt(Key + ".stage", stage);
            SessionState.SetBool(Key + ".heavyLift", heavyLift);
            SessionState.SetBool(BatchKey, Application.isBatchMode);
            SessionState.SetBool(Key + ".prevEnabled", EditorSettings.enterPlayModeOptionsEnabled);
            SessionState.SetInt(Key + ".prevOpts", (int)EditorSettings.enterPlayModeOptions);
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[stage - 1]), OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        public static void RunBatch() => Run();

        static void OnChange(PlayModeStateChange s)
        {
            if (!SessionState.GetBool(Key, false)) return;
            int stage = SessionState.GetInt(Key + ".stage", 1);
            bool heavyLift = stage == 2 && SessionState.GetBool(Key + ".heavyLift", false);
            if (s == PlayModeStateChange.EnteredPlayMode)
            {
                var go = new GameObject("CoopPlaytest");
                if (stage == 3) go.AddComponent<SanctuaryV2Playtest>();
                else if (heavyLift) go.AddComponent<RuinsV2HeavyLiftPlaytest>();
                else if (stage == 2) go.AddComponent<RuinsV2Playtest>();
                else go.AddComponent<ForestV2Playtest>();
            }
            else if (s == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Key, false);
                EditorSettings.enterPlayModeOptionsEnabled = SessionState.GetBool(Key + ".prevEnabled", false);
                EditorSettings.enterPlayModeOptions = (EnterPlayModeOptions)SessionState.GetInt(Key + ".prevOpts", 0);
                if (!ForestV2Playtest.Finished) { ForestV2Playtest.Log.Add("FAIL Play mode ended before the test finished"); ForestV2Playtest.Passed = false; }
                int pass = 0, fail = 0;
                var sb = new StringBuilder();
                string title = stage == 3 ? "Sanctuary V2" : stage == 2 ? "Ruins V2" : "Forest V2", folder = stage == 3 ? "Sanctuary_V2" : stage == 2 ? "Ruins_V2" : "Forest_V2";
                if (heavyLift) title += " heavy-lift route";
                sb.AppendLine($"# {title} co-op playtest");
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
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", folder));
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, heavyLift ? "HeavyLiftReport.md" : "PlaytestReport.md"), sb.ToString());
                Debug.Log(sb.ToString());
                if (SessionState.GetBool(BatchKey, false)) EditorApplication.Exit(ForestV2Playtest.Passed ? 0 : 3);
            }
        }
    }
}
