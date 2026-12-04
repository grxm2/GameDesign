using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Stage 3 STARLIGHT OBSERVATORY (Crystal Sanctuary islands, Docs/05_STAGE3_STARLIGHT_TH.md). Light, shadow and direction:
    ///   1. Wind causeway: the gale throws everyone off except Heavy Tide. On the far side she holds the plate by the
    ///      wind harp: the wind calms while she stands there, and Ember crosses.
    ///   2. Shadow bridge: the low moon lights the gap from the side. The bridge tiles are only solid inside the
    ///      shadow of a Giant Ember walking the 2.4 m moon ledge alongside, so Tide crosses in step with him.
    ///   3. Starlight mirrors: moon crystal -> Crescent (Heavy pad) -> Star (Giant pad) -> Sun (perch pad, reached by an
    ///      updraft that only blows while someone heavy holds its plate) -> receiver. Each press turns a mirror 90 deg.
    ///      When the light reaches the receiver, the light bridge to the islet forms.
    ///   4. Star chart: the 4-glyph order shows only while someone stands on the chart's plate (it reshuffles when they
    ///      leave); the other steps the glyph tiles on the islet in that order. Four stars light and the waygate opens.
    /// The sun of this stage is the moon: it shines along level +x, low (35 deg), so real shadows match the logic.
    /// Level space as in StageKit: x = screen down-right, z = screen up-right, y = up.
    /// </summary>
    public static class SanctuaryV2Stage
    {
        const string S = "Shared/", C = "Sanctuary/";
        const float MoonElevation = 35f;
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static GameObject[] G(params GameObject[] g) => g;
        static float Rim(BiomeKit.IslandHandle h, float x, int sign) => ForestV2Stage.RimZ(h, x, sign);
        static void WP(StageContext ctx, string name, Vector3 at) => StageKit.Waypoint(ctx, name, at);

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

        static GameObject Empty(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        /// <summary>The waygate the players arrive through: the star waygate, every star lit and its surface swirling.</summary>
        static void ArrivalGate(StageContext ctx, Vector3 at, float yaw)
        {
            var g = BiomeKit.Model(ctx, C + "StarWaygate", ctx.environment, at, yaw, 1f, "ArrivalWaygate", false);
            foreach (var sx in new[] { -1.42f, 1.42f }) BiomeKit.Box(g, new Vector3(sx, 1.6f, 0), new Vector3(0.6f, 3.2f, 0.7f));
            for (int i = 1; i <= 4; i++) { var dim = BiomeKit.Part(g, "Star_" + i); if (dim) dim.gameObject.SetActive(false); }
            var surface = BiomeKit.Part(g, "Surface");
            if (surface) foreach (var sr in surface.GetComponentsInChildren<MeshRenderer>()) sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            BiomeKit.Glow(g, new Vector3(0, 1.8f, 0.8f), new Color(0.85f, 0.8f, 1f), 4.5f, 0.8f);
            StageKit.KeepClear(ctx, at, 2.2f, 1.6f);
        }

        /// <summary>A pad that counts weight (or a Giant): model sunk so its top sits just above the ground, trigger zone, glow.</summary>
        static WeightPlate Pad(StageContext ctx, string rel, Transform parent, string name, Vector3 localPos, float required, bool giantOnly,
                               Vector3 zoneCenter, Vector3 zoneSize, Color color, string tooLight, float sink = 0.26f)
        {
            var root = Empty(parent, name, localPos);
            var model = BiomeKit.Model(ctx, rel, root.transform, new Vector3(0, -sink, 0), 0f, 1f, "Model", false);
            var zone = Empty(root.transform, "Zone", Vector3.zero);
            BiomeKit.Box(zone, zoneCenter, zoneSize, true);
            zone.AddComponent<WeightZone>();
            var wp = zone.AddComponent<WeightPlate>();
            wp.requiredWeight = required;
            wp.giantOnly = giantOnly;
            wp.plateAnimation = null;
            wp.pressTop = BiomeKit.Part(model, "Top");
            wp.pressDepth = 0.08f;
            wp.idleColor = color;
            wp.glow = BiomeKit.Glow(root, new Vector3(0, 0.7f, 0), color, 3.4f, 1.5f);
            wp.tooLightHint = tooLight;
            return wp;
        }

        /// <summary>One of the modeler's mirrors (Stand + Mirror). The Mirror part is wrapped in a pivot at its centre that MirrorTurner turns.</summary>
        static MirrorTurner Mirror(StageContext ctx, string rel, Transform parent, Vector3 localPos, Color glow)
        {
            var go = BiomeKit.Model(ctx, rel, parent, localPos, 0f, 1f, rel.Substring(rel.IndexOf('/') + 1), false);
            BiomeKit.Box(go, new Vector3(0, 1.1f, 0), new Vector3(1.3f, 2.2f, 1.3f));
            var part = BiomeKit.Part(go, "Mirror");
            var r = part.GetComponentInChildren<MeshRenderer>();
            var pivot = BiomeKit.Wrap(part, "MirrorPivot", r ? r.bounds.center : part.position);
            var mt = go.AddComponent<MirrorTurner>();
            mt.pivot = pivot;
            BiomeKit.Glow(go, new Vector3(0, 1.6f, -0.9f), glow, 3.2f, 1.1f);
            return mt;
        }

        /// <summary>Turns the pivot so that, at its target index, the mirror's +z points at 'next' (level space, yaw only).</summary>
        static void Aim(StageContext ctx, MirrorTurner m, Vector3 nextWorld, int startIndex, int targetIndex)
        {
            Vector3 a = ctx.level.InverseTransformPoint(m.pivot.position), b = ctx.level.InverseTransformPoint(nextWorld);
            float yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
            // the pivot's parent chain is level-aligned (no yaw), so local yaw = level yaw
            m.pivot.localRotation = Quaternion.Euler(0f, yaw - targetIndex * 90f, 0f);
            m.index = startIndex;
            m.targetIndex = targetIndex;
        }

        /// <summary>A six-segment bridge of light (hidden; SegmentReveal unfurls it from 'origin' when shown).</summary>
        static GameObject LightBridge(StageContext ctx, string name, Vector3 at, Transform origin)
        {
            var bridge = BiomeKit.Model(ctx, C + "LightBridge", ctx.bridges, at, 0f, 1f, name, false);
            var reveal = bridge.AddComponent<SegmentReveal>();
            reveal.origin = origin;
            reveal.lightShader = UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>(AssetIO.Root + "/Materials/SunsealLight.shader");
            reveal.chime = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(AssetIO.Root + "/Audio/SFX_Pickup.wav");
            reveal.segments = new GameObject[6];
            for (int i = 0; i < 6; i++)
            {
                var seg = BiomeKit.Part(bridge, $"Segment_{i + 1:00}");
                BiomeKit.Box(seg.gameObject, new Vector3(0, -0.16f, -2.5f + i), new Vector3(2.0f, 0.32f, 1.02f));
                reveal.segments[i] = seg.gameObject;
            }
            var rails = Empty(bridge.transform, "Rails (invisible)", Vector3.zero);
            foreach (var sx in new[] { -1.08f, 1.08f }) BiomeKit.Box(rails, new Vector3(sx, 0.7f, 0), new Vector3(0.16f, 1.4f, 5.6f));
            bridge.SetActive(false);
            StageKit.KeepClear(ctx, at, 1.3f, 3.4f);
            return bridge;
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
                sky = new Color(0.25f, 0.28f, 0.43f),
                sunColor = new Color(0.82f, 0.88f, 1f),
                sunIntensity = 1.1f,
                // the moon: travels along level +x (world yaw 45 + 90), low over the horizon
                sunEuler = new Vector3(MoonElevation, StageKit.LevelYaw + 90f, 0f),
                orthoSize = 10.5f,
                style = IslandStyle.Crystal,
            };
            var ctx = StageKit.Begin(lib, theme, 3);
            Vector3 moonLevel = new Vector3(Mathf.Cos(MoonElevation * Mathf.Deg2Rad), -Mathf.Sin(MoonElevation * Mathf.Deg2Rad), 0f);
            float moonTan = Mathf.Tan(MoonElevation * Mathf.Deg2Rad);

            // ================================================================ islands
            const float causeX = 0f, shadeX = 3.0f, portalX = 4.5f;
            const int shadeTiles = 7;
            const float giantCentre = 2.42f + 1.66f;                 // body centre of a Giant standing on the ledge
            float ledgeX = shadeX - giantCentre / moonTan;            // its shadow then falls on the bridge's centre line
            var start = BiomeKit.Island(ctx, C + "Isle_Terrace_S_A", P(0, 0, 0));
            var hub = BiomeKit.Island(ctx, C + "Isle_Hub_L", P(0, 0, 30));
            var court = BiomeKit.Island(ctx, C + "Isle_Court_M_A", P(0, 0, 60));
            var islet = BiomeKit.Island(ctx, C + "Isle_Terrace_S_B", P(0, 0, 80));
            var eclipse = BiomeKit.Island(ctx, C + "Isle_Court_M_A", P(0, 0, 110), 200f);
            float causeMid = Beyond(start, hub, causeX, 0f, 9.0f, 0.4f);
            float shadeMid = Beyond(hub, court, shadeX, shadeX, shadeTiles, 0.45f);
            float lightMid = Beyond(court, islet, portalX, portalX, 6.0f, 0.45f);
            float starMid = Beyond(islet, eclipse, portalX, portalX, 6.0f, 0.45f);
            float iFar = Rim(islet, portalX, +1), eNear = Rim(eclipse, portalX, -1), eFar = Rim(eclipse, portalX, +1);
            float ez = eclipse.center.z;
            float sRim = Rim(start, causeX, +1), hNear = Rim(hub, causeX, -1);
            float hFarShade = Rim(hub, shadeX, +1), cNearShade = Rim(court, shadeX, -1);
            float hFarLedge = Rim(hub, ledgeX, +1), cNearLedge = Rim(court, ledgeX, -1);
            float cFarPortal = Rim(court, portalX, +1), iNear = Rim(islet, portalX, -1);
            float hubZ = hub.center.z, cz = court.center.z, iz = islet.center.z;
            BiomeKit.Log($"Starlight: hub z {hubZ:0.00}, court z {cz:0.00}, islet z {iz:0.00}; ledge x {ledgeX:0.00}, shadow gap {cNearShade - hFarShade:0.00}, ledge gap {cNearLedge - hFarLedge:0.00}");
            BiomeKit.Log($"Eclipse isle: z {ez:0.00}, near rim {eNear:0.00}, far rim {eFar:0.00}; islet far rim {iFar:0.00}");

            var spawn = P(0f, 0.55f, -2.0f);
            StageKit.SpawnPlayer(ctx, spawn);
            StageKit.CreateCamera(ctx);
            StageKit.CreateKillZone(ctx);
            ArrivalGate(ctx, P(-2.35f, 0, -0.6f), -20f); // fully on the start island (was half over the edge)

            // ================================================================ 1. wind causeway + wind harp
            var causeway = BiomeKit.Model(ctx, C + "WindCauseway", ctx.bridges, P(causeX, -0.6f, causeMid), 0f, 1f, "WindCauseway");
            BiomeKit.BoxFromBounds(causeway);
            StageKit.KeepClear(ctx, P(causeX, 0, causeMid), 1.4f, 4.8f);
            var wind = BiomeKit.Wind(ctx, C + "WindStream", C + "WindStream_Calm", P(causeX, 0, causeMid), 0f, new Vector3(3.4f, 4.5f, hNear - sRim + 0.6f), Vector3.right);
            wind.wind.GetComponent<WindStream>().strength = 14f;   // a Giant (weight 2) is pushed at 7 m/s: faster than it walks
            // the old streak meshes are replaced by animated gust ribbons and flakes (visual only)
            foreach (var mr in wind.wind.GetComponentsInChildren<MeshRenderer>(true)) mr.enabled = false;
            foreach (var mr in wind.calm.GetComponentsInChildren<MeshRenderer>(true)) mr.enabled = false;
            var gustFx = new GameObject("WindGusts");
            gustFx.transform.SetParent(ctx.puzzle, false);
            var gusts = gustFx.AddComponent<WindGusts>();
            gusts.windStream = wind.wind;
            gusts.size = new Vector3(3.4f, 4.5f, hNear - sRim + 0.6f);
            gusts.localDirection = Vector3.right;
            gusts.lineShader = Shader.Find("Sprites/Default");
            var windPlatePos = P(causeX + 3.6f, 0, hNear + 2.6f);
            var windPlate = BiomeKit.Plate(ctx, C + "MoonPlate", null, windPlatePos, 0f, 3f,
                "Too light to still the harp. Tide, turn Heavy (.) and hold the plate.", RoleCue.TideColor);
            windPlate.transform.parent.name = "WindPlate";
            var harp = BiomeKit.Model(ctx, C + "WindHarp", ctx.puzzle, windPlatePos + P(2.6f, 0, 0.7f), -70f, 1f, "WindHarp", false);
            BiomeKit.Box(harp, new Vector3(0, 1.3f, 0), new Vector3(1.4f, 2.6f, 0.5f));
            var strings = BiomeKit.Part(harp, "Strings");
            var windControl = new GameObject("WindControl");
            windControl.transform.SetParent(ctx.puzzle, false);
            BiomeKit.Link(windControl, new PuzzleSensor[] { windPlate }, false, G(wind.calm), G(wind.wind, strings ? strings.gameObject : null), null, Vector3.zero,
                "The wind harp falls silent and the gale dies down. Ember, cross now!");

            StageKit.Hint(ctx, spawn, P(6, 2, 3), "Ember: HEIGHT (Q / E). Tide: WEIGHT (, / .).", 6f);
            StageKit.Hint(ctx, P(causeX, 0, sRim - 1.6f), P(4, 2, 2), "A gale across the causeway! Only someone very Heavy can walk through it...", 6f);
            StageKit.Hint(ctx, windPlatePos, P(3, 2, 2.4f), "Hold the harp's plate Heavy (.) to still the wind so Ember can cross.", 5f);

            // ================================================================ 2. the shadow bridge and the moon ledge
            var shade = Empty(ctx.puzzle, "ShadeBridge", P(shadeX, 0, shadeMid));
            var sb = shade.AddComponent<ShadeBridge>();
            sb.lightDirection = ctx.level.TransformDirection(moonLevel);
            sb.length = shadeTiles;
            sb.lightShader = UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>(AssetIO.Root + "/Materials/SunsealLight.shader");
            sb.hardenSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(AssetIO.Root + "/Audio/SFX_Click.wav");
            for (int i = 0; i < shadeTiles; i++)
            {
                var tile = BiomeKit.Model(ctx, C + "ShadeTile", shade.transform, P(0, -0.22f, -shadeTiles * 0.5f + 0.5f + i), 0f, 1f, "Tile_" + i, false);
                var st = tile.AddComponent<ShadeTile>();
                st.bridge = sb;
                st.solidCollider = BiomeKit.Box(tile, new Vector3(0, 0.11f, 0), new Vector3(1.98f, 0.22f, 1.0f));
                st.solidLook = BiomeKit.Part(tile, "Tile_Solid").gameObject;
                st.ghostLook = BiomeKit.Part(tile, "Tile_Ghost").gameObject;
            }
            var blob = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(blob.GetComponent<Collider>());
            blob.name = "ShadowDisc";
            blob.transform.SetParent(shade.transform, false);
            blob.transform.localScale = new Vector3(2.3f, 0.004f, 2.3f);
            blob.GetComponent<MeshRenderer>().sharedMaterial = AssetIO.SaveMaterial(AssetIO.Root + "/Materials/Shadow_Disc.mat",
                new Color(0.1f, 0.12f, 0.25f, 0.45f), null, 0f, new Color(0.05f, 0.1f, 0.2f), true);
            blob.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            blob.SetActive(false);
            sb.shadowBlob = blob.transform;
            StageKit.KeepClear(ctx, P(shadeX, 0, shadeMid), 1.4f, shadeTiles * 0.5f + 0.6f);

            float ledgeZ0 = hFarLedge - 1.6f, ledgeZ1 = cNearLedge + 1.0f, ledgeLen = ledgeZ1 - ledgeZ0;
            BiomeKit.Log($"  ledge z {ledgeZ0:0.00}..{ledgeZ1:0.00} (hub rim {hFarLedge:0.00}, court rim {cNearLedge:0.00}); islet rims z {iNear:0.00}..{Rim(islet, portalX, +1):0.00}");
            // the ledge is a row of 2 m floating moonstone columns (three variants), never stretched more than a few %
            var ledge = Empty(ctx.ruins, "MoonLedge", P(ledgeX, 0, (ledgeZ0 + ledgeZ1) * 0.5f));
            int segs = Mathf.Max(1, Mathf.RoundToInt(ledgeLen / 2f));
            float segLen = ledgeLen / segs;
            for (int i = 0; i < segs; i++)
            {
                var seg = BiomeKit.Model(ctx, C + "MoonLedge_Segment_" + "ABC"[(i * 2 + 1) % 3], ledge.transform,
                    P(0, 0, -ledgeLen * 0.5f + segLen * (i + 0.5f)), (i % 2) * 180f, 1f, "Segment_" + i);
                seg.transform.localScale = new Vector3(1f, 1f, segLen / 1.97f);
            }
            BiomeKit.Box(ledge, new Vector3(0, 1.21f, 0), new Vector3(2.4f, 2.42f, ledgeLen));    // only a Giant (jump 3.0) climbs 2.4 m
            StageKit.KeepClear(ctx, P(ledgeX, 0, (ledgeZ0 + ledgeZ1) * 0.5f), 1.6f, ledgeLen * 0.5f + 1.4f);

            // the moon crystal floats upstream of the light, over the void on the low-x side
            var shadeMidLevel = P(shadeX, 0, shadeMid);
            var moonPos = shadeMidLevel - moonLevel * (9.5f / Mathf.Sin(MoonElevation * Mathf.Deg2Rad)) + P(0, -3.6f, 0);
            var moon = BiomeKit.Model(ctx, C + "MoonCrystal", ctx.puzzle, moonPos, 0f, 1.3f, "MoonCrystal", false);
            foreach (var partName in new[] { "Crystal", "Halo" })
            {
                var part = BiomeKit.Part(moon, partName);
                if (!part) continue;
                var r = part.GetComponentInChildren<MeshRenderer>();
                var spin = BiomeKit.Wrap(part, partName + "Spin", r ? r.bounds.center : part.position).gameObject.AddComponent<SpinAxis>();
                spin.axis = Vector3.up; spin.degreesPerSecond = partName == "Halo" ? -14f : 6f;
            }
            BiomeKit.Glow(moon, new Vector3(0, 3.6f, 0), new Color(0.7f, 0.9f, 1f), 14f, 2.2f);
            var beamSource = Empty(moon.transform, "BeamSource", new Vector3(0, 3.6f, 0));
            moon.AddComponent<FloatBob>();

            StageKit.Hint(ctx, P(ledgeX, 0, ledgeZ0 - 2.0f), P(3, 2, 2.4f), "The moon ledge: only a Giant (E) can climb it. Walk it slowly: your shadow is Tide's bridge!", 7f);
            StageKit.Hint(ctx, P(shadeX, 0, hFarShade - 1.6f), P(3, 2, 2.2f), "These moon tiles only harden in a Giant's shadow. Tide, walk inside Ember's shadow.", 7f);

            // ================================================================ 3. the starlight mirrors on the court
            var mirrors = Empty(ctx.puzzle, "Mirrors", Vector3.zero).transform;
            var crescentAt = P(-5.4f, 0, cz + 0.2f);
            var starAt = P(8.0f, 0, cz - 0.6f);
            var vent = P(-3.4f, 0, cz + 2.2f);
            var perchAt = vent + P(0, 5.0f, 3.6f);
            var receiverAt = P(portalX + 3.2f, 0, cFarPortal - 2.0f);

            var crescent = Mirror(ctx, C + "Mirror_Crescent", mirrors, crescentAt, new Color(0.6f, 0.85f, 1f));
            var crescentPad = Pad(ctx, C + "MirrorBase_Heavy", mirrors, "CrescentPad", crescentAt + P(0, 0, -2.4f), 3f, false,
                new Vector3(0, 0.7f, 0), new Vector3(2.1f, 1.4f, 1.8f), new Color(0.44f, 0.85f, 0.94f), "The crescent pad wants three weights' worth. Tide, go Heavy (.)");
            crescent.sensor = crescentPad;
            crescent.firstTurnHint = "The crescent mirror turns a quarter. Step off and on again to keep turning it.";

            var star = Mirror(ctx, C + "Mirror_Star", mirrors, starAt, new Color(0.85f, 0.7f, 1f));
            var starPad = Pad(ctx, C + "MirrorBase_Giant", mirrors, "StarPad", starAt + P(0, 0, -2.5f), 0f, true,
                new Vector3(0, 0.9f, 0), new Vector3(2.3f, 1.8f, 2.0f), new Color(1f, 0.68f, 0.38f), "Only a Giant's footstep turns the star mirror. Ember, grow (E).");
            star.sensor = starPad;
            star.firstTurnHint = "The star mirror turns. Step off and back on to turn it again.";

            var perch = BiomeKit.Model(ctx, C + "MirrorPerch_Feather", mirrors, perchAt, 0f, 1f, "SunPerch", false);
            BiomeKit.Box(perch, new Vector3(0, -0.01f, 0), new Vector3(4.4f, 0.4f, 3.2f));
            var perchZone = Empty(perch.transform, "Zone", Vector3.zero);
            BiomeKit.Box(perchZone, new Vector3(0, 0.8f, -0.7f), new Vector3(2.2f, 1.4f, 1.4f), true);
            perchZone.AddComponent<WeightZone>();
            var perchPad = perchZone.AddComponent<WeightPlate>();
            perchPad.requiredWeight = 1f;
            perchPad.pressTop = BiomeKit.Part(perch, "Top");
            perchPad.pressDepth = 0.06f;
            perchPad.idleColor = new Color(0.82f, 0.95f, 1f);
            perchPad.glow = BiomeKit.Glow(perch, new Vector3(0, 0.7f, -0.7f), perchPad.idleColor, 3f, 1.4f);
            perchPad.tooLightHint = "A feather is too light to press the sun pad. Tide: Normal (.) presses it, then Feather (,) and Normal again.";
            var sun = Mirror(ctx, C + "Mirror_Sun", perch.transform, P(0, 0.19f, 0.8f), new Color(1f, 0.92f, 0.7f));
            sun.sensor = perchPad;
            sun.firstTurnHint = "The sun mirror turns! Feather (,) then Normal (.) again to turn it once more.";

            // the vent stays visible; only the wind column and its tubes sleep until the plate is held
            var updraftRoot = BiomeKit.Updraft(ctx, C + "Updraft", vent, 7.0f);
            var updraft = updraftRoot.transform.Find("Column").gameObject;
            var tubes = new System.Collections.Generic.List<GameObject> { updraft };
            foreach (var t in updraftRoot.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Wind_Tube", System.StringComparison.Ordinal)) tubes.Add(t.gameObject);
            foreach (var g in tubes) g.SetActive(false);
            var ventPlatePos = vent + P(3.0f, 0, -1.4f);
            var ventPlate = BiomeKit.Plate(ctx, C + "MoonPlate", null, ventPlatePos, 0f, 2f,
                "This plate wakes the updraft, but it needs a Giant or someone Heavy on it.", RoleCue.EmberColor);
            ventPlate.transform.parent.name = "VentPlate";
            var ventControl = Empty(ctx.puzzle, "VentControl", Vector3.zero);
            BiomeKit.Link(ventControl, new PuzzleSensor[] { ventPlate }, false, tubes.ToArray(), null, null, Vector3.zero,
                "The updraft blows while the plate is held. Tide, Feather (,) up to the sun mirror!");

            var receiver = BiomeKit.Model(ctx, C + "BeamReceiver", ctx.puzzle, receiverAt, 0f, 1f, "BeamReceiver", false);
            BiomeKit.Box(receiver, new Vector3(0, 1.0f, 0), new Vector3(1.6f, 2.0f, 1.6f));
            var core = BiomeKit.Part(receiver, "Core");
            var coreR = core ? core.GetComponentInChildren<MeshRenderer>() : null;
            var receiverPoint = Empty(receiver.transform, "BeamTarget", Vector3.zero).transform;
            receiverPoint.position = coreR ? coreR.bounds.center : receiver.transform.TransformPoint(new Vector3(0, 1.5f, 0));

            Aim(ctx, crescent, star.pivot.position, 3, 0);      // one Heavy press
            Aim(ctx, star, sun.pivot.position, 2, 0);           // two Giant presses
            Aim(ctx, sun, receiverPoint.position, 1, 0);        // three presses on the perch

            var beamsGo = Empty(ctx.puzzle, "StarBeams", Vector3.zero);
            var path = beamsGo.AddComponent<StarBeamPath>();
            path.source = beamSource.transform;
            path.mirrors = new[] { crescent, star, sun };
            path.receiver = receiverPoint;
            path.receiverGlow = BiomeKit.Glow(receiver, new Vector3(0, 1.6f, 0), new Color(0.7f, 0.95f, 1f), 6f, 0.3f);
            path.beams = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var b = BiomeKit.Model(ctx, C + "StarBeam", beamsGo.transform, Vector3.zero, 0f, 1f, "Beam_" + i, false);
                b.transform.localScale = new Vector3(1.6f, 1.6f, 1f);
                foreach (var r in b.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                path.beams[i] = b.transform;
                b.SetActive(false);      // StarBeamPath places and shows them at runtime
            }

            // the light bridge to the islet forms once the receiver is lit
            var lightBridge = LightBridge(ctx, "LightBridge", P(portalX, 0, lightMid), receiverPoint);
            BiomeKit.Link(beamsGo, new PuzzleSensor[] { path }, true, G(lightBridge), null, null, Vector3.zero,
                "The moonlight reaches the receiver! A bridge of light forms.", "Read the star chart together: one reads, the other steps the glyphs.");

            foreach (var at in new[] { crescentAt, starAt, receiverAt }) StageKit.KeepClear(ctx, at + P(0, 0, -1.0f), 1.6f, 2.6f);
            StageKit.KeepClear(ctx, vent, 1.6f, 1.6f);

            StageKit.Hint(ctx, P(shadeX, 0, cNearShade + 1.8f), P(5, 2, 2.4f), "Three mirrors must send the moonlight to the receiver. Each press turns one a quarter.", 7f);
            StageKit.Hint(ctx, ventPlatePos, P(3, 2, 2.4f), "Ember, hold this plate as a Giant so the updraft blows for Tide.", 6f);

            // ================================================================ 4. the star chart and the glyph tiles
            var chartAt = P(portalX - 3.6f, 0, cFarPortal - 2.2f);
            var chart = BiomeKit.Model(ctx, C + "StarChart", ctx.puzzle, chartAt, 180f, 1f, "StarChart", false);
            BiomeKit.Box(chart, new Vector3(0, 1.5f, 0), new Vector3(1.4f, 3.0f, 0.8f));
            var readZone = Empty(chart.transform, "ReadZone", new Vector3(0, 0, 1.7f));
            BiomeKit.Box(readZone, new Vector3(0, 0.8f, 0), new Vector3(1.6f, 1.6f, 1.6f), true);
            var reader = readZone.AddComponent<WeightZone>();
            var glyphs = chart.AddComponent<GlyphSequence>();
            glyphs.reader = reader;
            glyphs.readerTop = BiomeKit.Part(chart, "Top");
            glyphs.chartGlow = BiomeKit.Glow(chart, new Vector3(0, 2.0f, 0.9f), new Color(0.7f, 0.9f, 1f), 4f, 0.4f);
            string[] kinds = { "Crescent", "Star", "Sun", "Wave" };
            glyphs.icons = new GameObject[16];
            for (int slot = 0; slot < 4; slot++)
                for (int k = 0; k < 4; k++)
                {
                    // slots read left to right from the front (the chart faces the camera side)
                    var icon = BiomeKit.Model(ctx, C + "Glyph_" + kinds[k], chart.transform, new Vector3(0.84f - 0.56f * slot, 1.95f, 0.14f), 0f, 1f, $"Icon_{slot}_{kinds[k]}", false);
                    icon.SetActive(false);
                    glyphs.icons[slot * 4 + k] = icon;
                }

            var tilesRoot = Empty(ctx.puzzle, "GlyphTiles", P(portalX, 0, iz - 1.4f));
            Vector3[] tileOffsets = { P(-1.45f, 0, -1.1f), P(1.45f, 0, -1.1f), P(-1.45f, 0, 1.1f), P(1.45f, 0, 1.1f) };
            int[] tileKinds = { 1, 3, 0, 2 };     // Star, Wave / Crescent, Sun
            glyphs.tiles = new WeightZone[4];
            glyphs.tileSymbols = new int[4];
            glyphs.tileTops = new Transform[4];
            glyphs.tileGlows = new Light[4];
            for (int i = 0; i < 4; i++)
            {
                var t = BiomeKit.Model(ctx, C + "GlyphTile_" + kinds[tileKinds[i]], tilesRoot.transform, tileOffsets[i] + P(0, -0.16f, 0), 0f, 1f, "Tile_" + kinds[tileKinds[i]], false);
                var z = Empty(t.transform, "Zone", Vector3.zero);
                BiomeKit.Box(z, new Vector3(0, 0.8f, 0), new Vector3(1.3f, 1.4f, 1.2f), true);
                glyphs.tiles[i] = z.AddComponent<WeightZone>();
                glyphs.tileSymbols[i] = tileKinds[i];
                glyphs.tileTops[i] = BiomeKit.Part(t, "Top");
                glyphs.tileGlows[i] = BiomeKit.Glow(t, new Vector3(0, 0.6f, 0), new Color(0.6f, 0.9f, 1f), 2.4f, 0.5f);
            }
            StageKit.KeepClear(ctx, P(portalX, 0, iz - 1.4f), 2.6f, 2.2f);
            glyphs.readHint = "The chart shows the order only while you stand here. Call it out to your partner!";
            glyphs.rightHint = "A star lights on the waygate. Next glyph!";
            glyphs.wrongHint = "Wrong glyph: the stars go out. Start again from the first.";
            glyphs.doneHint = "All four stars are lit! A bridge of starlight reaches out to the Eclipse Isle.";

            // the star bridge from the islet to the Eclipse Isle forms when the four glyphs are stepped
            var starBridge = LightBridge(ctx, "StarBridge", P(portalX, 0, starMid), tilesRoot.transform);
            BiomeKit.Link(tilesRoot, new PuzzleSensor[] { glyphs }, true, G(starBridge), null, null, Vector3.zero,
                null, "Cross the star bridge and make an eclipse on the orrery.");

            // ================================================================ 5. the Eclipse Isle: the orrery and the star waygate
            float orreryZ = eNear + 4.6f;
            float waygateZ = Mathf.Min(orreryZ + 5.2f, eFar - 2.0f);
            var waygateAt = P(portalX, 0, waygateZ);
            var orreryAt = P(portalX, 0, orreryZ);
            var waygate = BiomeKit.Model(ctx, C + "StarWaygate", ctx.puzzle, waygateAt, 180f, 1f, "StarWaygate", false);
            foreach (var sx in new[] { -1.4f, 1.4f }) BiomeKit.Box(waygate, new Vector3(sx, BiomeKit.CapTop * 0.5f, 0), new Vector3(0.55f, BiomeKit.CapTop, 0.75f));
            glyphs.starsLit = new GameObject[4];
            for (int i = 0; i < 4; i++)
            {
                var lit = BiomeKit.Part(waygate, "StarLit_" + (i + 1));
                glyphs.starsLit[i] = lit ? lit.gameObject : null;
            }
            var surface = BiomeKit.Part(waygate, "Surface");
            if (surface) foreach (var sr in surface.GetComponentsInChildren<MeshRenderer>()) sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var exit = Empty(waygate.transform, "ExitPortal", Vector3.zero);
            BiomeKit.Box(exit, new Vector3(0, 1.3f, 0), new Vector3(2.0f, 2.6f, 1.4f), true);
            var exitPortal = exit.AddComponent<ExitPortal>();
            BiomeKit.Glow(exit, new Vector3(0, 1.6f, 0.8f), new Color(0.85f, 0.75f, 1f), 5f, 1.6f);
            exit.SetActive(false);
            if (surface) surface.gameObject.SetActive(false);
            float gateTop = BiomeKit.LocalBounds(waygate, ctx.puzzle).max.y;
            var orrery = EclipseKit.Build(ctx, orreryAt, waygate.transform, gateTop + 1.0f);
            BiomeKit.Link(waygate, new PuzzleSensor[] { orrery }, true, G(exit, surface ? surface.gameObject : null), null, null, Vector3.zero,
                null, "Step into the star waygate together.");
            StageKit.KeepClear(ctx, waygateAt, 2.0f, 1.6f);
            StageKit.KeepClear(ctx, orreryAt, 4.0f, 2.6f);
            Vector3 wheelAt = orreryAt + EclipseKit.WheelOffset, panAt = orreryAt + EclipseKit.PanOffset;

            StageKit.Hint(ctx, chartAt + P(0, 0, -1.7f), P(2.2f, 2, 2f), "Stand on the chart's plate to read the star order.", 5f);
            StageKit.Hint(ctx, P(portalX, 0, iNear + 1.4f), P(4, 2, 1.8f), "Step the glyph tiles in the order your partner reads from the star chart.", 6f);
            StageKit.Hint(ctx, P(portalX, 0, eNear + 1.4f), P(4, 2, 1.8f), "The orrery's moon must cast its shadow on the sun dial above the waygate.", 7f);
            StageKit.Hint(ctx, wheelAt + P(1.5f, 0, 0), P(1.4f, 2, 1.8f), "The moon wheel: only someone Tiny (Q) fits inside.", 5f);
            StageKit.Hint(ctx, panAt + P(0, 0, -1.8f), P(2.2f, 2, 1.4f), "The orrery leans. Something very Heavy on its balance pan would level it.", 5f);

            // ================================================================ rails + checkpoints
            BiomeKit.Guard(ctx, start, new BiomeKit.Opening(P(causeX, 0, sRim), 1.6f));
            BiomeKit.Guard(ctx, hub, new BiomeKit.Opening(P(causeX, 0, hNear), 1.6f), new BiomeKit.Opening(P(shadeX, 0, hFarShade), 1.3f),
                new BiomeKit.Opening(P(ledgeX, 0, hFarLedge), 1.7f));
            BiomeKit.Guard(ctx, court, new BiomeKit.Opening(P(shadeX, 0, cNearShade), 1.3f), new BiomeKit.Opening(P(ledgeX, 0, cNearLedge), 1.7f),
                new BiomeKit.Opening(P(portalX, 0, cFarPortal), 1.4f));
            BiomeKit.Guard(ctx, islet, new BiomeKit.Opening(P(portalX, 0, iNear), 1.4f), new BiomeKit.Opening(P(portalX, 0, iFar), 2.1f));
            BiomeKit.Guard(ctx, eclipse, new BiomeKit.Opening(P(portalX, 0, eNear), 1.8f));

            CoopKit.Checkpoint(ctx, P(causeX, 0, hNear + 1.6f), P(4, 2, 1.6f));
            CoopKit.Checkpoint(ctx, P((shadeX + ledgeX) * 0.5f, 0, cNearShade + 2.2f), P(9, 2, 1.6f));
            CoopKit.Checkpoint(ctx, P(portalX, 0, iNear + 1.0f), P(4, 2, 1.4f));
            CoopKit.Checkpoint(ctx, P(portalX, 0, eNear + 1.0f), P(4, 2, 1.4f));

            // ================================================================ trails + lanterns
            ForestV2Stage.Trail(ctx, C, P(0, 0, -1.2f), P(-0.4f, 0, 1.0f), P(causeX, 0, sRim - 0.5f));
            ForestV2Stage.Trail(ctx, C, P(causeX, 0, hNear + 0.6f), P(causeX + 1.0f, 0, hNear + 2.6f), P(windPlatePos.x - 1.6f, 0, windPlatePos.z));
            ForestV2Stage.Trail(ctx, C, P(causeX + 0.6f, 0, hNear + 3.2f), P(1.6f, 0, hubZ), P(shadeX, 0, hFarShade - 1.0f));
            ForestV2Stage.Trail(ctx, C, P(causeX - 0.4f, 0, hNear + 3.0f), P(ledgeX + 0.4f, 0, hubZ - 1.0f), P(ledgeX, 0, ledgeZ0 - 1.4f));
            ForestV2Stage.Trail(ctx, C, P(shadeX, 0, cNearShade + 0.8f), P(1.6f, 0, cz - 3.4f), P(crescentAt.x + 1.6f, 0, crescentAt.z - 2.6f));
            ForestV2Stage.Trail(ctx, C, P(shadeX + 0.6f, 0, cNearShade + 1.4f), P(5.4f, 0, cz - 3.0f), P(starAt.x - 1.6f, 0, starAt.z - 2.6f));
            ForestV2Stage.Trail(ctx, C, P(1.6f, 0, cz - 1.6f), P(1.4f, 0, cz + 2.4f), P(portalX, 0, cFarPortal - 1.2f));
            ForestV2Stage.Trail(ctx, C, P(portalX, 0, iNear + 0.5f), P(portalX, 0, iz - 2.6f));
            ForestV2Stage.Trail(ctx, C, P(portalX, 0, iz + 0.2f), P(portalX, 0, iFar - 0.5f));
            ForestV2Stage.Trail(ctx, C, P(portalX, 0, eNear + 0.5f), P(portalX, 0, orreryZ - 2.6f));
            ForestV2Stage.Trail(ctx, C, P(portalX + 0.6f, 0, orreryZ - 2.4f), wheelAt + P(1.5f, 0, -1.8f), wheelAt + P(1.5f, 0, 0));
            ForestV2Stage.Trail(ctx, C, P(portalX - 0.6f, 0, orreryZ - 2.4f), panAt + P(0, 0, -1.6f));
            foreach (var l in new[] { P(1.6f, 0, sRim - 1.4f), P(causeX - 1.6f, 0, hNear + 1.2f), P(shadeX + 1.9f, 0, hFarShade - 1.6f),
                                      P(shadeX + 1.9f, 0, cNearShade + 1.4f), P(portalX + 1.9f, 0, cFarPortal - 1.0f), P(portalX - 1.9f, 0, iNear + 1.2f),
                                      P(portalX + 1.9f, 0, eNear + 1.2f), P(portalX - 1.9f, 0, eNear + 1.2f) })
                Lantern(ctx, l);

            // ================================================================ solution waypoints (editor-only; SanctuaryV2Playtest)
            WP(ctx, "WP_Spawn", P(spawn.x, 0, spawn.z));
            WP(ctx, "WP_CauseStart", P(causeX, 0, sRim - 1.2f));
            WP(ctx, "WP_CauseEnd", P(causeX, 0, hNear + 1.6f));
            WP(ctx, "WP_WindPlate", windPlatePos);
            WP(ctx, "WP_HubMid", P(1.0f, 0, hubZ));
            WP(ctx, "WP_LedgeFront", P(ledgeX, 0, ledgeZ0 - 1.5f));
            WP(ctx, "WP_LedgeTop", P(ledgeX, 2.42f, ledgeZ0 + 1.0f));
            WP(ctx, "WP_LedgeEnd", P(ledgeX, 2.42f, ledgeZ1 - 0.9f));
            WP(ctx, "WP_LedgeDown", P(ledgeX + 0.6f, 0, ledgeZ1 + 2.8f));
            WP(ctx, "WP_ShadeStart", P(shadeX, 0, hFarShade - 1.2f));
            WP(ctx, "WP_ShadeIn", P(shadeX, 0, hFarShade + 1.0f));
            WP(ctx, "WP_ShadeEnd", P(shadeX, 0, cNearShade + 1.4f));
            WP(ctx, "WP_CourtMid", P(1.6f, 0, cz - 1.6f));
            WP(ctx, "WP_CrescentPad", crescentAt + P(0, 0, -2.4f));
            WP(ctx, "WP_CrescentOff", crescentAt + P(2.6f, 0, -2.4f));
            WP(ctx, "WP_StarPad", starAt + P(0, 0, -2.5f));
            WP(ctx, "WP_StarOff", starAt + P(-2.7f, 0, -2.5f));
            WP(ctx, "WP_VentPlate", ventPlatePos);
            WP(ctx, "WP_VentFront", vent + P(0, 0, -2.4f));
            WP(ctx, "WP_Vent", vent);
            WP(ctx, "WP_Perch", perchAt + P(0, 0.2f, -0.7f));
            WP(ctx, "WP_ChartRead", chartAt + P(0, 0, -1.7f));
            WP(ctx, "WP_BridgeFront", P(portalX, 0, cFarPortal - 1.4f));
            WP(ctx, "WP_IsletLanding", P(portalX, 0, iNear + 1.0f));
            WP(ctx, "WP_TileWalk", P(portalX, 0, iz - 1.4f));
            for (int i = 0; i < 4; i++) WP(ctx, "WP_Tile_" + kinds[tileKinds[i]], P(portalX, 0, iz - 1.4f) + tileOffsets[i]);
            WP(ctx, "WP_IsletFar", P(portalX, 0, iFar - 1.2f));
            WP(ctx, "WP_StarBridgeEnd", P(portalX, 0, eNear + 1.2f));
            WP(ctx, "WP_EclipseMid", orreryAt + P(0, 0, -2.6f));
            WP(ctx, "WP_WheelSide", wheelAt + P(1.5f, 0, -1.8f));
            WP(ctx, "WP_WheelFront", wheelAt + P(1.5f, 0, 0));
            WP(ctx, "WP_WheelIn", wheelAt);
            WP(ctx, "WP_PanFront", panAt + P(0, 0, -2.0f));
            WP(ctx, "WP_Pan", panAt);
            WP(ctx, "WP_GateLeft", panAt + P(0, 0, 2.8f));
            WP(ctx, "WP_GateRight", wheelAt + P(1.5f, 0, 2.8f));
            WP(ctx, "WP_Portal", waygateAt);

            // ================================================================ dressing
            var Tr = BiomeKit.Col.Trunk; var N = BiomeKit.Col.None;
            BiomeKit.Decor(ctx, C + "Tree_Twisted", P(-4.4f, 0, 1.6f), 20f, 0.9f, Tr);
            BiomeKit.Decor(ctx, C + "Tree_Violet_Fruit", P(4.4f, 0, 1.8f), 200f, 0.9f, Tr);
            BiomeKit.Decor(ctx, C + "CrystalCluster_Blue", P(3.8f, 0, -2.6f), 30f, 0.85f);
            BiomeKit.Decor(ctx, C + "Tree_Broadleaf_Teal", P(-9.0f, 0, hubZ - 3.0f), 60f, 0.85f, Tr);
            BiomeKit.Decor(ctx, C + "Tree_Tall_Teal", P(10.6f, 0, hubZ + 3.4f), 200f, 0.9f, Tr);
            BiomeKit.Decor(ctx, C + "CrystalCluster_Purple", P(-6.4f, 0, hubZ + 2.4f), 20f, 0.8f);
            BiomeKit.Decor(ctx, C + "CrystalCluster_Blue", P(9.6f, 0, hubZ - 4.2f), 50f, 0.8f);
            BiomeKit.Decor(ctx, C + "Crystal_Accent", P(6.0f, 0, hubZ + 5.0f), 0f, 1f, N);
            BiomeKit.Decor(ctx, C + "Tree_Twisted_Variation", P(11.4f, 0, cz + 2.6f), 140f, 0.8f, Tr);
            BiomeKit.Decor(ctx, C + "CrystalCluster_Purple", P(-6.4f, 0, cz - 4.4f), 200f, 0.75f);
            BiomeKit.Decor(ctx, C + "CrystalShards", P(portalX + 3.6f, 0, iz + 1.4f), 0f, 1f, N);
            BiomeKit.Decor(ctx, C + "Tree_Twisted", P(portalX - 5.6f, 0, orreryZ + 2.4f), 80f, 0.85f, Tr);
            BiomeKit.Decor(ctx, C + "CrystalCluster_Blue", P(portalX + 5.4f, 0, waygateZ - 0.6f), 120f, 0.8f);
            BiomeKit.Decor(ctx, C + "CrystalCluster_Purple", P(portalX - 4.2f, 0, waygateZ + 0.4f), 300f, 0.75f);
            BiomeKit.Islet(ctx, C + "SanctuaryIslet_02", P(-16f, -5f, ez + 2f), 200f, 1.2f);

            BiomeKit.Islet(ctx, C + "SanctuaryIslet_01", P(-18f, -3f, 6f), 20f, 1.3f);
            BiomeKit.Islet(ctx, C + "SanctuaryIslet_02", P(19f, -4f, hubZ - 4f), 140f, 1.3f);
            BiomeKit.Islet(ctx, C + "SanctuaryIslet_03", P(-20f, -6f, cz + 4f), 260f, 1.2f);
            BiomeKit.Islet(ctx, C + "SanctuaryIslet_04", P(18f, -3f, iz), 80f, 1.4f);

            BiomeKit.Scatter(ctx, new[] { C + "GlowingMushrooms", C + "CrystalShards", C + "Crystal_Accent", C + "Fireflies" }, 8, 0.8f, 1.1f, 1.6f);
            BiomeKit.Fireflies(ctx, P(-3f, 1.2f, -1f), P(3f, 1.2f, 1f), P(-5f, 1.4f, hubZ), P(8f, 1.6f, hubZ + 2f),
                P(-2f, 1.2f, cz + 4f), P(9f, 1.2f, cz - 3f), P(portalX + 3f, 1.2f, iz), P(portalX - 3.5f, 1.4f, orreryZ + 2f), P(portalX + 4f, 1.4f, waygateZ));
            BiomeKit.EdgeClusters(ctx, new[] { C + "Isle_EdgeCluster_A", C + "Isle_EdgeCluster_B", C + "Isle_EdgeCluster_C" });

            // ================================================================ role cues: amber = Ember, blue = Tide, both colours = either/both
            var E = RoleCue.Role.Ember; var Td = RoleCue.Role.Tide; var B = RoleCue.Role.Both;
            var mirrorsDone = beamsGo.GetComponent<PuzzleLink>();
            var gateDone = tilesRoot.GetComponent<PuzzleLink>();
            var eclipseDone = waygate.GetComponent<PuzzleLink>();
            RoleCueKit.AtWaypoint(ctx, "WP_CauseStart", Td, 0.9f);
            RoleCueKit.AtWaypoint(ctx, "WP_WindPlate", Td, 0.95f);
            RoleCueKit.AtWaypoint(ctx, "WP_LedgeFront", E, 0.95f);
            RoleCueKit.AtWaypoint(ctx, "WP_ShadeStart", Td, 0.85f);
            RoleCueKit.AtWaypoint(ctx, "WP_CrescentPad", Td, 1.0f).doneLink = mirrorsDone;
            RoleCueKit.AtWaypoint(ctx, "WP_StarPad", E, 1.05f).doneLink = mirrorsDone;
            RoleCueKit.AtWaypoint(ctx, "WP_VentPlate", E, 0.95f).doneLink = mirrorsDone;
            RoleCueKit.AtWaypoint(ctx, "WP_Vent", Td, 0.9f).doneLink = mirrorsDone;
            var perchCue = RoleCueKit.AtWaypoint(ctx, "WP_Perch", Td, 0.8f);
            perchCue.doneLink = mirrorsDone;
            perchCue.columnHeight = 1.1f;
            RoleCueKit.AtWaypoint(ctx, "WP_ChartRead", B, 0.8f).doneLink = gateDone;
            var tilesCue = RoleCueKit.AtWaypoint(ctx, "WP_TileWalk", B, 0.7f);
            tilesCue.doneLink = gateDone;
            tilesCue.showColumn = false;
            RoleCueKit.AtWaypoint(ctx, "WP_WheelIn", E, 0.7f).doneLink = eclipseDone;
            RoleCueKit.AtWaypoint(ctx, "WP_Pan", Td, 0.95f).doneLink = eclipseDone;
            PuzzleTidy.ClearPathsUnderPuzzle(ctx);
            V2Dressing.Sanctuary(ctx);

            var hud = UIBuilder.BuildStageHud(lib, 3, GameFlow.StageTitles[2], "Still the gale, cross in a Giant's shadow, aim the moonlight, read the stars and make an eclipse together.", false);
            exitPortal.completePanel = hud.completePanel;
            StageKit.Finish(ctx, false);
            BiomeKit.ReportUnused();
            BiomeKit.WriteLog(3);
        }
    }
}
