using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Stage 3 CRYSTAL SANCTUARY, layout V2 (night islands from Waygate_Isles_Sanctuary_V2). The three beats of
    /// BiomeStages.BuildStage3, re-staged without walls across islands:
    ///   1. Wind causeway: the gale throws everyone off except Heavy Tide (it is strong enough that a Giant cannot
    ///      angle across). On the far side she holds the plate in view of the causeway: the wind calms while she
    ///      stands there, and Ember crosses.
    ///   2. Two seals on the sanctum's double gate, which now stands at the hub's far bridge head:
    ///      - the crystal garden is a walled garden with see-through crystal grilles; bent bars let only Tiny Ember in.
    ///        Its switch wakes the updraft outside, and inside Ember turns Giant to climb the ledge to the purple crystal.
    ///      - Feather Tide rides the updraft to the floating rock and its blue crystal.
    ///   3. Altar: Heavy Tide on the plate AND Giant Ember under the bell at the same time drop the barrier at the bridge
    ///      to the portal islet. Rune lanterns light the trails at night.
    /// Level space as in StageKit: x = screen down-right, z = screen up-right, y = up.
    /// </summary>
    public static class SanctuaryV2Stage
    {
        const string S = "Shared/", C = "Sanctuary/";
        static readonly Vector3 Down = new Vector3(0f, -3.3f, 0f);
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static GameObject[] G(params GameObject[] g) => g;
        static Transform[] T(params Transform[] t) => t;
        static float Rim(BiomeKit.IslandHandle h, float x, int sign) => ForestV2Stage.RimZ(h, x, sign);
        static void WP(StageContext ctx, string name, Vector3 at) => StageKit.Waypoint(ctx, name, at);
        static Vector3 OnLeaf(GameObject gate, Transform leaf, Vector3 gateLocal) => leaf.InverseTransformPoint(gate.transform.TransformPoint(gateLocal));

        /// <summary>Places island 'b' beyond 'a' (+z) so a bridge of length 'len' on lane x rests 'overlap' on both rims; returns the bridge centre z.</summary>
        static float Beyond(BiomeKit.IslandHandle a, BiomeKit.IslandHandle b, float laneX, float bX, float len, float overlap)
        {
            float rimA = Rim(a, laneX, +1);
            ForestV2Stage.MoveIsland(b, P(bX, 0, 0));
            float z = rimA + (len - 2f * overlap) - Rim(b, laneX, -1);
            ForestV2Stage.MoveIsland(b, P(bX, 0, z));
            return (rimA + Rim(b, laneX, -1)) * 0.5f;
        }

        static void Lantern(StageContext ctx, Vector3 at)
        {
            var l = BiomeKit.Decor(ctx, C + "RuneLantern", at, ctx.R(0f, 90f), 1f, BiomeKit.Col.Small);
            BiomeKit.Glow(l, new Vector3(0, 1.25f, 0), new Color(0.78f, 0.62f, 1f), 4.2f, 1.25f);
        }

        public static void BuildBatch()
        {
            PuzzleGameMenu.ConfigureProject();
            var lib = LibraryBuilder.Build();
            Build(lib);
            PuzzleGameMenu.ConfigureBuildSettings();
            UnityEditor.AssetDatabase.SaveAssets();
        }

        public static void Build(Lib lib)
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

            // ================================================================ islands
            const float causeX = 0f, gateX = 3.0f;
            var start = BiomeKit.Island(ctx, C + "Isle_Terrace_S_A", P(0, 0, 0));
            var hub = BiomeKit.Island(ctx, C + "Isle_Hub_L", P(0, 0, 30));
            var altar = BiomeKit.Island(ctx, C + "Isle_Court_M_A", P(0, 0, 60));
            var islet = BiomeKit.Island(ctx, C + "Isle_Terrace_S_B", P(0, 0, 80));
            float causeMid = Beyond(start, hub, causeX, 0f, 9.0f, 0.4f);
            float bridge1Mid = Beyond(hub, altar, gateX, gateX, 5.8f, 0.45f);
            float portalX = gateX - 2.0f;
            float bridge2Mid = Beyond(altar, islet, portalX, portalX, 5.8f, 0.45f);
            float sRim = Rim(start, causeX, +1), hNear = Rim(hub, causeX, -1), hFarGate = Rim(hub, gateX, +1);
            float aNear = Rim(altar, gateX, -1), aFarPortal = Rim(altar, portalX, +1), iNear = Rim(islet, portalX, -1);
            float hubZ = hub.center.z, altarZ = altar.center.z, isletZ = islet.center.z;
            BiomeKit.Log($"Sanctuary V2: hub z {hubZ:0.00} (causeway gap {hNear - sRim:0.00}), altar z {altarZ:0.00}, islet z {isletZ:0.00}");

            var spawn = P(0f, 0.55f, -2.0f);
            StageKit.SpawnPlayer(ctx, spawn);
            StageKit.CreateCamera(ctx);
            StageKit.CreateKillZone(ctx);
            BiomeKit.PortalParts(ctx, C + "Portal_Purple_Frame", C + "Portal_Purple_Surface", P(-3.6f, 0, -2.6f), -20f);

            // ================================================================ 1. wind causeway
            var causeway = BiomeKit.Model(ctx, C + "WindCauseway", ctx.bridges, P(causeX, -0.6f, causeMid), 0f, 1f, "WindCauseway");
            BiomeKit.BoxFromBounds(causeway);
            StageKit.KeepClear(ctx, P(causeX, 0, causeMid), 1.4f, 4.8f);
            var wind = BiomeKit.Wind(ctx, C + "WindStream", C + "WindStream_Calm", P(causeX, 0, causeMid), 0f, new Vector3(3.4f, 4.5f, hNear - sRim + 0.6f), Vector3.right);
            wind.wind.GetComponent<WindStream>().strength = 14f;   // a Giant (weight 2) is pushed at 7 m/s: faster than it walks
            var windPlatePos = P(causeX + 3.6f, 0, hNear + 2.6f);
            var windPlate = BiomeKit.Plate(ctx, C + "PressurePlate", C + "WeightTablet", windPlatePos, 0f, 3f,
                "Too light to calm the wind. Tide, turn Heavy (.) and hold the plate.");
            var windControl = new GameObject("WindControl");
            windControl.transform.SetParent(ctx.puzzle, false);
            BiomeKit.Link(windControl, new PuzzleSensor[] { windPlate }, false, G(wind.calm), G(wind.wind), null, Vector3.zero,
                "The wind dies down while the plate is held. Ember, cross now!");

            StageKit.Hint(ctx, spawn, P(6, 2, 3), "Ember: HEIGHT (Q / E). Tide: WEIGHT (, / .).", 6f);
            StageKit.Hint(ctx, P(causeX, 0, sRim - 1.6f), P(4, 2, 2), "A gale across the causeway! Only someone very Heavy can walk through it...", 6f);
            StageKit.Hint(ctx, windPlatePos, P(3, 2, 2.4f), "Hold this plate Heavy (.) to calm the wind so Ember can cross.", 5f);

            // ================================================================ 2a. the sanctum double gate at the hub's far bridge head
            float gateZ = hFarGate - 0.3f;
            var gate = BiomeKit.Gate(ctx, C + "Gate", P(gateX, 0, gateZ), 180f);
            var gateDoor = gate.root.GetComponent<GateDoor>();
            GameObject sealA, sealB;
            if (gateDoor)
            {
                sealA = BiomeKit.Seal(ctx, C + "RuneSeal", gateDoor.leftLeaf, OnLeaf(gate.root, gateDoor.leftLeaf, new Vector3(-0.6f, 2.0f, 0.48f)));
                sealB = BiomeKit.Seal(ctx, C + "RuneSeal", gateDoor.rightLeaf, OnLeaf(gate.root, gateDoor.rightLeaf, new Vector3(0.6f, 2.0f, 0.48f)));
            }
            else
            {
                sealA = BiomeKit.Seal(ctx, C + "RuneSeal", gate.root.transform, new Vector3(-0.6f, 2.0f, 0.48f));
                sealB = BiomeKit.Seal(ctx, C + "RuneSeal", gate.root.transform, new Vector3(0.6f, 2.0f, 0.48f));
            }
            var seals = gate.root.AddComponent<SealSensor>();
            seals.seals = new[] { sealA, sealB };
            BiomeKit.Link(gate.root, new PuzzleSensor[] { seals }, true, null, null, T(gate.door), Down,
                "Both seals are broken. The sanctum doors swing open!", "Ring the crystal altar together: Heavy plate AND Giant bell at the same time.");
            BiomeKit.Bridge(ctx, C + "RopeBridge", P(gateX, 0, bridge1Mid), 0f, 5.8f);
            StageKit.Hint(ctx, P(gateX, 0, gateZ - 2.4f), P(4, 2, 2.4f), "Two seals lock the sanctum doors. Each of you must fetch one crystal.", 6f);

            // ================================================================ 2b. the crystal garden (Tiny in, switch, Giant up the ledge)
            var garden = P(-6.4f, 0, hubZ + 1.4f);
            foreach (var x in new[] { -3f, -1f, 1f, 3f })
                BiomeKit.Wall(ctx, C + "Wall", garden + P(x, 0, 3.05f), 0f, 2f, 0, 0, 0.9f, 0.02f);
            foreach (var z in new[] { -2f, 0f, 2f })
                BiomeKit.Wall(ctx, C + "Wall", garden + P(-4.1f, 0, z), 90f, 2f, 0, 0, 0.9f, 0.02f);
            foreach (var x in new[] { -3f, -1f, 3f })
                BiomeKit.Wall(ctx, C + "CrystalGrille_2m", garden + P(x, 0, -3.0f), 0f, 2f, 0, 0, 0.3f, 0.02f);
            BiomeKit.Wall(ctx, C + "CrystalGrille_Crawl", garden + P(1f, 0, -3.0f), 0f, 2f, 1.0f, 1.1f, 0.3f, 0.02f);
            foreach (var z in new[] { -2f, 0f, 2f })
                BiomeKit.Wall(ctx, C + "CrystalGrille_2m", garden + P(4.05f, 0, z), 90f, 2f, 0, 0, 0.3f, 0.02f);
            StageKit.KeepClear(ctx, garden, 4.8f, 3.8f);
            foreach (var corner in new[] { P(-4.1f, 0, 3.05f), P(4.05f, 0, 3.05f), P(-4.1f, 0, -3f), P(4.05f, 0, -3f) })
                if (!hub.Inside(garden + corner, 0.3f)) BiomeKit.Log("  <-- WARNING: garden corner off the hub at " + (garden + corner));

            // rocky ledge; the collider stays an exact 2.6 x 2.4 x 2.6 block so only a Giant (jump 3.0) climbs it
            var ledge = BiomeKit.Model(ctx, C + "GardenLedge_Rock", ctx.ruins, garden + P(-1.8f, 0, 1.3f), 0f, 1f, "GardenLedge_Rock");
            BiomeKit.Box(ledge, new Vector3(0, 1.2f, 0), new Vector3(2.6f, 2.4f, 2.6f));
            BiomeKit.Crystal(ctx, C + "RuneCrystal_Purple", garden + P(-1.8f, 2.4f, 1.3f), sealA, new Color(0.85f, 0.6f, 1f));
            BiomeKit.Decor(ctx, C + "CrystalCluster_Purple", garden + P(-3.2f, 0, -1.8f), 20f, 0.7f);
            BiomeKit.Decor(ctx, C + "GlowingMushrooms", garden + P(2.8f, 0, 2.0f), 60f, 1f, BiomeKit.Col.None);

            // ================================================================ 2c. updraft (woken from the garden) to the floating rock
            var vent = P(8.4f, 0, hubZ - 0.8f);
            var updraft = BiomeKit.Updraft(ctx, C + "Updraft", vent, 7.0f);
            updraft.SetActive(false);
            var gardenSwitch = BiomeKit.Switch(ctx, C + "SwitchButton", garden + P(1f, 0, -1.5f), 0f, G(updraft), null, "Switch_Updraft");
            var rock = vent + P(0.2f, 4.9f, 3.5f);
            BiomeKit.Block(ctx, C + "FloatingRock", rock, 0f, ctx.puzzle);
            BiomeKit.Crystal(ctx, C + "RuneCrystal_Blue", rock + P(0, 0.6f, 0), sealB, new Color(0.55f, 0.85f, 1f));

            StageKit.Hint(ctx, garden + P(1f, 0, -4.4f), P(2.6f, 2, 2.2f), "Bent bars on the crystal garden. Ember: shrink (Q) to slip in.", 6f);
            StageKit.Hint(ctx, garden + P(1f, 0, -1.5f), P(2.6f, 2, 2f), "This switch wakes the sleeping updraft outside. Tide is waiting for it!", 5f);
            StageKit.Hint(ctx, garden + P(-1.8f, 0, -0.6f), P(3, 2, 2f), "The purple crystal is up on the ledge: grow into a Giant (E) to climb it.", 6f);
            StageKit.Hint(ctx, vent + P(0, 0, -2.0f), P(3, 2, 2.4f), "Tide: turn Feather (,) and ride the updraft up to the floating crystal.", 6f);

            // ================================================================ 3. the altar: Heavy plate + Giant bell, barrier at the portal bridge
            float barrierZ = aFarPortal - 0.6f;
            var barrier = BiomeKit.Barrier(ctx, C + "Barrier_Gold", P(portalX, 0, barrierZ), 180f);
            var platePos = P(portalX - 4.0f, 0, barrierZ - 3.6f);
            var altarPlate = BiomeKit.Plate(ctx, C + "PressurePlate", C + "WeightTablet", platePos, 0f, 3f,
                "The altar plate wants three iron weights' worth. Tide, go Heavy (.)");
            var bellPos = P(portalX + 4.0f, 0, barrierZ - 3.6f);
            var bell = BiomeKit.Bell(ctx, C + "GiantBell", bellPos, 180f);
            // the posts leave just enough room for a Giant, so growing under the bell needs perfect centring:
            // let the bell also count a Giant standing right in front of it (local +z faces the approach here)
            var bellZone = bell.GetComponent<BoxCollider>();
            if (bellZone) { bellZone.center = new Vector3(0, 1.4f, 0.8f); bellZone.size = new Vector3(2.2f, 2.8f, 3.6f); }
            BiomeKit.Link(barrier.root, new PuzzleSensor[] { altarPlate, bell }, true, null, null, T(barrier.field), new Vector3(0, -3f, 0),
                "The crystal bell rings! The last barrier fades.", "Step into the violet waygate together.");
            BiomeKit.Bridge(ctx, C + "RopeBridge", P(portalX, 0, bridge2Mid), 0f, 5.8f);
            var portal = BiomeKit.Portal(ctx, C + "Portal_Purple", P(portalX, 0, isletZ + 0.8f), 180f, null);
            StageKit.Hint(ctx, P(portalX, 0, barrierZ - 2.4f), P(9, 2, 2.4f), "The altar wants both at once: someone Heavy on the plate AND a Giant under the bell.", 7f);
            // (no altar walls: the 5.6 m AltarWall pieces would overhang the curved far rim; the bell and the
            //  plate frame the barrier instead)

            // ================================================================ rails
            BiomeKit.Guard(ctx, start, new BiomeKit.Opening(P(causeX, 0, sRim), 1.6f));
            BiomeKit.Guard(ctx, hub, new BiomeKit.Opening(P(causeX, 0, hNear), 1.6f), new BiomeKit.Opening(P(gateX, 0, hFarGate), 1.3f));
            BiomeKit.Guard(ctx, altar, new BiomeKit.Opening(P(gateX, 0, aNear), 1.6f), new BiomeKit.Opening(P(portalX, 0, aFarPortal), 1.5f));
            BiomeKit.Guard(ctx, islet, new BiomeKit.Opening(P(portalX, 0, iNear), 1.5f));

            CoopKit.Checkpoint(ctx, P(causeX, 0, hNear + 1.6f), P(4, 2, 1.6f));
            CoopKit.Checkpoint(ctx, P(gateX, 0, gateZ - 3.4f), P(8, 2, 1.6f));
            CoopKit.Checkpoint(ctx, P(gateX, 0, aNear + 1.6f), P(4, 2, 1.6f));

            // ================================================================ trails + lanterns
            ForestV2Stage.Trail(ctx, C, P(0, 0, -1.2f), P(-0.4f, 0, 1.0f), P(causeX, 0, sRim - 0.5f));
            ForestV2Stage.Trail(ctx, C, P(causeX, 0, hNear + 0.6f), P(causeX + 1.0f, 0, hNear + 2.6f), P(windPlatePos.x - 1.6f, 0, windPlatePos.z));
            ForestV2Stage.Trail(ctx, C, P(causeX - 0.4f, 0, hNear + 2.4f), P(-2.4f, 0, hubZ - 4.4f), P(garden.x + 1f, 0, garden.z - 4.2f));
            ForestV2Stage.Trail(ctx, C, P(causeX + 0.8f, 0, hNear + 3.4f), P(4.6f, 0, hubZ - 3.0f), P(vent.x - 0.4f, 0, vent.z - 2.0f));
            ForestV2Stage.Trail(ctx, C, P(1.0f, 0, hubZ - 2.6f), P(1.6f, 0, hubZ + 3.4f), P(gateX, 0, gateZ - 1.6f));
            ForestV2Stage.Trail(ctx, C, P(gateX, 0, aNear + 0.6f), P(gateX - 1.2f, 0, altarZ - 1.0f), P(portalX, 0, barrierZ - 1.6f));
            ForestV2Stage.Trail(ctx, C, P(portalX, 0, iNear + 0.5f), P(portalX + 0.6f, 0, isletZ - 1.2f), P(portalX, 0, isletZ - 0.3f));
            foreach (var l in new[] { P(1.6f, 0, sRim - 1.4f), P(causeX - 1.6f, 0, hNear + 1.2f), P(-3.8f, 0, hubZ - 1.4f),
                                      P(gateX + 2.4f, 0, gateZ - 1.4f), P(gateX - 1.8f, 0, aNear + 1.2f), P(portalX + 2.6f, 0, barrierZ - 1.0f),
                                      P(portalX - 1.8f, 0, iNear + 1.4f) })
                Lantern(ctx, l);

            // ================================================================ solution waypoints (editor-only; SanctuaryV2Playtest)
            WP(ctx, "WP_Spawn", P(spawn.x, 0, spawn.z));
            WP(ctx, "WP_CauseStart", P(causeX, 0, sRim - 1.2f));
            WP(ctx, "WP_CauseEnd", P(causeX, 0, hNear + 1.6f));
            WP(ctx, "WP_WindPlate", windPlatePos);
            WP(ctx, "WP_HubMid", P(1.0f, 0, hubZ - 2.6f));
            WP(ctx, "WP_GardenFront", garden + P(1f, 0, -4.4f));
            WP(ctx, "WP_GardenHole", garden + P(1f, 0, -3.0f));
            WP(ctx, "WP_GardenIn", garden + P(1f, 0, -1.5f));
            WP(ctx, "WP_LedgeFront", garden + P(-1.8f, 0, -1.4f));
            WP(ctx, "WP_LedgeTop", garden + P(-1.8f, 2.4f, 1.3f));
            WP(ctx, "WP_VentFront", vent + P(0, 0, -2.4f));
            WP(ctx, "WP_Vent", vent);
            WP(ctx, "WP_Rock", rock + P(0, 0.6f, 0));
            WP(ctx, "WP_GateFront", P(gateX, 0, gateZ - 2.2f));
            WP(ctx, "WP_GateBack", P(gateX, 0, gateZ + 1.6f));
            WP(ctx, "WP_AltarLanding", P(gateX, 0, aNear + 1.8f));
            WP(ctx, "WP_Plate", platePos);
            WP(ctx, "WP_Bell", bellPos);
            WP(ctx, "WP_BellFront", bellPos + P(0, 0, -2.0f));
            WP(ctx, "WP_BarrierFront", P(portalX, 0, barrierZ - 1.8f));
            WP(ctx, "WP_BarrierBack", P(portalX, 0, barrierZ + 1.6f));
            WP(ctx, "WP_IsletLanding", P(portalX, 0, iNear + 1.2f));
            WP(ctx, "WP_Portal", P(portalX, 0, isletZ + 0.8f));

            // ================================================================ dressing
            var Tr = BiomeKit.Col.Trunk; var N = BiomeKit.Col.None;
            BiomeKit.Decor(ctx, C + "Tree_Twisted", P(-4.4f, 0, 1.6f), 20f, 0.9f, Tr);
            BiomeKit.Decor(ctx, C + "Tree_Violet_Fruit", P(4.4f, 0, 1.8f), 200f, 0.9f, Tr);
            BiomeKit.Decor(ctx, C + "CrystalCluster_Blue", P(3.8f, 0, -2.6f), 30f, 0.85f);
            BiomeKit.Decor(ctx, C + "Tree_Broadleaf_Teal", P(-11.0f, 0, hubZ - 4.0f), 60f, 0.85f, Tr);
            BiomeKit.Decor(ctx, C + "Tree_Tall_Teal", P(11.2f, 0, hubZ + 4.6f), 200f, 0.9f, Tr);
            BiomeKit.Decor(ctx, C + "Tree_Twisted_Variation", P(-1.6f, 0, hubZ + 6.2f), 140f, 0.85f, Tr);
            BiomeKit.Decor(ctx, C + "CrystalCluster_Blue", P(10.6f, 0, hubZ - 4.2f), 50f, 0.8f);
            BiomeKit.Decor(ctx, C + "Crystal_Accent", P(5.6f, 0, hubZ + 6.0f), 0f, 1f, N);
            BiomeKit.Decor(ctx, C + "Tree_Twisted", P(portalX - 8.4f, 0, altarZ - 2.4f), 160f, 0.85f, Tr);
            BiomeKit.Decor(ctx, C + "Tree_Violet_Fruit", P(portalX + 8.6f, 0, altarZ - 3.0f), 30f, 0.85f, Tr);
            BiomeKit.Decor(ctx, C + "CrystalCluster_Purple", P(portalX + 6.8f, 0, altarZ + 3.6f), 200f, 0.8f);
            BiomeKit.Decor(ctx, C + "CrystalShards", P(portalX - 3.4f, 0, isletZ + 1.2f), 0f, 1f, N);
            BiomeKit.Decor(ctx, S + "TreasureChest", P(portalX + 3.4f, 0, isletZ + 0.6f), 200f);

            BiomeKit.Islet(ctx, C + "SanctuaryIslet_01", P(-18f, -3f, 6f), 20f, 1.3f);
            BiomeKit.Islet(ctx, C + "SanctuaryIslet_02", P(19f, -4f, hubZ - 4f), 140f, 1.3f);
            BiomeKit.Islet(ctx, C + "SanctuaryIslet_03", P(-18f, -5f, altarZ), 260f, 1.2f);
            BiomeKit.Islet(ctx, C + "SanctuaryIslet_04", P(17f, -3f, isletZ), 80f, 1.4f);

            BiomeKit.Scatter(ctx, new[] { C + "GlowingMushrooms", C + "CrystalShards", C + "Crystal_Accent", C + "Fireflies" }, 10, 0.8f, 1.1f, 1.6f);
            BiomeKit.Fireflies(ctx, P(-3f, 1.2f, -1f), P(3f, 1.2f, 1f), P(garden.x, 1.4f, garden.z), P(vent.x, 1.6f, vent.z + 2f),
                P(-3f, 1.2f, hubZ + 5f), P(portalX - 5f, 1.2f, altarZ), P(portalX + 4f, 1.2f, isletZ));
            BiomeKit.EdgeClusters(ctx, new[] { C + "Isle_EdgeCluster_A", C + "Isle_EdgeCluster_B", C + "Isle_EdgeCluster_C" });

            var hud = UIBuilder.BuildStageHud(lib, 3, GameFlow.StageTitles[2], "Break both seals, ring the crystal altar together and step into the violet waygate.", false);
            portal.GetComponent<ExitPortal>().completePanel = hud.completePanel;
            StageKit.Finish(ctx, false);
            BiomeKit.ReportUnused();
            BiomeKit.WriteLog(3);
        }
    }
}
