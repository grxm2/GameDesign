using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Builds the Stage 2 sunken courtyard puzzle (<see cref="SandCistern"/>), "plan A" look:
    ///  • a quicksand pit sunk into the courtyard floor (no raised box): the sand lies flush with the ground,
    ///    ringed by broken flagstones, sand spilling over the edge and stumps of old columns. The island's
    ///    terrain collider gets a hole cut under the pit, so Heavy Tide really sinks into the ground (to the
    ///    chest, head above the sand) while everyone else walks on the sand crust.
    ///  • the Sun Pillar (the piston): a carved sandstone column with a sun-glyph capital, sunk flush in the
    ///    ground, that rises to a balcony carved out of the entry island's cliff.
    ///  • rune channels carved into the ground (glowing runes run along them) instead of brass pipes.
    ///  • the sun pump: a sun plate set in the entry island's floor with a brass lever that kicks when stomped.
    /// Meshes are low-poly MeshBuilder pieces; part names are listed in Docs/07_SAND_CISTERN_TH.md for FBX swaps.
    /// Positions are level space.
    /// </summary>
    public static class SandCisternKit
    {
        const string Gen = AssetIO.Root + "/Generated/SandCistern";
        public const float Inner = 4.4f;          // pit size (square)
        public const float SinkDepth = 1.15f;     // floor below the sand: Tide sinks to the chest
        public const float CapitalSize = 2.1f;    // Sun Pillar top

        static Material stone, stoneDark, stoneLight, sandMat, sandDark, brass, glyph, glow, channel;

        public struct Result
        {
            public SandCistern cistern;
            public float sandY;          // level y of the sand surface
            public float pistonGround;   // level y of the ground at the pillar
        }

        public static Result Build(StageContext ctx, BiomeKit.IslandHandle island, Vector3 basin, Vector3 piston,
            Vector3 ledge, Vector3 pump, Vector3 landing, Vector3[] pumpRoute)
        {
            Materials();
            Physics.SyncTransforms();
            var terrain = island.go.GetComponentInChildren<MeshCollider>();
            float h = Inner * 0.5f;

            // ---------------------------------------------------------------- sand level: just above the highest ground in the pit
            float top = float.MinValue;
            for (int i = -1; i <= 1; i++)
                for (int k = -1; k <= 1; k++)
                    top = Mathf.Max(top, TerrainY(ctx, terrain, basin + new Vector3(i * h * 0.9f, 0f, k * h * 0.9f), basin.y));
            float sandY = top + 0.03f;
            float pistonGround = TerrainY(ctx, terrain, piston, piston.y);
            var res = new Result { sandY = sandY, pistonGround = pistonGround };

            var root = new GameObject("SandCistern");
            root.transform.SetParent(ctx.puzzle, false);
            root.transform.localPosition = new Vector3(basin.x, sandY, basin.z);
            var cistern = root.AddComponent<SandCistern>();
            res.cistern = cistern;
            cistern.sand = sandMat;

            // ---------------------------------------------------------------- cut the pit out of the island's terrain collider
            Rect hole = CutTerrain(ctx, terrain, new Rect(basin.x - h, basin.z - h, Inner, Inner), sandY);
            BiomeKit.Log($"Sand pit: terrain hole {hole.width:0.0} x {hole.height:0.0} m around a {Inner} m pit, sand at y {sandY:0.00}");

            // rim colliders fill the cut-out area around the pit at ground level (always solid)
            var rim = new GameObject("Rim (colliders)");
            rim.transform.SetParent(root.transform, false);
            Rect pit = new Rect(-h, -h, Inner, Inner);
            Rect hl = new Rect(hole.xMin - basin.x - 0.1f, hole.yMin - basin.z - 0.1f, hole.width + 0.2f, hole.height + 0.2f);
            void RimBox(float x0, float x1, float z0, float z1)
            {
                if (x1 - x0 < 0.02f || z1 - z0 < 0.02f) return;
                BiomeKit.Box(rim, new Vector3((x0 + x1) * 0.5f, -0.25f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.5f, z1 - z0));
            }
            RimBox(hl.xMin, hl.xMax, hl.yMin, pit.yMin);
            RimBox(hl.xMin, hl.xMax, pit.yMax, hl.yMax);
            RimBox(hl.xMin, pit.xMin, pit.yMin, pit.yMax);
            RimBox(pit.xMax, hl.xMax, pit.yMin, pit.yMax);

            // underground: floor + walls, so a sunk Heavy can't wander off beneath the rim
            var under = new GameObject("Underground (colliders)");
            under.transform.SetParent(root.transform, false);
            BiomeKit.Box(under, new Vector3(0f, -SinkDepth - 0.1f, 0f), new Vector3(Inner, 0.2f, Inner));
            float wallH = SinkDepth + 0.2f;
            foreach (var (c, s) in new[] {
                (new Vector3(0f, -wallH * 0.5f - 0.3f, h + 0.15f), new Vector3(Inner + 0.6f, wallH, 0.3f)),
                (new Vector3(0f, -wallH * 0.5f - 0.3f, -h - 0.15f), new Vector3(Inner + 0.6f, wallH, 0.3f)),
                (new Vector3(h + 0.15f, -wallH * 0.5f - 0.3f, 0f), new Vector3(0.3f, wallH, Inner)),
                (new Vector3(-h - 0.15f, -wallH * 0.5f - 0.3f, 0f), new Vector3(0.3f, wallH, Inner)) })
                BiomeKit.Box(under, c, s);

            // ---------------------------------------------------------------- crust, sand, swirl, zones
            var crustGo = new GameObject("Crust");
            crustGo.transform.SetParent(root.transform, false);
            cistern.crust = BiomeKit.Box(crustGo, new Vector3(0f, -0.05f, 0f), new Vector3(Inner, 0.1f, Inner));
            var sand = new MeshBuilder(1301);
            sand.BevelBox(new Vector3(0f, -0.04f, 0f), new Vector3(Inner + 0.1f, 0.08f, Inner + 0.1f), 0.03f, Z);
            Part(root.transform, "Sand", Save(sand, "Pit_Sand"), sandMat);
            var swirl = new GameObject("Swirl").transform;
            swirl.SetParent(root.transform, false);
            swirl.localPosition = new Vector3(0f, 0.012f, 0f);
            Part(swirl, "Arms", SwirlMesh(1302, h * 0.9f), sandDark);
            cistern.swirl = swirl;
            cistern.pool = Zone(root.transform, "Pool", new Vector3(0f, (2.5f - SinkDepth) * 0.5f, 0f), new Vector3(Inner - 0.1f, 2.5f + SinkDepth, Inner - 0.1f));
            cistern.buriedPlate = Zone(root.transform, "BuriedPlate", new Vector3(0f, -SinkDepth + 0.35f, 0f), new Vector3(Inner - 0.1f, 0.7f, Inner - 0.1f));

            // ---------------------------------------------------------------- the ruined rim: broken flagstones, sand spills, column stumps
            var rimArt = new GameObject("RimArt").transform;
            rimArt.SetParent(root.transform, false);
            var flags = new MeshBuilder(1303);
            var spill = new MeshBuilder(1304);
            for (int side = 0; side < 4; side++)
            {
                Quaternion r = Quaternion.Euler(0f, side * 90f, 0f);
                for (float t = -h - 0.4f; t < h + 0.4f; t += flags.R(0.5f, 0.8f))
                {
                    if (flags.Chance(0.2f)) continue;                       // a missing stone here and there
                    for (int row = 0; row < 2; row++)
                    {
                        if (row == 1 && flags.Chance(0.45f)) continue;
                        float w = flags.R(0.42f, 0.7f), d = flags.R(0.36f, 0.52f);
                        var c = r * new Vector3(t + w * 0.5f, flags.R(0.0f, 0.03f), -h - 0.32f - row * 0.5f);
                        flags.Push(c, r * Quaternion.Euler(flags.R(-4f, 4f), flags.R(-8f, 8f), flags.R(-4f, 4f)));
                        flags.BevelBox(Vector3.zero, new Vector3(w, flags.R(0.07f, 0.12f), d), 0.03f, Z, 0.01f);
                        flags.Pop();
                    }
                    if (flags.Chance(0.35f))   // sand spilling over the pit's lip
                        spill.Blob(r * new Vector3(t, 0.02f, -h - 0.12f), new Vector3(flags.R(0.3f, 0.55f), 0.07f, 0.22f), 12, Z, 0.2f);
                }
            }
            Part(rimArt, "Flagstones", Save(flags, "Pit_Flagstones"), stoneLight);
            Part(rimArt, "SandSpill", Save(spill, "Pit_SandSpill"), sandMat);
            var stumps = new MeshBuilder(1305);
            var stumpSpots = new[] { new Vector3(-h - 0.75f, 0f, -h - 0.75f), new Vector3(h + 0.8f, 0f, h + 0.7f), new Vector3(-h - 0.7f, 0f, h + 0.85f) };
            float[] stumpH = { 0.9f, 0.55f, 1.25f };
            for (int i = 0; i < stumpSpots.Length; i++)
            {
                float sh = stumpH[i];
                stumps.Lathe(stumpSpots[i], new[] { new Vector2(0.4f, 0f), new Vector2(0.36f, 0.12f), new Vector2(0.32f, sh * 0.85f), new Vector2(0.3f, sh) }, 9, (a, b) => Vector2.zero, false, true);
                var col = new GameObject("Stump" + i);
                col.transform.SetParent(rimArt, false);
                col.transform.localPosition = stumpSpots[i];
                var cap = col.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0f, sh * 0.5f, 0f); cap.radius = 0.36f; cap.height = Mathf.Max(0.8f, sh);
                col.layer = 2;   // solid for players, ignored by the third-person camera
            }
            // a fallen drum lying across one corner, half in the sand
            stumps.Push(new Vector3(h - 0.3f, 0.05f, -h - 0.55f), Quaternion.Euler(0f, 25f, 90f));
            stumps.Lathe(Vector3.zero, new[] { new Vector2(0.34f, -0.45f), new Vector2(0.34f, 0.45f) }, 9, (a, b) => Vector2.zero, true, true);
            stumps.Pop();
            Part(rimArt, "ColumnStumps", Save(stumps, "Pit_ColumnStumps"), stone);
            // a sun glyph inlaid in the flagstones where the channel leaves for the pillar
            var inlay = Part(rimArt, "SunInlay", FlatGlyph(1306, 0.45f), glyph);
            inlay.transform.localPosition = new Vector3(0.6f, 0.07f, h + 0.55f);

            // ---------------------------------------------------------------- the geyser column (pivot on the sand)
            var geyser = new GameObject("Geyser").transform;
            geyser.SetParent(root.transform, false);
            Part(geyser, "Column", GeyserMesh(1307), sandMat);
            cistern.geyser = geyser;
            geyser.localScale = new Vector3(1f, 0.001f, 1f);
            geyser.gameObject.SetActive(false);

            // ---------------------------------------------------------------- the Sun Pillar (kinematic, sunk flush in the ground)
            float travel = ledge.y - pistonGround;
            var pillarRoot = new GameObject("SunPillar");
            pillarRoot.transform.SetParent(ctx.puzzle, false);
            pillarRoot.transform.localPosition = new Vector3(piston.x, pistonGround, piston.z);
            float colH = travel + 0.6f;
            var col2 = new GameObject("Column");
            col2.transform.SetParent(pillarRoot.transform, false);
            col2.transform.localPosition = new Vector3(0f, -colH + 0.04f, 0f);
            var rb = col2.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            BiomeKit.Box(col2, new Vector3(0f, colH - 0.14f, 0f), new Vector3(CapitalSize, 0.28f, CapitalSize));
            BiomeKit.Box(col2, new Vector3(0f, (colH - 0.28f) * 0.5f, 0f), new Vector3(1.6f, colH - 0.28f, 1.6f));
            var shaft = new MeshBuilder(1308);
            shaft.BevelBox(new Vector3(0f, (colH - 0.28f) * 0.5f, 0f), new Vector3(1.6f, colH - 0.28f, 1.6f), 0.07f, Z, 0.008f);
            Part(col2.transform, "Shaft", Save(shaft, "Pillar_Shaft"), stone);
            var bands = new MeshBuilder(1309);
            for (float y = colH - 0.55f; y > 0.3f; y -= 0.9f)
                bands.BevelBox(new Vector3(0f, y, 0f), new Vector3(1.7f, 0.14f, 1.7f), 0.03f, Z);
            Part(col2.transform, "CarvedBands", Save(bands, "Pillar_Bands"), stoneDark);
            var capital = new MeshBuilder(1310);
            capital.BevelBox(new Vector3(0f, colH - 0.14f, 0f), new Vector3(CapitalSize, 0.28f, CapitalSize), 0.06f, Z, 0.01f);
            Part(col2.transform, "Capital", Save(capital, "Pillar_Capital"), stoneLight);
            var topGlyph = Part(col2.transform, "SunGlyph", FlatGlyph(1311, 0.7f), glyph);
            topGlyph.transform.localPosition = new Vector3(0f, colH + 0.005f, 0f);
            var sideGlyph = Part(col2.transform, "SideGlyph", FlatGlyph(1312, 0.45f), glyph);
            sideGlyph.transform.localPosition = new Vector3(0f, colH - 0.95f, -0.81f);
            sideGlyph.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            cistern.piston = rb;
            cistern.pistonTravel = travel;
            cistern.pistonGlow = BiomeKit.Glow(col2, new Vector3(0f, colH + 0.6f, 0f), new Color(1f, 0.75f, 0.35f), 3.2f, 0.6f);
            // flagstone ring around the shaft at ground level
            var ring = new MeshBuilder(1313);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f;
                ring.Push(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.02f, 1.45f), Quaternion.Euler(ring.R(-3f, 3f), a + ring.R(-6f, 6f), 0f));
                ring.BevelBox(Vector3.zero, new Vector3(ring.R(0.6f, 0.8f), 0.08f, 0.42f), 0.025f, Z, 0.01f);
                ring.Pop();
            }
            Part(pillarRoot.transform, "Flagstones", Save(ring, "Pillar_Flagstones"), stoneLight);

            // ---------------------------------------------------------------- balcony carved from the entry island's cliff
            var balcony = new GameObject("Balcony");
            balcony.transform.SetParent(ctx.ruins, false);
            balcony.transform.localPosition = ledge;
            var slab = new MeshBuilder(1314);
            slab.BevelBox(new Vector3(0f, -0.15f, 0f), new Vector3(2.4f, 0.3f, 1.9f), 0.05f, Z, 0.008f);
            Part(balcony.transform, "Slab", Save(slab, "Balcony_Slab"), stone);
            var trim = new MeshBuilder(1315);
            trim.BevelBox(new Vector3(0f, -0.06f, -0.96f), new Vector3(2.5f, 0.12f, 0.14f), 0.03f, Z);
            foreach (var sx in new[] { -1.1f, 1.1f })
            {
                // corbels tucking under into the cliff
                trim.Hull(new List<Vector3> { new Vector3(sx - 0.22f, -0.3f, -0.9f), new Vector3(sx + 0.22f, -0.3f, -0.9f), new Vector3(sx - 0.22f, -0.3f, 0.95f), new Vector3(sx + 0.22f, -0.3f, 0.95f),
                    new Vector3(sx - 0.18f, -1.7f, 0.95f), new Vector3(sx + 0.18f, -1.7f, 0.95f), new Vector3(sx - 0.2f, -0.75f, -0.55f), new Vector3(sx + 0.2f, -0.75f, -0.55f) }, Z);
                // balusters and a handrail on each side
                for (int b = 0; b < 3; b++)
                    trim.BevelBox(new Vector3(sx, 0.3f, -0.6f + b * 0.6f), new Vector3(0.14f, 0.6f, 0.14f), 0.03f, Z);
                trim.BevelBox(new Vector3(sx, 0.64f, 0f), new Vector3(0.18f, 0.08f, 1.5f), 0.03f, Z);
            }
            Part(balcony.transform, "Trim", Save(trim, "Balcony_Trim"), stoneDark);
            var landingGlyph = Part(balcony.transform, "SunGlyph", FlatGlyph(1316, 0.5f), glyph);
            landingGlyph.transform.localPosition = new Vector3(0f, 0.006f, 0f);
            BiomeKit.Box(balcony, new Vector3(0f, -0.15f, 0f), new Vector3(2.4f, 0.3f, 1.9f));
            foreach (var sx in new[] { -1.15f, 1.15f })
                BiomeKit.Box(balcony, new Vector3(sx, 0.7f, 0f), new Vector3(0.2f, 1.4f, 1.9f));

            // ---------------------------------------------------------------- the sun pump on the entry island
            var pumpRoot = new GameObject("SunPump");
            pumpRoot.transform.SetParent(ctx.puzzle, false);
            pumpRoot.transform.localPosition = pump;
            var baseRing = new MeshBuilder(1317);
            baseRing.Lathe(Vector3.zero, new[] { new Vector2(1.0f, 0f), new Vector2(0.98f, 0.05f), new Vector2(0.8f, 0.06f) }, 12, (i, s) => Vector2.zero, false, true);
            Part(pumpRoot.transform, "Base", Save(baseRing, "Pump_Base"), stoneDark);
            var plate = new GameObject("Plate");
            plate.transform.SetParent(pumpRoot.transform, false);
            var pm = new MeshBuilder(1318);
            pm.Lathe(new Vector3(0f, 0.02f, 0f), new[] { new Vector2(0.76f, 0f), new Vector2(0.76f, 0.07f), new Vector2(0.7f, 0.09f), new Vector2(0.001f, 0.1f) }, 12, (i, s) => Vector2.zero, false, false);
            Part(plate.transform, "Brass", Save(pm, "Pump_Plate"), brass);
            Part(plate.transform, "SunGlyph", FlatGlyph(1319, 0.55f), glyph).transform.localPosition = new Vector3(0f, 0.125f, 0f);
            BiomeKit.Box(pumpRoot, new Vector3(0f, 0.05f, 0f), new Vector3(1.5f, 0.1f, 1.5f));
            cistern.pump = Zone(pumpRoot.transform, "Zone", new Vector3(0f, 0.8f, 0f), new Vector3(1.5f, 1.6f, 1.5f));
            cistern.pumpCap = plate.transform;
            // the lever: a stone post with a brass arm that kicks up when the plate is stomped
            var post = new MeshBuilder(1320);
            post.BevelBox(new Vector3(1.2f, 0.45f, 0f), new Vector3(0.28f, 0.9f, 0.28f), 0.04f, Z);
            Part(pumpRoot.transform, "LeverPost", Save(post, "Pump_LeverPost"), stone);
            var leverPivot = new GameObject("Lever").transform;
            leverPivot.SetParent(pumpRoot.transform, false);
            leverPivot.localPosition = new Vector3(1.2f, 0.9f, 0f);
            var arm = new MeshBuilder(1321);
            arm.BevelBox(new Vector3(-0.38f, 0f, 0f), new Vector3(0.8f, 0.08f, 0.1f), 0.02f, Z);
            arm.IcoSphere(new Vector3(-0.8f, 0f, 0f), 0.09f, 1, Z);
            Part(leverPivot, "Arm", Save(arm, "Pump_LeverArm"), brass);
            cistern.pumpLever = leverPivot;
            var postCol = new GameObject("LeverPost (collider)");
            postCol.transform.SetParent(pumpRoot.transform, false);
            postCol.layer = 2;
            BiomeKit.Box(postCol, new Vector3(1.2f, 0.45f, 0f), new Vector3(0.3f, 0.9f, 0.3f));
            BiomeKit.Glow(pumpRoot, new Vector3(0f, 0.7f, 0f), new Color(1f, 0.75f, 0.35f), 2.6f, 0.9f);

            // ---------------------------------------------------------------- landing pad for the geyser ride
            var pad = new GameObject("GeyserLanding");
            pad.transform.SetParent(ctx.puzzle, false);
            pad.transform.localPosition = landing;
            var padArt = new GameObject("Art");
            padArt.transform.SetParent(pad.transform, false);
            var pdm = new MeshBuilder(1322);
            pdm.Lathe(Vector3.zero, new[] { new Vector2(1.2f, 0f), new Vector2(1.12f, 0.05f), new Vector2(0.001f, 0.07f) }, 12, (i, s) => Vector2.zero, false, false);
            Part(padArt.transform, "Sand", Save(pdm, "Landing_Sand"), sandDark);
            var lring = new MeshBuilder(1323);
            lring.Torus(new Vector3(0f, 0.08f, 0f), Quaternion.identity, 1.0f, 0.07f, 24, 5, Vector2.zero);
            Part(padArt.transform, "Ring", Save(lring, "Landing_Ring"), glow);
            var padJ = padArt.AddComponent<MushroomJiggle>();
            padJ.breathe = 0.02f; padJ.squash = 0.35f;
            padJ.pulseLight = BiomeKit.Glow(pad, new Vector3(0f, 0.5f, 0f), new Color(1f, 0.8f, 0.45f), 3f, 0.8f);
            padJ.lightBase = 0.6f; padJ.lightPulse = 0.4f;
            cistern.landing = pad.transform;
            cistern.landingPad = padJ;

            // ---------------------------------------------------------------- rune channels carved into the ground
            Vector3 pitExit = new Vector3(basin.x + 0.6f, sandY, basin.z + h + 0.95f);
            Vector3 pillarFoot = new Vector3(piston.x, pistonGround, piston.z - 1.75f);
            cistern.pipeToPiston = Channel(ctx, "Channel_PitToPillar", new[] { pitExit, pillarFoot });
            cistern.pulsesToPiston = Pulses(ctx, "Runes_ToPillar", 4);
            cistern.pipeFromPump = Channel(ctx, "Channel_PumpToPit", pumpRoute);
            cistern.pulsesFromPump = Pulses(ctx, "Runes_FromPump", 5);

            StageKit.KeepClear(ctx, basin, h + 1.6f, h + 1.6f);
            StageKit.KeepClear(ctx, piston, 1.8f, 1.8f);
            StageKit.KeepClear(ctx, pump, 1.6f, 1.4f);
            StageKit.KeepClear(ctx, landing, 1.6f, 1.6f);
            foreach (var go in new[] { root, pillarRoot, pumpRoot, pad }) StageKit.ClearStatic(go);
            return res;
        }

        // ================================================================ terrain
        static float TerrainY(StageContext ctx, MeshCollider terrain, Vector3 level, float fallback)
        {
            var world = ctx.level.TransformPoint(new Vector3(level.x, fallback + 6f, level.z));
            return terrain && terrain.Raycast(new Ray(world, Vector3.down), out var hit, 15f)
                ? ctx.level.InverseTransformPoint(hit.point).y : fallback;
        }

        /// <summary>
        /// Gives the island a copy of its terrain collider with the top-facing triangles over the pit removed.
        /// The visible terrain is untouched. Returns the cut area (level x/z) so the rim can be filled back in.
        /// </summary>
        static Rect CutTerrain(StageContext ctx, MeshCollider terrain, Rect pit, float groundY)
        {
            var src = terrain.sharedMesh;
            var verts = src.vertices;
            var tris = src.triangles;
            var lv = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++) lv[i] = ctx.level.InverseTransformPoint(terrain.transform.TransformPoint(verts[i]));
            var keep = new List<int>(tris.Length);
            Rect cut = new Rect(pit.center, Vector2.zero);
            bool any = false;
            var grown = new Rect(pit.xMin - 0.05f, pit.yMin - 0.05f, pit.width + 0.1f, pit.height + 0.1f);
            for (int t = 0; t < tris.Length; t += 3)
            {
                Vector3 a = lv[tris[t]], b = lv[tris[t + 1]], c = lv[tris[t + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                bool topFacing = Mathf.Abs(n.y) > 0.3f && Mathf.Abs((a.y + b.y + c.y) / 3f - groundY) < 1.5f;
                if (topFacing && Overlaps(grown, a, b, c))
                {
                    foreach (var p in new[] { a, b, c })
                    {
                        if (!any) { cut = new Rect(p.x, p.z, 0f, 0f); any = true; }
                        cut = Rect.MinMaxRect(Mathf.Min(cut.xMin, p.x), Mathf.Min(cut.yMin, p.z), Mathf.Max(cut.xMax, p.x), Mathf.Max(cut.yMax, p.z));
                    }
                    continue;
                }
                keep.Add(tris[t]); keep.Add(tris[t + 1]); keep.Add(tris[t + 2]);
            }
            var mesh = new Mesh { name = src.name + "_PitCut" };
            if (verts.Length > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.triangles = keep.ToArray();
            mesh.RecalculateBounds();
            terrain.sharedMesh = AssetIO.SaveMesh(mesh, Gen + "/SunkenCourtyard_TerrainCollider.asset", false);
            return any ? Rect.MinMaxRect(Mathf.Min(cut.xMin, pit.xMin), Mathf.Min(cut.yMin, pit.yMin), Mathf.Max(cut.xMax, pit.xMax), Mathf.Max(cut.yMax, pit.yMax)) : pit;
        }

        static bool Overlaps(Rect r, Vector3 a3, Vector3 b3, Vector3 c3)
        {
            Vector2 a = new Vector2(a3.x, a3.z), b = new Vector2(b3.x, b3.z), c = new Vector2(c3.x, c3.z);
            if (r.Contains(a) || r.Contains(b) || r.Contains(c) || r.Contains((a + b + c) / 3f)) return true;
            var corners = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            foreach (var p in corners) if (InTri(p, a, b, c)) return true;
            var tri = new[] { a, b, c };
            for (int i = 0; i < 3; i++)
                for (int k = 0; k < 4; k++)
                    if (SegmentsCross(tri[i], tri[(i + 1) % 3], corners[k], corners[(k + 1) % 4])) return true;
            return false;
        }

        static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(p - a, b - a), d2 = Cross(p - b, c - b), d3 = Cross(p - c, a - c);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;

        static bool SegmentsCross(Vector2 p1, Vector2 p2, Vector2 q1, Vector2 q2)
        {
            float d1 = Cross(q2 - q1, p1 - q1), d2 = Cross(q2 - q1, p2 - q1), d3 = Cross(p2 - p1, q1 - p1), d4 = Cross(p2 - p1, q2 - p1);
            return d1 * d2 < 0f && d3 * d4 < 0f;
        }

        /// <summary>Highest ground (any solid collider) under a level point, or 'near' if nothing within 0.9 m of it.</summary>
        static float GroundY(StageContext ctx, Vector3 level, float near)
        {
            var world = ctx.level.TransformPoint(new Vector3(level.x, near + 3f, level.z));
            float best = near;
            float bestDist = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(world, Vector3.down, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.attachedRigidbody) continue;
                float y = ctx.level.InverseTransformPoint(hit.point).y;
                if (Mathf.Abs(y - near) < 0.9f && Mathf.Abs(y - near) < bestDist) { bestDist = Mathf.Abs(y - near); best = y; }
            }
            return best;
        }

        // ================================================================ rune channels
        /// <summary>
        /// A stone channel along control points: flat stretches follow the ground (sampled every 0.8 m), steep
        /// stretches (cliffs) run straight. Glowing rune tiles sit along it; returns the sampled points for the pulses.
        /// </summary>
        static Transform[] Channel(StageContext ctx, string name, Vector3[] ctrl)
        {
            Physics.SyncTransforms();
            var pts = new List<Vector3> { ctrl[0] };
            for (int s = 1; s < ctrl.Length; s++)
            {
                Vector3 a = ctrl[s - 1], b = ctrl[s];
                bool steep = Mathf.Abs(b.y - a.y) > 0.8f;
                int n = steep ? 1 : Mathf.Max(1, Mathf.CeilToInt(new Vector2(b.x - a.x, b.z - a.z).magnitude / 0.8f));
                for (int i = 1; i <= n; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, (float)i / n);
                    if (!steep) p.y = GroundY(ctx, p, p.y);
                    pts.Add(p);
                }
            }
            for (int i = 0; i < pts.Count; i++) pts[i] += Vector3.up * 0.03f;

            var go = new GameObject(name);
            go.transform.SetParent(ctx.puzzle, false);
            var bed = new MeshBuilder(name.GetHashCode() & 0xffff);
            var lips = new MeshBuilder((name.GetHashCode() >> 3) & 0xffff);
            var runes = new MeshBuilder((name.GetHashCode() >> 5) & 0xffff);
            float along = 0f;
            for (int i = 1; i < pts.Count; i++)
            {
                Vector3 a = pts[i - 1], b = pts[i], d = b - a;
                float len = d.magnitude;
                if (len < 0.01f) continue;
                Quaternion q = Quaternion.LookRotation(d / len, Mathf.Abs(d.y / len) > 0.9f ? Vector3.forward : Vector3.up);
                bed.Push((a + b) * 0.5f, q);
                bed.Box(Vector3.zero, new Vector3(0.32f, 0.04f, len + 0.04f), Z);
                bed.Pop();
                lips.Push((a + b) * 0.5f, q);
                foreach (var sx in new[] { -0.22f, 0.22f })
                    lips.BevelBox(new Vector3(sx, 0.02f, 0f), new Vector3(0.12f, 0.08f, len + 0.06f), 0.02f, Z);
                lips.Pop();
                // a rune every ~1.1 m
                for (float t = (1.1f - along % 1.1f); t < len; t += 1.1f)
                {
                    runes.Push(Vector3.Lerp(a, b, t / len) + q * new Vector3(0f, 0.03f, 0f), q * Quaternion.Euler(0f, 45f, 0f));
                    runes.Box(Vector3.zero, new Vector3(0.16f, 0.025f, 0.16f), Z);
                    runes.Pop();
                }
                along += len;
            }
            Part(go.transform, "Bed", Save(bed, name + "_Bed"), channel);
            Part(go.transform, "Lips", Save(lips, name + "_Lips"), stoneLight);
            Part(go.transform, "Runes", Save(runes, name + "_Runes"), glyph);
            var t2 = new Transform[pts.Count];
            for (int i = 0; i < pts.Count; i++)
            {
                t2[i] = new GameObject("Point" + i).transform;
                t2[i].SetParent(go.transform, false);
                t2[i].localPosition = pts[i] + Vector3.up * 0.05f;
            }
            StageKit.ClearStatic(go);
            return t2;
        }

        static Transform[] Pulses(StageContext ctx, string name, int count)
        {
            var root = new GameObject(name);
            root.transform.SetParent(ctx.puzzle, false);
            var mb = new MeshBuilder(1324);
            mb.Push(Vector3.zero, Quaternion.identity, new Vector3(1f, 0.4f, 1f));
            mb.IcoSphere(Vector3.zero, 0.13f, 1, Z);
            mb.Pop();
            var mesh = Save(mb, "RuneSpark");
            var t = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                var o = Part(root.transform, "Spark" + i, mesh, glow);
                o.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                o.SetActive(false);
                t[i] = o.transform;
            }
            return t;
        }

        // ================================================================ meshes
        static readonly System.Func<Vector3, Vector3, Vector2> Z = (n, q) => Vector2.zero;

        static WeightZone Zone(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            BiomeKit.Box(go, Vector3.zero, size, true);
            return go.AddComponent<WeightZone>();
        }

        /// <summary>Sun glyph lying flat (faces up): a disc and eight rays.</summary>
        static Mesh FlatGlyph(int seed, float r)
        {
            var mb = new MeshBuilder(seed);
            mb.Lathe(Vector3.zero, new[] { new Vector2(r * 0.4f, 0f), new Vector2(r * 0.4f, 0.025f) }, 12, (i, s) => Vector2.zero, true, true);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                mb.Push(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.0125f, r * 0.72f), Quaternion.Euler(0f, a, 0f));
                mb.Box(Vector3.zero, new Vector3(r * 0.11f, 0.025f, r * 0.32f), Z);
                mb.Pop();
            }
            return Save(mb, "SunGlyph_" + seed);
        }

        static Mesh SwirlMesh(int seed, float r)
        {
            var mb = new MeshBuilder(seed);
            for (int arm = 0; arm < 4; arm++)
                for (int i = 0; i < 9; i++)
                {
                    float t = i / 8f, a = arm * 90f + t * 160f, rad = Mathf.Lerp(r * 0.95f, r * 0.12f, t);
                    mb.Push(Quaternion.Euler(0f, a, 0f) * new Vector3(rad, 0f, 0f), Quaternion.Euler(0f, a + 90f, 0f));
                    mb.Box(Vector3.zero, new Vector3(Mathf.Lerp(0.5f, 0.18f, t), 0.025f, Mathf.Lerp(0.36f, 0.12f, t)), Z);
                    mb.Pop();
                }
            return Save(mb, "Pit_Swirl");
        }

        static Mesh GeyserMesh(int seed)
        {
            var mb = new MeshBuilder(seed);
            mb.Lathe(Vector3.zero, new[] { new Vector2(0.9f, 0f), new Vector2(0.65f, 1.2f), new Vector2(0.5f, 3.4f), new Vector2(0.62f, 5.2f), new Vector2(0.001f, 6.1f) }, 9, (i, s) => Vector2.zero, false, false);
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2f / 7f;
                mb.Blob(new Vector3(Mathf.Cos(a) * 0.55f, 5.4f + (i % 2) * 0.25f, Mathf.Sin(a) * 0.55f), Vector3.one * 0.42f, 14, Z);
            }
            mb.Blob(new Vector3(0f, 6.0f, 0f), Vector3.one * 0.55f, 16, Z);
            return Save(mb, "Geyser_Column");
        }

        static GameObject Part(Transform parent, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static Mesh Save(MeshBuilder mb, string name) => AssetIO.SaveMesh(mb.ToMesh(name), Gen + "/" + name + ".asset", false);

        static void Materials()
        {
            stone = Mat("Cistern_Sandstone", "D9B58A");
            stoneDark = Mat("Cistern_SandstoneDark", "B98F63");
            stoneLight = Mat("Cistern_SandstoneLight", "E8CBA2");
            // wetter, darker than the courtyard floor so the pit reads at a glance
            sandMat = Mat("Cistern_Sand", "D3A465");
            sandDark = Mat("Cistern_SandSwirl", "A9794A");
            brass = Mat("Cistern_Brass", "E2B04F", "E2B04F", 0.12f);
            glyph = Mat("Cistern_Glyph", "FFD27A", "FFB347", 1.1f);
            glow = Mat("Cistern_Glow", "FFE3A8", "FFB347", 1.4f);
            channel = Mat("Cistern_Channel", "A57D55");
        }

        static Material Mat(string name, string hex, string emissionHex = null, float emission = 0f)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            Color e = Color.black;
            if (emissionHex != null && ColorUtility.TryParseHtmlString("#" + emissionHex, out var ec)) e = ec * emission;
            return AssetIO.SaveMaterial(AssetIO.Root + "/Materials/" + name + ".mat", c, null, 0.1f, e, false);
        }
    }
}
