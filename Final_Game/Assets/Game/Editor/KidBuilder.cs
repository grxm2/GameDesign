using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Builds the Sink &amp; Soar kids from the Blender models (game.blend, exported part by part to
    /// Assets/Game/Art/Kids/Kid_*.json): meshes for every rigid bone, flat colour materials, the glowing
    /// inverted-hull outlines, the KidArt / KidAnimator rig, a prefab per kid, and installs both kids into
    /// the player prefab (Soar shows for player one, Sink for the clone).
    /// </summary>
    public static class KidBuilder
    {
        const string Dir = AssetIO.Root + "/Art/Kids";
        const string PlayerPrefab = AssetIO.Root + "/Prefabs/Puzzle/Player.prefab";
        /// <summary>Blender units to metres: the kids stand about 1.75 m, the height of the player capsule.</summary>
        const float S = 1.55f;
        /// <summary>Outline hull push (corner vertices move along the diagonal, so faces end ~0.58 of this out).</summary>
        const float OutlineWidth = 0.05f;

        [Serializable] class KidData { public string kid; public PartData[] parts; public MatData[] materials; public float[] outline; public float[] patch; }
        [Serializable] class PartData { public string name; public string parent; public float[] pivot; public float[] verts; public int[] hull; public SubData[] subs; }
        [Serializable] class SubData { public string mat; public int[] idx; }
        [Serializable] class MatData { public string name; public float[] color; public float[] emission; public float strength; }

        static Vector3 Conv(float x, float y, float z) => new Vector3(-x, z, -y) * S;   // Blender Z-up, -Y front -> Unity Y-up, +Z front
        static Color Gamma(float[] c, int o = 0) => new Color(Mathf.LinearToGammaSpace(c[o]), Mathf.LinearToGammaSpace(c[o + 1]), Mathf.LinearToGammaSpace(c[o + 2]), 1f);

        [MenuItem("Tools/Puzzle Game/Characters/Build Sink and Soar kids (from Blender)", priority = 30)]
        public static void BuildAll()
        {
            var soar = Build("Soar");
            var sink = Build("Sink");
            if (soar && sink) Install(soar, sink);
            AssetDatabase.SaveAssets();
            Debug.Log("[Kids] Sink & Soar kids built and installed in the player prefab.");
        }

        static GameObject Build(string kid)
        {
            string jsonPath = $"{Dir}/Kid_{kid}.json";
            if (!File.Exists(jsonPath)) { Debug.LogError("[Kids] Missing " + jsonPath); return null; }
            var data = JsonUtility.FromJson<KidData>(File.ReadAllText(jsonPath));

            // materials
            var mats = new Dictionary<string, Material>();
            foreach (var m in data.materials)
            {
                Color col = Gamma(m.color);
                Color emi = m.strength > 0f ? Gamma(m.emission) * Mathf.Min(1f, m.strength * 0.45f) : Color.black;
                mats[m.name] = AssetIO.SaveMaterial($"{Dir}/Materials/Kid_{m.name}.mat", col, null, 0.08f, emi, false);
            }
            Material[] patchMats = null;
            if (data.patch != null && data.patch.Length >= 9)
            {
                patchMats = new Material[3];
                for (int i = 0; i < 3; i++)
                {
                    var c = Gamma(data.patch, i * 3);
                    patchMats[i] = AssetIO.SaveMaterial($"{Dir}/Materials/Kid_{kid}_Patch_{i}.mat", c, null, 0.1f, c * 0.6f, false);
                }
            }
            var outlineMat = OutlineMaterial();

            var root = new GameObject("Kid_" + kid);
            var art = root.AddComponent<KidArt>();
            art.kind = kid == "Sink" ? AbilityKind.Weight : AbilityKind.Height;
            var bones = new Dictionary<string, Transform>();
            var pivots = new Dictionary<string, Vector3>();
            var outlines = new List<Renderer>();

            foreach (var p in data.parts)
            {
                var pivot = Conv(p.pivot[0], p.pivot[1], p.pivot[2]);
                pivots[p.name] = pivot;
                var go = new GameObject(p.name);
                var parent = string.IsNullOrEmpty(p.parent) ? root.transform : bones[p.parent];
                Vector3 parentPivot = string.IsNullOrEmpty(p.parent) ? Vector3.zero : pivots[p.parent];
                go.transform.SetParent(parent, false);
                go.transform.localPosition = pivot - parentPivot;
                bones[p.name] = go.transform;

                // the part's mesh: unique vertices per triangle = crisp flat-shaded blocks
                int n = p.verts.Length / 3;
                var pos = new Vector3[n];
                for (int i = 0; i < n; i++) pos[i] = Conv(p.verts[i * 3], p.verts[i * 3 + 1], p.verts[i * 3 + 2]);
                var mesh = new Mesh { name = $"Kid_{kid}_{p.name}" };
                // the hat / hair has a few inward-facing faces in the model (Blender draws both sides): draw both here too
                bool twoSided = p.name == "Topper";
                var allPos = new List<Vector3>(pos);
                if (twoSided) allPos.AddRange(pos);
                mesh.SetVertices(allPos);
                mesh.subMeshCount = p.subs.Length;
                var rendMats = new Material[p.subs.Length];
                for (int sm = 0; sm < p.subs.Length; sm++)
                {
                    var idx = p.subs[sm].idx;
                    var tri = new int[idx.Length];
                    for (int t = 0; t < idx.Length; t += 3) { tri[t] = idx[t]; tri[t + 1] = idx[t + 2]; tri[t + 2] = idx[t + 1]; }   // X flip mirrors: reverse winding
                    if (twoSided)
                    {
                        var both = new int[tri.Length * 2];
                        System.Array.Copy(tri, both, tri.Length);
                        for (int t = 0; t < idx.Length; t += 3) { both[tri.Length + t] = idx[t] + n; both[tri.Length + t + 1] = idx[t + 1] + n; both[tri.Length + t + 2] = idx[t + 2] + n; }
                        tri = both;
                    }
                    mesh.SetTriangles(tri, sm);
                    rendMats[sm] = mats.TryGetValue(p.subs[sm].mat, out var mm) ? mm : null;
                    if (p.subs[sm].mat.StartsWith("Patch") && patchMats != null) { rendMats[sm] = patchMats[1]; art.patchSlot = sm; }
                }
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                mesh = AssetIO.SaveMesh(mesh, $"{Dir}/Meshes/Kid_{kid}_{p.name}.asset", false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = rendMats;
                if (art.patchSlot >= 0 && p.name == "Chest" && patchMats != null) art.patchRenderer = mr;

                // glowing outline: inverted hull of the big blocks, pushed out along smoothed normals
                if (p.hull != null && p.hull.Length >= 3)
                {
                    var hull = OutlineMesh(pos, p.hull, $"Kid_{kid}_{p.name}_Outline");
                    var ol = new GameObject("Outline");
                    ol.transform.SetParent(go.transform, false);
                    ol.AddComponent<MeshFilter>().sharedMesh = hull;
                    var olr = ol.AddComponent<MeshRenderer>();
                    olr.sharedMaterial = outlineMat;
                    olr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    olr.receiveShadows = false;
                    olr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                    outlines.Add(olr);
                }
            }

            Transform B(string nm) => bones.TryGetValue(nm, out var t) ? t : null;
            art.hips = B("Hips"); art.chest = B("Chest"); art.head = B("Head"); art.eyes = B("Eyes"); art.brows = B("Brows");
            art.topper = B("Topper"); art.pack = B("Pack");
            art.armL = B("Arm_L"); art.armR = B("Arm_R"); art.handL = B("Hand_L"); art.handR = B("Hand_R");
            art.legL = B("Leg_L"); art.legR = B("Leg_R"); art.footL = B("Foot_L"); art.footR = B("Foot_R");
            art.outlines = outlines.ToArray();
            art.outlineColors = new[] { Gamma(data.outline, 0), Gamma(data.outline, 3), Gamma(data.outline, 6) };
            art.patchMaterials = patchMats;
            var anim = root.AddComponent<KidAnimator>();
            if (kid == "Sink") { anim.bobHeight = 0.07f; anim.legSwing = 34f; }
            root.AddComponent<FootGlow>();   // feet glow on the lava-stone buttons

            var prefab = AssetIO.SavePrefab(root, $"{AssetIO.Root}/Prefabs/Kids/Kid_{kid}.prefab");
            return prefab;
        }

        static Material OutlineMaterial()
        {
            string path = $"{Dir}/Materials/Kid_Outline.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                AssetIO.EnsureFolder(Path.GetDirectoryName(path));
                m = new Material(Shader.Find("Unlit/Color"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Unlit/Color");
            m.color = Color.white;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Mesh OutlineMesh(Vector3[] pos, int[] hull, string name)
        {
            var map = new Dictionary<Vector3Int, int>();
            var welded = new List<Vector3>();
            var normals = new List<Vector3>();
            var tris = new List<int>();
            int Key(Vector3 p)
            {
                var k = new Vector3Int(Mathf.RoundToInt(p.x * 2000f), Mathf.RoundToInt(p.y * 2000f), Mathf.RoundToInt(p.z * 2000f));
                if (!map.TryGetValue(k, out int i)) { i = welded.Count; map[k] = i; welded.Add(p); normals.Add(Vector3.zero); }
                return i;
            }
            for (int t = 0; t < hull.Length; t += 3)
            {
                // Unity front face is (a, c, b) as built above; its outward normal:
                Vector3 a = pos[hull[t]], b = pos[hull[t + 2]], c = pos[hull[t + 1]];
                Vector3 nrm = Vector3.Cross(b - a, c - a).normalized;
                int ia = Key(a), ib = Key(b), ic = Key(c);
                normals[ia] += nrm; normals[ib] += nrm; normals[ic] += nrm;
                // inverted hull: opposite winding of the front face
                tris.Add(ia); tris.Add(ic); tris.Add(ib);
            }
            var v = new Vector3[welded.Count];
            for (int i = 0; i < v.Length; i++) v[i] = welded[i] + normals[i].normalized * OutlineWidth;
            var mesh = new Mesh { name = name, vertices = v, triangles = tris.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return AssetIO.SaveMesh(mesh, $"{Dir}/Meshes/{name}.asset", false);
        }

        /// <summary>Puts the already built kids back into the player prefab (no rebuild from the Blender data).</summary>
        [MenuItem("Tools/Puzzle Game/Characters/Reinstall Sink and Soar kids in the player", priority = 31)]
        public static void Reinstall()
        {
            var soar = AssetDatabase.LoadAssetAtPath<GameObject>($"{AssetIO.Root}/Prefabs/Kids/Kid_Soar.prefab");
            var sink = AssetDatabase.LoadAssetAtPath<GameObject>($"{AssetIO.Root}/Prefabs/Kids/Kid_Sink.prefab");
            if (!soar || !sink) { Debug.LogError("[Kids] Kid prefabs missing: run 'Build Sink and Soar kids' first."); return; }
            Install(soar, sink);
            AssetDatabase.SaveAssets();
            Debug.Log("[Kids] Sink & Soar kids reinstalled in the player prefab.");
        }

        /// <summary>
        /// LibraryBuilder regenerates the player with the old traveler body: swap the kids in before it is saved
        /// (a stage rebuild used to drop the kids from Player.prefab).
        /// </summary>
        public static bool InstallInto(GameObject player)
        {
            var soar = AssetDatabase.LoadAssetAtPath<GameObject>($"{AssetIO.Root}/Prefabs/Kids/Kid_Soar.prefab");
            var sink = AssetDatabase.LoadAssetAtPath<GameObject>($"{AssetIO.Root}/Prefabs/Kids/Kid_Sink.prefab");
            if (!soar || !sink) { Debug.LogWarning("[Kids] Kid prefabs missing: the player keeps the traveler body."); return false; }
            return Swap(player, soar, sink);
        }

        /// <summary>Puts both kids under the player's art root and removes the old traveler body.</summary>
        static void Install(GameObject soarPrefab, GameObject sinkPrefab)
        {
            var root = PrefabUtility.LoadPrefabContents(PlayerPrefab);
            try
            {
                if (Swap(root, soarPrefab, sinkPrefab)) PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static bool Swap(GameObject root, GameObject soarPrefab, GameObject sinkPrefab)
        {
            {
                var keeper = root.GetComponentInChildren<TrailKeeper>(true);
                if (!keeper) { Debug.LogError("[Kids] Player has no TrailKeeper."); return false; }
                var skel = keeper.transform;
                for (int i = skel.childCount - 1; i >= 0; i--)
                {
                    var c = skel.GetChild(i);
                    if (c.name.StartsWith("Traveler_") || c.name.StartsWith("Kid_")) Object.DestroyImmediate(c.gameObject);
                }
                var soar = (GameObject)PrefabUtility.InstantiatePrefab(soarPrefab, skel);
                var sink = (GameObject)PrefabUtility.InstantiatePrefab(sinkPrefab, skel);
                foreach (var k in new[] { soar, sink })
                {
                    PrefabUtility.UnpackPrefabInstance(k, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    k.transform.localPosition = Vector3.zero;
                    k.transform.localRotation = Quaternion.identity;
                    k.transform.localScale = Vector3.one;
                }
                sink.SetActive(false);
                var art = soar.GetComponent<KidArt>();
                keeper.leftArm = art.handL; keeper.rightArm = art.handR; keeper.leftLeg = art.footL; keeper.rightLeg = art.footR;
                keeper.strideLength = 2.5f;
                EditorUtility.SetDirty(keeper);
                return true;
            }
        }
    }
}
