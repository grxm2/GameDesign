using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Stage 3's arrival waygate stood half off the start island. This measures the island under the gate
    /// (raycasts on the terrain) and finds the nearest spot where the whole gate, plus a margin, stands on
    /// level ground, away from the spawn and the walk to the wind causeway. "report" only writes
    /// Reports/Portal/arrival.md; "apply" also moves the gate in the saved scene.
    /// Started by writing "arrival" or "arrival-apply" into Temp/PortalFlowCheck.trigger.
    /// </summary>
    public static class ArrivalGateTool
    {
        const string Scene = "Stage3_CrystalSanctuary";

        public static void Run(bool apply)
        {
            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty) { Debug.LogWarning("[ArrivalGate] save the open scene first"); return; }
            string back = active.path;
            var scene = EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(Scene), OpenSceneMode.Single);
            Physics.SyncTransforms();
            var sb = new StringBuilder("# Stage 3 arrival waygate\n\n");
            var gate = GameObject.Find("ArrivalWaygate");
            var spawnGo = GameObject.Find("Player");
            if (!gate) { Debug.LogError("[ArrivalGate] no ArrivalWaygate"); return; }
            var level = gate.transform.parent ? gate.transform.parent.parent : null; // Level/Environment/ArrivalWaygate
            Quaternion levelRot = level ? level.rotation : Quaternion.identity;
            Vector3 spawn = spawnGo ? spawnGo.transform.position : gate.transform.position;

            Vector3 old = gate.transform.position;
            float oldYaw = gate.transform.eulerAngles.y;
            sb.Append($"Old position {old}, yaw {oldYaw:0.0}. Spawn {spawn}.\n\n");
            sb.Append($"Old footprint support: {Support(old, gate.transform.rotation, out float oy, sb, true):0.00} (1 = all on ground)\n\n");

            // candidates on a grid in level space around the old spot
            Vector3 best = old;
            float bestScore = float.MaxValue;
            Quaternion rot = gate.transform.rotation, bestRot = rot;
            foreach (float turn in new[] { 0f, -15f, 15f, -30f, 30f, -45f, 45f })
            for (float dx = -6f; dx <= 6f; dx += 0.25f)
                for (float dz = -6f; dz <= 6f; dz += 0.25f)
                {
                    rot = Quaternion.Euler(0f, oldYaw + turn, 0f);
                    Vector3 p = old + levelRot * new Vector3(dx, 0f, dz);
                    float s = Support(p, rot, out float y, null, false);
                    if (s < 1f) continue;
                    p.y = y;
                    Vector3 flat = p - spawn; flat.y = 0f;
                    if (flat.magnitude < 2.6f) continue;                   // room to spawn and turn
                    Vector3 local = Quaternion.Inverse(levelRot) * (p - spawn);
                    if (local.z > 1.5f && Mathf.Abs(local.x) < 2.0f) continue;  // the walk to the causeway
                    float score = new Vector2(dx, dz).magnitude + Mathf.Abs(turn) * 0.03f;
                    if (score < bestScore) { bestScore = score; best = p; bestRot = rot; }
                }
            sb.Append(bestScore < float.MaxValue
                ? $"Best: {best} yaw {bestRot.eulerAngles.y:0.0} (score {bestScore:0.00}), level-local offset {Quaternion.Inverse(levelRot) * (best - old)}, level yaw change {Mathf.DeltaAngle(oldYaw, bestRot.eulerAngles.y):0.0}\n"
                : "No spot found.\n");
            if (bestScore < float.MaxValue) Support(best, bestRot, out _, sb, true);

            // decor standing where the gate goes (scattered rocks, crystals, lanterns)
            var clutter = new System.Collections.Generic.List<GameObject>();
            if (bestScore < float.MaxValue)
            {
                var islands = GameObject.Find("Islands");
                foreach (var r in Object.FindObjectsByType<Renderer>())
                {
                    var t = r.transform;
                    if (t.IsChildOf(gate.transform) || (islands && t.IsChildOf(islands.transform)) || r is ParticleSystemRenderer) continue;
                    if (spawnGo && t.IsChildOf(spawnGo.transform)) continue;
                    Vector3 l = Quaternion.Inverse(bestRot) * (r.bounds.center - best);
                    if (Mathf.Abs(l.x) > 2.1f + r.bounds.extents.x * 0.5f || Mathf.Abs(l.z) > 1.0f + r.bounds.extents.z * 0.5f || l.y > 4f || r.bounds.size.magnitude > 6f) continue;
                    // the top object under Environment / Decor
                    Transform top = t;
                    if (!Path(t).StartsWith("Level/Environment/")) continue;
                    while (top.parent && top.parent.parent && top.parent.parent.name != "Environment" && top.parent.name != "Environment") top = top.parent;
                    if (!clutter.Contains(top.gameObject)) clutter.Add(top.gameObject);
                }
                foreach (var g in clutter) sb.Append($"- in the way: {Path(g.transform)}\n");
            }

            if (apply && bestScore < float.MaxValue)
            {
                Undo.RecordObject(gate.transform, "Move arrival waygate");
                gate.transform.SetPositionAndRotation(best, bestRot);
                // flat path stones and drifting fireflies can stay; anything standing up goes
                foreach (var g in clutter)
                    if (g.name != "Path" && g.name != "Fireflies") { Undo.RecordObject(g, "Clear"); g.SetActive(false); sb.Append($"- hidden: {Path(g.transform)}\n"); }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                sb.Append("\nApplied and saved.\n");
            }
            Directory.CreateDirectory("Reports/Portal");
            File.WriteAllText("Reports/Portal/arrival.md", sb.ToString());
            Debug.Log("[ArrivalGate] " + sb.ToString().Replace("\n", " | "));
            if (File.Exists(back) && back != scene.path) EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
        }

        static string Path(Transform t) => t.parent ? Path(t.parent) + "/" + t.name : t.name;

        /// <summary>Share of footprint samples (gate base + 1 m margin) that land on ground at one level.</summary>
        static float Support(Vector3 at, Quaternion rot, out float groundY, StringBuilder log, bool verbose)
        {
            int ok = 0, n = 0;
            float sum = 0f;
            float minY = float.MaxValue, maxY = float.MinValue;
            for (float x = -2.2f; x <= 2.21f; x += 0.55f)
                for (float z = -1.1f; z <= 1.11f; z += 0.55f)
                {
                    n++;
                    Vector3 p = at + rot * new Vector3(x, 0f, z);
                    if (Physics.Raycast(p + Vector3.up * 6f, Vector3.down, out var hit, 14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        && hit.collider.GetComponentInParent<Transform>() && Mathf.Abs(hit.point.y - at.y) < 1.2f
                        && !hit.collider.transform.IsChildOf(GameObject.Find("ArrivalWaygate").transform))
                    {
                        ok++;
                        sum += hit.point.y;
                        minY = Mathf.Min(minY, hit.point.y);
                        maxY = Mathf.Max(maxY, hit.point.y);
                    }
                    else if (verbose && log != null) log.Append($"- no ground at local ({x:0.0}, {z:0.0})\n");
                }
            groundY = ok > 0 ? sum / ok : at.y;
            if (maxY - minY > 0.5f) return 0f; // not level
            return ok / (float)n;
        }
    }
}
