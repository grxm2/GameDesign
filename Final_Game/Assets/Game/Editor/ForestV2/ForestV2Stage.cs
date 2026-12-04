using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Stage 1 FLOATING FOREST, layout V2. Same four co-op beats as BiomeStages.BuildStage1, spread
    /// over five bigger islands (Waygate_Isles_Forest_V2) so no wall or hedge has to cut an island in two:
    ///   1. Meadow (Isle_Court_M_A): Heavy Tide holds the blue plate; the garden gate on the rope-bridge
    ///      head sinks only while she stands there, so Ember crosses alone to the grove.
    ///   2. Grove (Isle_Hub_L): a closed hedge hollow with a tiny crawl hole. Tiny Ember crawls in and
    ///      steps on the switch: the vine bridge grows back to Tide's side of the meadow.
    ///   3. Summit (Isle_Terrace_S_A, 2.4 m up): Giant Ember climbs the stone step and wakes the wind;
    ///      Feather Tide rides the updraft up beside the step.
    ///   3b. Mushroom seesaw (no bridge to the court): Giant Ember lands on the high end and flings
    ///      Feather Tide over the gap; Heavy Tide steps on the court's bell mushroom, whose vine yanks
    ///      the seesaw and flings Tiny Ember across. The slam must be 4x the flyer's weight.
    ///   4. Waygate court (Isle_Court_M_B): Heavy Tide on the blue plate AND Giant Ember on the amber
    ///      plate together drop the leaf barrier inside the Team Arch. The extending bridge leads to the
    ///      portal islet (Isle_Terrace_S_B) and both players step into the green waygate.
    /// Bridges are placed from the measured island rims, so islands can be resized in Maya without
    /// editing numbers here. Level space: x = screen down-right, z = screen up-right, y = up.
    /// </summary>
    public static class ForestV2Stage
    {
        const string S = "Shared/", F = "Forest/";
        const float Up = 2.4f;
        static readonly Vector3 Down = new Vector3(0f, -3.3f, 0f);
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static GameObject[] G(params GameObject[] g) => g;
        static Transform[] T(params Transform[] t) => t;

        /// <summary>
        /// Slides a spinning part (windmill sails) out along its axle until no point of its whole sweep passes through
        /// the body behind it (the stone base is wider than the wooden tower, so the low blade grazed it every turn).
        /// </summary>
        internal static void ClearSweep(Transform spinner, Transform body)
        {
            if (!spinner || !body) return;
            var sm = spinner.GetComponent<MeshFilter>(); var bm = body.GetComponent<MeshFilter>();
            if (!sm || !bm || !sm.sharedMesh || !bm.sharedMesh) return;
            var axis = Vector3.forward;   // SpinAxis axis, in the spinner's own space
            var blade = sm.sharedMesh.vertices;
            var toSpin = spinner.worldToLocalMatrix * body.localToWorldMatrix;
            var hull = bm.sharedMesh.vertices.Select(v => toSpin.MultiplyPoint3x4(v)).ToList();
            float Radial(Vector3 p) => new Vector2(p.x, p.y).magnitude;
            const float hub = 0.45f;   // the hub itself is meant to sit against the tower
            float reach = blade.Max(Radial);
            var sweep = blade.Where(v => Radial(v) > hub).ToList();
            if (sweep.Count == 0) return;
            // which side of the sail disc the body is on
            float side = Mathf.Sign(hull.Average(p => p.z));
            float bladeBack = side < 0 ? sweep.Min(v => v.z) : sweep.Max(v => v.z);
            var near = hull.Where(p => Radial(p) > hub && Radial(p) < reach + 0.08f).ToList();
            if (near.Count == 0) return;
            float bodyFront = side < 0 ? near.Max(p => p.z) : near.Min(p => p.z);
            const float gap = 0.15f;   // a visible gap, not edges brushing past each other
            float need = side < 0 ? bodyFront + gap - bladeBack : bladeBack - (bodyFront - gap);
            BiomeKit.Log($"Forest V2: {spinner.name} sweep clearance to {body.name}: {gap - need:0.00} m");
            if (need <= 0f) return;
            spinner.localPosition += spinner.localRotation * (-side * need * Vector3.Scale(axis, spinner.localScale));
            BiomeKit.Log($"Forest V2: {spinner.name} moved {need:0.00} m out along the axle to clear {body.name}");
        }

        /// <summary>Level z of an island's rim along a line of constant x (sign +1 = far side, -1 = near side).</summary>
        internal static float RimZ(BiomeKit.IslandHandle h, float x, int sign)
        {
            float last = h.center.z;
            for (float d = 0f; d < 40f; d += 0.04f)
            {
                var p = new Vector3(x, h.center.y, h.center.z + sign * d);
                if (!h.Inside(p, 0f)) return last;
                last = p.z;
            }
            return last;
        }

        internal static void MoveIsland(BiomeKit.IslandHandle h, Vector3 c)
        {
            h.center = c;
            h.go.transform.localPosition = c;
        }

        /// <summary>Places island 'b' beyond island 'a' along +z so a bridge of length 'len' on lane x overlaps both rims by 'overlap'.</summary>
        static float PlaceBeyond(BiomeKit.IslandHandle a, BiomeKit.IslandHandle b, float laneX, float bCenterX, float bY, float len, float overlap)
        {
            float rimA = RimZ(a, laneX, +1);
            MoveIsland(b, new Vector3(bCenterX, bY, 0f));
            float back = -RimZ(b, laneX, -1);   // distance from b's center back to its near rim on that lane
            float z = rimA + (len - 2f * overlap) + back;
            MoveIsland(b, new Vector3(bCenterX, bY, z));
            return (rimA + RimZ(b, laneX, -1)) * 0.5f;   // bridge center z
        }

        // ------------------------------------------------------------------ path set
        static void PathLine(StageContext ctx, Vector3 a, Vector3 b, bool capStart = false, bool capEnd = false)
        {
            Vector3 d = b - a; d.y = 0f;
            float len = d.magnitude;
            if (len < 0.5f) return;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 2f));
            for (int i = 0; i < n; i++)
            {
                var p = Vector3.Lerp(a, b, (i + 0.5f) / n);
                string rel = (i == 0 && capStart) ? F + "Path_End" : (i == n - 1 && capEnd) ? F + "Path_End" : F + "Path_Straight_2m";
                float y = (i == 0 && capStart) ? yaw + 180f : yaw;
                BiomeKit.Model(ctx, rel, ctx.props, p, y + ctx.R(-3f, 3f), 1f, "Path");
            }
            StageKit.KeepClear(ctx, (a + b) * 0.5f, Mathf.Abs(d.x) * 0.5f + 1.0f, Mathf.Abs(d.z) * 0.5f + 1.0f);
        }

        static void Landing(StageContext ctx, Vector3 at, float yaw)
        {
            BiomeKit.Model(ctx, F + "Path_Landing", ctx.props, at, yaw, 1f, "Path_Landing");
            StageKit.KeepClear(ctx, at, 1.8f, 1.6f);
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>
        /// A winding flagstone trail through the control points: Catmull-Rom curve, one ~1 m stone step
        /// (Path_Step_A/B/C) every 0.9 m, turned along the curve, with a little sideways wander. The first
        /// and last steps are smaller so the trail fades into the grass instead of stopping square.
        /// </summary>
        static void PathCurve(StageContext ctx, params Vector3[] pts) => Trail(ctx, F, pts);

        /// <summary>Winding trail from a stage folder's Path_Step_A/B/C ("Forest/", "Ruins/" ...).</summary>
        internal static void Trail(StageContext ctx, string folder, params Vector3[] pts)
        {
            var samples = new List<Vector3>();
            for (int s = 0; s < pts.Length - 1; s++)
            {
                Vector3 p0 = pts[Mathf.Max(s - 1, 0)], p1 = pts[s], p2 = pts[s + 1], p3 = pts[Mathf.Min(s + 2, pts.Length - 1)];
                for (int k = 0; k < 24; k++) samples.Add(CatmullRom(p0, p1, p2, p3, k / 24f));
            }
            samples.Add(pts[pts.Length - 1]);

            var cum = new float[samples.Count];
            for (int i = 1; i < samples.Count; i++) cum[i] = cum[i - 1] + Vector3.Distance(samples[i - 1], samples[i]);
            float total = cum[cum.Length - 1];
            int steps = Mathf.Max(2, Mathf.RoundToInt(total / 0.9f));
            string[] kinds = { folder + "Path_Step_A", folder + "Path_Step_B", folder + "Path_Step_C" };
            int j = 0;
            for (int i = 0; i <= steps; i++)
            {
                float d = total * i / steps;
                while (j < cum.Length - 2 && cum[j + 1] < d) j++;
                float u = Mathf.InverseLerp(cum[j], cum[j + 1], d);
                Vector3 p = Vector3.Lerp(samples[j], samples[j + 1], u);
                Vector3 tan = samples[j + 1] - samples[j]; tan.y = 0f;
                float yaw = Mathf.Atan2(tan.x, tan.z) * Mathf.Rad2Deg;
                Vector3 side = new Vector3(tan.z, 0f, -tan.x).normalized;
                p += side * (0.12f * Mathf.Sin(i * 1.7f) + ctx.R(-0.06f, 0.06f));
                bool end = i == 0 || i == steps;
                float scale = end ? 0.72f : (i == 1 || i == steps - 1) ? 0.9f : ctx.R(0.95f, 1.05f);
                BiomeKit.Model(ctx, kinds[ctx.rng.Next(kinds.Length)], ctx.props, p, yaw + ctx.R(-10f, 10f) + (ctx.rng.Next(2) == 0 ? 0f : 180f), scale, "Path");
                StageKit.KeepClear(ctx, p, 0.95f, 0.95f);
            }
        }

        static GameObject Waystone(StageContext ctx, Vector3 at, float yaw)
        {
            var w = BiomeKit.Decor(ctx, F + "Waystone", at, yaw, 1f, BiomeKit.Col.Small);
            var glow = BiomeKit.Part(w, "Rune_Glow");
            if (glow) BiomeKit.Glow(w, glow.localPosition + Vector3.up * 0.1f, new Color(0.7f, 1f, 0.85f), 2.2f, 0.7f);
            return w;
        }

        /// <summary>One of the Team Arch seats as a weight key. The seat mesh sinks while pressed.</summary>
        static WeightPlate Seat(StageContext ctx, GameObject arch, string part, float required, Color glow, string hint)
        {
            var seat = BiomeKit.Part(arch, part);
            var r = seat.GetComponent<Renderer>();
            Vector3 c = ctx.level.InverseTransformPoint(r.bounds.center);
            Vector3 archLevel = arch.transform.localPosition;
            // the zone reaches forward from the seat so a Giant (radius ~0.9) standing in front of the post counts
            Vector3 forward = (new Vector3(c.x, archLevel.y, c.z) - archLevel); forward.y = 0f; forward.x = 0f;
            float dir = Mathf.Sign(forward.z);
            var zone = new GameObject(part + " (key)");
            zone.transform.SetParent(ctx.puzzle, false);
            zone.transform.localPosition = new Vector3(c.x, archLevel.y, c.z + dir * 0.45f);
            BiomeKit.Box(zone, new Vector3(0, 0.8f, 0), new Vector3(1.7f, 1.6f, 2.0f), true);
            zone.AddComponent<WeightZone>();
            var wp = zone.AddComponent<WeightPlate>();
            wp.requiredWeight = required;
            wp.pressTop = seat;
            wp.pressDepth = 0.08f;
            wp.glow = BiomeKit.Glow(zone, new Vector3(0, 0.7f, -dir * 0.45f), glow, 3.0f, 1.3f);
            wp.idleColor = glow;
            wp.tooLightHint = hint;
            return wp;
        }

        static void WP(StageContext ctx, string name, Vector3 levelPos) => StageKit.Waypoint(ctx, name, levelPos);

        public static void Build(Lib lib)
        {
            BiomeKit.Reset();
            var theme = new StageTheme { sceneName = GameFlow.StageScenes[0], sky = new Color(0.45f, 0.58f, 0.69f), orthoSize = 10.5f };
            var ctx = StageKit.Begin(lib, theme, 1);

            // ================================================================ islands (positions from rims)
            var meadow = BiomeKit.Island(ctx, F + "Isle_Court_M_A", P(0, 0, 0));
            var grove = BiomeKit.Island(ctx, F + "Isle_Hub_L", P(0, 0, 30));
            MoveIsland(grove, P(0, 0, 0));
            // pick the two parallel bridge lanes (Ember's rope bridge east, Tide's vine bridge west) whose
            // meadow-to-grove gaps match, so both 7.8 m bridges rest ~0.55 m on each rim
            float ropeX = 4f, vineX = -4.5f, best = float.MaxValue;
            for (float rx = 2.5f; rx <= 6.01f; rx += 0.25f)
                for (float vx = -6.5f; vx <= -2.99f; vx += 0.25f)
                {
                    float needR = RimZ(meadow, rx, +1) - RimZ(grove, rx, -1);
                    float needV = RimZ(meadow, vx, +1) - RimZ(grove, vx, -1);
                    float cost = Mathf.Abs(needR - needV) + 0.05f * (Mathf.Abs(rx - 4f) + Mathf.Abs(vx + 4.5f));
                    if (cost < best) { best = cost; ropeX = rx; vineX = vx; }
                }
            float rimM_rope = RimZ(meadow, ropeX, +1), rimM_vine = RimZ(meadow, vineX, +1);
            float backRope = -RimZ(grove, ropeX, -1), backVine = -RimZ(grove, vineX, -1);
            float groveZ = Mathf.Max(rimM_rope + backRope, rimM_vine + backVine) + 7.8f - 2f * 0.55f;
            MoveIsland(grove, P(0, 0, groveZ));
            float ropeMid = (rimM_rope + RimZ(grove, ropeX, -1)) * 0.5f;
            float vineMid = (rimM_vine + RimZ(grove, vineX, -1)) * 0.5f;
            BiomeKit.Log($"Forest V2: lanes rope x {ropeX:0.00} / vine x {vineX:0.00}, meadow rim {rimM_rope:0.00}/{rimM_vine:0.00}, grove z {groveZ:0.00}, rope gap {RimZ(grove, ropeX, -1) - rimM_rope:0.00}, vine gap {RimZ(grove, vineX, -1) - rimM_vine:0.00}");

            // summit: its near rim tucks 0.9 m inside the grove's far rim (it floats 2.4 m higher)
            const float sumX = -5.0f;
            var summit = BiomeKit.Island(ctx, F + "Isle_Terrace_S_A", P(sumX, Up, 0));
            float sumBack = -RimZ(summit, sumX, -1);
            float groveFar = RimZ(grove, sumX, +1);
            float summitZ = groveFar - 0.9f + sumBack;
            MoveIsland(summit, P(sumX, Up, summitZ));

            // waygate court beyond the summit (rope bridge on lane x = sumX), then the portal islet (extending bridge)
            const float courtX = -1.0f, arrowX = 2.5f;
            var court = BiomeKit.Island(ctx, F + "Isle_Court_M_B", P(courtX, Up, 0));
            float bridge2Mid = PlaceBeyond(summit, court, sumX, courtX, Up, 7.8f, 0.55f);
            var islet = BiomeKit.Island(ctx, F + "Isle_Terrace_S_B", P(arrowX, Up, 0));
            float courtFar = RimZ(court, arrowX, +1);
            MoveIsland(islet, P(arrowX, Up, 0));
            float isletBack = -RimZ(islet, arrowX, -1);
            float extStart = courtFar - 0.45f;                    // ExtendBridge pivot is its near end, deck 6 m
            float isletZ = extStart + 6f - 0.45f + isletBack;
            MoveIsland(islet, P(arrowX, Up, isletZ));

            // ================================================================ players, camera, arrival
            var spawn = P(-4.0f, 0.55f, -3.2f);
            StageKit.SpawnPlayer(ctx, spawn);
            StageKit.CreateCamera(ctx);
            StageKit.CreateKillZone(ctx);
            BiomeKit.PortalParts(ctx, F + "Portal_Green_Frame", F + "Portal_Green_Surface", P(-6.6f, 0, -4.4f), 20f);

            // ================================================================ 1. meadow: Heavy plate holds the garden gate
            var tidePlate1 = BiomeKit.Plate(ctx, F + "CoopPlate_Tide", S + "WeightTablet", P(-4.6f, 0, 2.4f), 0f, 3f,
                "Too light! This plate wants three iron weights' worth. Tide, go Heavy (.)");
            float gateZ = rimM_rope - 0.3f;
            var gate = BiomeKit.Gate(ctx, S + "Gate", P(ropeX, 0, gateZ), 0f);
            BiomeKit.Link(gate.root, new PuzzleSensor[] { tidePlate1 }, false, null, null, T(gate.door), Down);
            // the bridge's end posts would stand inside the closed door leaves (gate 0.3 m in from the rim, bridge 0.55 m
            // onto the island): start it just past the doors instead; the leaves swing the other way (-z)
            BiomeKit.Bridge(ctx, S + "RopeBridge", P(ropeX, 0, ropeMid + 0.35f), 0f, 7.8f);

            var vine = BiomeKit.Bridge(ctx, F + "VineBridge", P(vineX, 0, vineMid), 0f, 7.8f);
            vine.SetActive(false);
            StageKit.ClearStatic(vine);
            var vineGapMeadow = new BiomeKit.Opening(P(vineX, 0, rimM_vine), 1.6f, true);
            var vineGapGrove = new BiomeKit.Opening(P(vineX, 0, RimZ(grove, vineX, -1)), 1.6f, true);

            StageKit.Hint(ctx, spawn, P(6, 2, 4), "Ember changes HEIGHT (Q / E). Tide changes WEIGHT (, / .).", 7f);
            StageKit.Hint(ctx, P(-4.6f, 0, 2.4f), P(3.6f, 2, 3.6f), "Tide, turn Heavy (.) and hold the blue plate. The garden gate only stays open while you stand there!", 6f);
            StageKit.Hint(ctx, P(ropeX, 0, gateZ - 2.2f), P(4, 2, 2.4f), "The garden gate guards the rope bridge. Someone heavy must hold the plate.", 5f);

            // ================================================================ 2. grove: hedge hollow (Tiny only) -> vine bridge
            var hollow = P(6.2f, 0, groveZ + 0.8f);
            foreach (var x in new[] { -1.55f, 1.55f })
                BiomeKit.Wall(ctx, F + "Hedge", hollow + P(x, 0, -1.8f), 0f, 2f, 0, 0, 0.8f, 0.05f);
            foreach (var x in new[] { -2.1f, 0f, 2.1f })
                BiomeKit.Wall(ctx, F + "Hedge", hollow + P(x, 0, 1.8f), 0f, 2f, 0, 0, 0.8f, 0.05f);
            foreach (var sx in new[] { -2.7f, 2.7f })
                foreach (var z in new[] { -0.9f, 1.1f })
                    BiomeKit.Wall(ctx, F + "Hedge", hollow + P(sx, 0, z), 90f, 2f, 0, 0, 0.8f, 0.05f);
            BiomeKit.HoleFrame(ctx, S + "HoleFrame", hollow + P(0, 0, -1.8f), 0f);
            var lintel = new GameObject("Hollow lintel (Tiny hole 1.0 x 1.1)");
            lintel.transform.SetParent(ctx.ruins, false);
            lintel.transform.localPosition = hollow + P(0, 0, -1.8f);
            BiomeKit.Box(lintel, new Vector3(0, (1.1f + BiomeKit.CapTop) * 0.5f, 0), new Vector3(1.1f, BiomeKit.CapTop - 1.1f, 0.8f));
            StageKit.KeepClear(ctx, hollow, 3.4f, 2.6f);
            var vineSwitch = BiomeKit.Switch(ctx, S + "SwitchButton", hollow, 0f, G(vine), null, "Switch_VineBridge", ButtonFaceKit.Who.Soar);

            StageKit.Hint(ctx, hollow + P(0, 0, -3.2f), P(3, 2, 2.2f), "A tiny hollow in the hedge. Ember, shrink (Q) and crawl through!", 6f);
            StageKit.Hint(ctx, hollow, P(3, 2, 2.4f), "Step on the switch: the glowing seeds carry its magic to the vine bridge for Tide!", 5f);

            // ================================================================ 3. summit: Giant step + wind switch + Feather updraft
            const float stepX = sumX + 1.7f, ventX = sumX - 2.3f;
            float stepZ = RimZ(summit, stepX, -1) + 0.25f - 0.8f;     // back face 0.25 m under the summit lip
            // rocky ledge: the collider stays an exact 3.0 x 2.4 x 1.6 block so only a Giant (jump 3.0) climbs it
            var step = BiomeKit.Model(ctx, F + "SummitStep_Rock", ctx.ruins, P(stepX, 0, stepZ), 0f, 1f, "SummitStep_Rock");
            BiomeKit.Box(step, new Vector3(0, 1.2f, 0), new Vector3(3.0f, 2.4f, 1.6f));
            SummitStepKit.Build(ctx, step);   // chunky stacked-rock ledge with the glowing Giant rune
            float ventZ = RimZ(summit, ventX, -1) - 1.25f;
            var updraft = BiomeKit.Updraft(ctx, F + "Updraft", P(ventX, 0, ventZ), 5.6f);
            updraft.SetActive(false);
            var windSwitch = BiomeKit.Switch(ctx, S + "SwitchButton", P(sumX + 2.6f, Up, summitZ + 0.6f), 0f, G(updraft), null, "Switch_Wind", ButtonFaceKit.Who.Soar);
            // the vent stays visible asleep, a marker floats over the switch, wisps run from it down to the vent
            WindWakeKit.Build(ctx, updraft, windSwitch, P(ventX, Up, RimZ(summit, ventX, -1) + 0.3f));
            StageKit.Hint(ctx, P(stepX, Up, RimZ(summit, stepX, -1) + 1.1f), P(3.2f, 2, 2f), "You made it up, Ember! Follow the wind marker and step on its switch to wake the vent for Tide.", 6f);

            StageKit.Hint(ctx, P(stepX, 0, stepZ - 1.6f), P(3.6f, 2, 2.2f), "Too high to jump... unless Ember grows into a Giant (E).", 5f);
            StageKit.Hint(ctx, P(ventX, 0, ventZ - 1.4f), P(3, 2, 2.4f), "A sleeping wind vent. Maybe someone on the summit can wake it?", 5f);
            StageKit.Hint(ctx, P(sumX + 2.6f, Up, summitZ + 0.6f), P(3, 2, 2.4f), "Wake the wind! Tide, turn Feather (,) and ride the updraft up.", 6f);

            // ================================================================ 3b. mushroom seesaw across the gap to the court
            // (replaces the second rope bridge) Land hard on the high end to fling whoever stands on the
            // low end over the gap; the slam must be 4x the flyer's weight. Giant Ember (2) flings Feather
            // Tide (0.1); then Heavy Tide (3) on the court's bell mushroom yanks the vine and flings Tiny Ember (0.5).
            float rimS_N = RimZ(summit, sumX, +1);
            float cNearSee = RimZ(court, sumX, -1);
            const float bellX = sumX + 3.0f;   // right of the landing pad (the windmill stands on the left)
            var seesawAt = P(sumX, Up, rimS_N - 2.45f);
            var landingAt = P(sumX, Up, cNearSee + 2.3f);
            var bellAt = P(bellX, Up, RimZ(court, bellX, -1) + 2.2f);
            var seesaw = MushroomSeesawKit.Build(ctx, seesawAt, landingAt, bellAt);
            BiomeKit.Log($"Forest V2: seesaw at z {seesawAt.z:0.00} (summit rim {rimS_N:0.00}), gap to court {cNearSee - rimS_N:0.00} m, landing z {landingAt.z:0.00}, bell ({bellAt.x:0.0}, {bellAt.z:0.0})");
            StageKit.Hint(ctx, seesawAt + P(1.4f, 0, -1.0f), P(3f, 2, 3.4f), "A mushroom seesaw aimed at the court! Land hard on the high end to fling whoever waits on the low end.", 7f);
            StageKit.Hint(ctx, landingAt, P(3f, 2, 3f), "Made it! The bell mushroom is tied to the seesaw by a vine: step on it to give the seesaw a yank.", 7f);

            // ================================================================ 4. waygate court: two keys at the Team Arch
            float archZ = courtFar - 0.75f;
            var arch = BiomeKit.Model(ctx, F + "TeamArch", ctx.puzzle, P(arrowX, Up, archZ), 180f, 1f, "TeamArch");
            var archCols = new GameObject("Colliders (capped)");
            archCols.transform.SetParent(arch.transform, false);
            foreach (var sx in new[] { -1.91f, 1.91f })
                BiomeKit.Box(archCols, new Vector3(sx, BiomeKit.CapTop * 0.5f, 0), new Vector3(1.02f, BiomeKit.CapTop, 0.96f));
            BiomeKit.Box(archCols, new Vector3(0, (3.1f + BiomeKit.CapTop) * 0.5f, 0), new Vector3(2.8f, BiomeKit.CapTop - 3.1f, 0.96f));
            var seal = BiomeKit.Part(arch, "TeamArch_Seal");
            if (seal) { var spin = BiomeKit.Wrap(seal, "SealSpin", seal.GetComponent<Renderer>().bounds.center).gameObject.AddComponent<SpinAxis>(); spin.axis = Vector3.forward; spin.degreesPerSecond = 25f; }

            // the leaf barrier fills the arch opening (2.8 m) and slides down once both keys are pressed
            var barrierRoot = new GameObject("Barrier");
            barrierRoot.transform.SetParent(ctx.puzzle, false);
            barrierRoot.transform.localPosition = P(arrowX, Up, archZ);
            barrierRoot.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            var slide = new GameObject("FieldSlide").transform;
            slide.SetParent(barrierRoot.transform, false);
            var field = BiomeKit.Model(ctx, S + "Barrier_Field", slide, Vector3.zero, 0f, 1f, "Field", false);
            field.transform.localScale = new Vector3(2.8f / 3.0f, 3.05f / 2.8f, 1f);
            BiomeKit.Box(field, new Vector3(0, 1.4f, 0.02f), new Vector3(3.0f, 2.8f, 0.3f));

            // the arch's own seats are the two keys: blue seat (Tide, Heavy = 3) and amber seat (Ember, Giant = 2)
            StageKit.ClearStatic(arch);
            var tideKey = Seat(ctx, arch, "Seat_Tide", 3f, new Color(0.55f, 0.85f, 1f),
                "The blue seat wants three iron weights' worth: Tide, go Heavy (.)");
            var emberKey = Seat(ctx, arch, "Seat_Ember", 2f, new Color(1f, 0.72f, 0.38f),
                "The amber seat needs two weights: Ember, a Giant (E) is heavy enough.");
            BiomeKit.Link(barrierRoot, new PuzzleSensor[] { tideKey, emberKey }, true, null, null, T(slide), new Vector3(0, -3.2f, 0),
                "Both keys turned together! The leaf barrier drops.", "Cross the bridge and step into the green waygate together.");
            BiomeKit.Model(ctx, S + "WeightTablet", ctx.props, P(arrowX - 3.6f, Up, archZ - 1.2f), 90f, 1f, "WeightTablet (Tide seat)");
            StageKit.KeepClear(ctx, P(arrowX, Up, archZ - 0.6f), 3.4f, 2.0f);
            StageKit.Hint(ctx, P(arrowX, Up, archZ - 2.6f), P(9, 2, 2.0f), "Two keys, one arch: the blue seat (Heavy Tide) AND the amber seat (Giant Ember) at the same time.", 7f);

            var ext = BiomeKit.Model(ctx, F + "ExtendBridge", ctx.bridges, P(arrowX, Up, extStart), 0f, 1f, "ExtendBridge");
            BiomeKit.MeshColliders(ext, "Deck");
            var extRails = new GameObject("Rails (invisible)");
            extRails.transform.SetParent(ext.transform, false);
            foreach (var sx in new[] { -0.95f, 0.95f })
                BiomeKit.Box(extRails, new Vector3(sx, 0.7f, 3f), new Vector3(0.16f, 1.4f, 5.4f));
            StageKit.KeepClear(ctx, P(arrowX, Up, extStart + 3f), 1.3f, 3.4f);

            var portal = BiomeKit.Portal(ctx, F + "Portal_Green", P(arrowX, Up, isletZ + 1.2f), 180f, null);

            // ================================================================ rails (after puzzles so openings are known)
            BiomeKit.Guard(ctx, meadow, new BiomeKit.Opening(P(ropeX, 0, rimM_rope), 1.3f), vineGapMeadow);
            BiomeKit.Guard(ctx, grove, new BiomeKit.Opening(P(ropeX, 0, RimZ(grove, ropeX, -1)), 1.6f), vineGapGrove,
                new BiomeKit.Opening(P(sumX, 0, groveFar), 4.4f));
            // the switch shows the bridge (course HitAndShowHide); VineBridgeGrow then grows it in with a
            // seed trail from the hollow, and opens the gap only once the bridge is fully grown
            var vineBlockers = new System.Collections.Generic.List<GameObject>();
            foreach (var gap in new[] { vineGapMeadow, vineGapGrove })
                if (gap.blocker) vineBlockers.Add(gap.blocker);
            VineGrowKit.Build(ctx, vine, vineSwitch, hollow + P(0, 0, -2.7f), P(vineX, 0, RimZ(grove, vineX, -1) + 1.1f), vineBlockers.ToArray());
            var vineSwitchGlow = vineSwitch.GetComponentInChildren<Light>();
            if (vineSwitchGlow) { vineSwitchGlow.color = new Color(0.55f, 1f, 0.5f); vineSwitchGlow.intensity = 1.6f; }
            // no openings between the summit and the court any more: the only way across is the seesaw
            BiomeKit.Guard(ctx, summit, new BiomeKit.Opening(P(stepX, Up, RimZ(summit, stepX, -1)), 1.7f),
                new BiomeKit.Opening(P(ventX, Up, RimZ(summit, ventX, -1)), 1.9f));
            BiomeKit.Guard(ctx, court, new BiomeKit.Opening(P(arrowX, Up, courtFar), 2.0f));
            BiomeKit.Guard(ctx, islet, new BiomeKit.Opening(P(arrowX, Up, RimZ(islet, arrowX, -1)), 1.4f));

            CoopKit.Checkpoint(ctx, P(ropeX, 0, RimZ(grove, ropeX, -1) + 1.6f), P(3, 2, 1.6f));
            CoopKit.Checkpoint(ctx, P(vineX, 0, RimZ(grove, vineX, -1) + 1.6f), P(3, 2, 1.6f));
            CoopKit.Checkpoint(ctx, P(sumX, Up, summitZ - 0.6f), P(9, 2, 2.4f));
            CoopKit.Checkpoint(ctx, landingAt, P(3.4f, 2, 3.4f));

            // ================================================================ winding flagstone trails (Path_Step_A/B/C)
            float gRope = RimZ(grove, ropeX, -1), gVine = RimZ(grove, vineX, -1);
            float cNear = RimZ(court, sumX, -1);
            // meadow: spawn -> blue plate, spawn -> garden gate, and a branch to the vine-bridge head
            PathCurve(ctx, P(-3.4f, 0, -2.4f), P(-4.6f, 0, -0.9f), P(-4.3f, 0, 0.9f));
            PathCurve(ctx, P(-2.6f, 0, -3.1f), P(-0.4f, 0, -2.6f), P(1.8f, 0, -0.6f), P(3.6f, 0, 2.6f), P(5.4f, 0, 4.6f), P(ropeX, 0, gateZ - 1.0f));
            PathCurve(ctx, P(0.9f, 0, -1.5f), P(-0.4f, 0, 1.6f), P(-2.2f, 0, 3.6f), P(vineX, 0, rimM_vine - 0.6f));
            // grove: rope landing -> hollow, vine landing -> step, and a cross link between the two
            PathCurve(ctx, P(ropeX, 0, gRope + 0.6f), P(ropeX - 0.9f, 0, gRope + 2.4f), P(hollow.x - 1.4f, 0, hollow.z - 3.6f), P(hollow.x - 0.2f, 0, hollow.z - 2.8f));
            PathCurve(ctx, P(vineX, 0, gVine + 0.6f), P(vineX - 1.6f, 0, gVine + 3.2f), P(stepX - 1.2f, 0, stepZ - 4.0f), P(stepX, 0, stepZ - 1.7f));
            PathCurve(ctx, P(ropeX - 1.2f, 0, gRope + 3.4f), P(1.6f, 0, (gRope + gVine) * 0.5f + 5.4f), P(vineX - 1.2f, 0, gVine + 4.6f));
            // summit: step top -> the seesaw's side lane
            PathCurve(ctx, P(stepX, Up, RimZ(summit, stepX, -1) + 1.0f), P(sumX + 1.8f, Up, summitZ + 0.4f), seesawAt + P(1.45f, 0, -1.4f));
            // court: landing pad -> Team Arch, islet: bridge -> waygate
            PathCurve(ctx, landingAt + P(0.4f, 0, 1.6f), P(sumX + 0.9f, Up, cNear + 5.4f), P(arrowX - 2.4f, Up, archZ - 4.6f), P(arrowX, Up, archZ - 1.5f));
            PathCurve(ctx, P(arrowX, Up, RimZ(islet, arrowX, -1) + 0.5f), P(arrowX - 0.7f, Up, isletZ - 1.6f), P(arrowX, Up, isletZ - 0.1f));

            // ================================================================ solution waypoints (editor-only, used by ForestV2Playtest)
            WP(ctx, "WP_Spawn", P(spawn.x, 0, spawn.z));
            WP(ctx, "WP_TidePlate", P(-4.6f, 0, 2.4f));
            WP(ctx, "WP_MeadowMid", P(1.6f, 0, 1.0f));
            WP(ctx, "WP_GateFront", P(ropeX, 0, gateZ - 2.0f));
            WP(ctx, "WP_GateBack", P(ropeX, 0, gateZ + 1.4f));
            WP(ctx, "WP_GroveRope", P(ropeX, 0, gRope + 2.2f));
            WP(ctx, "WP_HollowFront", hollow + P(0, 0, -3.2f));
            WP(ctx, "WP_HollowHole", hollow + P(0, 0, -1.8f));
            WP(ctx, "WP_HollowIn", hollow);
            WP(ctx, "WP_VineMeadow", P(vineX, 0, rimM_vine - 1.8f));
            WP(ctx, "WP_VineGrove", P(vineX, 0, gVine + 2.2f));
            WP(ctx, "WP_StepFront", P(stepX, 0, stepZ - 2.4f));
            WP(ctx, "WP_StepTop", P(stepX, Up, stepZ));
            WP(ctx, "WP_SummitStep", P(stepX, Up, RimZ(summit, stepX, -1) + 1.6f));
            WP(ctx, "WP_WindSwitch", P(sumX + 2.6f, Up, summitZ + 0.6f));
            WP(ctx, "WP_VentFront", P(ventX, 0, ventZ - 2.4f));
            WP(ctx, "WP_Vent", P(ventX, 0, ventZ));
            WP(ctx, "WP_SummitVent", P(ventX, Up, RimZ(summit, ventX, -1) + 1.6f));
            WP(ctx, "WP_SeesawLane", seesawAt + P(1.45f, 0, -0.6f));
            WP(ctx, "WP_SeesawLaneFront", seesawAt + P(1.45f, 0, 1.25f));   // past the axle post, beside the low end
            WP(ctx, "WP_SeesawLaunch", seesawAt + P(0, 0, 1.15f));
            WP(ctx, "WP_SeesawSlam", seesawAt + P(0, 0, -1.1f));
            WP(ctx, "WP_SeesawRun", seesawAt + P(0, 0, -3.4f));
            WP(ctx, "WP_CourtLanding", landingAt);
            WP(ctx, "WP_Bell", bellAt);
            WP(ctx, "WP_BellFront", bellAt + P(-2.0f, 0, 0.3f));   // from the landing pad side
            WP(ctx, "WP_CourtMid", P(arrowX - 0.2f, Up, archZ - 4.6f));
            WP(ctx, "WP_TideSeat", tideKey.transform.localPosition);
            WP(ctx, "WP_EmberSeat", emberKey.transform.localPosition);
            WP(ctx, "WP_ArchFront", P(arrowX, Up, archZ - 1.8f));
            WP(ctx, "WP_ArchBack", P(arrowX, Up, archZ + 1.6f));
            WP(ctx, "WP_IsletLanding", P(arrowX, Up, RimZ(islet, arrowX, -1) + 1.2f));
            WP(ctx, "WP_Portal", P(arrowX, Up, isletZ + 1.2f));

            // ================================================================ dressing (edges only; landmarks at the back)
            var D = BiomeKit.Col.Box; var Tr = BiomeKit.Col.Trunk; var N = BiomeKit.Col.None; var Sm = BiomeKit.Col.Small;
            // meadow
            BiomeKit.Decor(ctx, F + "Signpost", P(-1.6f, 0, -4.4f), 25f, 1f, Sm);
            Waystone(ctx, P(-7.4f, 0, -1.6f), 70f);
            BiomeKit.Decor(ctx, F + "Plaque_Stone", P(-6.6f, 0, 2.6f), 90f, 0.9f, Sm);
            BiomeKit.Decor(ctx, F + "Tree_Broadleaf", P(-8.2f, 0, 3.4f), 20f, 1f, Tr);
            BiomeKit.Decor(ctx, F + "Tree_Pine", P(-7.4f, 0, 5.6f), 75f, 0.95f, Tr);
            BiomeKit.Decor(ctx, F + "Tree_Round", P(7.8f, 0, 3.0f), 200f, 0.9f, Tr);
            BiomeKit.Decor(ctx, F + "Barrel", P(5.6f, 0, -4.8f), 10f);
            BiomeKit.Decor(ctx, F + "Crate_Decor", P(6.6f, 0, -4.2f), 22f);
            BiomeKit.Decor(ctx, F + "Fence", P(2.8f, 0, -5.8f), 0f, 1f, N);
            BiomeKit.Decor(ctx, F + "Fence_Broken", P(5.0f, 0, -5.9f), 0f, 1f, N);
            BiomeKit.Decor(ctx, F + "Bush_A", P(7.6f, 0, -1.4f), 0f, 1f, Sm);
            BiomeKit.Decor(ctx, F + "Rock_Menhir", P(-8.4f, 0, -0.6f), 200f, 0.9f);
            StageKit.KeepClear(ctx, P((ropeX + vineX) * 0.5f, 0, (rimM_rope + rimM_vine) * 0.5f - 2.0f), Mathf.Abs(ropeX - vineX) * 0.5f + 1f, 1.4f);   // walk between the two bridge heads
            // grove
            BiomeKit.Decor(ctx, F + "Tree_Broadleaf_Variation", P(-10.4f, 0, groveZ - 1.0f), 30f, 0.95f, Tr);
            BiomeKit.Decor(ctx, F + "Tree_Tall", P(-11.0f, 0, groveZ + 3.4f), 60f, 0.95f, Tr);
            BiomeKit.Decor(ctx, F + "Tree_Pine_Variation", P(10.6f, 0, groveZ + 4.6f), 60f, 1f, Tr);
            BiomeKit.Decor(ctx, F + "Rock_Boulder", P(10.4f, 0, groveZ - 3.4f), 80f, 0.9f);
            BiomeKit.Decor(ctx, F + "CrystalCluster_Green", P(-9.6f, 0, groveZ - 5.0f), 10f, 0.75f);
            BiomeKit.Decor(ctx, F + "Plaque_Stone", P(hollow.x + 2.6f, 0, hollow.z - 3.4f), 200f, 0.9f, Sm);
            BiomeKit.Decor(ctx, F + "Bush_A", P(hollow.x + 3.8f, 0, hollow.z + 0.4f), 40f, 1f, Sm);
            Waystone(ctx, P(ropeX + 2.2f, 0, gRope + 1.4f), 200f);
            // summit
            var wheel = BiomeKit.Decor(ctx, F + "Windwheel_Wildrose", P(sumX - 3.0f, Up, summitZ + 1.6f), 135f, 0.9f, Sm);
            var head = BiomeKit.Part(wheel, "Head");
            if (head) { StageKit.ClearStatic(wheel); var s1 = head.gameObject.AddComponent<SpinAxis>(); s1.axis = Vector3.up; s1.swingDegrees = 25f; s1.swingSpeed = 0.5f; }
            BiomeKit.Decor(ctx, F + "Tree_Round", P(sumX + 4.2f, Up, summitZ + 1.8f), 120f, 0.8f, Tr);
            // court
            var mill = BiomeKit.Model(ctx, F + "Windmill_Tower", ctx.environment, P(courtX - 6.6f, Up, RimZ(court, courtX - 6.6f, +1) - 2.6f), 135f, 1f, "Windmill_Tower");
            BiomeKit.Box(mill, new Vector3(0, 3.25f, 0), new Vector3(3f, 6.5f, 3f));
            var sails = BiomeKit.Part(mill, "Sails");
            if (sails)
            {
                StageKit.ClearStatic(mill);
                var s2 = sails.gameObject.AddComponent<SpinAxis>(); s2.axis = Vector3.forward; s2.degreesPerSecond = 18f;
                ClearSweep(sails, BiomeKit.Part(mill, "Tower"));
            }
            var bell = BiomeKit.Decor(ctx, F + "Windwheel_Bluebell", P(courtX + 8.0f, Up, RimZ(court, courtX + 8.0f, +1) - 1.6f), 135f, 0.9f, Sm);
            var head2 = BiomeKit.Part(bell, "Head");
            if (head2) { StageKit.ClearStatic(bell); var s3 = head2.gameObject.AddComponent<SpinAxis>(); s3.axis = Vector3.up; s3.swingDegrees = 30f; s3.swingSpeed = 0.42f; }
            Waystone(ctx, P(sumX - 2.0f, Up, cNear + 1.6f), 160f);
            BiomeKit.Decor(ctx, F + "Plaque_Stone", P(arrowX - 5.4f, Up, archZ - 2.6f), 120f, 0.9f, Sm);
            BiomeKit.Decor(ctx, F + "Tree_Broadleaf", P(courtX + 7.4f, Up, archZ - 7.4f), 200f, 0.85f, Tr);
            BiomeKit.Decor(ctx, F + "Bush_A", P(courtX - 8.2f, Up, cNear + 3.4f), 0f, 1f, Sm);
            // portal islet
            BiomeKit.Decor(ctx, S + "TreasureChest", P(arrowX + 3.4f, Up, isletZ + 0.8f), 200f);
            BiomeKit.Decor(ctx, F + "Rock_Menhir", P(arrowX - 3.6f, Up, isletZ + 0.6f), 160f, 0.85f);
            var gem = BiomeKit.Decor(ctx, S + "RuneCrystal_Gem", P(arrowX - 3.6f, Up + 1.8f, isletZ + 0.6f), 0f, 1f, N);
            StageKit.ClearStatic(gem);
            gem.AddComponent<SpinAxis>().degreesPerSecond = 40f;
            BiomeKit.Decor(ctx, F + "Tree_Pine", P(arrowX - 3.8f, Up, isletZ + 2.6f), 0f, 0.8f, Tr);

            float far = isletZ;
            BiomeKit.Islet(ctx, F + "ForestIslet_01", P(-20f, -3f, 8f), 30f, 1.3f);
            BiomeKit.Islet(ctx, F + "ForestIslet_02", P(19f, -2f, 14f), 120f, 1.2f);
            BiomeKit.Islet(ctx, F + "ForestIslet_03", P(16f, -4f, far - 10f), 300f, 1.3f);
            BiomeKit.Islet(ctx, F + "ForestIslet_04", P(-19f, -5f, far - 16f), 200f, 1.4f);

            BiomeKit.Scatter(ctx, new[] { F + "GrassTuft", F + "Flowers", F + "MeadowFlowers", F + "MeadowClover" }, 16);
            BiomeKit.Scatter(ctx, new[] { F + "Woodland_Mushrooms", F + "Bush_A" }, 4, 0.8f, 1.05f, 2f);

            BiomeKit.EdgeClusters(ctx, new[] { F + "Isle_EdgeCluster_A", F + "Isle_EdgeCluster_B", F + "Isle_EdgeCluster_C" });
            V2Dressing.Forest(ctx);

            var hud = UIBuilder.BuildStageHud(lib, 1, GameFlow.StageTitles[0], "Help each other reach the waygate beyond the Team Arch. Both of you must step in!", false);
            portal.GetComponent<ExitPortal>().completePanel = hud.completePanel;
            StageKit.Finish(ctx, false);
            BiomeKit.ReportUnused();
            BiomeKit.WriteLog(1);
        }

        /// <summary>Batch: rebuilds the three stage scenes (not the main menu).</summary>
        public static void BuildStagesBatch()
        {
            PuzzleGameMenu.ConfigureProject();
            var lib = LibraryBuilder.Build();
            Build(lib);
            RuinsV2Stage.Build(lib);
            SanctuaryV2Stage.Build(lib);
            PuzzleGameMenu.ConfigureBuildSettings();
            UnityEditor.AssetDatabase.SaveAssets();
        }

        /// <summary>Batch: Unity.exe -batchmode -projectPath ... -executeMethod SkyIsle.EditorTools.ForestV2Stage.BuildBatch -quit</summary>
        public static void BuildBatch()
        {
            PuzzleGameMenu.ConfigureProject();
            var lib = LibraryBuilder.Build();
            Build(lib);
            PuzzleGameMenu.ConfigureBuildSettings();
            UnityEditor.AssetDatabase.SaveAssets();
        }
    }
}
