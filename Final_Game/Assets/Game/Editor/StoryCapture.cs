using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Films the story intro's pictures from the real stages. In Play mode (so costumes, weather and effects are
    /// all live) it walks a shot list: loads the stage, poses Soar and Sink at a puzzle, places a camera, and
    /// renders the view as separate depth layers — far (with the sky), mid, near — plus "element" layers for
    /// things that act on cue (each kid, the seesaw plank, a pressure plate, the gate). Each layer is rendered
    /// over black and over white to pull a clean alpha matte; everything not in the layer still casts its shadows.
    /// Back in Edit mode the layers get a painterly pass (Kuwahara + soft ink edges), are cropped, and saved to
    /// Assets/Game/Art/StoryIntro/Captured with a manifest the builder turns into panels.
    /// "scout" renders one flat preview per shot to Reports/StoryIntro (for choosing cameras).
    /// </summary>
    [InitializeOnLoad]
    public static class StoryCapture
    {
        public const int W = 2048, H = 854;            // 2.4 : 1, wide enough for any screen shape
        public const float FovPad = 10f;              // captured wider than shown, for the camera's drift
        const string RawDir = "Temp/StoryCapture";
        public const string OutDir = AssetIO.Root + "/Art/StoryIntro/Captured";
        public const string ManifestPath = OutDir + "/manifest.json";
        const string ReportDir = "Reports/StoryIntro";
        const string Key = "SkyIsle.StoryCapture";

        // ------------------------------------------------------------------ manifest

        [Serializable] public class LayerInfo
        {
            public string name, file;
            public float depth;
            public int x, y, w, h;                     // crop rect in full-frame pixels (y up)
            public bool far;
        }

        [Serializable] public class PointInfo
        {
            public string name;
            public float x, y, depth;                  // full-frame pixels (y up), view depth in metres
        }

        [Serializable] public class ShotInfo
        {
            public string id;
            public float fov, displayFov, focus;
            public int width = W, height = H;
            public Color sky;
            public List<LayerInfo> layers = new List<LayerInfo>();
            public List<PointInfo> points = new List<PointInfo>();

            public PointInfo Point(string n) => points.Find(p => p.name == n);
            public LayerInfo Layer(string n) => layers.Find(l => l.name == n);
        }

        [Serializable] public class Manifest { public List<ShotInfo> shots = new List<ShotInfo>(); }

        public static Manifest Load()
        {
            if (!File.Exists(ManifestPath)) return null;
            return JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
        }

        // ------------------------------------------------------------------ shots

        class Ctx
        {
            public Camera cam;
            public Transform soar, sink;
            public float baseYaw;
            public float focus, nearSplit, farSplit;
            public readonly Dictionary<string, List<Renderer>> elements = new Dictionary<string, List<Renderer>>();
            public readonly Dictionary<string, Vector3> points = new Dictionary<string, Vector3>();
            public readonly HashSet<Renderer> hidden = new HashSet<Renderer>();

            public void Frame(Vector3 target, float yaw, float pitch, float dist, float fov)
            {
                var rot = Quaternion.Euler(pitch, yaw, 0f);
                cam.transform.SetPositionAndRotation(target - rot * Vector3.forward * dist, rot);
                cam.fieldOfView = fov + FovPad;
                focus = dist;
                nearSplit = dist * 0.55f;
                farSplit = dist * 1.6f;
            }

            public void Element(string name, Transform root, Vector3? pivot = null, Func<Renderer, bool> filter = null)
            {
                if (!root) return;
                var list = root.GetComponentsInChildren<Renderer>().Where(r => r.enabled && (filter == null || filter(r))).ToList();
                if (list.Count == 0) return;
                elements[name] = list;
                points[name] = pivot ?? root.position;
            }

            /// <summary>Hides props (not ground) standing closer to the camera than <paramref name="depth"/>.</summary>
            public void ClearForeground(float depth)
            {
                var o = cam.transform.position; var f = cam.transform.forward;
                var keep = new HashSet<Renderer>(elements.Values.SelectMany(x => x));
                foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled || keep.Contains(r) || r is ParticleSystemRenderer) continue;
                    var b = r.bounds;
                    if (b.size.x > 14f || b.size.z > 14f) continue; // ground
                    var vp = cam.WorldToViewportPoint(b.center);
                    if (Vector3.Dot(b.center - o, f) < depth && vp.z > -2f && vp.x > -0.3f && vp.x < 1.3f && b.max.y > o.y - 3f) hidden.Add(r);
                }
            }

            public void Hide(Transform root)
            {
                if (root) foreach (var r in root.GetComponentsInChildren<Renderer>()) hidden.Add(r);
            }
        }

        class ShotDef
        {
            public string id, scene;
            public float fov;
            public Func<Ctx, bool> setup;
        }

        static readonly ShotDef[] Shots =
        {
            new ShotDef { id = "isles", scene = "Stage1_FloatingForest", fov = 38f, setup = c =>
            {
                c.Hide(c.soar); c.Hide(c.sink);
                var b = LevelBounds();
                float r = Mathf.Max(b.extents.x, b.extents.z);
                c.Frame(b.center + Vector3.up * b.extents.y * 0.1f, c.baseYaw + 25f, 24f, r * 1.9f, 38f);
                var portal = UnityEngine.Object.FindAnyObjectByType<ExitPortal>();
                if (portal) c.points["gate"] = portal.transform.position + Vector3.up * 1.5f;
                return true;
            }},
            new ShotDef { id = "storm", scene = "Stage3_CrystalSanctuary", fov = 38f, setup = c =>
            {
                c.Hide(c.soar); c.Hide(c.sink);
                var orrery = UnityEngine.Object.FindAnyObjectByType<EclipseOrrery>();
                var b = orrery ? BoundsOf(orrery.transform) : LevelBounds();
                float r = Mathf.Max(b.extents.x, b.extents.z, 4f);
                c.Frame(b.center + Vector3.up * 1f, c.baseYaw - 35f, 9f, r * 3.2f, 38f);
                return true;
            }},
            new ShotDef { id = "soar", scene = "Stage1_FloatingForest", fov = 34f, setup = c =>
            {
                c.Hide(c.sink);
                var seesaw = UnityEngine.Object.FindAnyObjectByType<MushroomSeesaw>();
                var portal = UnityEngine.Object.FindAnyObjectByType<ExitPortal>();
                Vector3 spot = seesaw && seesaw.landing ? seesaw.landing.position : portal ? portal.transform.position : LevelBounds().center;
                Vector3 toward = portal ? Flat(portal.transform.position - spot) : Vector3.forward;
                spot += toward.normalized * 2.5f;
                float yaw = c.baseYaw - 20f;
                Place(c.soar, spot, yaw + 180f + 15f);
                c.Frame(Ground(spot) + Vector3.up * 1.1f, yaw, 4f, 5.5f, 34f);
                c.Element("soar", c.soar, Ground(spot));
                return true;
            }},
            new ShotDef { id = "sink", scene = "Stage2_AncientRuins", fov = 34f, setup = c =>
            {
                c.Hide(c.soar);
                var plate = UnityEngine.Object.FindObjectsByType<WeightPlate>(FindObjectsSortMode.InstanceID).FirstOrDefault(p => p.pressTop);
                if (!plate) return false;
                Vector3 spot = plate.pressTop.position;
                float yaw = c.baseYaw + 20f;
                Place(c.sink, spot + Vector3.up * 0.3f, yaw + 180f - 15f);
                Vector3 feet = Ground(spot + Vector3.up * 0.3f);
                c.Frame(feet + Vector3.up * 1.0f, yaw, 7f, 5.8f, 34f);
                c.Element("plate", plate.pressTop, plate.pressTop.position);
                c.Element("sink", c.sink, feet);
                c.ClearForeground(5.8f * 0.85f);
                return true;
            }},
            new ShotDef { id = "seesaw", scene = "Stage1_FloatingForest", fov = 36f, setup = c =>
            {
                var seesaw = UnityEngine.Object.FindAnyObjectByType<MushroomSeesaw>();
                if (!seesaw || !seesaw.plank) return false;
                var plank = seesaw.plank.transform;
                var pb = BoundsOf(plank);
                float half = Mathf.Max(pb.extents.x, pb.extents.z);
                Vector3 launch = plank.position + plank.forward * half * 0.7f;
                Vector3 slam = plank.position - plank.forward * half * 0.7f;
                float side = Vector3.SignedAngle(Vector3.forward, Flat(plank.right), Vector3.up);
                // look across the plank, from whichever side faces the usual game camera
                float yaw = Mathf.Abs(Mathf.DeltaAngle(side, c.baseYaw)) < 90f ? side : side + 180f;
                Place(c.soar, launch + Vector3.up * 0.5f, yaw + 180f);
                Place(c.sink, slam + Vector3.up * 0.5f, yaw + 180f);
                c.Frame(plank.position + Vector3.up * 1.4f, yaw, 8f, half * 2.4f + 4.5f, 36f);
                c.Element("plank", plank, plank.position, r => !r.transform.IsChildOf(c.soar) && !r.transform.IsChildOf(c.sink));
                c.Element("soar", c.soar, Ground(launch + Vector3.up * 0.5f));
                c.Element("sink", c.sink, Ground(slam + Vector3.up * 0.5f));
                if (seesaw.landing) c.points["landing"] = seesaw.landing.position;
                c.points["slam"] = slam;
                return true;
            }},
            new ShotDef { id = "finale", scene = "Stage1_FloatingForest", fov = 38f, setup = c =>
            {
                var portal = UnityEngine.Object.FindAnyObjectByType<ExitPortal>();
                if (!portal) return false;
                var gate = GateRoot(portal.transform);
                var gb = BoundsOf(gate);
                Vector3 g = gb.size.sqrMagnitude > 0.01f ? gb.center : portal.transform.position + Vector3.up * 1.5f;
                // stand the kids in front of the gate, backs to us, looking in
                float yaw = c.baseYaw;
                var fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                var right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                Vector3 stand = new Vector3(g.x, gb.size.sqrMagnitude > 0.01f ? gb.min.y : portal.transform.position.y, g.z) - fwd * 3.2f;
                Debug.Log($"[StoryCapture] finale gate={gate.name} g={g} stand={stand} ground={Ground(stand + Vector3.up * 0.5f)}");
                Place(c.soar, stand - right * 0.9f + Vector3.up * 0.5f, yaw - 8f);
                Place(c.sink, stand + right * 0.9f + Vector3.up * 0.5f, yaw + 8f);
                c.Frame(g + Vector3.up * 0.4f - fwd * 2.5f, yaw, 6f, 9f, 38f);
                c.Element("gate", gate, g);
                c.Element("soar", c.soar, Ground(stand - right * 0.9f + Vector3.up * 0.5f));
                c.Element("sink", c.sink, Ground(stand + right * 0.9f + Vector3.up * 0.5f));
                c.points["gate"] = g;
                return true;
            }},

            // ---------------------------------------------------------------- the ending
            new ShotDef { id = "end_seal", scene = "Stage3_CrystalSanctuary", fov = 36f, setup = c =>
            {
                c.Hide(c.soar); c.Hide(c.sink);
                var orrery = UnityEngine.Object.FindAnyObjectByType<EclipseOrrery>();
                var portal = UnityEngine.Object.FindAnyObjectByType<ExitPortal>();
                if (!orrery) return false;
                Vector3 sun = orrery.sun ? orrery.sun.position : BoundsOf(orrery.transform).max;
                Vector3 gate = portal ? BoundsOf(GateRoot(portal.transform)).center : sun + Vector3.right * 4f;
                Vector3 mid = (sun + gate) * 0.5f;
                float span = Vector3.Distance(sun, gate);
                c.Frame(mid - Vector3.up * 0.6f, c.baseYaw - 35f, 7f, span * 1.5f + 6f, 36f);
                c.points["sun"] = sun;
                c.points["gate"] = gate;
                return true;
            }},
            new ShotDef { id = "end_web", scene = "Stage1_FloatingForest", fov = 40f, setup = c =>
            {
                c.Hide(c.soar); c.Hide(c.sink);
                var b = LevelBounds();
                float r = Mathf.Max(b.extents.x, b.extents.z);
                c.Frame(b.center, c.baseYaw + 25f, 32f, r * 2.3f, 40f);
                var arrival = GameObject.Find("ArrivalWaygate");
                if (arrival) c.points["arrival"] = BoundsOf(arrival.transform).center;
                var portal = UnityEngine.Object.FindAnyObjectByType<ExitPortal>();
                if (portal) c.points["gate"] = BoundsOf(GateRoot(portal.transform)).center;
                return true;
            }},
            new ShotDef { id = "end_bridge", scene = "Stage1_FloatingForest", fov = 36f, setup = c =>
            {
                c.Hide(c.soar); c.Hide(c.sink);
                var vine = UnityEngine.Object.FindAnyObjectByType<VineBridgeGrow>();
                if (!vine || !vine.bridge) return false;
                ForceGrown(vine);
                if (vine.ghost) c.Hide(vine.ghost.transform);
                var bb = BoundsOf(vine.bridge.transform);
                // look across the span, from the side nearer the usual game camera
                Vector3 along = bb.size.x > bb.size.z ? Vector3.right : Vector3.forward;
                float yaw = Vector3.SignedAngle(Vector3.forward, Vector3.Cross(Vector3.up, along), Vector3.up);
                if (Mathf.Abs(Mathf.DeltaAngle(yaw, c.baseYaw)) > 90f) yaw += 180f;
                float len = Mathf.Max(bb.size.x, bb.size.z);
                c.Frame(bb.center + Vector3.up * 0.3f, yaw + 12f, 13f, len * 1.25f + 5f, 36f);
                c.Element("bridge", vine.bridge.transform, bb.center);
                c.ClearForeground((len * 1.25f + 5f) * 0.7f);
                return true;
            }},
            new ShotDef { id = "end_sunset", scene = "Stage1_FloatingForest", fov = 40f, setup = c =>
            {
                var b = LevelBounds();
                // the last island: walk on past the exit gate, away from the rest of the level, to open sky
                var portal = UnityEngine.Object.FindAnyObjectByType<ExitPortal>();
                if (!portal) return false;
                Vector3 start = portal.transform.position;
                var fwd = Flat(start - b.center);
                float yaw = Vector3.SignedAngle(Vector3.forward, fwd, Vector3.up) + 12f;
                fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                var right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                Vector3 edge = start; bool found = false;
                for (float s = 1.5f; s < 40f; s += 0.4f)
                {
                    var p = new Vector3(start.x, b.max.y + 8f, start.z) + fwd * s;
                    if (GroundBelow(p, out var hit)) { edge = hit; found = true; }
                    else if (found && s > 4f) break;
                }
                if (!found) return false;
                Vector3 stand = edge - fwd * 1.1f;
                Place(c.soar, stand - right * 0.55f + Vector3.up * 0.5f, yaw - 6f);
                Place(c.sink, stand + right * 0.55f + Vector3.up * 0.5f, yaw + 6f);
                Vector3 feet = Ground(stand + Vector3.up * 0.5f);
                c.Frame(feet + Vector3.up * 1.5f + fwd * 3f, yaw, 3f, 8.5f, 40f);
                c.Element("soar", c.soar, Ground(stand - right * 0.55f + Vector3.up * 0.5f));
                c.Element("sink", c.sink, Ground(stand + right * 0.55f + Vector3.up * 0.5f));
                c.points["horizon"] = feet + fwd * 60f + Vector3.up * 4f;
                return true;
            }},
        };

        static bool GroundBelow(Vector3 from, out Vector3 point)
        {
            var hits = Physics.RaycastAll(from, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => !IsPlayerCollider(h.collider)).OrderBy(h => h.distance).ToArray();
            point = hits.Length > 0 ? hits[0].point : from;
            return hits.Length > 0;
        }

        /// <summary>Shows the vine bridge fully grown (it normally grows when its switch is hit).</summary>
        static void ForceGrown(VineBridgeGrow vine)
        {
            vine.enabled = false;
            vine.bridge.SetActive(true);
            if (vine.planks != null)
                for (int i = 0; i < vine.planks.Length; i++)
                    if (vine.planks[i]) vine.planks[i].localScale = vine.plankScale != null && i < vine.plankScale.Length ? vine.plankScale[i] : Vector3.one;
            if (vine.posts) vine.posts.localScale = Vector3.one;
            if (vine.unroll) vine.unroll.localScale = Vector3.one;
            if (vine.gapBlockers != null) foreach (var g in vine.gapBlockers) if (g) g.SetActive(false);
        }

        // ------------------------------------------------------------------ scene helpers

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward; }

        static Bounds BoundsOf(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>The playable level: renderers of a sane size (skips sky domes and cloud seas).</summary>
        static Bounds LevelBounds()
        {
            var rs = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                .Where(r => r.enabled && r.bounds.size.magnitude < 120f && !(r is ParticleSystemRenderer)).ToArray();
            var cs = rs.Select(r => r.bounds.center).ToArray();
            // drop far outliers (distant decor) by taking the middle 80 % on each axis
            float Q(Func<Vector3, float> f, float q) { var v = cs.Select(f).OrderBy(x => x).ToArray(); return v[Mathf.Clamp((int)(q * v.Length), 0, v.Length - 1)]; }
            var min = new Vector3(Q(v => v.x, 0.1f), Q(v => v.y, 0.1f), Q(v => v.z, 0.1f));
            var max = new Vector3(Q(v => v.x, 0.9f), Q(v => v.y, 0.9f), Q(v => v.z, 0.9f));
            var b = new Bounds((min + max) * 0.5f, max - min);
            return b;
        }

        /// <summary>The waygate model around an exit trigger: the smallest ancestor with a few renderers.</summary>
        static Transform GateRoot(Transform portal)
        {
            for (var t = portal; t; t = t.parent)
            {
                var b = BoundsOf(t);
                if (b.size.magnitude > 2f && b.size.magnitude < 16f) return t;
                if (b.size.magnitude >= 16f) break;
            }
            // look for a nearby object named like a gate
            var near = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => (t.name.IndexOf("gate", StringComparison.OrdinalIgnoreCase) >= 0 || t.name.IndexOf("portal", StringComparison.OrdinalIgnoreCase) >= 0)
                            && Vector3.Distance(t.position, portal.position) < 6f && BoundsOf(t).size.magnitude is float s && s > 1f && s < 16f)
                .OrderBy(t => Vector3.Distance(t.position, portal.position)).FirstOrDefault();
            return near ? near : portal;
        }

        static bool IsPlayerCollider(Collider c) => c.GetComponentInParent<TravelerMovement>();

        static Vector3 Ground(Vector3 p)
        {
            var hits = Physics.RaycastAll(p + Vector3.up * 6f, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => !IsPlayerCollider(h.collider)).OrderBy(h => h.distance).ToArray();
            return hits.Length > 0 ? hits[0].point : p;
        }

        static void Place(Transform kid, Vector3 p, float yaw)
        {
            if (!kid) return;
            var move = kid.GetComponent<TravelerMovement>();
            if (move) { move.enabled = false; move.Facing = yaw; }
            var carry = kid.GetComponent<PlayerCarry>();
            if (carry) carry.enabled = false;
            var body = kid.GetComponent<Rigidbody>();
            if (body) { body.linearVelocity = Vector3.zero; body.isKinematic = true; }
            kid.SetPositionAndRotation(Ground(p), Quaternion.Euler(0f, yaw, 0f));
            // the walk rig keeps its own world heading (set in LateUpdate); point it the same way now,
            // because the shot renders before the next LateUpdate
            foreach (var keeper in kid.GetComponentsInChildren<TrailKeeper>())
            {
                keeper.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                var f = typeof(TrailKeeper).GetField("heading", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (f != null) f.SetValue(keeper, yaw);
            }
        }

        /// <summary>Hides small props standing between the camera and the posed subjects (trees, pillars).</summary>
        static void ClearView(Ctx c)
        {
            var origin = c.cam.transform.position;
            var keep = new HashSet<Renderer>(c.elements.Values.SelectMany(x => x));
            var all = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && !keep.Contains(r) && !(r is ParticleSystemRenderer)).ToArray();
            foreach (var kv in c.elements)
            {
                var b = kv.Value[0].bounds;
                foreach (var r in kv.Value) b.Encapsulate(r.bounds);
                foreach (var target in new[] { b.center, b.center + Vector3.up * b.extents.y * 0.7f, b.center - Vector3.up * b.extents.y * 0.5f })
                {
                    var dir = target - origin;
                    float len = dir.magnitude;
                    var ray = new Ray(origin, dir / len);
                    foreach (var r in all)
                    {
                        var rb = r.bounds;
                        if (rb.size.magnitude > 9f) continue; // ground, islands: never
                        if (rb.IntersectRay(ray, out float d) && d < len - 0.8f) c.hidden.Add(r);
                    }
                }
            }
        }

        // ------------------------------------------------------------------ run

        static int shotIndex;
        static HashSet<Renderer> currentHidden;
        static double waitUntil;
        static bool scout;
        static Manifest manifest;

        static StoryCapture()
        {
            if (SessionState.GetBool(Key, false)) EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        [MenuItem("Tools/Puzzle Game/Story Intro/Scout story shots (previews)", priority = 90)]
        public static void ScoutMenu() => Run(true);

        [MenuItem("Tools/Puzzle Game/Story Intro/Capture story layers from the stages", priority = 91)]
        public static void CaptureMenu() => Run(false);

        public static void Run(bool scoutOnly, string only = "")
        {
            SessionState.SetString(Key + ".Only", only ?? "");
            if (EditorApplication.isPlaying) { Debug.LogWarning("[StoryCapture] Stop Play mode first."); return; }
            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty && !Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetString(Key + ".Return", active.path);
            SessionState.SetBool(Key + ".Scout", scoutOnly);
            SessionState.SetInt(Key + ".Shot", 0);
            SessionState.SetInt(Key + ".OldMode", (int)GameFlow.Mode);
            GameFlow.Mode = ViewMode.Isometric; // the shot angles start from the isometric camera; restored after
            if (Directory.Exists(RawDir)) Directory.Delete(RawDir, true);
            Directory.CreateDirectory(RawDir);
            Directory.CreateDirectory(ReportDir);
            File.WriteAllText(RawDir + "/manifest.json", JsonUtility.ToJson(new Manifest(), true));
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(Shots[0].scene), OpenSceneMode.Single);
            SessionState.SetBool(Key, true);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            if (manifest == null)
            {
                manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(RawDir + "/manifest.json"));
                shotIndex = SessionState.GetInt(Key + ".Shot", 0);
                scout = SessionState.GetBool(Key + ".Scout", false);
                waitUntil = EditorApplication.timeSinceStartup + 2.5;
            }
            if (EditorApplication.timeSinceStartup < waitUntil) return;

            // a scout pass can be limited to shots whose id starts with a prefix (a full capture always takes all,
            // because it rewrites the manifest)
            string only = scout ? SessionState.GetString(Key + ".Only", "") : "";
            while (only.Length > 0 && shotIndex < Shots.Length && !Shots[shotIndex].id.StartsWith(only)) shotIndex++;
            if (shotIndex >= Shots.Length) { Done(); return; }
            var def = Shots[shotIndex];
            if (SceneManager.GetActiveScene().name != def.scene)
            {
                SceneManager.LoadScene(def.scene);
                waitUntil = EditorApplication.timeSinceStartup + 3.0;
                return;
            }

            try { Shoot(def); }
            catch (Exception e) { Debug.LogError("[StoryCapture] Shot " + def.id + " failed: " + e); }
            shotIndex++;
            SessionState.SetInt(Key + ".Shot", shotIndex);
            File.WriteAllText(RawDir + "/manifest.json", JsonUtility.ToJson(manifest, true));
            // the next shot in the same stage starts from a fresh load, so earlier poses don't leak in
            if (shotIndex < Shots.Length)
            {
                SceneManager.LoadScene(Shots[shotIndex].scene);
                waitUntil = EditorApplication.timeSinceStartup + 3.0;
            }
        }

        static void Done()
        {
            Debug.Log("[StoryCapture] Shots finished: " + manifest.shots.Count);
            EditorApplication.update -= Tick;
            SessionState.SetBool(Key + ".Post", !scout);
            SessionState.SetBool(Key, false);
            manifest = null;
            EditorApplication.ExitPlaymode();
        }

        static void OnPlayMode(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode || SessionState.GetBool(Key, false)) return;
            string back = SessionState.GetString(Key + ".Return", "");
            if (string.IsNullOrEmpty(back)) return;
            SessionState.EraseString(Key + ".Return");
            GameFlow.Mode = (ViewMode)SessionState.GetInt(Key + ".OldMode", 0);
            bool post = SessionState.GetBool(Key + ".Post", false);
            SessionState.SetBool(Key + ".Post", false);
            if (post)
            {
                try { PostProcess(); StoryIntroBuilder.Build(true); }
                catch (Exception e) { Debug.LogError("[StoryCapture] Post-process failed: " + e); }
            }
            if (File.Exists(back)) EditorSceneManager.OpenScene(back);
            if (SessionState.GetBool("SkyIsle.StoryCapture.ThenTest", false))
            {
                SessionState.SetBool("SkyIsle.StoryCapture.ThenTest", false);
                EditorApplication.delayCall += StoryIntroBuilder.RunTest;
            }
        }

        // ------------------------------------------------------------------ one shot

        static void Shoot(ShotDef def)
        {
            var ctx = new Ctx();
            currentHidden = ctx.hidden;
            var main = Camera.main;
            var go = new GameObject("Story Capture Camera");
            var cam = go.AddComponent<Camera>();
            if (main) cam.CopyFrom(main);
            cam.enabled = false;
            cam.orthographic = false;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 3000f;
            cam.cullingMask &= ~(1 << 5); // no UI
            cam.allowMSAA = true;
            ctx.cam = cam;
            ctx.baseYaw = main ? main.transform.eulerAngles.y : 45f;
            foreach (var a in UnityEngine.Object.FindObjectsByType<PlayerAbility>(FindObjectsSortMode.None))
            {
                if (a.kind == AbilityKind.Height) ctx.soar = a.transform;
                else ctx.sink = a.transform;
            }
            Physics.SyncTransforms();
            if (!def.setup(ctx)) { Debug.LogWarning("[StoryCapture] Shot " + def.id + " skipped (target not found)."); UnityEngine.Object.DestroyImmediate(go); return; }
            Physics.SyncTransforms();
            // floating name markers and signs (they face the game camera, so they read mirrored here)
            foreach (var t in UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
                foreach (var r in t.GetComponentsInChildren<Renderer>()) ctx.hidden.Add(r);
            if (ctx.elements.Count > 0) ClearView(ctx);
            cam.aspect = (float)W / H;

            var info = new ShotInfo { id = def.id, fov = cam.fieldOfView, displayFov = def.fov, focus = ctx.focus };
            foreach (var kv in ctx.points)
            {
                var vp = cam.WorldToViewportPoint(kv.Value);
                info.points.Add(new PointInfo { name = kv.Key, x = vp.x * W, y = vp.y * H, depth = vp.z });
            }

            var all = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy && r.gameObject.layer != 5).ToList();
            var terrains = UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None).ToList();
            var saved = all.ToDictionary(r => r, r => (r.shadowCastingMode, r.forceRenderingOff));
            var savedT = terrains.ToDictionary(t => t, t => (t.shadowCastingMode, t.drawHeightmap, t.drawTreesAndFoliage));

            if (scout)
            {
                // one flat picture, everything visible (minus hidden), for picking angles
                Apply(all, terrains, saved, savedT, r => !ctx.hidden.Contains(r), true);
                var tex = Render(cam, true, true);
                File.WriteAllBytes($"{ReportDir}/scout_{def.id}.png", tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                Restore(saved, savedT);
                manifest.shots.Add(info);
                UnityEngine.Object.DestroyImmediate(go);
                return;
            }

            // sort what's left into depth slices
            var elementSet = new HashSet<Renderer>(ctx.elements.Values.SelectMany(x => x));
            var fwd = cam.transform.forward; var origin = cam.transform.position;
            var slices = new Dictionary<string, List<Renderer>> { { "far", new List<Renderer>() }, { "mid", new List<Renderer>() }, { "near", new List<Renderer>() } };
            var sliceDepths = new Dictionary<string, List<float>> { { "far", new List<float>() }, { "mid", new List<float>() }, { "near", new List<float>() } };
            foreach (var r in all)
            {
                if (elementSet.Contains(r) || ctx.hidden.Contains(r)) continue;
                var b = r.bounds;
                float z = Vector3.Dot(b.center - origin, fwd);
                float ext = b.extents.magnitude;
                if (z + ext < 0f) continue; // behind the camera
                string s = z > ctx.farSplit ? "far" : z < ctx.nearSplit && ext < ctx.focus * 0.4f ? "near" : "mid";
                if (s == "far" && z - ext < ctx.farSplit && ext > ctx.focus * 0.5f) s = "mid"; // big ground pieces reaching into the middle
                slices[s].Add(r);
                sliceDepths[s].Add(Mathf.Max(z, 0.5f));
            }

            float Median(List<float> v, float fallback) { if (v.Count == 0) return fallback; v.Sort(); return v[v.Count / 2]; }
            var order = new List<(string name, HashSet<Renderer> set, float depth, bool far, bool terrain)>
            {
                ("far", new HashSet<Renderer>(slices["far"]), Mathf.Max(ctx.farSplit * 1.8f, Median(sliceDepths["far"], ctx.farSplit * 2f)), true, false),
                ("mid", new HashSet<Renderer>(slices["mid"]), Mathf.Clamp(Median(sliceDepths["mid"], ctx.focus), ctx.nearSplit * 1.1f, ctx.farSplit * 0.95f), false, true),
            };
            foreach (var kv in ctx.elements)
            {
                float z = Mathf.Max(0.5f, Vector3.Dot(ctx.points[kv.Key] - origin, fwd));
                order.Add((kv.Key, new HashSet<Renderer>(kv.Value), z, false, false));
            }
            order.Add(("near", new HashSet<Renderer>(slices["near"]), Mathf.Clamp(Median(sliceDepths["near"], ctx.nearSplit * 0.7f), 0.6f, ctx.nearSplit), false, false));

            foreach (var (name, set, depth, far, terrain) in order)
            {
                if (set.Count == 0 && !far && !(terrain && terrains.Count > 0)) continue;
                Apply(all, terrains, saved, savedT, r => set.Contains(r), terrain);
                var black = Render(cam, far, false, Color.black);
                Texture2D white = far ? null : Render(cam, false, false, Color.white);
                var tex = Matte(black, white);
                if (far) info.sky = AverageTop(tex);
                string file = $"{def.id}_{name}.png";
                File.WriteAllBytes($"{RawDir}/{file}", tex.EncodeToPNG());
                foreach (var t in new[] { black, white, tex }) if (t) UnityEngine.Object.DestroyImmediate(t);
                info.layers.Add(new LayerInfo { name = name, file = file, depth = depth, x = 0, y = 0, w = W, h = H, far = far });
            }
            Restore(saved, savedT);
            manifest.shots.Add(info);
            UnityEngine.Object.DestroyImmediate(go);
            Debug.Log($"[StoryCapture] {def.id}: {info.layers.Count} layers");
        }

        static void Apply(List<Renderer> all, List<Terrain> terrains,
                          Dictionary<Renderer, (UnityEngine.Rendering.ShadowCastingMode, bool)> saved,
                          Dictionary<Terrain, (UnityEngine.Rendering.ShadowCastingMode, bool, bool)> savedT,
                          Func<Renderer, bool> visible, bool terrainVisible)
        {
            var hiddenNow = currentHidden;
            foreach (var r in all)
            {
                if (!r) continue;
                var (mode, off) = saved[r];
                if (hiddenNow != null && hiddenNow.Contains(r)) r.forceRenderingOff = true;
                else if (visible(r)) { r.shadowCastingMode = mode; r.forceRenderingOff = off; }
                else if (mode != UnityEngine.Rendering.ShadowCastingMode.Off) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; r.forceRenderingOff = off; }
                else r.forceRenderingOff = true;
            }
            foreach (var t in terrains)
            {
                var (mode, hm, trees) = savedT[t];
                t.shadowCastingMode = terrainVisible ? mode : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                t.drawTreesAndFoliage = terrainVisible && trees;
                t.drawHeightmap = hm;
                if (!terrainVisible && mode == UnityEngine.Rendering.ShadowCastingMode.Off) t.drawHeightmap = false;
            }
        }

        static void Restore(Dictionary<Renderer, (UnityEngine.Rendering.ShadowCastingMode, bool)> saved,
                            Dictionary<Terrain, (UnityEngine.Rendering.ShadowCastingMode, bool, bool)> savedT)
        {
            foreach (var kv in saved) if (kv.Key) { kv.Key.shadowCastingMode = kv.Value.Item1; kv.Key.forceRenderingOff = kv.Value.Item2; }
            foreach (var kv in savedT) if (kv.Key) { kv.Key.shadowCastingMode = kv.Value.Item1; kv.Key.drawHeightmap = kv.Value.Item2; kv.Key.drawTreesAndFoliage = kv.Value.Item3; }
        }

        static Texture2D Render(Camera cam, bool sky, bool opaque, Color clear = default)
        {
            var desc = new RenderTextureDescriptor(W, H, RenderTextureFormat.ARGB32, 24) { msaaSamples = 4, sRGB = QualitySettings.activeColorSpace == ColorSpace.Linear };
            var rt = RenderTexture.GetTemporary(desc);
            var resolved = RenderTexture.GetTemporary(new RenderTextureDescriptor(W, H, RenderTextureFormat.ARGB32, 0) { sRGB = desc.sRGB });
            cam.clearFlags = sky ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(clear.r, clear.g, clear.b, 0f);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            Graphics.Blit(rt, resolved);
            var prev = RenderTexture.active;
            RenderTexture.active = resolved;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply(false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            RenderTexture.ReleaseTemporary(resolved);
            if (opaque)
            {
                var px = tex.GetPixels32();
                for (int i = 0; i < px.Length; i++) px[i].a = 255;
                tex.SetPixels32(px);
                tex.Apply(false);
            }
            return tex;
        }

        /// <summary>Alpha from the difference between the over-black and over-white renders.</summary>
        static Texture2D Matte(Texture2D black, Texture2D white)
        {
            var b = black.GetPixels32();
            var o = new Color32[b.Length];
            if (!white)
            {
                for (int i = 0; i < b.Length; i++) { o[i] = b[i]; o[i].a = 255; }
            }
            else
            {
                var w = white.GetPixels32();
                for (int i = 0; i < b.Length; i++)
                {
                    float d = ((w[i].r - b[i].r) + (w[i].g - b[i].g) + (w[i].b - b[i].b)) / (3f * 255f);
                    float a = Mathf.Clamp01(1f - d);
                    if (a < 0.004f) { o[i] = new Color32(0, 0, 0, 0); continue; }
                    o[i] = new Color32(
                        (byte)Mathf.Clamp(b[i].r / a, 0f, 255f),
                        (byte)Mathf.Clamp(b[i].g / a, 0f, 255f),
                        (byte)Mathf.Clamp(b[i].b / a, 0f, 255f),
                        (byte)(a * 255f));
                }
            }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false, false);
            tex.SetPixels32(o);
            tex.Apply(false);
            return tex;
        }

        static Color AverageTop(Texture2D t)
        {
            var px = t.GetPixels32();
            double r = 0, g = 0, bl = 0; int n = 0;
            for (int y = H - 40; y < H; y++)
                for (int x = 0; x < W; x += 8) { var c = px[y * W + x]; r += c.r; g += c.g; bl += c.b; n++; }
            return n > 0 ? new Color((float)(r / n / 255), (float)(g / n / 255), (float)(bl / n / 255)) : Color.gray;
        }

        // ------------------------------------------------------------------ painterly pass

        static void PostProcess()
        {
            var m = JsonUtility.FromJson<Manifest>(File.ReadAllText(RawDir + "/manifest.json"));
            Directory.CreateDirectory(OutDir);
            foreach (var f in Directory.GetFiles(OutDir, "*.png")) AssetDatabase.DeleteAsset(f.Replace('\\', '/'));
            foreach (var s in m.shots)
                foreach (var l in s.layers)
                {
                    var src = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
                    src.LoadImage(File.ReadAllBytes($"{RawDir}/{l.file}"));
                    var px = src.GetPixels();
                    UnityEngine.Object.DestroyImmediate(src);
                    Painterly(px, W, H, l.far || l.name == "mid" ? 4 : 3);
                    // crop to what's there (the far layer always fills the frame)
                    int x0 = 0, y0 = 0, x1 = W - 1, y1 = H - 1;
                    if (!l.far)
                    {
                        x0 = W; y0 = H; x1 = -1; y1 = -1;
                        for (int y = 0; y < H; y++)
                            for (int x = 0; x < W; x++)
                                if (px[y * W + x].a > 0.01f) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
                        if (x1 < 0) { l.w = 0; continue; }
                        const int pad = 10;
                        x0 = Mathf.Max(0, x0 - pad); y0 = Mathf.Max(0, y0 - pad); x1 = Mathf.Min(W - 1, x1 + pad); y1 = Mathf.Min(H - 1, y1 + pad);
                    }
                    int cw = x1 - x0 + 1, ch = y1 - y0 + 1;
                    var crop = new Color[cw * ch];
                    for (int y = 0; y < ch; y++) Array.Copy(px, (y + y0) * W + x0, crop, y * cw, cw);
                    var tex = new Texture2D(cw, ch, TextureFormat.RGBA32, false, false);
                    tex.SetPixels(crop);
                    tex.Apply(false);
                    File.WriteAllBytes($"{OutDir}/{l.file}", tex.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(tex);
                    l.x = x0; l.y = y0; l.w = cw; l.h = ch;
                }
            foreach (var s in m.shots) s.layers.RemoveAll(l => l.w == 0);
            File.WriteAllText(ManifestPath, JsonUtility.ToJson(m, true));
            AssetDatabase.Refresh();
            foreach (var s in m.shots)
                foreach (var l in s.layers)
                    if (AssetImporter.GetAtPath($"{OutDir}/{l.file}") is TextureImporter ti)
                    {
                        ti.textureType = TextureImporterType.Default;
                        ti.alphaIsTransparency = true;
                        ti.wrapMode = TextureWrapMode.Clamp;
                        ti.mipmapEnabled = true;
                        ti.maxTextureSize = 2048;
                        ti.npotScale = TextureImporterNPOTScale.None;
                        ti.textureCompression = TextureImporterCompression.CompressedHQ;
                        ti.SaveAndReimport();
                    }
            Debug.Log("[StoryCapture] Painted and saved " + m.shots.Sum(s => s.layers.Count) + " layers to " + OutDir);
        }

        /// <summary>
        /// Kuwahara filter (flat, brushy colour patches) on premultiplied colour, then a soft dark line where
        /// the brightness jumps, like an inked storybook illustration.
        /// </summary>
        static void Painterly(Color[] px, int w, int h, int radius)
        {
            int n = w * h;
            var pre = new Color[n];
            for (int i = 0; i < n; i++) { var c = px[i]; pre[i] = new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a); }
            int W1 = w + 1;
            var sr = new double[W1 * (h + 1)]; var sg = new double[sr.Length]; var sb = new double[sr.Length];
            var sa = new double[sr.Length]; var sl = new double[sr.Length]; var sl2 = new double[sr.Length];
            for (int y = 0; y < h; y++)
            {
                double rr = 0, gg = 0, bb = 0, aa = 0, ll = 0, l2 = 0;
                for (int x = 0; x < w; x++)
                {
                    var c = pre[y * w + x];
                    double lum = 0.299 * c.r + 0.587 * c.g + 0.114 * c.b;
                    rr += c.r; gg += c.g; bb += c.b; aa += c.a; ll += lum; l2 += lum * lum;
                    int k = (y + 1) * W1 + x + 1, up = y * W1 + x + 1;
                    sr[k] = sr[up] + rr; sg[k] = sg[up] + gg; sb[k] = sb[up] + bb; sa[k] = sa[up] + aa; sl[k] = sl[up] + ll; sl2[k] = sl2[up] + l2;
                }
            }
            double Box(double[] s, int ax, int ay, int bx, int by) // inclusive pixel rect
                => s[(by + 1) * W1 + bx + 1] - s[ay * W1 + bx + 1] - s[(by + 1) * W1 + ax] + s[ay * W1 + ax];

            var outPx = new Color[n];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    double best = double.MaxValue; Color pick = pre[y * w + x];
                    for (int q = 0; q < 4; q++)
                    {
                        int ax = q % 2 == 0 ? x - radius : x, bx = q % 2 == 0 ? x : x + radius;
                        int ay = q < 2 ? y - radius : y, by = q < 2 ? y : y + radius;
                        ax = Math.Max(0, ax); ay = Math.Max(0, ay); bx = Math.Min(w - 1, bx); by = Math.Min(h - 1, by);
                        double cnt = (bx - ax + 1) * (by - ay + 1);
                        double m = Box(sl, ax, ay, bx, by) / cnt;
                        double v = Box(sl2, ax, ay, bx, by) / cnt - m * m;
                        if (v < best)
                        {
                            best = v;
                            pick = new Color((float)(Box(sr, ax, ay, bx, by) / cnt), (float)(Box(sg, ax, ay, bx, by) / cnt),
                                             (float)(Box(sb, ax, ay, bx, by) / cnt), (float)(Box(sa, ax, ay, bx, by) / cnt));
                        }
                    }
                    outPx[y * w + x] = pick;
                }

            // ink: darken where luminance changes sharply (Sobel), only inside the shape
            for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                {
                    float L(int dx, int dy) { var c = outPx[(y + dy) * w + x + dx]; return 0.299f * c.r + 0.587f * c.g + 0.114f * c.b; }
                    float gx = -L(-1, -1) - 2 * L(-1, 0) - L(-1, 1) + L(1, -1) + 2 * L(1, 0) + L(1, 1);
                    float gy = -L(-1, -1) - 2 * L(0, -1) - L(1, -1) + L(-1, 1) + 2 * L(0, 1) + L(1, 1);
                    float e = Mathf.Clamp01((Mathf.Sqrt(gx * gx + gy * gy) - 0.12f) * 2.2f);
                    var c = outPx[y * w + x];
                    float k = 1f - 0.38f * e;
                    px[y * w + x] = new Color(c.r * k, c.g * k, c.b * k, c.a);
                }
            for (int x = 0; x < w; x++) { px[x] = outPx[x]; px[(h - 1) * w + x] = outPx[(h - 1) * w + x]; }
            for (int y = 0; y < h; y++) { px[y * w] = outPx[y * w]; px[y * w + w - 1] = outPx[y * w + w - 1]; }

            // back to straight alpha, with a touch of warm paper in the colour
            for (int i = 0; i < n; i++)
            {
                var c = px[i];
                if (c.a <= 0.002f) { px[i] = new Color(0f, 0f, 0f, 0f); continue; }
                var s = new Color(Mathf.Clamp01(c.r / c.a), Mathf.Clamp01(c.g / c.a), Mathf.Clamp01(c.b / c.a), c.a);
                px[i] = Color.Lerp(s, new Color(1f, 0.96f, 0.88f, s.a), 0.05f);
            }
        }
    }
}







// .