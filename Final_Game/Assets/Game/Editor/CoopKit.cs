using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Builders for the height + weight co-op puzzle pieces. Everything is created in level space
    /// (same convention as StageKit: x = screen down-right, z = screen up-right, y = up).
    /// Pieces that the course scripts can drive (switches, reveals, crystals) use them via Wire.
    /// </summary>
    public static class CoopKit
    {
        const float CapTop = 9f;   // invisible caps stop Giant / Feather jumps over walls

        static Mesh SaveMesh(StageContext ctx, Mesh mesh, string name) =>
            AssetIO.SaveMesh(mesh, $"{AssetIO.Root}/Models/Stages/Stage{ctx.stage}/{name}.asset", false);

        static int seed = 7000;

        static GameObject Obj(Transform parent, string name, Vector3 levelPos, float yaw = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = levelPos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return go;
        }

        static GameObject MeshObj(StageContext ctx, Transform parent, string name, Mesh mesh, Material mat, Vector3 levelPos, float yaw = 0f)
        {
            var go = Obj(parent, name, levelPos, yaw);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static BoxCollider Box(GameObject go, Vector3 center, Vector3 size, bool trigger = false)
        {
            var c = go.AddComponent<BoxCollider>();
            c.center = center; c.size = size; c.isTrigger = trigger;
            return c;
        }

        static Mesh Block(StageContext ctx, string name, Vector3 size, Pal pal, int shade, Pal? top = null)
        {
            var mb = new MeshBuilder(seed++);
            var fn = top.HasValue ? mb.FacetedTwo(top.Value, pal, shade) : mb.Faceted(pal, shade, 1, 1.2f);
            mb.BevelBox(new Vector3(0, size.y * 0.5f, 0), size, Mathf.Min(0.08f, size.y * 0.2f), fn, 0.01f);
            return SaveMesh(ctx, mb.ToMesh(name), name);
        }

        // ------------------------------------------------------------------ walls
        public struct Gap { public float at, width, height; public Gap(float at, float width, float height) { this.at = at; this.width = width; this.height = height; } }

        /// <summary>
        /// Straight wall from a to b with openings. Openings with height &lt; wall height get a lintel
        /// (low tunnels for Tiny). Above everything an invisible cap reaches high into the sky.
        /// </summary>
        public static GameObject Wall(StageContext ctx, string name, Vector3 a, Vector3 b, float height, Pal pal, IList<Gap> gaps, Pal? topPal = null, float thickness = 0.7f)
        {
            Vector3 d = b - a; d.y = 0;
            float len = d.magnitude;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            var root = Obj(ctx.ruins, name, a, yaw);
            var sorted = new List<Gap>(gaps ?? new Gap[0]);
            sorted.Sort((x, y) => x.at.CompareTo(y.at));

            float cursor = 0f;
            int i = 0;
            void Segment(float from, float to, float y0, float h, string label)
            {
                float l = to - from;
                if (l < 0.05f || h < 0.05f) return;
                var mesh = Block(ctx, $"{name}_{label}{i++}", new Vector3(thickness, h, l), pal, 3, topPal);
                var seg = MeshObj(ctx, root.transform, label, mesh, ctx.lib.atlas, new Vector3(0, y0, (from + to) * 0.5f));
                Box(seg, new Vector3(0, h * 0.5f, 0), new Vector3(thickness, h, l));
                StageKit.MakeStatic(seg);
            }
            foreach (var g in sorted)
            {
                float g0 = g.at - g.width * 0.5f, g1 = g.at + g.width * 0.5f;
                Segment(cursor, g0, 0f, height, "Wall");
                if (g.height < height - 0.05f) Segment(g0, g1, g.height, height - g.height, "Lintel");
                cursor = g1;
            }
            Segment(cursor, len, 0f, height, "Wall");

            // invisible cap over the whole wall (lets nothing hop over, even with a giant jump)
            var cap = Obj(root.transform, "Cap (invisible)", Vector3.zero);
            float capFrom = height;
            foreach (var g in sorted) capFrom = Mathf.Max(capFrom, g.height);
            Box(cap, new Vector3(0, (capFrom + 0.1f + CapTop) * 0.5f, len * 0.5f), new Vector3(thickness, CapTop - capFrom - 0.1f, len + 0.4f));
            // and above the gaps at their own height
            foreach (var g in sorted)
                if (g.height < capFrom)
                    Box(cap, new Vector3(0, (g.height + capFrom) * 0.5f, g.at), new Vector3(thickness, capFrom - g.height, g.width));

            float minX = Mathf.Min(a.x, b.x) - 0.8f, maxX = Mathf.Max(a.x, b.x) + 0.8f;
            float minZ = Mathf.Min(a.z, b.z) - 0.8f, maxZ = Mathf.Max(a.z, b.z) + 0.8f;
            ctx.keepClear.Add(Rect.MinMaxRect(minX, minZ, maxX, maxZ));
            return root;
        }

        /// <summary>Little dark frame around a Tiny-only hole, so it reads as a doorway.</summary>
        public static void HoleFrame(StageContext ctx, Vector3 levelPos, float yaw, float width, float height)
        {
            var mb = new MeshBuilder(seed++);
            var wood = MeshBuilder.Flat(Pal.WoodDark, 2);
            mb.BevelBox(new Vector3(-width * 0.5f - 0.08f, height * 0.5f, 0), new Vector3(0.16f, height, 0.9f), 0.03f, wood);
            mb.BevelBox(new Vector3(width * 0.5f + 0.08f, height * 0.5f, 0), new Vector3(0.16f, height, 0.9f), 0.03f, wood);
            mb.BevelBox(new Vector3(0, height + 0.08f, 0), new Vector3(width + 0.32f, 0.16f, 0.9f), 0.03f, wood);
            string n = $"HoleFrame_{ctx.stage}_{seed}";
            MeshObj(ctx, ctx.ruins, "TinyDoorFrame", SaveMesh(ctx, mb.ToMesh(n), n), ctx.lib.atlas, levelPos, yaw);
        }

        /// <summary>Solid stone block (ledges, cliff steps, plinths).</summary>
        public static GameObject Ledge(StageContext ctx, string name, Vector3 levelBottomCenter, Vector3 size, Pal pal, Pal? topPal = null)
        {
            var mesh = Block(ctx, $"Ledge_{name}", size, pal, 3, topPal);
            var go = MeshObj(ctx, ctx.ruins, name, mesh, ctx.lib.atlas, levelBottomCenter);
            Box(go, new Vector3(0, size.y * 0.5f, 0), size);
            StageKit.MakeStatic(go);
            StageKit.KeepClear(ctx, levelBottomCenter, size.x * 0.5f + 0.6f, size.z * 0.5f + 0.6f);
            return go;
        }

        // ------------------------------------------------------------------ plates and bells
        /// <summary>Pressure plate needing <paramref name="weight"/> points; iron blocks show how heavy.</summary>
        public static WeightPlate HeavyPlate(StageContext ctx, string name, Vector3 levelPos, float weight)
        {
            var plate = StageKit.Place(ctx, "PressurePlate", ctx.puzzle, levelPos, 0f, 1.2f, name, false);
            plate.AddComponent<WeightZone>();
            var wp = plate.AddComponent<WeightPlate>();
            wp.requiredWeight = weight;
            wp.plateAnimation = plate.transform.Find("Mover").GetComponent<Animation>();
            wp.glow = GlowLight(plate, new Vector3(0, 0.6f, 0), new Color(1f, 0.75f, 0.4f), 3f, 1.2f);
            wp.tooLightHint = weight >= 3f ? "Too light! This plate wants three iron weights' worth. Tide, go Heavy." : "Not heavy enough yet.";

            // iron weights on a little stone tablet: one block per weight point
            int n = Mathf.RoundToInt(weight);
            var mb = new MeshBuilder(seed++);
            mb.BevelBox(new Vector3(0, 0.12f, 0), new Vector3(0.35f * n + 0.25f, 0.24f, 0.45f), 0.04f, MeshBuilder.Flat(Pal.StoneGray, 4));
            for (int k = 0; k < n; k++)
                mb.BevelBox(new Vector3((k - (n - 1) * 0.5f) * 0.35f, 0.36f, 0), new Vector3(0.26f, 0.26f, 0.26f), 0.05f, MeshBuilder.Flat(Pal.Metal, 2));
            string mn = $"WeightTablet_{n}";
            var tablet = MeshObj(ctx, plate.transform, "WeightTablet", SaveMesh(ctx, mb.ToMesh(mn), mn), ctx.lib.atlas, Vector3.zero);
            tablet.transform.localPosition = new Vector3(0, 0, -1.05f);
            StageKit.KeepClear(ctx, levelPos, 1.4f, 1.6f);
            return wp;
        }

        /// <summary>A tall bell frame. Counts as pressed while Ember stands under it at Giant size.</summary>
        public static WeightPlate GiantBell(StageContext ctx, string name, Vector3 levelPos, Pal stone)
        {
            var root = Obj(ctx.puzzle, name, levelPos);
            var mb = new MeshBuilder(seed++);
            var st = mb.Faceted(stone, 3, 1, 1.2f);
            mb.BevelBox(new Vector3(-1.25f, 2.1f, 0), new Vector3(0.4f, 4.2f, 0.4f), 0.06f, st);
            mb.BevelBox(new Vector3(1.25f, 2.1f, 0), new Vector3(0.4f, 4.2f, 0.4f), 0.06f, st);
            mb.BevelBox(new Vector3(0, 4.3f, 0), new Vector3(3.1f, 0.35f, 0.5f), 0.06f, st);
            mb.BevelBox(new Vector3(0, 0.05f, 0), new Vector3(2.2f, 0.1f, 2.2f), 0.03f, MeshBuilder.Flat(Pal.Gold, 5));
            var frame = MeshObj(ctx, root.transform, "Frame", SaveMesh(ctx, mb.ToMesh("GiantBell_Frame_" + ctx.stage), "GiantBell_Frame_" + ctx.stage), ctx.lib.atlas, Vector3.zero);
            Box(frame, new Vector3(-1.25f, 2.1f, 0), new Vector3(0.4f, 4.2f, 0.4f));
            Box(frame, new Vector3(1.25f, 2.1f, 0), new Vector3(0.4f, 4.2f, 0.4f));
            // the crystal bell hangs at giant head height
            var gem = AssetDatabase.LoadAssetAtPath<Mesh>($"{AssetIO.Root}/Models/Puzzle/RuneCrystal_Gem.asset");
            var bell = MeshObj(ctx, root.transform, "Bell", gem, ctx.lib.crystalGold, new Vector3(0, 3.35f, 0));
            bell.transform.localScale = new Vector3(1.3f, 0.8f, 1.3f);
            var spin = bell.AddComponent<Animation>();
            AnimationUtility.SetAnimationClips(spin, new[] { ctx.lib.spin });
            spin.clip = ctx.lib.spin; spin.playAutomatically = true; spin.wrapMode = WrapMode.Loop;

            var sensor = Obj(root.transform, "GiantZone", Vector3.zero);
            Box(sensor, new Vector3(0, 1.2f, 0), new Vector3(2.0f, 2.4f, 2.0f), true);
            sensor.AddComponent<WeightZone>();
            var wp = sensor.AddComponent<WeightPlate>();
            wp.giantOnly = true;
            wp.glow = GlowLight(root, new Vector3(0, 3.2f, 0), new Color(1f, 0.75f, 0.4f), 4f, 1.6f);
            wp.tooLightHint = "The crystal bell hangs way up high... only a giant could ring it.";
            StageKit.KeepClear(ctx, levelPos, 1.8f, 1.4f);
            return wp;
        }

        static Light GlowLight(GameObject parent, Vector3 pos, Color color, float range, float intensity)
        {
            var go = new GameObject("GlowLight");
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            return l;
        }

        // ------------------------------------------------------------------ gate + link
        public static GameObject Gate(StageContext ctx, string name, Vector3 levelPos, float yaw)
        {
            var gate = StageKit.Place(ctx, "Gate", ctx.puzzle, levelPos, yaw, 1f, name, false);
            StageKit.KeepClear(ctx, levelPos, 2.2f, 2.2f);
            return gate;
        }

        public static PuzzleLink Link(GameObject host, PuzzleSensor[] sensors, bool latch, GameObject[] show, GameObject[] hide, string hint = null, string objective = null)
        {
            var link = host.AddComponent<PuzzleLink>();
            link.sensors = sensors;
            link.latch = latch;
            link.showWhenOn = show ?? new GameObject[0];
            link.hideWhenOn = hide ?? new GameObject[0];
            link.onHint = hint;
            link.onObjective = objective;
            return link;
        }

        // ------------------------------------------------------------------ counterweight lift
        public static CounterweightLift Lift(StageContext ctx, string name, Vector3 a, Vector3 b, float travel, Vector3 platformSize)
        {
            var root = Obj(ctx.puzzle, name, (a + b) * 0.5f);
            var lift = root.AddComponent<CounterweightLift>();
            lift.travel = travel;
            lift.beamHeight = travel + 2.2f;
            var mb = new MeshBuilder(seed++);
            mb.BevelBox(new Vector3(0, -0.2f, 0), new Vector3(platformSize.x, 0.4f, platformSize.z), 0.06f, mb.FacetedTwo(Pal.Wood, Pal.WoodDark, 4));
            mb.BevelBox(new Vector3(0, 0.02f, 0), new Vector3(platformSize.x - 0.5f, 0.06f, platformSize.z - 0.5f), 0.02f, MeshBuilder.Flat(Pal.Gold, 4));
            var deck = SaveMesh(ctx, mb.ToMesh($"LiftDeck_{ctx.stage}"), $"LiftDeck_{ctx.stage}");
            var rope = new MeshBuilder(seed++);
            rope.BevelBox(Vector3.zero, new Vector3(0.08f, 1f, 0.08f), 0.01f, MeshBuilder.Flat(Pal.Rope, 3));
            var ropeMesh = SaveMesh(ctx, rope.ToMesh($"LiftRope_{ctx.stage}"), $"LiftRope_{ctx.stage}");

            Rigidbody Platform(string label, Vector3 pos, out WeightZone zone, out Transform ropeT)
            {
                var p = MeshObj(ctx, root.transform, label, deck, ctx.lib.atlas, pos - root.transform.localPosition);
                var rb = p.AddComponent<Rigidbody>();
                rb.isKinematic = true; rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.Interpolate;
                Box(p, new Vector3(0, -0.2f, 0), new Vector3(platformSize.x, 0.4f, platformSize.z));
                var z = Obj(p.transform, "RiderZone", Vector3.zero);
                Box(z, new Vector3(0, 0.75f, 0), new Vector3(platformSize.x - 0.15f, 1.4f, platformSize.z - 0.15f), true);
                zone = z.AddComponent<WeightZone>();
                var r = MeshObj(ctx, root.transform, label + "_Rope", ropeMesh, ctx.lib.atlas, pos - root.transform.localPosition + new Vector3(0, travel * 0.5f, -platformSize.z * 0.5f + 0.15f));
                ropeT = r.transform;
                StageKit.KeepClear(ctx, pos, platformSize.x * 0.5f + 0.5f, platformSize.z * 0.5f + 0.5f);
                return rb;
            }
            lift.platformA = Platform("PlatformA", a, out lift.zoneA, out lift.ropeA);
            lift.platformB = Platform("PlatformB", b, out lift.zoneB, out lift.ropeB);

            // frame: corner posts and a beam with a pulley
            var fb = new MeshBuilder(seed++);
            var post = fb.Faceted(Pal.WoodDark, 3, 1, 1.1f);
            float H = travel + 2.4f;
            foreach (var c in new[] { a, b })
            {
                Vector3 lc = c - root.transform.localPosition;
                foreach (var sx in new[] { -1f, 1f })
                    fb.BevelBox(lc + new Vector3(sx * (platformSize.x * 0.5f + 0.2f), H * 0.5f, -platformSize.z * 0.5f + 0.15f), new Vector3(0.24f, H, 0.24f), 0.04f, post);
            }
            Vector3 la = a - root.transform.localPosition, lb = b - root.transform.localPosition;
            Vector3 mid = (la + lb) * 0.5f;
            float span = (lb - la).magnitude + platformSize.x + 0.8f;
            float beamYaw = Mathf.Atan2((lb - la).x, (lb - la).z) * Mathf.Rad2Deg;
            fb.Push(mid + new Vector3(0, H, -platformSize.z * 0.5f + 0.15f), Quaternion.Euler(0, beamYaw, 0));
            fb.BevelBox(Vector3.zero, new Vector3(0.3f, 0.3f, span), 0.05f, post);
            fb.Pop();
            var frame = MeshObj(ctx, root.transform, "Frame", SaveMesh(ctx, fb.ToMesh($"LiftFrame_{ctx.stage}"), $"LiftFrame_{ctx.stage}"), ctx.lib.atlas, Vector3.zero);
            StageKit.MakeStatic(frame);
            return lift;
        }

        // ------------------------------------------------------------------ sky-glass bridge
        public static void GlassBridge(StageContext ctx, string name, Vector3 start, int tiles, float tileDepth = 1.05f, float width = 2.0f)
        {
            var root = Obj(ctx.puzzle, name, start);
            var mb = new MeshBuilder(seed++);
            mb.BevelBox(new Vector3(0, -0.12f, 0), new Vector3(width, 0.24f, tileDepth - 0.06f), 0.05f, MeshBuilder.Flat(Pal.Stone, 6));
            var glass = SaveMesh(ctx, mb.ToMesh($"SkyGlass_{ctx.stage}"), $"SkyGlass_{ctx.stage}");
            for (int i = 0; i < tiles; i++)
            {
                var tile = Obj(root.transform, "Tile" + i, new Vector3(0, 0, i * tileDepth + tileDepth * 0.5f));
                var solid = Box(tile, new Vector3(0, -0.12f, 0), new Vector3(width, 0.24f, tileDepth));
                var vis = MeshObj(ctx, tile.transform, "Glass", glass, ctx.lib.crystalBlue, Vector3.zero);
                vis.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var zone = Obj(tile.transform, "Zone", Vector3.zero);
                Box(zone, new Vector3(0, 0.6f, 0), new Vector3(width - 0.1f, 1.1f, tileDepth - 0.05f), true);
                zone.AddComponent<WeightZone>();
                var ft = zone.AddComponent<FragileTile>();
                ft.solid = solid;
                ft.visual = vis.transform;
            }
            StageKit.KeepClear(ctx, start + new Vector3(0, 0, tiles * tileDepth * 0.5f), width * 0.5f + 0.4f, tiles * tileDepth * 0.5f + 0.6f);
        }

        // ------------------------------------------------------------------ causeway (no rails)
        public static GameObject Causeway(StageContext ctx, string name, Vector3 start, float length, float width, Pal stone)
        {
            var mb = new MeshBuilder(seed++);
            mb.BevelBox(new Vector3(0, -0.3f, length * 0.5f), new Vector3(width, 0.6f, length), 0.08f, mb.FacetedTwo(stone, Pal.RockCool, 4));
            for (int i = 0; i < Mathf.FloorToInt(length / 2f); i++)
                mb.BevelBox(new Vector3(0, -0.9f, 1f + i * 2f), new Vector3(width * 0.6f, 0.6f, 0.9f), 0.06f, MeshBuilder.Flat(Pal.RockDark, 3));
            var go = MeshObj(ctx, ctx.bridges, name, SaveMesh(ctx, mb.ToMesh("Causeway_" + name), "Causeway_" + name), ctx.lib.atlas, start);
            Box(go, new Vector3(0, -0.3f, length * 0.5f), new Vector3(width, 0.6f, length + 0.6f));
            StageKit.MakeStatic(go);
            StageKit.KeepClear(ctx, start + new Vector3(0, 0, length * 0.5f), width * 0.5f + 0.3f, length * 0.5f);
            return go;
        }

        // ------------------------------------------------------------------ air: updraft & wind
        static Material WindMaterial(StageContext ctx, string name, Color tint)
        {
            return AssetIO.SaveGlowMaterial($"{AssetIO.Root}/Materials/{name}.mat", tint, ctx.lib.barrierTex);
        }

        static Mesh Tube(StageContext ctx, string name, float radius, float height, int seg = 24)
        {
            var m = new Mesh { name = name };
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                var p = new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius);
                v.Add(p); v.Add(p + Vector3.up * height);
                uv.Add(new Vector2(i / (float)seg * 3f, 0)); uv.Add(new Vector2(i / (float)seg * 3f, height / 2f));
            }
            for (int i = 0; i < seg; i++)
            {
                int k = i * 2;
                t.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 });
            }
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMesh(ctx, m, name);
        }

        /// <summary>Feather-only updraft. Visual swirls scroll upward with the course ScrollingUVs script.</summary>
        public static GameObject Updraft(StageContext ctx, string name, Vector3 levelPos, float height)
        {
            var root = Obj(ctx.puzzle, name, levelPos);
            Box(root, new Vector3(0, height * 0.5f, 0), new Vector3(1.9f, height, 1.9f), true);
            root.AddComponent<Updraft>();
            var mat = WindMaterial(ctx, "M_Updraft", new Color(0.75f, 1f, 1f, 0.32f));
            for (int i = 0; i < 2; i++)
            {
                var tube = MeshObj(ctx, root.transform, "Swirl" + i, Tube(ctx, $"UpdraftTube_{height:0}_{i}", 0.75f - i * 0.22f, height), mat, Vector3.zero);
                tube.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tube.AddComponent<ScrollingUVs>().uvAnimationRate = new Vector2(0.15f * (i == 0 ? 1 : -1), -0.9f - i * 0.5f);
            }
            // stone vent at the base
            var mb = new MeshBuilder(seed++);
            foreach (var p in new[] { new Vector3(0, 0.08f, -0.95f), new Vector3(0, 0.08f, 0.95f) })
                mb.BevelBox(p, new Vector3(2.2f, 0.16f, 0.3f), 0.04f, MeshBuilder.Flat(Pal.StoneGray, 4));
            foreach (var p in new[] { new Vector3(-0.95f, 0.08f, 0), new Vector3(0.95f, 0.08f, 0) })
                mb.BevelBox(p, new Vector3(0.3f, 0.16f, 1.6f), 0.04f, MeshBuilder.Flat(Pal.StoneGray, 4));
            for (int i = -1; i <= 1; i++)
                mb.BevelBox(new Vector3(i * 0.45f, 0.05f, 0), new Vector3(0.12f, 0.1f, 1.6f), 0.02f, MeshBuilder.Flat(Pal.Metal, 3));
            MeshObj(ctx, root.transform, "Vent", SaveMesh(ctx, mb.ToMesh("UpdraftVent"), "UpdraftVent"), ctx.lib.atlas, Vector3.zero);
            GlowLight(root, new Vector3(0, 0.8f, 0), new Color(0.6f, 0.95f, 1f), 4f, 1.2f);
            StageKit.KeepClear(ctx, levelPos, 1.4f, 1.4f);
            return root;
        }

        /// <summary>Side wind over a causeway; ribbons of streaks scroll with the course ScrollingUVs script.</summary>
        public static GameObject Wind(StageContext ctx, string name, Vector3 levelCenter, Vector3 size, Vector3 localDirection)
        {
            var root = Obj(ctx.puzzle, name, levelCenter);
            Box(root, new Vector3(0, size.y * 0.5f, 0), size, true);
            var ws = root.AddComponent<WindStream>();
            ws.localDirection = localDirection;
            var mat = WindMaterial(ctx, "M_WindStreak", new Color(1f, 1f, 1f, 0.35f));
            var rng = new System.Random(ctx.stage * 31);
            float yaw = Mathf.Atan2(localDirection.x, localDirection.z) * Mathf.Rad2Deg;
            for (int i = 0; i < 9; i++)
            {
                float len = size.x * 1.6f;
                var m = new Mesh { name = "WindRibbon" };
                float w = 0.12f + (float)rng.NextDouble() * 0.12f;
                m.SetVertices(new List<Vector3> { new Vector3(-w, 0, -len * 0.5f), new Vector3(w, 0, -len * 0.5f), new Vector3(-w, 0, len * 0.5f), new Vector3(w, 0, len * 0.5f) });
                m.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 0.08f), new Vector2(2.5f, 0), new Vector2(2.5f, 0.08f) });
                m.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
                m.RecalculateNormals();
                var mesh = SaveMesh(ctx, m, $"WindRibbon_{i}");
                float y = 0.4f + (float)rng.NextDouble() * (size.y - 0.6f);
                float z = ((float)rng.NextDouble() - 0.5f) * size.z;
                var rib = MeshObj(ctx, root.transform, "Streak" + i, mesh, mat, new Vector3(0, y, z), yaw);
                rib.transform.localRotation = Quaternion.Euler(0, yaw, (float)rng.NextDouble() * 50f - 25f);
                rib.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rib.AddComponent<ScrollingUVs>().uvAnimationRate = new Vector2(-1.6f - (float)rng.NextDouble(), 0f);
            }
            return root;
        }

        // ------------------------------------------------------------------ misc
        public static void Checkpoint(StageContext ctx, Vector3 levelPos, Vector3 size)
        {
            var go = Obj(ctx.puzzle, "Checkpoint", levelPos);
            Box(go, new Vector3(0, size.y * 0.5f, 0), size, true);
            go.AddComponent<RespawnCheckpoint>();
        }

        /// <summary>Crystal pickup: the course HitAndDestroy script removes the seal and the crystal itself.</summary>
        public static GameObject Crystal(StageContext ctx, string prefab, Vector3 levelPos, GameObject seal)
        {
            var c = StageKit.Place(ctx, prefab, ctx.puzzle, levelPos, 0f, 1f, prefab, false);
            Wire.DestroyTarget(c, "Player", seal);
            Wire.DestroyTarget(c, "Player", c);
            return c;
        }

        public static GameObject Seal(StageContext ctx, Transform parent, string name, Vector3 localPos)
        {
            var seal = StageKit.Place(ctx, "RuneSeal", ctx.puzzle, Vector3.zero, 0f, 0.32f, name, false);
            seal.transform.SetParent(parent, false);
            seal.transform.localPosition = localPos;
            seal.transform.localScale = Vector3.one * 0.32f;
            foreach (var col in seal.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
            return seal;
        }
    }
}
