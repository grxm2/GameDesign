using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// The one floor button of the game: a thick lava-stone cap sitting in a stone socket, with a molten
    /// seam between the two and a glowing inlay on top (meshes made here, not by the modeler, so every
    /// button follows the same rules).
    ///
    /// Rules (all heights from the real ground under the button, found by raycast):
    ///   socket rim top   = ground + <see cref="RimTop"/> (the socket is buried 0.25 m, so slopes never show a gap)
    ///   cap top, idle    = rim top + <see cref="Travel"/>
    ///   cap top, pressed = rim top (flush): never below the rim, never below the ground
    ///   three sizes: S switch (anyone), M plate (1-2 weight), L heavy plate (3 weight or Giant)
    ///   no floating lamps: the seam and the inlay glow (StoneButton drives them)
    /// </summary>
    public static class FloorButtonKit
    {
        public enum Size { Small = 0, Medium = 1, Large = 2 }

        public const float RimTop = 0.04f, Travel = 0.08f, CapTop = RimTop + Travel;
        const float Bury = 0.25f, Gap = 0.055f;
        const string Gen = AssetIO.Root + "/Generated/FloorButton";

        static readonly float[] CapR = StoneButton.CapRadius;   // shared with the feet test at runtime
        static readonly float[] RimW = { 0.17f, 0.22f, 0.26f };
        static readonly int[] Sides = { 9, 11, 13 };
        public static readonly float[] ZoneSize = { 1.3f, 1.9f, 2.3f };

        /// <summary>Seam colour while pressed: a saturated green (the plates' pale green washes out to white in the glow).</summary>
        public static readonly Color ActiveGlow = new Color(0.28f, 0.95f, 0.4f);

        public static float OuterRadius(Size s) => CapR[(int)s] * 1.05f + Gap + RimW[(int)s];

        public class Built
        {
            public GameObject root;
            public Transform cap;           // what sinks (switches: the animated Mover)
            public StoneButton button;
            public float groundY;           // level-space y the root was set to
        }

        // ================================================================== public builders

        /// <summary>
        /// Weight plate: anyone / Heavy / Giant counts as <paramref name="required"/> says. Returns the plate
        /// (it sits on a "Zone" child of the button root, like the old plates, so callers can use transform.parent).
        /// </summary>
        public static WeightPlate Plate(StageContext ctx, Transform parent, string name, Vector3 localPos, Size size, Color glow,
            float required, bool giantOnly, string tooLightHint, int pips = -1, Vector3? zoneSize = null, Vector3? zoneCenter = null, float yaw = 0f,
            ButtonFaceKit.Who? face = null)
        {
            if (pips < 0) pips = giantOnly ? 0 : Mathf.Clamp(Mathf.RoundToInt(required), 0, 3);
            var b = Button(ctx, parent, name, localPos, yaw, size, glow, pips, giantOnly, false, face ?? WhoFor(required, giantOnly));
            float zs = ZoneSize[(int)size];
            var zone = new GameObject("Zone");
            zone.transform.SetParent(b.root.transform, false);
            var zsz = zoneSize ?? new Vector3(zs, 1.4f, zs);
            BiomeKit.Box(zone, zoneCenter ?? new Vector3(0, zsz.y * 0.5f, 0), zsz, true);
            zone.AddComponent<WeightZone>();
            var wp = zone.AddComponent<WeightPlate>();
            wp.requiredWeight = required;
            wp.giantOnly = giantOnly;
            wp.plateAnimation = null;
            wp.pressTop = b.cap;
            wp.pressDepth = Travel;
            wp.pressStiffness = 95f;          // soft and heavy: about 0.4 s to seat, no bounce
            wp.pressDamping = 1.05f;
            wp.releaseScale = 0.45f;          // and drags itself back up even slower
            wp.playSounds = false;            // StoneButton plays the sized stone sounds
            wp.glow = null;
            wp.idleColor = glow;
            wp.tooLightHint = tooLightHint;
            b.button.plate = wp;
            b.button.activeColor = ActiveGlow;
            return wp;
        }

        /// <summary>
        /// Course-script switch (instructor's HitAndPlayAnimation presses the cap, HitAndShowHide reveals / hides
        /// for good). It stays lit once used, because what it did stays done.
        /// </summary>
        public static GameObject Switch(StageContext ctx, Transform parent, string name, Vector3 localPos, float yaw, GameObject[] show, GameObject[] hide,
            ButtonFaceKit.Who face = ButtonFaceKit.Who.None)
        {
            var b = Button(ctx, parent, name, localPos, yaw, Size.Small, new Color(1f, 0.66f, 0.3f), 0, false, true, face);
            b.button.activeColor = ActiveGlow;
            var down = AssetIO.SaveLegacyMoveClip(Gen + "/StoneButton_Down.anim", 0.42f, Vector3.zero, new Vector3(0, -Travel, 0));
            var up = AssetIO.SaveLegacyMoveClip(Gen + "/StoneButton_Up.anim", 0.75f, new Vector3(0, -Travel, 0), Vector3.zero);
            var anim = b.cap.gameObject.AddComponent<Animation>();
            AnimationUtility.SetAnimationClips(anim, new[] { down, up });
            anim.clip = down;
            anim.playAutomatically = false;
            float zs = ZoneSize[0];
            BiomeKit.Box(b.root, new Vector3(0, 0.5f, 0), new Vector3(zs, 1f, zs), true);
            Wire.PlayAnimation(b.root, "Player", anim, down.name, up.name);
            if (show != null) foreach (var s in show) if (s) Wire.ShowHide(b.root, "Player", s, true, false);
            if (hide != null) foreach (var s in hide) if (s) Wire.ShowHide(b.root, "Player", s, false, false);
            b.button.latch = true;
            return b.root;
        }

        /// <summary>
        /// Whose face a weight plate wears: Giant-only = Soar (only Huge Soar counts), 2.5+ weight points = Sink
        /// (only Heavy Sink weighs 3), 1.5-2.5 = both (Huge Soar or Heavy Sink), lighter plates: no face.
        /// </summary>
        public static ButtonFaceKit.Who WhoFor(float required, bool giantOnly) =>
            giantOnly ? ButtonFaceKit.Who.Soar : required >= 2.5f ? ButtonFaceKit.Who.Sink : required >= 1.5f ? ButtonFaceKit.Who.Both : ButtonFaceKit.Who.None;

        /// <summary>Floating gems, one per weight point, that fill as weight arrives (PlateBeacon without its ring and ripple).</summary>
        public static PlateBeacon WeightGems(GameObject root, WeightPlate wp, Color color, int count, Vector3 anchor)
        {
            var gemMesh = AssetIO.SaveMesh(DoorPlateKit.Gem(0.16f, 0.26f), AssetIO.Root + "/Generated/DoorPlate/Beacon_Gem.asset", false);
            var gemMat = AssetIO.SaveMaterial(AssetIO.Root + "/Materials/Beacon_Gem.mat", new Color(0.9f, 0.92f, 0.95f), null, 0.85f, new Color(0.12f, 0.12f, 0.13f), false);
            var gemRoot = new GameObject("WeightGems").transform;
            gemRoot.SetParent(root.transform, false);
            gemRoot.localPosition = anchor;
            var gems = new Renderer[count];
            for (int i = 0; i < count; i++)
            {
                var g = new GameObject("Gem_" + (i + 1));
                g.transform.SetParent(gemRoot, false);
                g.transform.localPosition = new Vector3((i - (count - 1) * 0.5f) * 0.46f, 0f, 0f);
                g.AddComponent<MeshFilter>().sharedMesh = gemMesh;
                var r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = gemMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                gems[i] = r;
            }
            var pb = root.AddComponent<PlateBeacon>();
            pb.plate = wp; pb.gemRoot = gemRoot; pb.gems = gems; pb.color = color; pb.activeColor = wp.activeColor;
            return pb;
        }

        // ================================================================== the button itself

        public static Built Button(StageContext ctx, Transform parent, string name, Vector3 localPos, float yaw, Size size, Color glow,
            int pips, bool giantMark, bool isSwitch, ButtonFaceKit.Who face = ButtonFaceKit.Who.None)
        {
            bool faced = face != ButtonFaceKit.Who.None;
            int si = (int)size;
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            float ground = GroundUnder(parent, localPos, OuterRadius(size), out float spread, out bool found);
            root.transform.localPosition = new Vector3(localPos.x, ground, localPos.z);
            root.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            BiomeKit.Log($"floor button {name}: size {size}, ground {(found ? ground.ToString("0.00") : "NOT FOUND, kept " + localPos.y.ToString("0.00"))}"
                + $" (asked {localPos.y:0.00}, slope spread {spread:0.00}){(spread > Bury - 0.05f ? "  <-- WARNING: ground too uneven for the socket" : "")}");

            var (stone, rimStone) = StoneMaterials(ctx.stage);
            var glowMat = GlowMaterial(glow);

            // socket: stone ring (slot 0) + molten inner wall and bed (slot 1)
            var socket = Part(root.transform, "Socket", AssetIO.SaveMesh(SocketMesh(si), $"{Gen}/Socket_{"SML"[si]}.asset", false), rimStone, glowMat);
            // cap: under a mover at the root origin, so a press is a plain local offset
            var mover = new GameObject(isSwitch ? "Mover" : "CapPivot").transform;
            mover.SetParent(root.transform, false);
            string inlay = faced ? "Face" : giantMark ? "Giant" : pips > 0 ? "Pips" + pips : "Dot";
            var cap = Part(mover, "Cap", AssetIO.SaveMesh(CapMesh(si, pips, giantMark, faced), $"{Gen}/Cap_{"SML"[si]}_{inlay}.asset", false), stone, glowMat);
            MeshRenderer faceR = null;
            if (faced)
            {
                // the kid who presses it, carved in the cap; turned so the face reads upright on screen
                var mesh = AssetIO.SaveMesh(ButtonFaceKit.Build(face, CapR[si], CapTop), $"{Gen}/Face_{"SML"[si]}_{face}.asset", false);
                faceR = Part(mover, "Face_" + face, mesh, stone, glowMat);
                faceR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                faceR.gameObject.AddComponent<CarvedFace>().AlignTo(Camera.main);
            }

            var sb = root.AddComponent<StoneButton>();
            sb.cap = mover;
            sb.pressDepth = Travel;
            sb.size = si;
            sb.idleColor = glow;
            sb.glowRenderers = faceR ? new Renderer[] { socket, cap, faceR } : new Renderer[] { socket, cap };
            sb.glowSlots = faceR ? new[] { 1, 1, 1 } : new[] { 1, 1 };
            return new Built { root = root, cap = mover, button = sb, groundY = ground };
        }

        static MeshRenderer Part(Transform parent, string name, Mesh mesh, Material a, Material b)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = new[] { a, b };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return r;
        }

        /// <summary>
        /// Highest solid ground under the button's footprint (centre + ring at the socket's edge), within 0.9 m
        /// of the height asked for. Using the highest point means the socket is never buried on a slope; its
        /// 0.25 m skirt covers the low side.
        /// </summary>
        static float GroundUnder(Transform space, Vector3 local, float radius, out float spread, out bool found)
        {
            Physics.SyncTransforms();
            float best = float.MinValue, low = float.MaxValue;
            found = false;
            for (int i = 0; i <= 8; i++)
            {
                Vector3 p = local;
                if (i > 0) { float a = i * Mathf.PI / 4f; p += new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius * 0.92f; }
                var from = space.TransformPoint(new Vector3(p.x, local.y + 3f, p.z));
                float hitY = float.MinValue, hitDist = float.MaxValue;
                foreach (var h in Physics.RaycastAll(from, Vector3.down, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (h.collider.attachedRigidbody) continue;
                    float y = space.InverseTransformPoint(h.point).y;
                    float d = Mathf.Abs(y - local.y);
                    if (d < 0.9f && d < hitDist) { hitDist = d; hitY = y; }
                }
                if (hitY == float.MinValue) continue;
                found = true;
                best = Mathf.Max(best, hitY);
                low = Mathf.Min(low, hitY);
            }
            if (!found) { spread = 0f; return local.y; }
            spread = best - low;
            return best;
        }

        // ================================================================== materials

        static (Material cap, Material rim) StoneMaterials(int stage)
        {
            // cap a little lighter and warmer than the socket, per stage so it belongs to the ground around it
            Color cap = stage == 2 ? new Color(0.78f, 0.63f, 0.47f)       // sandstone (ruins)
                      : stage == 3 ? new Color(0.56f, 0.58f, 0.68f)       // moonstone (sanctuary)
                      : new Color(0.60f, 0.61f, 0.56f);                   // mossy grey (forest, training)
            Color rim = new Color(cap.r * 0.58f, cap.g * 0.56f, cap.b * 0.56f);
            string tag = stage == 2 ? "Ruins" : stage == 3 ? "Sanctuary" : "Forest";
            var mc = AssetIO.SaveMaterial($"{AssetIO.Root}/Materials/FloorButton_Cap_{tag}.mat", cap, null, 0.12f, Color.black, false);
            var mr = AssetIO.SaveMaterial($"{AssetIO.Root}/Materials/FloorButton_Socket_{tag}.mat", rim, null, 0.06f, Color.black, false);
            return (mc, mr);
        }

        static Material GlowMaterial(Color c)
        {
            // dark molten base; StoneButton sets the emission every frame (this value is only the editor look)
            var baseCol = new Color(c.r * 0.1f, c.g * 0.1f, c.b * 0.1f);     // near black: the emission alone sets the colour
            return AssetIO.SaveMaterial($"{AssetIO.Root}/Materials/FloorButton_Glow_{ColorUtility.ToHtmlStringRGB(c)}.mat", baseCol, null, 0.5f, c * 0.9f, false);
        }

        // ================================================================== meshes

        class MB
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<int>[] sub;
            public MB(int subs) { sub = new List<int>[subs]; for (int i = 0; i < subs; i++) sub[i] = new List<int>(); }

            /// <summary>Triangle facing <paramref name="outward"/> (winding fixed here). Unshared vertices: flat shading.</summary>
            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, int s)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) { var t = b; b = c; c = t; }
                int k = v.Count; v.Add(a); v.Add(b); v.Add(c);
                sub[s].Add(k); sub[s].Add(k + 1); sub[s].Add(k + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, int s) { Tri(a, b, c, outward, s); Tri(a, c, d, outward, s); }

            public Mesh ToMesh()
            {
                var m = new Mesh();
                m.SetVertices(v);
                m.SetUVs(0, new List<Vector2>(new Vector2[v.Count]));
                m.subMeshCount = sub.Length;
                for (int i = 0; i < sub.Length; i++) m.SetTriangles(sub[i], i);
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }

        static Vector3 Ring(float a, float r, float y) => new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);

        /// <summary>Thick, slightly irregular stone puck (odd side count, hand-cut look) with a glowing inlay.</summary>
        static Mesh CapMesh(int si, int pips, bool giant, bool faced)
        {
            var rng = new System.Random(4100 + si);
            float R = CapR[si];
            int n = Sides[si];
            const float bevel = 0.045f, shoulder = 0.04f, bottom = -0.18f;
            var ang = new float[n]; var rad = new float[n]; var lift = new float[n];
            for (int i = 0; i < n; i++)
            {
                ang[i] = (i + (float)(rng.NextDouble() - 0.5) * 0.35f) * Mathf.PI * 2f / n;
                rad[i] = R * (1f + (float)(rng.NextDouble() - 0.5) * 0.08f);
                lift[i] = (float)(rng.NextDouble() - 0.5) * 0.008f;
            }
            var mb = new MB(2);
            var top = new Vector3(0, CapTop + 0.004f, 0);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector3 ti = Ring(ang[i], rad[i] - bevel, CapTop + lift[i]), tj = Ring(ang[j], rad[j] - bevel, CapTop + lift[j]);
                Vector3 si_ = Ring(ang[i], rad[i], CapTop - shoulder), sj = Ring(ang[j], rad[j], CapTop - shoulder);
                Vector3 bi = Ring(ang[i], rad[i] * 0.97f, bottom), bj = Ring(ang[j], rad[j] * 0.97f, bottom);
                Vector3 outDir = Ring((ang[i] + ang[j]) * 0.5f + (j == 0 ? Mathf.PI : 0f), 1f, 0f);
                mb.Tri(top, ti, tj, Vector3.up, 0);
                mb.Quad(ti, tj, sj, si_, outDir + Vector3.up, 0);
                mb.Quad(si_, sj, bj, bi, outDir, 0);
            }

            // inlay: a ring, plus one pip per weight point (or a big star point for Giant, a dot for switches)
            float yTop = CapTop + 0.009f, yIn = CapTop - 0.006f;
            if (faced)
            {
                // the carved face (its own mesh) fills the middle: the ring moves out to frame it
                Annulus(mb, R * 0.82f, R * 0.87f, 24, yTop, yIn, 1);
                return mb.ToMesh();
            }
            Annulus(mb, R * 0.47f, R * 0.56f, 20, yTop, yIn, 1);
            if (giant) Diamond(mb, Vector3.zero, R * 0.2f, yTop, yIn, 1);
            else if (pips <= 0) Disc(mb, Vector3.zero, R * 0.13f, 8, yTop, yIn, 1);
            else if (pips == 1) Diamond(mb, Vector3.zero, R * 0.11f, yTop, yIn, 1);
            else
                for (int p = 0; p < pips; p++)
                {
                    float a = Mathf.PI * 0.5f + p * Mathf.PI * 2f / pips;
                    Diamond(mb, Ring(a, R * 0.22f, 0f), R * 0.09f, yTop, yIn, 1);
                }
            return mb.ToMesh();
        }

        /// <summary>Stone socket ring buried in the ground; its inner wall and the bed under the cap are molten (slot 1).</summary>
        static Mesh SocketMesh(int si)
        {
            var rng = new System.Random(4200 + si);
            float rIn = CapR[si] * 1.05f + Gap, rOut = rIn + RimW[si];
            int n = Sides[si] * 2;
            const float bevel = 0.05f, seamFloor = -0.07f;
            var ang = new float[n]; var lift = new float[n]; var outR = new float[n];
            for (int i = 0; i < n; i++)
            {
                ang[i] = (i + (float)(rng.NextDouble() - 0.5) * 0.3f) * Mathf.PI * 2f / n;
                lift[i] = (float)(rng.NextDouble() - 0.5) * 0.012f;
                outR[i] = rOut * (1f + (float)(rng.NextDouble() - 0.5) * 0.06f);
            }
            var mb = new MB(2);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector3 outDir = Ring((ang[i] + ang[j]) * 0.5f + (j == 0 ? Mathf.PI : 0f), 1f, 0f);
                Vector3 ii = Ring(ang[i], rIn, RimTop), ij = Ring(ang[j], rIn, RimTop);
                Vector3 oi = Ring(ang[i], outR[i] - bevel, RimTop + lift[i]), oj = Ring(ang[j], outR[j] - bevel, RimTop + lift[j]);
                Vector3 ei = Ring(ang[i], outR[i], 0f), ej = Ring(ang[j], outR[j], 0f);
                Vector3 bi = Ring(ang[i], outR[i] * 1.03f, -Bury), bj = Ring(ang[j], outR[j] * 1.03f, -Bury);
                Vector3 wi = Ring(ang[i], rIn, seamFloor), wj = Ring(ang[j], rIn, seamFloor);
                Vector3 ci = Ring(ang[i], CapR[si] * 0.8f, seamFloor), cj = Ring(ang[j], CapR[si] * 0.8f, seamFloor);
                mb.Quad(ii, ij, oj, oi, Vector3.up, 0);               // rim top
                mb.Quad(oi, oj, ej, ei, outDir + Vector3.up, 0);      // outer bevel
                mb.Quad(ei, ej, bj, bi, outDir, 0);                   // buried skirt
                mb.Quad(ii, ij, wj, wi, -outDir, 1);                  // molten inner wall
                mb.Quad(wi, wj, cj, ci, Vector3.up, 1);               // molten bed under the cap's edge
            }
            return mb.ToMesh();
        }

        static void Annulus(MB mb, float r0, float r1, int seg, float yTop, float yIn, int s)
        {
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg, b = (i + 1) * Mathf.PI * 2f / seg;
                Vector3 mid = Ring((a + b) * 0.5f, 1f, 0f);
                mb.Quad(Ring(a, r0, yTop), Ring(b, r0, yTop), Ring(b, r1, yTop), Ring(a, r1, yTop), Vector3.up, s);
                mb.Quad(Ring(a, r1, yTop), Ring(b, r1, yTop), Ring(b, r1, yIn), Ring(a, r1, yIn), mid, s);
                mb.Quad(Ring(a, r0, yTop), Ring(b, r0, yTop), Ring(b, r0, yIn), Ring(a, r0, yIn), -mid, s);
            }
        }

        static void Disc(MB mb, Vector3 c, float r, int seg, float yTop, float yIn, int s)
        {
            Vector3 top = new Vector3(c.x, yTop, c.z);
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg, b = (i + 1) * Mathf.PI * 2f / seg;
                Vector3 pa = c + Ring(a, r, 0f), pb = c + Ring(b, r, 0f);
                Vector3 ta = new Vector3(pa.x, yTop, pa.z), tb = new Vector3(pb.x, yTop, pb.z);
                mb.Tri(top, ta, tb, Vector3.up, s);
                mb.Quad(ta, tb, new Vector3(pb.x, yIn, pb.z), new Vector3(pa.x, yIn, pa.z), Ring((a + b) * 0.5f, 1f, 0f), s);
            }
        }

        static void Diamond(MB mb, Vector3 c, float r, float yTop, float yIn, int s)
        {
            // four-point star-ish gem shape, long along z
            var pts = new[] { c + new Vector3(0, 0, r * 1.35f), c + new Vector3(r, 0, 0), c + new Vector3(0, 0, -r * 1.35f), c + new Vector3(-r, 0, 0) };
            Vector3 top = new Vector3(c.x, yTop + 0.003f, c.z);
            for (int i = 0; i < 4; i++)
            {
                Vector3 pa = pts[i], pb = pts[(i + 1) % 4];
                Vector3 ta = new Vector3(pa.x, yTop, pa.z), tb = new Vector3(pb.x, yTop, pb.z);
                Vector3 outDir = ((pa + pb) * 0.5f - c); outDir.y = 0f;
                mb.Tri(top, ta, tb, Vector3.up, s);
                mb.Quad(ta, tb, new Vector3(pb.x, yIn, pb.z), new Vector3(pa.x, yIn, pa.z), outDir, s);
            }
        }
    }
}
