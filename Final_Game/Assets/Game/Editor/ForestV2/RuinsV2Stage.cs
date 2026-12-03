using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Stage 2 ANCIENT RUINS, layout V2 (bigger sandstone islands from Waygate_Isles_Ruins_V2):
    ///   0. Sunken courtyard (start island, 3.6 m below the entry): Heavy Tide sinks into the quicksand pit
    ///      (cut into the courtyard floor) onto its buried floor, which pushes the Sun Pillar up so Ember rides to
    ///      the balcony; then Giant Ember stomps the sun pump and the geyser flings Feather Tide (floating on the sand) up too.
    ///   1. Seesaw lift up the 5.2 m cliff to the terrace. It only moves when one side is much heavier, so the
    ///      pair can never both ride up: Giant Ember sends Feather Tide up (or Heavy Tide sends Ember up), and
    ///      the rider steps on the switch by the cliff to reveal a sunstone stair for the partner to climb.
    ///   2. The lens vault: a small walled room on the terrace. Its front and side are iron grilles,
    ///      so the inside stays in view; bent bars leave a 1.0 x 1.1 m gap only Tiny Ember fits through. The
    ///      switch inside lights the sky-glass lens, whose beam shines through the grille and raises the glass
    ///      bridge to the sanctum.
    ///   3. Feather Tide floats over the sky-glass, then turns Heavy on the far bank's plate to clear
    ///      the sandstorm, lower the barrier and grow a rope bridge for Ember.
    ///   4. Tide lowers the sun seed from its cradle, and Ember turns the rail toward the waygate.
    /// Level space as in StageKit: x = screen down-right, z = screen up-right, y = up.
    /// </summary>
    public static class RuinsV2Stage
    {
        const string S = "Shared/", R = "Ruins/", F = "Forest/";
        static readonly Color SunGold = new Color(1f, 0.72f, 0.3f), GlassCyan = new Color(0.5f, 0.93f, 1f);
        const float Up = 5.2f;
        const float EntryRailHeight = 4.4f;
        const string StormApproachHint = "The sandstorm pushes back. Tide, take the sky-glass route and use Heavy (.) on the far plate.";
        const string StormPlateHint = "Tide, turn Heavy (.) on this plate to clear the storm and grow the rope bridge for Ember.";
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

        static Transform Detail(Transform parent, string name, PrimitiveType shape, Vector3 position,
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
            return part.transform;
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

            Detail(root, "Sandstone boarding ramp", PrimitiveType.Cube, Vector3.zero,
                Vector3.one, slope, stone, walkable: true);
            Detail(root, "Brass dock threshold", PrimitiveType.Cube, Vector3.zero, Vector3.one, slope, brass);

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

        static void BuildLowerDock(CounterweightLift lift, MeshCollider[] terrain)
        {
            const float raisedRest = 0.26f, desiredDrop = 0.36f;
            var root = lift.transform;
            lift.travel -= raisedRest;

            var shore = root.Find("Sandstone boarding ramp");
            shore.localPosition = P(0, 0.315f, -3.02f);
            shore.localScale = P(4.54f, 0.2f, 1.1f);
            Vector3 hingePoint = root.InverseTransformPoint(shore.TransformPoint(P(0, 0.5f, 0.5f)));
            var trim = root.Find("Brass dock threshold");
            trim.localPosition = hingePoint + P(0, 0.017f, -0.07f);
            trim.localScale = P(4.48f, 0.045f, 0.14f);

            var materials = BiomeKit.Part(lift.gameObject, "Frame").GetComponent<MeshRenderer>().sharedMaterials;
            lift.boardingA = FitRamp(lift.platformA, lift.hangA);
            lift.boardingB = FitRamp(lift.platformB, lift.hangB);
            Physics.SyncTransforms();
            lift.counterweightDrop = Mathf.Min(SafeDrop(lift.platformA), SafeDrop(lift.platformB));

            LiftBoardingRamp FitRamp(Rigidbody platform, Transform hang)
            {
                var deck = platform.transform;
                deck.localPosition += Vector3.up * raisedRest;

                // Fit both FBX rope meshes between the same two attachment points at rest.
                var rope = hang.GetChild(0);
                var bounds = rope.GetComponent<MeshFilter>().sharedMesh.bounds;
                float length = hang.localPosition.y - deck.localPosition.y - lift.hangAnchorHeight;
                float scaleY = length / bounds.size.y;
                rope.localScale = P(rope.localScale.x, scaleY, rope.localScale.z);
                rope.localPosition = P(rope.localPosition.x, -bounds.max.y * scaleY, rope.localPosition.z);

                var hinge = StageKit.Group(root, deck.name + " boarding hinge");
                hinge.localPosition = hingePoint + Vector3.right * deck.localPosition.x;
                var ramp = hinge.gameObject.AddComponent<LiftBoardingRamp>();
                var tread = StageKit.Group(hinge, "Hinged tread");
                ramp.tread = tread.gameObject.AddComponent<Rigidbody>();
                ramp.tread.isKinematic = true;
                ramp.tread.useGravity = false;
                ramp.tread.interpolation = RigidbodyInterpolation.Interpolate;
                ramp.board = Detail(tread, "Boarding plank", PrimitiveType.Cube, P(0, -0.065f, 0),
                    P(2.17f, 0.13f, 1), Vector3.zero, materials[1], walkable: true);
                var box = platform.GetComponent<BoxCollider>();
                ramp.deckTip = hinge.InverseTransformPoint(deck.TransformPoint(P(box.center.x,
                    box.center.y + box.size.y * 0.5f, box.center.z - box.size.z * 0.5f - 0.054f)));
                ramp.Align(0f, instant: true);
                return ramp;
            }

            float SafeDrop(Rigidbody platform)
            {
                const float margin = 0.045f;
                var deck = platform.transform;
                var bounds = BiomeKit.LocalBounds(platform.gameObject, deck);
                float drop = desiredDrop;
                foreach (var hit in Physics.BoxCastAll(deck.TransformPoint(bounds.center), bounds.extents, Vector3.down,
                    deck.rotation, desiredDrop + margin, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider is MeshCollider floor && System.Array.IndexOf(terrain, floor) >= 0)
                        drop = Mathf.Min(drop, Mathf.Max(0f, hit.distance - margin));
                }
                return drop;
            }
        }

        static SunstoneStair BuildSunstoneStair(StageContext ctx, WeightPlate plate,
            Vector3 start, Vector3 crest, Vector3 landing)
        {
            const string materials = AssetIO.Root + "/Materials/";
            var root = Group(ctx, "Sunstone stair", Vector3.zero).gameObject;
            // The link goes on first: SunstoneStair requires a PuzzleLink and would otherwise add an empty one of its own.
            BiomeKit.Link(root, new PuzzleSensor[] { plate }, true, null, null, null, Vector3.zero);
            var stair = root.AddComponent<SunstoneStair>();
            stair.start = start;
            stair.crest = crest;
            stair.landing = landing;
            stair.switchPoint = plate.transform;
            stair.sandstone = AssetDatabase.LoadAssetAtPath<Material>(materials + "M_Sunstone.mat");
            Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
            stair.wood = AssetIO.SaveMaterial(materials + "Sunwood_Plank.mat", Hex("#B07B4F"), null, 0.18f, Color.black, false);
            stair.beam = AssetIO.SaveMaterial(materials + "Sunwood_Beam.mat", Hex("#6E4631"), null, 0.12f, Color.black, false);
            stair.rope = AssetIO.SaveMaterial(materials + "Sunwood_Rope.mat", Hex("#D6B386"), null, 0.05f, Color.black, false);
            stair.brass = AssetIO.SaveMaterial(materials + "Sunwood_Brass.mat", Hex("#E2B04F"), null, 0.55f, Hex("#E2B04F") * 0.12f, false);
            stair.lanternGlow = AssetIO.SaveMaterial(materials + "Sunwood_LanternGlow.mat", Hex("#FFE3A8"), null, 0.3f, Hex("#FFB347") * 1.2f, false);
            var flagHex = new[] { "#EF9B7F", "#7FC6C1", "#F4B860", "#8DC26F", "#FFF4DF", "#B99BD8" };
            stair.flags = new Material[flagHex.Length];
            for (int i = 0; i < flagHex.Length; i++)
                stair.flags[i] = AssetIO.SaveMaterial(materials + "Sunwood_Flag" + i + ".mat", Hex(flagHex[i]), null, 0.15f, Hex(flagHex[i]) * 0.06f, false);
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

        static void BuildPassage(StageContext ctx, VineBridgeGrow ropeBridge)
        {
            Vector3 At(string waypoint) => ctx.waypoints.Find(waypoint).localPosition;
            var passageRoot = Group(ctx, "Ruins passage", Vector3.zero);
            var passage = passageRoot.gameObject.AddComponent<RuinsPassage>();
            passage.lift = ctx.puzzle.Find("CounterweightLift").GetComponent<CounterweightLift>();
            passage.stair = ctx.puzzle.Find("Sunstone stair").GetComponent<SunstoneStair>();
            passage.glass = ctx.puzzle.Find("SkyGlass").GetComponent<SkyGlassReveal>();
            var lens = ctx.puzzle.Find("Switch_SkyGlass");
            passage.lensSwitch = lens.gameObject.AddComponent<WeightZone>();

            var barrier = ctx.puzzle.Find("Barrier").GetComponent<PuzzleLink>();
            barrier.latch = true;
            barrier.onHint = "The sandstorm clears and the barrier sinks. Ember, wait for the rope bridge to grow.";
            barrier.onObjective = "Cross the rope bridge when it grows, then send the sun seed to the waygate.";
            var plate = (WeightPlate)barrier.sensors[0];
            plate.tooLightHint = "This plate needs Heavy Tide (.) to clear the storm.";
            passage.stormLatch = barrier;
            passage.ropeBridge = ropeBridge;

            Vector3 stoneStart = At("WP_StoneStart"), stoneEnd = At("WP_StoneEnd"), glassEnd = At("WP_GlassEnd");
            passage.terraceHeight = At("WP_TerraceA").y;
            passage.terraceStart = Mathf.Min(At("WP_TerraceRamp").z - 1.6f, At("WP_TerraceA").z - 1.8f) - 0.25f;
            float nearRim = stoneStart.z + 1.4f, farRim = stoneEnd.z - 2f;
            passage.channelMid = (nearRim + farRim) * 0.5f;
            passage.stoneLanding = farRim + 0.85f;
            passage.glassLanding = glassEnd.z - 0.85f;

            passage.entryReturn = Recovery("Entry return", At("WP_EntryStart"));
            passage.glassReturn = Recovery("Sky-glass bank return", At("WP_GlassStart"));
            passage.stoneReturn = Recovery("Stone bank return", stoneStart);
            Transform Recovery(string name, Vector3 at)
            {
                var bank = StageKit.Group(passageRoot, name);
                bank.localPosition = at;
                return bank;
            }

            var gust = Group(ctx, "Sandstorm headwind", P(stoneStart.x, stoneStart.y, passage.channelMid));
            BiomeKit.Box(gust.gameObject, P(0, 2.5f, 0), P(3.75f, 7f, farRim - nearRim + 1.4f), true);
            var wind = gust.gameObject.AddComponent<WindStream>();
            wind.localDirection = Vector3.back;
            wind.strength = 15.5f;

            var plume = Group(ctx, "Sandstorm", P(stoneStart.x, stoneStart.y + 1.35f, farRim + 0.15f));
            var storm = plume.gameObject.AddComponent<RuinsSandstorm>();
            storm.headwind = wind;
            storm.latch = barrier;
            storm.sandShader = AssetDatabase.LoadAssetAtPath<Shader>(AssetIO.Root + "/Materials/RuinsSandstorm.shader");
            ctx.puzzle.Find("Sunrail waygate").GetComponent<SunsealWaygate>().passage = passage;
        }

        /// <summary>Who-does-this highlights: amber = Ember, blue = Tide, both colours = either one / both together.</summary>
        static void BuildRoleCues(StageContext ctx, SunstoneStair stair, GameObject glass, GameObject portal)
        {
            var E = RoleCue.Role.Ember; var Td = RoleCue.Role.Tide; var B = RoleCue.Role.Both;
            var stairDone = stair.GetComponent<PuzzleLink>();
            var barrierDone = ctx.puzzle.Find("Barrier").GetComponent<PuzzleLink>();
            var gateOpen = portal.transform.Find("Swirl").gameObject;

            // sunken courtyard: Tide sinks in the cistern, Ember rides the piston and works the pump
            RoleCueKit.AtWaypoint(ctx, "WP_Cistern", Td, 1.1f);
            RoleCueKit.AtWaypoint(ctx, "WP_Piston", E, 0.95f);
            RoleCueKit.AtWaypoint(ctx, "WP_Pump", E, 0.9f);

            RoleCueKit.AtWaypoint(ctx, "WP_RampSwitch", B, 0.75f).doneLink = stairDone;

            // lens vault: only Tiny Ember fits through the bent bars
            var hole = RoleCueKit.AtWaypoint(ctx, "WP_VaultHole", E, 0.6f, new Vector3(0, 0, -0.45f));
            hole.showColumn = false; hole.doneWhenActive = glass;
            RoleCueKit.AtWaypoint(ctx, "WP_VaultIn", E, 0.7f).doneWhenActive = glass;

            // sky-glass for Feather Tide; the heavy plate is Tide's; the rope bridge is Ember's
            RoleCueKit.AtWaypoint(ctx, "WP_GlassStart", Td, 0.85f);
            RoleCueKit.AtWaypoint(ctx, "WP_Plate", Td, 1.0f).doneLink = barrierDone;
            RoleCueKit.AtWaypoint(ctx, "WP_StoneStart", E, 0.85f);

            // sun seed relay
            RoleCueKit.AtWaypoint(ctx, "WP_SeedRelease", Td, 1.0f).doneWhenActive = gateOpen;
            RoleCueKit.AtWaypoint(ctx, "WP_RailLever", E, 1.1f).doneWhenActive = gateOpen;

            foreach (var cue in ctx.puzzle.Find("Role cues").GetComponentsInChildren<RoleCue>())
                cue.showGem = false;
        }

        static void BuildSunrail(StageContext ctx, GameObject portal)
        {
            var root = Group(ctx, "Sunrail waygate", Vector3.zero);
            var puzzle = root.gameObject.AddComponent<SunsealWaygate>();
            var frame = ctx.environment.Find("CounterweightLift_Frame");
            var deck = ctx.environment.Find("CounterweightLift_Platform");
            var mosaic = ctx.environment.Find("RuinsMosaic");
            var frameAt = ctx.level.InverseTransformPoint(frame.position);
            var tideAt = frameAt + P(1.55f, 0, -1.95f);
            var emberAt = ctx.level.InverseTransformPoint(mosaic.position) - P(2.45f, 0.01f, 0);
            puzzle.tidePad = SunrailStation(root, "Tide release", tideAt, 2.9f);
            var plate = BiomeKit.Model(ctx, R + "PressurePlate", puzzle.tidePad.transform,
                P(0, -0.19f, 0), 0f, 1.12f, "Cradle release", false);
            puzzle.pressTop = BiomeKit.Part(plate, "Top");
            var cap = BiomeKit.LocalBounds(puzzle.pressTop.gameObject, puzzle.pressTop);
            var blue = AssetDatabase.LoadAssetAtPath<Material>(AssetIO.Root + "/Materials/M_Crystal_Blue.mat");
            Detail(puzzle.pressTop, "Blue winch inlay", PrimitiveType.Cylinder, P(cap.center.x, cap.max.y + 0.008f, cap.center.z),
                P(0.91f, 0.022f, 0.91f), Vector3.zero, blue);

            deck.SetParent(root, true);
            StageKit.ClearStatic(deck.gameObject);
            foreach (var collider in deck.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(collider);
            var deckBounds = BiomeKit.LocalBounds(deck.gameObject, root);
            // the cradle hangs higher so the seed has a real ramp to roll down once it is lowered
            float deckLift = Mathf.Clamp(deckBounds.min.y - frameAt.y, 1.9f, 2.3f);
            deck.localPosition += Vector3.up * (frameAt.y + deckLift - deckBounds.min.y);
            deckBounds = BiomeKit.LocalBounds(deck.gameObject, root);
            var frameBounds = BiomeKit.LocalBounds(frame.gameObject, root);
            puzzle.deck = deck;
            puzzle.deckTravel = 0.8f;
            float seedY = deckBounds.max.y + 0.45f;
            puzzle.ropes = new Transform[2];
            puzzle.ropeTops = new Vector3[2];
            puzzle.ropeDeckEyes = new Vector3[2];
            var timber = frame.GetComponentInChildren<MeshRenderer>().sharedMaterials[1];
            for (int i = 0; i < puzzle.ropes.Length; i++)
            {
                float z = deckBounds.center.z + (i == 0 ? -1f : 1f) * deckBounds.extents.z * 0.68f;
                Vector3 eye = P(deckBounds.center.x, deckBounds.max.y, z);
                Vector3 top = P(frameBounds.center.x, frameBounds.max.y - 0.15f,
                    Mathf.Clamp(z, frameBounds.min.z + 0.12f, frameBounds.max.z - 0.12f));
                var rope = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rope.name = "Winch rope " + (i + 1);
                rope.transform.SetParent(root, false);
                rope.transform.localPosition = (top + eye) * 0.5f;
                rope.transform.localRotation = Quaternion.FromToRotation(Vector3.up, top - eye);
                rope.transform.localScale = P(0.05f, Vector3.Distance(top, eye) * 0.5f, 0.05f);
                rope.GetComponent<MeshRenderer>().sharedMaterial = timber;
                Object.DestroyImmediate(rope.GetComponent<Collider>());
                puzzle.ropes[i] = rope.transform;
                puzzle.ropeTops[i] = top;
                puzzle.ropeDeckEyes[i] = deck.InverseTransformPoint(root.TransformPoint(eye));
            }

            var fork = BiomeKit.Model(ctx, R + "Sunrail_Turntable", root, emberAt, 0f, 1f, "Sandstone junction", false);
            puzzle.guide = BiomeKit.Part(fork, "Guide");
            var deckCenter = P(deckBounds.center.x, frameAt.y, deckBounds.center.z);
            // the ramp starts just past the cradle's corner, a little below where the tipped seed rolls off
            var railStart = Vector3.MoveTowards(deckCenter, emberAt, 1.5f);
            railStart.y = seedY - puzzle.deckTravel - 0.45f - 0.57f;
            Vector3 incoming = Vector3.ProjectOnPlane(emberAt - railStart, Vector3.up).normalized;
            var gateAt = ctx.level.InverseTransformPoint(portal.transform.position);
            var receiver = gateAt + P(0, 0, -0.78f);
            Vector3 outgoing = (receiver - emberAt).normalized;
            // rails stop at the junction's outer ring and at the receiver pedestal (0.53 m) instead of cutting into them
            var forkBounds = BiomeKit.LocalBounds(fork, root);
            float forkRadius = Mathf.Max(0.92f, Mathf.Max(forkBounds.extents.x, forkBounds.extents.z) + 0.03f);
            AddRails(ctx, root, railStart, emberAt - incoming * forkRadius + P(0, 0.19f, 0));
            AddRails(ctx, root, emberAt + outgoing * forkRadius + P(0, 0.19f, 0),
                receiver - outgoing * 0.57f + P(0, 0.06f, 0));

            var brass = frame.GetComponentInChildren<MeshRenderer>().sharedMaterials[2];
            var sandstone = AssetDatabase.LoadAssetAtPath<Material>(AssetIO.Root + "/Materials/M_Sunstone.mat");
            Detail(root, "Seed receiver pedestal", PrimitiveType.Cylinder, receiver + P(0, 0.06f, 0),
                P(1.06f, 0.105f, 1.06f), Vector3.zero, sandstone);
            Detail(root, "Seed receiver inlay", PrimitiveType.Cylinder, receiver + P(0, 0.169f, 0),
                P(0.82f, 0.028f, 0.82f), Vector3.zero, brass);
            puzzle.seed = BiomeKit.Model(ctx, R + "Sunrail_Seed", root, P(deckCenter.x, deckBounds.max.y + 0.45f, deckCenter.z),
                0f, 1f, "Sun seed", false).transform;
            puzzle.guide.localRotation = Quaternion.LookRotation(-incoming, Vector3.up);
            puzzle.guideExit = Quaternion.LookRotation(outgoing, Vector3.up);
            puzzle.railHead = railStart + P(0, 0.57f, 0);
            puzzle.junction = emberAt + P(0, 0.81f, 0);
            puzzle.socket = receiver + P(0, 0.63f, 0);

            puzzle.exitTrigger = portal.GetComponent<Collider>();
            puzzle.exitTrigger.enabled = false;
            puzzle.portalSurface = portal.transform.Find("Swirl");
            puzzle.portalSurface.gameObject.SetActive(false);
            puzzle.portalLight = portal.GetComponentInChildren<Light>(true);
            puzzle.portalLight.enabled = false;
            puzzle.lightShader = AssetDatabase.LoadAssetAtPath<Shader>(AssetIO.Root + "/Materials/SunsealLight.shader");
            puzzle.pull = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetIO.Root + "/Audio/SFX_DoorRumble.wav");
            puzzle.ignition = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetIO.Root + "/Audio/SFX_DoorUnlock.wav");

            // Ember gets a plate of their own beside the turntable, so the rolling seed never runs through Ember
            var front = gateAt + P(0, 0, -1.65f);
            var leverAt = EmberPlateSpot(root, emberAt, -incoming, outgoing, front, receiver, tideAt);
            bool separatePlate = (leverAt - emberAt).sqrMagnitude > 0.01f;
            puzzle.emberPad = SunrailStation(root, "Ember rail lever", leverAt, separatePlate ? 2.2f : 2.8f);
            if (separatePlate)
            {
                var turnPlate = BiomeKit.Model(ctx, R + "PressurePlate", puzzle.emberPad.transform,
                    P(0, -0.19f, 0), 0f, 0.86f, "Rail turn plate", false);
                puzzle.leverTop = BiomeKit.Part(turnPlate, "Top");
                var leverCap = BiomeKit.LocalBounds(puzzle.leverTop.gameObject, puzzle.leverTop);
                var amber = AssetDatabase.LoadAssetAtPath<Material>(AssetIO.Root + "/Materials/M_Crystal_Gold.mat");
                Detail(puzzle.leverTop, "Amber turn inlay", PrimitiveType.Cylinder, P(leverCap.center.x, leverCap.max.y + 0.008f, leverCap.center.z),
                    P(0.91f, 0.022f, 0.91f), Vector3.zero, amber ? amber : brass);
            }
            BiomeKit.Log($"Ruins V2: Ember turn plate at {leverAt} ({(separatePlate ? "beside" : "on")} the turntable at {emberAt})");
            puzzle.thud = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetIO.Root + "/Audio/SFX_DoorThud.wav");

            StageKit.Hint(ctx, emberAt + P(0, 0, -1.55f), P(10f, 2, 2.8f),
                "Tide: stand on the blue ring to drop the sun seed. Ember: stand on the amber plate to turn the rail. Either can go first.", 8f);
            StageKit.KeepClear(ctx, tideAt, 1.5f, 1.5f);
            StageKit.KeepClear(ctx, emberAt, 1.75f, 1.75f);
            StageKit.KeepClear(ctx, leverAt, 1.3f, 1.3f);
            WP(ctx, "WP_SeedRelease", tideAt);
            WP(ctx, "WP_RailLever", leverAt);
            WP(ctx, "WP_WaygateFront", gateAt + P(0, 0, -1.65f));
        }

        /// <summary>
        /// Finds open, flat ground for Ember's turn plate on the side of the turntable away from both rails,
        /// where walking there from the waygate does not cross the turntable. Falls back to the turntable itself.
        /// </summary>
        static Vector3 EmberPlateSpot(Transform root, Vector3 turntable, Vector3 railIn, Vector3 railOut, Vector3 front, Vector3 receiver, Vector3 tide)
        {
            Physics.SyncTransforms();
            railIn.y = 0; railOut.y = 0;
            Vector3 away = -(railIn.normalized + railOut.normalized).normalized;
            foreach (float turn in new[] { 0f, -25f, 25f, -45f, 45f, -65f, 65f })
                foreach (float distance in new[] { 2.4f, 2.7f, 2.2f })
                {
                    Vector3 spot = turntable + Quaternion.Euler(0, turn, 0) * away * distance;
                    if (Vector3.Distance(spot, receiver) < 2.0f || Vector3.Distance(spot, tide) < 3.2f) continue;
                    if (SegmentDistance(turntable, front, spot) < 1.8f) continue;   // the walk from the waygate skirts the turntable
                    Vector3 world = root.TransformPoint(spot);
                    var hits = Physics.RaycastAll(world + Vector3.up * 3f, Vector3.down, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        .Where(h => !h.collider.transform.IsChildOf(root)).OrderBy(h => h.distance).ToArray();
                    if (hits.Length == 0) continue;
                    float ground = root.InverseTransformPoint(hits[0].point).y;
                    if (Mathf.Abs(ground - turntable.y) > 0.22f) continue;
                    bool rimOk = true;
                    for (int k = 0; k < 8 && rimOk; k++)
                    {
                        Vector3 edge = world + Quaternion.Euler(0, k * 45f, 0) * root.forward * 1.05f;
                        rimOk = Physics.Raycast(edge + Vector3.up * 3f, Vector3.down, out var rim, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                            && !rim.collider.transform.IsChildOf(root) && Mathf.Abs(root.InverseTransformPoint(rim.point).y - turntable.y) < 0.25f;
                    }
                    if (!rimOk) continue;
                    var blockers = Physics.OverlapSphere(world + Vector3.up * 0.95f, 0.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    if (blockers.Length > 0) continue;
                    spot.y = turntable.y;
                    return spot;
                }
            return turntable;
        }

        static float SegmentDistance(Vector3 point, Vector3 a, Vector3 b)
        {
            point.y = a.y = b.y = 0;
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(point - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector3.Distance(point, a + ab * t);
        }

        static void AddRails(StageContext ctx, Transform root, Vector3 from, Vector3 to)
        {
            Vector3 run = to - from;
            float distance = run.magnitude;
            int pieces = Mathf.Max(1, Mathf.RoundToInt(distance / 1.16f));
            for (int i = 0; i < pieces; i++)
            {
                Vector3 center = Vector3.Lerp(from, to, (i + 0.5f) / pieces);
                var tile = BiomeKit.Model(ctx, R + "Sunrail_Channel", root, center, 0f, 1f, "Sandstone sunrail");
                tile.transform.localRotation = Quaternion.LookRotation(run, Vector3.up);
                tile.transform.localScale = P(1f, 1f, distance / (pieces * 1.2f) * 0.98f);
                StageKit.KeepClear(ctx, center, 0.68f, 0.68f);
                Pier(tile);
            }

            // A raised rail piece gets a sandstone pier with a brass cap so it rests on something.
            void Pier(GameObject tile)
            {
                Physics.SyncTransforms();
                var b = BiomeKit.LocalBounds(tile, root);
                var down = Physics.RaycastAll(root.TransformPoint(P(b.center.x, b.min.y + 0.05f, b.center.z)), Vector3.down, 3f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    .Where(h => !h.collider.transform.IsChildOf(root)).OrderBy(h => h.distance).ToArray();
                if (down.Length == 0) return;
                float ground = root.InverseTransformPoint(down[0].point).y;
                float gap = b.min.y - ground;
                if (gap < 0.1f) return;
                var stone = AssetDatabase.LoadAssetAtPath<Material>(AssetIO.Root + "/Materials/M_Sunstone.mat");
                var frame = ctx.environment.Find("CounterweightLift_Frame");
                var brass = frame ? frame.GetComponentInChildren<MeshRenderer>().sharedMaterials[2] : stone;
                float h = gap + 0.06f;
                Detail(root, "Sunrail pier", PrimitiveType.Cube, P(b.center.x, ground + h * 0.5f - 0.04f, b.center.z),
                    P(0.56f, h, 0.46f), tile.transform.localEulerAngles.y * Vector3.up, stone);
                Detail(root, "Sunrail pier base", PrimitiveType.Cube, P(b.center.x, ground + 0.03f, b.center.z),
                    P(0.72f, 0.1f, 0.6f), tile.transform.localEulerAngles.y * Vector3.up, stone);
                Detail(root, "Sunrail pier cap", PrimitiveType.Cube, P(b.center.x, b.min.y - 0.02f, b.center.z),
                    P(0.62f, 0.05f, 0.52f), tile.transform.localEulerAngles.y * Vector3.up, brass);
            }
        }

        static WeightZone SunrailStation(Transform parent, string name, Vector3 at, float width)
        {
            var obj = StageKit.Group(parent, name);
            obj.localPosition = at;
            BiomeKit.Box(obj.gameObject, P(0, 0.8f, 0), P(width, 1.6f, width), true);
            return obj.gameObject.AddComponent<WeightZone>();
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

            // Sanctum: sky-glass to the west and the rope bridge to the east.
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

            // ================================================================ 0. sunken courtyard: a new start island 3.6 m below the entry
            // (quicksand pit + Sun Pillar + sun pump; see SandCistern). Its far rim stops 1.55 m short of the
            // entry island's near rim; the pillar stands on that rim and rises to a balcony on the entry island.
            const float Low = -3.6f, pistonX = 0.5f;
            var sunken = BiomeKit.Island(ctx, R + "Isle_Court_M_A", P(pistonX - 1f, Low, 0), 180f);
            float entryNear = Rim(entry, pistonX, -1);
            float sunkenZ = entryNear - 1.55f - Rim(sunken, pistonX, +1);
            ForestV2Stage.MoveIsland(sunken, P(pistonX - 1f, Low, sunkenZ));
            float sunkenFar = Rim(sunken, pistonX, +1);
            var sunkenC = sunken.center;
            const float pitHalf = SandCisternKit.Inner * 0.5f;
            var basinAt = P(sunkenC.x, Low, sunkenFar - 6.8f);
            var pistonAt = P(pistonX, Low, sunkenFar - 1.05f);
            var ledgeAt = P(pistonX, 0, sunkenFar + 0.92f);
            var pumpAt = P(pistonX + 2.4f, 0, entryNear + 1.6f);
            var geyserLanding = P(pistonX - 2.6f, 0, entryNear + 2.0f);
            BiomeKit.Log($"Ruins V2: sunken courtyard z {sunkenZ:0.00}, far rim {sunkenFar:0.00}, entry near rim {entryNear:0.00}, basin {basinAt}, piston {pistonAt}");

            // ================================================================ players
            var spawn = P(sunkenC.x + 4.5f, Low + 0.55f, sunkenC.z - 3.5f);
            StageKit.SpawnPlayer(ctx, spawn);
            StageKit.CreateCamera(ctx);
            StageKit.CreateKillZone(ctx);
            BiomeKit.PortalParts(ctx, R + "Portal_Gold_Frame", R + "Portal_Gold_Surface", P(sunkenC.x + 6.8f, Low, sunkenC.z - 4.6f), 20f);

            // the rune channel from the pump runs to the cliff edge, down the cliff, across a little stone trough
            // over the gap and along the courtyard floor to the pit's corner
            var pumpRoute = new[] {
                pumpAt + P(0, 0, -0.95f), P(pumpAt.x, 0, entryNear - 0.15f), P(pumpAt.x, Low, entryNear - 0.15f),
                P(pumpAt.x, Low, sunkenFar - 0.5f), P(basinAt.x + pitHalf + 1.0f, Low, basinAt.z + pitHalf - 0.6f) };
            var pit = SandCisternKit.Build(ctx, sunken, basinAt, pistonAt, ledgeAt, pumpAt, geyserLanding, pumpRoute);
            float sandY = pit.sandY;
            pistonAt.y = pit.pistonGround;
            var pitEdge = basinAt + P(0, 0, -pitHalf - 1.4f);
            StageKit.Hint(ctx, pitEdge, P(3f, 2, 2.4f), "Quicksand! Anything heavy sinks right in... and anything lighter floats.", 7f);
            StageKit.Hint(ctx, pistonAt + P(0, 0, -2.4f), P(3f, 2, 2.4f), "The Sun Pillar is wired to the bottom of the quicksand. Press the bottom hard enough and it rises.", 7f);
            StageKit.Hint(ctx, P(pistonX, 0, entryNear + 1.3f), P(3f, 2, 2f), "A sun pump! Stomp it hard to blast a geyser out of the quicksand below.", 7f);

            // ================================================================ 1. seesaw lift + sunstone stair
            var lift = BiomeKit.Lift(ctx, R + "CounterweightLift", P(liftX, -0.3f, entryRimLift - 0.9f), 0f, Up, 1.8f);
            FinishLift(lift);
            BuildLowerDock(lift, ctx.islands.GetComponentsInChildren<MeshCollider>());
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

            StageKit.Hint(ctx, P(spawn.x, Low, spawn.z), P(6, 2, 3), "Ember: HEIGHT (Q / E). Tide: WEIGHT (, / .).", 6f);
            StageKit.Hint(ctx, P(liftX, 0, entryRimLift - 3.2f), P(7, 2, 2.2f), "A seesaw lift! A platform only rises when the other side is MUCH heavier. Who is heavy, and who is light?", 8f);
            StageKit.Hint(ctx, stairApproach, P(3.4f, 2, 2f), "Follow the golden sparks. Whoever rode the lift up can wake the sunwood stair from above.", 6f);
            StageKit.Hint(ctx, switchAt, P(3, 2, 2.4f), "This rune builds the sunwood stair for your partner.", 5f);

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
            var glassGapS = new BiomeKit.Opening(P(glassX, Up, sNearG), 1.9f, true);
            var glassSwitch = BiomeKit.Switch(ctx, R + "SwitchButton", vault + P(0.8f, 0, -0.2f), 0f, null, null, "Switch_SkyGlass");
            var glassReveal = glass.AddComponent<SkyGlassReveal>();
            glassReveal.beam = beam;
            glassReveal.sparkMesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetIO.Root + "/Generated/VineBridge/TrailSeed.asset");
            glassReveal.sparkMaterial = AssetDatabase.LoadAssetAtPath<Material>(AssetIO.Root + "/Materials/M_Glow_Cyan.mat");
            glassReveal.assembly = lib.vineGrow;
            {
                string mats = AssetIO.Root + "/Materials/";
                var cyan = new Color(0.39f, 0.87f, 1f);
                glassReveal.pane = AssetIO.SaveMaterial(mats + "SkyGlass_Pane.mat", new Color(0.66f, 0.93f, 1f, 0.42f), null, 0.92f, cyan * 0.12f, true);
                glassReveal.ripple = AssetIO.SaveMaterial(mats + "SkyGlass_Ripple.mat", new Color(0.75f, 0.97f, 1f, 0.8f), null, 0.5f, cyan * 1.2f, true);
                glassReveal.gold = AssetIO.SaveMaterial(mats + "SkyGlass_Brass.mat", new Color(0.88f, 0.69f, 0.36f), null, 0.6f, new Color(0.88f, 0.69f, 0.36f) * 0.08f, false);
                glassReveal.stone = AssetIO.SaveMaterial(mats + "SkyGlass_Stone.mat", new Color(0.91f, 0.78f, 0.65f), null, 0.12f, Color.black, false);
                glassReveal.chime = lib.pickup;
            }

            RevealCueKit.Build(ctx, "SkyGlass", glassSwitch.transform, GlassCyan,
                new[] { vault + P(0.8f, 0, -0.2f), vault + P(-0.4f, 0, -0.5f), lensAt + P(0.5f, 0, -0.2f) },
                new[] { true, true, true }, glass, null, G(beam), 0.55f);
            RevealCueKit.Build(ctx, "Sunstone", rampSwitch.transform.parent, SunGold,
                new[] { switchAt, stairLanding, stairCrest + P(0, 0.12f, 0), stairStart + P(0, 0.18f, 0) },
                new[] { true, true, false, false }, null, sunstone.GetComponent<PuzzleLink>(), null, 0.6f);

            StageKit.Hint(ctx, vault + P(0, 0, -3.3f), P(3, 2, 2.2f), "Bent bars! Only someone tiny could squeeze into the lens vault. Ember, shrink (Q).", 6f);
            StageKit.Hint(ctx, vault + P(0.8f, 0, -0.2f), P(2.6f, 2, 2.4f), "The sky-glass lens! This switch lights it and its beam raises a glass bridge.", 5f);

            // ================================================================ 3. sky-glass for Feather, rope bridge behind the barrier
            var woodGapT = new BiomeKit.Opening(P(stoneX, Up, tFarS), 1.9f, true);
            var woodGapS = new BiomeKit.Opening(P(stoneX, Up, sNearS), 1.9f, true);
            const float ropeModelLength = 7.8f;
            float woodLength = sNearS - tFarS + 1.2f;
            var wood = BiomeKit.Bridge(ctx, S + "RopeBridge", P(stoneX, Up, (tFarS + sNearS) * 0.5f), 0f, ropeModelLength);
            wood.name = "RopeBridge (sanctum)";
            wood.transform.localScale = Vector3.one * (woodLength / ropeModelLength);
            var barrier = BiomeKit.Barrier(ctx, R + "Barrier_Gold", P(stoneX, Up, sNearS + 0.9f), 180f);
            var platePos = P((glassX + stoneX) * 0.5f + 1.2f, Up, sNearS + 2.6f);
            var plate = BiomeKit.Plate(ctx, R + "PressurePlate", R + "WeightTablet", platePos, 0f, 3f,
                "Too light! Tide, turn Heavy (.) to clear the storm.", RoleCue.TideColor, showWeightGems: false);
            BiomeKit.Link(barrier.root, new PuzzleSensor[] { plate }, true, G(wood), null, T(barrier.field), new Vector3(0, -3f, 0));
            var woodLife = BridgeLifeKit.Build(ctx, wood);
            var woodGrow = VineGrowKit.Build(ctx, wood, plate.gameObject, platePos, P(stoneX, Up, sNearS + 0.4f), System.Array.Empty<GameObject>());
            BridgeLifeKit.SetPlanks(woodLife, woodGrow.planks, woodGrow.leapTime + woodGrow.trailTime + woodGrow.growTime * 0.55f);
            woodGrow.grownHint = "The rope bridge is ready! Ember, cross to the sanctum.";
            wood.SetActive(false);
            StageKit.Hint(ctx, P(glassX, Up, tFarG - 1.4f), P(2.6f, 2, 2), "Sky-glass only holds a Feather. Tide, turn Feather (,) to cross!", 6f);
            StageKit.Hint(ctx, P(stoneX, Up, tFarS - 1.4f), P(2.6f, 2, 2), StormApproachHint, 7f);
            StageKit.Hint(ctx, platePos, P(3.4f, 2, 3f), StormPlateHint, 6f);

            var portal = BiomeKit.Portal(ctx, R + "Portal_Gold", P(0.6f, Up, sanctZ + 3.2f), 180f, null);

            // ================================================================ rails
            BiomeKit.Guard(ctx, entry, new BiomeKit.Opening(new Vector3(pa.x, 0, Rim(entry, pa.x, +1)), 1.9f),
                new BiomeKit.Opening(new Vector3(pb.x, 0, Rim(entry, pb.x, +1)), 1.9f), rampGap,
                new BiomeKit.Opening(P(pistonX, 0, entryNear), 1.3f));   // the piston ledge
            BiomeKit.Guard(ctx, sunken, new BiomeKit.Opening(P(pistonX, Low, sunkenFar), 1.4f));   // the piston stands on the rim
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

            CoopKit.Checkpoint(ctx, P(pistonX - 1.0f, 0, entryNear + 2.2f), P(7, 2, 2.4f));   // up from the sunken courtyard
            CoopKit.Checkpoint(ctx, P(liftX + 0.5f, Up, tNearLift + 2.0f), P(9, 2, 1.8f));
            CoopKit.Checkpoint(ctx, P(glassX, Up, sNearG + 1.6f), P(3, 2, 1.6f));
            CoopKit.Checkpoint(ctx, P(stoneX, Up, sNearS + 2.4f), P(4, 2, 1.6f));

            // ================================================================ trails
            // sunken courtyard: spawn -> pit edge, spawn -> Sun Pillar (round the pit's right side); entry: balcony / geyser pad -> the old start
            ForestV2Stage.Trail(ctx, R, P(spawn.x - 0.8f, Low, spawn.z + 0.2f), P((spawn.x + pitEdge.x) * 0.5f, Low, pitEdge.z - 0.5f), pitEdge + P(0.3f, 0, -0.3f));
            ForestV2Stage.Trail(ctx, R, P(spawn.x - 0.2f, Low, spawn.z + 0.9f), P(basinAt.x + pitHalf + 2.0f, Low, basinAt.z), pistonAt + P(0.6f, 0, -2.2f));
            ForestV2Stage.Trail(ctx, R, P(pistonX, 0, entryNear + 1.0f), P(-1.0f, 0, entryNear + 3.2f), P(-2.2f, 0, -2.8f));
            ForestV2Stage.Trail(ctx, R, P(-2.2f, 0, -2.8f), P(-1.0f, 0, -0.6f), P(liftX + 0.4f, 0, entryRimLift - 3.0f));
            ForestV2Stage.Trail(ctx, R, P(-0.6f, 0, -1.6f), P(2.6f, 0, -0.8f), P(rampX - 0.4f, 0, rampZ - 2.6f));
            ForestV2Stage.Trail(ctx, R, P(liftX + 0.6f, Up, tNearLift + 1.6f), P(1.0f, Up, tNearLift + 3.4f), P(rampX - 1.6f, Up, terraceNearRamp + 3.2f));
            ForestV2Stage.Trail(ctx, R, P(liftX - 0.4f, Up, tNearLift + 2.2f), P(vault.x + 1.6f, Up, vault.z - 5.6f), P(vault.x + 0.2f, Up, vault.z - 3.0f));
            ForestV2Stage.Trail(ctx, R, vault + P(4.8f, 0, -3.4f), glassApproach, P(glassX, Up, tFarG - 0.6f));
            ForestV2Stage.Trail(ctx, R, P(1.0f, Up, tNearLift + 3.8f), P(stoneX - 1.0f, Up, tFarS - 3.4f), P(stoneX, Up, tFarS - 0.6f));
            ForestV2Stage.Trail(ctx, R, P(glassX, Up, sNearG + 0.6f), P(glassX + 1.6f, Up, sNearG + 2.4f), P(platePos.x - 1.4f, Up, platePos.z));
            ForestV2Stage.Trail(ctx, R, P(stoneX, Up, sNearS + 1.6f), P(stoneX - 1.8f, Up, sanctZ + 1.0f), P(0.6f, Up, sanctZ + 2.0f));

            // ================================================================ solution waypoints (editor-only; RuinsV2Playtest)
            WP(ctx, "WP_Spawn", P(spawn.x, Low, spawn.z));
            WP(ctx, "WP_EntryStart", P(-3.0f, 0, -3.6f));   // the old start: where the passage returns shortcut-takers
            WP(ctx, "WP_CisternEdge", pitEdge);
            WP(ctx, "WP_PitRimA", basinAt + P(-1.4f, 0, -pitHalf - 0.6f));   // on the flagstone rim, outside the sand
            WP(ctx, "WP_PitRimB", basinAt + P(1.4f, 0, -pitHalf - 0.6f));
            WP(ctx, "WP_Cistern", P(basinAt.x, sandY, basinAt.z));
            WP(ctx, "WP_PistonFront", pistonAt + P(0, 0, -2.4f));
            WP(ctx, "WP_Piston", pistonAt);
            WP(ctx, "WP_Ledge", ledgeAt);
            WP(ctx, "WP_LedgeIn", P(pistonX, 0, entryNear + 1.4f));
            WP(ctx, "WP_PumpFront", pumpAt + P(0, 0, 2.8f));
            WP(ctx, "WP_Pump", pumpAt);
            WP(ctx, "WP_GeyserLanding", geyserLanding);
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
            var Tr = BiomeKit.Col.Trunk; var N = BiomeKit.Col.None;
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
            // the cradle hangs centred under the gantry beam: its posts stand 1.85 m either side of the frame's centre,
            // so any offset along the beam runs a post straight through the deck and the seed
            BiomeKit.Decor(ctx, R + "CounterweightLift_Platform", P(-6.6f, Up, sanctZ + 4.6f), 90f, 0.8f, N);
            BuildSunrail(ctx, portal);
            BuildPassage(ctx, woodGrow);
            BuildRoleCues(ctx, sunstone, glass, portal);
            PuzzleTidy.ClearPathsUnderPuzzle(ctx);

            BiomeKit.Islet(ctx, R + "RuinsIslet_01", P(-19f, -3f, 8f), 20f, 1.3f);
            BiomeKit.Islet(ctx, R + "RuinsIslet_02", P(19f, -2f, terraceZ), 140f, 1.3f);
            BiomeKit.Islet(ctx, R + "RuinsIslet_03", P(-18f, -4f, sanctZ), 260f, 1.2f);
            BiomeKit.Islet(ctx, R + "RuinsIslet_04", P(18f, -5f, 2f), 80f, 1.4f);

            BiomeKit.Scatter(ctx, new[] { R + "Ruin_Grass_Patch", R + "Sand_Buried_Tiles", R + "Courtyard_Pavers" }, 12);
            BiomeKit.EdgeClusters(ctx, new[] { R + "Isle_EdgeCluster_A", R + "Isle_EdgeCluster_B", R + "Isle_EdgeCluster_C" });
            BiomeKit.Scatter(ctx, new[] { F + "GrassTuft", F + "Flowers", F + "MeadowClover", R + "Ruin_Grass_Patch" }, 14);
            BiomeKit.Scatter(ctx, new[] { F + "Bush_A" }, 3, 0.8f, 1.0f, 2f);
            foreach (var (at, height) in new[] { (P(-2.4f, Up, sanctZ + 4.0f), 3.6f), (P(-7.6f, 0, -1.6f), 3.6f), (vault + P(1.9f, 0, 1.1f), 1.6f) })
            {
                var gem = BiomeKit.Decor(ctx, S + "RuneCrystal_Gem", at + P(0, height, 0), 0f, 0.9f, N);
                StageKit.ClearStatic(gem);
                gem.AddComponent<SpinAxis>().degreesPerSecond = 40f;
                gem.AddComponent<FloatBob>();
            }
            V2Dressing.Ruins(ctx);

            var hud = UIBuilder.BuildStageHud(lib, 2, GameFlow.StageTitles[1], "Balance each other up the ruins and reach the golden waygate together.", false);
            portal.GetComponent<ExitPortal>().completePanel = hud.completePanel;
            StageKit.Finish(ctx, false);
            BiomeKit.ReportUnused();
            BiomeKit.WriteLog(2);
        }
    }
}
