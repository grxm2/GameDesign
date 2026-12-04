using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>Editor menu: Tools &gt; Puzzle Game.</summary>
    public static class PuzzleGameMenu
    {
        public static string ScenePath(string name) => $"{AssetIO.Root}/Scenes/{name}.unity";

        [MenuItem("Tools/Puzzle Game/Generate All Stages", priority = 0)]
        public static void GenerateAll()
        {
            if (!Prepare()) return;
            ConfigureProject();
            var lib = LibraryBuilder.Build();
            StageBuilders.BuildMainMenu(lib);
            ForestV2Stage.Build(lib);   // Forest layout V2 (bigger islands); BiomeStages.BuildStage1 keeps the old layout
            RuinsV2Stage.Build(lib);    // Ruins layout V2; BiomeStages.BuildStage2 keeps the old layout
            SanctuaryV2Stage.Build(lib); // Sanctuary layout V2; BiomeStages.BuildStage3 keeps the old layout
            ConfigureBuildSettings();
            AssetDatabase.SaveAssets();
            if (!Application.isBatchMode) EditorSceneManager.OpenScene(ScenePath(GameFlow.StageScenes[0]));
            Debug.Log("[PuzzleGame] All stages generated.");
        }

        [MenuItem("Tools/Puzzle Game/Generate Asset Library Only", priority = 20)]
        public static void GenerateLibrary()
        {
            ConfigureProject();
            LibraryBuilder.Build();
        }

        [MenuItem("Tools/Puzzle Game/Generate Main Menu", priority = 40)]
        public static void GenerateMenu() => One(StageBuilders.BuildMainMenu, GameFlow.MainMenuScene);

        [MenuItem("Tools/Puzzle Game/Generate Stage 1 - Floating Forest", priority = 41)]
        public static void GenerateStage1() => One(ForestV2Stage.Build, GameFlow.StageScenes[0]);

        [MenuItem("Tools/Puzzle Game/Generate Stage 1 - Floating Forest (old layout)", priority = 44)]
        public static void GenerateStage1Old() => One(BiomeStages.BuildStage1, GameFlow.StageScenes[0]);

        [MenuItem("Tools/Puzzle Game/Generate Stage 2 - Ancient Ruins", priority = 42)]
        public static void GenerateStage2() => One(RuinsV2Stage.Build, GameFlow.StageScenes[1]);

        [MenuItem("Tools/Puzzle Game/Generate Stage 2 - Ancient Ruins (old layout)", priority = 45)]
        public static void GenerateStage2Old() => One(BiomeStages.BuildStage2, GameFlow.StageScenes[1]);

        [MenuItem("Tools/Puzzle Game/Generate Stage 3 - Crystal Sanctuary", priority = 43)]
        public static void GenerateStage3() => One(SanctuaryV2Stage.Build, GameFlow.StageScenes[2]);

        [MenuItem("Tools/Puzzle Game/Generate Stage 3 - Crystal Sanctuary (old layout)", priority = 46)]
        public static void GenerateStage3Old() => One(BiomeStages.BuildStage3, GameFlow.StageScenes[2]);

        static void One(System.Action<Lib> build, string scene)
        {
            if (!Prepare()) return;
            ConfigureProject();
            var lib = LibraryBuilder.Build();
            build(lib);
            ConfigureBuildSettings();
            AssetDatabase.SaveAssets();
            if (!Application.isBatchMode) EditorSceneManager.OpenScene(ScenePath(scene));
        }

        static bool Prepare()
        {
            if (Application.isBatchMode) return true;
            return EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        }

        [MenuItem("Tools/Puzzle Game/Configure Project Settings", priority = 60)]
        public static void ConfigureProject()
        {
            PlayerSettings.productName = GameFlow.GameTitle;
            PlayerSettings.companyName = "SkyIsle Student Project";
            if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;

            // The instructor scripts use UnityEngine.Input – make sure the legacy Input Manager is enabled.
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (settings != null)
            {
                var so = new SerializedObject(settings);
                var p = so.FindProperty("activeInputHandler");
                if (p != null && p.intValue == 1)
                {
                    p.intValue = 2; // Both
                    so.ApplyModifiedProperties();
                    Debug.LogWarning("[PuzzleGame] Active Input Handling set to 'Both' so the instructor's Input-based scripts work. Restart the editor.");
                }
            }

            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.shadows = ShadowQuality.All;
                QualitySettings.shadowDistance = 70f;
                QualitySettings.shadowResolution = ShadowResolution.High;
                QualitySettings.shadowCascades = 2;
                QualitySettings.antiAliasing = 4;
                QualitySettings.pixelLightCount = Mathf.Max(QualitySettings.pixelLightCount, 6);
            }
            QualitySettings.SetQualityLevel(current, false);
            Time.fixedDeltaTime = 1f / 60f;
        }

        public static void ConfigureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath(GameFlow.MainMenuScene), true) };
            foreach (var s in GameFlow.StageScenes) scenes.Add(new EditorBuildSettingsScene(ScenePath(s), true));
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath(GameFlow.TutorialScene)) != null || System.IO.File.Exists(ScenePath(GameFlow.TutorialScene)))
                scenes.Add(new EditorBuildSettingsScene(ScenePath(GameFlow.TutorialScene), true));
            // the story scenes are not generated here, but the game needs them in the build: keep them when they exist
            // (without StoryIntro in the list, CanStreamedLevelBeLoaded is false and Start Game skips the story)
            foreach (var story in new[] { StoryIntroPlayer.SceneName, StoryIntroPlayer.EndingSceneName })
                if (System.IO.File.Exists(ScenePath(story)))
                    scenes.Add(new EditorBuildSettingsScene(ScenePath(story), true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        /// <summary>Batch entry point: Unity.exe -batchmode -projectPath ... -executeMethod SkyIsle.EditorTools.PuzzleGameMenu.GenerateAllBatch -quit</summary>
        public static void GenerateAllBatch()
        {
            GenerateAll();
            bool ok = PuzzleGameValidator.ValidateAll();
            Debug.Log("[PuzzleGame] Validation " + (ok ? "PASSED" : "FOUND ISSUES") + " – see Reports/ValidationReport.md");
        }

        /// <summary>Batch entry point that builds a Windows player into Builds/.</summary>
        public static void BuildWindows()
        {
            ConfigureBuildSettings();
            var opts = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Select(s => s.path).ToArray(),
                locationPathName = "Builds/Windows/RollingRunes.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[PuzzleGame] Build result: {report.summary.result}, size {report.summary.totalSize / (1024 * 1024)} MB, errors {report.summary.totalErrors}");
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
