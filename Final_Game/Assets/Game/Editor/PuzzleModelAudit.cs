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
    /// Finds puzzle models in stages 2 and 3 that hover above the ground or sink into each other, and renders a
    /// game-angle close-up of each one. Writes Reports/PuzzleAudit/Stage{n}.md and Stage{n}/*.png. Read-only: it
    /// never saves the scenes.
    /// </summary>
    public static class PuzzleModelAudit
    {
        const float FloatTolerance = 0.06f;

        [MenuItem("Tools/Puzzle Game/Debug/Audit puzzle models (stages 2 + 3)", priority = 301)]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string initial = EditorSceneManager.GetActiveScene().path;
            foreach (int stage in new[] { 2, 3 }) Audit(stage);
            if (!Application.isBatchMode && !string.IsNullOrEmpty(initial)) EditorSceneManager.OpenScene(initial);
        }

        struct Item { public Transform t; public Bounds b; public string path; }

        static void Audit(int stage)
        {
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[stage - 1]), OpenSceneMode.Single);
            Physics.SyncTransforms();
            var level = GameObject.Find("Level").transform;
            var items = new List<Item>();
            foreach (var group in new[] { "Puzzle", "Environment/Props", "Bridges", "Environment/Ruins" })
            {
                var root = level.Find(group);
                if (!root) continue;
                foreach (Transform child in root)
                {
                    if (child.name == "Role cues" || child.name.StartsWith("Hint")) continue;
                    // groups without their own mesh (e.g. Mirrors, Sunrail waygate): audit their children instead
                    bool isGroup = !child.GetComponent<Renderer>() && child.childCount > 1 && child.GetComponentsInChildren<Renderer>(true).Length > 0
                                   && child.Cast<Transform>().Count(c => c.GetComponentInChildren<Renderer>(true)) > 2;
                    if (isGroup) foreach (Transform sub in child) Add(items, sub, group + "/" + child.name + "/" + sub.name);
                    else Add(items, child, group + "/" + child.name);
                }
            }

            var sb = new StringBuilder();
            sb.AppendLine($"# Stage {stage} puzzle model audit");
            sb.AppendLine();
            sb.AppendLine("| Model | Ground gap (min / max, m) | Over void | Overlaps |");
            sb.AppendLine("|---|---|---|---|");
            foreach (var it in items)
            {
                var (minGap, maxGap, misses) = GroundGap(it);
                var overlaps = items.Where(o => o.t != it.t && !o.t.IsChildOf(it.t) && !it.t.IsChildOf(o.t) && Overlap(it.b, o.b) > 0.3f)
                    .Select(o => o.t.name + $" {Overlap(it.b, o.b):P0}").ToList();
                bool floating = minGap > FloatTolerance && minGap < 50f;
                string gap = minGap >= 50f ? "-" : $"{minGap:0.00} / {maxGap:0.00}";
                if (floating) gap = "**" + gap + " FLOATING**";
                sb.AppendLine($"| {it.path} | {gap} | {(misses == 5 ? "yes" : misses > 0 ? misses + "/5" : "")} | {string.Join(", ", overlaps)} |");
            }
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", "PuzzleAudit"));
            Directory.CreateDirectory(Path.Combine(dir, "Stage" + stage));
            File.WriteAllText(Path.Combine(dir, $"Stage{stage}.md"), sb.ToString());
            Shots(items, Path.Combine(dir, "Stage" + stage));
            Debug.Log($"[PuzzleAudit] stage {stage}: {items.Count} models -> {dir}");
        }

        static void Add(List<Item> items, Transform t, string path)
        {
            var renderers = t.GetComponentsInChildren<Renderer>(false)
                .Where(r => !(r is ParticleSystemRenderer) && !(r is LineRenderer) && r.enabled).ToArray();
            if (renderers.Length == 0) return;
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            items.Add(new Item { t = t, b = b, path = path });
        }

        /// <summary>Distance from the model's lowest point down to whatever solid is under it (not itself).</summary>
        static (float min, float max, int misses) GroundGap(Item it)
        {
            var b = it.b;
            var pts = new[]
            {
                new Vector3(b.center.x, 0, b.center.z),
                new Vector3(b.center.x - b.extents.x * 0.5f, 0, b.center.z - b.extents.z * 0.5f),
                new Vector3(b.center.x + b.extents.x * 0.5f, 0, b.center.z - b.extents.z * 0.5f),
                new Vector3(b.center.x - b.extents.x * 0.5f, 0, b.center.z + b.extents.z * 0.5f),
                new Vector3(b.center.x + b.extents.x * 0.5f, 0, b.center.z + b.extents.z * 0.5f),
            };
            float min = 99f, max = -99f; int misses = 0;
            foreach (var p in pts)
            {
                var origin = new Vector3(p.x, b.min.y + 0.25f, p.z);
                var hits = Physics.RaycastAll(origin, Vector3.down, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    .Where(h => !h.collider.transform.IsChildOf(it.t) && !h.collider.name.Contains("EdgeGuard")
                                && !(h.collider.transform.parent && h.collider.transform.parent.name.Contains("EdgeGuard")))
                    .OrderBy(h => h.distance).ToArray();
                if (hits.Length == 0) { misses++; continue; }
                float gap = b.min.y - hits[0].point.y;
                min = Mathf.Min(min, gap); max = Mathf.Max(max, gap);
            }
            return (min, max, misses);
        }

        static float Overlap(Bounds a, Bounds b)
        {
            if (!a.Intersects(b)) return 0f;
            Vector3 lo = Vector3.Max(a.min, b.min), hi = Vector3.Min(a.max, b.max);
            Vector3 d = hi - lo;
            float v = Mathf.Max(0f, d.x) * Mathf.Max(0f, d.y) * Mathf.Max(0f, d.z);
            float small = Mathf.Min(Vol(a), Vol(b));
            return small > 1e-4f ? v / small : 0f;
            float Vol(Bounds x) => Mathf.Max(0.01f, x.size.x) * Mathf.Max(0.01f, x.size.y) * Mathf.Max(0.01f, x.size.z);
        }

        static void Shots(List<Item> items, string dir)
        {
            var cam = Camera.main;
            var go = new GameObject("AuditCam");
            var oc = go.AddComponent<Camera>();
            oc.CopyFrom(cam);
            oc.farClipPlane = 300f;
            go.transform.rotation = cam.transform.rotation;
            foreach (var it in items)
            {
                go.transform.position = it.b.center - go.transform.forward * 60f;
                oc.orthographicSize = Mathf.Clamp(it.b.extents.magnitude * 1.1f, 1.6f, 7f);
                Render(oc, Path.Combine(dir, Safe(it.path) + ".png"));
            }
            Object.DestroyImmediate(go);
        }

        static string Safe(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s.Replace('/', '_');
        }

        static void Render(Camera cam, string path)
        {
            const int w = 800, h = 600;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.aspect = (float)w / h;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }
}
