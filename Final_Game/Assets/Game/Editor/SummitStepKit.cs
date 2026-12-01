using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Rebuilds the summit step as a solid, chunky ledge: two stacked faceted boulders with a moss
    /// cap (moss grows on every upward face) and moss dripping over the front, a carved tablet with a
    /// glowing "grow up" rune for Giant Ember, and loose rocks at the foot. The 3.0 x 2.4 x 1.6
    /// collider on the step root is left untouched, so the puzzle plays exactly the same.
    /// Local space: centred on x/z, ground at y = 0, the front (camera side) is -z.
    /// </summary>
    public static class SummitStepKit
    {
        const string Gen = AssetIO.Root + "/Generated/SummitStep";
        static readonly Color Amber = new Color(1f, 0.74f, 0.36f);

        public static void Build(StageContext ctx, GameObject step)
        {
            // hide the old model meshes (keep anything that carries a collider)
            foreach (var r in step.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.GetComponent<Collider>()) { r.enabled = false; continue; }
                Object.DestroyImmediate(r.gameObject);
            }

            var stoneDark = Mat("SummitStep_StoneDark", H("6F7D76"));
            var stone = Mat("SummitStep_Stone", H("8C9B93"));
            var stoneLight = Mat("SummitStep_StoneLight", H("A2AFA6"));
            var tabletMat = Mat("SummitStep_Tablet", H("76827B"));
            var moss = Mat("SummitStep_Moss", H("8EB952"));
            var mossDeep = Mat("SummitStep_MossDeep", H("74A447"));
            var runeMat = AssetIO.SaveMaterial(AssetIO.Root + "/Materials/SummitStep_Rune.mat", Amber, null, 0.3f, Amber * 0.6f, false);

            var root = new GameObject("Ledge (built)").transform;
            root.SetParent(step.transform, false);

            // the two stacked boulders fill the collider; moss on every face that looks up
            Rock(root, "Boulder_Base", new Vector3(0f, 0.63f, 0.02f), new Vector3(3.12f, 1.3f, 1.66f), 11, stoneDark, mossDeep, 0.75f);
            Rock(root, "Boulder_Top", new Vector3(0.04f, 1.74f, 0.04f), new Vector3(3.0f, 1.32f, 1.6f), 23, stone, moss, 0.45f);
            // a lighter middle band so the layers read as strata
            Rock(root, "Strata_Band", new Vector3(-0.1f, 1.16f, -0.06f), new Vector3(2.7f, 0.34f, 1.58f), 37, stoneLight, moss, 0.6f);

            // chunks at the sides and the foot (low enough not to work as steps)
            Rock(root, "Chunk_L", new Vector3(-1.62f, 0.34f, -0.25f), new Vector3(0.8f, 0.68f, 0.9f), 41, stone, moss, 0.55f);
            Rock(root, "Chunk_R", new Vector3(1.66f, 0.26f, -0.15f), new Vector3(0.62f, 0.52f, 0.7f), 43, stoneDark, mossDeep, 0.55f);
            Rock(root, "Pebble_1", new Vector3(-0.9f, 0.1f, -1.12f), new Vector3(0.36f, 0.22f, 0.3f), 51, stone, moss, 0.7f);
            Rock(root, "Pebble_2", new Vector3(0.95f, 0.09f, -1.05f), new Vector3(0.28f, 0.18f, 0.26f), 53, stoneLight, moss, 0.7f);
            Rock(root, "Pebble_3", new Vector3(-2.05f, 0.08f, -0.75f), new Vector3(0.3f, 0.17f, 0.28f), 57, stoneDark, moss, 0.7f);

            // moss dripping over the front lip
            float[] dx = { -1.25f, -0.72f, 0.55f, 0.98f, 1.32f };
            float[] dh = { 0.55f, 0.32f, 0.38f, 0.62f, 0.3f };
            for (int i = 0; i < dx.Length; i++)
            {
                float h = dh[i], w = 0.22f + 0.06f * (i % 3);
                Drip(root, "Moss_Drip_" + i, new Vector3(dx[i], 2.4f, -0.8f), w, h, 61 + i * 7, i % 2 == 0 ? moss : mossDeep);
            }

            // carved tablet with the Giant rune: three chevrons stacked upwards
            Rock(root, "Rune_Tablet", new Vector3(-0.05f, 1.74f, -0.83f), new Vector3(1.0f, 0.95f, 0.14f), 71, tabletMat, tabletMat, 2f);
            var rune = new GameObject("Giant_Rune");
            rune.transform.SetParent(root, false);
            rune.transform.localPosition = new Vector3(-0.05f, 1.74f, -0.93f);
            rune.AddComponent<MeshFilter>().sharedMesh = AssetIO.SaveMesh(RuneMesh(), Gen + "/GiantRune.asset", false);
            var runeR = rune.AddComponent<MeshRenderer>();
            runeR.sharedMaterial = runeMat;
            runeR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var lightGo = new GameObject("Rune_Light");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(-0.05f, 1.74f, -1.5f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point; l.color = Amber; l.range = 3f; l.intensity = 0f; l.shadows = LightShadows.None;

            var glyph = step.AddComponent<StepRune>();
            glyph.rune = runeR;
            glyph.glowLight = l;
            glyph.color = Amber;

            StageKit.MakeStatic(root.gameObject);
            GameObjectUtility.SetStaticEditorFlags(rune, 0);
            GameObjectUtility.SetStaticEditorFlags(lightGo, 0);
        }

        static Material Mat(string name, Color c) =>
            AssetIO.SaveMaterial(AssetIO.Root + "/Materials/" + name + ".mat", c, null, 0.06f, Color.black, false);

        static Color H(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        /// <summary>A faceted low-poly rock filling a box: convex hull of jittered chamfer points.
        /// Faces whose normal points up more than 'mossUp' get the top material.</summary>
        static GameObject Rock(Transform parent, string name, Vector3 center, Vector3 size, int seed, Material side, Material top, float mossUp)
        {
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            Vector3 e = size * 0.5f;
            float c = Mathf.Min(e.x, Mathf.Min(e.y, e.z)) * 0.62f;
            var pts = new List<Vector3>();
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        var corner = new Vector3(sx * e.x, sy * e.y, sz * e.z);
                        pts.Add(corner - new Vector3(sx * c * R(0.6f, 1.4f), 0, 0));
                        pts.Add(corner - new Vector3(0, sy * c * R(0.6f, 1.4f), 0));
                        pts.Add(corner - new Vector3(0, 0, sz * c * R(0.6f, 1.4f)));
                    }
            // a few points along the long edges so big boulders get more facets
            int extra = size.x > 1.5f ? 4 : 0;
            for (int i = 0; i < extra; i++)
            {
                float x = Mathf.Lerp(-e.x * 0.6f, e.x * 0.6f, (i + 0.5f) / extra);
                pts.Add(new Vector3(x, e.y * R(0.9f, 1.02f), -e.z * R(0.7f, 1f)));
                pts.Add(new Vector3(x, -e.y * R(0.85f, 1f), -e.z * R(0.8f, 1.02f)));
            }
            // bumps scattered over the faces break up the flat box sides
            int bumps = 6 + (int)(size.x * 3f);
            for (int i = 0; i < bumps; i++)
            {
                int axis = rng.Next(3); float sgn = rng.Next(2) == 0 ? -1f : 1f;
                var q = new Vector3(R(-0.75f, 0.75f) * e.x, R(-0.75f, 0.75f) * e.y, R(-0.75f, 0.75f) * e.z);
                q[axis] = sgn * e[axis] * R(0.96f, 1.06f);
                pts.Add(q);
            }
            float j = Mathf.Min(e.x, Mathf.Min(e.y, e.z)) * 0.16f;
            for (int i = 0; i < pts.Count; i++) pts[i] += new Vector3(R(-j, j), R(-j, j), R(-j, j));

            var mesh = Hull(pts, mossUp);
            mesh.name = name;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.Euler(R(-2f, 2f), R(-4f, 4f), R(-2f, 2f));
            go.AddComponent<MeshFilter>().sharedMesh = AssetIO.SaveMesh(mesh, Gen + "/" + name + ".asset", false);
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { side, top };
            return go;
        }

        /// <summary>A moss drape hanging from the lip: wide at the top, tapering to a soft point.</summary>
        static void Drip(Transform parent, string name, Vector3 top, float w, float h, int seed, Material mat)
        {
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var pts = new List<Vector3>();
            float tip = R(-0.05f, 0.05f);
            for (int i = 0; i < 4; i++)
            {
                float t = i / 3f, y = -h * t, half = Mathf.Lerp(w * 0.5f, w * 0.12f, t), d = Mathf.Lerp(0.09f, 0.04f, t);
                float x = tip * t + R(-0.02f, 0.02f);
                pts.Add(new Vector3(x - half, y, -d)); pts.Add(new Vector3(x + half, y + R(-0.03f, 0.03f), -d));
                pts.Add(new Vector3(x - half * 0.8f, y + R(-0.02f, 0.02f), d)); pts.Add(new Vector3(x + half * 0.8f, y, d));
            }
            pts.Add(new Vector3(tip, -h - 0.08f, 0f));
            var mesh = Hull(pts, 2f);
            mesh.name = name;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = top;
            go.AddComponent<MeshFilter>().sharedMesh = AssetIO.SaveMesh(mesh, Gen + "/" + name + ".asset", false);
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { mat, mat };
        }

        /// <summary>Brute-force convex hull (fine for ~40 points), flat shaded, two submeshes.</summary>
        static Mesh Hull(List<Vector3> p, float mossUp)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var sides = new List<int>();
            var tops = new List<int>();
            int n = p.Count;
            for (int a = 0; a < n; a++)
                for (int b = a + 1; b < n; b++)
                    for (int c = b + 1; c < n; c++)
                    {
                        var nrm = Vector3.Cross(p[b] - p[a], p[c] - p[a]);
                        if (nrm.sqrMagnitude < 1e-10f) continue;
                        nrm.Normalize();
                        int pos = 0, neg = 0;
                        for (int k = 0; k < n && (pos == 0 || neg == 0); k++)
                        {
                            if (k == a || k == b || k == c) continue;
                            float d = Vector3.Dot(p[k] - p[a], nrm);
                            if (d > 1e-5f) pos++; else if (d < -1e-5f) neg++;
                        }
                        if (pos > 0 && neg > 0) continue;
                        // outward normal: everything else is on the negative side
                        Vector3 v0 = p[a], v1 = p[b], v2 = p[c];
                        if (pos > 0) { nrm = -nrm; var t = v1; v1 = v2; v2 = t; }
                        int i0 = verts.Count;
                        verts.Add(v0); verts.Add(v1); verts.Add(v2);
                        norms.Add(nrm); norms.Add(nrm); norms.Add(nrm);
                        var list = nrm.y > mossUp ? tops : sides;
                        // Unity's Cross(v1-v0, v2-v0) is the front-face normal, which we made outward
                        list.Add(i0); list.Add(i0 + 1); list.Add(i0 + 2);
                    }
            var m = new Mesh();
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.subMeshCount = 2;
            m.SetTriangles(sides, 0);
            m.SetTriangles(tops, 1);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Three chevrons pointing up (grow!), raised from the tablet, facing -z.</summary>
        static Mesh RuneMesh()
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var cm = cube.GetComponent<MeshFilter>().sharedMesh;
            var parts = new List<CombineInstance>();
            for (int i = 0; i < 3; i++)
            {
                float y = -0.26f + i * 0.24f, half = 0.2f - i * 0.03f;
                foreach (int s in new[] { -1, 1 })
                {
                    var pos = new Vector3(s * half * 0.5f, y, 0f);
                    var rot = Quaternion.Euler(0, 0, s * -38f);
                    parts.Add(new CombineInstance { mesh = cm, transform = Matrix4x4.TRS(pos, rot, new Vector3(half * 1.28f, 0.075f, 0.05f)) });
                }
            }
            // base line: the ground the giant rises from
            parts.Add(new CombineInstance { mesh = cm, transform = Matrix4x4.TRS(new Vector3(0, -0.38f, 0), Quaternion.identity, new Vector3(0.56f, 0.05f, 0.05f)) });
            var mesh = new Mesh { name = "GiantRune" };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            Object.DestroyImmediate(cube);
            return mesh;
        }
    }
}
