using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Sets up the "grow the vine bridge" moment: splits the modeler's plank mesh into single
    /// planks, makes a ghost of the bridge for the empty gap, lays a glowing seed trail from the
    /// hedge hollow to the bridge head, and wires VineBridgeGrow to the course switch.
    /// </summary>
    public static class VineGrowKit
    {
        const string Gen = AssetIO.Root + "/Generated/VineBridge";
        static readonly Color Green = new Color(0.55f, 1f, 0.5f);

        public static VineBridgeGrow Build(StageContext ctx, GameObject bridge, GameObject sw, Vector3 trailFromLevel, Vector3 trailToLevel, GameObject[] blockers)
        {
            var root = bridge.transform;
            var ghost = Ghost(ctx, bridge);

            // ---- planks: one piece per plank, ordered from the grove end (+z) to the meadow end
            var planksPart = BiomeKit.Part(bridge, "Planks");
            var pieces = new List<Transform>();
            if (planksPart)
            {
                var holder = new GameObject("PlankPieces").transform;
                holder.SetParent(root, false);
                pieces = SplitIntoPieces(planksPart.GetComponent<MeshFilter>(), planksPart.GetComponent<MeshRenderer>(), root, holder, ctx.stage);
                planksPart.GetComponent<MeshRenderer>().enabled = false;   // keeps its MeshCollider as the walkable deck
                pieces.Sort((a, b) => b.localPosition.z.CompareTo(a.localPosition.z));
            }

            // ---- ropes, knots and vines unroll from the grove end
            var bb = BiomeKit.LocalBounds(bridge, root);
            var unroll = new GameObject("Unroll (grove end)").transform;
            unroll.SetParent(root, false);
            unroll.localPosition = new Vector3(0, 0, bb.max.z);
            foreach (var name in new[] { "Sagging_Ropes", "Knots", "Vines" })
            {
                var p = BiomeKit.Part(bridge, name);
                if (p) p.SetParent(unroll, true);
            }

            // ---- posts sprout up from the deck
            Transform posts = null;
            var postsPart = BiomeKit.Part(bridge, "Posts");
            if (postsPart) posts = BiomeKit.Wrap(postsPart, "PostsGrow", root.TransformPoint(new Vector3(0, bb.min.y, 0)));

            // ---- controller (always active, lives in Puzzle)
            var ctl = new GameObject("VineBridgeLink");
            ctl.transform.SetParent(ctx.puzzle, false);
            var grow = ctl.AddComponent<VineBridgeGrow>();
            grow.bridge = bridge;
            grow.switchPoint = sw.transform;
            grow.gapBlockers = blockers;
            grow.planks = pieces.ToArray();
            grow.plankScale = new Vector3[pieces.Count];
            for (int i = 0; i < pieces.Count; i++) grow.plankScale[i] = pieces[i].localScale;
            grow.posts = posts;
            grow.unroll = unroll;
            grow.ghost = ghost;
            grow.trailDots = Trail(ctx, ctl.transform, trailFromLevel, trailToLevel);
            grow.trailColor = Green;
            var src = ctl.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 0f;
            grow.audioSource = src;
            grow.launchClip = ctx.lib.pickup; grow.growClip = ctx.lib.vineGrow; grow.popClip = ctx.lib.click;

            // start shrunk so the bridge never pops in at full size, even for a frame
            // start tiny, never exactly zero (a zero-height mesh breaks lighting and blooms white)
            foreach (var p in pieces) p.localScale *= 0.02f;
            if (posts) posts.localScale = new Vector3(1f, 0.02f, 1f);
            unroll.localScale = new Vector3(1f, 0.3f, 0.02f);
            BiomeKit.Log($"vine bridge grow: {pieces.Count} planks, {grow.trailDots.Length} trail seeds");
            return grow;
        }

        static GameObject Ghost(StageContext ctx, GameObject bridge)
        {
            var mat = AssetIO.SaveMaterial(AssetIO.Root + "/Materials/VineBridge_Ghost.mat", new Color(Green.r, Green.g, Green.b, 0.2f), null, 0f, Green * 0.3f, true);
            var g = new GameObject("VineBridge_Ghost");
            g.transform.SetParent(bridge.transform.parent, false);
            g.transform.localPosition = bridge.transform.localPosition;
            g.transform.localRotation = bridge.transform.localRotation;
            g.transform.localScale = bridge.transform.localScale;
            foreach (var mf in bridge.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh || mf.name.StartsWith("Vines")) continue;
                var c = new GameObject(mf.name + "_ghost");
                c.transform.SetParent(g.transform, false);
                var m = g.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                c.transform.localPosition = m.GetColumn(3);
                c.transform.localRotation = m.rotation;
                c.transform.localScale = m.lossyScale;
                c.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var r = c.AddComponent<MeshRenderer>();
                var mats = new Material[mf.sharedMesh.subMeshCount];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            StageKit.ClearStatic(g);
            return g;
        }

        /// <summary>Splits a mesh into its connected pieces (welded by position), each its own object pivoted at its centre.</summary>
        static List<Transform> SplitIntoPieces(MeshFilter mf, MeshRenderer mr, Transform space, Transform holder, int stage)
        {
            var mesh = mf.sharedMesh;
            var v = mesh.vertices; var n = mesh.normals; var uv = mesh.uv;
            bool hasN = n != null && n.Length == v.Length, hasUV = uv != null && uv.Length == v.Length;
            var toSpace = space.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            var p = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) p[i] = toSpace.MultiplyPoint3x4(v[i]);

            // union-find over vertices, joining triangle corners and coincident positions
            var parent = new int[v.Length];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
            void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }
            var byPos = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < v.Length; i++)
            {
                var k = new Vector3Int(Mathf.RoundToInt(p[i].x * 1000), Mathf.RoundToInt(p[i].y * 1000), Mathf.RoundToInt(p[i].z * 1000));
                if (byPos.TryGetValue(k, out int j)) Union(i, j); else byPos[k] = i;
            }
            var subTris = new List<int[]>();
            for (int sm = 0; sm < mesh.subMeshCount; sm++)
            {
                var t = mesh.GetTriangles(sm);
                subTris.Add(t);
                for (int i = 0; i < t.Length; i += 3) { Union(t[i], t[i + 1]); Union(t[i], t[i + 2]); }
            }

            // gather triangles per component
            var comps = new Dictionary<int, Dictionary<int, List<int>>>();
            for (int sm = 0; sm < subTris.Count; sm++)
            {
                var t = subTris[sm];
                for (int i = 0; i < t.Length; i += 3)
                {
                    int c = Find(t[i]);
                    if (!comps.TryGetValue(c, out var bySub)) comps[c] = bySub = new Dictionary<int, List<int>>();
                    if (!bySub.TryGetValue(sm, out var l)) bySub[sm] = l = new List<int>();
                    l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]);
                }
            }

            var result = new List<Transform>();
            var shared = mr.sharedMaterials;
            int idx = 0;
            foreach (var comp in comps.Values)
            {
                // centre
                var b = new Bounds(); bool any = false;
                foreach (var l in comp.Values) foreach (int vi in l) { if (!any) { b = new Bounds(p[vi], Vector3.zero); any = true; } else b.Encapsulate(p[vi]); }
                Vector3 c = b.center;
                var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>();
                var map = new Dictionary<int, int>();
                var m = new Mesh();
                var subs = new List<int>(comp.Keys); subs.Sort();
                var tris = new List<List<int>>();
                var mats = new List<Material>();
                foreach (int sm in subs)
                {
                    var tl = new List<int>();
                    foreach (int vi in comp[sm])
                    {
                        if (!map.TryGetValue(vi, out int ni))
                        {
                            ni = verts.Count; map[vi] = ni;
                            verts.Add(p[vi] - c);
                            norms.Add(hasN ? toSpace.MultiplyVector(n[vi]).normalized : Vector3.up);
                            uvs.Add(hasUV ? uv[vi] : Vector2.zero);
                        }
                        tl.Add(ni);
                    }
                    tris.Add(tl);
                    mats.Add(shared[Mathf.Min(sm, shared.Length - 1)]);
                }
                m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs);
                m.subMeshCount = tris.Count;
                for (int i = 0; i < tris.Count; i++) m.SetTriangles(tris[i], i);
                m.RecalculateBounds();
                m = AssetIO.SaveMesh(m, Gen + "/Stage" + stage + "_Plank_" + idx.ToString("00") + ".asset", false);

                var go = new GameObject("Plank_" + idx.ToString("00"));
                go.transform.SetParent(holder, false);
                go.transform.localPosition = c;
                go.AddComponent<MeshFilter>().sharedMesh = m;
                go.AddComponent<MeshRenderer>().sharedMaterials = mats.ToArray();
                result.Add(go.transform);
                idx++;
            }
            return result;
        }

        static Renderer[] Trail(StageContext ctx, Transform parent, Vector3 fromLevel, Vector3 toLevel)
        {
            var mesh = AssetIO.SaveMesh(DoorPlateKit.Gem(0.14f, 0.09f), Gen + "/TrailSeed.asset", false);
            var mat = AssetIO.SaveMaterial(AssetIO.Root + "/Materials/VineTrail_Seed.mat", new Color(0.75f, 1f, 0.7f), null, 0.6f, Green * 0.4f, false);
            Physics.SyncTransforms();
            // gentle S-curve across the grove
            Vector3 side = Vector3.Cross(Vector3.up, (toLevel - fromLevel).normalized);
            Vector3 c1 = Vector3.Lerp(fromLevel, toLevel, 0.33f) + side * 1.2f, c2 = Vector3.Lerp(fromLevel, toLevel, 0.66f) - side * 1.2f;
            float len = Vector3.Distance(fromLevel, toLevel);
            int count = Mathf.Max(4, Mathf.RoundToInt(len / 0.85f));
            var list = new List<Renderer>();
            var holder = new GameObject("SeedTrail").transform;
            holder.SetParent(parent, false);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                float u = 1f - t;
                Vector3 lp = u * u * u * fromLevel + 3f * u * u * t * c1 + 3f * u * t * t * c2 + t * t * t * toLevel;
                Vector3 w = ctx.W(lp);
                float y = float.MinValue;
                var hits = Physics.RaycastAll(w + Vector3.up * 4f, Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore);
                foreach (var h in hits)
                    if (h.collider.transform.IsChildOf(ctx.islands) && h.point.y > y) y = h.point.y;
                if (y == float.MinValue) y = w.y;
                // rest on anything low lying on the ground there (a plate, a path stone) instead of sinking into it
                float ground = y;
                foreach (var h in hits)
                    if (h.point.y > y && h.point.y < ground + 0.4f) y = h.point.y;
                // plate tops and other low puzzle art often have no collider of their own: use their drawn top
                foreach (var pr in ctx.puzzle.GetComponentsInChildren<MeshRenderer>())
                {
                    var pb = pr.bounds;
                    if (pr.transform.IsChildOf(holder) || pb.max.y <= y || pb.max.y > ground + 0.4f || pb.size.y > 0.6f) continue;
                    if (w.x > pb.min.x + 0.05f && w.x < pb.max.x - 0.05f && w.z > pb.min.z + 0.05f && w.z < pb.max.z - 0.05f) y = pb.max.y;
                }
                var go = new GameObject("Seed_" + i.ToString("00"));
                go.transform.SetParent(holder, true);
                go.transform.position = new Vector3(w.x, y + 0.1f, w.z);
                go.transform.localRotation = Quaternion.Euler(0, i * 37f, 0);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                list.Add(r);
            }
            return list.ToArray();
        }
    }
}
