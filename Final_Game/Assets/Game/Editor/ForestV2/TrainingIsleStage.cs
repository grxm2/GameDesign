using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// TRAINING ISLE: the playable "How to Play". One pastel crystal-garden island (the Sanctuary set in
    /// daylight under a lilac sky) split by a garden wall, with a raised terrace at the back:
    ///   front yard   1. walk into your ring   2. try both powers   3. Sink holds the Heavy plate
    ///                4. Soar walks through the open gate into the back garden
    ///   back garden  5. Soar goes Tiny through the crawl hole and steps on the switch: the crystal barrier
    ///                   in the wall drops   6. Sink walks through
    ///                7. Soar goes Giant, climbs the ledge to the terrace and wakes the wind switch
    ///                8. Sink goes Feather and rides the updraft up
    ///   terrace      9. both step into the waygate together.
    /// A <see cref="TutorialDirector"/> runs the lessons (card, light beams, celebrations).
    /// Level space: x = screen down-right, z = screen up-right, y = up.
    /// </summary>
    public static class TrainingIsleStage
    {
        const string S = "Shared/", C = "Sanctuary/", F = "Forest/";
        const float Up = 2.4f;
        // generated meshes and logs go to their own "Stage4" slot so the real stages' assets are never touched
        const int AssetSlot = 4;
        static readonly Vector3 Down = new Vector3(0f, -3.3f, 0f);
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static GameObject[] G(params GameObject[] g) => g;
        static Transform[] T(params Transform[] t) => t;
        static float RimZ(BiomeKit.IslandHandle h, float x, int sign) => ForestV2Stage.RimZ(h, x, sign);

        /// <summary>Level x of an island's rim along a line of constant z (sign +1 = right, -1 = left).</summary>
        static float RimX(BiomeKit.IslandHandle h, float z, int sign)
        {
            // scan from far outside inwards: the first point that is on the island is its rim (an island's centre handle may sit off-centre)
            for (float d = 40f; d > 0f; d -= 0.04f)
            {
                var p = new Vector3(h.center.x + sign * d, h.center.y, z);
                if (h.Inside(p, 0f)) return p.x;
            }
            return h.center.x;
        }

        static Transform Zone(Transform group, string name, Vector3 center, Vector3 size)
        {
            var z = StageKit.Empty(group, name, center);
            z.transform.localScale = size;
            return z.transform;
        }

        static Transform Mark(Transform group, string name, Vector3 at) => StageKit.Empty(group, name, at).transform;

        /// <summary>A straight run of 2 m garden-wall pieces from x0 to x1 along z; the end pieces' colliders reach past the ends.</summary>
        static void WallRun(StageContext ctx, float x0, float x1, float z, bool extendStart = false, bool extendEnd = false)
        {
            float len = x1 - x0;
            if (len < 0.4f) return;
            int n = Mathf.Max(1, Mathf.CeilToInt(len / 2f));
            float step = n > 1 ? (len - 2f) / (n - 1) : 0f;
            for (int i = 0; i < n; i++)
            {
                float cx = n > 1 ? x0 + 1f + step * i : (x0 + x1) * 0.5f;
                bool end = (i == 0 && extendStart) || (i == n - 1 && extendEnd);
                BiomeKit.Wall(ctx, C + "Wall", P(cx, 0, z), i % 2 == 0 ? 0f : 180f, n > 1 ? 2f : Mathf.Max(len, 0.6f), 0, 0, 0.9f, end ? 0.7f : 0.04f);
            }
        }

        static string K(string key) => $"<color=#9661BF><b>[ {key} ]</b></color>";
        const string SoarName = "<color=#D9663A>Soar</color>", SinkName = "<color=#B8901E>Sink</color>";

        [MenuItem("Tools/Puzzle Game/Generate Training Isle (How to Play)", priority = 40)]
        public static void Generate()
        {
            if (!Application.isBatchMode && !UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            PuzzleGameMenu.ConfigureProject();
            var lib = LibraryBuilder.Build();
            Build(lib);
            PuzzleGameMenu.ConfigureBuildSettings();
            AssetDatabase.SaveAssets();
            if (!Application.isBatchMode) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.TutorialScene));
        }

        public static void Build(Lib lib)
        {
            BiomeKit.Reset();
            var theme = new StageTheme { sceneName = GameFlow.TutorialScene, sky = new Color(0.78f, 0.7f, 0.9f), orthoSize = 10f };
            var ctx = StageKit.Begin(lib, theme, AssetSlot);

            // ================================================================ the island and its raised terrace
            var isle = BiomeKit.Island(ctx, C + "Isle_Hub_L", P(0, 0, 0));
            float near = RimZ(isle, 0f, -1), far = RimZ(isle, 0f, +1);
            float wallZ = near + (far - near) * 0.47f;

            const float terX = -3.2f;
            var terrace = BiomeKit.Island(ctx, C + "Isle_Terrace_S_A", P(terX, Up, 0));
            float terBack = -RimZ(terrace, terX, -1);
            float isleFarAtTer = RimZ(isle, terX, +1);
            float terZ = isleFarAtTer - 0.9f + terBack;
            ForestV2Stage.MoveIsland(terrace, P(terX, Up, terZ));
            float terNear = RimZ(terrace, terX, -1), terFar = RimZ(terrace, terX, +1);
            BiomeKit.Log($"Training Isle: island z {near:0.0}..{far:0.0}, wall z {wallZ:0.0}, terrace z {terZ:0.0} ({terNear:0.0}..{terFar:0.0})");

            // ================================================================ players, camera, arrival
            var spawn = P(0f, 0.55f, near + 2.4f);
            StageKit.SpawnPlayer(ctx, spawn);
            StageKit.CreateCamera(ctx);
            StageKit.CreateKillZone(ctx);
            BiomeKit.PortalParts(ctx, C + "Portal_Purple_Frame", C + "Portal_Purple_Surface", P(-4.6f, 0, near + 1.6f), 20f);

            var tut = StageKit.Group(ctx.puzzle, "Tutorial");

            // ================================================================ 1. the two rings
            var soarRingAt = P(2.8f, 0, near + 4.6f);
            var sinkRingAt = P(-2.8f, 0, near + 4.6f);
            RoleCueKit.At(ctx, "Ring_Soar", soarRingAt, RoleCue.Role.Ember, 1.0f);
            RoleCueKit.At(ctx, "Ring_Sink", sinkRingAt, RoleCue.Role.Tide, 1.0f);
            var soarRing = Zone(tut, "Zone_SoarRing", soarRingAt + P(0, 0.9f, 0), P(2.4f, 3f, 2.4f));
            var sinkRing = Zone(tut, "Zone_SinkRing", sinkRingAt + P(0, 0.9f, 0), P(2.4f, 3f, 2.4f));

            // ================================================================ the garden wall: a gate (Heavy plate) and a crystal barrier (Tiny switch)
            float rimL = RimX(isle, wallZ, -1), rimR = RimX(isle, wallZ, +1);
            float gateX = Mathf.Min(3.4f, rimR - 3.2f), barX = Mathf.Max(-3.4f, rimL + 3.4f);
            var gate = BiomeKit.Gate(ctx, S + "Gate", P(gateX, 0, wallZ), 0f);
            var platePos = P(Mathf.Min(gateX + 2.6f, rimR - 2.0f), 0, wallZ - 3.4f);
            var plate = BiomeKit.Plate(ctx, C + "PressurePlate", S + "WeightTablet", platePos, 0f, 3f,
                "Too light! Sink, press . to turn Heavy.", RoleCue.TideColor);
            BiomeKit.Link(gate.root, new PuzzleSensor[] { plate }, false, null, null, T(gate.door), Down);
            var barrier = BiomeKit.BarrierParts(ctx, S + "Barrier_Pylon", S + "Barrier_Field", P(barX, 0, wallZ), 0f);
            WallRun(ctx, rimL - 0.2f, barX - 2.1f, wallZ, true, false);
            WallRun(ctx, barX + 2.1f, gateX - 1.75f, wallZ);
            WallRun(ctx, gateX + 1.75f, rimR + 0.2f, wallZ, false, true);

            // ================================================================ 5. the crawl pen (Tiny only) with the barrier switch
            // deep in the back garden and clear of the gate, so there is a wide lawn between the wall and the pen
            // (kept in the front half of the back lawn so the Giant ledge's approach, further back, stays wide open)
            float penZ = wallZ + 3.6f;
            var pen = P(Mathf.Min(4.2f, RimX(isle, penZ + 1.8f, +1) - 3.4f), 0, penZ);
            foreach (var x in new[] { -1.55f, 1.55f })
                BiomeKit.Wall(ctx, C + "Wall", pen + P(x, 0, -1.8f), 0f, 2f, 0, 0, 0.9f, 0.05f);
            foreach (var x in new[] { -2.1f, 0f, 2.1f })
                BiomeKit.Wall(ctx, C + "Wall", pen + P(x, 0, 1.8f), 0f, 2f, 0, 0, 0.9f, 0.05f);
            foreach (var sx in new[] { -2.7f, 2.7f })
                foreach (var z in new[] { -0.9f, 1.1f })
                    BiomeKit.Wall(ctx, C + "Wall", pen + P(sx, 0, z), 90f, 2f, 0, 0, 0.9f, 0.05f);
            BiomeKit.HoleFrame(ctx, C + "HoleFrame", pen + P(0, 0, -1.8f), 0f);
            var lintel = new GameObject("Crawl lintel (Tiny hole 1.0 x 1.1)");
            lintel.transform.SetParent(ctx.ruins, false);
            lintel.transform.localPosition = pen + P(0, 0, -1.8f);
            BiomeKit.Box(lintel, new Vector3(0, (1.1f + BiomeKit.CapTop) * 0.5f, 0), new Vector3(1.1f, BiomeKit.CapTop - 1.1f, 0.9f));
            BiomeKit.Log($"Training Isle layout: gate x {gateX:0.0}, barrier x {barX:0.0}, wall rims {rimL:0.0}..{rimR:0.0}, pen x {pen.x:0.0} z {pen.z:0.0}, ledge x {terX + 1.8f:0.0}");
            StageKit.KeepClear(ctx, pen, 3.4f, 2.6f);
            BiomeKit.Switch(ctx, C + "SwitchButton", pen, 0f, null, G(barrier.root), "Switch_Barrier", ButtonFaceKit.Who.Soar);

            // ================================================================ 7-8. the Giant ledge, wind switch and Feather updraft
            const float ledgeX = terX + 1.8f, ventX = terX - 2.3f;
            // the stacked-rock ledge with the Giant rune (exact 3.0 x 2.4 x 1.6 collider: only a Giant climbs it)
            float ledgeZ = RimZ(terrace, ledgeX, -1) + 0.25f - 0.8f;
            var ledge = BiomeKit.Model(ctx, F + "SummitStep_Rock", ctx.ruins, P(ledgeX, 0, ledgeZ), 0f, 1f, "SummitStep_Rock");
            BiomeKit.Box(ledge, new Vector3(0, 1.2f, 0), new Vector3(3.0f, 2.4f, 1.6f));
            SummitStepKit.Build(ctx, ledge);
            StageKit.KeepClear(ctx, P(ledgeX, 0, ledgeZ - 2.4f), 5.0f, 3.4f);   // nothing may stand where the Giant takes his run-up
            float ventZ = RimZ(terrace, ventX, -1) - 1.25f;
            var updraft = BiomeKit.Updraft(ctx, C + "Updraft", P(ventX, 0, ventZ), 7.0f);
            updraft.SetActive(false);
            var windAt = P(terX + 2.4f, Up, terZ + 0.2f);
            var windSwitch = BiomeKit.Switch(ctx, C + "SwitchButton", windAt, 0f, G(updraft), null, "Switch_Wind", ButtonFaceKit.Who.Soar);
            WindWakeKit.Build(ctx, updraft, windSwitch, P(ventX, Up, RimZ(terrace, ventX, -1) + 0.3f));

            // ================================================================ 9. the waygate on the terrace
            var portalAt = P(terX - 0.6f, Up, Mathf.Max(terZ + 1.4f, terFar - 2.1f));
            var portal = BiomeKit.Portal(ctx, C + "Portal_Purple", portalAt, 180f, null);

            // ================================================================ rails and checkpoints
            BiomeKit.Guard(ctx, isle, new BiomeKit.Opening(P(terX, 0, isleFarAtTer), 4.6f));
            BiomeKit.Guard(ctx, terrace, new BiomeKit.Opening(P(ledgeX, Up, RimZ(terrace, ledgeX, -1)), 1.7f),
                new BiomeKit.Opening(P(ventX, Up, RimZ(terrace, ventX, -1)), 1.9f));
            CoopKit.Checkpoint(ctx, P(gateX, 0, wallZ + 1.8f), P(3, 2, 1.6f));
            CoopKit.Checkpoint(ctx, P(barX, 0, wallZ + 1.8f), P(3, 2, 1.6f));
            CoopKit.Checkpoint(ctx, P(terX, Up, terZ - 0.4f), P(8, 2, 2.4f));

            // ================================================================ trails (crystal garden stepping stones)
            ForestV2Stage.Trail(ctx, C, P(0, 0, near + 1.4f), P(0, 0, near + 3.2f), P(1.6f, 0, near + 4.6f), platePos + P(-1.0f, 0, -1.2f));
            ForestV2Stage.Trail(ctx, C, P(0.6f, 0, near + 3.8f), P(gateX - 1.2f, 0, wallZ - 2.6f), P(gateX, 0, wallZ - 1.4f));
            ForestV2Stage.Trail(ctx, C, P(-0.6f, 0, near + 3.8f), P(barX + 1.0f, 0, wallZ - 2.6f), P(barX, 0, wallZ - 1.4f));
            ForestV2Stage.Trail(ctx, C, P(gateX, 0, wallZ + 1.2f), P(pen.x - 1.0f, 0, pen.z - 3.2f), P(pen.x, 0, pen.z - 2.6f));
            ForestV2Stage.Trail(ctx, C, P(barX, 0, wallZ + 1.2f), P(ledgeX - 0.6f, 0, ledgeZ - 2.6f), P(ledgeX, 0, ledgeZ - 1.6f));
            ForestV2Stage.Trail(ctx, C, P(ledgeX, Up, RimZ(terrace, ledgeX, -1) + 0.9f), P(terX + 0.8f, Up, terZ + 0.6f), portalAt + P(0.3f, 0, -1.5f));

            // ================================================================ zones and beacon marks for the director
            float backNear = wallZ + 0.9f;
            var garden = Zone(tut, "Zone_BackGarden", P(0, 1.0f, (backNear + far) * 0.5f), P(30f, 3.4f, Mathf.Max(2f, far - backNear)));
            var terraceZone = Zone(tut, "Zone_Terrace", P(terX, Up + 1.0f, (terNear + 0.9f + terFar) * 0.5f), P(16f, 3.4f, Mathf.Max(2f, terFar - terNear - 0.9f)));
            var mSoarRing = Mark(tut, "Mark_SoarRing", soarRingAt);
            var mSinkRing = Mark(tut, "Mark_SinkRing", sinkRingAt);
            var mPlate = Mark(tut, "Mark_Plate", platePos);
            var mGate = Mark(tut, "Mark_Gate", P(gateX, 0, wallZ + 1.8f));
            var mHole = Mark(tut, "Mark_Hole", pen + P(0, 0, -2.4f));
            var mPen = Mark(tut, "Mark_Pen", pen);
            var mBarrier = Mark(tut, "Mark_Barrier", P(barX, 0, wallZ + 1.8f));
            var mLedge = Mark(tut, "Mark_Ledge", P(ledgeX, 0, ledgeZ - 1.6f));
            var mWind = Mark(tut, "Mark_WindSwitch", windAt);
            var mVent = Mark(tut, "Mark_Vent", P(ventX, 0, ventZ));
            var mPortal = Mark(tut, "Mark_Portal", portalAt + P(0, 0, -0.9f));

            StageKit.Waypoint(ctx, "WP_Spawn", P(spawn.x, 0, spawn.z));
            StageKit.Waypoint(ctx, "WP_Plate", platePos);
            StageKit.Waypoint(ctx, "WP_GateFront", P(gateX, 0, wallZ - 2.0f));
            StageKit.Waypoint(ctx, "WP_GateBack", P(gateX, 0, wallZ + 1.8f));
            StageKit.Waypoint(ctx, "WP_PenFront", pen + P(0, 0, -3.2f));
            StageKit.Waypoint(ctx, "WP_PenIn", pen);
            StageKit.Waypoint(ctx, "WP_BarrierFront", P(barX, 0, wallZ - 2.0f));
            StageKit.Waypoint(ctx, "WP_LedgeFront", P(ledgeX, 0, ledgeZ - 2.4f));
            StageKit.Waypoint(ctx, "WP_WindSwitch", windAt);
            StageKit.Waypoint(ctx, "WP_Vent", P(ventX, 0, ventZ));
            StageKit.Waypoint(ctx, "WP_Portal", portalAt);

            // ================================================================ dressing: a pastel crystal garden
            var Tr = BiomeKit.Col.Trunk; var Sm = BiomeKit.Col.Small; var N = BiomeKit.Col.None;
            float l0 = RimX(isle, near + 3f, -1), r0 = RimX(isle, near + 3f, +1);
            BiomeKit.Decor(ctx, C + "Tree_Violet_Fruit", P(l0 + 1.6f, 0, near + 3.2f), 30f, 1f, Tr);
            BiomeKit.Decor(ctx, C + "Tree_Broadleaf_Teal", P(r0 - 1.6f, 0, near + 2.6f), 200f, 0.95f, Tr);
            BiomeKit.Decor(ctx, C + "Tree_Twisted", P(rimR - 1.4f, 0, wallZ + 2.0f), 120f, 0.9f, Tr);
            BiomeKit.Decor(ctx, C + "Tree_Violet_Fruit", P(rimL + 1.6f, 0, wallZ - 2.2f), 260f, 0.9f, Tr);
            BiomeKit.Decor(ctx, C + "CrystalCluster_Purple", P(rimL + 1.2f, 0, wallZ + 2.4f), 40f, 0.8f, Sm);
            BiomeKit.Decor(ctx, C + "CrystalCluster_Blue", P(r0 - 1.2f, 0, near + 5.4f), 80f, 0.7f, Sm);
            BiomeKit.Decor(ctx, C + "GlowingMushrooms", P(l0 + 2.6f, 0, near + 5.6f), 0f, 1f, N);
            BiomeKit.Decor(ctx, C + "GlowingMushrooms", P(pen.x + 3.3f, 0, pen.z + 0.4f), 90f, 0.9f, N);
            foreach (var at in new[] { P(gateX - 2.2f, 0, wallZ - 1.0f), P(barX + 2.4f, 0, wallZ - 1.0f), P(1.4f, 0, near + 1.4f) })
            {
                var lamp = BiomeKit.Decor(ctx, C + "RuneLantern", at, 0f, 0.9f, Sm);
                BiomeKit.Glow(lamp, new Vector3(0, 1.6f, 0), new Color(1f, 0.85f, 0.6f), 3.5f, 0.9f);
            }
            BiomeKit.Decor(ctx, C + "Tree_Tall_Teal", P(terX + 3.6f, Up, terZ + 1.6f), 120f, 0.8f, Tr);
            BiomeKit.Decor(ctx, C + "CrystalCluster_Purple", P(terX - 3.2f, Up, terZ + 0.8f), 200f, 0.7f, Sm);
            BiomeKit.Islet(ctx, C + "SanctuaryIslet_01", P(-19f, -3f, 6f), 30f, 1.2f);
            BiomeKit.Islet(ctx, C + "SanctuaryIslet_02", P(18f, -2f, 10f), 120f, 1.1f);
            BiomeKit.Islet(ctx, C + "SanctuaryIslet_03", P(15f, -4f, terZ + 4f), 300f, 1.2f);
            BiomeKit.Islet(ctx, C + "SanctuaryIslet_04", P(-16f, -5f, terZ + 8f), 200f, 1.2f);
            BiomeKit.Scatter(ctx, new[] { F + "GrassTuft", F + "MeadowFlowers", C + "CrystalShards" }, 12);
            BiomeKit.EdgeClusters(ctx, new[] { C + "Isle_EdgeCluster_A", C + "Isle_EdgeCluster_B", C + "Isle_EdgeCluster_C" });
            BiomeKit.Fireflies(ctx, P(-3f, 1.4f, near + 4f), P(3f, 1.6f, wallZ + 3f), P(terX, Up + 1.6f, terZ));
            Physics.SyncTransforms();
            PuzzleTidy.ClearPathsUnderPuzzle(ctx);
            V2Dressing.Settle(ctx);

            // ================================================================ HUD, director, lessons
            var hud = UIBuilder.BuildStageHud(lib, 0, GameFlow.TutorialTitle, "Learn your powers, then step into the waygate together.", false);
            portal.GetComponent<ExitPortal>().completePanel = hud.completePanel;
            var sub = hud.completePanel.transform.Find("Box/Subtitle");
            if (sub) sub.GetComponent<UnityEngine.UI.Text>().text = "You know all your powers now!\nTime for the real adventure, Soar & Sink.";

            var dirGo = new GameObject("TutorialDirector");
            var dir = dirGo.AddComponent<TutorialDirector>();
            dir.lightShader = AssetDatabase.LoadAssetAtPath<Shader>(AssetIO.Root + "/Materials/SunsealLight.shader");
            dir.sparkleMaterial = UISkin.SparkleParticleMaterial();
            dir.sinkBeacon = RoleCue.TideColor;
            dir.lessons = new[]
            {
                new TutorialDirector.Lesson { title = "Meet Soar & Sink", who = TutorialDirector.Who.Both, goal = TutorialDirector.Goal.PlayersIn,
                    body = $"{SoarName} walks with {K("W A S D")}, {SinkName} with the {K("arrow keys")}. Each of you, step into your glowing ring!",
                    soarZone = soarRing, sinkZone = sinkRing, beaconA = mSoarRing, beaconB = mSinkRing },
                new TutorialDirector.Lesson { title = "Try your powers", who = TutorialDirector.Who.Both, goal = TutorialDirector.Goal.PowersTried,
                    body = $"{SoarName}: {K("Q")} shrinks, {K("E")} grows.   {SinkName}: {K(",")} lighter, {K(".")} heavier. Give them a try!" },
                new TutorialDirector.Lesson { title = "Sink: turn Heavy", who = TutorialDirector.Who.Sink, goal = TutorialDirector.Goal.SensorOn,
                    body = $"The garden gate only opens while something heavy presses the plate. {SinkName}, press {K(".")} to turn Heavy and stand on it!",
                    sensor = plate, beaconA = mPlate },
                new TutorialDirector.Lesson { title = "Soar: through the gate", who = TutorialDirector.Who.Soar, goal = TutorialDirector.Goal.PlayersIn,
                    body = $"The gate stays open while {SinkName} holds the plate. {SoarName}, hurry through to the back garden!",
                    soarZone = garden, beaconA = mGate },
                new TutorialDirector.Lesson { title = "Soar: go Tiny", who = TutorialDirector.Who.Soar, goal = TutorialDirector.Goal.ObjectOff,
                    body = $"See the little crawl hole? {SoarName}, press {K("Q")} to shrink, squeeze inside and step on the switch.",
                    target = barrier.root, beaconA = mHole, beaconB = mPen },
                new TutorialDirector.Lesson { title = "Sink: come through", who = TutorialDirector.Who.Sink, goal = TutorialDirector.Goal.PlayersIn,
                    body = $"The switch dropped the crystal barrier in the wall. {SinkName}, walk through to the back garden!",
                    sinkZone = garden, beaconA = mBarrier },
                new TutorialDirector.Lesson { title = "Soar: go Giant", who = TutorialDirector.Who.Soar, goal = TutorialDirector.Goal.ObjectOn,
                    body = $"That ledge is too high to jump... {SoarName}, press {K("E")} to become a Giant, climb onto the terrace and step on the wind switch.",
                    target = updraft, beaconA = mLedge, beaconB = mWind },
                new TutorialDirector.Lesson { title = "Sink: go Feather", who = TutorialDirector.Who.Sink, goal = TutorialDirector.Goal.PlayersIn,
                    body = $"The wind vent woke up! {SinkName}, press {K(",")} to turn Feather-light and ride the updraft to the terrace.",
                    sinkZone = terraceZone, beaconA = mVent },
                new TutorialDirector.Lesson { title = "Together: the waygate", who = TutorialDirector.Who.Both, goal = TutorialDirector.Goal.Portal,
                    body = "Last step! Every island ends at a waygate, and it only opens for <b>both</b> of you. Step in together!",
                    beaconA = mPortal },
            };
            UISkin.BuildLessonCard(GameObject.Find("UI").transform, dir);

            ctx.stage = 1;   // daytime garden look for the finishing pass
            StageKit.Finish(ctx, false);
            BiomeKit.ReportUnused();
        }
    }
}
