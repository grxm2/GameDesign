using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Static (edit-time) checks of the generated scenes: missing scripts/materials/meshes,
    /// instructor-script wiring, triggers, build settings and objects floating above the ground.
    /// Writes Reports/ValidationReport.md next to the Assets folder.
    /// </summary>
    public static class PuzzleGameValidator
    {
        [MenuItem("Tools/Puzzle Game/Validate Generated Scenes", priority = 80)]
        public static void ValidateMenu()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            bool ok = ValidateAll();
            EditorUtility.DisplayDialog("Puzzle Game", ok ? "Validation passed. See Reports/ValidationReport.md" : "Validation found issues. See Reports/ValidationReport.md", "OK");
        }

        public static bool ValidateAll()
        {
            var sb = new StringBuilder();
            int errors = 0, warnings = 0;
            void Err(string s) { errors++; sb.AppendLine("- ❌ " + s); }
            void Warn(string s) { warnings++; sb.AppendLine("- ⚠️ " + s); }
            void Ok(string s) { sb.AppendLine("- ✅ " + s); }

            sb.AppendLine("# Validation report");
            sb.AppendLine();
            sb.AppendLine("Generated " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " by Tools > Puzzle Game > Validate.");
            sb.AppendLine();

            var expected = new List<string> { GameFlow.MainMenuScene };
            expected.AddRange(GameFlow.StageScenes);
            var build = EditorBuildSettings.scenes.Select(s => Path.GetFileNameWithoutExtension(s.path)).ToList();
            sb.AppendLine("## Build settings");
            if (expected.SequenceEqual(build)) Ok("Build settings list: " + string.Join(", ", build));
            else Err("Build settings mismatch: " + string.Join(", ", build));
            sb.AppendLine();

            foreach (var name in expected)
            {
                string path = PuzzleGameMenu.ScenePath(name);
                sb.AppendLine("## " + name);
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) { Err("Scene file missing: " + path); continue; }
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                Physics.SyncTransforms();
                var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToList();
                var names = new HashSet<string>(all.Select(g => g.name));

                int missingScripts = all.Sum(g => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(g));
                if (missingScripts == 0) Ok($"No missing scripts ({all.Count} objects)"); else Err($"{missingScripts} missing script references");

                int badMat = 0, badMesh = 0;
                foreach (var r in all.Select(g => g.GetComponent<Renderer>()).Where(r => r != null))
                {
                    foreach (var m in r.sharedMaterials)
                        if (m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader") badMat++;
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh == null) badMesh++;
                }
                if (badMat == 0) Ok("All renderers have valid materials/shaders"); else Err($"{badMat} missing/broken materials");
                if (badMesh == 0) Ok("All mesh filters have meshes"); else Err($"{badMesh} empty mesh filters");
                int badCols = all.Select(g => g.GetComponent<MeshCollider>()).Count(c => c != null && c.sharedMesh == null);
                if (badCols == 0) Ok("All mesh colliders have meshes"); else Err($"{badCols} mesh colliders without mesh");

                if (name == GameFlow.MainMenuScene)
                {
                    var menu = Object.FindFirstObjectByType<MainMenuController>();
                    if (menu != null) Ok("MainMenuController present"); else Err("MainMenuController missing");
                    CheckButtons(all, Ok, Err);
                    sb.AppendLine();
                    continue;
                }

                // player & camera
                var player = GameObject.Find("Player");
                if (player != null && player.GetComponent<TravelerMovement>() && player.GetComponent<CapsuleCollider>() && player.GetComponent<CanJump>() && player.GetComponent<Rigidbody>())
                    Ok("Player uses capsule walking + CanJump with a Rigidbody");
                else Err("Player missing or missing TravelerMovement/CapsuleCollider/CanJump/Rigidbody");
                var follow = Object.FindFirstObjectByType<CameraFollow>();
                if (follow != null && follow.target == player?.transform && follow.GetComponent<Camera>().orthographic)
                    Ok("Orthographic camera follows the player through instructor CameraFollow");
                else Err("Camera/CameraFollow not set up");

                // instructor scripts wiring
                var cloneNames = new HashSet<string>(Object.FindObjectsByType<HitAndClone>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Where(c => c.sourcePrefab != null).Select(c => c.sourcePrefab.name + "(Clone)"));
                bool NameExists(string n) => names.Contains(n) || cloneNames.Contains(n);
                var counts = new Dictionary<string, int>();
                void Count(string k) { counts.TryGetValue(k, out int v); counts[k] = v + 1; }

                foreach (var c in Object.FindObjectsByType<HitAndShowHide>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    Count("HitAndShowHide");
                    if (!NameExists(c.objectName)) Err($"{c.name}: HitAndShowHide checks unknown object '{c.objectName}'");
                    if (c.target == null) Err($"{c.name}: HitAndShowHide target missing");
                    if (!HasTrigger(c.gameObject)) Err($"{c.name}: HitAndShowHide uses Trigger but has no trigger collider");
                }
                foreach (var c in Object.FindObjectsByType<HitAndPlayAnimation>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    Count("HitAndPlayAnimation");
                    if (!NameExists(c.objectName)) Err($"{c.name}: HitAndPlayAnimation checks unknown object '{c.objectName}'");
                    if (c.target == null) Err($"{c.name}: HitAndPlayAnimation target missing");
                    else
                    {
                        if (!string.IsNullOrEmpty(c.enterAnimName) && c.target.GetClip(c.enterAnimName) == null) Err($"{c.name}: clip '{c.enterAnimName}' not on {c.target.name}");
                        if (!string.IsNullOrEmpty(c.exitAnimName) && c.target.GetClip(c.exitAnimName) == null) Err($"{c.name}: clip '{c.exitAnimName}' not on {c.target.name}");
                    }
                }
                foreach (var c in Object.FindObjectsByType<HitAndClone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    Count("HitAndClone");
                    if (c.sourcePrefab == null || c.startPosition == null) Err($"{c.name}: HitAndClone source/start missing");
                    if (!NameExists(c.objectName)) Err($"{c.name}: HitAndClone checks unknown object '{c.objectName}'");
                }
                foreach (var c in Object.FindObjectsByType<HitAndDestroy>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    Count("HitAndDestroy");
                    if (!NameExists(c.objectName)) Err($"{c.name}: HitAndDestroy checks unknown object '{c.objectName}'");
                    if (!c.destroySelf && c.target == null) Err($"{c.name}: HitAndDestroy target missing");
                }
                foreach (var c in Object.FindObjectsByType<HitAndSetTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    Count("HitAndSetTransform");
                    if (!NameExists(c.objectName)) Err($"{c.name}: HitAndSetTransform checks unknown object '{c.objectName}'");
                    if (!c.onSelf && c.target == null) Err($"{c.name}: HitAndSetTransform target missing");
                    if (c.position.y < -5f) Err($"{c.name}: respawn position is below the stage");
                }
                Ok("Instructor scripts used: " + string.Join(", ", counts.Select(kv => $"{kv.Key} ×{kv.Value}")));

                // HUD / completion
                var hud = Object.FindFirstObjectByType<GameHUD>();
                var panel = hud != null ? (hud.finalCompletePanel != null ? hud.finalCompletePanel : hud.stageCompletePanel) : null;
                bool portalWired = Object.FindObjectsByType<HitAndShowHide>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Any(s => s.target == panel && s.action == HitAndShowHide.ShowHide.Show && s.objectName == "Player")
                    || Object.FindObjectsByType<ExitPortal>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Any(p => p.completePanel == panel);   // co-op waygate: both players must step in
                if (hud != null && panel != null && portalWired) Ok("Exit portal shows the completion panel (" + panel.name + ")");
                else Err("Completion flow not wired");
                CheckButtons(all, Ok, Err);

                // floating props
                int floating = 0;
                foreach (var groupName in new[] { "Level/Environment", "Level/Environment/Ruins", "Level/Environment/Props" })
                {
                    var group = GameObject.Find(groupName);
                    if (group == null) continue;
                    foreach (Transform t in group.transform)
                    {
                        if (t.name.StartsWith("Path_") || t.name == "Foliage" || t.name == "Ruins" || t.name == "Props") continue;
                        var origin = t.position + Vector3.up * 0.4f;
                        var hits = Physics.RaycastAll(origin, Vector3.down, 1.2f, ~0, QueryTriggerInteraction.Ignore);
                        if (!hits.Any(h => !h.collider.transform.IsChildOf(t))) { floating++; Warn($"'{t.name}' at {t.position} has no ground directly below"); }
                    }
                }
                if (floating == 0) Ok("All environment props stand on ground");
                sb.AppendLine();
            }

            sb.AppendLine("## Summary");
            sb.AppendLine($"Errors: {errors}, warnings: {warnings}");
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports"));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "ValidationReport.md"), sb.ToString());
            Debug.Log(sb.ToString());
            return errors == 0;
        }

        static bool HasTrigger(GameObject go) => go.GetComponents<Collider>().Any(c => c.isTrigger);

        static void CheckButtons(List<GameObject> all, System.Action<string> ok, System.Action<string> err)
        {
            int empty = 0, total = 0;
            foreach (var b in all.Select(g => g.GetComponent<UnityEngine.UI.Button>()).Where(b => b != null))
            {
                total++;
                if (b.onClick.GetPersistentEventCount() == 0 || b.onClick.GetPersistentTarget(0) == null) empty++;
            }
            if (empty == 0) ok($"All {total} UI buttons have persistent click handlers"); else err($"{empty} UI buttons without handlers");
        }
    }
}
