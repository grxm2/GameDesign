using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Builds stages out of the modeler's Maya FBX files (Assets/Game/Art/Biomes).
    /// The models only carry visuals: this kit adds the colliders, triggers and puzzle logic
    /// (WeightPlate, PuzzleLink, CounterweightLift, FragileTile, Updraft, WindStream ...) and wires
    /// the course scripts (HitAndShowHide, HitAndPlayAnimation, HitAndDestroy, Spin.anim) where they fit.
    /// Level space as in StageKit: x = screen down-right, z = screen up-right, y = up.
    /// </summary>
    public static class BiomeKit
    {
        public const float CapTop = 9f;   // invisible caps stop Giant / Feather jumps over walls
        public const float GuardHeight = 2.6f;

        public static readonly HashSet<string> Used = new HashSet<string>();
        static readonly List<Vector3> solids = new List<Vector3>();   // level xz of props, for scatter spacing
        static readonly List<IslandHandle> islands = new List<IslandHandle>();

        public class IslandHandle
        {
            public GameObject go;
            public Vector3 center;      // level position (top surface height in y)
            public float[] radius;      // rim radius per angle bin, in level xz around center
            public const int Bins = 96;

            public bool Inside(Vector3 levelPos, float inset)
            {
                Vector2 d = new Vector2(levelPos.x - center.x, levelPos.z - center.z);
                float a = Mathf.Atan2(d.y, d.x);
                int b = Mathf.FloorToInt(Mathf.Repeat(a, Mathf.PI * 2f) / (Mathf.PI * 2f) * Bins) % Bins;
                return d.magnitude < radius[b] - inset;
            }
        }

        public class Opening
        {
            public Vector3 at;          // level position on the rim
            public float radius = 1.6f;
            public bool locked;         // guard segments stay, grouped in 'blocker' so a reveal can hide them
            public GameObject blocker;
            public int removed;
            public Opening(Vector3 at, float radius = 1.6f, bool locked = false) { this.at = at; this.radius = radius; this.locked = locked; }
        }

        static readonly List<string> log = new List<string>();
        public static void Log(string line) { log.Add(line); Debug.Log("[PuzzleGame] " + line); }

        /// <summary>Writes the build log to Reports/BiomeBuild_StageN.txt.</summary>
        public static void WriteLog(int stage)
        {
            string dir = System.IO.Path.Combine(Application.dataPath, "../Reports");
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllLines(System.IO.Path.Combine(dir, $"BiomeBuild_Stage{stage}.txt"), log);
        }

        public static void Reset()
        {
            log.Clear();
            Used.Clear();
            solids.Clear();
            islands.Clear();
        }

        // ================================================================== loading / placing
        public static GameObject Source(string rel)
        {
            var g = AssetDatabase.LoadAssetAtPath<GameObject>($"{BiomeImport.Folder}/{rel}.fbx");
            if (!g) throw new Exception($"[PuzzleGame] Missing model {BiomeImport.Folder}/{rel}.fbx");
            return g;
        }

        /// <summary>Instantiates a model (unpacked) under a level group. Groups are identity-offset, so levelPos = localPos.</summary>
        public static GameObject Model(StageContext ctx, string rel, Transform parent, Vector3 levelPos, float yaw = 0f, float scale = 1f, string name = null, bool isStatic = true)
        {
            Used.Add(rel);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Source(rel), ctx.scene);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = levelPos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * scale;
            if (name != null) go.name = name;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (isStatic) StageKit.MakeStatic(go);
            return go;
        }

        public static Transform Part(GameObject root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith(name, StringComparison.Ordinal)) return t;
            return null;
        }

        /// <summary>Wraps a model part in a pivot object at its own position, so animations/offsets can move it.</summary>
        public static Transform Wrap(Transform part, string pivotName, Vector3? pivotWorld = null)
        {
            var pivot = new GameObject(pivotName).transform;
            pivot.SetParent(part.parent, false);
            pivot.position = pivotWorld ?? part.position;
            pivot.rotation = part.parent.rotation;
            part.SetParent(pivot, true);
            return pivot;
        }

        static GameObject Obj(Transform parent, string name, Vector3 localPos, float yaw = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return go;
        }

        public static BoxCollider Box(GameObject go, Vector3 center, Vector3 size, bool trigger = false)
        {
            var c = go.AddComponent<BoxCollider>();
            c.center = center; c.size = size; c.isTrigger = trigger;
            return c;
        }

        /// <summary>Bounds of all meshes under 'of', expressed in 'space' local coordinates.</summary>
        public static Bounds LocalBounds(GameObject of, Transform space)
        {
            bool any = false;
            var b = new Bounds();
            foreach (var mf in of.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = space.InverseTransformPoint(mf.transform.TransformPoint(c));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }

        /// <summary>Solid box around the model (optionally shrunk in xz so players can brush past).</summary>
        public static BoxCollider BoxFromBounds(GameObject go, float shrinkXZ = 1f, float minHeight = 0f)
        {
            var b = LocalBounds(go, go.transform);
            var size = new Vector3(b.size.x * shrinkXZ, Mathf.Max(b.size.y, minHeight), b.size.z * shrinkXZ);
            var center = new Vector3(b.center.x, b.min.y + size.y * 0.5f, b.center.z);
            return Box(go, center, size);
        }

        public static void MeshColliders(GameObject root, string partName, bool convex = false)
        {
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (partName != null && !mf.name.StartsWith(partName, StringComparison.Ordinal)) continue;
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = convex;
            }
        }

        public static Light Glow(GameObject parent, Vector3 localPos, Color color, float range, float intensity)
        {
            var go = new GameObject("GlowLight");
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            return l;
        }

        static Animation LegacyAnimation(GameObject go, params AnimationClip[] clips)
        {
            var anim = go.AddComponent<Animation>();
            AnimationUtility.SetAnimationClips(anim, clips);
            anim.clip = clips[0];
            anim.playAutomatically = false;
            return anim;
        }

        static void SpinWithCourseClip(StageContext ctx, GameObject go)
        {
            var spin = go.AddComponent<Animation>();
            AnimationUtility.SetAnimationClips(spin, new[] { ctx.lib.spin });
            spin.clip = ctx.lib.spin; spin.playAutomatically = true; spin.wrapMode = WrapMode.Loop;
        }

        static void Solid(Vector3 levelPos) => solids.Add(levelPos);

        // ================================================================== islands and edge guards
        public static IslandHandle Island(StageContext ctx, string rel, Vector3 center, float yaw = 0f)
        {
            var go = Model(ctx, rel, ctx.islands, center, yaw, 1f, rel.Substring(rel.IndexOf('/') + 1));
            var terrain = Part(go, "Terrain");
            if (terrain)
            {
                var mc = terrain.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = terrain.GetComponent<MeshFilter>().sharedMesh;
            }
            else MeshColliders(go, null);

            // rim radius per angle bin, from terrain vertices near the top surface
            var h = new IslandHandle { go = go, center = center, radius = new float[IslandHandle.Bins] };
            var mf = terrain ? terrain.GetComponent<MeshFilter>() : go.GetComponentInChildren<MeshFilter>();
            var verts = mf.sharedMesh.vertices;
            foreach (var v in verts)
            {
                var lp = go.transform.parent.InverseTransformPoint(mf.transform.TransformPoint(v)) - center; // level offset
                if (lp.y < -0.35f) continue;
                float a = Mathf.Atan2(lp.z, lp.x);
                int b = Mathf.FloorToInt(Mathf.Repeat(a, Mathf.PI * 2f) / (Mathf.PI * 2f) * IslandHandle.Bins) % IslandHandle.Bins;
                float r = new Vector2(lp.x, lp.z).magnitude;
                if (r > h.radius[b]) h.radius[b] = r;
            }
            // fill empty bins from neighbours
            for (int pass = 0; pass < 4; pass++)
                for (int b = 0; b < IslandHandle.Bins; b++)
                    if (h.radius[b] <= 0f)
                        h.radius[b] = Mathf.Max(h.radius[(b + 1) % IslandHandle.Bins], h.radius[(b + IslandHandle.Bins - 1) % IslandHandle.Bins]);
            islands.Add(h);
            return h;
        }

        /// <summary>Invisible rail around an island top so nobody walks off by accident; gaps at bridges and arrivals.</summary>
        public static void Guard(StageContext ctx, IslandHandle h, params Opening[] openings)
        {
            var root = Obj(h.go.transform, "EdgeGuard (invisible)", Vector3.zero);
            root.transform.localRotation = Quaternion.Inverse(h.go.transform.localRotation);
            int n = IslandHandle.Bins;
            var pts = new Vector3[n];
            for (int b = 0; b < n; b++)
            {
                float a = (b + 0.5f) / n * Mathf.PI * 2f;
                // smooth the radius a little so the rail does not zig-zag
                float r = (h.radius[(b + n - 1) % n] + 2f * h.radius[b] + h.radius[(b + 1) % n]) * 0.25f - 0.38f;
                pts[b] = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            }
            for (int b = 0; b < n; b++)
            {
                Vector3 p0 = pts[b], p1 = pts[(b + 1) % n];
                Vector3 mid = (p0 + p1) * 0.5f;
                Vector3 levelMid = h.center + mid;
                Opening hit = null;
                foreach (var o in openings)
                    if (new Vector2(levelMid.x - o.at.x, levelMid.z - o.at.z).magnitude < o.radius) { hit = o; break; }
                if (hit != null) hit.removed++;
                if (hit != null && !hit.locked) continue;
                Transform parent = root.transform;
                if (hit != null)
                {
                    if (!hit.blocker) hit.blocker = Obj(root.transform, "Blocker (hidden when revealed)", Vector3.zero);
                    parent = hit.blocker.transform;
                }
                var seg = Obj(parent, "Rail", mid);
                Vector3 d = p1 - p0;
                seg.transform.localRotation = Quaternion.LookRotation(d.normalized, Vector3.up);
                Box(seg, new Vector3(0, GuardHeight * 0.5f, 0), new Vector3(0.3f, GuardHeight, d.magnitude + 0.08f));
            }
            foreach (var o in openings)
                Log($"Stage {ctx.stage} {h.go.name}: opening at ({o.at.x:0.0}, {o.at.z:0.0}) r{o.radius:0.0} removed {o.removed} rail segments{(o.locked ? " (locked until revealed)" : "")}{(o.removed == 0 ? "  <-- WARNING: no gap!" : "")}");
        }

        // ================================================================== walls, hedges, ledges
        /// <summary>
        /// A wall/hedge model whose length runs along its local X. 'openW'/'openH' describe the centred
        /// opening (0 = solid). Colliders go up to CapTop; a low opening gets a lintel from openH upward.
        /// </summary>
        public static GameObject Wall(StageContext ctx, string rel, Vector3 center, float yaw, float length, float openW = 0f, float openH = 0f, float thickness = 0.9f, float extend = 0.6f)
        {
            var go = Model(ctx, rel, ctx.ruins, center, yaw);
            var cols = Obj(go.transform, "Colliders (capped)", Vector3.zero);
            float half = length * 0.5f + extend;
            if (openW <= 0f)
                Box(cols, new Vector3(0, CapTop * 0.5f, 0), new Vector3(half * 2f, CapTop, thickness));
            else
            {
                float w = openW * 0.5f;
                float seg = half - w;
                Box(cols, new Vector3(-(w + seg * 0.5f), CapTop * 0.5f, 0), new Vector3(seg, CapTop, thickness));
                Box(cols, new Vector3(w + seg * 0.5f, CapTop * 0.5f, 0), new Vector3(seg, CapTop, thickness));
                if (openH > 0f)
                    Box(cols, new Vector3(0, (openH + CapTop) * 0.5f, 0), new Vector3(openW, CapTop - openH, thickness));
            }
            StageKit.MakeStatic(go);
            Vector3 along = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            for (float s = -length * 0.5f; s <= length * 0.5f; s += 1f) Solid(center + along * s);
            return go;
        }

        /// <summary>Tiny-only crawl hole frame (1.0 x 1.1 opening).</summary>
        public static void HoleFrame(StageContext ctx, string rel, Vector3 center, float yaw)
        {
            Model(ctx, rel, ctx.ruins, center, yaw);
        }

        public static GameObject Block(StageContext ctx, string rel, Vector3 bottomCenter, float yaw = 0f, Transform parent = null)
        {
            var go = Model(ctx, rel, parent ? parent : ctx.ruins, bottomCenter, yaw);
            BoxFromBounds(go);
            Solid(bottomCenter);
            return go;
        }

        // ================================================================== bridges
        public static GameObject Bridge(StageContext ctx, string rel, Vector3 center, float yaw, float length, bool rails = true, string deckPart = "Planks", float sink = 0f)
        {
            var go = Model(ctx, rel, ctx.bridges, center + Vector3.down * sink, yaw);
            if (deckPart != null && Part(go, deckPart)) MeshColliders(go, deckPart);
            else MeshColliders(go, null);
            if (rails)
            {
                var r = Obj(go.transform, "Rails (invisible)", Vector3.zero);
                foreach (var sx in new[] { -1.08f, 1.08f })
                    Box(r, new Vector3(sx, 0.7f, 0), new Vector3(0.16f, 1.4f, length - 0.4f));
            }
            StageKit.KeepClear(ctx, center, 1.3f, length * 0.5f + 0.4f);
            return go;
        }

        // ================================================================== puzzle pieces
        /// <summary>
        /// Pressure plate that counts weight points. The top springs down while pressed (and stays
        /// visible); a glowing ring, ripple and floating weight gems make it stand out.
        /// </summary>
        public static WeightPlate Plate(StageContext ctx, string plateRel, string tabletRel, Vector3 center, float yaw, float requiredWeight, string tooLightHint,
            Color? roleColor = null, bool showWeightGems = true)
        {
            var root = Obj(ctx.puzzle, "Plate", center, yaw);
            var model = Model(ctx, plateRel, root.transform, new Vector3(0, -0.19f, 0), 0f, 1.12f, "Model", false);
            var top = Part(model, "Top");

            var zone = Obj(root.transform, "Zone", Vector3.zero);
            Box(zone, new Vector3(0, 0.7f, 0), new Vector3(2.3f, 1.4f, 2.3f), true);
            zone.AddComponent<WeightZone>();
            var wp = zone.AddComponent<WeightPlate>();
            wp.requiredWeight = requiredWeight;
            wp.plateAnimation = null;              // the old clip set an absolute height and sank the top out of sight
            wp.pressTop = top;
            wp.pressDepth = 0.09f;
            Color c = plateRel.Contains("Tide") ? new Color(0.44f, 0.85f, 0.94f)
                    : plateRel.Contains("Ember") ? new Color(1f, 0.6f, 0.32f)
                    : new Color(1f, 0.78f, 0.4f);
            if (roleColor.HasValue) c = roleColor.Value;     // who stands here: Ember amber / Tide blue (see RoleCue)
            wp.idleColor = c;
            wp.glow = Glow(root, new Vector3(0, 0.6f, 0), c, 3.6f, 1.6f);
            wp.tooLightHint = tooLightHint;
            if (tabletRel != null)
            {
                var tab = Model(ctx, tabletRel, root.transform, new Vector3(0, 0, -1.75f), 0f, 1f, "WeightTablet");
                BoxFromBounds(tab);
            }
            var mb = LocalBounds(model, root.transform);
            float topY = mb.max.y;
            float plateR = Mathf.Max(mb.extents.x, mb.extents.z);
            Vector3 gems = tabletRel != null ? new Vector3(0, topY + 1.35f, -1.75f) : new Vector3(0, topY + 1.25f, -1.55f);
            int gemCount = showWeightGems ? Mathf.Max(1, Mathf.RoundToInt(requiredWeight)) : 0;
            DoorPlateKit.Beacon(ctx, root, wp, c, gemCount, gems, plateR + 0.06f, Mathf.Max(0.12f, topY - 0.04f));
            StageKit.KeepClear(ctx, center, 1.8f, 2.1f);
            Solid(center);
            return wp;
        }

        /// <summary>
        /// Floor switch driven by the course scripts: HitAndPlayAnimation presses the cap,
        /// HitAndShowHide reveals / hides targets for good.
        /// </summary>
        public static GameObject Switch(StageContext ctx, string rel, Vector3 center, float yaw, GameObject[] show, GameObject[] hide, string name = "Switch")
        {
            var root = Obj(ctx.puzzle, name, center, yaw);
            var model = Model(ctx, rel, root.transform, new Vector3(0, -0.14f, 0), 0f, 1f, "Model", false);
            var cap = Part(model, "Cap");
            var mover = Wrap(cap, "Mover");
            var anim = LegacyAnimation(mover.gameObject, ctx.lib.buttonDown, ctx.lib.buttonUp);
            Box(root, new Vector3(0, 0.5f, 0), new Vector3(1.3f, 1f, 1.3f), true);
            Wire.PlayAnimation(root, "Player", anim, ctx.lib.buttonDown.name, ctx.lib.buttonUp.name);
            if (show != null) foreach (var s in show) if (s) Wire.ShowHide(root, "Player", s, true, false);
            if (hide != null) foreach (var s in hide) if (s) Wire.ShowHide(root, "Player", s, false, false);
            Glow(root, new Vector3(0, 0.5f, 0), new Color(1f, 0.8f, 0.45f), 2.6f, 1.1f);
            StageKit.KeepClear(ctx, center, 1.1f, 1.1f);
            Solid(center);
            return root;
        }

        /// <summary>
        /// Gate model with posts (solid) and a stone double door: the modeler's door is split in two
        /// leaves that unlock, swing open on their hinges and slam shut (GateDoor). The returned door
        /// transform is null: pass the gate root to Link and GateDoor follows that link.
        /// </summary>
        public static (GameObject root, Transform door) Gate(StageContext ctx, string rel, Vector3 center, float yaw, string doorPart = "Gate_Door")
        {
            var go = Model(ctx, rel, ctx.puzzle, center, yaw, 1f, "Gate", false);
            var cols = Obj(go.transform, "Colliders", Vector3.zero);
            foreach (var sx in new[] { -1.45f, 1.45f })
                Box(cols, new Vector3(sx, CapTop * 0.5f, 0), new Vector3(0.55f, CapTop, 0.9f));
            Box(cols, new Vector3(0, (3.35f + CapTop) * 0.5f, 0), new Vector3(2.4f, CapTop - 3.35f, 0.9f));
            var door = Part(go, doorPart);
            if (door) DoorPlateKit.DoubleDoor(ctx, go, door, yaw);
            else Log("gate " + rel + ": no " + doorPart + " part, door left out");
            // the open leaves fold back in front of the posts
            float s = Mathf.Cos(yaw * Mathf.Deg2Rad) >= -0.01f ? -1f : 1f;
            Vector3 front = Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, s * 1.2f);
            StageKit.KeepClear(ctx, center, 2.2f, 2.0f);
            StageKit.KeepClear(ctx, center + front, 1.6f, 1.4f);
            return (go, null);
        }

        public static PuzzleLink Link(GameObject host, PuzzleSensor[] sensors, bool latch, GameObject[] show, GameObject[] hide, Transform[] movers, Vector3 offset, string hint = null, string objective = null)
        {
            var link = host.AddComponent<PuzzleLink>();
            link.sensors = sensors;
            link.latch = latch;
            link.showWhenOn = show ?? new GameObject[0];
            link.hideWhenOn = hide ?? new GameObject[0];
            link.movers = movers ?? new Transform[0];
            link.moveOffset = offset;
            link.onHint = hint;
            link.onObjective = objective;
            var door = host.GetComponent<GateDoor>();
            if (door) door.link = link;
            return link;
        }

        /// <summary>Barrier (pylons + glowing field). The field slides down when its link turns on.</summary>
        public static (GameObject root, Transform field) Barrier(StageContext ctx, string rel, Vector3 center, float yaw)
        {
            var go = Model(ctx, rel, ctx.puzzle, center, yaw, 1f, "Barrier", false);
            var cols = Obj(go.transform, "Pylons", Vector3.zero);
            foreach (var sx in new[] { -1.8f, 1.8f })
                Box(cols, new Vector3(sx, CapTop * 0.5f, 0), new Vector3(0.6f, CapTop, 0.6f));
            Box(cols, new Vector3(0, (3.0f + CapTop) * 0.5f, 0), new Vector3(3.2f, CapTop - 3.0f, 0.6f));
            var field = Part(go, "Barrier_Field");
            var slide = Wrap(field, "FieldSlide");
            BoxFromBounds(field.gameObject, 1f, 2.8f);
            StageKit.KeepClear(ctx, center, 2.3f, 1.2f);
            return (go, slide);
        }

        /// <summary>Barrier built from the separate Shared pylon + field models.</summary>
        public static (GameObject root, Transform field) BarrierParts(StageContext ctx, string pylonRel, string fieldRel, Vector3 center, float yaw)
        {
            var root = Obj(ctx.puzzle, "Barrier", center, yaw);
            foreach (var sx in new[] { -1.8f, 1.8f })
            {
                var p = Model(ctx, pylonRel, root.transform, new Vector3(sx, 0, 0), 0f, 1f, "Pylon");
                Box(p, new Vector3(0, CapTop * 0.5f, 0), new Vector3(0.6f, CapTop, 0.6f));
            }
            var cap = Obj(root.transform, "Cap", Vector3.zero);
            Box(cap, new Vector3(0, (3.0f + CapTop) * 0.5f, 0), new Vector3(3.2f, CapTop - 3.0f, 0.6f));
            var slide = Obj(root.transform, "FieldSlide", Vector3.zero).transform;
            var field = Model(ctx, fieldRel, slide, Vector3.zero, 0f, 1f, "Field", false);
            Box(field, new Vector3(0, 1.4f, 0.02f), new Vector3(3.0f, 2.8f, 0.3f));
            StageKit.KeepClear(ctx, center, 2.3f, 1.2f);
            return (root, slide);
        }

        public static GameObject Portal(StageContext ctx, string rel, Vector3 center, float yaw, GameObject completePanel, bool exit = true)
        {
            var go = Model(ctx, rel, ctx.puzzle, center, yaw, 1f, exit ? "ExitPortal" : "ArrivalPortal", false);
            var surface = Part(go, "Surface") ?? Part(go, rel.Substring(rel.IndexOf('/') + 1) + "_Surface");
            if (surface)
            {
                foreach (var sr in surface.GetComponentsInChildren<MeshRenderer>()) sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var r = surface.GetComponent<MeshRenderer>();
                var pivot = Wrap(surface, "Swirl", r ? r.bounds.center : surface.position);
                var spin = pivot.gameObject.AddComponent<SpinAxis>();
                spin.axis = Vector3.forward; spin.degreesPerSecond = exit ? -70f : -25f;
            }
            var cols = Obj(go.transform, "Frame colliders", Vector3.zero);
            foreach (var sx in new[] { -1.3f, 1.3f })
                Box(cols, new Vector3(sx, 1.75f, 0), new Vector3(0.45f, 3.5f, 0.8f));
            if (exit)
            {
                Box(go, new Vector3(0, 1.3f, 0), new Vector3(2.0f, 2.6f, 1.4f), true);
                go.AddComponent<ExitPortal>().completePanel = completePanel;
            }
            Glow(go, new Vector3(0, 1.6f, -0.8f), exit ? new Color(0.75f, 1f, 0.85f) : new Color(0.9f, 0.95f, 1f), 5f, exit ? 1.6f : 0.7f);
            StageKit.KeepClear(ctx, center, 2.0f, 1.6f);
            Solid(center);
            return go;
        }

        /// <summary>A portal assembled from the separate Frame and Surface models (used as the arrival waygate).</summary>
        public static GameObject PortalParts(StageContext ctx, string frameRel, string surfaceRel, Vector3 center, float yaw)
        {
            var root = Obj(ctx.environment, "ArrivalWaygate", center, yaw);
            var frame = Model(ctx, frameRel, root.transform, Vector3.zero, 0f, 1f, "Frame");
            foreach (var sx in new[] { -1.3f, 1.3f })
                Box(frame, new Vector3(sx, 1.75f, 0), new Vector3(0.45f, 3.5f, 0.8f));
            var surf = Model(ctx, surfaceRel, root.transform, Vector3.zero, 0f, 1f, "Surface", false);
            foreach (var sr in surf.GetComponentsInChildren<MeshRenderer>()) sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var r = surf.GetComponentInChildren<MeshRenderer>();
            var pivot = Wrap(surf.transform, "Swirl", r ? r.bounds.center : surf.transform.position);
            var spin = pivot.gameObject.AddComponent<SpinAxis>();
            spin.axis = Vector3.forward; spin.degreesPerSecond = -25f;
            Glow(root, new Vector3(0, 1.6f, -0.8f), new Color(0.9f, 0.95f, 1f), 4f, 0.6f);
            StageKit.KeepClear(ctx, center, 2.0f, 1.6f);
            Solid(center);
            return root;
        }

        /// <summary>Feather-only updraft from the modeler's vent + wind tubes (tubes turn with SpinAxis).</summary>
        public static GameObject Updraft(StageContext ctx, string rel, Vector3 center, float height)
        {
            var root = Obj(ctx.puzzle, "Updraft", center);
            var model = Model(ctx, rel, root.transform, Vector3.zero, 0f, 1f, "Model", false);
            int i = 0;
            foreach (var t in model.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Wind_Tube", StringComparison.Ordinal)).ToList())
            {
                var spin = t.gameObject.AddComponent<SpinAxis>();
                spin.axis = Vector3.up; spin.degreesPerSecond = 120f + 45f * i * (i % 2 == 0 ? 1 : -1);
                foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                i++;
            }
            var vent = Part(model, "Vent");
            if (vent) Box(vent.gameObject, new Vector3(0, 0.12f, 0), new Vector3(2.2f, 0.24f, 2.2f));
            var zone = Obj(root.transform, "Column", Vector3.zero);
            Box(zone, new Vector3(0, height * 0.5f, 0), new Vector3(1.9f, height, 1.9f), true);
            zone.AddComponent<Updraft>();
            Glow(root, new Vector3(0, 0.9f, 0), new Color(0.6f, 0.95f, 1f), 4f, 1.3f);
            StageKit.KeepClear(ctx, center, 1.5f, 1.5f);
            return root;
        }

        /// <summary>Side wind over the causeway. Streaks drift; the calm version shows while the wind is stopped.</summary>
        public static (GameObject wind, GameObject calm) Wind(StageContext ctx, string rel, string calmRel, Vector3 center, float yaw, Vector3 size, Vector3 localDirection)
        {
            var wind = Obj(ctx.puzzle, "WindStream", center, yaw);
            var model = Model(ctx, rel, wind.transform, Vector3.zero, 0f, 1f, "Model", false);
            int k = 0;
            foreach (var t in model.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Streaks", StringComparison.Ordinal)).ToList())
            {
                var d = t.gameObject.AddComponent<DriftLoop>();
                d.direction = localDirection; d.speed = 2.2f + k * 0.6f; d.distance = 1.4f; d.phase = k * 0.45f;
                foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                k++;
            }
            Box(wind, new Vector3(0, size.y * 0.5f, 0), size, true);
            var ws = wind.AddComponent<WindStream>();
            ws.localDirection = localDirection;

            var calm = Model(ctx, calmRel, ctx.puzzle, center, yaw, 1f, "WindStream_Calm", false);
            int c = 0;
            foreach (var t in calm.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Streaks", StringComparison.Ordinal)).ToList())
            {
                var d = t.gameObject.AddComponent<DriftLoop>();
                d.direction = Vector3.forward; d.speed = 0.4f + c * 0.15f; d.distance = 0.6f; d.phase = c * 0.3f;
                c++;
            }
            calm.SetActive(false);
            return (wind, calm);
        }

        /// <summary>Counterweight lift from the combined model: two platforms (kinematic) on ropes from one frame.</summary>
        public static CounterweightLift Lift(StageContext ctx, string rel, Vector3 center, float yaw, float travel, float requiredDifference)
        {
            var go = Model(ctx, rel, ctx.puzzle, center, yaw, 1f, "CounterweightLift", false);
            var lift = go.AddComponent<CounterweightLift>();
            lift.travel = travel;
            lift.requiredDifference = requiredDifference;
            lift.speed = 1.6f;

            var frame = Part(go, "Frame");
            if (frame)
            {
                // posts only, so riders are never caught on the beam
                var fb = LocalBounds(frame.gameObject, go.transform);
                var cols = Obj(go.transform, "Frame posts", Vector3.zero);
                foreach (var sx in new[] { fb.min.x + 0.18f, fb.max.x - 0.18f })
                    Box(cols, new Vector3(sx, fb.size.y * 0.5f, fb.center.z), new Vector3(0.36f, fb.size.y, 0.4f));
            }

            // the model shows one platform raised; the puzzle starts with both resting at the bottom
            var pl = Part(go, "PlatformLeft"); var pr = Part(go, "PlatformRight");
            var rl = Part(go, "RopesLeft"); var rrp = Part(go, "RopesRight");
            if (pl && pr)
            {
                float low = Mathf.Min(pl.position.y, pr.position.y);
                foreach (var pair in new[] { (pl, rl), (pr, rrp) })
                {
                    float dy = pair.Item1.position.y - low;
                    if (dy <= 0.001f) continue;
                    pair.Item1.position -= Vector3.up * dy;
                    if (pair.Item2) pair.Item2.position -= Vector3.up * dy;
                }
            }

            Rigidbody Platform(string part, string ropePart, out WeightZone zone, out Transform hang)
            {
                var p = Part(go, part);
                var b = LocalBounds(p.gameObject, p);
                var rb = p.gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true; rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.Interpolate;
                Box(p.gameObject, b.center, b.size);
                var z = Obj(p, "RiderZone", Vector3.zero);
                Box(z, new Vector3(b.center.x, b.max.y + 0.7f, b.center.z), new Vector3(b.size.x - 0.15f, 1.4f, b.size.z - 0.15f), true);
                zone = z.AddComponent<WeightZone>();
                hang = null;
                var rope = Part(go, ropePart);
                if (rope && frame)
                {
                    float beamY = go.transform.TransformPoint(new Vector3(0, LocalBounds(frame.gameObject, go.transform).max.y - 0.35f, 0)).y;
                    var rr = rope.GetComponent<MeshRenderer>();
                    Vector3 top = rr ? new Vector3(rr.bounds.center.x, beamY, rr.bounds.center.z) : rope.position;
                    hang = Wrap(rope, ropePart + "_Hang", top);
                }
                Vector3 level = go.transform.localPosition + go.transform.localRotation * b.center;
                StageKit.KeepClear(ctx, level, b.size.x * 0.5f + 0.5f, b.size.z * 0.5f + 0.5f);
                return rb;
            }
            lift.platformA = Platform("PlatformLeft", "RopesLeft", out lift.zoneA, out lift.hangA);
            lift.platformB = Platform("PlatformRight", "RopesRight", out lift.zoneB, out lift.hangB);
            return lift;
        }

        /// <summary>Sky-glass bridge: each tile holds a Feather only (FragileTile).</summary>
        public static GameObject GlassBridge(StageContext ctx, string rel, Vector3 center, float yaw)
        {
            var go = Model(ctx, rel, ctx.puzzle, center, yaw, 1f, "SkyGlass", false);
            foreach (var t in go.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Tile_", StringComparison.Ordinal) && t.GetComponent<MeshFilter>()).ToList())
            {
                var b = LocalBounds(t.gameObject, t);
                var solid = Box(t.gameObject, new Vector3(b.center.x, b.max.y - 0.15f, b.center.z), new Vector3(b.size.x, 0.3f, b.size.z + 0.02f));
                var zone = new GameObject(t.name + "_Zone");
                zone.transform.SetParent(t.parent, false);
                zone.transform.localPosition = t.localPosition;
                zone.transform.localRotation = t.localRotation;
                Box(zone, new Vector3(b.center.x, b.max.y + 0.6f, b.center.z), new Vector3(b.size.x - 0.1f, 1.1f, b.size.z - 0.05f), true);
                zone.AddComponent<WeightZone>();
                var ft = zone.AddComponent<FragileTile>();
                ft.solid = solid;
                ft.visual = t;
            }
            var rails = Obj(go.transform, "Rails (invisible)", Vector3.zero);
            foreach (var sx in new[] { -1.08f, 1.08f })
                Box(rails, new Vector3(sx, 0.7f, 0), new Vector3(0.16f, 1.4f, 5.8f));
            StageKit.KeepClear(ctx, center, 1.3f, 3.6f);
            return go;
        }

        /// <summary>Tall bell frame; counts as pressed while Ember stands under it at Giant size.</summary>
        public static WeightPlate Bell(StageContext ctx, string rel, Vector3 center, float yaw)
        {
            var go = Model(ctx, rel, ctx.puzzle, center, yaw, 1f, "GiantBell", false);
            var cols = Obj(go.transform, "Frame posts", Vector3.zero);
            foreach (var sx in new[] { -1.3f, 1.3f })
                Box(cols, new Vector3(sx, 2.15f, 0), new Vector3(0.45f, 4.3f, 0.45f));
            var bell = Part(go, "Bell");
            if (bell)
            {
                var swing = bell.gameObject.AddComponent<SpinAxis>();
                swing.axis = Vector3.forward; swing.swingDegrees = 7f; swing.swingSpeed = 1.3f;
            }
            var zoneGo = Obj(go.transform, "GiantZone", Vector3.zero);
            Box(zoneGo, new Vector3(0, 1.2f, 0), new Vector3(2.0f, 2.4f, 2.0f), true);
            zoneGo.AddComponent<WeightZone>();
            var wp = zoneGo.AddComponent<WeightPlate>();
            wp.giantOnly = true;
            wp.glow = Glow(go, new Vector3(0, 3.2f, 0), new Color(1f, 0.75f, 0.4f), 4.5f, 1.7f);
            wp.tooLightHint = "The crystal bell hangs way up high... only a Giant could ring it.";
            StageKit.KeepClear(ctx, center, 1.9f, 1.5f);
            Solid(center);
            return wp;
        }

        /// <summary>Crystal pickup: the course HitAndDestroy script breaks the seal and removes the crystal.</summary>
        public static GameObject Crystal(StageContext ctx, string rel, Vector3 center, GameObject seal, Color glow)
        {
            var root = Obj(ctx.puzzle, "Crystal_" + rel.Substring(rel.IndexOf('/') + 1), center);
            var spinner = Obj(root.transform, "Spinner", Vector3.zero);
            Model(ctx, rel, spinner.transform, Vector3.zero, 0f, 1f, "Gem", false);
            SpinWithCourseClip(ctx, spinner);
            Box(root, new Vector3(0, 0.7f, 0), new Vector3(1.2f, 1.4f, 1.2f), true);
            Wire.DestroyTarget(root, "Player", seal);
            Wire.DestroyTarget(root, "Player", root);
            Glow(root, new Vector3(0, 0.7f, 0), glow, 3.5f, 1.6f);
            return root;
        }

        public static GameObject Seal(StageContext ctx, string rel, Transform parent, Vector3 localPos)
        {
            var go = Model(ctx, rel, parent, localPos, 0f, 1f, "RuneSeal", false);
            var rune = Part(go, "Rune");
            if (rune) { var s = rune.gameObject.AddComponent<SpinAxis>(); s.axis = Vector3.forward; s.degreesPerSecond = 30f; }
            return go;
        }

        // ================================================================== dressing
        public enum Col { None, Box, Trunk, Small }

        public static GameObject Decor(StageContext ctx, string rel, Vector3 levelPos, float yaw = 0f, float scale = 1f, Col col = Col.Box, Transform parent = null)
        {
            var go = Model(ctx, rel, parent ? parent : ctx.environment, levelPos, yaw, scale);
            switch (col)
            {
                case Col.Box: BoxFromBounds(go, 0.8f); break;
                case Col.Small: BoxFromBounds(go, 0.6f); break;
                case Col.Trunk: Box(go, new Vector3(0, 1.2f, 0), new Vector3(0.6f, 2.4f, 0.6f)); break;
            }
            if (col != Col.None) Solid(levelPos);
            return go;
        }

        /// <summary>Distant floating islet that bobs gently (no colliders).</summary>
        public static GameObject Islet(StageContext ctx, string rel, Vector3 levelPos, float yaw, float scale)
        {
            var go = Model(ctx, rel, ctx.decor, levelPos, yaw, scale, null, false);
            var bob = go.AddComponent<FloatBob>();
            bob.amplitude = ctx.R(0.18f, 0.35f);
            bob.speed = ctx.R(0.35f, 0.6f);
            return go;
        }

        /// <summary>Paving stones along a line (decor, no colliders; the island collider is the floor).</summary>
        public static void Path(StageContext ctx, string[] rels, Vector3 from, Vector3 to, float spacing = 1.35f, float lift = 0.0f)
        {
            Vector3 d = to - from; d.y = 0;
            float len = d.magnitude;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / spacing));
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            for (int i = 0; i <= n; i++)
            {
                var p = Vector3.Lerp(from, to, i / (float)n);
                p += new Vector3(ctx.R(-0.18f, 0.18f), lift, ctx.R(-0.18f, 0.18f));
                Model(ctx, rels[ctx.rng.Next(rels.Length)], ctx.props, p, yaw + ctx.R(-14f, 14f), ctx.R(0.92f, 1.08f));
            }
            Vector3 mid = (from + to) * 0.5f;
            var rect = Quaternion.Euler(0, yaw, 0);
            // keep scatter off the path (axis-aligned approximation of the strip)
            float hx = Mathf.Abs(d.x) * 0.5f + 0.9f, hz = Mathf.Abs(d.z) * 0.5f + 0.9f;
            StageKit.KeepClear(ctx, mid, hx, hz);
        }

        /// <summary>Ground cover and small props on every walkable island, away from puzzles, paths and props.</summary>
        public static void Scatter(StageContext ctx, string[] rels, int perIsland, float sMin = 0.85f, float sMax = 1.2f, float spacing = 1.1f)
        {
            var placed = new List<Vector3>();
            foreach (var h in islands)
            {
                int done = 0, tries = 0;
                float rMax = h.radius.Max();
                while (done < perIsland && tries++ < perIsland * 40)
                {
                    var p = h.center + new Vector3(ctx.R(-rMax, rMax), 0, ctx.R(-rMax, rMax));
                    if (!h.Inside(p, 0.9f)) continue;
                    if (Blocked(ctx, p)) continue;
                    if (solids.Any(s => Mathf.Abs(s.y - p.y) < 1f && Flat(s - p) < 1.3f)) continue;
                    if (placed.Any(s => Flat(s - p) < spacing)) continue;
                    Model(ctx, rels[ctx.rng.Next(rels.Length)], ctx.foliage, p, ctx.R(0f, 360f), ctx.R(sMin, sMax));
                    placed.Add(p);
                    done++;
                }
            }
        }

        /// <summary>
        /// The modeler's edge clusters (rock / moss / grass groups, ~2.7 x 1.4 m) along each walkable island's rim,
        /// long side following the rim. A spot is used only when the whole footprint is on the island, outside every
        /// kept-clear area (paths, bridges, puzzle pieces), away from props and other clusters, and not under a
        /// higher island. Decor only: no colliders, so they can never block a route. Call last in a stage build.
        /// </summary>
        public static void EdgeClusters(StageContext ctx, string[] rels)
        {
            var taken = new List<Vector3>();
            foreach (var group in new[] { ctx.environment, ctx.props, ctx.ruins, ctx.puzzle })   // not ground-cover foliage
                foreach (Transform t in group)
                    if (t != ctx.foliage && t != ctx.props && t != ctx.ruins) taken.Add(t.localPosition);
            var placed = new List<Vector3>();
            int total = 0;
            foreach (var h in islands)
            {
                float avg = h.radius.Average();
                int want = Mathf.Clamp(Mathf.RoundToInt(avg / 3.2f), 1, 4);
                int done = 0;
                for (int tries = 0; tries < 400 && done < want; tries++)
                {
                    float a = ctx.R(0f, Mathf.PI * 2f);
                    int b = Mathf.FloorToInt(a / (Mathf.PI * 2f) * IslandHandle.Bins) % IslandHandle.Bins;
                    var n = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    var tan = new Vector3(-n.z, 0f, n.x);
                    var p = h.center + n * (h.radius[b] - ctx.R(1.1f, 1.9f));
                    bool ok = true;
                    foreach (var su in new[] { -1.4f, 0f, 1.4f })
                        foreach (var sv in new[] { -0.75f, 0.75f })
                        {
                            var q = p + tan * su + n * sv;
                            if (!h.Inside(q, 0.45f) || Blocked(ctx, q)) ok = false;
                        }
                    if (!ok) continue;
                    if (islands.Any(o => o != h && o.center.y > h.center.y + 0.5f && o.Inside(p, -2.0f))) continue;
                    if (solids.Any(s => Mathf.Abs(s.y - p.y) < 1.5f && Flat(s - p) < 2.4f)) continue;
                    if (taken.Any(s => Mathf.Abs(s.y - p.y) < 1.5f && Flat(s - p) < 2.0f)) continue;
                    if (placed.Any(s => Flat(s - p) < 4.5f)) continue;
                    float yaw = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg + (ctx.rng.Next(2) == 0 ? 0f : 180f);
                    Model(ctx, rels[ctx.rng.Next(rels.Length)], ctx.environment, p, yaw, ctx.R(0.92f, 1.08f), "EdgeCluster");
                    placed.Add(p);
                    done++;
                }
                total += done;
            }
            Log($"Stage {ctx.stage}: placed {total} edge clusters");
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        static bool Blocked(StageContext ctx, Vector3 p)
        {
            foreach (var r in ctx.keepClear)
                if (r.Contains(new Vector2(p.x, p.z))) return true;
            return false;
        }

        public static void Fireflies(StageContext ctx, params Vector3[] levelPoints)
        {
            var root = Obj(ctx.environment, "Fireflies", Vector3.zero);
            for (int i = 0; i < levelPoints.Length; i++)
                Obj(root.transform, $"Fireflies_Anchor_{i + 1:00}", levelPoints[i]);
            root.AddComponent<SanctuaryFireflies>();
        }

        /// <summary>Logs which Biomes models were not placed (so every delivered asset gets used).</summary>
        public static void ReportUnused()
        {
            var all = AssetDatabase.FindAssets("t:Model", new[] { BiomeImport.Folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(p => p.Substring(BiomeImport.Folder.Length + 1).Replace(".fbx", ""))
                .ToList();
            var unused = all.Where(a => !Used.Contains(a)).ToList();
            Log($"Biomes models used so far: {all.Count - unused.Count}/{all.Count}" + (unused.Count > 0 ? " — not in this stage: " + string.Join(", ", unused) : ""));
        }
    }
}
