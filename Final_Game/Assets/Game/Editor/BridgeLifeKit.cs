using System.Collections.Generic;
using UnityEditor;
using System.Linq;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Dresses a rope bridge with life: lanterns hanging from little arms on the corner posts and a
    /// string of colourful bunting sagging along each side, all driven by BridgeLife. Call it before
    /// VineGrowKit.Build so the ghost bridge shows the lanterns and flags too, then hand the plank
    /// pieces over with <see cref="SetPlanks"/>.
    /// </summary>
    public static class BridgeLifeKit
    {
        const string Gen = AssetIO.Root + "/Generated/BridgeLife";
        const string Mats = AssetIO.Root + "/Materials/";

        static Color H(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        public static BridgeLife Build(StageContext ctx, GameObject bridge, int flagsPerSide = 10)
        {
            var root = bridge.transform;
            var posts = BiomeKit.Part(bridge, "Posts");
            Bounds pb = posts ? BiomeKit.LocalBounds(posts.gameObject, root) : BiomeKit.LocalBounds(bridge, root);
            var life = bridge.AddComponent<BridgeLife>();
            var holder = new GameObject("Bridge life").transform;
            holder.SetParent(root, false);

            var wood = AssetIO.SaveMaterial(Mats + "BridgeLife_Wood.mat", H("#7A5236"), null, 0.2f, Color.black, false);
            var brass = AssetIO.SaveMaterial(Mats + "BridgeLife_Brass.mat", H("#D9A441"), null, 0.55f, H("#D9A441") * 0.08f, false);
            var glow = AssetIO.SaveMaterial(Mats + "BridgeLife_LanternGlow.mat", H("#FFD58A"), null, 0.3f, H("#FFB347") * 1.1f, false);
            var rope = AssetIO.SaveMaterial(Mats + "BridgeLife_String.mat", H("#B98B5E"), null, 0.1f, Color.black, false);
            var flagMats = new[] { "#EF9B7F", "#7FC6C1", "#F4B860", "#8DC26F", "#FFF4DF", "#B99BD8" }
                .Select((hex, i) => AssetIO.SaveMaterial(Mats + "BridgeLife_Flag" + i + ".mat", H(hex), null, 0.15f, H(hex) * 0.06f, false)).ToArray();
            var cube = AssetIO.SaveMesh(Box(), Gen + "/Box.asset", false);
            var flagMesh = AssetIO.SaveMesh(Pennant(0.24f, 0.32f), Gen + "/Pennant.asset", false);

            // ---- lanterns on the four corner posts, hanging from little arms that point outwards
            float top = pb.max.y;
            float px = Mathf.Max(Mathf.Abs(pb.min.x), Mathf.Abs(pb.max.x)) - 0.08f;
            float z0 = pb.min.z + 0.12f, z1 = pb.max.z - 0.12f;
            var lanterns = new List<Transform>();
            var lights = new List<Light>();
            foreach (var z in new[] { z0, z1 })
                foreach (var sx in new[] { -1f, 1f })
                {
                    var post = new Vector3(sx * px, top, z);
                    Part(holder, "LanternArm", cube, wood, post + new Vector3(sx * 0.16f, -0.06f, 0), new Vector3(0.36f, 0.05f, 0.06f));
                    Part(holder, "LanternFinial", cube, brass, post + new Vector3(0, 0.02f, 0), new Vector3(0.13f, 0.06f, 0.13f));
                    var hook = new GameObject("Lantern").transform;
                    hook.SetParent(holder, false);
                    hook.localPosition = post + new Vector3(sx * 0.3f, -0.08f, 0);
                    Part(hook, "Cord", cube, rope, new Vector3(0, -0.07f, 0), new Vector3(0.02f, 0.14f, 0.02f));
                    Part(hook, "Cap", cube, brass, new Vector3(0, -0.16f, 0), new Vector3(0.2f, 0.05f, 0.2f));
                    Part(hook, "CapTop", cube, brass, new Vector3(0, -0.12f, 0), new Vector3(0.1f, 0.04f, 0.1f));
                    Part(hook, "Glass", cube, glow, new Vector3(0, -0.3f, 0), new Vector3(0.15f, 0.22f, 0.15f));
                    foreach (var c in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
                        Part(hook, "Bar", cube, wood, new Vector3(c.x * 0.08f, -0.3f, c.y * 0.08f), new Vector3(0.025f, 0.24f, 0.025f));
                    Part(hook, "Base", cube, wood, new Vector3(0, -0.43f, 0), new Vector3(0.19f, 0.04f, 0.19f));
                    var lightGo = new GameObject("Glow");
                    lightGo.transform.SetParent(hook, false);
                    lightGo.transform.localPosition = new Vector3(0, -0.3f, 0);
                    var l = lightGo.AddComponent<Light>();
                    l.type = LightType.Point; l.color = H("#FFC46B"); l.range = 2.6f; l.intensity = 1.3f; l.shadows = LightShadows.None;
                    lanterns.Add(hook);
                    lights.Add(l);
                }

            // ---- bunting: a sagging string along each side with fluttering pennants
            var flags = new List<Transform>();
            int fi = 0;
            foreach (var sx in new[] { -1f, 1f })
            {
                Vector3 a = new Vector3(sx * px, top - 0.08f, z0), b = new Vector3(sx * px, top - 0.08f, z1);
                float sag = Mathf.Min(0.55f, (z1 - z0) * 0.08f);
                Vector3 At(float t) => Vector3.Lerp(a, b, t) + Vector3.down * (4f * sag * t * (1f - t));
                const int segs = 16;
                for (int s = 0; s < segs; s++)
                {
                    Vector3 p0 = At(s / (float)segs), p1 = At((s + 1) / (float)segs);
                    var seg = Part(holder, "BuntingString", cube, rope, (p0 + p1) * 0.5f, new Vector3(0.018f, 0.018f, Vector3.Distance(p0, p1) + 0.01f));
                    seg.localRotation = Quaternion.LookRotation(p1 - p0, Vector3.up);
                }
                for (int i = 0; i < flagsPerSide; i++)
                {
                    float t = (i + 0.5f) / flagsPerSide;
                    var f = new GameObject("Pennant_" + fi.ToString("00")).transform;
                    f.SetParent(holder, false);
                    f.localPosition = At(t);
                    f.localRotation = Quaternion.LookRotation(At(Mathf.Min(1f, t + 0.01f)) - At(Mathf.Max(0f, t - 0.01f)), Vector3.up);
                    var mf = f.gameObject.AddComponent<MeshFilter>(); mf.sharedMesh = flagMesh;
                    var mr = f.gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = flagMats[fi % flagMats.Length];
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    flags.Add(f);
                    fi++;
                }
            }

            life.lanterns = lanterns.ToArray();
            life.lanternLights = lights.ToArray();
            life.flags = flags.ToArray();
            life.planks = new Transform[0];
            StageKit.ClearStatic(bridge);
            BiomeKit.Log($"bridge life: {lanterns.Count} lanterns, {flags.Count} pennants (posts top {top:0.00}, x {px:0.00}, z {z0:0.00}..{z1:0.00})");
            return life;
        }

        public static void SetPlanks(BridgeLife life, Transform[] planks, float appearDelay)
        {
            life.planks = planks;
            life.appearDelay = appearDelay;
        }

        static Transform Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        static Mesh Box()
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var m = Object.Instantiate(tmp.GetComponent<MeshFilter>().sharedMesh);
            m.name = "BridgeLifeBox";
            Object.DestroyImmediate(tmp);
            return m;
        }

        /// <summary>Double-sided triangular pennant hanging below its pivot, lying along local z.</summary>
        static Mesh Pennant(float width, float height)
        {
            var v = new[]
            {
                new Vector3(0, 0, -width * 0.5f), new Vector3(0, 0, width * 0.5f), new Vector3(0, -height, 0),
                new Vector3(0, 0, -width * 0.5f), new Vector3(0, 0, width * 0.5f), new Vector3(0, -height, 0),
            };
            var m = new Mesh { name = "Pennant" };
            m.vertices = v;
            m.triangles = new[] { 0, 1, 2, 3, 5, 4 };
            m.normals = new[] { Vector3.right, Vector3.right, Vector3.right, Vector3.left, Vector3.left, Vector3.left };
            m.RecalculateBounds();
            return m;
        }
    }
}
