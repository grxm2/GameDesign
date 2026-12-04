using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Swaps the old Portal_Green prop in the saved main menu for the stage waygate
    /// (BiomeKit.Portal: Forest/Portal_Green frame + ExitPortal, which dresses it with PortalVortex at runtime).
    /// Patches the saved scene in place so the later menu edits (mode select, audio, look) survive.
    /// Safe to run again.
    /// </summary>
    public static class MenuPortalUpgrade
    {
        [MenuItem("Tools/Puzzle Game/Upgrade main menu portal", priority = 93)]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.MainMenuScene), OpenSceneMode.Single);
            Transform old = null;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Portal_Green" && !t.GetComponent<ExitPortal>()) { old = t; break; }
            if (!old) { Debug.Log("[MenuPortal] no old Portal_Green found (already upgraded?)"); return; }

            var parent = old.parent;
            Vector3 pos = old.localPosition;
            float yaw = old.localEulerAngles.y;
            Object.DestroyImmediate(old.gameObject);

            var ctx = new StageContext { scene = scene, puzzle = parent, environment = parent };
            BiomeKit.Reset();
            var go = BiomeKit.Portal(ctx, "Forest/Portal_Green", pos, yaw, null);
            // the diorama turns, so nothing in it may be static-batched
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[MenuPortal] main menu portal upgraded at " + pos);
        }

        /// <summary>Batch: Unity.exe -batchmode -projectPath Final_Game -executeMethod SkyIsle.EditorTools.MenuPortalUpgrade.RunBatch -quit</summary>
        public static void RunBatch() => Run();
    }
}
