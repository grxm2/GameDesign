using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Wires the summit wind puzzle so it explains itself: the vent stays visible (asleep) before it is
    /// woken, a floating wind marker hovers over the summit switch, a trail of wind wisps runs from
    /// the switch over the rim and down the cliff to the vent, and UpdraftWake plays the wake-up.
    /// </summary>
    public static class WindWakeKit
    {
        const string Gen = AssetIO.Root + "/Generated/WindWake";
        static readonly Color Wind = new Color(0.62f, 0.93f, 1f);

        public static UpdraftWake Build(StageContext ctx, GameObject updraft, GameObject windSwitch, Vector3 rimLevel)
        {
            var ctl = new GameObject("UpdraftWake");
            ctl.transform.SetParent(ctx.puzzle, false);
            var wake = ctl.AddComponent<UpdraftWake>();
            wake.updraft = updraft;
            wake.switchPoint = windSwitch.transform;
            wake.windColor = Wind;

            // the vent leaves the hidden updraft so players can see it before it wakes
            var vent = BiomeKit.Part(updraft, "Vent");
            if (vent)
            {
                var ventRoot = new GameObject("Wind Vent (asleep)").transform;
                ventRoot.SetParent(ctx.puzzle, false);
                ventRoot.position = vent.position;
                ventRoot.rotation = vent.rotation;
                vent.SetParent(ventRoot, true);
                wake.vent = vent;
                var lightGo = new GameObject("VentGlow");
                lightGo.transform.SetParent(ventRoot, false);
                lightGo.transform.localPosition = new Vector3(0, 0.5f, 0);
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Point; l.color = Wind; l.range = 2.6f; l.intensity = 0.2f; l.shadows = LightShadows.None;
                wake.ventLight = l;
            }

            // wind tubes start tiny; the column only lifts once they are up
            var tubes = updraft.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Wind_Tube", System.StringComparison.Ordinal)).ToArray();

            // like the vine bridge: until the wind wakes, the pad and its wind column show as a see-through ghost
            var parts = new List<Transform>(tubes);
            if (vent) parts.Insert(0, vent);
            wake.ghost = Ghost(ctx, parts);
            if (vent)
            {
                wake.ventRenderers = vent.GetComponentsInChildren<Renderer>(true).Where(r => r.name != "VentGlow").ToArray();
                foreach (var r in wake.ventRenderers) r.enabled = false;
            }
            wake.tubes = tubes;
            wake.tubeScale = tubes.Select(t => t.localScale).ToArray();
            foreach (var t in tubes) t.localScale = new Vector3(t.localScale.x, t.localScale.y * 0.02f, t.localScale.z);
            var col = updraft.transform.Find("Column");
            if (col) { wake.column = col.GetComponent<Collider>(); if (wake.column) wake.column.enabled = false; }

            // floating marker over the switch: three chevrons pointing down at it
            var marker = new GameObject("WindMarker");
            marker.transform.SetParent(windSwitch.transform, false);
            marker.transform.localPosition = new Vector3(0, 2.3f, 0);
            marker.transform.localScale = Vector3.one * 1.7f;
            marker.AddComponent<MeshFilter>().sharedMesh = AssetIO.SaveMesh(MarkerMesh(), Gen + "/WindMarker.asset", false);
            var mr = marker.AddComponent<MeshRenderer>();
            mr.sharedMaterial = AssetIO.SaveMaterial(AssetIO.Root + "/Materials/WindMarker.mat", new Color(0.32f, 0.72f, 1f), null, 0.4f, Wind, false);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            wake.marker = marker.transform;

            // glowing ring on the ground around the switch, pulsing with the marker
            var ring = new GameObject("WindRing");
            ring.transform.SetParent(windSwitch.transform, false);
            ring.transform.localPosition = new Vector3(0, 0.05f, 0);
            ring.AddComponent<MeshFilter>().sharedMesh = AssetIO.SaveMesh(Annulus(0.85f, 1.02f, 48), Gen + "/WindRing.asset", false);
            var rr = ring.AddComponent<MeshRenderer>();
            rr.sharedMaterial = AssetIO.SaveMaterial(AssetIO.Root + "/Materials/WindRing.mat", new Color(0.32f, 0.72f, 1f), null, 0.3f, Wind, false);
            rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            wake.ring = rr;
            GameObjectUtility.SetStaticEditorFlags(ring, 0);
            wake.markerRenderer = mr;

            // wisp trail: switch -> rim (on the summit top), then cascading down the cliff to the vent
            Vector3 swLevel = ctx.level.InverseTransformPoint(windSwitch.transform.position);
            Vector3 ventLevel = ctx.level.InverseTransformPoint(updraft.transform.position);
            wake.trailDots = Trail(ctx, ctl.transform, swLevel, rimLevel, ventLevel);

            var src = ctl.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 0f;
            wake.audioSource = src;
            wake.launchClip = ctx.lib.pickup; wake.rumbleClip = ctx.lib.doorRumble; wake.whooshClip = ctx.lib.vineGrow;

            GameObjectUtility.SetStaticEditorFlags(marker, 0);
            BiomeKit.Log($"updraft wake: {tubes.Length} tubes, {wake.trailDots.Length} wisps");
            return wake;
        }

        static GameObject Ghost(StageContext ctx, List<Transform> parts)
        {
            var mat = AssetIO.SaveMaterial(AssetIO.Root + "/Materials/Updraft_Ghost.mat", new Color(Wind.r, Wind.g, Wind.b, 0.2f), null, 0f, Wind * 0.3f, true);
            var g = new GameObject("Updraft_Ghost");
            g.transform.SetParent(ctx.puzzle, false);
            foreach (var part in parts)
                foreach (var mf in part.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!mf.sharedMesh) continue;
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
                    // the ghost tubes spin like the real ones
                    var spin = mf.GetComponentInParent<SpinAxis>();
                    if (spin && spin.transform != part.parent) { var s2 = c.AddComponent<SpinAxis>(); s2.axis = spin.axis; s2.degreesPerSecond = spin.degreesPerSecond * 0.5f; }
                }
            StageKit.ClearStatic(g);
            return g;
        }

        static Renderer[] Trail(StageContext ctx, Transform parent, Vector3 fromLevel, Vector3 rimLevel, Vector3 ventLevel)
        {
            var mesh = AssetIO.SaveMesh(DoorPlateKit.Gem(0.14f, 0.09f), Gen + "/WindWisp.asset", false);
            var mat = AssetIO.SaveMaterial(AssetIO.Root + "/Materials/WindTrail_Wisp.mat", new Color(0.7f, 0.92f, 1f), null, 0.6f, Wind * 0.4f, false);
            Physics.SyncTransforms();
            var pts = new List<(Vector3 level, bool ground)>();
            // across the summit top
            Vector3 side = Vector3.Cross(Vector3.up, (rimLevel - fromLevel).normalized);
            Vector3 c1 = Vector3.Lerp(fromLevel, rimLevel, 0.4f) + side * 0.8f;
            float len = Vector3.Distance(fromLevel, rimLevel);
            int count = Mathf.Max(4, Mathf.RoundToInt(len / 0.8f));
            for (int i = 1; i <= count; i++)
            {
                float t = i / (float)count, u = 1f - t;
                pts.Add((u * u * fromLevel + 2f * u * t * c1 + t * t * rimLevel, true));
            }
            // a cascade over the lip and down the cliff into the vent
            Vector3 outward = new Vector3(ventLevel.x - rimLevel.x, 0f, ventLevel.z - rimLevel.z);
            for (int i = 1; i <= 5; i++)
            {
                float t = i / 6f;
                Vector3 p = Vector3.Lerp(rimLevel, ventLevel, t);
                p += outward.normalized * Mathf.Sin(t * Mathf.PI) * 0.6f;
                p.y = Mathf.Lerp(rimLevel.y + 0.15f, ventLevel.y + 0.4f, t * t);
                pts.Add((p, false));
            }
            pts.Add((ventLevel + new Vector3(0, 0.35f, 0), false));

            var holder = new GameObject("WispTrail").transform;
            holder.SetParent(parent, false);
            var list = new List<Renderer>();
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 w = ctx.W(pts[i].level);
                if (pts[i].ground)
                {
                    float y = float.MinValue;
                    foreach (var h in Physics.RaycastAll(w + Vector3.up * 3f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
                        if (h.collider.transform.IsChildOf(ctx.islands) && h.point.y > y) y = h.point.y;
                    if (y != float.MinValue) w.y = y + 0.1f;
                }
                var go = new GameObject("Wisp_" + i.ToString("00"));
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
                if (i < seg) { int k = i * 2; t.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 }); }
            }
            var m = new Mesh { name = "WindRing" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            if (m.normals.Length > 0 && m.normals[0].y < 0f) { t.Reverse(); m.SetTriangles(t, 0); m.RecalculateNormals(); }
            return m;
        }

        /// <summary>Three stacked chevrons pointing down, thick enough to read from any side.</summary>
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
            var mesh = new Mesh { name = "WindMarker" };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            Object.DestroyImmediate(cube);
            return mesh;
        }
    }
}
