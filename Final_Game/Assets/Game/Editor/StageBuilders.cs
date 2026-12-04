using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Level layouts for the three stages and the main menu. All coordinates are "level space"
    /// (x = screen down-right, z = screen up-right, y = up; island tops at y = 0 unless noted).
    /// </summary>
    public static class StageBuilders
    {
        static Vector2 V(float x, float z) => new Vector2(x, z);
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        // =====================================================================================
        // STAGE 1 — FLOATING FOREST
        // Mechanic introduced: push a crate onto a pressure plate (HitAndShowHide opens the gate
        // while the plate is held, HitAndPlayAnimation presses the plate) and reach the portal.
        // =====================================================================================
        public static void BuildStage1(Lib lib)
        {
            var theme = new StageTheme
            {
                sceneName = GameFlow.StageScenes[0],
                sky = new Color(0.45f, 0.58f, 0.69f),
                orthoSize = 8.5f,
            };
            var ctx = StageKit.Begin(lib, theme, 1);

            // --- islands & bridge
            StageKit.Island(ctx, "Isle_Meadow", P(0, 0, 0), 6f, 5.5f, 1101, 3.2f, new[] { V(0, 5.6f) });
            StageKit.Island(ctx, "Isle_Grove", P(0, 0, 19), 7f, 7f, 1102, 3.4f, new[] { V(0, 12f) });
            StageKit.RopeBridge(ctx, "RopeBridge_MeadowToGrove", P(0, 0, 5.0f), 0f, 7.4f);
            StageKit.KeepClear(ctx, P(0, 0, 8.7f), 1.5f, 4f);

            var player = StageKit.SpawnPlayer(ctx, P(0, 0.55f, -2.6f));
            StageKit.CreateCamera(ctx);
            StageKit.CreateKillZone(ctx);

            // --- island A: meadow start area
            StageKit.Path(ctx, P(0, 0, -3.5f), P(0, 0, 4.8f));
            StageKit.Place(ctx, "Signpost", ctx.props, P(1.7f, 0, -2.9f), 25f);
            var shrine = StageKit.Place(ctx, "OrbShrine", ctx.ruins, P(3.7f, 0, 1.0f), -20f, 0.75f, null, false);
            StageKit.MakeStatic(shrine);
            StageKit.KeepClear(ctx, P(3.7f, 0, 1.0f), 1.8f, 1.8f);
            StageKit.Place(ctx, "Archway", ctx.ruins, P(-3.6f, 0, 0.2f), 90f, 0.8f);
            StageKit.KeepClear(ctx, P(-3.6f, 0, 0.2f), 0.8f, 1.8f);
            StageKit.Place(ctx, "Tree_Broadleaf", ctx.environment, P(-4.4f, 0, -3.3f), 20f);
            StageKit.Place(ctx, "Tree_Tall", ctx.environment, P(4.6f, 0, -3.5f), 140f, 0.95f);
            StageKit.Place(ctx, "Tree_Round", ctx.environment, P(-4.5f, 0, 3.5f), 200f);
            StageKit.Place(ctx, "Tree_Pine", ctx.environment, P(2.8f, 0, 4.4f), 75f, 0.85f);
            StageKit.Place(ctx, "Rock_Menhir", ctx.environment, P(-2.3f, 0, -4.4f), 15f, 0.9f);
            StageKit.Place(ctx, "Rock_Cluster", ctx.environment, P(-5.3f, 0, 0.9f), 50f, 0.8f);
            StageKit.Place(ctx, "Rock_Boulder", ctx.environment, P(5.4f, 0, -1.4f), 120f, 0.7f);
            StageKit.Place(ctx, "Barrel", ctx.props, P(2.9f, 0, -4.5f), 10f);
            StageKit.Place(ctx, "Crate_Decor", ctx.props, P(3.9f, 0.5f, -4.4f), 22f);
            StageKit.FenceLine(ctx, P(-1.6f, 0, 2.6f), P(-1.6f, 0, 5.0f));
            StageKit.FenceLine(ctx, P(1.6f, 0, 2.6f), P(1.6f, 0, 5.0f));
            StageKit.Hint(ctx, P(0, 0, -2.6f), P(6, 2, 4), "Cross the rope bridge to the grove.");

            // --- island B: grove with the gate puzzle
            StageKit.Path(ctx, P(0, 0, 12.6f), P(0, 0, 19.4f));
            StageKit.Path(ctx, P(0, 0, 21.6f), P(0, 0, 23.0f));
            // dividing wall: ruin wall + fences with the gate in the middle
            StageKit.Place(ctx, "RuinWall", ctx.ruins, P(-2.75f, 0, 20.5f), 0f);
            StageKit.Place(ctx, "RuinWall", ctx.ruins, P(-4.75f, 0, 20.5f), 0f);
            StageKit.FenceLine(ctx, P(-5.75f, 0, 20.5f), P(-7.1f, 0, 20.5f));
            StageKit.FenceLine(ctx, P(1.75f, 0, 20.5f), P(7.1f, 0, 20.5f));
            var gate = StageKit.Place(ctx, "Gate", ctx.puzzle, P(0, 0, 20.5f), 0f, 1f, "Gate", false);
            StageKit.KeepClear(ctx, P(0, 0, 20.5f), 7.5f, 0.8f);

            var crate = StageKit.Place(ctx, "RuneBall", ctx.puzzle, P(3.2f, 0.5f, 14.6f), 0f, 1f, "RuneBall", false);
            var plate = StageKit.Place(ctx, "PressurePlate", ctx.puzzle, P(3.2f, 0, 18.0f), 0f, 1f, "PressurePlate_Gate", false);
            Wire.Plate(plate, "RuneBall", gate.transform.Find("Closed").gameObject, gate.transform.Find("Open").gameObject);
            StageKit.AddCrateRespawn(ctx, crate);
            StageKit.KeepClear(ctx, P(3.2f, 0, 16.2f), 2.2f, 3.4f);

            var portal = StageKit.Place(ctx, "Portal_Green", ctx.puzzle, P(0, 0, 24.3f), 0f, 1f, "ExitPortal", false);
            StageKit.KeepClear(ctx, P(0, 0, 24.3f), 2.2f, 1.2f);

            StageKit.Hint(ctx, P(2.2f, 0, 15.2f), P(6, 2, 4.5f), "Push the rune ball into the marked socket to open the grove gate.");
            StageKit.Hint(ctx, P(0, 0, 19.2f), P(4, 2, 1.6f), "The socket holds the rune ball in place. Walk through the open gate.", 5f, false);

            StageKit.Place(ctx, "Tree_Tall", ctx.environment, P(-5.1f, 0, 24.4f), 60f);
            StageKit.Place(ctx, "Tree_Broadleaf", ctx.environment, P(5.2f, 0, 23.8f), 200f, 0.95f);
            StageKit.Place(ctx, "Tree_Round", ctx.environment, P(-5.5f, 0, 17.4f), 30f, 0.9f);
            StageKit.Place(ctx, "Tree_Pine", ctx.environment, P(6.1f, 0, 16.6f), 0f, 0.8f);
            StageKit.Place(ctx, "TreasureChest", ctx.props, P(-3.2f, 0, 25.2f), 170f);
            StageKit.Place(ctx, "Pillar_Broken", ctx.ruins, P(3.4f, 0, 25.4f), 30f, 0.85f);
            StageKit.Place(ctx, "CrystalCluster_Green", ctx.environment, P(5.9f, 0, 21.6f), 40f, 0.8f);
            StageKit.Place(ctx, "Barrel", ctx.props, P(-5.2f, 0, 13.6f), 0f);
            StageKit.Place(ctx, "Barrel", ctx.props, P(-4.3f, 0, 13.1f), 70f, 0.9f);
            StageKit.Place(ctx, "Crate_Decor", ctx.props, P(-5.6f, 0.5f, 14.9f), 12f);
            StageKit.Place(ctx, "Rock_Boulder", ctx.environment, P(6.0f, 0, 13.8f), 80f, 0.75f);
            StageKit.Place(ctx, "Rock_Small", ctx.environment, P(-1.6f, 0, 23.6f), 10f);
            StageKit.Place(ctx, "Rock_Flat", ctx.environment, P(1.8f, 0, 25.8f), 200f, 0.7f);

            // --- decorative islets
            StageKit.DecorIslet(ctx, P(-12f, -3f, 6f), 30f, 1f, ("Tree_Round", P(0, 0, 0), 0f, 0.9f), ("Bush_A", P(1.2f, 0, 0.8f), 0f, 1f));
            StageKit.DecorIslet(ctx, P(11f, -2f, 8f), 120f, 0.9f, ("CrystalCluster_Green", P(0, 0, 0), 0f, 0.9f), ("Rock_Small", P(-1f, 0, 0.6f), 0f, 1f));
            StageKit.DecorIslet(ctx, P(-11f, -5f, 23f), 200f, 1.1f, ("Rock_Menhir", P(0.3f, 0, 0), 0f, 0.8f), ("Fern", P(-0.9f, 0, -0.6f), 0f, 1f));
            StageKit.DecorIslet(ctx, P(12f, -4f, 27f), 300f, 1f, ("Tree_Pine", P(0, 0, 0), 0f, 0.8f));
            StageKit.DecorIslet(ctx, P(6f, -6f, -10f), 10f, 0.8f, ("Bush_B", P(0, 0, 0), 0f, 1f));

            StageKit.ScatterFoliage(ctx, 34);

            var hud = UIBuilder.BuildStageHud(lib, 1, GameFlow.StageTitles[0], "Open the gate and step into the portal.", false);
            Wire.ShowHide(portal, "Player", hud.completePanel, true, false);

            // --- solution path used by the automated playtest
            StageKit.Waypoint(ctx, "WP_BridgeStart", P(0, 0, 4.0f));
            StageKit.Waypoint(ctx, "WP_BridgeEnd", P(0, 0, 13.2f));
            StageKit.Waypoint(ctx, "WP_BehindCrate", P(3.2f, 0, 13.1f));
            StageKit.Waypoint(ctx, "WP_AfterPush", P(1.6f, 0, 16.2f));
            StageKit.Waypoint(ctx, "WP_GateFront", P(0, 0, 19.0f));
            StageKit.Waypoint(ctx, "WP_GateBack", P(0, 0, 22.0f));
            StageKit.Waypoint(ctx, "WP_Portal", P(0, 0, 24.3f));

            StageKit.Finish(ctx);
        }

        // =====================================================================================
        // STAGE 2 — ANCIENT RUINS
        // New mechanics: a floor switch raises a stone bridge (HitAndPlayAnimation) and a button
        // makes a dispenser drop crates (HitAndClone). A cloned crate on the plate lowers the
        // golden barrier (HitAndShowHide); a ramp leads up to the portal.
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
                orthoSize = 9f,
                style = IslandStyle.Ruins,
                grass = new[] { "GrassTuft_Short_Olive", "GrassTuft_Tall_Olive" },
                flowers = new[] { "FlowerPatch_Yellow", "FlowerPatch_Orange", "FlowerPatch_White" },
                bushes = new[] { "Bush_Olive", "Fern_Olive", "Bush_B" },
                rockSuffix = "_Warm",
                tileA = "Tile_Warm", tileB = "Tile_Sand", tileRune = "Tile_Rune",
                islet = "Islet_Ruins",
            };
            var ctx = StageKit.Begin(lib, theme, 2);

            StageKit.Island(ctx, "Ruins_Entry", P(0, 0, 0), 5f, 5f, 1201, 3.0f, new[] { V(0, 5f) });
            StageKit.Island(ctx, "Ruins_Court", P(0, 0, 17), 6.5f, 6f, 1202, 3.3f, new[] { V(0, 11f), V(0, 23f) });
            StageKit.Island(ctx, "Ruins_Sanctum", P(0, 1f, 32f), 5f, 4.5f, 1203, 3.1f, new[] { V(0, 27.5f) });

            StageKit.SpawnPlayer(ctx, P(0, 0.55f, -2.5f));
            StageKit.CreateCamera(ctx);
            var kill = StageKit.CreateKillZone(ctx);

            // --- entry island: switch raises the bridge
            StageKit.Path(ctx, P(0, 0, -3.2f), P(0, 0, 4.6f), 2, 0.12f);
            var bridgeAnim = StageKit.RisingBridge(ctx, "RisingBridge", P(0, 0, 4.6f), 0f, 7.0f, Pal.StoneWarm, Pal.Gold);
            var sw = StageKit.Place(ctx, "SwitchButton", ctx.puzzle, P(-2.6f, 0, 1.5f), 0f, 1f, "Switch_Bridge", false);
            Wire.Switch(sw, bridgeAnim, "Bridge_Rise");
            StageKit.KeepClear(ctx, P(-2.6f, 0, 1.5f), 1.2f, 1.2f);
            StageKit.KeepClear(ctx, P(0, 0, 8f), 1.6f, 4f);
            StageKit.Place(ctx, "Archway_Warm", ctx.ruins, P(0, 0, 3.7f), 0f, 0.95f);
            StageKit.Place(ctx, "Pillar_Intact_Warm", ctx.ruins, P(3.4f, 0, -3.0f), 15f, 0.9f);
            StageKit.Place(ctx, "Pillar_Broken_Warm", ctx.ruins, P(-3.5f, 0, -3.2f), 70f, 0.9f);
            StageKit.Place(ctx, "Tree_Round_Autumn", ctx.environment, P(3.6f, 0, 2.2f), 40f, 0.9f);
            StageKit.Place(ctx, "Tree_Broadleaf_Olive", ctx.environment, P(-3.9f, 0, -0.9f), 160f, 0.85f);
            StageKit.Place(ctx, "Rock_Boulder_Warm", ctx.environment, P(4.1f, 0, -0.6f), 30f, 0.6f);
            StageKit.Hint(ctx, P(0, 0, -2.5f), P(6, 2, 3.5f), "Ancient switches wake the old mechanisms. Step onto the glowing switch.");
            StageKit.Hint(ctx, P(0, 0, 3.4f), P(3, 2, 1.5f), "The bridge rises from the clouds when the switch is pressed.", 4f, false);

            // --- court island: dispenser, plate, barrier
            StageKit.Path(ctx, P(0, 0, 11.6f), P(0, 0, 22.2f), 2, 0.18f);
            var disp = StageKit.Place(ctx, "CrateDispenser", ctx.puzzle, P(-4.6f, 0, 15.5f), -90f, 1f, "CrateDispenser", false);
            StageKit.KeepClear(ctx, P(-4.2f, 0, 15.5f), 1.5f, 1.5f);
            var button = StageKit.Place(ctx, "SwitchButton", ctx.puzzle, P(-3.2f, 0, 12.7f), 0f, 1f, "Switch_Dispenser", false);
            Wire.Switch(button, null, null);
            Wire.Clone(button, "Player", lib["Crate"].transform, disp.transform.Find("SpawnPoint"), ctx.dynamic);
            button.GetComponent<HitAndClone>().maxActiveClones = 1;
            var plate = StageKit.Place(ctx, "PressurePlate", ctx.puzzle, P(-3.2f, 0, 20.3f), 0f, 1f, "PressurePlate_Barrier", false);
            var barrier = StageKit.Place(ctx, "Barrier_Gold", ctx.puzzle, P(0, 0, 22.7f), 0f, 1f, "Barrier", false);
            Wire.Plate(plate, "Crate(Clone)", barrier.transform.Find("Field").gameObject, null);
            Wire.DestroyIncoming(kill, "Crate(Clone)");
            StageKit.KeepClear(ctx, P(-3.2f, 0, 16.5f), 1.6f, 5f);
            StageKit.KeepClear(ctx, P(0, 0, 22.7f), 2.4f, 0.8f);
            StageKit.Hint(ctx, P(-1.6f, 0, 12.6f), P(5, 2, 2.5f), "The button calls a crate from the dispenser. Push it onto the golden plate.");
            StageKit.Hint(ctx, P(0, 0, 21.4f), P(4, 2, 1.6f), "The golden barrier fades only while the plate is weighed down.", 5f, false);

            StageKit.Place(ctx, "Pillar_Intact_Warm", ctx.ruins, P(5.0f, 0, 12.6f), 0f);
            StageKit.Place(ctx, "Pillar_Broken_Warm", ctx.ruins, P(5.3f, 0, 16.8f), 110f);
            StageKit.Place(ctx, "Pillar_Intact_Warm", ctx.ruins, P(4.9f, 0, 21.0f), 45f);
            StageKit.Place(ctx, "RuinWall_Warm", ctx.ruins, P(3.0f, 0, 22.5f), 0f);
            StageKit.Place(ctx, "RuinWall_Warm", ctx.ruins, P(-3.0f, 0, 22.6f), 180f);
            StageKit.Place(ctx, "Tree_Round_Autumn", ctx.environment, P(-5.4f, 0, 19.6f), 10f, 0.85f);
            StageKit.Place(ctx, "Tree_Broadleaf_Olive", ctx.environment, P(5.6f, 0, 19.0f), 220f, 0.8f);
            StageKit.Place(ctx, "CrystalCluster_Gold", ctx.environment, P(2.6f, 0, 18.8f), 20f, 0.7f);
            StageKit.Place(ctx, "Barrel", ctx.props, P(-5.4f, 0, 12.6f), 30f);
            StageKit.Place(ctx, "Crate_Decor", ctx.props, P(-5.9f, 0.5f, 13.7f), 8f, 0.9f);
            StageKit.Place(ctx, "Rock_Flat_Warm", ctx.environment, P(3.5f, 0, 14.5f), 50f, 0.6f);

            // --- ramp to the sanctum and the exit portal
            StageKit.Place(ctx, "Ramp_Stone", ctx.puzzle, P(0, 0, 23.2f), 0f, 1f, "Ramp", true);
            StageKit.KeepClear(ctx, P(0, 0, 25.7f), 1.6f, 2.6f);
            StageKit.Path(ctx, P(0, 1f, 28.6f), P(0, 1f, 33f), 2, 0.1f);
            var portal = StageKit.Place(ctx, "Portal_Gold", ctx.puzzle, P(0, 1f, 34.4f), 0f, 1f, "ExitPortal", false);
            StageKit.KeepClear(ctx, P(0, 1f, 34.4f), 2.2f, 1.2f);
            StageKit.Place(ctx, "Pillar_Intact_Warm", ctx.ruins, P(-3.3f, 1f, 30.0f), 10f, 0.9f);
            StageKit.Place(ctx, "Pillar_Intact_Warm", ctx.ruins, P(3.3f, 1f, 30.0f), 80f, 0.9f);
            StageKit.Place(ctx, "Pillar_Broken_Warm", ctx.ruins, P(-3.4f, 1f, 34.4f), 200f, 0.9f);
            StageKit.Place(ctx, "Pillar_Intact_Warm", ctx.ruins, P(3.4f, 1f, 34.3f), 150f, 0.9f);
            StageKit.Place(ctx, "CrystalCluster_Gold", ctx.environment, P(-2.2f, 1f, 35.6f), 60f, 0.7f);
            StageKit.Place(ctx, "TreasureChest", ctx.props, P(2.4f, 1f, 35.7f), 190f, 0.9f);
            StageKit.Place(ctx, "Tree_Broadleaf_Olive", ctx.environment, P(-4.2f, 1f, 32.6f), 300f, 0.75f);

            StageKit.DecorIslet(ctx, P(-11f, -3f, 8f), 20f, 1f, ("Pillar_Broken_Warm", P(0, 0, 0), 30f, 0.8f), ("Bush_Olive", P(1.1f, 0, 0.7f), 0f, 1f));
            StageKit.DecorIslet(ctx, P(10f, -2f, 19f), 140f, 1f, ("Tree_Round_Autumn", P(0, 0, 0), 0f, 0.8f));
            StageKit.DecorIslet(ctx, P(-10f, -4f, 28f), 260f, 0.9f, ("Pillar_Intact_Warm", P(0, 0, 0), 0f, 0.7f));
            StageKit.DecorIslet(ctx, P(11f, -5f, 3f), 80f, 1.1f, ("CrystalCluster_Gold", P(0, 0, 0), 0f, 0.8f), ("Rock_Small_Warm", P(-0.9f, 0, 0.5f), 0f, 1f));
            StageKit.DecorIslet(ctx, P(9f, -3f, 36f), 330f, 0.8f, ("Bush_Olive", P(0, 0, 0), 0f, 1f));

            StageKit.ScatterFoliage(ctx, 28);

            var hud = UIBuilder.BuildStageHud(lib, 2, GameFlow.StageTitles[1], "Raise the bridge, summon a crate and lower the golden barrier.", false);
            Wire.ShowHide(portal, "Player", hud.completePanel, true, false);

            StageKit.Waypoint(ctx, "WP_Switch", P(-2.6f, 0, 1.5f));
            StageKit.Waypoint(ctx, "WP_BridgeStart", P(0, 0, 3.6f));
            StageKit.Waypoint(ctx, "WP_BridgeEnd", P(0, 0, 12.0f));
            StageKit.Waypoint(ctx, "WP_DispenserButton", P(-3.2f, 0, 12.7f));
            StageKit.Waypoint(ctx, "WP_BehindCrate", P(-3.2f, 0, 13.9f));
            StageKit.Waypoint(ctx, "WP_AfterPush", P(-1.6f, 0, 18.6f));
            StageKit.Waypoint(ctx, "WP_BarrierFront", P(0, 0, 21.5f));
            StageKit.Waypoint(ctx, "WP_RampBottom", P(0, 0, 23.8f));
            StageKit.Waypoint(ctx, "WP_RampTop", P(0, 1f, 29.0f));
            StageKit.Waypoint(ctx, "WP_Portal", P(0, 1f, 34.4f));

            StageKit.Finish(ctx);
        }

        // =====================================================================================
        // STAGE 3 — CRYSTAL SANCTUARY
        // Combines everything: switch + rising bridge (west crystal), crate + plate + gate (east
        // crystal), a jump onto a plinth (third crystal). Each crystal pickup uses the instructor's
        // HitAndDestroy to destroy one rune seal on the sanctuary bridge; the final portal shows
        // the game-complete screen.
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

            StageKit.Island(ctx, "Sanctuary_Hub", P(0, 0, 0), 8f, 7f, 1301, 3.3f, new[] { V(-8f, 0), V(8f, 0), V(0, 7f) });
            StageKit.Island(ctx, "Isle_West", P(-16.5f, 0, 0), 3.5f, 3.5f, 1302, 2.8f, new[] { V(-13f, 0) });
            StageKit.Island(ctx, "Isle_East", P(17.5f, 0, 0), 4.5f, 4.5f, 1303, 3.3f, new[] { V(13f, 0) });
            StageKit.Island(ctx, "Sanctuary_Temple", P(0, 0, 16.5f), 6f, 5f, 1304, 3.2f, new[] { V(0, 11.5f) });

            StageKit.SpawnPlayer(ctx, P(0, 0.55f, -4.2f));
            StageKit.CreateCamera(ctx);
            StageKit.CreateKillZone(ctx);

            // --- hub
            StageKit.Path(ctx, P(0, 0, -5.2f), P(0, 0, 6.4f));
            StageKit.Path(ctx, P(-7.4f, 0, 0), P(-1.5f, 0, 0));
            StageKit.Path(ctx, P(1.5f, 0, 0), P(7.4f, 0, 0));
            StageKit.Hint(ctx, P(0, 0, -4.2f), P(6, 2, 3), "Three rune crystals keep the sanctuary sealed. Collect them all!", 7f);

            // west: switch raises the bridge
            var westBridge = StageKit.RisingBridge(ctx, "RisingBridge_West", P(-7.4f, 0, 0), -90f, 6.0f, Pal.RuneStone, Pal.StoneGray);
            var sw = StageKit.Place(ctx, "SwitchButton", ctx.puzzle, P(-5.4f, 0, -3.0f), 0f, 1f, "Switch_WestBridge", false);
            Wire.Switch(sw, westBridge, "Bridge_Rise");
            StageKit.KeepClear(ctx, P(-5.4f, 0, -3.0f), 1.2f, 1.2f);
            StageKit.Hint(ctx, P(-5.4f, 0, -1.2f), P(3, 2, 2), "This switch raises the western bridge.", 4f);

            // plinth (jump)
            StageKit.Place(ctx, "Plinth_Rune", ctx.puzzle, P(4.6f, 0, 3.9f), 0f, 1f, "Plinth", true);
            StageKit.KeepClear(ctx, P(4.6f, 0, 3.4f), 2.2f, 2.8f);
            var crystalJump = StageKit.Place(ctx, "RuneCrystal_Green", ctx.puzzle, P(4.6f, 1.1f, 3.9f), 0f, 1f, "RuneCrystal_Plinth", false);
            StageKit.Hint(ctx, P(4.6f, 0, 1.4f), P(3.5f, 2, 1.6f), "Press Space to jump onto the ancient plinth.", 5f, false);

            StageKit.Place(ctx, "Tree_Twisted", ctx.environment, P(-6.0f, 0, 4.4f), 30f);
            StageKit.Place(ctx, "Tree_Broadleaf_Teal", ctx.environment, P(6.3f, 0, -4.4f), 160f, 0.9f);
            StageKit.Place(ctx, "Tree_Tall_Teal", ctx.environment, P(-2.9f, 0, -5.4f), 250f, 0.8f);
            StageKit.Place(ctx, "CrystalCluster_Purple", ctx.environment, P(-6.8f, 0, -3.4f), 20f, 0.9f);
            StageKit.Place(ctx, "CrystalCluster_Blue", ctx.environment, P(2.8f, 0, -5.4f), 200f, 0.8f);
            StageKit.Place(ctx, "CrystalCluster_Small_Purple", ctx.environment, P(-2.6f, 0, 5.4f), 0f, 1f);
            StageKit.Place(ctx, "Pillar_Intact_Rune", ctx.ruins, P(-2.4f, 0, 3.0f), 0f, 0.85f);
            StageKit.Place(ctx, "Pillar_Broken_Rune", ctx.ruins, P(2.4f, 0, -2.6f), 45f, 0.85f);
            StageKit.Place(ctx, "Pillar_Intact_Rune", ctx.ruins, P(-2.4f, 0, -2.6f), 15f, 0.85f);
            StageKit.Place(ctx, "Rock_Cluster_Cool", ctx.environment, P(6.6f, 0, 2.0f), 70f, 0.6f);

            // north: seals on the sanctuary bridge
            StageKit.StoneBridge(ctx, "Bridge_Sanctuary", P(0, 0, 6.6f), 0f, 5.2f, Pal.RuneStone, Pal.StoneGray);
            var seals = new GameObject[3];
            for (int i = 0; i < 3; i++)
                seals[i] = StageKit.Place(ctx, "RuneSeal", ctx.puzzle, P(0, 0, 7.7f + i * 1.25f), 0f, 0.92f, "RuneSeal_" + (i + 1), false);

            // west islet with the blue crystal
            var crystalWest = StageKit.Place(ctx, "RuneCrystal_Blue", ctx.puzzle, P(-17.2f, 0, 0), 0f, 1f, "RuneCrystal_West", false);
            StageKit.KeepClear(ctx, P(-15.5f, 0, 0), 2.6f, 1.4f);
            StageKit.Place(ctx, "CrystalCluster_Blue", ctx.environment, P(-18.6f, 0, 1.8f), 40f, 0.8f);
            StageKit.Place(ctx, "Pillar_Broken_Rune", ctx.ruins, P(-18.4f, 0, -1.9f), 100f, 0.7f);
            StageKit.Place(ctx, "Rock_Boulder_Cool", ctx.environment, P(-15.4f, 0, 2.5f), 0f, 0.55f);

            // east islet: crate, plate and gated shrine with the purple crystal
            StageKit.RopeBridge(ctx, "RopeBridge_East", P(7.4f, 0, 0), 90f, 6.0f);
            StageKit.FenceLine(ctx, P(13.0f, 0, 1.6f), P(15.75f, 0, 1.6f));
            StageKit.FenceLine(ctx, P(19.25f, 0, 1.6f), P(22.1f, 0, 1.6f));
            var gate = StageKit.Place(ctx, "Gate", ctx.puzzle, P(17.5f, 0, 1.6f), 0f, 1f, "Gate", false);
            var crate = StageKit.Place(ctx, "Crate", ctx.puzzle, P(15.2f, 0.5f, -2.2f), 0f, 1f, "Crate", false);
            var plate = StageKit.Place(ctx, "PressurePlate", ctx.puzzle, P(20.0f, 0, -2.2f), 0f, 1f, "PressurePlate_Gate", false);
            Wire.Plate(plate, "Crate", gate.transform.Find("Closed").gameObject, gate.transform.Find("Open").gameObject);
            StageKit.AddCrateRespawn(ctx, crate);
            var crystalEast = StageKit.Place(ctx, "RuneCrystal_Purple", ctx.puzzle, P(17.5f, 0, 3.3f), 0f, 1f, "RuneCrystal_East", false);
            StageKit.KeepClear(ctx, P(17.5f, 0, -1.0f), 4.5f, 2.2f);
            StageKit.KeepClear(ctx, P(17.5f, 0, 3.0f), 1.5f, 1.4f);
            StageKit.Place(ctx, "CrystalCluster_Small_Purple", ctx.environment, P(15.6f, 0, 3.6f), 0f, 1f);
            StageKit.Place(ctx, "CrystalCluster_Small_Blue", ctx.environment, P(19.4f, 0, 3.5f), 90f, 1f);
            StageKit.Hint(ctx, P(14.2f, 0, -0.8f), P(2.6f, 2, 3.4f), "Push the crate onto the plate to open the shrine gate.", 5f);

            // temple: final portal
            StageKit.Path(ctx, P(0, 0, 11.8f), P(0, 0, 17.4f));
            var portal = StageKit.Place(ctx, "Portal_Purple", ctx.puzzle, P(0, 0, 18.8f), 0f, 1f, "FinalPortal", false);
            StageKit.KeepClear(ctx, P(0, 0, 18.8f), 2.2f, 1.2f);
            StageKit.Place(ctx, "Archway_Rune", ctx.ruins, P(0, 0, 13.0f), 0f, 1f);
            StageKit.Place(ctx, "Pillar_Intact_Rune", ctx.ruins, P(-3.6f, 0, 14.2f), 0f, 0.9f);
            StageKit.Place(ctx, "Pillar_Intact_Rune", ctx.ruins, P(3.6f, 0, 14.2f), 30f, 0.9f);
            StageKit.Place(ctx, "Pillar_Intact_Rune", ctx.ruins, P(-3.4f, 0, 18.4f), 60f, 0.9f);
            StageKit.Place(ctx, "Pillar_Broken_Rune", ctx.ruins, P(3.4f, 0, 18.6f), 120f, 0.9f);
            StageKit.Place(ctx, "CrystalCluster_Purple", ctx.environment, P(-4.8f, 0, 16.4f), 10f, 1f);
            StageKit.Place(ctx, "CrystalCluster_Blue", ctx.environment, P(4.9f, 0, 16.2f), 80f, 1f);
            StageKit.Place(ctx, "Tree_Twisted", ctx.environment, P(-3.8f, 0, 20.4f), 200f, 0.85f);
            StageKit.Place(ctx, "OrbShrine", ctx.ruins, P(3.9f, 0, 20.2f), 200f, 0.55f, null, false);

            StageKit.DecorIslet(ctx, P(-10f, -3f, 12f), 0f, 1f, ("CrystalCluster_Purple", P(0, 0, 0), 0f, 0.9f));
            StageKit.DecorIslet(ctx, P(11f, -4f, 13f), 90f, 1.1f, ("Tree_Twisted", P(0, 0, 0), 0f, 0.7f), ("CrystalCluster_Small_Blue", P(1f, 0, 0.6f), 0f, 1f));
            StageKit.DecorIslet(ctx, P(-11f, -5f, -10f), 200f, 0.9f, ("CrystalCluster_Blue", P(0, 0, 0), 0f, 0.8f));
            StageKit.DecorIslet(ctx, P(12f, -3f, -10f), 300f, 1f, ("Pillar_Broken_Rune", P(0, 0, 0), 0f, 0.7f), ("CrystalCluster_Small_Purple", P(0.9f, 0, -0.5f), 0f, 1f));
            StageKit.DecorIslet(ctx, P(-22f, -4f, 8f), 45f, 0.8f, ("CrystalCluster_Green", P(0, 0, 0), 0f, 0.8f));
            StageKit.DecorIslet(ctx, P(23f, -5f, 9f), 130f, 0.9f, ("Bush_Teal", P(0, 0, 0), 0f, 1f));

            StageKit.ScatterFoliage(ctx, 26);

            // wiring: each crystal destroys one seal and itself
            var crystals = new[] { crystalWest, crystalEast, crystalJump };
            for (int i = 0; i < crystals.Length; i++)
            {
                Wire.DestroyTarget(crystals[i], "Player", seals[i]);
                Wire.DestroyTarget(crystals[i], "Player", crystals[i]);
            }
            var hud = UIBuilder.BuildStageHud(lib, 3, GameFlow.StageTitles[2], "Collect the rune crystals to break the seals: 0/3", true);
            var objective = hud.hud.gameObject.AddComponent<CrystalObjective>();
            objective.crystals = crystals;
            Wire.ShowHide(portal, "Player", hud.completePanel, true, false);

            StageKit.Waypoint(ctx, "WP_Switch", P(-5.4f, 0, -3.0f));
            StageKit.Waypoint(ctx, "WP_WestBridgeStart", P(-6.6f, 0, 0));
            StageKit.Waypoint(ctx, "WP_WestBridgeEnd", P(-14.2f, 0, 0));
            StageKit.Waypoint(ctx, "WP_CrystalWest", P(-17.2f, 0, 0));
            StageKit.Waypoint(ctx, "WP_HubCenter", P(0, 0, -1.2f));
            StageKit.Waypoint(ctx, "WP_EastBridgeStart", P(6.6f, 0, 0));
            StageKit.Waypoint(ctx, "WP_EastBridgeEnd", P(13.8f, 0, 0));
            StageKit.Waypoint(ctx, "WP_BehindCrate", P(13.9f, 0, -2.2f));
            StageKit.Waypoint(ctx, "WP_GateFront", P(17.5f, 0, 0.4f));
            StageKit.Waypoint(ctx, "WP_CrystalEast", P(17.5f, 0, 3.3f));
            StageKit.Waypoint(ctx, "WP_PlinthApproach", P(4.6f, 0, -1.6f));
            StageKit.Waypoint(ctx, "WP_PlinthTop", P(4.6f, 1.1f, 3.9f));
            StageKit.Waypoint(ctx, "WP_PlinthExit", P(1.5f, 0, 4.5f));
            StageKit.Waypoint(ctx, "WP_NorthBridgeStart", P(0, 0, 6.0f));
            StageKit.Waypoint(ctx, "WP_NorthBridgeEnd", P(0, 0, 12.4f));
            StageKit.Waypoint(ctx, "WP_Portal", P(0, 0, 18.8f));

            StageKit.Finish(ctx);
        }

        // =====================================================================================
        // MAIN MENU — slowly turning diorama behind the menu
        // =====================================================================================
        public static void BuildMainMenu(Lib lib)
        {
            var theme = new StageTheme { sceneName = GameFlow.MainMenuScene, orthoSize = 9f };
            var ctx = StageKit.Begin(lib, theme, 0);
            // the diorama turns around its centre, so place Level under a pivot
            var pivot = new GameObject("DioramaPivot");
            pivot.transform.position = new Vector3(2.5f, 0, -1f);
            ctx.level.SetParent(pivot.transform, true);
            ctx.level.localPosition = new Vector3(0, 0, 0);

            StageKit.Island(ctx, "Menu_Isle", P(0, 0, 0), 5.5f, 5f, 1001, 3.2f, new[] { V(0, 5f) });
            StageKit.Island(ctx, "Menu_Isle_Small", P(0, -0.6f, 11f), 3f, 2.8f, 1002, 2.7f, new[] { V(0, 8.2f) });
            StageKit.RopeBridge(ctx, "RopeBridge", P(0, 0, 4.6f), 0f, 4.0f);
            StageKit.Path(ctx, P(0, 0, -3f), P(0, 0, 4.4f));
            BiomeKit.Reset();
            BiomeKit.Portal(ctx, "Forest/Portal_Green", P(0, 0, -3.3f), 180f, null); // same waygate (frame + PortalVortex) as the stages
            StageKit.Place(ctx, "OrbShrine", ctx.ruins, P(2.8f, 0, 1.2f), 0f, 0.6f, null, false);
            StageKit.Place(ctx, "Tree_Broadleaf", ctx.environment, P(-3.6f, 0, -2.2f), 20f);
            StageKit.Place(ctx, "Tree_Tall", ctx.environment, P(-3.4f, 0, 2.9f), 100f, 0.9f);
            StageKit.Place(ctx, "Tree_Round", ctx.environment, P(3.6f, 0, -2.8f), 0f, 0.85f);
            StageKit.Place(ctx, "Rock_Menhir", ctx.environment, P(-1.8f, 0, 0.6f), 30f, 0.7f);
            StageKit.Place(ctx, "Crate_Decor", ctx.props, P(1.5f, 0.5f, -1.6f), 20f);
            StageKit.Place(ctx, "Barrel", ctx.props, P(2.4f, 0, -1.0f), 0f);
            StageKit.Place(ctx, "Tree_Pine", ctx.environment, P(-1.0f, -0.6f, 11.6f), 0f, 0.8f);
            StageKit.Place(ctx, "TreasureChest", ctx.props, P(1.0f, -0.6f, 11.4f), 210f);
            StageKit.Place(ctx, "CrystalCluster_Blue", ctx.environment, P(1.4f, -0.6f, 12.6f), 0f, 0.7f);
            StageKit.DecorIslet(ctx, P(-9f, -2f, 6f), 0f, 1f, ("Tree_Round", P(0, 0, 0), 0f, 0.8f));
            StageKit.DecorIslet(ctx, P(8f, -3f, 8f), 0f, 0.9f, ("CrystalCluster_Green", P(0, 0, 0), 0f, 0.8f));
            StageKit.DecorIslet(ctx, P(7f, -4f, -7f), 0f, 0.8f, ("Bush_A", P(0, 0, 0), 0f, 1f));
            StageKit.ScatterFoliage(ctx, 36);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = theme.orthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = theme.sky;
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 140f;
            camGo.AddComponent<AudioListener>();
            float pitch = 35.264f * Mathf.Deg2Rad;
            Vector3 look = new Vector3(0.2f, 0.5f, -0.6f);
            camGo.transform.position = look + new Vector3(0f, Mathf.Sin(pitch), -Mathf.Cos(pitch)) * 40f;
            camGo.transform.LookAt(look);

            var menuGo = new GameObject("MainMenu");
            var menu = menuGo.AddComponent<MainMenuController>();
            menu.orbitPivot = pivot.transform;
            menu.orbitSpeed = 3f;
            UIBuilder.BuildMainMenu(lib, menu);

            Object.DestroyImmediate(ctx.waypoints.gameObject);
            StageKit.ClearStatic(pivot); // the diorama turns, so nothing in it may be static-batched
            StageKit.Finish(ctx);
        }
    }
}
