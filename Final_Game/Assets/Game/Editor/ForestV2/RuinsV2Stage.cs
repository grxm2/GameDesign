using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Stage 2 ANCIENT RUINS, layout V2 (bigger sandstone islands from Waygate_Isles_Ruins_V2). Same three
    /// co-op beats as BiomeStages.BuildStage2, staged so every mechanism shows what it does:
    ///   1. Seesaw lift up the 5.2 m cliff to the terrace. It only moves when one side is much heavier, so the
    ///      pair can never both ride up: Giant Ember sends Feather Tide up, Tide steps on the switch by the cliff
    ///      and reveals a sunstone stair for Ember to climb.
    ///   2. The lens vault: a small walled room on the terrace. Its front and side are iron grilles,
    ///      so the inside stays in view; bent bars leave a 1.0 x 1.1 m gap only Tiny Ember fits through. The
    ///      switch inside lights the sky-glass lens, whose beam shines through the grille and raises the glass
    ///      bridge to the sanctum.
    ///   3. Feather Tide floats over the sky-glass (it cracks under anyone heavier), turns Heavy on the plate
    ///      that faces the golden barrier, and Ember crosses the stone bridge while she holds it.
    /// Level space as in StageKit: x = screen down-right, z = screen up-right, y = up.
    /// </summary>
    public static class RuinsV2Stage
    {
        const string S = "Shared/", R = "Ruins/", F = "Forest/";
        static readonly Color SunGold = new Color(1f, 0.72f, 0.3f), GlassCyan = new Color(0.5f, 0.93f, 1f);
        const float Up = 5.2f;
        const float EntryRailHeight = 4.4f;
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

        static void Detail(Transform parent, string name, PrimitiveType shape, Vector3 position,
            Vector3 scale, Vector3 rotation, Material material, bool walkable = false)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.transform.localRotation = Quaternion.Euler(rotation);
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!walkable) Object.DestroyImmediate(part.GetComponent<Collider>());
        }

        static void FinishLift(CounterweightLift lift)
        {
            const float dockRise = 0.49f;
            const float ropeEye = 0.4f;
            const float towerScale = 1.5f;
            lift.travel -= dockRise;
            lift.hangAnchorHeight = ropeEye;

            // Reuse the frame palette to keep the sandstone and metal consistent with the rest of the lift.
            var root = lift.transform;
            var frame = BiomeKit.Part(lift.gameObject, "Frame").GetComponent<MeshRenderer>();
            float originalHeight = BiomeKit.LocalBounds(frame.gameObject, root).max.y;
            frame.transform.localScale = P(1, towerScale, 1);
            root.Find("Frame posts").localScale = P(1, towerScale, 1);
            var materials = frame.sharedMaterials;
            Material stone = materials[0], timber = materials[1], brass = materials[2];
            var slope = P(-16, 0, 0);

            // The slope ends just shy of the deck's travel path, with a nearly flush transition at rest.
            Detail(root, "Sandstone boarding ramp", PrimitiveType.Cube, P(0, 0.47f, -2.48f),
                P(4.54f, 0.2f, 2.17f), slope, stone, walkable: true);
            Detail(root, "Brass dock threshold", PrimitiveType.Cube, P(0, 0.827f, -1.59f),
                P(4.48f, 0.05f, 0.16f), slope, brass);

            foreach (float x in new[] { -2.78f, 2.78f })
            {
                Detail(root, "Sandstone post footing", PrimitiveType.Cube, P(x, 0.32f, 0),
                    P(0.73f, 0.34f, 0.83f), Vector3.zero, stone);
                Detail(root, "Brass footing collar", PrimitiveType.Cube, P(x, 0.49f, 0),
                    P(0.58f, 0.11f, 0.64f), Vector3.zero, brass);
            }

            foreach (var (platform, hang) in new[] { (lift.platformA, lift.hangA), (lift.platformB, lift.hangB) })
            {
                var deck = platform.transform;
                deck.localPosition += Vector3.up * dockRise;
                hang.localPosition += Vector3.up * (originalHeight * (towerScale - 1f));

                // The source FBX shows one deck raised, so the two rope meshes have different lengths.
                // Map both between the same two attachment points before the runtime scales the hang pivot.
                var rope = hang.GetChild(0);
                var bounds = rope.GetComponent<MeshFilter>().sharedMesh.bounds;
                float length = hang.localPosition.y - deck.localPosition.y - ropeEye;
                float scaleY = length / bounds.size.y;
                var scale = rope.localScale;
                rope.localScale = P(scale.x, scaleY, scale.z);
                var offset = rope.localPosition;
                rope.localPosition = P(offset.x, -bounds.max.y * scaleY, offset.z);

                float x = hang.localPosition.x, y = hang.localPosition.y;
                var axle = P(90, 0, 0);
                Detail(root, "Recessed pulley housing", PrimitiveType.Cylinder, P(x, y, -0.365f),
                    P(0.92f, 0.21f, 0.92f), axle, timber);
                Detail(root, "Brass sheave", PrimitiveType.Cylinder, P(x, y, -0.60f),
                    P(0.76f, 0.06f, 0.76f), axle, brass);
                Detail(root, "Pulley axle cap", PrimitiveType.Cube, P(x, y, -0.685f),
                    P(0.26f, 0.26f, 0.09f), P(0, 0, 45), stone);
                Detail(deck, "Brass deck edge", PrimitiveType.Cube, P(0, 0.194f, -1.406f),
                    P(1.89f, 0.085f, 0.06f), Vector3.zero, brass);
            }
        }

        static SunstoneStair BuildSunstoneStair(StageContext ctx, WeightPlate plate,
            Vector3 start, Vector3 crest, Vector3 landing)
        {
            const string materials = AssetIO.Root + "/Materials/";
            var root = Group(ctx, "Sunstone stair", Vector3.zero).gameObject;
            // the wired link must exist before SunstoneStair, or its RequireComponent adds an empty one
            // that GetComponent<PuzzleLink>() finds first and the switch never reaches the stair
            BiomeKit.Link(root, new PuzzleSensor[] { plate }, true, null, null, null, Vector3.zero);
            var stair = root.AddComponent<SunstoneStair>();
            stair.start = start;
            stair.crest = crest;
            stair.landing = landing;
            stair.switchPoint = plate.transform;
            stair.sandstone = AssetDatabase.LoadAssetAtPath<Material>(materials + "M_Sunstone.mat");
            stair.gold = AssetDatabase.LoadAssetAtPath<Material>(materials + "M_Crystal_Gold.mat");
            stair.spectralGold = AssetDatabase.LoadAssetAtPath<Material>(materials + "M_Sunstone_Trace.mat");
            stair.chime = ctx.lib.pickup;
            stair.assembly = ctx.lib.vineGrow;
            StageKit.KeepClear(ctx, (start + crest) * 0.5f, 1.35f, (crest.z - start.z) * 0.5f);
            return stair;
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
                orthoSize = 11.1f,
                style = IslandStyle.Ruins,
            };
            var ctx = StageKit.Begin(lib, theme, 2);

            // ================================================================ islands
            var entry = BiomeKit.Island(ctx, R + "Isle_Court_M_A", P(0, 0, 0));
            var terrace = BiomeKit.Island(ctx, R + "Isle_Hub_L", P(0, Up, 0));
            var sanctum = BiomeKit.Island(ctx, R + "Isle_Court_M_B", P(0, Up, 0));

            // The lift (5.9 m frame, two 2.2 m platforms) goes where the terrace's near edge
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

            // ================================================================ 1. seesaw lift + sunstone stair
            var lift = BiomeKit.Lift(ctx, R + "CounterweightLift", P(liftX, -0.3f, entryRimLift - 0.9f), 0f, Up, 1.8f);
            FinishLift(lift);
            Vector3 L(Vector3 world) => ctx.level.InverseTransformPoint(world);
            Vector3 pa = L(lift.platformA.transform.position), pb = L(lift.platformB.transform.position);

            var rampGap = new BiomeKit.Opening(P(rampX, 0, Rim(entry, rampX, +1)), 2.2f, true);
            // The switch stands inland of the sunstone landing.
            float switchX = rampX - 2.6f;
            var switchAt = P(switchX, Up, Mathf.Max(Rim(terrace, switchX, -1), terraceNearRamp) + 3.0f);
            var rampSwitch = SwitchSensor(ctx, switchAt, "Switch_Sunstone stair", "Golden light gathers along the cliff.");
            var stairStart = P(rampX, -0.10f, rampZ - 5.05f);
            var stairCrest = P(rampX, Up + 0.04f, terraceNearRamp - 0.55f);
            var stairLanding = P(rampX, Up + 0.04f, terraceNearRamp + 1.6f);
            var stairApproach = stairStart + P(0, 0.1f, -0.6f);
            var sunstone = BuildSunstoneStair(ctx, rampSwitch, stairStart, stairCrest, stairLanding);

            StageKit.Hint(ctx, spawn, P(6, 2, 3), "Ember: HEIGHT (Q / E). Tide: WEIGHT (, / .).", 6f);
            StageKit.Hint(ctx, P(liftX, 0, entryRimLift - 3.2f), P(7, 2, 2.2f), "A seesaw lift! A platform only rises when the other side is MUCH heavier. Who is heavy, and who is light?", 8f);
            StageKit.Hint(ctx, stairApproach, P(3.4f, 2, 2f), "Follow the golden sparks. Tide can awaken the sunstone stair from above.", 6f);
            StageKit.Hint(ctx, switchAt, P(3, 2, 2.4f), "This rune calls the sunstone stair for Ember.", 5f);

            // ================================================================ 2. the lens vault
            var vault = P(glassX - 1.6f, Up, terraceZ + 4.6f);
            var glassApproach = vault + P(4.8f, 0, 3.4f);
            var foundation = AssetDatabase.LoadAssetAtPath<Material>(AssetIO.Root + "/Materials/M_Sunstone.mat");
            Detail(ctx.ruins, "Lens vault sandstone footing", PrimitiveType.Cube, vault + P(-0.025f, -0.18f, 0),
                P(7.25f, 0.37f, 4.68f), Vector3.zero, foundation, walkable: true);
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
            var woodGapT = new BiomeKit.Opening(P(stoneX, Up, tFarS), 1.9f, true);
            var woodGapS = new BiomeKit.Opening(P(stoneX, Up, sNearS), 1.9f, true);
            var glassGapS = new BiomeKit.Opening(P(glassX, Up, sNearG), 1.9f, true);
            var glassSwitch = BiomeKit.Switch(ctx, R + "SwitchButton", vault + P(0.8f, 0, -0.2f), 0f, G(glass), null, "Switch_SkyGlass");
            var glassReveal = glass.AddComponent<SkyGlassReveal>();
            glassReveal.beam = beam;
            glassReveal.sparkMesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetIO.Root + "/Generated/VineBridge/TrailSeed.asset");
            glassReveal.sparkMaterial = AssetDatabase.LoadAssetAtPath<Material>(AssetIO.Root + "/Materials/M_Glow_Cyan.mat");
            glassReveal.assembly = lib.vineGrow;

            // Stage 1 language: marker over each switch, seeds showing where its power goes, and a
            // see-through ghost of what it wakes (the lens beam and the sky-glass bridge).
            RevealCueKit.Build(ctx, "SkyGlass", glassSwitch.transform, GlassCyan,
                new[] { vault + P(0.8f, 0, -0.2f), vault + P(-0.4f, 0, -0.5f), lensAt + P(0.5f, 0, -0.2f) },
                new[] { true, true, true }, glass, null, G(beam, glass), 0.55f);
            RevealCueKit.Build(ctx, "Sunstone", rampSwitch.transform.parent, SunGold,
                new[] { switchAt, stairLanding, stairCrest + P(0, 0.12f, 0), stairStart + P(0, 0.18f, 0) },
                new[] { true, true, false, false }, null, sunstone.GetComponent<PuzzleLink>(), null, 0.6f);

            StageKit.Hint(ctx, vault + P(0, 0, -3.3f), P(3, 2, 2.2f), "Bent bars! Only someone tiny could squeeze into the lens vault. Ember, shrink (Q).", 6f);
            StageKit.Hint(ctx, vault + P(0.8f, 0, -0.2f), P(2.6f, 2, 2.4f), "The sky-glass lens! This switch lights it and its beam raises a glass bridge.", 5f);

            // ================================================================ 3. sky-glass for Feather, stone bridge behind the barrier
            // Stage 1's wooden rope bridge, scaled to rest ~0.6 m on each rim. It sleeps as a glowing ghost until
            // Heavy Tide first weighs the sanctum plate, then grows plank by plank like the forest's vine bridge.
            float woodLen = sNearS - tFarS + 1.2f;
            var wood = BiomeKit.Bridge(ctx, S + "RopeBridge", P(stoneX, Up, (tFarS + sNearS) * 0.5f), 0f, 7.8f);
            wood.name = "RopeBridge (sanctum)";
            wood.transform.localScale = Vector3.one * (woodLen / 7.8f);
            var barrier = BiomeKit.Barrier(ctx, R + "Barrier_Gold", P(stoneX, Up, sNearS + 0.9f), 180f);
            var platePos = P((glassX + stoneX) * 0.5f + 1.2f, Up, sNearS + 2.6f);
            var plate = BiomeKit.Plate(ctx, R + "PressurePlate", R + "WeightTablet", platePos, 0f, 3f,
                "Too light! Tide, turn Heavy (.) to hold the golden barrier down.");
            BiomeKit.Link(barrier.root, new PuzzleSensor[] { plate }, false, null, null, T(barrier.field), new Vector3(0, -3f, 0));
            var woodLife = BridgeLifeKit.Build(ctx, wood);
            var woodGrow = VineGrowKit.Build(ctx, wood, plate.gameObject, platePos, P(stoneX, Up, sNearS + 0.4f), new GameObject[0]);
            BridgeLifeKit.SetPlanks(woodLife, woodGrow.planks, woodGrow.leapTime + woodGrow.trailTime + woodGrow.growTime * 0.55f);
            woodGrow.grownHint = "The rope bridge is awake! Tide, keep holding the plate while Ember crosses.";
            var woodWake = Group(ctx, "RopeBridgeWake", Vector3.zero).gameObject;
            BiomeKit.Link(woodWake, new PuzzleSensor[] { plate }, true, G(wood), null, null, Vector3.zero);
            wood.SetActive(false);
            StageKit.Hint(ctx, P(glassX, Up, tFarG - 1.4f), P(2.6f, 2, 2), "Sky-glass only holds a Feather. Tide, turn Feather (,) to cross!", 6f);
            StageKit.Hint(ctx, P(stoneX, Up, tFarS - 1.4f), P(2.6f, 2, 2), "A sleeping rope bridge and a golden barrier! Tide, stand Heavy (.) on the sanctum plate to wake them.", 5f);
            StageKit.Hint(ctx, platePos, P(3.4f, 2, 3f), "Stand Heavy (.) here: the rope bridge grows, and the barrier stays down while you hold on.", 5f);

            var portal = BiomeKit.Portal(ctx, R + "Portal_Gold", P(0.6f, Up, sanctZ + 3.2f), 180f, null);

            // ================================================================ rails
            BiomeKit.Guard(ctx, entry, new BiomeKit.Opening(new Vector3(pa.x, 0, Rim(entry, pa.x, +1)), 1.9f),
                new BiomeKit.Opening(new Vector3(pb.x, 0, Rim(entry, pb.x, +1)), 1.9f), rampGap);
            // Raise the entry rail tops out of Giant jump range so they cannot serve as stepping stones.
            foreach (var rail in entry.go.transform.Find("EdgeGuard (invisible)").GetComponentsInChildren<BoxCollider>())
            {
                var size = rail.size;
                var center = rail.center;
                size.y = EntryRailHeight;
                center.y = EntryRailHeight * 0.5f;
                rail.size = size;
                rail.center = center;
            }
            sunstone.entryBlocker = rampGap.blocker;
            BiomeKit.Guard(ctx, terrace, new BiomeKit.Opening(new Vector3(pa.x, Up, Rim(terrace, pa.x, -1)), 1.25f),
                new BiomeKit.Opening(new Vector3(pb.x, Up, Rim(terrace, pb.x, -1)), 1.25f),
                new BiomeKit.Opening(P(rampX, Up, terraceNearRamp), 2.0f), glassGapT, woodGapT);
            BiomeKit.Guard(ctx, sanctum, glassGapS, woodGapS);
            woodGrow.gapBlockers = G(woodGapT.blocker, woodGapS.blocker);
            glassReveal.edgeBlockers = G(glassGapT.blocker, glassGapS.blocker);

            CoopKit.Checkpoint(ctx, P(liftX + 0.5f, Up, tNearLift + 2.0f), P(9, 2, 1.8f));
            CoopKit.Checkpoint(ctx, P(glassX, Up, sNearG + 1.6f), P(3, 2, 1.6f));
            CoopKit.Checkpoint(ctx, P(stoneX, Up, sNearS + 2.4f), P(4, 2, 1.6f));

            // ================================================================ trails
            ForestV2Stage.Trail(ctx, R, P(-2.2f, 0, -2.8f), P(-1.0f, 0, -0.6f), P(liftX + 0.4f, 0, entryRimLift - 3.0f));
            ForestV2Stage.Trail(ctx, R, P(-0.6f, 0, -1.6f), P(2.6f, 0, -0.8f), P(rampX - 0.4f, 0, rampZ - 2.6f));
            ForestV2Stage.Trail(ctx, R, P(liftX + 0.6f, Up, tNearLift + 1.6f), P(1.0f, Up, tNearLift + 3.4f), P(rampX - 1.6f, Up, terraceNearRamp + 3.2f));
            ForestV2Stage.Trail(ctx, R, P(liftX - 0.4f, Up, tNearLift + 2.2f), P(vault.x + 1.6f, Up, vault.z - 5.6f), P(vault.x + 0.2f, Up, vault.z - 3.0f));
            ForestV2Stage.Trail(ctx, R, vault + P(4.8f, 0, -3.4f), glassApproach, P(glassX, Up, tFarG - 0.6f));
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
            WP(ctx, "WP_RampFront", stairApproach);
            WP(ctx, "WP_SunstoneMid", Vector3.Lerp(stairStart, stairCrest, 0.5f));
            WP(ctx, "WP_TerraceRamp", P(rampX, Up, terraceNearRamp + 1.6f));
            WP(ctx, "WP_TerraceMid", P(1.0f, Up, tNearLift + 3.6f));
            WP(ctx, "WP_VaultFront", vault + P(0, 0, -3.4f));
            WP(ctx, "WP_VaultHole", vault + P(0, 0, -1.9f));
            WP(ctx, "WP_VaultIn", vault + P(0.8f, 0, -0.2f));
            WP(ctx, "WP_GlassApproach", glassApproach);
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
            // overgrown ruins: the same tufts and flowers as the Floating Forest so both stages feel like one world
            BiomeKit.Scatter(ctx, new[] { F + "GrassTuft", F + "Flowers", F + "MeadowClover", R + "Ruin_Grass_Patch" }, 14);
            BiomeKit.Scatter(ctx, new[] { F + "Bush_A" }, 3, 0.8f, 1.0f, 2f);

            // floating rune gems turning over the ruins, like the forest's portal islet
            foreach (var (at, h) in new[] { (P(-2.4f, Up, sanctZ + 4.0f), 3.6f), (P(-7.6f, 0, -1.6f), 3.6f), (vault + P(1.9f, 0, 1.1f), 1.6f) })
            {
                var gem = BiomeKit.Decor(ctx, S + "RuneCrystal_Gem", at + P(0, h, 0), 0f, 0.9f, N);
                StageKit.ClearStatic(gem);
                gem.AddComponent<SpinAxis>().degreesPerSecond = 40f;
                gem.AddComponent<FloatBob>();
            }

            var hud = UIBuilder.BuildStageHud(lib, 2, GameFlow.StageTitles[1], "Balance each other up the ruins and reach the golden waygate together.", false);
            portal.GetComponent<ExitPortal>().completePanel = hud.completePanel;
            StageKit.Finish(ctx, false);
            BiomeKit.ReportUnused();
            BiomeKit.WriteLog(2);
        }
    }
}
