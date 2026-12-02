using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Builds RevealCue setups (marker over the switch, ground ring, glowing seed trail and an optional
    /// see-through ghost of what the switch wakes), the same language as Stage 1's vine bridge and
    /// wind vent, for any stage.
    /// </summary>
    public static class RevealCueKit
    {
        const string Gen = AssetIO.Root + "/Generated/RevealCue";

        /// <param name="path">Trail points in level space, from the switch towards the target.</param>
        /// <param name="groundSnap">Per point: snap onto the ground below (true) or keep the given height.</param>
        public static RevealCue Build(StageContext ctx, string id, Transform switchRoot, Color color,
            IList<Vector3> path, IList<bool> groundSnap, GameObject target, PuzzleLink link, GameObject[] ghostOf, float spacing = 0.75f)
        {
            var root = new GameObject("RevealCue_" + id);
            root.transform.SetParent(ctx.puzzle, false);
            var cue = root.AddComponent<RevealCue>();
            cue.target = target;
            cue.link = link;
            cue.color = color;

            var markerMat = AssetIO.SaveMaterial(AssetIO.Root + "/Materials/Cue_" + id + "_Marker.mat", Color.Lerp(color, Color.white, 0.15f), null, 0.4f, color * 0.6f, false);
            var dotMat = AssetIO.SaveMaterial(AssetIO.Root + "/Materials/Cue_" + id + "_Seed.mat", Color.Lerp(color, Color.white, 0.35f), null, 0.6f, color * 0.4f, false);

            // marker floating over the switch
            var marker = new GameObject("Marker");
            marker.transform.SetParent(root.transform, false);
            marker.transform.position = switchRoot.position + Vector3.up * 2.4f;
            marker.transform.localScale = Vector3.one * 1.6f;
            marker.AddComponent<MeshFilter>().sharedMesh = AssetIO.SaveMesh(MarkerMesh(), Gen + "/CueMarker.asset", false);
            var mr = marker.AddComponent<MeshRenderer>();
            mr.sharedMaterial = markerMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cue.marker = marker.transform;
            cue.markerRenderer = mr;

            // ring on the ground round the switch
            var ring = new GameObject("Ring");
            ring.transform.SetParent(root.transform, false);
            ring.transform.position = switchRoot.position + Vector3.up * 0.06f;
            ring.AddComponent<MeshFilter>().sharedMesh = AssetIO.SaveMesh(Annulus(0.85f, 1.02f, 48), Gen + "/CueRing.asset", false);
            var rr = ring.AddComponent<MeshRenderer>();
            rr.sharedMaterial = markerMat;
            rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cue.ring = rr;

            cue.trailDots = Trail(ctx, root.transform, path, groundSnap, dotMat, spacing);
            if (ghostOf != null && ghostOf.Length > 0) cue.ghost = Ghost(ctx, root.transform, id, ghostOf, color);

            StageKit.ClearStatic(root);
            BiomeKit.Log($"reveal cue {id}: {cue.trailDots.Length} seeds, ghost {(cue.ghost != null ? cue.ghost.Length : 0)} parts");
            return cue;
        }

        static Renderer[] Ghost(StageContext ctx, Transform parent, string id, GameObject[] sources, Color color)
        {
            var mat = AssetIO.SaveMaterial(AssetIO.Root + "/Materials/Cue_" + id + "_Ghost.mat", new Color(color.r, color.g, color.b, 0.22f), null, 0f, color * 0.3f, true);
            var g = new GameObject("Ghost");
            g.transform.SetParent(parent, false);
            var list = new List<Renderer>();
            foreach (var source in sources)
            foreach (var mf in source.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue;
                var src = mf.GetComponent<MeshRenderer>();
                if (!src) continue;
                var c = new GameObject(mf.name + "_ghost");
                c.transform.SetParent(g.transform, false);
                c.transform.position = mf.transform.position;
                c.transform.rotation = mf.transform.rotation;
                c.transform.localScale = mf.transform.lossyScale;
                c.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var r = c.AddComponent<MeshRenderer>();
                var mats = new Material[mf.sharedMesh.subMeshCount];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                list.Add(r);
            }
            return list.ToArray();
        }

        static Renderer[] Trail(StageContext ctx, Transform parent, IList<Vector3> path, IList<bool> snap, Material mat, float spacing)
        {
            var mesh = AssetIO.SaveMesh(DoorPlateKit.Gem(0.13f, 0.085f), Gen + "/CueSeed.asset", false);
            Physics.SyncTransforms();
            // resample the polyline at even spacing (skip the switch itself)
            var pts = new List<(Vector3 p, bool g)>();
            float carry = spacing * 0.9f;
            for (int s = 0; s < path.Count - 1; s++)
            {
                Vector3 a = path[s], b = path[s + 1];
                float len = Vector3.Distance(a, b);
                float d = carry;
                while (d <= len) { pts.Add((Vector3.Lerp(a, b, d / len), snap[s] && snap[s + 1])); d += spacing; }
                carry = d - len;
            }
            pts.Add((path[path.Count - 1], snap[path.Count - 1]));

            var holder = new GameObject("Seeds").transform;
            holder.SetParent(parent, false);
            var list = new List<Renderer>();
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 w = ctx.W(pts[i].p);
                if (pts[i].g)
                {
                    float y = float.MinValue;
                    foreach (var h in Physics.RaycastAll(w + Vector3.up * 2.5f, Vector3.down, 5f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        bool ground = h.collider.transform.IsChildOf(ctx.islands) || h.collider.name.Contains("footing") || h.collider.name.Contains("Footing");
                        if (ground && h.point.y > y) y = h.point.y;
                    }
                    if (y != float.MinValue) w.y = y + 0.1f;
                }
                var go = new GameObject("Seed_" + i.ToString("00"));
                go.transform.SetParent(holder, true);
                go.transform.position = w;
                go.transform.rotation = Quaternion.Euler(0, i * 41f, 0);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                list.Add(r);
            }
            return list.ToArray();
        }

        static Mesh Annulus(float rIn, float rOut, int seg)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v.Add(d * rIn); v.Add(d * rOut);
                if (i < seg) { int k = i * 2; t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
            }
            var m = new Mesh { name = "CueRing" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            if (m.normals[0].y < 0f) { t.Reverse(); m.SetTriangles(t, 0); m.RecalculateNormals(); }
            return m;
        }

        /// <summary>Three stacked chevrons pointing down.</summary>
        static Mesh MarkerMesh()
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var cm = cube.GetComponent<MeshFilter>().sharedMesh;
            var parts = new List<CombineInstance>();
            for (int i = 0; i < 3; i++)
            {
                float y = i * 0.22f, half = 0.16f + i * 0.04f;
                foreach (int s in new[] { -1, 1 })
                    foreach (int face in new[] { 0, 90 })
                    {
                        var rot = Quaternion.Euler(0, face, 0) * Quaternion.Euler(0, 0, s * 38f);
                        var pos = Quaternion.Euler(0, face, 0) * new Vector3(s * half * 0.5f, y, 0f);
                        parts.Add(new CombineInstance { mesh = cm, transform = Matrix4x4.TRS(pos, rot, new Vector3(half * 1.3f, 0.08f, 0.08f)) });
                    }
            }
            var mesh = new Mesh { name = "CueMarker" };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            Object.DestroyImmediate(cube);
            return mesh;
        }
    }
}
