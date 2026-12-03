using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Builds the Stage 3 "Eclipse Isle" orrery (<see cref="EclipseOrrery"/>) from low-poly MeshBuilder pieces:
    ///  • the spire: an octagonal moonstone plinth and column with three brass gear collars, a capital and a
    ///    floating sun crystal with two spinning halos on top;
    ///  • the moon ring: a silver ring with a spoke carrying the moon (and three small star beads), on a tilt pivot;
    ///  • the moon wheel: a cantilevered crystal hamster wheel at the foot of the spire, open on its outer face,
    ///    with a ceiling only Tiny Ember fits under;
    ///  • the balance pan: a silver pan sunk into the floor, hung on three chains from a brass arm on the spire;
    ///  • the sun dial: a gold sun face in a stone ring on a stalk above the star waygate, plus the shadow disc.
    /// Part names match Docs/08_ECLIPSE_ISLE_TH.md so the pieces can be swapped for FBX models.
    /// Positions are level space; the orrery's +z points at the waygate.
    /// </summary>
    public static class EclipseKit
    {
        const string Gen = AssetIO.Root + "/Generated/Eclipse";
        public const float RingRadius = 2.4f;
        public const float MoonRadius = 0.3f;
        public const float DialRadius = 0.62f;
        public static readonly Vector3 WheelOffset = new Vector3(2.4f, 0f, -0.2f);
        public static readonly Vector3 PanOffset = new Vector3(-2.6f, 0f, -0.2f);
        const float WheelR = 0.62f, WheelHalfW = 0.45f, WheelY = 0.7f, Ceiling = 1.15f;

        static Material stone, stoneDark, silver, brass, gold, moonMat, crystal, shadow;

        /// <summary>Builds the orrery at 'at' (ground level) and the dial on the waygate; 'dialHeight' is the
        /// level y of the dial centre, which is also the sun's height so the eclipse line runs level.</summary>
        public static EclipseOrrery Build(StageContext ctx, Vector3 at, Transform waygate, float dialHeight)
        {
            Materials();
            float H = dialHeight;
            var root = new GameObject("EclipseOrrery");
            root.transform.SetParent(ctx.puzzle, false);
            root.transform.localPosition = at;
            var orrery = root.AddComponent<EclipseOrrery>();
            orrery.lineShader = UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>(AssetIO.Root + "/Materials/SunsealLight.shader");
            orrery.moonRadius = MoonRadius;
            orrery.dialRadius = DialRadius;

            // ---------------------------------------------------------------- spire
            var spire = Child(root.transform, "Spire", Vector3.zero);
            float capY = H - 0.85f;
            var plinth = new MeshBuilder(3101);
            plinth.Lathe(Vector3.zero, new[] { new Vector2(1.05f, 0f), new Vector2(1.05f, 0.18f), new Vector2(0.9f, 0.3f), new Vector2(0.78f, 0.3f), new Vector2(0.7f, 0.55f) }, 8, Uv, true, true, 22.5f);
            Part(spire, "Plinth", Save(plinth, "Orrery_Plinth"), stoneDark);
            var column = new MeshBuilder(3102);
            column.Lathe(Vector3.zero, new[] { new Vector2(0.52f, 0.5f), new Vector2(0.46f, capY - 0.4f), new Vector2(0.4f, capY - 0.2f), new Vector2(0.62f, capY - 0.08f), new Vector2(0.62f, capY + 0.08f), new Vector2(0.3f, capY + 0.2f) }, 8, Uv, false, true, 22.5f);
            Part(spire, "Column", Save(column, "Orrery_Column"), stone);
            // the cradle: three thin prongs holding the sun up off the capital
            var cradle = new MeshBuilder(3103);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                cradle.Tube(new[] { o * 0.24f + Vector3.up * (capY + 0.15f), o * 0.42f + Vector3.up * (capY + 0.5f), o * 0.34f + Vector3.up * (H - 0.28f) },
                    new[] { 0.06f, 0.045f, 0.03f }, 5, (r, s) => Vector2.zero);
            }
            Part(spire, "Cradle", Save(cradle, "Orrery_Cradle"), brass);
            BiomeKit.Box(spire.gameObject, new Vector3(0f, H * 0.5f - 0.3f, 0f), new Vector3(1.5f, H - 0.6f, 1.5f));
            spire.gameObject.layer = 2;      // the third-person camera doesn't pull in on it

            // gear collars turning around the column as the ring moves
            var gears = new List<Transform>();
            var ratios = new List<float>();
            float[] gearY = { 1.15f, 1.95f, 2.75f };
            for (int g = 0; g < gearY.Length; g++)
            {
                if (gearY[g] > capY - 0.6f) break;
                var pivot = Child(spire, "Gear_" + (g + 1), new Vector3(0f, gearY[g], 0f));
                var gm = new MeshBuilder(3110 + g);
                float r = 0.66f - g * 0.04f;
                gm.Lathe(Vector3.zero, new[] { new Vector2(r, -0.08f), new Vector2(r, 0.08f) }, 16, Uv, true, true);
                int teeth = 14 - g * 2;
                for (int t = 0; t < teeth; t++)
                {
                    float a = t * 360f / teeth;
                    gm.Push(Vector3.zero, Quaternion.Euler(0f, a, 0f));
                    gm.Box(new Vector3(r + 0.07f, 0f, 0f), new Vector3(0.14f, 0.14f, 0.12f), (n, q) => Vector2.zero);
                    gm.Pop();
                }
                Part(pivot, "Gear", Save(gm, "Orrery_Gear_" + (g + 1)), brass);
                gears.Add(pivot);
                ratios.Add(g % 2 == 0 ? 2.2f : -3.1f);
            }
            orrery.gears = gears.ToArray();
            orrery.gearRatios = ratios.ToArray();

            // ---------------------------------------------------------------- the sun
            var sun = Child(root.transform, "Sun", new Vector3(0f, H, 0f));
            var core = new MeshBuilder(3120);
            core.IcoSphere(Vector3.zero, 0.42f, 1, (n, q) => Vector2.zero);
            Part(sun, "SunCrystal", Save(core, "Orrery_SunCrystal"), gold);
            var halos = new List<Transform>();
            for (int i = 0; i < 2; i++)
            {
                var tiltHalo = Child(sun, "HaloTilt_" + (i + 1), Vector3.zero);
                tiltHalo.localRotation = Quaternion.Euler(i == 0 ? 22f : -34f, i * 60f, 0f);
                var haloSpin = Child(tiltHalo, "Halo_" + (i + 1), Vector3.zero);
                var hm = new MeshBuilder(3121 + i);
                hm.Torus(Vector3.zero, Quaternion.identity, 0.66f + i * 0.16f, 0.03f, 28, 5, Vector2.zero);
                for (int b = 0; b < 4; b++)
                {
                    float a = (b * 90f + i * 45f) * Mathf.Deg2Rad;
                    hm.IcoSphere(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (0.66f + i * 0.16f), 0.06f, 0, (n, q) => Vector2.zero);
                }
                Part(haloSpin, "Halo", Save(hm, "Orrery_Halo_" + (i + 1)), gold);
                halos.Add(haloSpin);
            }
            orrery.sun = sun;
            orrery.sunSpin = halos.ToArray();
            orrery.sunLight = BiomeKit.Glow(sun.gameObject, Vector3.zero, new Color(1f, 0.85f, 0.55f), 7f, 2.6f);

            // ---------------------------------------------------------------- the moon ring
            var tilt = Child(root.transform, "TiltPivot", new Vector3(0f, H, 0f));
            var ring = Child(tilt, "Ring", Vector3.zero);
            var rm = new MeshBuilder(3130);
            rm.Torus(Vector3.zero, Quaternion.identity, RingRadius, 0.055f, 48, 6, Vector2.zero);
            rm.Torus(Vector3.zero, Quaternion.identity, 0.56f, 0.05f, 20, 5, Vector2.zero);                 // hub collar around the sun
            rm.Tube(new[] { new Vector3(0f, 0f, 0.56f), new Vector3(0f, 0f, RingRadius - MoonRadius - 0.04f) }, new[] { 0.045f, 0.035f }, 5, (r, s) => Vector2.zero);
            rm.Tube(new[] { new Vector3(0f, 0f, -0.56f), new Vector3(0f, 0f, -RingRadius) }, new[] { 0.035f, 0.035f }, 5, (r, s) => Vector2.zero);
            foreach (float a in new[] { 90f, 180f, 270f })
            {
                var o = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, RingRadius);
                rm.IcoSphere(o, 0.09f, 0, (n, q) => Vector2.zero);
            }
            Part(ring, "RingBand", Save(rm, "Orrery_Ring"), silver);
            var moonPivot = Child(ring, "MoonPivot", new Vector3(0f, 0f, RingRadius));
            var moon = Child(moonPivot, "Moon", Vector3.zero);
            var mm = new MeshBuilder(3131);
            mm.IcoSphere(Vector3.zero, MoonRadius, 1, (n, q) => Vector2.zero);
            Part(moon, "MoonBody", Save(mm, "Orrery_Moon"), moonMat);
            var craters = new MeshBuilder(3132);
            for (int i = 0; i < 5; i++)
            {
                var d = new Vector3(craters.R(-1f, 1f), craters.R(-1f, 1f), craters.R(-1f, 1f)).normalized;
                craters.Blob(d * (MoonRadius * 0.93f), Vector3.one * craters.R(0.05f, 0.09f), 8, (n, q) => Vector2.zero, 0.1f);
            }
            Part(moon, "Craters", Save(craters, "Orrery_MoonCraters"), stoneDark);
            BiomeKit.Glow(moon.gameObject, Vector3.zero, new Color(0.7f, 0.85f, 1f), 2.5f, 0.8f);
            orrery.tiltPivot = tilt;
            orrery.ring = ring;
            orrery.moon = moon;

            // ---------------------------------------------------------------- the moon wheel (Tiny only)
            var wheel = Child(root.transform, "MoonWheel", WheelOffset);
            var bracket = new MeshBuilder(3140);
            // stone bracket on the spire side holding the axle; the outer face stays open
            bracket.BevelBox(new Vector3(-WheelHalfW - 0.22f, 0.5f, 0f), new Vector3(0.24f, 1.0f, 0.5f), 0.05f, (n, q) => Vector2.zero);
            bracket.BevelBox(new Vector3(-WheelHalfW - 0.22f, 0.03f, 0f), new Vector3(0.5f, 0.06f, 0.9f), 0.03f, (n, q) => Vector2.zero);
            Part(wheel, "Bracket", Save(bracket, "Wheel_Bracket"), stoneDark);
            var axle = new MeshBuilder(3141);
            float toSpire = WheelOffset.x - 0.45f;
            axle.Tube(new[] { new Vector3(-toSpire, WheelY, 0f), new Vector3(-WheelHalfW, WheelY, 0f) }, new[] { 0.07f, 0.07f }, 6, (r, s) => Vector2.zero);
            Part(wheel, "Axle", Save(axle, "Wheel_Axle"), brass);
            var spin = Child(wheel, "WheelSpin", new Vector3(0f, WheelY, 0f));
            var wm = new MeshBuilder(3142);
            Quaternion yz = Quaternion.Euler(0f, 0f, 90f);       // torus in the YZ plane
            foreach (float x in new[] { -WheelHalfW, WheelHalfW }) wm.Torus(new Vector3(x, 0f, 0f), yz, WheelR, 0.045f, 28, 5, Vector2.zero);
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2f / 16f;
                var p = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a)) * WheelR;
                wm.Tube(new[] { p + Vector3.left * WheelHalfW, p + Vector3.right * WheelHalfW }, new[] { 0.025f, 0.025f }, 4, (r, s) => Vector2.zero, false, false);
            }
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                var p = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a)) * WheelR;
                wm.Tube(new[] { new Vector3(-WheelHalfW, 0f, 0f), p + Vector3.left * WheelHalfW }, new[] { 0.035f, 0.03f }, 4, (r, s) => Vector2.zero, false, false);
            }
            wm.Tube(new[] { new Vector3(-WheelHalfW - 0.06f, 0f, 0f), new Vector3(-WheelHalfW + 0.04f, 0f, 0f) }, new[] { 0.13f, 0.13f }, 8, Uv);   // hub
            Part(spin, "Cage", Save(wm, "Wheel_Cage"), crystal);
            orrery.wheelSpin = spin;
            orrery.wheelRadius = WheelR;
            var wcol = Child(wheel, "Colliders", Vector3.zero);
            BiomeKit.Box(wcol.gameObject, new Vector3(-WheelHalfW - 0.06f, 0.75f, 0f), new Vector3(0.14f, 1.5f, 1.5f));         // closed spoke face
            foreach (float z in new[] { -WheelR - 0.1f, WheelR + 0.1f })
                BiomeKit.Box(wcol.gameObject, new Vector3(0f, 0.75f, z), new Vector3(WheelHalfW * 2f + 0.1f, 1.5f, 0.12f));           // ends of the drum
            BiomeKit.Box(wcol.gameObject, new Vector3(0f, (Ceiling + 1.55f) * 0.5f, 0f), new Vector3(WheelHalfW * 2f + 0.1f, 1.55f - Ceiling, WheelR * 2f + 0.3f)); // only Tiny fits under
            var zone = Child(wheel, "Zone", Vector3.zero);
            BiomeKit.Box(zone.gameObject, new Vector3(0f, 0.45f, 0f), new Vector3(WheelHalfW * 2f - 0.1f, 0.9f, WheelR * 2f - 0.1f), true);
            orrery.wheelZone = zone.gameObject.AddComponent<WeightZone>();
            BiomeKit.Glow(wheel.gameObject, new Vector3(0f, WheelY, 0f), new Color(0.6f, 0.85f, 1f), 2.6f, 0.9f);

            // ---------------------------------------------------------------- the balance pan (Heavy)
            var pan = Child(root.transform, "BalancePan", PanOffset);
            var panTop = Child(pan, "PanTop", new Vector3(0f, -0.08f, 0f));
            var pm = new MeshBuilder(3150);
            pm.Lathe(Vector3.zero, new[] { new Vector2(0.7f, 0f), new Vector2(0.86f, 0.1f), new Vector2(0.9f, 0.12f), new Vector2(0.8f, 0.12f), new Vector2(0.68f, 0.06f) }, 16, Uv, true, true);
            Part(panTop, "Pan", Save(pm, "Balance_Pan"), silver);
            var ring2 = new MeshBuilder(3151);
            ring2.Lathe(Vector3.zero, new[] { new Vector2(1.08f, -0.02f), new Vector2(1.08f, 0.05f), new Vector2(0.94f, 0.05f), new Vector2(0.94f, -0.02f) }, 16, Uv, false, false);
            Part(pan, "Socket", Save(ring2, "Balance_Socket"), stoneDark);
            // the arm hangs off the spire at 2.4 m and reaches out over the pan; chains drop to the pan's rim
            float armLen = -PanOffset.x - 0.45f;
            var arm = Child(root.transform, "BalanceArm", new Vector3(-0.45f, 2.4f, PanOffset.z));
            arm.localRotation = Quaternion.Euler(0f, -90f, 0f);           // local +z runs out toward the pan
            var armPivot = Child(arm, "ArmPivot", Vector3.zero);
            var am = new MeshBuilder(3152);
            am.Tube(new[] { Vector3.zero, new Vector3(0f, 0.08f, armLen * 0.5f), new Vector3(0f, 0f, armLen) }, new[] { 0.08f, 0.06f, 0.05f }, 6, (r, s) => Vector2.zero);
            am.IcoSphere(new Vector3(0f, 0f, armLen), 0.12f, 0, (n, q) => Vector2.zero);
            Part(armPivot, "Arm", Save(am, "Balance_Arm"), brass);
            var chains = new MeshBuilder(3153);
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 90f) * Mathf.Deg2Rad;
                Vector3 bottom = new Vector3(Mathf.Cos(a) * 0.82f, -2.25f, armLen + Mathf.Sin(a) * 0.82f);
                Vector3 top = new Vector3(0f, -0.05f, armLen);
                for (int l = 0; l < 9; l++)
                {
                    Vector3 c = Vector3.Lerp(top, bottom, (l + 0.5f) / 9f);
                    chains.Push(c, Quaternion.LookRotation(bottom - top) * Quaternion.Euler(0f, 0f, l % 2 == 0 ? 0f : 90f));
                    chains.Torus(Vector3.zero, Quaternion.Euler(90f, 0f, 0f), 0.07f, 0.018f, 8, 3, Vector2.zero);
                    chains.Pop();
                }
            }
            Part(armPivot, "Chains", Save(chains, "Balance_Chains"), silver);
            var panZone = Child(pan, "Zone", Vector3.zero);
            BiomeKit.Box(panZone.gameObject, new Vector3(0f, 0.8f, 0f), new Vector3(1.6f, 1.4f, 1.6f), true);
            orrery.pan = panZone.gameObject.AddComponent<WeightZone>();
            orrery.panTop = panTop;
            orrery.balanceArm = armPivot;
            BiomeKit.Glow(pan.gameObject, new Vector3(0f, 0.6f, 0f), new Color(0.55f, 0.8f, 1f), 2.6f, 0.8f);

            // ---------------------------------------------------------------- the sun dial above the waygate
            Vector3 gateLevel = ctx.level.InverseTransformPoint(waygate.position);
            float gateTop = BiomeKit.LocalBounds(waygate.gameObject, ctx.puzzle).max.y;
            var dialRoot = Child(ctx.puzzle, "SunDial", new Vector3(gateLevel.x, H, gateLevel.z));
            // +z of the dial faces back at the orrery
            Vector3 toOrrery = at - gateLevel; toOrrery.y = 0f;
            dialRoot.localRotation = Quaternion.LookRotation(toOrrery.normalized, Vector3.up);
            var frame = new MeshBuilder(3160);
            frame.Torus(Vector3.zero, Quaternion.Euler(90f, 0f, 0f), DialRadius + 0.1f, 0.09f, 28, 6, Vector2.zero);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                frame.Tube(new[] { d * (DialRadius + 0.16f), d * (DialRadius + (i % 2 == 0 ? 0.48f : 0.32f)) }, new[] { 0.07f, 0.0f }, 4, (r, s) => Vector2.zero, true, false);
            }
            float stalk = H - DialRadius - 0.12f - gateTop;
            if (stalk > 0.05f)
                frame.Tube(new[] { new Vector3(0f, -DialRadius - 0.12f - stalk, -0.05f), new Vector3(0f, -DialRadius - 0.12f, -0.05f) }, new[] { 0.12f, 0.08f }, 6, (r, s) => Vector2.zero);
            Part(dialRoot, "DialFrame", Save(frame, "Dial_Frame"), stoneDark);
            var face = new MeshBuilder(3161);
            face.Tube(new[] { new Vector3(0f, 0f, -0.04f), new Vector3(0f, 0f, 0.02f) }, new[] { DialRadius, DialRadius }, 24, (r, s) => Vector2.zero);
            Part(dialRoot, "SunFace", Save(face, "Dial_SunFace"), gold);
            var disc = new MeshBuilder(3162);
            disc.Tube(new[] { new Vector3(0f, 0f, -0.005f), new Vector3(0f, 0f, 0.005f) }, new[] { 0.5f, 0.5f }, 24, (r, s) => Vector2.zero);
            var sd = Part(dialRoot, "ShadowDisc", Save(disc, "Dial_ShadowDisc"), shadow);
            sd.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var r in dialRoot.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            orrery.dial = dialRoot;
            orrery.shadowDisc = sd.transform;
            orrery.dialLight = BiomeKit.Glow(dialRoot.gameObject, new Vector3(0f, 0f, 0.8f), new Color(1f, 0.85f, 0.55f), 4.5f, 2.2f);

            // the orrery's +z must point at the dial for the "moon in line" angle (azimuth 0)
            root.transform.localRotation = Quaternion.LookRotation(toOrrery.normalized * -1f, Vector3.up);
            BiomeKit.Log($"Eclipse orrery at ({at.x:0.0}, {at.z:0.0}); sun/dial height {H:0.00}; gate top {gateTop:0.00}; sun->dial {toOrrery.magnitude:0.00} m, shadow x{toOrrery.magnitude / RingRadius:0.00}");
            return orrery;
        }

        // ---------------------------------------------------------------- helpers
        static readonly System.Func<int, int, Vector2> Uv = (r, s) => Vector2.zero;

        static Transform Child(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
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
            stone = Mat("Eclipse_Moonstone", "C4BFE0");
            stoneDark = Mat("Eclipse_MoonstoneDark", "8D86B6");
            silver = Mat("Eclipse_Silver", "DDE6F2", "B8D4FF", 0.15f);
            brass = Mat("Eclipse_Brass", "E2B04F", "E2B04F", 0.1f);
            gold = Mat("Eclipse_SunGold", "FFD27A", "FFC85A", 1.4f);
            moonMat = Mat("Eclipse_Moon", "D8E6FF", "9FC2FF", 0.35f);
            crystal = Mat("Eclipse_WheelCrystal", "9FD8FF", "6FB8FF", 0.45f);
            shadow = Mat("Eclipse_Shadow", "141A36");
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
