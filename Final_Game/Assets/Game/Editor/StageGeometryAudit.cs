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
    /// Read-only scan of all three stages for set dressing that hovers above the ground or sinks into other models.
    /// Writes Reports/GeometryAudit/Stage{n}.md (+ hierarchy dump). Never saves the scenes.
    /// </summary>
    public static class StageGeometryAudit
    {
        [MenuItem("Tools/Puzzle Game/Debug/Audit floating + overlapping models (all stages)", priority = 302)]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string initial = EditorSceneManager.GetActiveScene().path;
            for (int stage = 1; stage <= 3; stage++) Audit(stage);
            if (!Application.isBatchMode && !string.IsNullOrEmpty(initial)) EditorSceneManager.OpenScene(initial);
        }

        internal struct Clash { public Renderer a, b; public int inside, tested; public float depth; public Vector3 at; }

        static readonly string[] NotSolid = { "Beam", "beam", "Wind", "Updraft", "Role cue", "RoleCue", "Ghost", "_ghost", "Glow",
            "Swirl", "Hint", "Fireflies", "Cloud", "Puff", "Waypoint", "Veil", "veil", "Light", "Sparkle", "Mote", "Cue", "Ring_", "Halo" };

        /// <summary>
        /// Temporary mesh colliders on every solid model in the level, for "is this point inside that model" tests.
        /// Dispose removes them again; the scene is otherwise untouched.
        /// </summary>
        internal sealed class ClashWorld : System.IDisposable
        {
            public readonly List<Renderer> rends;
            readonly Dictionary<Renderer, Collider> cols = new Dictionary<Renderer, Collider>();
            readonly List<Component> temp = new List<Component>();
            static readonly Vector3[] Dirs = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };

            public ClashWorld(Transform level)
            {
                rends = level.GetComponentsInChildren<MeshRenderer>().Where(r =>
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (!mf || !mf.sharedMesh || !r.enabled) return false;
                    if (NotSolid.Any(Rel(level, r.transform).Contains)) return false;
                    return !r.sharedMaterials.Any(m => m && m.renderQueue >= 3000);
                }).Cast<Renderer>().ToList();
                foreach (var r in rends)
                {
                    var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                    var own = r.GetComponents<MeshCollider>().FirstOrDefault(c => c.sharedMesh == mesh && !c.convex);
                    if (!own) { own = r.gameObject.AddComponent<MeshCollider>(); own.sharedMesh = mesh; temp.Add(own); }
                    cols[r] = own;
                }
                Physics.SyncTransforms();
            }

            /// <summary>How deep the points sit inside b (0 if fewer than two are inside).</summary>
            public float Depth(IList<Vector3> pts, Bounds ptsBounds, Renderer b, out int inside, out Vector3 at)
            {
                inside = 0; at = Vector3.zero;
                if (!cols.TryGetValue(b, out var col) || !col || !b.bounds.Intersects(ptsBounds)) return 0f;
                var bb = b.bounds;
                float depth = 0f; var sum = Vector3.zero;
                float L = bb.size.magnitude + 1f;
                foreach (var p in pts)
                {
                    if (!bb.Contains(p)) continue;
                    float best = float.MaxValue; int open = 0;
                    foreach (var d in Dirs)
                    {
                        // one open side allowed: many models have no bottom
                        if (!col.Raycast(new Ray(p + d * L, -d), out var hit, L)) { if (++open > 1) { best = -1f; break; } continue; }
                        best = Mathf.Min(best, L - hit.distance);
                    }
                    if (best <= 0.01f) continue;
                    inside++; sum += p; depth = Mathf.Max(depth, best);
                }
                if (inside < 2) { inside = 0; return 0f; }
                at = sum / inside;
                return depth;
            }

            public void Dispose()
            {
                foreach (var c in temp) if (c) Object.DestroyImmediate(c);
                Physics.SyncTransforms();
            }
        }

        /// <summary>
        /// Every pair of solid models in the level where one model's points sit inside the other's real mesh, with how
        /// deep (the shortest way out along the six axes).
        /// </summary>
        internal static List<Clash> FindClashes(Transform level, bool includeIslands)
        {
            bool IsIsland(Renderer r) => Rel(level, r.transform).StartsWith("Islands/");
            var found = new List<Clash>();
            using (var world = new ClashWorld(level))
                foreach (var a in world.rends)
                {
                    if (IsIsland(a)) continue;   // island vs island never matters; island as the host is tested from the other side
                    var pts = SamplePoints(a, out var ab);
                    foreach (var b in world.rends)
                    {
                        if (b == a || (!includeIslands && IsIsland(b))) continue;
                        float depth = world.Depth(pts, ab, b, out int inside, out var at);
                        if (depth >= 0.03f)
                            found.Add(new Clash { a = a, b = b, inside = inside, tested = pts.Count, depth = depth, at = at });
                    }
                }
            return found;
        }

        /// <summary>
        /// Vertices plus points along every edge (a post through a thin plank has no vertex inside it). A part that
        /// spins or swings (SpinAxis) is sampled over its whole sweep, so sails that brush a wall once a turn count.
        /// </summary>
        internal static List<Vector3> SamplePoints(Renderer a, out Bounds bounds)
        {
            var mesh = a.GetComponent<MeshFilter>().sharedMesh;
            var verts = mesh.vertices;
            var tris = mesh.triangles;
            var m = a.transform.localToWorldMatrix;
            var local = new List<Vector3>(verts);
            var seen = new HashSet<long>();
            for (int i = 0; i < tris.Length; i += 3)
                for (int e = 0; e < 3; e++)
                {
                    int u = tris[i + e], v = tris[i + (e + 1) % 3];
                    long key = u < v ? ((long)u << 32) | (uint)v : ((long)v << 32) | (uint)u;
                    if (!seen.Add(key)) continue;
                    Vector3 wu = m.MultiplyPoint3x4(verts[u]), wv = m.MultiplyPoint3x4(verts[v]);
                    int n = Mathf.Min(12, Mathf.FloorToInt(Vector3.Distance(wu, wv) / 0.08f));
                    for (int k = 1; k < n; k++) local.Add(Vector3.Lerp(verts[u], verts[v], k / (float)n));
                }
            int stride = Mathf.Max(1, local.Count / 2500);
            var world = new List<Vector3>();
            var spin = a.GetComponentInParent<SpinAxis>();
            var poses = new List<Matrix4x4> { m };
            if (spin)
            {
                var pivot = spin.transform;
                var toPivot = pivot.worldToLocalMatrix * m;
                poses.Clear();
                if (spin.swingDegrees > 0f)
                    for (int k = -2; k <= 2; k++) poses.Add(pivot.localToWorldMatrix * Matrix4x4.Rotate(Quaternion.AngleAxis(spin.swingDegrees * k / 2f, spin.axis)) * toPivot);
                else
                    for (int k = 0; k < 24; k++) poses.Add(pivot.localToWorldMatrix * Matrix4x4.Rotate(Quaternion.AngleAxis(k * 15f, spin.axis)) * toPivot);
            }
            foreach (var pose in poses)
                for (int i = 0; i < local.Count; i += stride) world.Add(pose.MultiplyPoint3x4(local[i]));
            if (world.Count == 0) { bounds = a.bounds; return world; }
            bounds = new Bounds(world[0], Vector3.zero);
            foreach (var p in world) bounds.Encapsulate(p);
            return world;
        }

        internal static string Rel(Transform level, Transform t)
        {
            var parts = new List<string>();
            for (var x = t; x && x != level; x = x.parent) parts.Add(x.name);
            parts.Reverse();
            return string.Join("/", parts);
        }

        /// <summary>Overlaps_Stage{n}.md: every clash between models (islands listed apart), deepest first.</summary>
        public static void Overlaps()
        {
            foreach (char c in System.Environment.GetEnvironmentVariable("AUDIT_STAGES") ?? "123")
            {
                int stage = c - '0';
                EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[stage - 1]), OpenSceneMode.Single);
                var level = GameObject.Find("Level").transform;
                foreach (var b in level.GetComponentsInChildren<Transform>(true).Where(t => t.parent && t.parent.name == "Bridges")) b.gameObject.SetActive(true);
                var clashes = FindClashes(level, true);
                var sb = new StringBuilder($"# Stage {stage} model clashes\n\n");
                foreach (var group in clashes.GroupBy(k => Rel(level, k.b.transform).StartsWith("Islands/")).OrderBy(g => g.Key))
                {
                    sb.AppendLine(group.Key ? "\n## sunk into an island\n" : "## model into model\n");
                    foreach (var k in group.OrderByDescending(k => k.depth))
                        sb.AppendLine($"- {k.depth:0.00} m  {k.inside}/{k.tested}  {(k.a.GetComponentInParent<SpinAxis>() ? "[spin] " : "")}{Rel(level, k.a.transform)}  INSIDE  {Rel(level, k.b.transform)}  at ({k.at.x:0.0}, {k.at.y:0.0}, {k.at.z:0.0})");
                }
                Directory.CreateDirectory(Dir);
                File.WriteAllText(Path.Combine(Dir, $"Overlaps_Stage{stage}.md"), sb.ToString());
            }
        }

        /// <summary>Low side views (like the split-screen camera) of every island + bridge from four diagonals.</summary>
        public static void SideShots()
        {
            string only = System.Environment.GetEnvironmentVariable("AUDIT_STAGES") ?? "123";
            string filter = System.Environment.GetEnvironmentVariable("AUDIT_ONLY");
            float elev = float.TryParse(System.Environment.GetEnvironmentVariable("AUDIT_ELEV"), out var e) ? e : 18f;
            foreach (char c in only)
            {
                int stage = c - '0';
                EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[stage - 1]), OpenSceneMode.Single);
                DynamicGI.UpdateEnvironment();
                var level = GameObject.Find("Level").transform;
                foreach (var b in level.GetComponentsInChildren<Transform>(true).Where(t => t.parent && t.parent.name == "Bridges")) b.gameObject.SetActive(true);
                foreach (var h in (System.Environment.GetEnvironmentVariable("AUDIT_HIDE") ?? "").Split(';').Where(s => s.Length > 0))
                    if (level.Find(h)) level.Find(h).gameObject.SetActive(false);
                string dir = Path.Combine(Dir, "Side", "Stage" + stage);
                Directory.CreateDirectory(dir);
                var go = new GameObject("SideCam");
                var cam = go.AddComponent<Camera>();
                cam.CopyFrom(Camera.main);
                cam.orthographic = false; cam.fieldOfView = 40f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
                var targets = level.Find("Islands").Cast<Transform>().Select((t, i) => (t, t.name + "_" + i)).ToList();
                foreach (Transform br in level.Find("Bridges")) targets.Add((br, "Bridge_" + br.name));
                string paths = System.Environment.GetEnvironmentVariable("AUDIT_PATHS");
                if (!string.IsNullOrEmpty(paths))
                    targets = paths.Split(';').Select(p => (level.Find(p), p.Replace('/', '_'))).Where(x => x.Item1).ToList();
                float pad = float.TryParse(System.Environment.GetEnvironmentVariable("AUDIT_PAD"), out var pd) ? pd : 2f;
                foreach (var (t, label) in targets)
                {
                    if (filter != null && !label.Contains(filter)) continue;
                    var rs = t.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
                    if (rs.Length == 0) continue;
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    var focus = string.IsNullOrEmpty(paths) ? new Vector3(b.center.x, Mathf.Max(b.min.y, -3f) * 0.4f, b.center.z) : b.center;
                    float radius = Mathf.Max(b.extents.x, b.extents.z) + pad;
                    for (int k = 0; k < 4; k++)
                    {
                        float yaw = 45f + 90f * k;
                        var rot = Quaternion.Euler(elev, yaw, 0f);
                        go.transform.rotation = rot;
                        go.transform.position = focus - rot * Vector3.forward * (radius / Mathf.Tan(20f * Mathf.Deg2Rad) * 0.85f);
                        RenderPng(cam, Path.Combine(dir, $"{label}_{k}.png"), 1280, 720);
                    }
                }
                Object.DestroyImmediate(go);
                Debug.Log("[GeometryAudit] side shots stage " + stage);
            }
        }

        /// <summary>Probe report (settle footprint) for every Environment child named AUDIT_ONLY.</summary>
        public static void Probe()
        {
            int stage = (System.Environment.GetEnvironmentVariable("AUDIT_STAGES") ?? "1")[0] - '0';
            string name = System.Environment.GetEnvironmentVariable("AUDIT_ONLY");
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[stage - 1]), OpenSceneMode.Single);
            Physics.SyncTransforms();
            var env = GameObject.Find("Level").transform.Find("Environment");
            var sb = new StringBuilder();
            foreach (Transform t in env)
            {
                if (t.name != name || !V2Dressing.Footprint(t, out var f)) continue;
                sb.AppendLine($"{t.name} pos={t.position:F2} baseY={f.baseY:F2}");
                foreach (var p in f.probes)
                {
                    var hits = Physics.RaycastAll(new Vector3(p.x, f.baseY + 0.8f, p.z), Vector3.down, 1.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        .OrderBy(h => h.distance).Select(h => $"{h.collider.transform.parent?.name}/{h.collider.name}@{h.point.y:F2} n{h.normal.y:F2}");
                    sb.AppendLine($"   {p:F2} gap={V2Dressing.Gap(null, t, p, f.baseY)?.ToString("F2") ?? "none"}  {string.Join(", ", hits)}");
                }
            }
            File.WriteAllText(Path.Combine(Dir, "probe.txt"), sb.ToString());
        }

        /// <summary>Lists the disconnected pieces of the meshes under AUDIT_PATHS (stage AUDIT_STAGES[0]).</summary>
        public static void Pieces()
        {
            int stage = (System.Environment.GetEnvironmentVariable("AUDIT_STAGES") ?? "3")[0] - '0';
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[stage - 1]), OpenSceneMode.Single);
            var level = GameObject.Find("Level").transform;
            var sb = new StringBuilder();
            foreach (var p in System.Environment.GetEnvironmentVariable("AUDIT_PATHS").Split(';'))
            {
                var t = level.Find(p);
                if (!t) { sb.AppendLine("missing " + p); continue; }
                foreach (var mf in t.GetComponentsInChildren<MeshFilter>())
                {
                    var m = mf.sharedMesh;
                    sb.AppendLine($"{p} :: {mf.name} mesh={m.name} verts={m.vertexCount} sub={m.subMeshCount} local={mf.transform.localPosition} parentScale={mf.transform.lossyScale}");
                    foreach (var piece in MeshPieces(m).OrderBy(b => b.center.y))
                        sb.AppendLine($"    piece {piece.center:F2} size {piece.size:F2}");
                }
            }
            File.WriteAllText(Path.Combine(Dir, "pieces.txt"), sb.ToString());
        }

        /// <summary>Bounds (mesh space) of each connected piece, welding vertices by position.</summary>
        internal static List<Bounds> MeshPieces(Mesh m) => MeshPieceIds(m, out int n).Item2;

        internal static (int[], List<Bounds>) MeshPieceIds(Mesh m, out int count)
        {
            var v = m.vertices; var tris = m.triangles;
            var parent = Enumerable.Range(0, v.Length).ToArray();
            int Find(int a) { while (parent[a] != a) a = parent[a] = parent[parent[a]]; return a; }
            void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }
            var weld = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < v.Length; i++)
            {
                var k = Vector3Int.RoundToInt(v[i] * 1000f);
                if (weld.TryGetValue(k, out int j)) Union(i, j); else weld[k] = i;
            }
            for (int i = 0; i < tris.Length; i += 3) { Union(tris[i], tris[i + 1]); Union(tris[i], tris[i + 2]); }
            var ids = new Dictionary<int, int>(); var piece = new int[v.Length]; var bounds = new List<Bounds>();
            for (int i = 0; i < v.Length; i++)
            {
                int r = Find(i);
                if (!ids.TryGetValue(r, out int id)) { id = ids[r] = bounds.Count; bounds.Add(new Bounds(v[i], Vector3.zero)); }
                piece[i] = id; var b = bounds[id]; b.Encapsulate(v[i]); bounds[id] = b;
            }
            count = bounds.Count;
            return (piece, bounds);
        }

        internal static void RenderPng(Camera cam, string path, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.aspect = (float)w / h; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
        }

        static string Dir =>Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", "GeometryAudit"));

        internal struct Item { public Transform t; public Bounds b; public string path; }

        static void Audit(int stage)
        {
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[stage - 1]), OpenSceneMode.Single);
            Physics.SyncTransforms();
            Directory.CreateDirectory(Dir);
            var dump = new StringBuilder();
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects()) Dump(dump, root.transform, 0, 5);
            File.WriteAllText(Path.Combine(Dir, $"Stage{stage}_hierarchy.txt"), dump.ToString());

            var sb = new StringBuilder();
            sb.AppendLine($"# Stage {stage} geometry audit").AppendLine();
            sb.AppendLine("## Floating (lowest point above the ground under it)").AppendLine();
            var items = Collect(GameObject.Find("Level").transform);
            foreach (var it in items)
            {
                var (min, max, misses) = GroundGap(it);
                if (min > 0.05f && min < 50f)
                    sb.AppendLine($"- {it.path}  gap {min:0.00}/{max:0.00}  misses {misses}/5  size {it.b.size.y:0.00}");
            }
            sb.AppendLine().AppendLine("## Overlaps between separate models (>25% of the smaller)").AppendLine();
            for (int i = 0; i < items.Count; i++)
                for (int j = i + 1; j < items.Count; j++)
                {
                    var a = items[i]; var b = items[j];
                    if (a.t.IsChildOf(b.t) || b.t.IsChildOf(a.t)) continue;
                    float o = Overlap(a.b, b.b);
                    if (o > 0.25f) sb.AppendLine($"- {a.path}  x  {b.path}  {o:P0}");
                }
            sb.AppendLine().AppendLine("## Clouds/props cutting into island rock").AppendLine();
            foreach (var it in items.Where(i => !i.path.Contains("/Islands/")))
            {
                foreach (var island in IslandColliders())
                {
                    if (!island.bounds.Intersects(it.b)) continue;
                    int inside = InsideCount(island, it.b);
                    if (inside >= 2) sb.AppendLine($"- {it.path}  inside {island.transform.parent.name}  ({inside}/9 probe points)");
                }
            }
            File.WriteAllText(Path.Combine(Dir, $"Stage{stage}.md"), sb.ToString());
            Debug.Log($"[GeometryAudit] stage {stage}: {items.Count} models");
        }

        static IEnumerable<MeshCollider> IslandColliders()
        {
            var islands = GameObject.Find("Level").transform.Find("Islands");
            return islands ? islands.GetComponentsInChildren<MeshCollider>() : Enumerable.Empty<MeshCollider>();
        }

        /// <summary>How many of the bounds' centre + 8 inner corners sit inside the island (ray up hits a back face).</summary>
        static int InsideCount(MeshCollider col, Bounds b)
        {
            int n = 0;
            var pts = new List<Vector3> { b.center };
            for (int i = 0; i < 8; i++)
                pts.Add(b.center + Vector3.Scale(b.extents * 0.6f, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2f - 1)));
            foreach (var p in pts)
            {
                // inside a closed mesh: a ray from far above going down hits it an odd number of times before p
                int hits = 0; var o = new Vector3(p.x, col.bounds.max.y + 1f, p.z);
                float len = o.y - p.y;
                var ray = new Ray(o, Vector3.down);
                while (len > 0.001f && col.Raycast(ray, out var h, len))
                {
                    hits++; ray.origin = h.point + Vector3.down * 0.002f; len -= h.distance + 0.002f;
                    if (hits > 20) break;
                }
                if ((hits & 1) == 1) n++;
            }
            return n;
        }

        internal static List<Item> Collect(Transform level)
        {
            var items = new List<Item>();
            foreach (Transform group in level)
            {
                if (group.name == "Islands") continue;
                Walk(items, group, "Level/" + group.name, 0);
            }
            return items;
        }

        // Treat a node as one model when it has its own renderer or when its children are not themselves groups.
        static void Walk(List<Item> items, Transform t, string path, int depth)
        {
            if (!t.gameObject.activeInHierarchy) return;
            bool own = t.GetComponent<Renderer>();
            bool groupish = !own && depth < 3 && t.childCount > 1 && t.Cast<Transform>().Count(c => c.GetComponentInChildren<Renderer>()) > 2;
            if (groupish || depth == 0)
            {
                foreach (Transform c in t) Walk(items, c, path + "/" + c.name, depth + 1);
                return;
            }
            var rs = t.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer) && !(r is LineRenderer) && !(r is TrailRenderer)).ToArray();
            if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            items.Add(new Item { t = t, b = b, path = path });
        }

        static (float, float, int) GroundGap(Item it)
        {
            var b = it.b; float min = 99f, max = -99f; int misses = 0;
            for (int i = 0; i < 5; i++)
            {
                float sx = i == 0 ? 0 : (i & 1) * 2 - 1, sz = i == 0 ? 0 : (i & 2) - 1;
                var o = new Vector3(b.center.x + sx * b.extents.x * 0.5f, b.min.y + 0.2f, b.center.z + sz * b.extents.z * 0.5f);
                var hit = Physics.RaycastAll(o, Vector3.down, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    .Where(h => !h.collider.transform.IsChildOf(it.t) && !h.collider.name.Contains("EdgeGuard")
                                && !(h.collider.transform.parent && h.collider.transform.parent.name.Contains("EdgeGuard")))
                    .OrderBy(h => h.distance).FirstOrDefault();
                if (!hit.collider) { misses++; continue; }
                float gap = b.min.y - hit.point.y; min = Mathf.Min(min, gap); max = Mathf.Max(max, gap);
            }
            return (min, max, misses);
        }

        static float Overlap(Bounds a, Bounds b)
        {
            if (!a.Intersects(b)) return 0f;
            var d = Vector3.Min(a.max, b.max) - Vector3.Max(a.min, b.min);
            float v = Mathf.Max(0, d.x) * Mathf.Max(0, d.y) * Mathf.Max(0, d.z);
            float Vol(Bounds x) => Mathf.Max(0.01f, x.size.x) * Mathf.Max(0.01f, x.size.y) * Mathf.Max(0.01f, x.size.z);
            return v / Mathf.Min(Vol(a), Vol(b));
        }

        static void Dump(StringBuilder sb, Transform t, int level, int max)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            sb.Append(new string(' ', level * 2)).Append(t.gameObject.activeSelf ? "" : "[off] ").Append(t.name).Append(" pos=").Append(V(t.position));
            if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); sb.Append(" b=").Append(V(b.min)).Append("..").Append(V(b.max)); }
            string comps = string.Join(",", t.GetComponents<Component>().Where(c => c && !(c is Transform) && !(c is MeshFilter) && !(c is MeshRenderer)).Select(c => c.GetType().Name));
            if (comps.Length > 0) sb.Append(" {").Append(comps).Append("}");
            sb.Append(" n=").Append(t.childCount).AppendLine();
            if (level + 1 >= max) return;
            foreach (Transform c in t) Dump(sb, c, level + 1, max);
        }

        static string V(Vector3 v) => $"({v.x:0.##},{v.y:0.##},{v.z:0.##})";
    }
}
