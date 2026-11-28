using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    [InitializeOnLoad]
    public static class CoopCourtPreview
    {
        const string Menu = "Tools/Puzzle Game/Preview Co-op Court/";
        const string Forest = Menu + "1. Canopy Relay";
        const string Ruins = Menu + "2. Counterweight Court";
        const string Crystal = Menu + "3. Signal Observatory";

        static CoopCourtPreview() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        [MenuItem(Forest, false, 76)]
        static void PreviewForest() => Play(0);

        [MenuItem(Ruins, false, 77)]
        static void PreviewRuins() => Play(1);

        [MenuItem(Crystal, false, 78)]
        static void PreviewCrystal() => Play(2);

        [MenuItem(Forest, true)]
        [MenuItem(Ruins, true)]
        [MenuItem(Crystal, true)]
        static bool CanPreview() => !EditorApplication.isPlayingOrWillChangePlaymode;

        static void Play(int index)
        {
            if (!CanPreview()) return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[index]));
            SessionState.SetBool(GameFlow.CourtPreviewSessionKey, true);
            EditorApplication.EnterPlaymode();
            if (!Application.isBatchMode) EditorApplication.ExecuteMenuItem("Window/General/Game");
        }

        static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode) SessionState.EraseBool(GameFlow.CourtPreviewSessionKey);
        }
    }
}
