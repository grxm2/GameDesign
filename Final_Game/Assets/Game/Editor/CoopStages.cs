using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// The three stages, rebuilt around the co-op powers:
    ///   Ember (Height)  Tiny / Normal / Giant   Q / E
    ///   Tide  (Weight)  Feather / Normal / Heavy   , / .
    /// Every gate needs both: neither player can finish a stage alone.
    /// Level space as in StageBuilders: x = screen down-right, z = screen up-right, y = up.
    /// Jump heights used for the layout: Normal 1.5, Tiny 0.9, Giant 3.0, Feather 2.0 (floaty),
    /// Heavy 0.55. Ledges that only a Giant may climb are 2.4 high; terraces nobody may jump to are 3.2.
    /// </summary>
    public static class CoopStages
    {
        static Vector2 V(float x, float z) => new Vector2(x, z);
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        const string Ember = "Ember", Tide = "Tide";

        // =====================================================================================
        // STAGE 1: FLOATING FOREST, learn the two powers
        //  1. Heavy Tide holds the gate plate so Ember can cross to the grove.
        //  2. Tiny Ember slips through the hedge hole and presses a switch: a vine bridge appears for Tide.
        //  3. Giant Ember climbs the summit ledge and calls the wind; Feather Tide rides the updraft up.
        // =====================================================================================
        public static void BuildStage1(Lib lib)
        {
            var theme = new StageTheme { sceneName = GameFlow.StageScenes[0], sky = new Color(0.45f, 0.58f, 0.69f), orthoSize = 9f };
            var ctx = StageKit.Begin(lib, theme, 1);

            StageKit.Island(ctx, "Isle_Meadow", P(0, 0, 0), 8f, 6f, 1101, 4f, new[] { V(-5f, 6f), V(4.5f, 6f) });
            StageKit.Island(ctx, "Isle_Grove", P(0, 0, 19f), 8.5f, 6f, 1102, 4f, new[] { V(-5f, 13.2f), V(4.5f, 13.2f), V(-3f, 25f) });
            StageKit.Island(ctx, "Isle_Summit", P(-5f, 2.4f, 29.4f), 5f, 5f, 1103, 4f, new[] { V(-3f, 24.4f), V(-6.8f, 24.4f) });

            StageKit.SpawnPlayer(ctx, P(-4.5f, 0.55f, -2.5f));
            StageKit.CreateCamera(ctx);
            StageKit.CreateKillZone(ctx);

            // ---- Meadow: the gate wall splits the island; Heavy Tide holds the plate.
            var gate = CoopKit.Gate(ctx, "Gate_Meadow", P(1f, 0, 0), 90f);
            CoopKit.Wall(ctx, "MeadowWall", P(1f, 0, -6.6f), P(1f, 0, 6.6f), 3.2f, Pal.StoneGray,
                new[] { new CoopKit.Gap(6.6f, 3.4f, 3.3f) }, Pal.Moss);
            var plate = CoopKit.HeavyPlate(ctx, "Plate_Gate", P(-2.6f, 0, 2.6f), 3f);
            CoopKit.Link(gate, new PuzzleSensor[] { plate }, false,
                new[] { gate.transform.Find("Open").gameObject }, new[] { gate.transform.Find("Closed").gameObject });

            StageKit.Path(ctx, P(-4.5f, 0, -3.5f), P(-4.5f, 0, 1.5f));
            StageKit.Path(ctx, P(-3.5f, 0, 0f), P(4.5f, 0, 0f));
            StageKit.Path(ctx, P(4.5f, 0, 1f), P(4.5f, 0, 5.2f));
            StageKit.Path(ctx, P(-5f, 0, 2.5f), P(-5f, 0, 5.2f));
            StageKit.RopeBridge(ctx, "Bridge_East", P(4.5f, 0, 5.4f), 0f, 7.8f);
            StageKit.KeepClear(ctx, P(4.5f, 0, 9.3f), 1.5f, 4.5f);
            var vineBridge = StageKit.RopeBridge(ctx, "Bridge_Vine (appears)", P(-5f, 0, 5.4f), 0f, 7.8f);
            StageKit.ClearStatic(vineBridge);
            vineBridge.SetActive(false);
            StageKit.KeepClear(ctx, P(-5f, 0, 9.3f), 1.5f, 4.5f);

            StageKit.Hint(ctx, P(-4.5f, 0, -2.5f), P(6, 2, 4), "Ember changes HEIGHT (Q / E). Tide changes WEIGHT (, / .). Solo? Press Tab to swap.", 7f);
            StageKit.Hint(ctx, P(-2.6f, 0, 2.6f), P(3.5f, 2, 3.5f), "Three iron weights' worth! Tide, turn Heavy (.) and stand on the plate.", 6f);
            StageKit.Hint(ctx, P(3.5f, 0, 0f), P(3, 2, 4), "Ember is through! Now find a way to bring Tide across.", 5f);

            // ---- Grove: hedge with a tiny hole; the switch behind it reveals the vine bridge.
            CoopKit.Wall(ctx, "GroveHedge", P(0, 0, 12.4f), P(0, 0, 25.6f), 2.4f, Pal.Leaf,
                new[] { new CoopKit.Gap(4.1f, 1.0f, 1.1f) }, Pal.LeafLight, 0.9f);
            CoopKit.HoleFrame(ctx, P(0, 0, 16.5f), 90f, 1.0f, 1.1f);
            var sw = StageKit.Place(ctx, "SwitchButton", ctx.puzzle, P(-4.5f, 0, 18.2f), 0f, 1f, "Switch_VineBridge", false);
            Wire.Switch(sw, null, null);
            Wire.ShowHide(sw, "Player", vineBridge, true, false);
            StageKit.KeepClear(ctx, P(-4.5f, 0, 18.2f), 1.2f, 1.2f);

            StageKit.Path(ctx, P(4.5f, 0, 13.6f), P(4.5f, 0, 16.5f));
            StageKit.Path(ctx, P(1.2f, 0, 16.5f), P(3.5f, 0, 16.5f));
            StageKit.Path(ctx, P(-5f, 0, 13.6f), P(-5f, 0, 21.5f));
            StageKit.Path(ctx, P(-4f, 0, 21.5f), P(-3f, 0, 22.2f));
            CoopKit.Checkpoint(ctx, P(4.5f, 0, 14.4f), P(3, 2, 1.6f));
            CoopKit.Checkpoint(ctx, P(-5f, 0, 14.4f), P(3, 2, 1.6f));

            StageKit.Hint(ctx, P(2.2f, 0, 16.5f), P(3, 2, 3), "A tiny hole in the hedge. Ember, shrink down (Q) and squeeze through!", 6f);
            StageKit.Hint(ctx, P(-4.5f, 0, 17.4f), P(3, 2, 3), "This switch drops a vine bridge for Tide.", 5f);

            // ---- Summit: Giant-only ledge, a wind switch, and the Feather updraft.
            CoopKit.Ledge(ctx, "SummitStep", P(-3f, 0, 23.8f), new Vector3(3f, 2.4f, 1.6f), Pal.StoneGray, Pal.Moss);
            var updraft = CoopKit.Updraft(ctx, "Updraft (appears)", P(-6.8f, 0, 22.6f), 5.6f);
            updraft.SetActive(false);
            var windSwitch = StageKit.Place(ctx, "SwitchButton", ctx.puzzle, P(-2.6f, 2.4f, 28.2f), 0f, 1f, "Switch_Wind", false);
            Wire.Switch(windSwitch, null, null);
            Wire.ShowHide(windSwitch, "Player", updraft, true, false);
            StageKit.KeepClear(ctx, P(-2.6f, 2.4f, 28.2f), 1.2f, 1.2f);
            CoopKit.Checkpoint(ctx, P(-4.5f, 2.4f, 26.4f), P(6, 2, 1.6f));
            StageKit.Path(ctx, P(-3f, 2.4f, 25f), P(-3f, 2.4f, 30f));
            StageKit.Path(ctx, P(-4f, 2.4f, 31f), P(-5f, 2.4f, 31f));

            StageKit.Hint(ctx, P(-3f, 0, 21.6f), P(3.5f, 2, 2.4f), "Too high to jump... unless Ember grows into a Giant (E).", 5f);
            StageKit.Hint(ctx, P(-6.8f, 0, 21.4f), P(3, 2, 2.4f), "Nothing here yet. Maybe someone up on the summit can call the wind?", 5f);
            StageKit.Hint(ctx, P(-2.6f, 2.4f, 27.2f), P(3, 2, 2.4f), "Press the wind switch. Tide, turn Feather (,) and ride the updraft!", 6f);

            var portal = StageKit.Place(ctx, "Portal_Green", ctx.puzzle, P(-5f, 2.4f, 32.2f), 0f, 1f, "ExitPortal", false);
            StageKit.KeepClear(ctx, P(-5f, 2.4f, 32.2f), 2.2f, 1.4f);

            // ---- dressing
            StageKit.Place(ctx, "Tree_Broadleaf", ctx.environment, P(-6.6f, 0, -3.6f), 20f);
            StageKit.Place(ctx, "Tree_Tall", ctx.environment, P(-1.6f, 0, -4.8f), 140f, 0.95f);
            StageKit.Place(ctx, "Tree_Round", ctx.environment, P(6.4f, 0, -3.6f), 200f);
            StageKit.Place(ctx, "Tree_Pine", ctx.environment, P(6.6f, 0, 3.5f), 75f, 0.85f);
            StageKit.Place(ctx, "Rock_Menhir", ctx.environment, P(-6.8f, 0, 1.2f), 15f, 0.9f);
            StageKit.Place(ctx, "Signpost", ctx.props, P(-2.8f, 0, -3.8f), 25f);
            StageKit.Place(ctx, "Barrel", ctx.props, P(3.4f, 0, -4.6f), 10f);
            StageKit.Place(ctx, "Crate_Decor", ctx.props, P(4.4f, 0.5f, -4.4f), 22f);
            StageKit.Place(ctx, "Tree_Tall", ctx.environment, P(6.8f, 0, 22f), 60f);
            StageKit.Place(ctx, "Tree_Round", ctx.environment, P(7.2f, 0, 16.6f), 30f, 0.9f);
            StageKit.Place(ctx, "Tree_Broadleaf", ctx.environment, P(3f, 0, 23.6f), 200f, 0.9f);
            StageKit.Place(ctx, "Rock_Boulder", ctx.environment, P(-7.4f, 0, 15.6f), 80f, 0.75f);
            StageKit.Place(ctx, "Tree_Pine", ctx.environment, P(-8.2f, 2.4f, 30.5f), 0f, 0.8f);
            StageKit.Place(ctx, "TreasureChest", ctx.props, P(-2.4f, 2.4f, 32.6f), 200f);
            StageKit.Place(ctx, "CrystalCluster_Green", ctx.environment, P(-8f, 2.4f, 33f), 40f, 0.8f);
            StageKit.DecorIslet(ctx, P(-14f, -3f, 6f), 30f, 1f, ("Tree_Round", P(0, 0, 0), 0f, 0.9f), ("Bush_A", P(1.2f, 0, 0.8f), 0f, 1f));
            StageKit.DecorIslet(ctx, P(13f, -2f, 8f), 120f, 0.9f, ("CrystalCluster_Green", P(0, 0, 0), 0f, 0.9f));
            StageKit.DecorIslet(ctx, P(12f, -4f, 28f), 300f, 1f, ("Tree_Pine", P(0, 0, 0), 0f, 0.8f));
            StageKit.DecorIslet(ctx, P(-15f, -5f, 24f), 200f, 1.1f, ("Rock_Menhir", P(0.3f, 0, 0), 0f, 0.8f));
            StageKit.ScatterFoliage(ctx, 30);

            var hud = UIBuilder.BuildStageHud(lib, 1, GameFlow.StageTitles[0], "Work together to reach the summit portal. Both of you must step in!", false);
            portal.AddComponent<ExitPortal>().completePanel = hud.completePanel;
            StageKit.Finish(ctx);
        }

        // =====================================================================================
        // STAGE 2: ANCIENT RUINS, balance
        //  1. Counterweight lift: Heavy Tide on one platform sends Ember up to the terrace.
        //  2. Tiny Ember enters the vault through a crack; its switch raises a ramp for Tide.
        //  3. Feather Tide crosses the sky-glass, then turns Heavy on the plate to drop
        //     the golden barrier on Ember's stone bridge.
        // =====================================================================================
        public static void BuildStage2(Lib lib)
        {
            var theme = new StageTheme
            {
                sceneName = GameFlow.StageScenes[1],
                sky = new Color(0.5f, 0.55f, 0.63f),
                sunColor = new Color(1f, 0.86f, 0.68f),
                sunIntensity = 1.2f,
                sunEuler = new Vector3(40f, 72f, 0f),
                ambSky = new Color(0.72f, 0.7f, 0.68f),
                ambEquator = new Color(0.58f, 0.54f, 0.48f),
                ambGround = new Color(0.34f, 0.3f, 0.25f),
                orthoSize = 9.5f,
                style = IslandStyle.Ruins,
                grass = new[] { "GrassTuft_Short_Olive", "GrassTuft_Tall_Olive" },
                flowers = new[] { "FlowerPatch_Yellow", "FlowerPatch_Orange", "FlowerPatch_White" },
                bushes = new[] { "Bush_Olive", "Fern_Olive", "Bush_B" },
                rockSuffix = "_Warm",
                tileA = "Tile_Warm", tileB = "Tile_Sand", tileRune = "Tile_Rune",
                islet = "Islet_Ruins",
            };
            var ctx = StageKit.Begin(lib, theme, 2);

            StageKit.Island(ctx, "Ruins_Entry", P(0, 0, 0), 8f, 6f, 1201, 4f, new[] { V(6.2f, 5.37f) });
            StageKit.Island(ctx, "Ruins_Terrace", P(0, 3.2f, 11.8f), 8f, 5.2f, 1202, 4f,
                new[] { V(-2.5f, 6.6f), V(2.5f, 6.6f), V(6.2f, 7.15f), V(-3f, 17f), V(3f, 17f) });
            StageKit.Island(ctx, "Ruins_Sanctum", P(0, 3.2f, 27.4f), 7f, 5f, 1203, 4f, new[] { V(-3f, 22.4f), V(3f, 22.4f) });

            StageKit.SpawnPlayer(ctx, P(0, 0.55f, -3f));
            StageKit.CreateCamera(ctx);
            StageKit.CreateKillZone(ctx);

            // ---- Counterweight lift up to the terrace
            CoopKit.Lift(ctx, "CounterweightLift", P(-2.5f, 0, 5.15f), P(2.5f, 0, 5.15f), 3.2f, new Vector3(2.2f, 0.4f, 2.8f));
            StageKit.Path(ctx, P(0, 0, -4f), P(0, 0, 2.6f));
            StageKit.Path(ctx, P(-2.5f, 0, 2.6f), P(2.5f, 0, 2.6f));
            StageKit.Hint(ctx, P(0, 0, -3f), P(6, 2, 3), "Ember changes HEIGHT (Q / E), Tide changes WEIGHT (, / .). Solo? Tab swaps.", 6f);
            StageKit.Hint(ctx, P(0, 0, 2.6f), P(7, 2, 2), "A counterweight lift! One side rises when the other side is MUCH heavier. Tide, go Heavy on one platform; Ember, ride the other.", 8f);

            // ---- Terrace vault: Tiny crack, switch raises the ramp
            CoopKit.Wall(ctx, "VaultWall", P(-4.6f, 3.2f, 6.2f), P(-4.6f, 3.2f, 17.4f), 2.4f, Pal.StoneWarm,
                new[] { new CoopKit.Gap(5.8f, 1.0f, 1.1f) }, Pal.Gold);
            CoopKit.HoleFrame(ctx, P(-4.6f, 3.2f, 12f), 90f, 1.0f, 1.1f);
            var vaultSwitch = StageKit.Place(ctx, "SwitchButton", ctx.puzzle, P(-6.4f, 3.2f, 11f), 0f, 1f, "Switch_Ramp", false);
            StageKit.KeepClear(ctx, P(-6.4f, 3.2f, 11f), 1.2f, 1.2f);
            var ramp = BuildRamp(ctx, "OldRamp (appears)", P(6.2f, 0, -4.4f), 11.8f, 3.25f, 2.2f);
            ramp.SetActive(false);
            var rimGuard = new GameObject("RampRimGuard (invisible)");
            rimGuard.transform.SetParent(ctx.puzzle, false);
            rimGuard.transform.localPosition = P(6.2f, 0, 5.2f);
            var rg = rimGuard.AddComponent<BoxCollider>();
            rg.center = new Vector3(0, 1.3f, 0); rg.size = new Vector3(3.4f, 2.6f, 0.4f);
            Wire.Switch(vaultSwitch, null, null);
            Wire.ShowHide(vaultSwitch, "Player", ramp, true, false);
            Wire.ShowHide(vaultSwitch, "Player", rimGuard, false, false);
            CoopKit.Checkpoint(ctx, P(0, 3.2f, 8.2f), P(9, 2, 1.6f));
            StageKit.Path(ctx, P(-2.5f, 3.2f, 7.2f), P(-2.5f, 3.2f, 16.6f));
            StageKit.Path(ctx, P(3f, 3.2f, 7.2f), P(3f, 3.2f, 16.6f));
            StageKit.Hint(ctx, P(-3f, 3.2f, 12f), P(2.5f, 2, 3), "A crack in the vault wall. Ember, shrink (Q) to slip inside.", 6f);
            StageKit.Hint(ctx, P(-6.4f, 3.2f, 10f), P(3, 2, 2.5f), "This old switch raises the stone ramp for Tide.", 5f);

            // ---- To the sanctum: sky-glass (Feather only) and a barred stone bridge
            CoopKit.GlassBridge(ctx, "SkyGlass", P(-3f, 3.2f, 16.7f), 6, 1.0f, 2.0f);
            StageKit.StoneBridge(ctx, "StoneBridge", P(3f, 3.2f, 16.6f), 0f, 6.0f, Pal.StoneWarm, Pal.Gold);
            var barrier = StageKit.Place(ctx, "Barrier_Gold", ctx.puzzle, P(3f, 3.2f, 23.2f), 0f, 1f, "Barrier", false);
            var field = barrier.transform.Find("Field").gameObject;
            field.AddComponent<ScrollingUVs>().uvAnimationRate = new Vector2(0f, 0.35f);
            var sanctumPlate = CoopKit.HeavyPlate(ctx, "Plate_Barrier", P(-2.4f, 3.2f, 25.6f), 3f);
            CoopKit.Link(barrier, new PuzzleSensor[] { sanctumPlate }, false, null, new[] { field });
            CoopKit.Checkpoint(ctx, P(0, 3.2f, 24.6f), P(10, 2, 1.6f));
            StageKit.Hint(ctx, P(-3f, 3.2f, 15.6f), P(2.5f, 2, 2), "Sky-glass only holds a Feather. Tide, turn Feather (,) to cross!", 6f);
            StageKit.Hint(ctx, P(3f, 3.2f, 15.6f), P(2.5f, 2, 2), "The golden barrier drops while its plate is weighed down.", 5f);

            var portal = StageKit.Place(ctx, "Portal_Gold", ctx.puzzle, P(0, 3.2f, 29.8f), 0f, 1f, "ExitPortal", false);
            StageKit.KeepClear(ctx, P(0, 3.2f, 29.8f), 2.2f, 1.4f);
            StageKit.Path(ctx, P(0, 3.2f, 24.2f), P(0, 3.2f, 28.4f));

            // ---- dressing
            StageKit.Place(ctx, "Pillar_Intact_Warm", ctx.ruins, P(-6.4f, 0, -3.2f), 15f, 0.9f);
            StageKit.Place(ctx, "Pillar_Broken_Warm", ctx.ruins, P(6.4f, 0, -3.4f), 70f, 0.9f);
            StageKit.Place(ctx, "Tree_Round_Autumn", ctx.environment, P(-6.6f, 0, 2f), 40f, 0.9f);
            StageKit.Place(ctx, "Rock_Boulder_Warm", ctx.environment, P(-3.6f, 0, -4.9f), 30f, 0.6f);
            StageKit.Place(ctx, "Pillar_Intact_Warm", ctx.ruins, P(6.8f, 3.2f, 12.4f), 0f, 0.9f);
            StageKit.Place(ctx, "Tree_Broadleaf_Olive", ctx.environment, P(6.2f, 3.2f, 15.6f), 220f, 0.8f);
            StageKit.Place(ctx, "CrystalCluster_Gold", ctx.environment, P(-7f, 3.2f, 14.5f), 20f, 0.7f);
            StageKit.Place(ctx, "Pillar_Intact_Warm", ctx.ruins, P(-4.6f, 3.2f, 30f), 10f, 0.9f);
            StageKit.Place(ctx, "Pillar_Broken_Warm", ctx.ruins, P(4.6f, 3.2f, 30f), 80f, 0.9f);
            StageKit.Place(ctx, "TreasureChest", ctx.props, P(3.2f, 3.2f, 31f), 190f, 0.9f);
            StageKit.Place(ctx, "Tree_Broadleaf_Olive", ctx.environment, P(5.6f, 3.2f, 26.2f), 300f, 0.75f);
            StageKit.DecorIslet(ctx, P(-14f, -3f, 8f), 20f, 1f, ("Pillar_Broken_Warm", P(0, 0, 0), 30f, 0.8f));
            StageKit.DecorIslet(ctx, P(13f, -2f, 19f), 140f, 1f, ("Tree_Round_Autumn", P(0, 0, 0), 0f, 0.8f));
            StageKit.DecorIslet(ctx, P(-12f, -4f, 28f), 260f, 0.9f, ("Pillar_Intact_Warm", P(0, 0, 0), 0f, 0.7f));
            StageKit.DecorIslet(ctx, P(13f, -5f, 2f), 80f, 1.1f, ("CrystalCluster_Gold", P(0, 0, 0), 0f, 0.8f));
            StageKit.ScatterFoliage(ctx, 24);

            var hud = UIBuilder.BuildStageHud(lib, 2, GameFlow.StageTitles[1], "Lift, vault and sky-glass: bring both travellers to the sanctum portal.", false);
            portal.AddComponent<ExitPortal>().completePanel = hud.completePanel;
            StageKit.Finish(ctx);
        }

        /// <summary>Solid stone ramp (wedge) rising along +z.</summary>
        static GameObject BuildRamp(StageContext ctx, string name, Vector3 levelStart, float length, float height, float width)
        {
            var mb = new MeshBuilder(2290);
            float w = width * 0.5f;
            var pts = new[]
            {
                new Vector3(-w, 0, 0), new Vector3(w, 0, 0),
                new Vector3(-w, 0, length), new Vector3(w, 0, length),
                new Vector3(-w, height, length), new Vector3(w, height, length),
            };
            mb.Hull(pts, mb.FacetedTwo(Pal.Sand, Pal.StoneWarm, 4));
            // stepped trim along the sides so it reads as an old stair-ramp
            for (int i = 0; i < 6; i++)
            {
                float z = (i + 0.5f) * length / 6f;
                float y = height * z / length;
                mb.BevelBox(new Vector3(-w - 0.08f, y * 0.5f, z), new Vector3(0.2f, y + 0.05f, length / 6f - 0.08f), 0.03f, MeshBuilder.Flat(Pal.Gold, 3));
                mb.BevelBox(new Vector3(w + 0.08f, y * 0.5f, z), new Vector3(0.2f, y + 0.05f, length / 6f - 0.08f), 0.03f, MeshBuilder.Flat(Pal.Gold, 3));
            }
            var mesh = AssetIO.SaveMesh(mb.ToMesh("Ramp_S" + ctx.stage), $"{AssetIO.Root}/Models/Stages/Stage{ctx.stage}/Ramp_S{ctx.stage}.asset", false);
            var go = new GameObject(name);
            go.transform.SetParent(ctx.puzzle, false);
            go.transform.localPosition = levelStart;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = ctx.lib.atlas;
            // collider: just the walkable slope (convex wedge)
            var hull = new Mesh { name = "RampCollider" };
            hull.SetVertices(new System.Collections.Generic.List<Vector3>(pts));
            hull.SetTriangles(new[] { 0, 4, 1, 1, 4, 5, 0, 2, 4, 1, 5, 3, 2, 3, 4, 3, 5, 4, 0, 1, 2, 1, 3, 2 }, 0);
            hull.RecalculateNormals();
            var col = go.AddComponent<MeshCollider>();
            col.sharedMesh = AssetIO.SaveMesh(hull, $"{AssetIO.Root}/Models/Stages/Stage{ctx.stage}/RampCollider_S{ctx.stage}.asset", false);
            col.convex = true;
            StageKit.KeepClear(ctx, levelStart + new Vector3(0, 0, length * 0.5f), w + 0.6f, length * 0.5f + 0.4f);
            return go;
        }

        // =====================================================================================
        // STAGE 3: CRYSTAL SANCTUARY, everything together
        //  1. Wind causeway: only Heavy Tide stands firm; Tide's plate on the far side stops the wind for Ember.
        //  2. Two seals: Tiny then Giant Ember takes the garden crystal, Feather Tide rides the updraft to the floating one.
        //  3. Sun altar: Heavy plate + Giant bell at the same time drops the barrier to the final portal.
        // =====================================================================================
        public static void BuildStage3(Lib lib)
        {
            var theme = new StageTheme
            {
                sceneName = GameFlow.StageScenes[2],
                sky = new Color(0.31f, 0.34f, 0.48f),
                sunColor = new Color(0.93f, 0.87f, 1f),
                sunIntensity = 1.05f,
                sunEuler = new Vector3(44f, 55f, 0f),
                ambSky = new Color(0.56f, 0.6f, 0.8f),
                ambEquator = new Color(0.46f, 0.46f, 0.6f),
                ambGround = new Color(0.25f, 0.23f, 0.31f),
                orthoSize = 9.5f,
                style = IslandStyle.Crystal,
                grass = new[] { "GrassTuft_Short_Teal", "GrassTuft_Tall_Teal" },
                flowers = new[] { "FlowerPatch_Purple", "FlowerPatch_Blue", "FlowerPatch_White" },
                bushes = new[] { "Bush_Teal", "Fern_Teal" },
                rockSuffix = "_Cool",
                tileA = "Tile_StoneGray", tileB = "Tile_Stone", tileRune = "Tile_Rune",
                islet = "Islet_Crystal",
            };
            var ctx = StageKit.Begin(lib, theme, 3);

            StageKit.Island(ctx, "Sanctuary_Start", P(0, 0, 0), 6.5f, 5f, 1301, 4f, new[] { V(0, 5f) });
            StageKit.Island(ctx, "Sanctuary_Hub", P(0, 0, 20.2f), 9.5f, 6.9f, 1302, 4f, new[] { V(0, 13.3f), V(0, 27.1f) });
            StageKit.Island(ctx, "Sanctuary_Altar", P(0, 0, 37.2f), 7f, 5f, 1303, 4f, new[] { V(0, 32.2f) });

            StageKit.SpawnPlayer(ctx, P(0, 0.55f, -2.6f));
            StageKit.CreateCamera(ctx);
            StageKit.CreateKillZone(ctx);

            // ---- Wind causeway
            CoopKit.Causeway(ctx, "WindCauseway", P(0, 0, 4.6f), 9.0f, 2.2f, Pal.RuneStone);
            var wind = CoopKit.Wind(ctx, "WindStream", P(0, -0.5f, 9.1f), new Vector3(3.4f, 4.5f, 8.0f), Vector3.right);
            var windPlate = StageKit.Place(ctx, "PressurePlate", ctx.puzzle, P(2.8f, 0, 15.6f), 0f, 1.1f, "Plate_Wind", false);
            Wire.Plate(windPlate, "Player", wind, null);
            StageKit.KeepClear(ctx, P(2.8f, 0, 15.6f), 1.4f, 1.4f);
            StageKit.Path(ctx, P(0, 0, -3.5f), P(0, 0, 4.4f));
            CoopKit.Checkpoint(ctx, P(0, 0, 14.8f), P(6, 2, 1.6f));
            StageKit.Hint(ctx, P(0, 0, -2.6f), P(6, 2, 3), "Ember: HEIGHT (Q / E). Tide: WEIGHT (, / .). Solo? Tab swaps.", 6f);
            StageKit.Hint(ctx, P(0, 0, 3.6f), P(4, 2, 2), "A gale blows across the causeway. Only someone very Heavy can walk through it...", 6f);
            StageKit.Hint(ctx, P(2.8f, 0, 14.4f), P(3, 2, 2.4f), "Stand on the plate to calm the wind so Ember can cross.", 5f);

            // ---- Sanctum gate with two seals
            var gate = CoopKit.Gate(ctx, "Gate_Sanctum", P(0, 0, 24.8f), 0f);
            CoopKit.Wall(ctx, "SanctumWall", P(-10.5f, 0, 24.8f), P(10.5f, 0, 24.8f), 3.2f, Pal.RuneStone,
                new[] { new CoopKit.Gap(10.5f, 3.4f, 3.3f) }, Pal.GrassTeal);
            var sealA = CoopKit.Seal(ctx, gate.transform, "Seal_Garden", new Vector3(-1.45f, 3.5f, -0.35f));
            var sealB = CoopKit.Seal(ctx, gate.transform, "Seal_Sky", new Vector3(1.45f, 3.5f, -0.35f));
            var seals = gate.AddComponent<SealSensor>();
            seals.seals = new[] { sealA, sealB };
            CoopKit.Link(gate, new PuzzleSensor[] { seals }, true,
                new[] { gate.transform.Find("Open").gameObject }, new[] { gate.transform.Find("Closed").gameObject },
                "Both seals are broken. The sanctum gate swings open!", "Ring the sun altar together: Heavy plate and Giant bell at the same time.");
            StageKit.Hint(ctx, P(0, 0, 22.6f), P(4, 2, 2.4f), "Two seals lock the gate. Each of you must fetch a crystal.", 6f);

            // west: crystal garden (Tiny in, Giant up)
            CoopKit.Wall(ctx, "GardenWall", P(-4.2f, 0, 13f), P(-4.2f, 0, 24.8f), 2.4f, Pal.RuneStone,
                new[] { new CoopKit.Gap(4.0f, 1.0f, 1.1f) }, Pal.GrassTeal);
            CoopKit.HoleFrame(ctx, P(-4.2f, 0, 17f), 90f, 1.0f, 1.1f);
            CoopKit.Ledge(ctx, "GardenLedge", P(-7f, 0, 21f), new Vector3(2.6f, 2.4f, 2.6f), Pal.RuneStone, Pal.GrassTeal);
            CoopKit.Crystal(ctx, "RuneCrystal_Purple", P(-7f, 2.4f, 21f), sealA);
            StageKit.Hint(ctx, P(-2.6f, 0, 17f), P(2.6f, 2, 3), "Ember: shrink (Q) to enter the crystal garden, then grow (E) to reach the ledge.", 6f);

            // east: floating crystal over an updraft
            CoopKit.Updraft(ctx, "Updraft", P(6.8f, 0, 17.4f), 7.0f);
            CoopKit.Ledge(ctx, "FloatingRock", P(6.8f, 4.4f, 20.7f), new Vector3(2.8f, 0.6f, 2.8f), Pal.RockCool, Pal.GrassTeal);
            CoopKit.Crystal(ctx, "RuneCrystal_Blue", P(6.8f, 5.0f, 20.9f), sealB);
            StageKit.Hint(ctx, P(6.8f, 0, 16f), P(3, 2, 2.4f), "Tide: turn Feather (,) and ride the updraft to the floating crystal.", 6f);

            // ---- Altar: Heavy plate + Giant bell together
            StageKit.Path(ctx, P(0, 0, 25.6f), P(0, 0, 26.8f));
            StageKit.RopeBridge(ctx, "Bridge_Altar", P(0, 0, 26.9f), 0f, 5.8f);
            StageKit.KeepClear(ctx, P(0, 0, 29.8f), 1.5f, 3.2f);
            var altarPlate = CoopKit.HeavyPlate(ctx, "Plate_Altar", P(-3.2f, 0, 36.4f), 3f);
            var bell = CoopKit.GiantBell(ctx, "GiantBell", P(3.2f, 0, 36.4f), Pal.RuneStone);
            var barrier = StageKit.Place(ctx, "Barrier_Gold", ctx.puzzle, P(0, 0, 39f), 0f, 1f, "Barrier_Final", false);
            var field = barrier.transform.Find("Field").gameObject;
            field.AddComponent<ScrollingUVs>().uvAnimationRate = new Vector2(0f, 0.35f);
            CoopKit.Link(barrier, new PuzzleSensor[] { altarPlate, bell }, true, null, new[] { field },
                "The sun altar rings! The last barrier fades.", "Step into the sanctuary portal together.");
            CoopKit.Wall(ctx, "AltarWallWest", P(-7.6f, 0, 39f), P(-1.95f, 0, 39f), 2.4f, Pal.RuneStone, null, Pal.GrassTeal);
            CoopKit.Wall(ctx, "AltarWallEast", P(1.95f, 0, 39f), P(7.6f, 0, 39f), 2.4f, Pal.RuneStone, null, Pal.GrassTeal);
            CoopKit.Checkpoint(ctx, P(0, 0, 33.6f), P(6, 2, 1.6f));
            StageKit.Hint(ctx, P(0, 0, 34.6f), P(6, 2, 2.4f), "The altar wants both at once: something Heavy on the plate AND a Giant under the bell.", 7f);

            var portal = StageKit.Place(ctx, "Portal_Purple", ctx.puzzle, P(0, 0, 40.8f), 0f, 1f, "ExitPortal", false);
            StageKit.KeepClear(ctx, P(0, 0, 40.8f), 2.2f, 1.4f);

            // ---- dressing
            StageKit.Place(ctx, "Tree_Twisted", ctx.environment, P(-4.6f, 0, -2.6f), 20f, 0.9f);
            StageKit.Place(ctx, "CrystalCluster_Blue", ctx.environment, P(4.4f, 0, -2.2f), 30f, 0.8f);
            StageKit.Place(ctx, "Tree_Broadleaf_Teal", ctx.environment, P(-8.2f, 0, 15f), 60f, 0.85f);
            StageKit.Place(ctx, "CrystalCluster_Purple", ctx.environment, P(-8.4f, 0, 23.6f), 10f, 0.8f);
            StageKit.Place(ctx, "Tree_Tall_Teal", ctx.environment, P(8.6f, 0, 23f), 200f, 0.85f);
            StageKit.Place(ctx, "CrystalCluster_Blue", ctx.environment, P(-6f, 0, 40.6f), 50f, 0.8f);
            StageKit.Place(ctx, "Tree_Twisted", ctx.environment, P(6.2f, 0, 41f), 160f, 0.8f);
            StageKit.DecorIslet(ctx, P(-14f, -3f, 6f), 20f, 1f, ("CrystalCluster_Purple", P(0, 0, 0), 0f, 0.8f));
            StageKit.DecorIslet(ctx, P(14f, -4f, 14f), 140f, 1f, ("Tree_Twisted", P(0, 0, 0), 0f, 0.8f));
            StageKit.DecorIslet(ctx, P(-13f, -5f, 33f), 260f, 0.9f, ("CrystalCluster_Blue", P(0, 0, 0), 0f, 0.7f));
            StageKit.DecorIslet(ctx, P(13f, -3f, 36f), 80f, 1.1f, ("Tree_Broadleaf_Teal", P(0, 0, 0), 0f, 0.8f));
            StageKit.ScatterFoliage(ctx, 24);

            var hud = UIBuilder.BuildStageHud(lib, 3, GameFlow.StageTitles[2], "Calm the wind, break both seals, then ring the sun altar together.", true);
            portal.AddComponent<ExitPortal>().completePanel = hud.completePanel;
            StageKit.Finish(ctx);
        }
    }
}
