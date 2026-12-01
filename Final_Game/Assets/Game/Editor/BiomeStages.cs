using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// The three stages rebuilt from the modeler's Maya models (Assets/Game/Art/Biomes), designed
    /// around the two co-op powers. Neither player can finish a stage alone.
    ///   Ember (HEIGHT)  Tiny 0.5 / Normal 1 / Giant 1.75 scale     Q / E
    ///   Tide  (WEIGHT)  Feather 0.1 / Normal 1 / Heavy 3 weight     , / .
    /// Reach used for the layout: jump Normal 1.5, Tiny 0.9, Giant 3.0, Feather 2.0 (floaty), Heavy 0.55.
    /// Ember weighs 0.5 Tiny / 1 Normal / 2 Giant. Crawl holes are 1.0 x 1.1 (Tiny only).
    /// Giant-only climbs are 2.4 high; cliffs nobody may jump are 3.6 high.
    /// Level space: x = screen down-right, z = screen up-right, y = up.
    /// </summary>
    public static class BiomeStages
    {
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static GameObject[] G(params GameObject[] g) => g;
        static Transform[] T(params Transform[] t) => t;
        static Vector3 OnLeaf(GameObject gate, Transform leaf, Vector3 gateLocal) => leaf.InverseTransformPoint(gate.transform.TransformPoint(gateLocal));
        static readonly Vector3 Down = new Vector3(0f, -3.3f, 0f);
        const string S = "Shared/", F = "Forest/", R = "Ruins/", C = "Sanctuary/";

        // =====================================================================================
        // STAGE 1  FLOATING FOREST  "Hedge & Hollow"   (learn the powers, then use them together)
        //  1. Garden gate: Heavy Tide holds the plate; the door sinks only while she stands there,
        //     so Ember crosses alone over the rope bridge to the grove.
        //  2. Hedge hollow: Tiny Ember crawls through the hedge and steps on the vine switch:
        //     a vine bridge grows across to Tide's side of the meadow.
        //  3. Summit: Giant Ember climbs the stone step and calls the wind; Feather Tide rides the updraft up.
        //  4. Two-key lock: Heavy Tide on the iron plate AND Giant Ember on the big plate at the same
        //     time drop the barrier in front of the green waygate.
        // =====================================================================================
        public static void BuildStage1(Lib lib)
        {
            BiomeKit.Reset();
            var theme = new StageTheme { sceneName = GameFlow.StageScenes[0], sky = new Color(0.45f, 0.58f, 0.69f), orthoSize = 9.5f };
            var ctx = StageKit.Begin(lib, theme, 1);

            var meadow = BiomeKit.Island(ctx, F + "Isle_Meadow", P(0, 0, 0));
            var grove = BiomeKit.Island(ctx, F + "Isle_Grove", P(0, 0, 18.6f));
            var summit = BiomeKit.Island(ctx, F + "Isle_Summit", P(-2.5f, 2.4f, 28.9f));

            StageKit.SpawnPlayer(ctx, P(-3.6f, 0.55f, -2.6f));
            StageKit.CreateCamera(ctx);
            StageKit.CreateKillZone(ctx);
            BiomeKit.PortalParts(ctx, F + "Portal_Green_Frame", F + "Portal_Green_Surface", P(-3.6f, 0, -4.9f), 0f);

            // ---- 1. garden gate held open by a Heavy plate
            BiomeKit.Wall(ctx, F + "MeadowWall", P(1.0f, 0, 0), 90f, 13f, 3.4f, 3.3f, 0.8f);
            var gate = BiomeKit.Gate(ctx, S + "Gate", P(1.0f, 0, 0), -90f);
            var plate = BiomeKit.Plate(ctx, S + "PressurePlate", S + "WeightTablet", P(-3.2f, 0, 2.6f), 0f, 3f,
                "Too light! This plate wants three iron weights' worth. Tide, go Heavy (.)");
            BiomeKit.Link(gate.root, new PuzzleSensor[] { plate }, false, null, null, T(gate.door), Down);
            BiomeKit.Bridge(ctx, S + "RopeBridge", P(4.5f, 0, 9.3f), 0f, 7.8f);
            BiomeKit.Decor(ctx, S + "Gate_Posts", P(4.5f, 0, 4.7f), 180f, 1f, BiomeKit.Col.None);
            var archCols = new GameObject("Arch posts");
            archCols.transform.SetParent(ctx.environment, false);
            archCols.transform.localPosition = P(4.5f, 0, 4.7f);
            foreach (var sx in new[] { -1.45f, 1.45f }) BiomeKit.Box(archCols, new Vector3(sx, 1.7f, 0), new Vector3(0.5f, 3.4f, 0.8f));

            StageKit.Hint(ctx, P(-3.6f, 0, -2.6f), P(6, 2, 4), "Ember changes HEIGHT (Q / E). Tide changes WEIGHT (, / .).", 7f);
            StageKit.Hint(ctx, P(-3.2f, 0, 2.6f), P(3.6f, 2, 3.6f), "Tide, turn Heavy (.) and hold the plate. The gate only stays open while you stand there!", 6f);
            StageKit.Hint(ctx, P(3.2f, 0, 0f), P(3, 2, 4), "Ember made it through. Cross to the grove and find a way to bring Tide over.", 5f);

            // ---- 2. hedge hollow -> vine bridge
            BiomeKit.Wall(ctx, F + "GroveHedge", P(0, 0, 18.6f), 90f, 13f, 1.0f, 1.1f, 1.0f);
            BiomeKit.HoleFrame(ctx, S + "HoleFrame", P(0, 0, 18.6f), 90f);
            var vine = BiomeKit.Bridge(ctx, F + "VineBridge", P(-5f, 0, 9.3f), 0f, 7.8f);
            vine.SetActive(false);
            StageKit.ClearStatic(vine);
            var vineGap = new BiomeKit.Opening(P(-5f, 0, 6f), 2.0f, true);

            // ---- 3. summit: Giant step, wind switch, Feather updraft
            BiomeKit.Block(ctx, F + "SummitStep", P(-4.0f, 0, 23.1f));
            var updraft = BiomeKit.Updraft(ctx, F + "Updraft", P(-7.0f, 0, 22.3f), 5.6f);
            updraft.SetActive(false);
            BiomeKit.Switch(ctx, S + "SwitchButton", P(-1.2f, 2.4f, 25.9f), 0f, G(updraft), null, "Switch_Wind");

            // ---- 4. two-key lock in front of the exit
            var barrier = BiomeKit.BarrierParts(ctx, S + "Barrier_Pylon", S + "Barrier_Field", P(-2.5f, 2.4f, 31.2f), 180f);
            foreach (var x in new[] { -5.4f, -7.4f, -9.3f, 0.4f, 2.4f })
                BiomeKit.Wall(ctx, F + "Hedge", P(x, 2.4f, 31.2f), 0f, 1.95f, 0, 0, 0.8f, 0.05f);
            var heavyKey = BiomeKit.Plate(ctx, S + "PressurePlate", S + "WeightTablet", P(-7.0f, 2.4f, 28.4f), 0f, 3f,
                "This one needs three iron weights' worth: Tide, go Heavy (.)");
            var giantKey = BiomeKit.Plate(ctx, S + "PressurePlate", null, P(1.6f, 2.4f, 28.4f), 0f, 2f,
                "Needs two weights: Ember, a Giant (E) is heavy enough.");
            var portal = BiomeKit.Portal(ctx, F + "Portal_Green", P(-2.5f, 2.4f, 32.9f), 180f, null);
            BiomeKit.Link(barrier.root, new PuzzleSensor[] { heavyKey, giantKey }, true, null, null, T(barrier.field), new Vector3(0, -3f, 0),
                "Both keys turned together! The leaf barrier drops.", "Step into the green waygate together.");

            // ---- the vine switch lives in the hollow (needs the vine bridge + meadow blocker, built above)
            var vineSwitch = BiomeKit.Switch(ctx, S + "SwitchButton", P(-4.0f, 0, 16.0f), 0f, G(vine), null, "Switch_VineBridge");

            // ---- islands' rails (after the puzzles so the openings are known)
            BiomeKit.Guard(ctx, meadow, new BiomeKit.Opening(P(4.5f, 0, 6f), 2.0f), vineGap);
            if (vineGap.blocker) Wire.ShowHide(vineSwitch, "Player", vineGap.blocker, false, false);
            BiomeKit.Guard(ctx, grove, new BiomeKit.Opening(P(4.5f, 0, 12.6f), 2.0f), new BiomeKit.Opening(P(-5f, 0, 12.6f), 2.0f),
                new BiomeKit.Opening(P(-4.5f, 0, 24.6f), 3.6f), new BiomeKit.Opening(P(-8.0f, 0, 24.6f), 2.2f));
            BiomeKit.Guard(ctx, summit, new BiomeKit.Opening(P(-4.0f, 2.4f, 23.9f), 2.0f), new BiomeKit.Opening(P(-7.0f, 2.4f, 23.9f), 2.0f));

            CoopKit.Checkpoint(ctx, P(4.5f, 0, 14.0f), P(3, 2, 1.6f));
            CoopKit.Checkpoint(ctx, P(-5f, 0, 14.0f), P(3, 2, 1.6f));
            CoopKit.Checkpoint(ctx, P(-3.0f, 2.4f, 26.0f), P(8, 2, 1.6f));

            StageKit.Hint(ctx, P(2.0f, 0, 18.6f), P(2.6f, 2, 3), "A tiny hollow in the hedge. Ember, shrink (Q) and crawl through!", 6f);
            StageKit.Hint(ctx, P(-4.0f, 0, 15.2f), P(3, 2, 3), "This switch grows a vine bridge back to Tide's side of the meadow.", 5f);
            StageKit.Hint(ctx, P(-4.0f, 0, 21.6f), P(3.6f, 2, 2.2f), "Too high to jump... unless Ember grows into a Giant (E).", 5f);
            StageKit.Hint(ctx, P(-7.0f, 0, 21.0f), P(3, 2, 2.4f), "A sleeping wind vent. Maybe someone on the summit can wake it?", 5f);
            StageKit.Hint(ctx, P(-1.2f, 2.4f, 25.0f), P(3, 2, 2.4f), "Wake the wind! Tide, turn Feather (,) and ride the updraft up.", 6f);
            StageKit.Hint(ctx, P(-2.5f, 2.4f, 29.6f), P(9, 2, 1.8f), "Two keys, one lock: both plates must be pressed at the same time.", 6f);

            // ---- dressing
            BiomeKit.Path(ctx, new[] { F + "Trail_Flagstones" }, P(-3.6f, 0, -3.2f), P(-0.6f, 0, 0f));
            BiomeKit.Path(ctx, new[] { F + "Trail_Flagstones" }, P(2.4f, 0, 0f), P(4.5f, 0, 4.0f));
            BiomeKit.Path(ctx, new[] { F + "Trail_Flagstones" }, P(-5f, 0, 0.5f), P(-5f, 0, 5.0f));
            BiomeKit.Path(ctx, new[] { F + "Trail_Flagstones" }, P(4.5f, 0, 13.8f), P(1.4f, 0, 18.6f));
            BiomeKit.Path(ctx, new[] { F + "Trail_Flagstones" }, P(-5f, 0, 13.8f), P(-4.0f, 0, 21.4f));
            BiomeKit.Path(ctx, new[] { F + "Trail_Flagstones" }, P(-4.0f, 2.4f, 25.0f), P(-2.5f, 2.4f, 29.8f));

            var D = BiomeKit.Col.Box; var Tr = BiomeKit.Col.Trunk; var N = BiomeKit.Col.None;
            BiomeKit.Decor(ctx, F + "Signpost", P(-1.4f, 0, -4.4f), 25f, 1f, BiomeKit.Col.Small);
            BiomeKit.Decor(ctx, F + "Tree_Broadleaf", P(-6.9f, 0, -3.6f), 20f, 1f, Tr);
            BiomeKit.Decor(ctx, F + "Tree_Round", P(6.6f, 0, -4.0f), 200f, 1f, Tr);
            BiomeKit.Decor(ctx, F + "Tree_Pine", P(6.9f, 0, 3.4f), 75f, 0.95f, Tr);
            BiomeKit.Decor(ctx, F + "Tree_Tall", P(-7.2f, 0, 1.0f), 140f, 0.95f, Tr);
            BiomeKit.Decor(ctx, F + "Rock_Menhir", P(-1.0f, 0, 4.6f), 200f, 0.9f);
            BiomeKit.Decor(ctx, F + "Barrel", P(3.4f, 0, -4.6f), 10f);
            BiomeKit.Decor(ctx, F + "Crate_Decor", P(4.5f, 0, -4.4f), 22f);
            BiomeKit.Decor(ctx, F + "Bush_A", P(6.1f, 0, 0.8f), 0f, 1f, BiomeKit.Col.Small);
            BiomeKit.Decor(ctx, F + "Fence", P(-0.9f, 0, -5.0f), 0f, 1f, N);
            BiomeKit.Decor(ctx, F + "Fence_Broken", P(2.6f, 0, -5.0f), 0f, 1f, N);
            BiomeKit.Decor(ctx, F + "FencePost", P(0.4f, 0, -5.0f), 0f, 1f, N);
            BiomeKit.Decor(ctx, F + "CrystalCluster_Green", P(-5.9f, 0, -0.6f), 40f, 0.8f);
            BiomeKit.Decor(ctx, F + "Wall", P(-2.6f, 0, 24.3f), 0f, 1f, N);   // ruined wall stub at the summit cliff
            BiomeKit.Decor(ctx, F + "Tree_Pine_Variation", P(6.9f, 0, 22.4f), 60f, 1f, Tr);
            BiomeKit.Decor(ctx, F + "Tree_Broadleaf_Variation", P(6.4f, 0, 16.8f), 30f, 0.9f, Tr);
            BiomeKit.Decor(ctx, F + "Tree_Tall", P(-7.3f, 0, 15.2f), 60f, 0.9f, Tr);
            BiomeKit.Decor(ctx, F + "Rock_Boulder", P(2.4f, 0, 22.9f), 80f, 0.9f);
            BiomeKit.Decor(ctx, F + "CrystalCluster_Green", P(-1.8f, 0, 21.6f), 10f, 0.75f);
            BiomeKit.Decor(ctx, F + "Tree_Round", P(-8.4f, 2.4f, 26.6f), 120f, 0.85f, Tr);
            BiomeKit.Decor(ctx, F + "Tree_Pine", P(2.6f, 2.4f, 25.2f), 0f, 0.8f, Tr);
            BiomeKit.Decor(ctx, S + "TreasureChest", P(1.6f, 2.4f, 32.8f), 200f);
            BiomeKit.Decor(ctx, F + "Rock_Menhir", P(-6.6f, 2.4f, 32.9f), 160f, 0.85f);
            var gem = BiomeKit.Decor(ctx, S + "RuneCrystal_Gem", P(-6.6f, 4.2f, 32.9f), 0f, 1f, N);
            StageKit.ClearStatic(gem);
            gem.AddComponent<SpinAxis>().degreesPerSecond = 40f;

            BiomeKit.Islet(ctx, F + "ForestIslet_01", P(-15f, -3f, 5f), 30f, 1.3f);
            BiomeKit.Islet(ctx, F + "ForestIslet_02", P(14f, -2f, 8f), 120f, 1.2f);
            BiomeKit.Islet(ctx, F + "ForestIslet_03", P(13f, -4f, 27f), 300f, 1.3f);
            BiomeKit.Islet(ctx, F + "ForestIslet_04", P(-16f, -5f, 22f), 200f, 1.4f);

            BiomeKit.Scatter(ctx, new[] { F + "GrassTuft", F + "Flowers", F + "MeadowFlowers", F + "MeadowClover" }, 26);
            BiomeKit.Scatter(ctx, new[] { F + "Woodland_Mushrooms", F + "Bush_A" }, 5, 0.8f, 1.05f, 2f);

            var hud = UIBuilder.BuildStageHud(lib, 1, GameFlow.StageTitles[0], "Help each other reach the summit waygate. Both of you must step in!", false);
            portal.GetComponent<ExitPortal>().completePanel = hud.completePanel;
            StageKit.Finish(ctx, false);
            BiomeKit.ReportUnused();
            BiomeKit.WriteLog(1);
        }

        // =====================================================================================
        // STAGE 2  ANCIENT RUINS  "The Seesaw Relay"   (weight against height)
        //  1. Counterweight lift to the terrace, 3.6 m up. It only moves when one side is much heavier:
        //     Heavy Tide sends Ember up, or Giant Ember sends Feather Tide up. Whoever is up top presses
        //     the ramp switch; the stone ramp lets a Giant climb the rest (the ramp is 1 m, a Giant jumps 3).
        //  2. Vault: Tiny Ember crawls into the vault and lights the sky-glass lens: a glass bridge appears.
        //  3. Feather Tide floats over the sky-glass (it shatters under anyone heavier), then turns Heavy
        //     on the sanctum plate to hold the golden barrier down while Ember crosses the stone bridge.
        // =====================================================================================
        public static void BuildStage2(Lib lib)
        {
            BiomeKit.Reset();
            var theme = new StageTheme
            {
                sceneName = GameFlow.StageScenes[1],
                sky = new Color(0.5f, 0.55f, 0.63f),
                sunColor = new Color(1f, 0.86f, 0.68f),
                sunIntensity = 1.2f,
                sunEuler = new Vector3(40f, 72f, 0f),
                orthoSize = 10f,
                style = IslandStyle.Ruins,
            };
            var ctx = StageKit.Begin(lib, theme, 2);
            const float Up = 3.6f;

            var entry = BiomeKit.Island(ctx, R + "Ruins_Entry", P(0, 0, 0));
            var terrace = BiomeKit.Island(ctx, R + "Ruins_Terrace", P(0, Up, 12.6f));
            var sanctum = BiomeKit.Island(ctx, R + "Ruins_Sanctum", P(0, Up, 29.8f));

            StageKit.SpawnPlayer(ctx, P(0, 0.55f, -3.0f));
            StageKit.CreateCamera(ctx);
            StageKit.CreateKillZone(ctx);
            BiomeKit.PortalParts(ctx, R + "Portal_Gold_Frame", R + "Portal_Gold_Surface", P(0, 0, -5.0f), 0f);

            // ---- 1. the seesaw lift and the Giant ramp
            var lift = BiomeKit.Lift(ctx, R + "CounterweightLift", P(-0.5f, -0.3f, 5.2f), 0f, Up, 1.8f);
            var ramp = BiomeKit.Model(ctx, R + "Ramp_Stone", ctx.puzzle, P(5.6f, 0, 4.45f), 0f, 1f, "Ramp_Stone (appears)", false);
            BiomeKit.MeshColliders(ramp, null, true);
            ramp.SetActive(false);
            var rampGap = new BiomeKit.Opening(P(5.6f, 0, 5.6f), 2.4f, true);
            var rampSwitch = BiomeKit.Switch(ctx, R + "SwitchButton", P(6.0f, Up, 8.6f), 0f, G(ramp), null, "Switch_Ramp");

            StageKit.Hint(ctx, P(0, 0, -3f), P(6, 2, 3), "Ember: HEIGHT (Q / E). Tide: WEIGHT (, / .).", 6f);
            StageKit.Hint(ctx, P(-0.5f, 0, 2.6f), P(7, 2, 2.2f), "A seesaw lift! A platform only rises when the other side is MUCH heavier. Who is heavy, and who is light?", 8f);
            StageKit.Hint(ctx, P(5.6f, 0, 2.0f), P(3.2f, 2, 2f), "The cliff is too high for anyone... a ramp here would give a Giant the head start.", 6f);
            StageKit.Hint(ctx, P(6.0f, Up, 8.0f), P(3, 2, 2.4f), "This switch lowers the old ramp below the cliff.", 5f);

            // ---- 2. the vault and the sky-glass lens
            BiomeKit.Wall(ctx, R + "VaultWall", P(-4.5f, Up, 12.6f), 90f, 11f, 1.0f, 1.1f, 1.0f, 0.9f);
            BiomeKit.HoleFrame(ctx, R + "HoleFrame", P(-4.5f, Up, 12.6f), 90f);
            var glass = BiomeKit.GlassBridge(ctx, R + "SkyGlass", P(-1.5f, Up, 21.2f), 0f);
            glass.SetActive(false);
            var glassGap = new BiomeKit.Opening(P(-1.5f, Up, 18.2f), 1.9f, true);
            var lensSwitch = BiomeKit.Switch(ctx, R + "SwitchButton", P(-6.6f, Up, 10.4f), 0f, G(glass), null, "Switch_SkyGlass");
            var lens = BiomeKit.Decor(ctx, R + "SkyGlass_Tile", P(-6.6f, Up + 0.9f, 14.6f), 30f, 1f, BiomeKit.Col.None);
            BiomeKit.Block(ctx, R + "Pillar_Broken_Warm", P(-6.6f, Up - 2.5f, 14.6f));   // stub plinth under the lens
            BiomeKit.Decor(ctx, S + "TreasureChest", P(-6.9f, Up, 17.2f), 160f);
            BiomeKit.Decor(ctx, R + "CrystalCluster_Gold", P(-7.0f, Up, 8.0f), 20f, 0.8f);
            StageKit.Hint(ctx, P(-3.0f, Up, 12.6f), P(2.4f, 2, 3), "A crack in the vault wall. Ember, shrink (Q) to slip inside.", 6f);
            StageKit.Hint(ctx, P(-6.6f, Up, 11.4f), P(3, 2, 2.4f), "The sky-glass lens! This switch raises a glass bridge outside.", 5f);

            // ---- 3. sky-glass for Feather, stone bridge behind a barrier for Ember
            BiomeKit.Bridge(ctx, R + "StoneBridge", P(4.0f, Up, 21.2f), 0f, 6f, true, null, 0.3f);
            var barrier = BiomeKit.Barrier(ctx, R + "Barrier_Gold", P(4.0f, Up, 24.4f), 180f);
            BiomeKit.Wall(ctx, R + "Wall", P(0.9f, Up, 24.4f), 0f, 2f, 0, 0, 0.9f, 0.05f);
            BiomeKit.Wall(ctx, R + "Wall", P(7.1f, Up, 24.4f), 0f, 2f, 0, 0, 0.9f, 0.05f);
            var plate = BiomeKit.Plate(ctx, R + "PressurePlate", R + "WeightTablet", P(-2.2f, Up, 27.6f), 0f, 3f,
                "Too light! Tide, turn Heavy (.) to hold the golden barrier down.");
            BiomeKit.Link(barrier.root, new PuzzleSensor[] { plate }, false, null, null, T(barrier.field), new Vector3(0, -3f, 0));
            StageKit.Hint(ctx, P(-1.5f, Up, 17.6f), P(2.6f, 2, 2), "Sky-glass only holds a Feather. Tide, turn Feather (,) to cross!", 6f);
            StageKit.Hint(ctx, P(4.0f, Up, 17.6f), P(2.6f, 2, 2), "A golden barrier blocks the far end. It drops while its plate is weighed down.", 5f);
            StageKit.Hint(ctx, P(-2.2f, Up, 25.4f), P(3.4f, 2, 2f), "Stand Heavy (.) on the plate and keep it down while Ember crosses.", 5f);

            var portal = BiomeKit.Portal(ctx, R + "Portal_Gold", P(1.0f, Up, 33.9f), 180f, null);

            // ---- rails
            Vector3 la = lift.platformA.transform.position, lb = lift.platformB.transform.position;
            Vector3 L(Vector3 world) => ctx.level.InverseTransformPoint(world);
            Vector3 pa = L(la), pb = L(lb);
            BiomeKit.Guard(ctx, entry, new BiomeKit.Opening(new Vector3(pa.x, 0, 5.6f), 1.9f), new BiomeKit.Opening(new Vector3(pb.x, 0, 5.6f), 1.9f), rampGap);
            if (rampGap.blocker) Wire.ShowHide(rampSwitch, "Player", rampGap.blocker, false, false);
            BiomeKit.Guard(ctx, terrace, new BiomeKit.Opening(new Vector3(pa.x, Up, 7.0f), 1.9f), new BiomeKit.Opening(new Vector3(pb.x, Up, 7.0f), 1.9f),
                new BiomeKit.Opening(P(5.6f, Up, 7.0f), 2.0f), glassGap, new BiomeKit.Opening(P(4.0f, Up, 18.4f), 1.9f));
            if (glassGap.blocker) Wire.ShowHide(lensSwitch, "Player", glassGap.blocker, false, false);
            BiomeKit.Guard(ctx, sanctum, new BiomeKit.Opening(P(-1.5f, Up, 24.0f), 1.8f), new BiomeKit.Opening(P(4.0f, Up, 24.0f), 1.5f));

            CoopKit.Checkpoint(ctx, P(1.5f, Up, 8.4f), P(9, 2, 1.6f));
            CoopKit.Checkpoint(ctx, P(0, Up, 25.6f), P(10, 2, 1.6f));

            // ---- dressing
            string[] paving = { R + "Courtyard_Pavers", R + "Sand_Buried_Tiles" };
            BiomeKit.Path(ctx, paving, P(0, 0, -3.4f), P(-0.5f, 0, 2.6f));
            BiomeKit.Path(ctx, paving, P(1.5f, 0, -1.0f), P(5.6f, 0, 1.6f));
            BiomeKit.Path(ctx, paving, P(1.0f, Up, 7.6f), P(1.0f, Up, 17.4f));
            BiomeKit.Path(ctx, paving, P(-1.0f, Up, 24.8f), P(1.0f, Up, 31.4f));
            BiomeKit.Decor(ctx, R + "RuinsMosaic", P(1.0f, Up + 0.01f, 29.6f), 45f, 2.2f, BiomeKit.Col.None);

            var Tr = BiomeKit.Col.Trunk; var N = BiomeKit.Col.None;
            BiomeKit.Block(ctx, R + "Pillar_Intact_Warm", P(-6.6f, 0, -3.2f));
            BiomeKit.Block(ctx, R + "Pillar_Broken_Warm", P(6.6f, 0, -3.4f), 70f);
            BiomeKit.Decor(ctx, R + "FallenColumn", P(-5.6f, 0, 1.6f), 30f);
            BiomeKit.Decor(ctx, R + "Tree_Round_Autumn", P(6.9f, 0, 0.6f), 40f, 0.9f, Tr);
            BiomeKit.Decor(ctx, R + "Rock_Boulder_Warm", P(-3.6f, 0, -4.8f), 30f, 0.8f);
            BiomeKit.Decor(ctx, R + "StoneSteps", P(-6.9f, 0, -1.0f), 90f);
            BiomeKit.Decor(ctx, R + "CrystalCluster_Gold", P(4.6f, 0, -4.8f), 40f, 0.8f);
            var door = BiomeKit.Model(ctx, S + "Gate_Door", ctx.environment, P(-3.2f, 0.34f, -4.2f), 0f, 0.8f, "Fallen door");
            door.transform.localRotation = Quaternion.Euler(-90f, 200f, 0f);
            BiomeKit.Decor(ctx, R + "Sand_Drift", P(-6.1f, 0, -2.6f), 20f, 1f, N);
            BiomeKit.Decor(ctx, R + "Sand_Drift", P(6.0f, 0, -2.8f), 200f, 1f, N);
            BiomeKit.Decor(ctx, R + "Tree_Broadleaf_Olive", P(6.6f, Up, 15.8f), 220f, 0.85f, Tr);
            BiomeKit.Decor(ctx, R + "Tree_Round_Autumn_Variation", P(7.0f, Up, 11.6f), 0f, 0.9f, Tr);
            BiomeKit.Block(ctx, R + "Pillar_Intact_Warm", P(1.3f, Up, 18.0f));
            BiomeKit.Decor(ctx, R + "Sand_Drift", P(1.6f, Up, 17.4f), 90f, 0.8f, N);
            BiomeKit.Decor(ctx, R + "BrokenArch", P(-3.2f, Up, 30.4f), 20f);
            BiomeKit.Block(ctx, R + "Pillar_Broken_Warm", P(5.6f, Up, 32.4f), 80f);
            BiomeKit.Block(ctx, R + "Pillar_Intact_Warm", P(-3.4f, Up, 34.6f));
            BiomeKit.Decor(ctx, R + "Tree_Broadleaf_Olive", P(6.4f, Up, 27.2f), 300f, 0.8f, Tr);
            BiomeKit.Decor(ctx, S + "TreasureChest", P(3.6f, Up, 34.8f), 190f, 0.9f);
            BiomeKit.Decor(ctx, R + "Rock_Boulder_Warm", P(-6.6f, Up, 27.4f), 110f, 0.9f);
            BiomeKit.Decor(ctx, R + "Sand_Drift", P(-5.6f, Up, 30.2f), 0f, 1.1f, N);
            // an older lift, long broken, left on the sanctum (the separate frame / platform / rope models)
            BiomeKit.Decor(ctx, R + "CounterweightLift_Frame", P(-6.6f, Up, 33.0f), 90f, 0.8f, N);
            BiomeKit.Decor(ctx, R + "CounterweightLift_Platform", P(-6.6f, Up, 34.5f), 90f, 0.8f, BiomeKit.Col.Small);
            BiomeKit.Decor(ctx, R + "CounterweightLift_Ropes", P(-6.6f, Up, 34.5f), 90f, 0.8f, N);

            BiomeKit.Islet(ctx, R + "RuinsIslet_01", P(-15f, -3f, 8f), 20f, 1.3f);
            BiomeKit.Islet(ctx, R + "RuinsIslet_02", P(14f, -2f, 19f), 140f, 1.3f);
            BiomeKit.Islet(ctx, R + "RuinsIslet_03", P(-13f, -4f, 29f), 260f, 1.2f);
            BiomeKit.Islet(ctx, R + "RuinsIslet_04", P(14f, -5f, 2f), 80f, 1.4f);

            BiomeKit.Scatter(ctx, new[] { R + "Ruin_Grass_Patch", R + "Sand_Buried_Tiles", R + "Courtyard_Pavers" }, 18);

            BiomeKit.EdgeClusters(ctx, new[] { R + "Isle_EdgeCluster_A", R + "Isle_EdgeCluster_B", R + "Isle_EdgeCluster_C" });

            var hud = UIBuilder.BuildStageHud(lib, 2, GameFlow.StageTitles[1], "Balance each other up the ruins and reach the golden waygate together.", false);
            portal.GetComponent<ExitPortal>().completePanel = hud.completePanel;
            StageKit.Finish(ctx, false);
            BiomeKit.ReportUnused();
            BiomeKit.WriteLog(2);
        }

        // =====================================================================================
        // STAGE 3  CRYSTAL SANCTUARY  "Wind, Seals and the Bell"   (everything together, at night)
        //  1. Wind causeway: the gale throws everyone off except Heavy Tide. On the far side she
        //     stands on the plate: the wind calms only while she holds it, and Ember crosses.
        //  2. Two seals on the sanctum gate:
        //     - Tiny Ember crawls into the crystal garden; its switch wakes an updraft outside,
        //       then Giant Ember climbs the garden ledge to the purple crystal.
        //     - Feather Tide rides the newly woken updraft to the floating rock and its blue crystal.
        //  3. Altar: Heavy Tide on the plate AND Giant Ember under the crystal bell at the same time
        //     drop the last barrier before the violet waygate.
        // =====================================================================================
        public static void BuildStage3(Lib lib)
        {
            BiomeKit.Reset();
            var theme = new StageTheme
            {
                sceneName = GameFlow.StageScenes[2],
                sky = new Color(0.31f, 0.34f, 0.48f),
                sunColor = new Color(0.93f, 0.87f, 1f),
                sunIntensity = 1.05f,
                sunEuler = new Vector3(44f, 55f, 0f),
                orthoSize = 10.5f,
                style = IslandStyle.Crystal,
            };
            var ctx = StageKit.Begin(lib, theme, 3);

            var start = BiomeKit.Island(ctx, C + "Sanctuary_Start", P(0, 0, 0));
            var hub = BiomeKit.Island(ctx, C + "Sanctuary_Hub", P(0, 0, 20.2f));
            var altar = BiomeKit.Island(ctx, C + "Sanctuary_Altar", P(0, 0, 38.2f));

            StageKit.SpawnPlayer(ctx, P(0, 0.55f, -2.4f));
            StageKit.CreateCamera(ctx);
            StageKit.CreateKillZone(ctx);
            BiomeKit.PortalParts(ctx, C + "Portal_Purple_Frame", C + "Portal_Purple_Surface", P(-3.4f, 0, -3.8f), -20f);

            // ---- 1. wind causeway
            var causeway = BiomeKit.Model(ctx, C + "WindCauseway", ctx.bridges, P(0, -0.6f, 9.1f), 0f, 1f, "WindCauseway");
            BiomeKit.BoxFromBounds(causeway);
            StageKit.KeepClear(ctx, P(0, 0, 9.1f), 1.4f, 4.8f);
            var wind = BiomeKit.Wind(ctx, C + "WindStream", C + "WindStream_Calm", P(0, 0, 9.1f), 0f, new Vector3(3.4f, 4.5f, 8.0f), Vector3.right);
            var windPlate = BiomeKit.Plate(ctx, C + "PressurePlate", C + "WeightTablet", P(3.4f, 0, 15.8f), 0f, 3f,
                "Too light to calm the wind. Tide, turn Heavy (.) and hold the plate.");
            // the wind (trigger + streaks) is hidden and the calm streaks shown only while the plate is held
            var windControl = new GameObject("WindControl");
            windControl.transform.SetParent(ctx.puzzle, false);
            BiomeKit.Link(windControl, new PuzzleSensor[] { windPlate }, false, G(wind.calm), G(wind.wind), null, Vector3.zero,
                "The wind dies down while the plate is held. Ember, cross now!");

            StageKit.Hint(ctx, P(0, 0, -2.4f), P(6, 2, 3), "Ember: HEIGHT (Q / E). Tide: WEIGHT (, / .).", 6f);
            StageKit.Hint(ctx, P(0, 0, 3.6f), P(4, 2, 2), "A gale across the causeway! Only someone very Heavy can walk through it...", 6f);
            StageKit.Hint(ctx, P(3.4f, 0, 14.4f), P(3, 2, 2.4f), "Hold this plate Heavy (.) to calm the wind so Ember can cross.", 5f);

            // ---- 2. the sanctum gate and its two seals
            BiomeKit.Wall(ctx, C + "SanctumWall", P(0, 0, 24.0f), 0f, 21f, 3.4f, 3.3f, 0.8f, 0.05f);
            foreach (var sx in new[] { -11.4f, 11.4f }) BiomeKit.Wall(ctx, C + "Wall", P(sx, 0, 24.0f), 0f, 2f, 0, 0, 0.8f, 0.3f);
            var gate = BiomeKit.Gate(ctx, C + "Gate", P(0, 0, 24.0f), 180f);
            // one seal on each door leaf, so they swing away with the leaves
            var gateDoor = gate.root.GetComponent<GateDoor>();
            var sealA = BiomeKit.Seal(ctx, C + "RuneSeal", gateDoor.leftLeaf, OnLeaf(gate.root, gateDoor.leftLeaf, new Vector3(-0.6f, 2.0f, 0.48f)));
            var sealB = BiomeKit.Seal(ctx, C + "RuneSeal", gateDoor.rightLeaf, OnLeaf(gate.root, gateDoor.rightLeaf, new Vector3(0.6f, 2.0f, 0.48f)));
            var seals = gate.root.AddComponent<SealSensor>();
            seals.seals = new[] { sealA, sealB };
            BiomeKit.Link(gate.root, new PuzzleSensor[] { seals }, true, null, null, T(gate.door), Down,
                "Both seals are broken. The sanctum doors swing open!", "Ring the crystal altar together: Heavy plate AND Giant bell at the same time.");
            StageKit.Hint(ctx, P(0, 0, 21.8f), P(4, 2, 2.4f), "Two seals lock the gate. Each of you must fetch one crystal.", 6f);

            // west: crystal garden (Tiny in, switch, Giant up)
            BiomeKit.Wall(ctx, C + "GardenWall", P(-5.0f, 0, 19.0f), 90f, 12f, 1.0f, 1.1f, 1.0f, 0.05f);
            BiomeKit.HoleFrame(ctx, C + "HoleFrame", P(-5.0f, 0, 19.0f), 90f);
            BiomeKit.Block(ctx, C + "GardenLedge", P(-8.8f, 0, 21.4f));
            BiomeKit.Crystal(ctx, C + "RuneCrystal_Purple", P(-8.8f, 2.4f, 21.4f), sealA, new Color(0.85f, 0.6f, 1f));
            StageKit.Hint(ctx, P(-3.4f, 0, 19.0f), P(2.6f, 2, 3), "Ember: shrink (Q) to enter the crystal garden.", 6f);
            StageKit.Hint(ctx, P(-8.8f, 0, 19.4f), P(3, 2, 2f), "The purple crystal is up on the ledge: grow into a Giant (E) to climb it.", 6f);

            // east: updraft (woken from the garden) to the floating rock
            var updraft = BiomeKit.Updraft(ctx, C + "Updraft", P(7.6f, 0, 17.0f), 7.0f);
            updraft.SetActive(false);
            BiomeKit.Switch(ctx, C + "SwitchButton", P(-8.2f, 0, 15.8f), 0f, G(updraft), null, "Switch_Updraft");
            BiomeKit.Block(ctx, C + "FloatingRock", P(7.8f, 4.9f, 20.5f), 0f, ctx.puzzle);
            BiomeKit.Crystal(ctx, C + "RuneCrystal_Blue", P(7.8f, 5.5f, 20.5f), sealB, new Color(0.55f, 0.85f, 1f));
            StageKit.Hint(ctx, P(-8.2f, 0, 15.0f), P(2.6f, 2, 2f), "This switch wakes the sleeping updraft outside the garden. Tide is waiting for it!", 5f);
            StageKit.Hint(ctx, P(7.6f, 0, 15.4f), P(3, 2, 2.4f), "Tide: turn Feather (,) and ride the updraft up to the floating crystal.", 6f);

            // ---- 3. altar: Heavy plate + Giant bell together
            BiomeKit.Bridge(ctx, C + "RopeBridge", P(0, 0, 29.7f), 0f, 5.8f);
            BiomeKit.Decor(ctx, C + "Gate_Posts", P(0, 0, 33.4f), 180f, 1f, BiomeKit.Col.None);
            var arch = new GameObject("Arch posts");
            arch.transform.SetParent(ctx.environment, false);
            arch.transform.localPosition = P(0, 0, 33.4f);
            foreach (var sx in new[] { -1.45f, 1.45f }) BiomeKit.Box(arch, new Vector3(sx, 1.7f, 0), new Vector3(0.5f, 3.4f, 0.8f));
            var altarPlate = BiomeKit.Plate(ctx, C + "PressurePlate", C + "WeightTablet", P(-3.8f, 0, 37.0f), 0f, 3f,
                "The altar plate wants three iron weights' worth. Tide, go Heavy (.)");
            var bell = BiomeKit.Bell(ctx, C + "GiantBell", P(3.8f, 0, 37.0f), 180f);
            var barrier = BiomeKit.Barrier(ctx, C + "Barrier_Gold", P(0, 0, 40.2f), 180f);
            BiomeKit.Wall(ctx, C + "AltarWall_West", P(-4.9f, 0, 40.2f), 0f, 5.6f, 0, 0, 0.8f, 0.3f);
            BiomeKit.Wall(ctx, C + "AltarWall_East", P(4.9f, 0, 40.2f), 0f, 5.6f, 0, 0, 0.8f, 0.3f);
            BiomeKit.Link(barrier.root, new PuzzleSensor[] { altarPlate, bell }, true, null, null, T(barrier.field), new Vector3(0, -3f, 0),
                "The crystal bell rings! The last barrier fades.", "Step into the violet waygate together.");
            var portal = BiomeKit.Portal(ctx, C + "Portal_Purple", P(0, 0, 42.6f), 180f, null);
            StageKit.Hint(ctx, P(0, 0, 35.0f), P(6, 2, 2.4f), "The altar wants both at once: someone Heavy on the plate AND a Giant under the bell.", 7f);

            // ---- rails
            BiomeKit.Guard(ctx, start, new BiomeKit.Opening(P(0, 0, 4.8f), 1.9f));
            BiomeKit.Guard(ctx, hub, new BiomeKit.Opening(P(0, 0, 13.5f), 1.9f), new BiomeKit.Opening(P(0, 0, 26.9f), 1.8f));
            BiomeKit.Guard(ctx, altar, new BiomeKit.Opening(P(0, 0, 32.5f), 1.8f));

            CoopKit.Checkpoint(ctx, P(0, 0, 14.6f), P(6, 2, 1.6f));
            CoopKit.Checkpoint(ctx, P(0, 0, 34.4f), P(6, 2, 1.6f));

            // ---- dressing
            string[] runes = { C + "Rune_Paver" };
            BiomeKit.Path(ctx, runes, P(0, 0, -3.0f), P(0, 0, 4.0f));
            BiomeKit.Path(ctx, runes, P(0, 0, 14.0f), P(0, 0, 22.4f));
            BiomeKit.Path(ctx, runes, P(0, 0, 25.0f), P(0, 0, 26.6f));
            BiomeKit.Path(ctx, runes, P(0, 0, 34.4f), P(0, 0, 39.0f));

            var Tr = BiomeKit.Col.Trunk; var N = BiomeKit.Col.None;
            BiomeKit.Decor(ctx, C + "Tree_Twisted", P(-4.4f, 0, 2.6f), 20f, 0.9f, Tr);
            BiomeKit.Decor(ctx, C + "CrystalCluster_Blue", P(4.2f, 0, -2.4f), 30f, 0.85f);
            BiomeKit.Decor(ctx, C + "Tree_Violet_Fruit", P(4.4f, 0, 2.4f), 200f, 0.9f, Tr);
            BiomeKit.Decor(ctx, C + "CrystalShards", P(-1.8f, 0, 3.6f), 0f, 1f, N);
            BiomeKit.Decor(ctx, C + "Crystal_Accent", P(2.0f, 0, -3.8f), 40f, 1f, N);
            BiomeKit.Decor(ctx, C + "Tree_Broadleaf_Teal", P(-10.0f, 0, 14.6f), 60f, 0.85f, Tr);
            BiomeKit.Decor(ctx, C + "CrystalCluster_Purple", P(-6.6f, 0, 23.0f), 10f, 0.8f);
            BiomeKit.Decor(ctx, C + "Tree_Tall_Teal", P(10.4f, 0, 22.4f), 200f, 0.9f, Tr);
            BiomeKit.Decor(ctx, C + "Tree_Twisted_Variation", P(10.0f, 0, 14.6f), 140f, 0.85f, Tr);
            BiomeKit.Decor(ctx, C + "CrystalShards", P(-2.6f, 0, 21.4f), 80f, 1f, N);
            BiomeKit.Decor(ctx, C + "Crystal_Accent", P(4.6f, 0, 22.6f), 0f, 1f, N);
            BiomeKit.Decor(ctx, C + "Fireflies", P(-2.4f, 0, 16.2f), 0f, 1f, N);
            BiomeKit.Decor(ctx, C + "Fireflies", P(9.2f, 0, 19.0f), 90f, 1f, N);
            BiomeKit.Decor(ctx, C + "Fireflies", P(5.6f, 0, 41.6f), 30f, 1f, N);
            // the spare door, leaning in the quiet corner behind the sanctum wall
            var spare = BiomeKit.Model(ctx, C + "Gate_Door", ctx.environment, P(7.0f, 0.2f, 25.6f), 0f, 0.75f, "Spare door (fallen)");
            spare.transform.localRotation = Quaternion.Euler(-90f, 15f, 0f);
            BiomeKit.Decor(ctx, C + "Tree_Twisted", P(-6.6f, 0, 42.4f), 160f, 0.85f, Tr);
            BiomeKit.Decor(ctx, C + "Tree_Violet_Fruit", P(6.6f, 0, 42.6f), 30f, 0.85f, Tr);
            BiomeKit.Decor(ctx, C + "CrystalCluster_Blue", P(-6.6f, 0, 34.2f), 50f, 0.8f);
            BiomeKit.Decor(ctx, C + "CrystalCluster_Purple", P(6.8f, 0, 34.0f), 200f, 0.8f);

            BiomeKit.Islet(ctx, C + "SanctuaryIslet_01", P(-14f, -3f, 6f), 20f, 1.3f);
            BiomeKit.Islet(ctx, C + "SanctuaryIslet_02", P(15f, -4f, 14f), 140f, 1.3f);
            BiomeKit.Islet(ctx, C + "SanctuaryIslet_03", P(-14f, -5f, 33f), 260f, 1.2f);
            BiomeKit.Islet(ctx, C + "SanctuaryIslet_04", P(14f, -3f, 37f), 80f, 1.4f);

            BiomeKit.Scatter(ctx, new[] { C + "GlowingMushrooms", C + "CrystalShards", C + "Crystal_Accent", C + "Fireflies" }, 14, 0.8f, 1.1f, 1.6f);
            BiomeKit.Fireflies(ctx, P(-4f, 1.2f, -2f), P(4f, 1.2f, 2f), P(-8.5f, 1.2f, 15f), P(9f, 1.4f, 22f), P(-3f, 1.2f, 26f), P(-6f, 1.2f, 36f), P(6f, 1.2f, 42f));

            BiomeKit.EdgeClusters(ctx, new[] { C + "Isle_EdgeCluster_A", C + "Isle_EdgeCluster_B", C + "Isle_EdgeCluster_C" });

            var hud = UIBuilder.BuildStageHud(lib, 3, GameFlow.StageTitles[2], "Break both seals, ring the crystal altar together and step into the violet waygate.", false);
            portal.GetComponent<ExitPortal>().completePanel = hud.completePanel;
            StageKit.Finish(ctx, false);
            BiomeKit.ReportUnused();
            BiomeKit.WriteLog(3);
        }
    }
}
