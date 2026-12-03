using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Builds the Stage 1 mushroom seesaw (see <see cref="MushroomSeesaw"/>): a two-board log plank
    /// on an axle held by two spotted mushroom posts, painted arrows on each end, a vine that runs
    /// from a post on the summit rim across the gap to the bell mushroom on the court, a glowing
    /// moss landing pad, and tall breathing mushrooms around it. All meshes are low-poly and made
    /// here with MeshBuilder; swap them for modeller FBX files later by replacing the renderers
    /// under each part (names listed in Docs/06_NEW_PUZZLES_TH.md).
    /// Local space of the seesaw root: plank along +z (launch end, towards the court), ground y = 0.
    /// </summary>
    public static class MushroomSeesawKit
    {
        const string Gen = AssetIO.Root + "/Generated/MushroomSeesaw";
        const float PivotHeight = 0.26f, HalfLength = 1.9f, PlankWidth = 1.3f, PlankThick = 0.2f;

        static Material wood, woodDark, stem, capRed, capTeal, spots, moss, vine, arrowUp, arrowDown, padGlow;

        public static MushroomSeesaw Build(StageContext ctx, Vector3 at, Vector3 landingAt, Vector3 remoteAt)
        {
            Materials();
            var root = new GameObject("MushroomSeesaw");
            root.transform.SetParent(ctx.puzzle, false);
            root.transform.localPosition = at;
            var seesaw = root.AddComponent<MushroomSeesaw>();
            var jigglers = new List<MushroomJiggle>();

            // ---------------------------------------------------------------- plank on its axle
            var plankGo = new GameObject("Plank");
            plankGo.transform.SetParent(root.transform, false);
            plankGo.transform.localPosition = new Vector3(0f, PivotHeight, 0f);
            var rb = plankGo.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            BiomeKit.Box(plankGo, Vector3.zero, new Vector3(PlankWidth, PlankThick, HalfLength * 2f));
            Part(plankGo.transform, "Boards", PlankMesh(), wood);
            Part(plankGo.transform, "Battens", BattenMesh(), woodDark);
            Part(plankGo.transform, "Arrow_Launch", ArrowMesh(+1), arrowUp).transform.localPosition = new Vector3(0f, PlankThick * 0.5f + 0.012f, HalfLength - 0.75f);
            Part(plankGo.transform, "Arrow_Slam", ArrowMesh(-1), arrowDown).transform.localPosition = new Vector3(0f, PlankThick * 0.5f + 0.012f, -HalfLength + 0.75f);
            var ready = BiomeKit.Glow(plankGo, new Vector3(0f, 0.6f, HalfLength - 0.75f), new Color(0.55f, 0.92f, 1f), 2.6f, 1.1f);
            var ropeEnd = new GameObject("RopeEnd").transform;
            ropeEnd.SetParent(plankGo.transform, false);
            ropeEnd.localPosition = new Vector3(-0.62f, 0f, -HalfLength + 0.08f);   // same side as the summit vine post
            seesaw.plank = rb;
            seesaw.readyGlow = ready;

            // axle log through the plank, held by two mushroom posts
            var axle = new MeshBuilder(901);
            axle.Tube(new[] { new Vector3(-1.05f, 0f, 0f), new Vector3(1.05f, 0f, 0f) }, new[] { 0.08f, 0.08f }, 8, (i, s) => Vector2.zero);
            Part(root.transform, "Axle", Save(axle, "Axle"), woodDark).transform.localPosition = new Vector3(0f, PivotHeight, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                var post = Mushroom(root.transform, s < 0 ? "Post_L" : "Post_R", new Vector3(s * 1.0f, 0f, 0f), 0.62f, 0.42f, capRed, 910 + s, 0f);
                var cap = post.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0f, 0.35f, 0f); cap.radius = 0.16f; cap.height = 0.7f;
                var j = Jiggle(post, 0.015f, 0.3f);
                jigglers.Add(j);
                if (s < 0) seesaw.fulcrum = post.transform;
            }

            // ---------------------------------------------------------------- weight zones over each half
            seesaw.launchZone = Zone(root.transform, "LaunchZone", new Vector3(0f, 1.15f, HalfLength * 0.55f), new Vector3(PlankWidth + 0.2f, 2.3f, HalfLength + 0.1f));
            seesaw.slamZone = Zone(root.transform, "SlamZone", new Vector3(0f, 1.15f, -HalfLength * 0.55f), new Vector3(PlankWidth + 0.2f, 2.3f, HalfLength + 0.1f));

            // ---------------------------------------------------------------- vine pulley post beside the slam end (left;
            // the right side stays a clear lane to walk round to the low launch end)
            var pulley = Post(root.transform, "VinePost_Summit", new Vector3(-1.05f, 0f, -HalfLength + 0.1f), 1.55f, 920);
            jigglers.Add(pulley.cap);

            // ---------------------------------------------------------------- tall mushrooms around (they breathe and jiggle)
            var decor = new (Vector3 pos, float h, float r, bool teal, bool light)[]
            {
                (new Vector3(-2.0f, 0f, 1.3f), 2.9f, 1.05f, false, true),
                (new Vector3(-2.2f, 0f, -2.7f), 2.1f, 0.8f, true, false),
                (new Vector3(2.75f, 0f, 1.3f), 1.5f, 0.6f, false, false),
            };
            for (int i = 0; i < decor.Length; i++)
            {
                var d = decor[i];
                var m = Mushroom(root.transform, "Mushroom_" + i, d.pos, d.h, d.r, d.teal ? capTeal : capRed, 930 + i, (i % 2 == 0 ? 1f : -1f) * 6f);
                var col = m.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, d.h * 0.45f, 0f); col.radius = d.r * 0.3f; col.height = d.h * 0.9f;
                var j = Jiggle(m, 0.03f, 0.25f);
                if (d.light)
                {
                    j.pulseLight = BiomeKit.Glow(m, new Vector3(0f, d.h * 0.8f, 0f), new Color(1f, 0.78f, 0.6f), 4f, 0.8f);
                    j.lightBase = 0.6f; j.lightPulse = 0.4f;
                }
                jigglers.Add(j);
            }

            // ---------------------------------------------------------------- landing pad on the court
            var pad = new GameObject("LandingPad");
            pad.transform.SetParent(ctx.puzzle, false);
            pad.transform.localPosition = landingAt;
            var padArt = new GameObject("Art");
            padArt.transform.SetParent(pad.transform, false);
            Part(padArt.transform, "Moss", PadMesh(1.25f, 0.06f, 940), moss);
            Part(padArt.transform, "GlowRing", RingMesh(1.05f, 0.09f, 0.08f), padGlow);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f + 0.4f;
                var small = Mushroom(padArt.transform, "PadMushroom_" + i, new Vector3(Mathf.Cos(a) * 1.45f, 0f, Mathf.Sin(a) * 1.45f), 0.35f + 0.08f * (i % 3), 0.18f + 0.03f * (i % 2), i % 2 == 0 ? capTeal : capRed, 950 + i, 0f);
                jigglers.Add(Jiggle(small, 0.04f, 0.5f));
            }
            var padJiggle = Jiggle(padArt, 0.02f, 0.35f);
            padJiggle.pulseLight = BiomeKit.Glow(pad, new Vector3(0f, 0.5f, 0f), new Color(0.55f, 0.92f, 1f), 3.2f, 0.9f);
            padJiggle.lightBase = 0.7f; padJiggle.lightPulse = 0.5f;
            seesaw.landing = pad.transform;
            seesaw.landingPad = padJiggle;
            StageKit.KeepClear(ctx, landingAt, 1.7f, 1.7f);

            // ---------------------------------------------------------------- bell mushroom on the court, tied to the vine
            var bell = new GameObject("BellMushroom");
            bell.transform.SetParent(ctx.puzzle, false);
            bell.transform.localPosition = remoteAt;
            var bellCap = new GameObject("Cap");
            bellCap.transform.SetParent(bell.transform, false);
            Part(bellCap.transform, "Pad", BellPadMesh(1.0f, 0.16f), capTeal);
            Part(bellCap.transform, "Spots", SpotsOnDisc(1.0f, 0.16f, 960), spots);
            var step = new GameObject("Step (collider)");
            step.transform.SetParent(bell.transform, false);
            BiomeKit.Box(step, new Vector3(0f, 0.06f, 0f), new Vector3(1.7f, 0.12f, 1.7f));
            seesaw.remoteZone = Zone(bell.transform, "Zone", new Vector3(0f, 0.8f, 0f), new Vector3(2.0f, 1.6f, 2.0f));
            seesaw.remoteCap = bellCap.transform;
            var bellPost = Post(bell.transform, "VinePost_Court", new Vector3(0f, 0f, -1.45f), 1.95f, 970);
            jigglers.Add(bellPost.cap);
            BiomeKit.Glow(bell, new Vector3(0f, 0.7f, 0f), new Color(0.55f, 0.92f, 1f), 3f, 1.0f);
            StageKit.KeepClear(ctx, remoteAt, 1.6f, 2.2f);

            // ---------------------------------------------------------------- the vine
            var ropeGo = new GameObject("Vine");
            ropeGo.transform.SetParent(root.transform, false);
            var line = ropeGo.AddComponent<LineRenderer>();
            line.sharedMaterial = vine;
            line.widthMultiplier = 0.1f;
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            line.textureMode = LineTextureMode.Stretch;
            seesaw.rope = line;
            seesaw.ropeStart = bellPost.top;
            seesaw.ropePulley = pulley.top;
            seesaw.ropeEnd = ropeEnd;
            seesaw.jigglers = jigglers.ToArray();

            // Posts and mushrooms stay solid for players but don't push the third-person camera in
            // (the camera's sphere cast skips the Ignore Raycast layer).
            foreach (var go in new[] { root, pad, bell })
                foreach (var col in go.GetComponentsInChildren<CapsuleCollider>(true))
                    col.gameObject.layer = 2;

            StageKit.KeepClear(ctx, at, 1.9f, 3.0f);
            StageKit.ClearStatic(root);
            StageKit.ClearStatic(pad);
            StageKit.ClearStatic(bell);
            return seesaw;
        }

        // ================================================================ pieces
        static WeightZone Zone(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            BiomeKit.Box(go, Vector3.zero, size, true);
            return go.AddComponent<WeightZone>();
        }

        static MushroomJiggle Jiggle(GameObject go, float breathe, float squash)
        {
            var j = go.AddComponent<MushroomJiggle>();
            j.breathe = breathe;
            j.squash = squash;
            j.breatheSpeed = 1.0f + (Mathf.Abs(go.name.GetHashCode()) % 7) * 0.09f;   // deterministic per name
            return j;
        }

        /// <summary>Log post with a little mushroom on top; returns the cap jiggle and the vine tie point.</summary>
        static (MushroomJiggle cap, Transform top) Post(Transform parent, string name, Vector3 at, float height, int seed)
        {
            var post = new GameObject(name);
            post.transform.SetParent(parent, false);
            post.transform.localPosition = at;
            var mb = new MeshBuilder(seed);
            mb.Lathe(Vector3.zero, new[] { new Vector2(0.17f, 0f), new Vector2(0.14f, height * 0.5f), new Vector2(0.12f, height) }, 7, (i, s) => Vector2.zero);
            Part(post.transform, "Log", Save(mb, name + "_Log"), woodDark);
            // a vine knot wrapped around the top
            var knot = new MeshBuilder(seed + 1);
            knot.Torus(new Vector3(0f, height - 0.18f, 0f), Quaternion.identity, 0.15f, 0.045f, 10, 5, Vector2.zero);
            Part(post.transform, "Knot", Save(knot, name + "_Knot"), vine);
            var col = post.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, height * 0.5f, 0f); col.radius = 0.17f; col.height = height;
            var cap = Mushroom(post.transform, "Cap", new Vector3(0f, height - 0.05f, 0f), 0.32f, 0.26f, capRed, seed + 2, 8f);
            var top = new GameObject("VineTie").transform;
            top.SetParent(post.transform, false);
            top.localPosition = new Vector3(0f, height - 0.18f, 0f);
            return (Jiggle(cap, 0.04f, 0.6f), top);
        }

        /// <summary>A spotted mushroom: lathed stem, domed cap with a lip, cream spots. Pivot at the base.</summary>
        static GameObject Mushroom(Transform parent, string name, Vector3 at, float height, float capR, Material capMat, int seed, float lean)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(lean, seed * 37f % 360f, lean * 0.5f);
            var art = go.transform;

            float sr = Mathf.Max(0.05f, capR * 0.3f);
            var st = new MeshBuilder(seed);
            st.Lathe(Vector3.zero, new[] {
                new Vector2(sr * 1.25f, 0f), new Vector2(sr * 1.05f, height * 0.12f), new Vector2(sr * 0.9f, height * 0.5f),
                new Vector2(sr * 0.95f, height * 0.78f), new Vector2(sr * 0.7f, height * 0.86f) }, 8, (i, s) => Vector2.zero, true, false);
            Part(art, "Stem", Save(st, "Stem_" + seed), stem);

            float y0 = height * 0.72f, top = height;
            var cp = new MeshBuilder(seed + 100);
            cp.Lathe(Vector3.zero, new[] {
                new Vector2(sr * 0.8f, y0), new Vector2(capR * 0.92f, y0 + (top - y0) * 0.05f), new Vector2(capR, y0 + (top - y0) * 0.22f),
                new Vector2(capR * 0.93f, y0 + (top - y0) * 0.5f), new Vector2(capR * 0.7f, y0 + (top - y0) * 0.82f),
                new Vector2(capR * 0.34f, y0 + (top - y0) * 0.98f), new Vector2(0.001f, top) }, 10, (i, s) => Vector2.zero, true, false);
            Part(art, "Cap", Save(cp, "Cap_" + seed), capMat);

            var sp = new MeshBuilder(seed + 200);
            int count = Mathf.Clamp(Mathf.RoundToInt(capR * 9f), 3, 10);
            for (int i = 0; i < count; i++)
            {
                float a = sp.R(0f, Mathf.PI * 2f), k = sp.R(0.25f, 0.85f);
                // on the dome: radius k of the cap, height from the dome profile
                float r = capR * k * 0.95f;
                float y = y0 + (top - y0) * Mathf.Lerp(0.98f, 0.4f, k * k);
                Vector3 p = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                Vector3 n = (p - new Vector3(0f, y0, 0f)).normalized;
                sp.Push(p, Quaternion.FromToRotation(Vector3.up, n), new Vector3(1f, 0.35f, 1f));
                sp.IcoSphere(Vector3.zero, capR * sp.R(0.1f, 0.16f), 1, (q, c) => Vector2.zero);
                sp.Pop();
            }
            Part(art, "Spots", Save(sp, "Spots_" + seed), spots);
            return go;
        }

        // ================================================================ meshes
        static Mesh PlankMesh()
        {
            var mb = new MeshBuilder(880);
            foreach (float x in new[] { -0.33f, 0.33f })
                mb.BevelBox(new Vector3(x, 0f, 0f), new Vector3(0.62f, PlankThick, HalfLength * 2f), 0.05f, (n, c) => Vector2.zero, 0.012f);
            // rounded ends of the boards poke out a touch, like cut logs
            return Save(mb, "Plank_Boards");
        }

        static Mesh BattenMesh()
        {
            var mb = new MeshBuilder(881);
            foreach (float z in new[] { -1.35f, 0f, 1.35f })
                mb.BevelBox(new Vector3(0f, -PlankThick * 0.5f - 0.04f, z), new Vector3(PlankWidth + 0.08f, 0.1f, 0.24f), 0.03f, (n, c) => Vector2.zero);
            // pegs on top of the battens
            foreach (float z in new[] { -1.35f, 1.35f })
                foreach (float x in new[] { -0.5f, 0.5f })
                    mb.BevelBox(new Vector3(x, PlankThick * 0.5f + 0.01f, z), new Vector3(0.09f, 0.03f, 0.09f), 0.01f, (n, c) => Vector2.zero);
            return Save(mb, "Plank_Battens");
        }

        /// <summary>Two flat chevrons painted on the plank: pointing outwards-up (launch) or in-down (slam).</summary>
        static Mesh ArrowMesh(int dir)
        {
            var mb = new MeshBuilder(882 + dir);
            for (int i = 0; i < 2; i++)
            {
                float z = (i - 0.5f) * 0.32f * dir;
                foreach (int s in new[] { -1, 1 })
                {
                    mb.Push(new Vector3(s * 0.16f, 0f, z), Quaternion.Euler(0f, s * 40f * dir, 0f));
                    mb.Box(Vector3.zero, new Vector3(0.42f, 0.02f, 0.1f), (n, c) => Vector2.zero);
                    mb.Pop();
                }
            }
            return Save(mb, dir > 0 ? "Arrow_Launch" : "Arrow_Slam");
        }

        static Mesh PadMesh(float r, float h, int seed)
        {
            var mb = new MeshBuilder(seed);
            var prof = new[] { new Vector2(r, 0f), new Vector2(r * 0.96f, h * 0.8f), new Vector2(r * 0.7f, h), new Vector2(0.001f, h * 1.1f) };
            mb.Lathe(Vector3.zero, prof, 12, (i, s) => Vector2.zero, false, false);
            return Save(mb, "LandingPad_Moss");
        }

        static Mesh RingMesh(float r, float tube, float y)
        {
            var mb = new MeshBuilder(941);
            mb.Torus(new Vector3(0f, y, 0f), Quaternion.identity, r, tube, 24, 5, Vector2.zero);
            return Save(mb, "LandingPad_Ring");
        }

        static Mesh BellPadMesh(float r, float h)
        {
            var mb = new MeshBuilder(961);
            var prof = new[] { new Vector2(r * 0.55f, 0f), new Vector2(r, h * 0.35f), new Vector2(r * 0.97f, h * 0.75f), new Vector2(r * 0.7f, h), new Vector2(0.001f, h * 1.08f) };
            mb.Lathe(Vector3.zero, prof, 12, (i, s) => Vector2.zero, true, false);
            return Save(mb, "BellMushroom_Pad");
        }

        static Mesh SpotsOnDisc(float r, float h, int seed)
        {
            var mb = new MeshBuilder(seed);
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2f / 7f + mb.R(-0.2f, 0.2f), k = i == 0 ? 0f : mb.R(0.45f, 0.72f);
                var p = new Vector3(Mathf.Cos(a) * r * k, h * (k < 0.1f ? 1.08f : 0.98f), Mathf.Sin(a) * r * k);
                mb.Push(p, Quaternion.identity, new Vector3(1f, 0.3f, 1f));
                mb.IcoSphere(Vector3.zero, mb.R(0.1f, 0.15f), 1, (q, c) => Vector2.zero);
                mb.Pop();
            }
            return Save(mb, "BellMushroom_Spots");
        }

        // ================================================================ helpers
        static GameObject Part(Transform parent, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go;
        }

        static Mesh Save(MeshBuilder mb, string name) => AssetIO.SaveMesh(mb.ToMesh(name), Gen + "/" + name + ".asset", false);

        static void Materials()
        {
            wood = Mat("Seesaw_Wood", "C08A56");
            woodDark = Mat("Seesaw_WoodDark", "8A5A36");
            stem = Mat("Mushroom_Stem", "F3E3C6");
            capRed = Mat("Mushroom_CapCoral", "E2674F");
            capTeal = Mat("Mushroom_CapTeal", "5FB8B4");
            spots = Mat("Mushroom_Spots", "FFF4DE", "FFE9C0", 0.25f);
            moss = Mat("Seesaw_Moss", "86B451");
            vine = Mat("Seesaw_Vine", "5E8F38");
            arrowUp = Mat("Seesaw_ArrowLaunch", "9FE6F2", "9FE6F2", 0.55f);
            arrowDown = Mat("Seesaw_ArrowSlam", "F6B25E", "F6B25E", 0.5f);
            padGlow = Mat("Seesaw_PadGlow", "A8EEF6", "A8EEF6", 0.9f);
        }

        static Material Mat(string name, string hex, string emissionHex = null, float emission = 0f)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            Color e = Color.black;
            if (emissionHex != null && ColorUtility.TryParseHtmlString("#" + emissionHex, out var ec)) e = ec * emission;
            return AssetIO.SaveMaterial(AssetIO.Root + "/Materials/" + name + ".mat", c, null, 0.08f, e, false);
        }
    }
}
