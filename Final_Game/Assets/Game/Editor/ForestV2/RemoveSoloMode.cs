using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// One-off cleanup after removing solo mode and the old Waygate chapters: takes the player-count /
    /// solo buttons out of the saved main menu, removes "Solo? Tab swaps" from the saved stage hints and
    /// strips missing scripts from prefabs. Safe to run again.
    /// </summary>
    public static class RemoveSoloMode
    {
        [MenuItem("Tools/Puzzle Game/Forest V2/Remove solo mode from saved scenes", priority = 92)]
        public static void Run()
        {
            // ---- main menu
            var menuScene = EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.MainMenuScene), OpenSceneMode.Single);
            var all = menuScene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToList();
            foreach (var t in all.Where(t => t && (t.name == "PlayerCountButton" || t.name == "ModeButton")).ToList())
            {
                Debug.Log("[RemoveSolo] removed " + t.name);
                Object.DestroyImmediate(t.gameObject);
            }
            // the "Players" row label in Settings, and move the rows below it up into its place
            foreach (var label in Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x.text == "Players").ToList())
            {
                var rt = (RectTransform)label.transform;
                float y = rt.anchoredPosition.y;
                foreach (Transform sib in rt.parent)
                {
                    var srt = sib as RectTransform;
                    if (!srt || srt == rt) continue;
                    if (srt.anchorMin.y > 0.5f && srt.anchoredPosition.y < y - 1f) srt.anchoredPosition += new Vector2(0, 96f);
                }
                Debug.Log("[RemoveSolo] removed settings row 'Players'");
                Object.DestroyImmediate(label.gameObject);
            }
            foreach (var go in menuScene.GetRootGameObjects())
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            EditorSceneManager.MarkSceneDirty(menuScene);
            EditorSceneManager.SaveScene(menuScene);

            // ---- stage hints
            foreach (var name in GameFlow.StageScenes)
            {
                var scene = EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(name), OpenSceneMode.Single);
                int n = 0;
                foreach (var hint in Object.FindObjectsByType<HintZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    string m = hint.message.Replace(" Playing solo? Tab swaps.", "").Replace(" Solo? Press Tab to swap.", "").Replace(" Solo? Tab swaps.", "");
                    if (m != hint.message) { hint.message = m; EditorUtility.SetDirty(hint); n++; }
                }
                foreach (var go in scene.GetRootGameObjects())
                    foreach (var t in go.GetComponentsInChildren<Transform>(true))
                        n += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                if (n > 0) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
                Debug.Log($"[RemoveSolo] {name}: {n} fixes");
            }

            // ---- prefabs with scripts that no longer exist (RuneBallSocket on the old rune ball)
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { AssetIO.Root + "/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                int removed = root.GetComponentsInChildren<Transform>(true).Sum(t => GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject));
                if (removed > 0) { PrefabUtility.SaveAsPrefabAsset(root, path); Debug.Log($"[RemoveSolo] {path}: removed {removed} missing scripts"); }
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
        }

        public static void RunBatch()
        {
            Run();
            PuzzleGameMenu.ConfigureProject();
            var lib = LibraryBuilder.Build();
            ForestV2Stage.Build(lib);
            PuzzleGameMenu.ConfigureBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[RemoveSolo] done");
        }
    }
}
