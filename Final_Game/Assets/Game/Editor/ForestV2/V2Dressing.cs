using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>Finishes the visual joins and prop placement without extending any walkable geometry.</summary>
    internal static class V2Dressing
    {
        internal static void Forest(StageContext ctx)
        {
            Physics.SyncTransforms();
            var meadow = ctx.islands.Find("Isle_Court_M_A");
            var grove = ctx.islands.Find("Isle_Hub_L");
            var court = ctx.islands.Find("Isle_Court_M_B");
            Ground(ctx, meadow, "Tree_Pine", 1f, -0.5f, 0.25f, 0.25f);
            Ground(ctx, meadow, "Fence_Broken", -0.2f, 0.35f, 0.8f, 0.2f);
            Ground(ctx, meadow, "Barrel", -0.2f, 0.8f, 0.38f, 0.38f);
            Ground(ctx, grove, "Tree_Pine_Variation", -1.5f, -0.6f, 0.25f, 0.25f);
            Ground(ctx, grove, "Waystone", -0.55f, 1.05f, 0.35f, 0.3f);
            Ground(ctx, court, "Bush_A", 1.3f, 0.4f, 0.35f, 0.35f);

            // The gate must stay on the rim (its posts + the edge guard close the way round it); Settle gives the
            // post that stands past the rim a rim patch to stand on.
            PuzzleTidy.ClearPathsUnderPuzzle(ctx);
            Settle(ctx);
        }

        internal static void Ruins(StageContext ctx)
        {
            Physics.SyncTransforms();
            var sanctum = ctx.islands.Find("Isle_Court_M_B");
            Ground(ctx, sanctum, "Rock_Boulder_Warm", 1.3f, 0.6f, 0.35f, 0.35f);
            ClearGroundCover(ctx.foliage, ctx.environment.Find("RuinsMosaic"), 0.28f);
            ClearGroundCover(ctx.foliage, Closest(ctx.environment, "Rock_Boulder_Warm", sanctum.position), 0.4f);
            ClearStumpsFromChannels(ctx);
            Settle(ctx);   // the lift frame straddling the rim gets a rim patch
        }

        internal static void Sanctuary(StageContext ctx)
        {
            Physics.SyncTransforms();
            var orrery = ctx.puzzle.Find("EclipseOrrery");
            var eclipse = Closest(ctx.islands, "Isle_Court_M_A", orrery.position);
            var mirrorCourt = ctx.islands.Cast<Transform>().First(t => t.name == "Isle_Court_M_A" && t != eclipse);
            Ground(ctx, eclipse, "Tree_Twisted", -1f, -1.54f, 0.25f, 0.25f);
            Ground(ctx, mirrorCourt, "CrystalCluster_Purple", 1.3f, 0.3f, 0.35f, 0.35f);

            var ledge = ctx.ruins.Find("MoonLedge");
            var deck = ledge.GetComponent<BoxCollider>();
            var stone = ledge.Find("Segment_0/Ledge_Stone").GetComponent<MeshRenderer>().sharedMaterial;
            float end = deck.size.z * 0.5f;
            var size = new Vector3(1.4f, 0.82f, 1.24f);
            Stone(ledge, "Near bank footing", stone, new Vector3(0f, -0.46f, -end + 0.8f), size);
            Stone(ledge, "Far bank footing", stone, new Vector3(0f, -0.46f, end - 0.35f), size);
            // The modeler's drums end in a point with two loose pebbles hanging in the air below it.
            foreach (var mf in ledge.GetComponentsInChildren<MeshFilter>())
                if (mf.name == "Ledge_Stone") mf.sharedMesh = WithoutLoosePebbles(mf.sharedMesh);
            Settle(ctx);
        }

        /// <summary>The sand cistern's ruined column stumps sit at fixed corners of the pit; a sand channel laid to the
        /// pit later can run straight through one. That stump (mesh piece + its capsule) is taken away.</summary>
        static void ClearStumpsFromChannels(StageContext ctx)
        {
            Physics.SyncTransforms();
            var channel = ctx.puzzle.GetComponentsInChildren<MeshRenderer>()
                .Where(r => r.GetComponentsInParent<Transform>().Any(p => p.name.StartsWith("Channel_")))
                .SelectMany(r => StageGeometryAudit.SamplePoints(r, out _)).ToList();
            if (channel.Count == 0) return;
            foreach (var art in ctx.puzzle.GetComponentsInChildren<Transform>().Where(t => t.name == "RimArt").ToList())
            {
                var mf = art.Find("ColumnStumps") ? art.Find("ColumnStumps").GetComponent<MeshFilter>() : null;
                if (!mf || !mf.sharedMesh) continue;
                var gone = new List<Vector3>();
                foreach (var cap in art.GetComponentsInChildren<CapsuleCollider>().Where(c => c.name.StartsWith("Stump")).ToList())
                {
                    if (!channel.Any(p => (cap.ClosestPoint(p) - p).sqrMagnitude < 1e-6f)) continue;
                    gone.Add(cap.transform.position);
                    BiomeKit.Log($"Ruins V2: removed column stump {cap.name} at {cap.transform.position} (a sand channel runs through it)");
                    Object.DestroyImmediate(cap.gameObject);
                }
                if (gone.Count == 0) continue;
                var (pid, boxes) = StageGeometryAudit.MeshPieceIds(mf.sharedMesh, out _);
                var m = mf.transform.localToWorldMatrix;
                var drop = new HashSet<int>(Enumerable.Range(0, boxes.Count).Where(i =>
                {
                    var c = m.MultiplyPoint3x4(boxes[i].center);
                    return gone.Any(g => Flat(c - g) < 0.5f);
                }));
                var mesh = Object.Instantiate(mf.sharedMesh);
                for (int sm = 0; sm < mesh.subMeshCount; sm++)
                {
                    var tris = mesh.GetTriangles(sm);
                    var keep = new List<int>(tris.Length);
                    for (int i = 0; i < tris.Length; i += 3)
                        if (!drop.Contains(pid[tris[i]])) { keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]); }
                    mesh.SetTriangles(keep, sm);
                }
                mesh.RecalculateBounds();
                mesh.name = mf.sharedMesh.name;
                string path = $"{AssetIO.Root}/Generated/S{ctx.stage}_{art.parent.name}_ColumnStumps.asset";
                AssetIO.EnsureFolder(AssetIO.Root + "/Generated");
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); mf.sharedMesh = existing; }
                else { AssetDatabase.CreateAsset(mesh, path); mf.sharedMesh = mesh; }
            }
        }

        // ------------------------------------------------------------------ loose pebbles

        /// <summary>Copy of the mesh (cached in Generated/) without the small disconnected pieces below its main body.</summary>
        static Mesh WithoutLoosePebbles(Mesh source)
        {
            string src = AssetDatabase.GetAssetPath(source);
            string path = $"{AssetIO.Root}/Generated/{System.IO.Path.GetFileNameWithoutExtension(src)}_{source.name}_NoPebbles.asset";
            if (src.StartsWith(AssetIO.Root + "/Generated/")) return source;
            var (piece, pieces) = StageGeometryAudit.MeshPieceIds(source, out _);
            float bodyBottom = pieces.Where(b => b.size.y >= 0.3f).Min(b => b.min.y);
            var loose = new HashSet<int>(Enumerable.Range(0, pieces.Count)
                .Where(i => pieces[i].size.y < 0.3f && pieces[i].max.x - pieces[i].min.x < 0.6f && pieces[i].center.y < bodyBottom + 0.35f));
            if (loose.Count == 0) return source;
            var mesh = Object.Instantiate(source);
            for (int sm = 0; sm < mesh.subMeshCount; sm++)
            {
                var tris = mesh.GetTriangles(sm);
                var keep = new List<int>(tris.Length);
                for (int i = 0; i < tris.Length; i += 3)
                    if (!loose.Contains(piece[tris[i]])) { keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]); }
                mesh.SetTriangles(keep, sm);
            }
            mesh.RecalculateBounds();
            mesh.name = source.name;
            AssetIO.EnsureFolder(AssetIO.Root + "/Generated");
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); return existing; }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // ------------------------------------------------------------------ island roots + rocks

        /// <summary>
        /// The island models carry hanging roots and bedrock clumps around their cliffs. Where one hangs free beside the
        /// cliff (not touching it) or right under a bridge end (it reads as a stake holding the bridge up), it is cut out
        /// of a per-island copy of that mesh. Root, moss and rock pieces that touch each other count as one clump.
        /// </summary>
        // island parts made to hang in the air under the island (sandfalls, crystal stalactites)
        static readonly string[] HangOnPurpose = { "Falling_Sand", "Hanging_Crystals" };

        static int TrimIslandHangers(StageContext ctx, List<string> notes)
        {
            Physics.SyncTransforms();
            var ends = BridgeEndPoints(ctx);
            int cut = 0;
            foreach (Transform island in ctx.islands)
            {
                var terrain = island.GetComponentsInChildren<MeshCollider>().FirstOrDefault(c => c.name == "Terrain");
                if (!terrain) continue;
                float topY = terrain.bounds.max.y;
                var parts = island.GetComponentsInChildren<MeshFilter>()
                    .Where(mf => mf.sharedMesh && mf.transform != terrain.transform && mf.GetComponent<MeshRenderer>()
                                 && mf.transform.parent == island
                                 && !HangOnPurpose.Any(h => mf.name.Contains(h))).ToList();
                // every piece of every part, in world space
                var all = new List<(MeshFilter mf, int id, Bounds b, List<Vector3> v)>();
                foreach (var mf in parts)
                {
                    var (pid, boxes) = StageGeometryAudit.MeshPieceIds(mf.sharedMesh, out int n);
                    var verts = mf.sharedMesh.vertices;
                    var m = mf.transform.localToWorldMatrix;
                    var lists = Enumerable.Range(0, n).Select(_ => new List<Vector3>()).ToArray();
                    for (int i = 0; i < verts.Length; i++) lists[pid[i]].Add(m.MultiplyPoint3x4(verts[i]));
                    for (int k = 0; k < n; k++)
                    {
                        if (lists[k].Count == 0) continue;
                        var b = new Bounds(lists[k][0], Vector3.zero);
                        foreach (var p in lists[k]) b.Encapsulate(p);
                        all.Add((mf, k, b, lists[k]));
                    }
                }
                // clumps: pieces whose boxes touch
                int[] grp = Enumerable.Range(0, all.Count).ToArray();
                int F(int a) { while (grp[a] != a) a = grp[a] = grp[grp[a]]; return a; }
                for (int a = 0; a < all.Count; a++)
                for (int b = a + 1; b < all.Count; b++)
                {
                    var ba = all[a].b; ba.Expand(0.1f);
                    if (ba.Intersects(all[b].b)) grp[F(a)] = F(b);
                }
                var hits = new Collider[16];
                bool Touches(List<Vector3> vs)
                {
                    for (int i = 0; i < vs.Count; i += 2)
                    {
                        int c = Physics.OverlapSphereNonAlloc(vs[i], 0.25f, hits, ~0, QueryTriggerInteraction.Ignore);
                        for (int h = 0; h < c; h++) if (hits[h] == terrain) return true;
                    }
                    return false;
                }
                var drop = new HashSet<(MeshFilter, int)>();
                foreach (var clump in Enumerable.Range(0, all.Count).GroupBy(F))
                {
                    var members = clump.Select(i => all[i]).ToList();
                    var cb = members[0].b; foreach (var mm in members) cb.Encapsulate(mm.b);
                    if (cb.max.y > topY - 0.15f || cb.size.y < 0.5f) continue;   // grass-level dressing / small chips
                    bool free = !members.Any(mm => Touches(mm.v));
                    bool stake = ends.Any(e => cb.max.y < e.y + 0.3f
                        && Vector2.Distance(new Vector2(e.x, e.z), new Vector2(Mathf.Clamp(e.x, cb.min.x, cb.max.x), Mathf.Clamp(e.z, cb.min.z, cb.max.z))) < 1.3f);
                    if (!free && !stake) continue;
                    foreach (var mm in members) drop.Add((mm.mf, mm.id));
                    notes.Add($"cut {(stake ? "stake-like" : "free-hanging")} {string.Join("+", members.Select(mm => mm.mf.name).Distinct())} clump at ({cb.center.x:0.0}, {cb.center.y:0.0}, {cb.center.z:0.0}) off {island.name}");
                    cut++;
                }
                foreach (var mf in parts)
                {
                    var ids = new HashSet<int>(drop.Where(d => d.Item1 == mf).Select(d => d.Item2));
                    if (ids.Count == 0) continue;
                    var (pid, _) = StageGeometryAudit.MeshPieceIds(mf.sharedMesh, out _);
                    var mesh = Object.Instantiate(mf.sharedMesh);
                    for (int sm = 0; sm < mesh.subMeshCount; sm++)
                    {
                        var tris = mesh.GetTriangles(sm);
                        var keep = new List<int>(tris.Length);
                        for (int i = 0; i < tris.Length; i += 3)
                            if (!ids.Contains(pid[tris[i]])) { keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]); }
                        mesh.SetTriangles(keep, sm);
                    }
                    mesh.RecalculateBounds();
                    mesh.name = mf.sharedMesh.name;
                    string path = $"{AssetIO.Root}/Generated/IslandTrim/S{ctx.stage}_{island.GetSiblingIndex()}_{island.name}_{mf.name}.asset";
                    AssetIO.EnsureFolder(AssetIO.Root + "/Generated/IslandTrim");
                    var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (existing) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); mf.sharedMesh = existing; }
                    else { AssetDatabase.CreateAsset(mesh, path); mf.sharedMesh = mesh; }
                }
            }
            return cut;
        }

        /// <summary>World points at the middle of both ends of every bridge deck (y = deck height).</summary>
        static List<Vector3> BridgeEndPoints(StageContext ctx)
        {
            var ends = new List<Vector3>();
            foreach (Transform bridge in ctx.bridges)
            {
                var pts = new List<Vector3>();
                foreach (var mf in bridge.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!mf.sharedMesh) continue;
                    var m = mf.transform.localToWorldMatrix;
                    foreach (var v in mf.sharedMesh.vertices) pts.Add(bridge.InverseTransformPoint(m.MultiplyPoint3x4(v)));
                }
                if (pts.Count == 0) continue;
                var lb = new Bounds(pts[0], Vector3.zero);
                foreach (var p in pts) lb.Encapsulate(p);
                bool alongZ = lb.size.z >= lb.size.x;
                var c = lb.center; c.y = lb.min.y;
                foreach (float s in new[] { -1f, 1f })
                {
                    var e = c + (alongZ ? new Vector3(0, 0, lb.extents.z * s) : new Vector3(lb.extents.x * s, 0, 0));
                    var w = bridge.TransformPoint(e); w.y = bridge.position.y;
                    ends.Add(w);
                }
            }
            return ends;
        }

        // ------------------------------------------------------------------ settle pass

        static readonly string[] Gameplay = { "Puzzle", "Plate", "Sensor", "Gate", "Portal", "Lift", "Seesaw", "Link", "Switch",
            "Hit", "Waypoint", "Hint", "Carry", "Pickup", "Weight", "Lens", "Mirror", "Bridge", "Vine",
            "FloatBob", "Spin", "Hover" };   // models that float on purpose
        // never moved by the settle pass (flat ground decals, or anchors other puzzle parts were placed against)
        static readonly HashSet<string> Fixed = new HashSet<string> { "Fireflies", "CounterweightLift_Frame",
            "RuinsMosaic", "StoneSteps", "Sand_Drift", "Rim patches" };
        // parts that sweep through space, appear/vanish, or hang in the air on purpose: never moved, removed or patched
        static readonly string[] Moving = { "Seesaw", "Animator", "Animation", "Lift", "ShadeTile", "SegmentReveal", "Reveal" };
        static readonly string[] AirBorne = { "beam", "Beam", "Wind", "Updraft", "Sandstorm", "MoonCrystal", "StarBeams", "Role cues", "_Solution" };

        internal struct Foot { public Vector3[] probes, far; public Vector3 center; public float baseY; public Bounds bounds; }

        /// <summary>
        /// Last dressing step. Every free-standing decor model (trees, rocks, lanterns, crystals, edge clusters, ground
        /// cover) is checked against the ground under its real base: one hovering above it is set down, one whose base
        /// hangs past the rim is walked inward (never into kept-clear puzzle/path areas or onto waypoints), or removed if
        /// there is no room. Ground cover sunk inside another model is removed. Puzzle pieces never move.
        /// </summary>
        internal static void Settle(StageContext ctx)
        {
            Physics.SyncTransforms();
            int lowered = 0, moved = 0, removed = 0;
            var notes = new List<string>();
            int trimmed = TrimIslandHangers(ctx, notes);
            var waypoints = ctx.waypoints ? ctx.waypoints.Cast<Transform>().Select(w => w.position).ToList() : new List<Vector3>();
            var blockers = new[] { ctx.puzzle, ctx.ruins, ctx.bridges, ctx.props }
                .SelectMany(g => g.GetComponentsInChildren<Renderer>())
                .Where(r => r.enabled && !(r is ParticleSystemRenderer) && !r.transform.IsChildOf(ctx.props) && r.bounds.size.y > 0.15f)
                .Select(r => r.bounds).ToList();

            var items = ctx.environment.Cast<Transform>()
                .Where(t => t != ctx.foliage && t != ctx.props && t != ctx.ruins && !Fixed.Contains(t.name))
                .Concat(ctx.foliage.Cast<Transform>().Where(t => t.name != "Fireflies"))
                .Concat(ctx.props.Cast<Transform>().Where(t => t.name == "Path"))   // other props belong to puzzles
                .Where(t => !IsGameplay(t) && !AirBorne.Any(a => t.name.Contains(a)))
                .ToList();
            int patched = 0;

            foreach (var t in items)
            {
                if (!Footprint(t, out var foot)) continue;
                bool path = t.parent == ctx.props;
                var gaps = foot.probes.Select(p => Gap(ctx, t, p, foot.baseY)).ToArray();
                if (gaps.All(g => g.HasValue))
                {
                    float min = gaps.Min(g => g.Value);
                    if (min > 0.05f) { t.position += Vector3.down * (min + 0.02f); lowered++; notes.Add($"lowered {t.name} {min:0.00}m"); }
                    continue;
                }
                var island = IslandUnder(ctx, foot.center);
                if (!island) { notes.Add($"removed {t.name} (no island)"); Object.DestroyImmediate(t.gameObject); removed++; continue; }
                var inward = island.GetComponentInChildren<MeshCollider>().bounds.center - foot.center;
                inward.y = 0f; inward.Normalize();
                bool done = false;
                for (float d = 0.2f; d <= (path ? 0.61f : 2.01f) && !done; d += 0.2f)
                {
                    var shift = inward * d;
                    var g = foot.probes.Select(p => Gap(ctx, t, p + shift, foot.baseY)).ToArray();
                    if (!g.All(x => x.HasValue)) continue;
                    if (EntersKeepClear(ctx, foot.center, foot.center + shift)) continue;
                    if (waypoints.Any(w => Mathf.Abs(w.y - foot.baseY) < 1.5f && Flat(w - (foot.center + shift)) < 1.0f)) continue;
                    var nb = new Bounds(foot.bounds.center + shift, foot.bounds.size); nb.Expand(new Vector3(-0.1f, 0f, -0.1f));
                    if (blockers.Any(b => b.Intersects(nb) && !b.Intersects(foot.bounds))) continue;
                    float min = g.Min(x => x.Value);
                    t.position += shift + Vector3.down * (min + 0.02f);
                    moved++; done = true;
                    notes.Add($"moved {t.name} {d:0.0}m in");
                }
                if (done) continue;
                var size = WorldBounds(t).size;
                bool small = t.parent == ctx.foliage || path || t.name == "EdgeCluster" || (Mathf.Max(size.x, size.z) < 1.3f && size.y < 1.6f);
                if (!small && PatchUnder(ctx, t, foot, notes)) { patched++; continue; }
                notes.Add($"removed {t.name} (over the rim, no room)"); Object.DestroyImmediate(t.gameObject); removed++;
            }

            // puzzle pieces, ruins and lift frames never move: give the ones that straddle the rim ground to stand on
            // one shelf per puzzle group (e.g. gate posts + door leaves), so shelves never stack on each other
            var shelves = new Dictionary<Transform, (List<Vector3> pts, float baseY)>();
            foreach (var t in Structures(ctx, items).ToList())
            {
                if (AirBorne.Any(a => t.name.Contains(a)) || HasMoving(t) || (t.parent && HasMoving(t.parent))) continue;
                // built with footings of its own (MoonLedge bank footings): a shelf would only cut through them
                if (t.GetComponentsInChildren<Transform>().Any(c => c.name.ToLowerInvariant().Contains("footing"))) continue;
                if (!Footprint(t, out var foot)) continue;
                var gaps = foot.probes.Select(p => Gap(ctx, t, p, foot.baseY)).ToArray();
                int held = gaps.Count(g => g.HasValue);
                // wholly over the void (bridges, perches, floating crystals) or wholly on the island: nothing to do
                if (held == gaps.Length || held < 3) continue;
                var key = t.parent == ctx.puzzle || t.parent == ctx.environment || t.parent == ctx.ruins || t.parent == ctx.props ? t : t.parent;
                if (!shelves.TryGetValue(key, out var s)) s = (new List<Vector3>(), foot.baseY);
                for (int i = 0; i < gaps.Length; i++)
                    if (!gaps[i].HasValue) { s.pts.Add(foot.probes[i]); s.pts.Add(foot.far[i]); }
                shelves[key] = (s.pts, Mathf.Min(s.baseY, foot.baseY));
            }
            foreach (var kv in shelves)
                if (RimPatch.Under(ctx, kv.Key.name, kv.Value.pts, kv.Value.baseY))
                {
                    patched++;
                    notes.Add($"rim patch under {Describe(kv.Key)} ({kv.Value.pts.Count / 2} points over the void)");
                }
            // bridge ends need no shelf once the island's stake-like roots under them are cut (TrimIslandHangers):
            // a shelf there only adds a sliver of grass poking out of the rim
            // patched += BridgeEnds(ctx, notes);

            // ground cover whose core cuts through another model's actual surface (temporary mesh colliders)
            var temps = new List<MeshCollider>();
            var hosts = ctx.environment.Cast<Transform>().Where(t => t != ctx.foliage && t != ctx.props)
                .Concat(new[] { ctx.puzzle, ctx.bridges });
            foreach (var mf in hosts.SelectMany(h => h.GetComponentsInChildren<MeshFilter>()))
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (!mf.sharedMesh || !r || !r.enabled || r.bounds.size.y < 0.15f || mf.GetComponent<Collider>()) continue;
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                temps.Add(mc);
            }
            Physics.SyncTransforms();
            foreach (var f in ctx.foliage.Cast<Transform>().Where(t => t.name != "Fireflies").ToList())
            {
                var fb = WorldBounds(f);
                if (fb.size == Vector3.zero) continue;
                var core = new Vector3(fb.extents.x * 0.45f, (fb.size.y - 0.06f) * 0.5f, fb.extents.z * 0.45f);
                var hit = Physics.OverlapBox(new Vector3(fb.center.x, fb.min.y + 0.06f + core.y, fb.center.z), core, Quaternion.identity,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    .FirstOrDefault(c => temps.Contains(c as MeshCollider));
                if (!hit) continue;
                notes.Add($"removed {f.name} (cuts into {hit.name})");
                Object.DestroyImmediate(f.gameObject);
                removed++;
            }
            foreach (var mc in temps) Object.DestroyImmediate(mc);
            Physics.SyncTransforms();
            // grounded decor whose only motion is a bobbing/spinning part (rune lanterns' glow) may slide too, never go
            var animated = ctx.environment.Cast<Transform>().Where(t => t && !items.Contains(t) && t != ctx.foliage && t != ctx.props
                    && t != ctx.ruins && !Fixed.Contains(t.name) && !AirBorne.Any(a => t.name.Contains(a)) && DecorMotionOnly(t)).ToList();
            removed += Unclash(ctx, items.Concat(animated).ToList(), animated, waypoints, notes, ref moved);
            BiomeKit.Log($"Stage {ctx.stage} settle: {lowered} set down, {moved} moved in from the rim, {removed} removed, {patched} rim patches, {trimmed} island root/rock clumps cut");
            foreach (var n in notes) BiomeKit.Log("  settle: " + n);
        }

        // flat things decor may stand on or sink into like the ground itself
        static readonly string[] GroundLike = { "Rim patches", "Sand_Drift", "RuinsMosaic", "StoneSteps", "Path" };

        /// <summary>
        /// Loose decor (trees, rocks, chests, lanterns, bushes...) whose mesh cuts into another solid model (a wall, a
        /// puzzle platform, a pillar, another prop) slides sideways to the nearest spot where it is clear of everything,
        /// fully on the ground, outside kept-clear puzzle areas and off waypoints. Small pieces with no such spot go.
        /// </summary>
        static int Unclash(StageContext ctx, List<Transform> items, List<Transform> keep, List<Vector3> waypoints, List<string> notes, ref int moved)
        {
            int removed = 0;
            using (var world = new StageGeometryAudit.ClashWorld(ctx.level))
            {
                bool Solid(Renderer r) =>
                    !r.transform.IsChildOf(ctx.islands) && !r.transform.IsChildOf(ctx.foliage)
                    && !GroundLike.Any(g => StageGeometryAudit.Rel(ctx.level, r.transform).Contains(g))
                    && !StageGeometryAudit.Rel(ctx.level, r.transform).StartsWith("DistantIslets");
                var solids = world.rends.Where(Solid).ToList();
                var samples = new Dictionary<Renderer, List<Vector3>>();
                foreach (var t in items)
                {
                    if (!t) continue;
                    var own = t.GetComponentsInChildren<Renderer>().Where(world.rends.Contains).ToList();
                    if (own.Count == 0) continue;
                    var pts = own.SelectMany(r => StageGeometryAudit.SamplePoints(r, out _)).ToList();
                    if (pts.Count == 0) continue;
                    var others = solids.Where(r => !r.transform.IsChildOf(t)).ToList();
                    Renderer worstHit = null;
                    float Worst(Vector3 shift)
                    {
                        var sp = pts.Select(p => p + shift).ToList();
                        var b = new Bounds(sp[0], Vector3.zero); foreach (var p in sp) b.Encapsulate(p);
                        float w = 0f; worstHit = null;
                        foreach (var o in others)
                        {
                            float d = world.Depth(sp, b, o, out _, out _);
                            if (o.bounds.Intersects(b))
                            {
                                // and the other way round: the other model poking into this one (moved back by the shift)
                                if (!samples.TryGetValue(o, out var os)) samples[o] = os = StageGeometryAudit.SamplePoints(o, out _);
                                var back = os.Select(p => p - shift).ToList();
                                if (back.Count > 0)
                                {
                                    var bb = new Bounds(back[0], Vector3.zero); foreach (var p in back) bb.Encapsulate(p);
                                    foreach (var r in own) d = Mathf.Max(d, world.Depth(back, bb, r, out _, out _));
                                }
                            }
                            if (d > w) { w = d; worstHit = o; }
                        }
                        return w;
                    }
                    float now = Worst(Vector3.zero);
                    if (now < 0.05f) continue;
                    string into = worstHit ? StageGeometryAudit.Rel(ctx.level, worstHit.transform) : "?";
                    var size0 = WorldBounds(t).size;
                    bool small0 = t.parent == ctx.foliage || (Mathf.Max(size0.x, size0.z) < 1.3f && size0.y < 1.6f);
                    // something that moves (a lift deck, a hinged tread) sweeps more than its resting pose: small decor
                    // in its way goes rather than being nudged to the edge of the sweep
                    if (small0 && !keep.Contains(t) && worstHit && worstHit.GetComponentsInParent<Component>(true).Any(c => c && Moving.Any(m => c.GetType().Name.Contains(m))))
                    {
                        notes.Add($"removed {t.name} (in the way of moving {into})");
                        Object.DestroyImmediate(t.gameObject); removed++;
                        Physics.SyncTransforms();
                        continue;
                    }
                    bool done = false;
                    if (Footprint(t, out var foot))
                        for (float d = 0.15f; d <= 1.51f && !done; d += 0.15f)
                            for (int k = 0; k < 16 && !done; k++)
                            {
                                var shift = Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward * d;
                                var g = foot.probes.Select(p => Gap(ctx, t, p + shift, foot.baseY)).ToArray();
                                if (!g.All(x => x.HasValue)) continue;
                                if (EntersKeepClear(ctx, foot.center, foot.center + shift)) continue;
                                if (waypoints.Any(w => Mathf.Abs(w.y - foot.baseY) < 1.5f && Flat(w - (foot.center + shift)) < 1.0f)) continue;
                                if (Worst(shift) >= 0.03f) continue;
                                t.position += shift + Vector3.down * (g.Min(x => x.Value) + 0.02f);
                                Physics.SyncTransforms();
                                moved++; done = true;
                                notes.Add($"moved {t.name} {d:0.00}m clear of {into} (was {now:0.00}m inside)");
                            }
                    if (done) continue;
                    var size = WorldBounds(t).size;
                    bool small = t.parent == ctx.foliage || (Mathf.Max(size.x, size.z) < 1.3f && size.y < 1.6f);
                    if (small && !keep.Contains(t))
                    {
                        notes.Add($"removed {t.name} (cut {now:0.00}m into {into}, no clear spot)");
                        Object.DestroyImmediate(t.gameObject); removed++;
                        Physics.SyncTransforms();
                    }
                    else notes.Add($"LEFT {t.name}: {now:0.00}m into {into}, no clear spot");
                }
            }
            return removed;
        }

        static bool HasMoving(Transform t) =>
            t.GetComponents<Component>().Concat(t.GetComponentsInChildren<Component>(true))
                .Any(c => c && Moving.Any(m => c.GetType().Name.Contains(m)));

        static bool IsGameplay(Transform t) =>
            t.GetComponentsInChildren<Component>(true).Any(c => c && Gameplay.Any(g => c.GetType().Name.Contains(g)));

        static bool PatchUnder(StageContext ctx, Transform t, Foot foot, List<string> notes)
        {
            var loose = new List<Vector3>();
            for (int i = 0; i < foot.probes.Length; i++)
                if (!Gap(ctx, t, foot.probes[i], foot.baseY).HasValue) { loose.Add(foot.probes[i]); loose.Add(foot.far[i]); }
            if (loose.Count == 0) return false;
            var patch = RimPatch.Under(ctx, t.name, loose, foot.baseY);
            if (!patch) return false;
            notes.Add($"rim patch under {Describe(t)} ({loose.Count / 2} points over the void)");
            return true;
        }

        static string Describe(Transform t) => t.parent ? t.parent.name + "/" + t.name : t.name;

        /// <summary>Immovable things that stand on the ground: puzzle pieces (groups opened up), ruins, and decor that
        /// the settle pass may not move (fixed anchors and gameplay-carrying props).</summary>
        static IEnumerable<Transform> Structures(StageContext ctx, List<Transform> movable)
        {
            foreach (Transform t in ctx.puzzle)
            {
                bool group = !t.GetComponent<Renderer>() && t.Cast<Transform>().Count(c => c.GetComponentInChildren<Renderer>()) > 2;
                foreach (var s in group ? t.Cast<Transform>() : new[] { t })
                    if (s.gameObject.activeInHierarchy && !Moving.Any(m => s.GetComponentsInChildren<Component>(true).Any(c => c && c.GetType().Name.Contains(m))))
                        yield return s;
            }
            foreach (Transform t in ctx.ruins) yield return t;
            foreach (Transform t in ctx.environment)
                if (t && t != ctx.foliage && t != ctx.props && t != ctx.ruins && t.name != "Rim patches" && !movable.Contains(t)
                    && !IsFloating(t)) yield return t;
            foreach (Transform t in ctx.props) if (t && !movable.Contains(t)) yield return t;
        }

        static bool DecorMotionOnly(Transform t)
        {
            var tags = t.GetComponentsInChildren<Component>(true).Where(c => c && Gameplay.Any(g => c.GetType().Name.Contains(g))).ToList();
            return tags.Count > 0 && tags.All(c => c.transform != t && (c.GetType().Name.Contains("FloatBob") || c.GetType().Name.Contains("Spin") || c.GetType().Name.Contains("Hover")));
        }

        static bool IsFloating(Transform t) =>
            t.GetComponentsInChildren<Component>(true).Any(c => c && (c.GetType().Name.Contains("FloatBob") || c.GetType().Name.Contains("Spin")));

        /// <summary>Bridge ends: the posts / deck lip within 0.8 m of each end that stand past the rim get a shelf.</summary>
        static int BridgeEnds(StageContext ctx, List<string> notes)
        {
            int count = 0;
            foreach (Transform bridge in ctx.bridges)
            {
                if (Moving.Any(m => bridge.GetComponentsInChildren<Component>(true).Any(c => c && c.GetType().Name.Contains(m)))) continue;
                var pts = new List<Vector3>();
                foreach (var mf in bridge.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!mf.sharedMesh) continue;
                    var m = mf.transform.localToWorldMatrix;
                    foreach (var v in mf.sharedMesh.vertices) pts.Add(bridge.InverseTransformPoint(m.MultiplyPoint3x4(v)));
                }
                if (pts.Count == 0) continue;
                var lb = new Bounds(pts[0], Vector3.zero);
                foreach (var p in pts) lb.Encapsulate(p);
                bool alongZ = lb.size.z >= lb.size.x;
                float deckY = bridge.position.y;
                foreach (float end in new[] { -1f, 1f })
                {
                    float tip = alongZ ? (end < 0 ? lb.min.z : lb.max.z) : (end < 0 ? lb.min.x : lb.max.x);
                    var zone = pts.Where(p => Mathf.Abs((alongZ ? p.z : p.x) - tip) < 0.8f
                                              && bridge.TransformPoint(p).y < deckY + 0.25f).ToList();
                    if (zone.Count == 0) continue;
                    // the four outer corners of the end and its middle
                    var probes = new List<Vector3>();
                    foreach (float side in new[] { -1f, 1f })
                    foreach (float along in new[] { 0f, 1f })
                    {
                        var dir = (alongZ ? new Vector3(side, 0, along * end) : new Vector3(along * end, 0, side)).normalized;
                        var c0 = zone.Aggregate(Vector3.zero, (a, p) => a + p) / zone.Count;
                        probes.Add(bridge.TransformPoint(zone.OrderByDescending(p => Vector3.Dot(p - c0, dir)).First()));
                    }
                    float baseY = probes.Min(p => p.y);
                    var loose = probes.Where(p => !Gap(ctx, bridge, p, Mathf.Max(baseY, deckY - 0.1f)).HasValue).ToList();
                    // over the void at both near corners means this end lands on nothing here (e.g. a hidden bridge)
                    if (loose.Count == 0 || loose.Count == probes.Count) continue;
                    var patch = RimPatch.Under(ctx, bridge.name + (end < 0 ? " start" : " end"), loose, deckY);
                    if (!patch) continue;
                    notes.Add($"rim patch under {bridge.name} {(end < 0 ? "start" : "end")} ({loose.Count} corners over the void)");
                    count++;
                }
            }
            return count;
        }

        internal static bool Footprint(Transform t, out Foot foot)
        {
            foot = default;
            var pts = new List<Vector3>();
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>())
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (!mf.sharedMesh || !r || !r.enabled) continue;
                var m = mf.transform.localToWorldMatrix;
                foreach (var v in mf.sharedMesh.vertices) pts.Add(m.MultiplyPoint3x4(v));
            }
            if (pts.Count == 0) return false;
            // Models are seated by their pivot. The base is everything up to just above it, so roots or rocks that
            // droop down past the rim still count as part of the footprint.
            float minY = pts.Min(p => p.y);
            float baseY = Mathf.Max(minY, Mathf.Min(t.position.y, minY + 0.6f));
            var b = pts.Where(p => p.y < baseY + 0.2f).ToList();
            var c = b.Aggregate(Vector3.zero, (a, p) => a + p) / b.Count;
            var probes = new List<Vector3> { c };
            var extremes = new List<Vector3> { c };
            for (int k = 0; k < 8; k++)
            {
                var dir = Quaternion.Euler(0, k * 45f, 0) * Vector3.forward;
                var far = b.OrderByDescending(p => Vector3.Dot(p - c, dir)).First();
                probes.Add(Vector3.Lerp(c, far, 0.85f));
                extremes.Add(far);
            }
            foot.probes = probes.ToArray();
            foot.far = extremes.ToArray();
            foot.center = c;
            foot.baseY = baseY;
            var bb = new Bounds(b[0], Vector3.zero);
            foreach (var p in b) bb.Encapsulate(p);
            bb.max = new Vector3(bb.max.x, baseY + 0.6f, bb.max.z);
            foot.bounds = bb;
            return true;
        }

        /// <summary>Height of the base above the ground under p (null if no walkable ground within reach).</summary>
        internal static float? Gap(StageContext ctx, Transform self, Vector3 p, float baseY)
        {
            var hits = Physics.RaycastAll(new Vector3(p.x, baseY + 0.8f, p.z), Vector3.down, 1.3f, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore)
                // the rounded rim bevel (normal ~0.6) does not count: a root resting there hangs over the cliff
                .Where(h => !h.collider.transform.IsChildOf(self) && h.normal.y > 0.75f && !UnderEdgeGuard(h.collider.transform))
                .OrderBy(h => h.distance).ToArray();
            if (hits.Length == 0) return null;
            return baseY - hits[0].point.y;
        }

        static bool UnderEdgeGuard(Transform t)
        {
            for (; t; t = t.parent) if (t.name.StartsWith("EdgeGuard") || t.name.StartsWith("Rails")) return true;
            return false;
        }

        static Transform IslandUnder(StageContext ctx, Vector3 p)
        {
            Transform best = null; float bestD = float.MaxValue;
            foreach (Transform island in ctx.islands)
            {
                var col = island.GetComponentInChildren<MeshCollider>();
                if (!col) continue;
                var cp = col.bounds.ClosestPoint(p);
                float d = (cp - p).sqrMagnitude + Mathf.Abs(col.bounds.max.y - p.y);
                if (d < bestD) { bestD = d; best = island; }
            }
            return best;
        }

        static bool EntersKeepClear(StageContext ctx, Vector3 from, Vector3 to)
        {
            var a = ctx.level.InverseTransformPoint(from);
            var b = ctx.level.InverseTransformPoint(to);
            return ctx.keepClear.Any(r => r.Contains(new Vector2(b.x, b.z)) && !r.Contains(new Vector2(a.x, a.z)));
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        static Bounds WorldBounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static void ClearGroundCover(Transform foliage, Transform subject, float margin)
        {
            var bounds = BiomeKit.LocalBounds(subject.gameObject, subject);
            foreach (var plant in foliage.Cast<Transform>().ToArray())
            {
                var p = subject.InverseTransformPoint(plant.position);
                if (Mathf.Abs(p.y - bounds.min.y) < 0.3f && Mathf.Abs(p.x - bounds.center.x) < bounds.extents.x + margin
                    && Mathf.Abs(p.z - bounds.center.z) < bounds.extents.z + margin)
                    Object.DestroyImmediate(plant.gameObject);
            }
        }

        static void Ground(StageContext ctx, Transform island, string name, float x, float z, float halfX, float halfZ)
        {
            var prop = Closest(ctx.environment, name, island.position);
            var mesh = BiomeKit.LocalBounds(prop.gameObject, prop.parent);
            var at = prop.localPosition + new Vector3(x, 0f, z);
            var inward = prop.parent.InverseTransformPoint(island.position) - at;
            inward.y = 0f;
            // If part of the footprint is still beyond the rim, try moving a little farther in.
            var step = inward.normalized * 0.3f;
            var probes = new[] { Vector3.zero, new Vector3(halfX, 0f, halfZ), new Vector3(halfX, 0f, -halfZ),
                new Vector3(-halfX, 0f, halfZ), new Vector3(-halfX, 0f, -halfZ) };
            for (int attempt = 0; attempt < 5; attempt++, at += step)
            {
                float low = float.PositiveInfinity;
                float high = float.NegativeInfinity;
                int supported = 0;
                foreach (var probe in probes)
                {
                    if (!GroundBelow(island, prop.parent.TransformPoint(at + probe), out var hit)) break;
                    float height = prop.parent.InverseTransformPoint(hit).y;
                    low = Mathf.Min(low, height);
                    high = Mathf.Max(high, height);
                    supported++;
                }
                if (supported != probes.Length || high - low > 0.24f) continue;
                at.y = low + prop.localPosition.y - mesh.min.y - 0.025f;
                prop.localPosition = at;
                return;
            }
            Debug.LogWarning($"Could not seat {prop.name} on {island.name} at the adjusted position.", prop);
        }

        static Transform Closest(Transform parent, string name, Vector3 near) => parent.Cast<Transform>()
            .Where(t => t.name == name).OrderBy(t => (t.position - near).sqrMagnitude).First();

        static bool GroundBelow(Transform island, Vector3 point, out Vector3 ground)
        {
            var ray = new Ray(point + Vector3.up * 0.8f, Vector3.down);
            var hit = Physics.RaycastAll(ray, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Where(h => h.collider is MeshCollider && h.collider.transform.IsChildOf(island) && h.normal.y > 0.6f)
                .OrderBy(h => h.distance).FirstOrDefault();
            ground = hit.point;
            return hit.collider;
        }

        static Transform Stone(Transform parent, string name, Material material, Vector3 center, Vector3 size)
        {
            const string path = AssetIO.Root + "/Generated/BankFooting.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                var builder = new MeshBuilder(1703);
                builder.BevelBox(Vector3.zero, Vector3.one, 0.13f, (_, _) => Vector2.zero);
                mesh = AssetIO.SaveMesh(builder.ToMesh("BankFooting"), path, false);
            }
            var footing = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            footing.transform.SetParent(parent, false);
            footing.transform.localPosition = center;
            footing.transform.localScale = size;
            footing.GetComponent<MeshFilter>().sharedMesh = mesh;
            footing.GetComponent<MeshRenderer>().sharedMaterial = material;
            return footing.transform;
        }
    }
}
