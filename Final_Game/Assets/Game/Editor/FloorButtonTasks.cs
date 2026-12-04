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
    /// Floor button tools: rebuild every stage, audit each button against the FloorButtonKit rules, and render
    /// close-ups (idle / pressed / low side view). The open editor can be driven without clicking: write
    /// "stages", "audit" and/or "shots" to Final_Game/Temp/ButtonTask.txt and focus Unity.
    /// Reports go to Reports/FloorButtons.
    /// </summary>
    [InitializeOnLoad]
    public static class FloorButtonTasks
    {
        const string TaskFile = "Temp/ButtonTask.txt";
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", "FloorButtons"));
        static IEnumerable<string> Scenes => new[] { GameFlow.TutorialScene }.Concat(GameFlow.StageScenes);

        static FloorButtonTasks() { EditorApplication.delayCall += RunRequestedTask; }

        static void RunRequestedTask()
        {
            if (!File.Exists(TaskFile) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            string task = File.ReadAllText(TaskFile).Trim();
            File.Delete(TaskFile);
            Debug.Log("[FloorButtons] Requested task: " + task);
            if (task.StartsWith("menu:")) { EditorApplication.ExecuteMenuItem(task.Substring(5).Trim()); return; }
            if (task.Contains("stages") && !RebuildStages()) return;
            if (task.Contains("audit")) Audit();
            if (task.Contains("shots")) Shots();
        }

        [MenuItem("Tools/Puzzle Game/Floor Buttons/Rebuild all stages", priority = 100)]
        public static void RebuildStagesMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            RebuildStages();
        }

        static bool RebuildStages()
        {
            // never throw away unsaved work in the open scene
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty)
                {
                    Debug.LogWarning("[FloorButtons] The open scene has unsaved changes: save it first, nothing was rebuilt.");
                    return false;
                }
            PuzzleGameMenu.ConfigureProject();
            var lib = LibraryBuilder.Build();
            TrainingIsleStage.Build(lib);
            ForestV2Stage.Build(lib);
            RuinsV2Stage.Build(lib);
            SanctuaryV2Stage.Build(lib);
            PuzzleGameMenu.ConfigureBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[FloorButtons] Training Isle + stages 1-3 rebuilt.");
            return true;
        }

        // ================================================================== audit

        [MenuItem("Tools/Puzzle Game/Floor Buttons/Audit buttons", priority = 101)]
        public static void Audit()
        {
            Directory.CreateDirectory(Dir);
            var sb = new StringBuilder("# Floor button audit\n\n");
            sb.Append($"Rules: rim top = ground + {FloorButtonKit.RimTop:0.00} m on the highest ground under the socket, cap travel {FloorButtonKit.Travel:0.00} m, ")
              .Append("pressed cap flush with the rim, socket skirt buried 0.25 m (covers slopes up to that), nothing solid on the button.\n\n");
            int fails = 0, warns = 0, total = 0;
            string back = EditorSceneManager.GetActiveScene().path;
            foreach (var scene in Scenes)
            {
                EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(scene), OpenSceneMode.Single);
                Physics.SyncTransforms();
                sb.Append($"## {scene}\n\n| button | size | ground lo..hi | rim top | pressed cap vs ground | clutter | result |\n|---|---|---|---|---|---|---|\n");
                foreach (var b in Object.FindObjectsByType<StoneButton>(FindObjectsInactive.Include))
                {
                    total++;
                    var size = (FloorButtonKit.Size)b.size;
                    float r = FloorButtonKit.OuterRadius(size);
                    Vector3 c = b.transform.position;
                    float rim = c.y + FloorButtonKit.RimTop;
                    float lo = float.MaxValue, hi = float.MinValue;
                    for (int i = 0; i <= 16; i++)
                    {
                        Vector3 p = c;
                        if (i > 0) { float a = i * Mathf.PI / 8f; p += new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r * (i % 2 == 0 ? 0.95f : 0.6f); }
                        float g = Ground(p + Vector3.up * 2f, c.y);
                        if (float.IsNaN(g)) continue;
                        lo = Mathf.Min(lo, g); hi = Mathf.Max(hi, g);
                    }
                    var issues = new List<string>();
                    bool fail = false;
                    if (lo == float.MaxValue) { issues.Add("no ground under it"); fail = true; }
                    else
                    {
                        if (hi > rim - 0.01f) { issues.Add($"ground {hi - rim + 0.01f:0.00} m over the rim (socket buried)"); fail = true; }
                        if (rim - lo > FloorButtonKit.RimTop + 0.25f) { issues.Add($"socket floats {rim - lo - FloorButtonKit.RimTop - 0.25f:0.00} m over low ground"); fail = true; }
                    }
                    float pressedTop = rim;   // cap flush with the rim when pressed
                    // clutter: solid colliders or other meshes inside the button's column above the rim
                    var clutter = new List<string>();
                    foreach (var col in Physics.OverlapCapsule(c + Vector3.up * (rim - c.y + 0.12f + r * 0.8f), c + Vector3.up * 1.4f, r * 0.8f,
                                 Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        if (!col.transform.IsChildOf(b.transform) && !col.attachedRigidbody) clutter.Add(col.name);
                    var column = new Bounds(c + Vector3.up * 0.7f, new Vector3(r * 1.5f, 1.2f, r * 1.5f));
                    foreach (var mr in Object.FindObjectsByType<MeshRenderer>())
                    {
                        if (!mr.enabled || mr.transform.IsChildOf(b.transform) || IsBig(mr)) continue;
                        if (b.plate && mr.transform.IsChildOf(b.plate.transform)) continue;
                        var mb = mr.bounds;
                        if (mb.min.y < rim + 0.03f && mb.max.y < rim + 0.08f) continue;   // flat ground cover
                        if (mb.Intersects(column) && Vector2.Distance(new Vector2(mb.center.x, mb.center.z), new Vector2(c.x, c.z)) < r + mb.extents.magnitude * 0.3f)
                            clutter.Add(mr.name);
                    }
                    clutter = clutter.Distinct().Where(n => !n.Contains("Gem") && !n.StartsWith("Seed") && !n.Contains("WeightTablet") && !n.Contains("RoleCue")).Take(5).ToList();
                    if (clutter.Count > 0) { issues.Add("clutter"); }
                    if (fail) fails++; else if (issues.Count > 0) warns++;
                    sb.Append($"| {NameOf(b.transform)} | {size} | {(lo == float.MaxValue ? "-" : $"{lo:0.00}..{hi:0.00}")} | {rim:0.00} | {(lo == float.MaxValue ? "-" : $"+{pressedTop - hi:0.00}")} | {string.Join(", ", clutter)} | {(fail ? "**FAIL** " : issues.Count > 0 ? "warn " : "ok ")}{string.Join("; ", issues.Where(s => s != "clutter"))} |\n");
                }
                // pressables that are not floor buttons (seats, perches) and old floating lamps near buttons
                var others = Object.FindObjectsByType<WeightPlate>(FindObjectsInactive.Include)
                    .Where(w => !w.GetComponentInParent<StoneButton>() && !(w.transform.parent && w.transform.parent.GetComponentInChildren<StoneButton>())).ToList();
                if (others.Count > 0)
                    sb.Append("\nOther pressables (keep their own model; stone sounds via plate.*): ")
                      .Append(string.Join(", ", others.Select(w => NameOf(w.transform)))).Append('\n');
                sb.Append('\n');
            }
            sb.Insert(0, $"**{total} buttons, {fails} fail, {warns} warn**\n\n");
            File.WriteAllText(Path.Combine(Dir, "Audit.md"), sb.ToString());
            Debug.Log($"[FloorButtons] Audit: {total} buttons, {fails} fail, {warns} warn -> Reports/FloorButtons/Audit.md");
            if (!string.IsNullOrEmpty(back)) EditorSceneManager.OpenScene(back);
        }

        static bool IsBig(MeshRenderer mr) => mr.bounds.size.x > 6f || mr.bounds.size.z > 6f;

        /// <summary>Ground height under a point (solid colliders only), the hit nearest to 'near'; NaN if none within 0.9 m.</summary>
        static float Ground(Vector3 from, float near)
        {
            float best = float.NaN, bestD = float.MaxValue;
            foreach (var h in Physics.RaycastAll(from, Vector3.down, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.attachedRigidbody) continue;
                float d = Mathf.Abs(h.point.y - near);
                if (d < 0.9f && d < bestD) { bestD = d; best = h.point.y; }
            }
            return best;
        }

        static string NameOf(Transform t) => t.parent ? t.parent.name + "/" + t.name : t.name;

        // ================================================================== close-ups

        [MenuItem("Tools/Puzzle Game/Floor Buttons/Capture close-ups", priority = 102)]
        public static void Shots()
        {
            Directory.CreateDirectory(Dir);
            foreach (var old in Directory.GetFiles(Dir, "*.png")) File.Delete(old);   // button order can change between builds
            string back = EditorSceneManager.GetActiveScene().path;
            foreach (var scene in Scenes)
            {
                EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(scene), OpenSceneMode.Single);
                DynamicGI.UpdateEnvironment();
                var main = Camera.main;
                var go = new GameObject("ShotCam");
                var cam = go.AddComponent<Camera>();
                cam.CopyFrom(main); cam.farClipPlane = 300f; cam.orthographic = true;
                int n = 0;
                foreach (var b in Object.FindObjectsByType<StoneButton>())
                {
                    float r = FloorButtonKit.OuterRadius((FloorButtonKit.Size)b.size);
                    string stem = Path2(scene, b, n++);
                    // the game's own view
                    go.transform.rotation = main.transform.rotation;
                    go.transform.position = b.transform.position + Vector3.up * 0.3f - go.transform.forward * 60f;
                    cam.orthographicSize = r * 2.2f;
                    b.PreviewState(false);
                    Render(cam, stem + "_idle.png");
                    var rest = b.cap.localPosition;
                    b.cap.localPosition = rest + Vector3.down * FloorButtonKit.Travel;
                    b.PreviewState(true);
                    Render(cam, stem + "_pressed.png");
                    b.cap.localPosition = rest;
                    b.PreviewState(false);
                    // low side view: shows sinking / floating against the ground
                    var yawOnly = Quaternion.Euler(0f, main.transform.eulerAngles.y, 0f);
                    go.transform.rotation = yawOnly * Quaternion.Euler(8f, 0f, 0f);
                    go.transform.position = b.transform.position + Vector3.up * 0.15f - go.transform.forward * 60f;
                    cam.orthographicSize = r * 1.1f;
                    Render(cam, stem + "_side.png");
                }
                Object.DestroyImmediate(go);
                Debug.Log($"[FloorButtons] {scene}: {n} buttons captured");
            }
            if (!string.IsNullOrEmpty(back)) EditorSceneManager.OpenScene(back);
            Debug.Log("[FloorButtons] close-ups in " + Dir);
        }

        static string Path2(string scene, StoneButton b, int i)
        {
            string name = (b.transform.parent && b.name == "Button" ? b.transform.parent.name : b.name).Replace(' ', '_').Replace('/', '_');
            return System.IO.Path.Combine(Dir, $"{scene}_{i:00}_{name}");
        }

        static void Render(Camera cam, string path)
        {
            const int w = 900, h = 700;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.aspect = (float)w / h; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
        }
    }
}
