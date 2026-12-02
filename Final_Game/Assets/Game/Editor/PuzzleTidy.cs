using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Build-time clean-up for the V2 stages: trail stones that end up under a plate, pad, switch, footing or
    /// bridge end poke through it, so they are removed. Only floor-level pieces count (not beams, wind or VFX).
    /// </summary>
    public static class PuzzleTidy
    {
        static readonly string[] SkipBranches = { "Role cues", "StarBeams", "WindStream", "WindStream_Calm", "Sandstorm",
            "Sandstorm headwind", "Updraft", "Lens beam", "MoonCrystal", "_SolutionWaypoints" };

        public static int ClearPathsUnderPuzzle(StageContext ctx)
        {
            Physics.SyncTransforms();
            var blockers = new List<Bounds>();
            void Collect(Transform root, bool includeInactive, System.Func<Transform, bool> accept)
            {
                if (!root) return;
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(includeInactive))
                {
                    if (Skipped(r.transform, root) || !accept(r.transform)) continue;
                    var b = r.bounds;
                    if (b.size.y > 4f || b.size.x > 12f || b.size.z > 12f) continue;   // tall frames and long spans
                    blockers.Add(b);
                }
            }
            Collect(ctx.puzzle, true, t => true);
            Collect(ctx.bridges, true, t => true);
            Collect(ctx.ruins, false, t => t.name.ToLowerInvariant().Contains("footing"));

            int removed = 0;
            foreach (var stone in ctx.props.Cast<Transform>().Where(t => t.name == "Path").ToList())
            {
                var r = stone.GetComponentInChildren<Renderer>();
                if (!r) continue;
                var s = r.bounds;
                foreach (var b in blockers)
                {
                    // the blocker has to sit at the stone's level (a plate on the ground, a bridge end on the rim)
                    if (b.min.y > s.max.y + 0.45f || b.max.y < s.min.y - 0.05f) continue;
                    float ox = Mathf.Min(s.max.x, b.max.x + 0.08f) - Mathf.Max(s.min.x, b.min.x - 0.08f);
                    float oz = Mathf.Min(s.max.z, b.max.z + 0.08f) - Mathf.Max(s.min.z, b.min.z - 0.08f);
                    if (ox <= 0f || oz <= 0f) continue;
                    if (ox * oz < s.size.x * s.size.z * 0.2f) continue;
                    Object.DestroyImmediate(stone.gameObject);
                    removed++;
                    break;
                }
            }
            BiomeKit.Log($"PuzzleTidy: removed {removed} trail stones under puzzle pieces");
            return removed;
        }

        static bool Skipped(Transform t, Transform root)
        {
            for (var p = t; p && p != root; p = p.parent)
                if (SkipBranches.Contains(p.name)) return true;
            return false;
        }
    }
}
