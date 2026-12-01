using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Stage 2 ANCIENT RUINS, layout V2 (bigger sandstone islands from Waygate_Isles_Ruins_V2). Same three
    /// co-op beats as BiomeStages.BuildStage2, staged so every mechanism shows what it does:
    ///   1. Seesaw lift up the 3.6 m cliff to the terrace. It only moves when one side is much heavier, so the
    ///      pair can never both ride up: Giant Ember sends Feather Tide up, Tide steps on the switch by the cliff
    ///      and an old stone step rises out of the sand below; from it a Giant climbs the rest.
    ///   2. The lens vault: a small walled room at the terrace's back edge. Its front and side are iron grilles,
    ///      so the inside stays in view; bent bars leave a 1.0 x 1.1 m gap only Tiny Ember fits through. The
    ///      switch inside lights the sky-glass lens, whose beam shines through the grille and raises the glass
    ///      bridge to the sanctum.
    ///   3. Feather Tide floats over the sky-glass (it cracks under anyone heavier), turns Heavy on the plate
    ///      that faces the golden barrier, and Ember crosses the stone bridge while she holds it.
    /// Level space as in StageKit: x = screen down-right, z = screen up-right, y = up.
    /// </summary>
    public static class RuinsV2Stage
    {
        const string S = "Shared/", R = "Ruins/";
        const float Up = 3.6f;
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static GameObject[] G(params GameObject[] g) => g;
        static Transform[] T(params Transform[] t) => t;
        static float Rim(BiomeKit.IslandHandle h, float x, int sign) => ForestV2Stage.RimZ(h, x, sign);
        static void WP(StageContext ctx, string name, Vector3 at) => StageKit.Waypoint(ctx, name, at);

        static Transform Group(StageContext ctx, string name, Vector3 at, float yaw = 0f)
        {
            var go = new GameObject(name).transform;
            go.SetParent(ctx.puzzle, false);
            go.localPosition = at;
            go.localRotation = Quaternion.Euler(0, yaw, 0);
            return go;
        }

        /// <summary>Floor switch as a weight sensor (anyone counts), so it can drive a PuzzleLink. The cap sinks.</summary>
        static WeightPlate SwitchSensor(StageContext ctx, Vector3 at, string name, string hint)
        {
            var root = Group(ctx, name, at);
            var model = BiomeKit.Model(ctx, R + "SwitchButton", root, new Vector3(0, -0.14f, 0), 0f, 1f, "Model", false);
            var zone = new GameObject("Zone");
            zone.transform.SetParent(root, false);
            BiomeKit.Box(zone, new Vector3(0, 0.6f, 0), new Vector3(1.3f, 1.2f, 1.3f), true);
            zone.AddComponent<WeightZone>();
            var wp = zone.AddComponent<WeightPlate>();
            wp.requiredWeight = 0.05f;
            wp.pressTop = BiomeKit.Part(model, "Cap");
            wp.pressDepth = 0.09f;
            wp.glow = BiomeKit.Glow(root.gameObject, new Vector3(0, 0.5f, 0), new Color(1f, 0.8f, 0.45f), 2.6f, 1.1f);
            wp.tooLightHint = hint;
            StageKit.KeepClear(ctx, at, 1.1f, 1.1f);
            return wp;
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
                sceneName = GameFlow.StageScenes[1],
                sky = new Color(0.5f, 0.55f, 0.63f),
                sunColor = new Color(1f, 0.86f, 0.68f),
                sunIntensity = 1.2f,
                sunEuler = new Vector3(40f, 72f, 0f),
                orthoSize = 10.5f,
                style = IslandStyle.Ruins,
            };
            var ctx = StageKit.Begin(lib, theme, 2);

            // ================================================================ islands
            var entry = BiomeKit.Island(ctx, R + "Isle_Court_M_A", P(0, 0, 0));
            var terrace = BiomeKit.Island(ctx, R + "Isle_Hub_L", P(0, Up, 0));
            var sanctum = BiomeKit.Island(ctx, R + "Isle_Court_M_B", P(0, Up, 0));

            // terrace floats 3.6 m up. The lift (5.9 m frame, two 2.2 m platforms) goes where the terrace's near edge
            // is straightest, and that edge lines up with the platforms' far edge, so a rider steps straight across
            // and no platform rises into the terrace cliff.
            ForestV2Stage.MoveIsland(terrace, P(0, Up, 0));
            float liftX = 0f, flattest = float.MaxValue;
            for (float lx = -3f; lx <= 3.01f; lx += 0.25f)
            {
                float lo = float.MaxValue, hi = float.MinValue;
                for (float x = lx - 2.3f; x <= lx + 2.31f; x += 0.25f) { float r = Rim(terrace, x, -1); lo = Mathf.Min(lo, r); hi = Mathf.Max(hi, r); }
                float spread = hi - lo + 0.02f * Mathf.Abs(lx);
                if (spread < flattest) { flattest = spread; liftX = lx; }
            }
            float entryRimLift = Rim(entry, liftX, +1);
            float platformFar = entryRimLift + 0.5f;                 // lift centre sits 0.9 m inside the entry rim
            float nearMin = float.MaxValue;
            for (float x = liftX - 2.3f; x <= liftX + 2.31f; x += 0.25f) nearMin = Mathf.Min(nearMin, Rim(terrace, x, -1));
            float terraceZ = platformFar - nearMin + 0.02f;
            ForestV2Stage.MoveIsland(terrace, P(0, Up, terraceZ));

            // ramp lane: where the terrace overhangs the entry the most (the step must stand on sand right under the lip)
            float rampX = 5f, bestGap = float.MaxValue;
            for (float x = liftX + 4.2f; x <= liftX + 7.01f; x += 0.25f)
            {
                float gap = Rim(terrace, x, -1) - Rim(entry, x, +1);   // < 0: terrace lip is over the entry
                if (gap < bestGap) { bestGap = gap; rampX = x; }
            }
            float terraceNearRamp = Rim(terrace, rampX, -1);
            float rampBack = Mathf.Min(terraceNearRamp + 0.15f, Rim(entry, rampX, +1) - 0.15f);
            float rampZ = rampBack - 1.7f;

            // sanctum: two lanes, sky-glass (6.3 m) west and stone bridge (6.0 m) east, chosen so both rest ~0.4 m on the rims
            float glassX = -5f, stoneX = 5f, best = float.MaxValue;
            ForestV2Stage.MoveIsland(sanctum, P(0, Up, 0));
            for (float gx = -7f; gx <= -3f; gx += 0.25f)
                for (float sx = 3f; sx <= 7f; sx += 0.25f)
                {
                    float needG = Rim(terrace, gx, +1) + (6.3f - 0.8f) - Rim(sanctum, gx, -1);
                    float needS = Rim(terrace, sx, +1) + (6.0f - 0.8f) - Rim(sanctum, sx, -1);
                    float cost = Mathf.Abs(needG - needS) + 0.05f * (Mathf.Abs(gx + 5f) + Mathf.Abs(sx - 5f));
                    if (cost < best) { best = cost; glassX = gx; stoneX = sx; }
                }
            float sanctZ = Mathf.Max(Rim(terrace, glassX, +1) + 5.5f - Rim(sanctum, glassX, -1),
                                     Rim(terrace, stoneX, +1) + 5.2f - Rim(sanctum, stoneX, -1));
            ForestV2Stage.MoveIsland(sanctum, P(0, Up, sanctZ));
            float tFarG = Rim(terrace, glassX, +1), tFarS = Rim(terrace, stoneX, +1);
            float sNearG = Rim(sanctum, glassX, -1), sNearS = Rim(sanctum, stoneX, -1);
            float tNearLift = Rim(terrace, liftX, -1);
            BiomeKit.Log($"Ruins V2: lift x {liftX:0.00} (edge spread {flattest:0.00}), terrace z {terraceZ:0.00}, ramp x {rampX:0.00} (terrace lip {bestGap:0.00} from entry rim), " +
                         $"glass x {glassX:0.00} gap {sNearG - tFarG:0.00}, stone x {stoneX:0.00} gap {sNearS - tFarS:0.00}");

            // ================================================================ players
            var spawn = P(-3.0f, 0.55f, -3.6f);
            StageKit.SpawnPlayer(ctx, spawn);
            StageKit.CreateCamera(ctx);
            StageKit.CreateKillZone(ctx);
            BiomeKit.PortalParts(ctx, R + "Portal_Gold_Frame", R + "Portal_Gold_Surface", P(-6.4f, 0, -4.0f), 20f);

            // ================================================================ 1. seesaw lift + rising step
            var lift = BiomeKit.Lift(ctx, R + "CounterweightLift", P(liftX, -0.3f, entryRimLift - 0.9f), 0f, Up, 1.8f);
            Vector3 L(Vector3 world) => ctx.level.InverseTransformPoint(world);
            Vector3 pa = L(lift.platformA.transform.position), pb = L(lift.platformB.transform.position);

            // buried with its top edge just showing in the sand (too low to stand on usefully)
            var rampRoot = Group(ctx, "Stone step (rises)", P(rampX, -0.9f, rampZ));
            var ramp = BiomeKit.Model(ctx, R + "Ramp_Stone", rampRoot, Vector3.zero, 0f, 1f, "Ramp_Stone", false);
            BiomeKit.MeshColliders(ramp, null, true);
            var rampGap = new BiomeKit.Opening(P(rampX, 0, Rim(entry, rampX, +1)), 2.2f, true);
            // the step switch stands well inland of the lip, beside (not above) the open edge over the step
            float switchX = rampX - 2.6f;
            var switchAt = P(switchX, Up, Mathf.Max(Rim(terrace, switchX, -1), terraceNearRamp) + 3.0f);
            var rampSwitch = SwitchSensor(ctx, switchAt, "Switch_Step",
                "The worn switch grinds... the old step below is rising!");
            var rampLink = BiomeKit.Link(rampRoot.gameObject, new PuzzleSensor[] { rampSwitch }, true, null, null,
                T(rampRoot), new Vector3(0, 0.9f, 0), "An old stone step rises out of the sand below the cliff.");
            rampLink.moveSpeed = 0.8f;
            StageKit.KeepClear(ctx, P(rampX, 0, rampZ), 1.9f, 2.1f);

            StageKit.Hint(ctx, spawn, P(6, 2, 3), "Ember: HEIGHT (Q / E). Tide: WEIGHT (, / .).", 6f);
            StageKit.Hint(ctx, P(liftX, 0, entryRimLift - 3.2f), P(7, 2, 2.2f), "A seesaw lift! A platform only rises when the other side is MUCH heavier. Who is heavy, and who is light?", 8f);
            StageKit.Hint(ctx, P(rampX, 0, rampZ - 2.6f), P(3.4f, 2, 2f), "Sand-buried stonework under the cliff... something here could rise to give a Giant a head start.", 6f);
            StageKit.Hint(ctx, switchAt, P(3, 2, 2.4f), "This switch raises the old step below the cliff.", 5f);

            // ================================================================ 2. the lens vault
            float vaultX = glassX - 4.6f;
            var vault = P(vaultX, Up, Rim(terrace, vaultX, +1) - 2.9f);
            // north + west: stone walls; south + east: iron grilles (see-through); corners: pillars
            foreach (var x in new[] { -2f, 0f, 2f })
                BiomeKit.Wall(ctx, R + "Wall", vault + P(x, 0, 1.9f), 0f, 2f, 0, 0, 0.9f, 0.02f);
            foreach (var z in new[] { -0.9f, 1.0f })
                BiomeKit.Wall(ctx, R + "Wall", vault + P(-3.1f, 0, z), 90f, 2f, 0, 0, 0.9f, 0.02f);
            BiomeKit.Wall(ctx, R + "IronGrille_2m", vault + P(-2f, 0, -1.9f), 0f, 2f, 0, 0, 0.3f, 0.02f);
            BiomeKit.Wall(ctx, R + "IronGrille_Crawl", vault + P(0f, 0, -1.9f), 0f, 2f, 1.0f, 1.1f, 0.3f, 0.02f);
            BiomeKit.Wall(ctx, R + "IronGrille_2m", vault + P(2f, 0, -1.9f), 0f, 2f, 0, 0, 0.3f, 0.02f);
            foreach (var z in new[] { -0.9f, 1.0f })
                BiomeKit.Wall(ctx, R + "IronGrille_2m", vault + P(3.05f, 0, z), 90f, 2f, 0, 0, 0.3f, 0.02f);
            foreach (var c in new[] { P(-3.1f, 0, -1.9f), P(3.05f, 0, -1.9f), P(3.05f, 0, 1.9f), P(-3.1f, 0, 1.9f) })
                BiomeKit.Block(ctx, R + "Pillar_Intact_Warm", vault + c);
            StageKit.KeepClear(ctx, vault, 3.8f, 2.6f);

            var lensAt = vault + P(-1.6f, 0, 0.3f);
            BiomeKit.Model(ctx, R + "LensPedestal", ctx.props, lensAt, 90f, 1f, "LensPedestal");
            var glass = BiomeKit.GlassBridge(ctx, R + "SkyGlass", P(glassX, Up, (tFarG + sNearG) * 0.5f), 0f);
            glass.SetActive(false);
            Vector3 beamFrom = lensAt + P(0.1f, 1.75f, 0f), beamTo = P(glassX, Up + 0.25f, tFarG - 0.2f);
            var beam = BiomeKit.Model(ctx, R + "LightBeam", ctx.props, beamFrom, 0f, 1f, "Lens beam", false);
            beam.transform.localRotation = Quaternion.LookRotation(beamTo - beamFrom, Vector3.up);
            beam.transform.localScale = new Vector3(1.2f, 1.2f, Vector3.Distance(beamFrom, beamTo));
            foreach (var r in beam.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beam.SetActive(false);
            var glassGapT = new BiomeKit.Opening(P(glassX, Up, tFarG), 1.9f, true);
            var glassGapS = new BiomeKit.Opening(P(glassX, Up, sNearG), 1.9f, true);
            var lensSwitch = BiomeKit.Switch(ctx, R + "SwitchButton", vault + P(0.8f, 0, -0.2f), 0f, G(glass, beam), null, "Switch_SkyGlass");

            StageKit.Hint(ctx, vault + P(0, 0, -3.3f), P(3, 2, 2.2f), "Bent bars! Only someone tiny could squeeze into the lens vault. Ember, shrink (Q).", 6f);
            StageKit.Hint(ctx, vault + P(0.8f, 0, -0.2f), P(2.6f, 2, 2.4f), "The sky-glass lens! This switch lights it and its beam raises a glass bridge.", 5f);

            // ================================================================ 3. sky-glass for Feather, stone bridge behind the barrier
            BiomeKit.Bridge(ctx, R + "StoneBridge", P(stoneX, Up, (tFarS + sNearS) * 0.5f), 0f, 6f, true, null, 0.3f);
            var barrier = BiomeKit.Barrier(ctx, R + "Barrier_Gold", P(stoneX, Up, sNearS + 0.6f), 180f);
            var platePos = P((glassX + stoneX) * 0.5f + 1.2f, Up, sNearS + 2.6f);
            var plate = BiomeKit.Plate(ctx, R + "PressurePlate", R + "WeightTablet", platePos, 0f, 3f,
                "Too light! Tide, turn Heavy (.) to hold the golden barrier down.");
            BiomeKit.Link(barrier.root, new PuzzleSensor[] { plate }, false, null, null, T(barrier.field), new Vector3(0, -3f, 0));
            StageKit.Hint(ctx, P(glassX, Up, tFarG - 1.4f), P(2.6f, 2, 2), "Sky-glass only holds a Feather. Tide, turn Feather (,) to cross!", 6f);
            StageKit.Hint(ctx, P(stoneX, Up, tFarS - 1.4f), P(2.6f, 2, 2), "A golden barrier blocks the far end. It drops while its plate is weighed down.", 5f);
            StageKit.Hint(ctx, platePos, P(3.4f, 2, 3f), "Stand Heavy (.) on the plate and keep the barrier down while Ember crosses.", 5f);

            var portal = BiomeKit.Portal(ctx, R + "Portal_Gold", P(0.6f, Up, sanctZ + 3.2f), 180f, null);

            // ================================================================ rails
            BiomeKit.Guard(ctx, entry, new BiomeKit.Opening(new Vector3(pa.x, 0, Rim(entry, pa.x, +1)), 1.9f),
                new BiomeKit.Opening(new Vector3(pb.x, 0, Rim(entry, pb.x, +1)), 1.9f), rampGap);
            if (rampGap.blocker) rampLink.hideWhenOn = G(rampGap.blocker);
            BiomeKit.Guard(ctx, terrace, new BiomeKit.Opening(new Vector3(pa.x, Up, Rim(terrace, pa.x, -1)), 1.25f),
                new BiomeKit.Opening(new Vector3(pb.x, Up, Rim(terrace, pb.x, -1)), 1.25f),
                new BiomeKit.Opening(P(rampX, Up, terraceNearRamp), 2.0f), glassGapT, new BiomeKit.Opening(P(stoneX, Up, tFarS), 1.9f));
            BiomeKit.Guard(ctx, sanctum, glassGapS, new BiomeKit.Opening(P(stoneX, Up, sNearS), 1.5f));
            foreach (var gap in new[] { glassGapT, glassGapS })
                if (gap.blocker) Wire.ShowHide(lensSwitch, "Player", gap.blocker, false, false);

            CoopKit.Checkpoint(ctx, P(liftX + 0.5f, Up, tNearLift + 2.0f), P(9, 2, 1.8f));
            CoopKit.Checkpoint(ctx, P(glassX, Up, sNearG + 1.6f), P(3, 2, 1.6f));
            CoopKit.Checkpoint(ctx, P(stoneX, Up, sNearS + 2.4f), P(4, 2, 1.6f));

            // ================================================================ trails
            ForestV2Stage.Trail(ctx, R, P(-2.2f, 0, -2.8f), P(-1.0f, 0, -0.6f), P(liftX + 0.4f, 0, entryRimLift - 3.0f));
            ForestV2Stage.Trail(ctx, R, P(-0.6f, 0, -1.6f), P(2.6f, 0, -0.8f), P(rampX - 0.4f, 0, rampZ - 2.6f));
            ForestV2Stage.Trail(ctx, R, P(liftX + 0.6f, Up, tNearLift + 1.6f), P(1.0f, Up, tNearLift + 3.4f), P(rampX - 1.6f, Up, terraceNearRamp + 3.2f));
            ForestV2Stage.Trail(ctx, R, P(liftX - 0.4f, Up, tNearLift + 2.2f), P(vault.x + 1.6f, Up, vault.z - 5.6f), P(vault.x + 0.2f, Up, vault.z - 3.0f));
            ForestV2Stage.Trail(ctx, R, P(vault.x + 1.6f, Up, vault.z - 3.4f), P(glassX + 0.6f, Up, tFarG - 3.0f), P(glassX, Up, tFarG - 0.6f));
            ForestV2Stage.Trail(ctx, R, P(1.0f, Up, tNearLift + 3.8f), P(stoneX - 1.0f, Up, tFarS - 3.4f), P(stoneX, Up, tFarS - 0.6f));
            ForestV2Stage.Trail(ctx, R, P(glassX, Up, sNearG + 0.6f), P(glassX + 1.6f, Up, sNearG + 2.4f), P(platePos.x - 1.4f, Up, platePos.z));
            ForestV2Stage.Trail(ctx, R, P(stoneX, Up, sNearS + 1.6f), P(stoneX - 1.8f, Up, sanctZ + 1.0f), P(0.6f, Up, sanctZ + 2.0f));

            // ================================================================ solution waypoints (editor-only; RuinsV2Playtest)
            WP(ctx, "WP_Spawn", P(spawn.x, 0, spawn.z));
            WP(ctx, "WP_LiftFront", P(liftX, 0, entryRimLift - 3.0f));
            WP(ctx, "WP_LiftA", new Vector3(pa.x, 0, pa.z));
            WP(ctx, "WP_LiftB", new Vector3(pb.x, 0, pb.z));
            WP(ctx, "WP_TerraceA", new Vector3(pa.x, Up, tNearLift + 1.8f));
            WP(ctx, "WP_TerraceB", new Vector3(pb.x, Up, tNearLift + 1.8f));
            WP(ctx, "WP_RampSwitch", switchAt);
            WP(ctx, "WP_RampFront", P(rampX, 0, rampZ - 2.6f));
            WP(ctx, "WP_RampTop", P(rampX, 1.0f, rampZ + 1.2f));
            WP(ctx, "WP_TerraceRamp", P(rampX, Up, terraceNearRamp + 1.6f));
            WP(ctx, "WP_TerraceMid", P(1.0f, Up, tNearLift + 3.6f));
            WP(ctx, "WP_VaultFront", vault + P(0, 0, -3.4f));
            WP(ctx, "WP_VaultHole", vault + P(0, 0, -1.9f));
            WP(ctx, "WP_VaultIn", vault + P(0.8f, 0, -0.2f));
            WP(ctx, "WP_GlassStart", P(glassX, Up, tFarG - 1.4f));
            WP(ctx, "WP_GlassEnd", P(glassX, Up, sNearG + 1.4f));
            WP(ctx, "WP_StoneStart", P(stoneX, Up, tFarS - 1.4f));
            WP(ctx, "WP_StoneEnd", P(stoneX, Up, sNearS + 2.0f));
            WP(ctx, "WP_Plate", platePos);
            WP(ctx, "WP_Portal", P(0.6f, Up, sanctZ + 3.2f));

            // ================================================================ dressing
            var Tr = BiomeKit.Col.Trunk; var N = BiomeKit.Col.None; var Sm = BiomeKit.Col.Small;
            BiomeKit.Block(ctx, R + "Pillar_Intact_Warm", P(-7.6f, 0, -1.6f));
            BiomeKit.Block(ctx, R + "Pillar_Broken_Warm", P(7.4f, 0, -3.8f), 70f);
            BiomeKit.Decor(ctx, R + "FallenColumn", P(-7.0f, 0, 2.4f), 30f);
            BiomeKit.Decor(ctx, R + "Tree_Round_Autumn", P(7.8f, 0, 1.0f), 40f, 0.9f, Tr);
            BiomeKit.Decor(ctx, R + "Rock_Boulder_Warm", P(-4.2f, 0, -5.6f), 30f, 0.8f);
            BiomeKit.Decor(ctx, R + "StoneSteps", P(-8.0f, 0, -0.2f), 90f);
            BiomeKit.Decor(ctx, R + "CrystalCluster_Gold", P(5.0f, 0, -5.4f), 40f, 0.8f);
            BiomeKit.Decor(ctx, R + "Sand_Drift", P(rampX + 1.6f, 0, rampZ - 0.8f), 20f, 1f, N);
            BiomeKit.Decor(ctx, R + "Sand_Drift", P(-6.8f, 0, -3.0f), 200f, 1f, N);
            // terrace
            BiomeKit.Decor(ctx, R + "Tree_Broadleaf_Olive", P(10.2f, Up, terraceZ + 3.0f), 220f, 0.85f, Tr);
            BiomeKit.Decor(ctx, R + "Tree_Round_Autumn_Variation", P(-11.4f, Up, terraceZ - 3.0f), 0f, 0.9f, Tr);
            BiomeKit.Decor(ctx, R + "BrokenArch", P(9.4f, Up, terraceZ - 3.6f), 200f);
            BiomeKit.Decor(ctx, S + "TreasureChest", vault + P(-2.0f, 0, 1.1f), 160f);
            BiomeKit.Decor(ctx, R + "CrystalCluster_Gold", vault + P(1.9f, 0, 1.1f), 20f, 0.7f);
            BiomeKit.Decor(ctx, R + "Sand_Drift", P(3.0f, Up, terraceZ + 4.0f), 90f, 1f, N);
            // sanctum
            BiomeKit.Decor(ctx, R + "RuinsMosaic", P(0.6f, Up + 0.01f, sanctZ + 0.8f), 45f, 2.2f, N);
            BiomeKit.Block(ctx, R + "Pillar_Intact_Warm", P(-2.4f, Up, sanctZ + 4.0f));
            BiomeKit.Block(ctx, R + "Pillar_Intact_Warm", P(3.6f, Up, sanctZ + 4.0f));
            BiomeKit.Decor(ctx, R + "Tree_Broadleaf_Olive", P(-8.0f, Up, sanctZ + 2.4f), 300f, 0.8f, Tr);
            BiomeKit.Block(ctx, R + "Pillar_Broken_Warm", P(8.2f, Up, sanctZ + 2.8f), 80f);
            BiomeKit.Decor(ctx, R + "Rock_Boulder_Warm", P(-8.4f, Up, sanctZ - 2.4f), 110f, 0.9f);
            BiomeKit.Decor(ctx, S + "TreasureChest", P(4.6f, Up, sanctZ + 3.6f), 190f, 0.9f);
            BiomeKit.Decor(ctx, R + "CounterweightLift_Frame", P(-6.6f, Up, sanctZ + 4.6f), 90f, 0.8f, N);
            BiomeKit.Decor(ctx, R + "CounterweightLift_Platform", P(-6.6f, Up, sanctZ + 6.0f), 90f, 0.8f, Sm);

            BiomeKit.Islet(ctx, R + "RuinsIslet_01", P(-19f, -3f, 8f), 20f, 1.3f);
            BiomeKit.Islet(ctx, R + "RuinsIslet_02", P(19f, -2f, terraceZ), 140f, 1.3f);
            BiomeKit.Islet(ctx, R + "RuinsIslet_03", P(-18f, -4f, sanctZ), 260f, 1.2f);
            BiomeKit.Islet(ctx, R + "RuinsIslet_04", P(18f, -5f, 2f), 80f, 1.4f);

            BiomeKit.Scatter(ctx, new[] { R + "Ruin_Grass_Patch", R + "Sand_Buried_Tiles", R + "Courtyard_Pavers" }, 12);
            BiomeKit.EdgeClusters(ctx, new[] { R + "Isle_EdgeCluster_A", R + "Isle_EdgeCluster_B", R + "Isle_EdgeCluster_C" });

            var hud = UIBuilder.BuildStageHud(lib, 2, GameFlow.StageTitles[1], "Balance each other up the ruins and reach the golden waygate together.", false);
            portal.GetComponent<ExitPortal>().completePanel = hud.completePanel;
            StageKit.Finish(ctx, false);
            BiomeKit.ReportUnused();
            BiomeKit.WriteLog(2);
        }
    }
}
