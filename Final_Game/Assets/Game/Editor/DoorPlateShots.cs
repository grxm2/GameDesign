using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>Close-up renders of the gate doors (closed / swinging / open) and the weight plates.</summary>
    public static class DoorPlateShots
    {
        [MenuItem("Tools/Puzzle Game/Capture Door + Plate Close-ups", priority = 91)]
        public static void Capture()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", "DoorPlate"));
            Directory.CreateDirectory(dir);
            for (int si = 0; si < GameFlow.StageScenes.Length; si++)
            {
                EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[si]), OpenSceneMode.Single);
                DynamicGI.UpdateEnvironment();
                var cam = Camera.main;
                var go = new GameObject("ShotCam");
                var oc = go.AddComponent<Camera>();
                oc.CopyFrom(cam); oc.farClipPlane = 300f;
                go.transform.rotation = cam.transform.rotation;

                foreach (var gd in Object.FindObjectsByType<GateDoor>(FindObjectsSortMode.None))
                {
                    go.transform.position = gd.transform.position + Vector3.up * 1.5f - go.transform.forward * 60f;
                    oc.orthographicSize = 4.2f;
                    foreach (var a in new[] { 0f, 35f, 70f, 100f })
                    {
                        gd.leftLeaf.localRotation = Quaternion.Euler(0, gd.leftSign * a, 0);
                        gd.rightLeaf.localRotation = Quaternion.Euler(0, gd.rightSign * a, 0);
                        Render(oc, Path.Combine(dir, "Stage" + (si + 1) + "_Door_" + (int)a + ".png"));
                    }
                }
                int pi = 0;
                foreach (var pb in Object.FindObjectsByType<PlateBeacon>(FindObjectsSortMode.None))
                {
                    go.transform.position = pb.transform.position + Vector3.up * 0.8f - go.transform.forward * 60f;
                    oc.orthographicSize = 3.2f;
                    Render(oc, Path.Combine(dir, "Stage" + (si + 1) + "_Plate_" + (pi++) + ".png"));
                }
                Object.DestroyImmediate(go);
            }
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[0]), OpenSceneMode.Single);
            Debug.Log("[DoorPlate] close-ups in " + dir);
        }


        [MenuItem("Tools/Puzzle Game/Capture Vine Bridge Grow", priority = 92)]
        public static void CaptureVine()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", "DoorPlate"));
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[0]), OpenSceneMode.Single);
            DynamicGI.UpdateEnvironment();
            var g = Object.FindFirstObjectByType<VineBridgeGrow>();
            var cam = Camera.main;
            var go = new GameObject("ShotCam");
            var oc = go.AddComponent<Camera>();
            oc.CopyFrom(cam); oc.farClipPlane = 300f;
            go.transform.rotation = cam.transform.rotation;
            Vector3 mid = (g.switchPoint.position + g.bridge.transform.position) * 0.5f;
            go.transform.position = mid + Vector3.up * 1f - go.transform.forward * 60f;
            oc.orthographicSize = 7.5f;
            // idle: ghost + seed trail
            Render(oc, Path.Combine(dir, "Vine_0_idle.png"));
            // mid grow: about half the planks in, vines half unrolled
            g.bridge.SetActive(true);
            for (int i = 0; i < g.planks.Length; i++) g.planks[i].localScale = i < g.planks.Length / 2 ? g.plankScale[i] : Vector3.zero;
            if (g.posts) g.posts.localScale = Vector3.one;
            if (g.unroll) g.unroll.localScale = new Vector3(1f, 0.7f, 0.5f);
            Render(oc, Path.Combine(dir, "Vine_1_growing.png"));
            for (int i = 0; i < g.planks.Length; i++) g.planks[i].localScale = g.plankScale[i];
            if (g.unroll) g.unroll.localScale = Vector3.one;
            if (g.ghost) g.ghost.SetActive(false);
            Render(oc, Path.Combine(dir, "Vine_2_grown.png"));
            Object.DestroyImmediate(go);
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[0]), OpenSceneMode.Single);
            Debug.Log("[DoorPlate] vine shots in " + dir);
        }


        [MenuItem("Tools/Puzzle Game/Capture Vine Ghost Bloom Test", priority = 93)]
        public static void CaptureGhostTest()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", "DoorPlate"));
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[0]), OpenSceneMode.Single);
            DynamicGI.UpdateEnvironment();
            var g = Object.FindFirstObjectByType<VineBridgeGrow>();
            var cam = Camera.main;   // real game camera, with the CozyGrade bloom on it
            var keepPos = cam.transform.position; float keepSize = cam.orthographicSize;
            cam.transform.position = g.bridge.transform.position + Vector3.up * 1f - cam.transform.forward * 60f;
            cam.orthographicSize = 7f;
            Render(cam, Path.Combine(dir, "Ghost_on.png"));
            g.ghost.SetActive(false);
            Render(cam, Path.Combine(dir, "Ghost_off.png"));
            g.ghost.SetActive(true);
            foreach (var r in g.trailDots) r.enabled = false;
            Render(cam, Path.Combine(dir, "Ghost_on_noTrail.png"));
            cam.transform.position = keepPos; cam.orthographicSize = keepSize;
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[0]), OpenSceneMode.Single);
            Debug.Log("[DoorPlate] ghost bloom test in " + dir);
        }


        [MenuItem("Tools/Puzzle Game/Capture Cloud Drift Check", priority = 94)]
        public static void CaptureCloudDrift()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", "DoorPlate"));
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[0]), OpenSceneMode.Single);
            DynamicGI.UpdateEnvironment();
            var g = Object.FindFirstObjectByType<VineBridgeGrow>();
            var cam = Camera.main;
            cam.transform.position = g.bridge.transform.position + Vector3.up * 1f - cam.transform.forward * 60f;
            cam.orthographicSize = 9f;
            var drifts = Object.FindObjectsByType<CloudDrift>(FindObjectsSortMode.None);
            var bases = new System.Collections.Generic.Dictionary<Transform, Vector3>();
            foreach (var d in drifts) foreach (Transform c in d.transform) bases[c] = c.localPosition;
            foreach (var T in new[] { 0f, 40f, 80f, 120f, 160f, 200f })
            {
                foreach (var d in drifts)
                {
                    int i = 0; float width = d.maxX - d.minX;
                    foreach (Transform c in d.transform)
                    {
                        float speed = 0.7f + 0.6f * Mathf.Repeat(i * 0.618f, 1f);
                        Vector3 p = bases[c] + d.wind * (T * speed);
                        p.x = d.minX + Mathf.Repeat(p.x - d.minX, width);
                        c.localPosition = p; i++;
                    }
                }
                Render(cam, Path.Combine(dir, "Clouds_t" + (int)T + ".png"));
            }
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[0]), OpenSceneMode.Single);
            Debug.Log("[DoorPlate] cloud drift check in " + dir);
        }

        [MenuItem("Tools/Puzzle Game/Capture Summit Step", priority = 96)]
        public static void CaptureSummitStep()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", "DoorPlate"));
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[0]), OpenSceneMode.Single);
            DynamicGI.UpdateEnvironment();
            var step = GameObject.Find("SummitStep_Rock");
            var cam = Camera.main;
            var b = new Bounds(step.transform.position, Vector3.zero);
            foreach (var r in step.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            Debug.Log("[DoorPlate] summit step bounds " + b + " renderers " + step.GetComponentsInChildren<Renderer>().Length);
            foreach (var r in step.GetComponentsInChildren<Renderer>())
                Debug.Log("[DoorPlate]   " + r.name + " mats: " + string.Join(",", System.Array.ConvertAll(r.sharedMaterials, m => m ? m.name + "/" + m.shader.name + "/q" + m.renderQueue : "null")));
            var rot = cam.transform.rotation;
            cam.transform.position = b.center - cam.transform.forward * 60f;
            cam.orthographicSize = 3.2f;
            Render(cam, Path.Combine(dir, "Step_game.png"));
            cam.transform.rotation = Quaternion.Euler(20f, 35f, 0f);
            cam.transform.position = b.center - cam.transform.forward * 60f;
            Render(cam, Path.Combine(dir, "Step_side.png"));
            cam.transform.rotation = rot;
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[0]), OpenSceneMode.Single);
        }

        // Play-mode helpers for checking the vine bridge in the real game camera.
        [MenuItem("Tools/Puzzle Game/Debug/Move Players To Vine Bridge", priority = 200)]
        public static void DebugMovePlayers()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Enter Play mode first."); return; }
            var g = Object.FindFirstObjectByType<VineBridgeGrow>();
            if (!g || g.trailDots.Length == 0) return;
            Vector3 at = g.trailDots[g.trailDots.Length - 1].transform.position + Vector3.up * 1.2f;
            int i = 0;
            foreach (var a in Object.FindObjectsByType<PlayerAbility>(FindObjectsSortMode.None))
            {
                var rb = a.GetComponentInParent<Rigidbody>();
                var p = at + new Vector3(1.2f * i++, 0f, 0f);
                if (rb) { rb.position = p; rb.linearVelocity = Vector3.zero; }
                a.transform.root.position = p;
            }
        }

        [MenuItem("Tools/Puzzle Game/Debug/Grow Vine Bridge", priority = 201)]
        public static void DebugGrowVine()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Enter Play mode first."); return; }
            var g = Object.FindFirstObjectByType<VineBridgeGrow>();
            if (g && g.bridge) g.bridge.SetActive(true);
        }

        [MenuItem("Tools/Puzzle Game/Debug/Move Players To Wind Vent", priority = 202)]
        public static void DebugMoveToVent()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Enter Play mode first."); return; }
            var w = Object.FindFirstObjectByType<UpdraftWake>();
            if (!w || !w.vent) return;
            int i = 0;
            foreach (var a in Object.FindObjectsByType<PlayerAbility>(FindObjectsSortMode.None))
            {
                var p = w.vent.position + new Vector3(2.2f + 1.2f * i++, 1f, -1.2f);
                var rb = a.GetComponentInParent<Rigidbody>();
                if (rb) { rb.position = p; rb.linearVelocity = Vector3.zero; }
                a.transform.root.position = p;
            }
        }

        [MenuItem("Tools/Puzzle Game/Debug/Wake Wind", priority = 203)]
        public static void DebugWakeWind()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Enter Play mode first."); return; }
            var w = Object.FindFirstObjectByType<UpdraftWake>();
            if (w && w.updraft) w.updraft.SetActive(true);
        }

        [MenuItem("Tools/Puzzle Game/Debug/Show Stage Clear", priority = 204)]
        public static void DebugShowClear()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Enter Play mode first."); return; }
            var hud = GameHUD.Instance;
            if (hud && hud.stageCompletePanel) hud.stageCompletePanel.SetActive(true);
        }

        [MenuItem("Tools/Puzzle Game/Debug/Show Loading Screen", priority = 205)]
        public static void DebugShowLoading()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Enter Play mode first."); return; }
            LoadingScreen.Load(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, "Stage 1", "Floating Forest", 8f);
        }

        [MenuItem("Tools/Puzzle Game/Capture Reveal Cues", priority = 97)]
        public static void CaptureRevealCues()
        {
            var main = Camera.main;
            if (!main) return;
            Directory.CreateDirectory("Reports/Stage2");
            var go = new GameObject("CueCam");
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.CopyFrom(main);
                cam.orthographic = true;
                foreach (var cue in Object.FindObjectsByType<RevealCue>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var b = new Bounds(cue.marker.position, Vector3.one);
                    foreach (var r in cue.GetComponentsInChildren<Renderer>(true)) b.Encapsulate(r.bounds);
                    cam.orthographicSize = Mathf.Clamp(b.extents.magnitude * 0.75f, 4f, 9f);
                    go.transform.rotation = main.transform.rotation;
                    go.transform.position = b.center - go.transform.forward * 60f;
                    Render(cam, "Reports/Stage2/" + cue.name + ".png");
                }
                // overview from the game camera
                Render(main, "Reports/Stage2/Overview.png");
            }
            finally { Object.DestroyImmediate(go); }
            Debug.Log("[Shots] Reveal cues captured to Reports/Stage2");
        }

        [MenuItem("Tools/Puzzle Game/Debug/Probe Stage 2 Switch Area", priority = 206)]
        public static void ProbeSunstone()
        {
            var sw = GameObject.Find("Switch_Sunstone stair");
            var sb = new System.Text.StringBuilder();
            if (!sw) { Debug.LogWarning("no switch"); return; }
            Physics.SyncTransforms();
            var wps = new[] { "WP_TerraceMid", "WP_RampSwitch", "WP_TerraceA", "WP_TerraceB" };
            foreach (var n in wps) { var w = GameObject.Find(n); if (w) sb.AppendLine(n + " " + w.transform.position); }
            sb.AppendLine("switch " + sw.transform.position);
            var mid = GameObject.Find("WP_TerraceMid");
            Vector3 a = mid ? mid.transform.position : sw.transform.position, b = sw.transform.position;
            for (int i = 0; i <= 20; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / 20f) + Vector3.up * 0.9f;
                foreach (var c in Physics.OverlapSphere(p, 0.6f, ~0, QueryTriggerInteraction.Collide))
                    if (!c.transform.IsChildOf(GameObject.Find("Islands").transform))
                        sb.AppendLine($"t={i / 20f:0.00} {c.name} trigger={c.isTrigger} path={TPath(c.transform)}");
            }
            File.WriteAllText("Reports/Stage2/Probe.txt", sb.ToString());
            Debug.Log("[Probe] written");
        }

        [MenuItem("Tools/Puzzle Game/Debug/Put Tide On Sunstone Switch", priority = 207)]
        public static void DebugTideOnSwitch()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Enter Play mode first."); return; }
            var sw = GameObject.Find("Switch_Sunstone stair");
            PlayerAbility tide = null;
            foreach (var a in Object.FindObjectsByType<PlayerAbility>(FindObjectsSortMode.None)) if (a.kind == AbilityKind.Weight) tide = a;
            var rb = tide.GetComponent<Rigidbody>();
            rb.position = sw.transform.position + Vector3.up * 0.4f; tide.transform.position = rb.position;
            double until = EditorApplication.timeSinceStartup + 4;
            var plate = sw.GetComponentInChildren<WeightPlate>();
            var stair = Object.FindFirstObjectByType<SunstoneStair>();
            EditorApplication.CallbackFunction cb = null;
            cb = () =>
            {
                if (EditorApplication.timeSinceStartup < until) return;
                EditorApplication.update -= cb;
                var sb = new System.Text.StringBuilder();
                sb.AppendLine($"tide {tide.transform.position} level {tide.level} switch {sw.transform.position}");
                sb.AppendLine($"plate active {plate.Active} weight {plate.CurrentWeight}");
                var link = stair.GetComponent<PuzzleLink>();
                sb.AppendLine($"link on {link.IsOn} sensors {link.sensors.Length} first {(link.sensors.Length > 0 && link.sensors[0] ? TPath(link.sensors[0].transform) : "null")} walkable {stair.IsWalkable}");
                foreach (var cue in Object.FindObjectsByType<RevealCue>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    sb.AppendLine($"cue {cue.name} active {cue.gameObject.activeInHierarchy}");
                File.WriteAllText("Reports/Stage2/Probe2.txt", sb.ToString());
            };
            EditorApplication.update += cb;
        }

        static string TPath(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }

        [MenuItem("Tools/Puzzle Game/Debug/Capture Sunwood Stair", priority = 208)]
        public static void CaptureSunwoodStair()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Enter Play mode first."); return; }
            var main = Camera.main;
            var stair = Object.FindFirstObjectByType<SunstoneStair>();
            if (!main || !stair) return;
            Directory.CreateDirectory("Reports/Stage2");
            Vector3 lo = stair.transform.TransformPoint(stair.start), hi = stair.transform.TransformPoint(stair.landing);
            Vector3 center = (lo + hi) * 0.5f + Vector3.up * 0.6f + Vector3.right * 1.2f;
            void Shot(string name, float size, Vector3 at)
            {
                var go = new GameObject("StairCam");
                try
                {
                    var cam = go.AddComponent<Camera>();
                    cam.CopyFrom(main);
                    cam.orthographic = true;
                    cam.orthographicSize = size;
                    go.transform.rotation = main.transform.rotation;
                    go.transform.position = at - go.transform.forward * 60f;
                    Render(cam, "Reports/Stage2/" + name + ".png");
                }
                finally { Object.DestroyImmediate(go); }
            }
            Shot("Stair_0_dormant", 5.2f, center);
            stair.Assemble();
            foreach (var cue in Object.FindObjectsByType<RevealCue>(FindObjectsSortMode.None))
                if (cue.name.Contains("Sunstone")) cue.gameObject.SetActive(false);   // the switch would fade it in play
            double t0 = EditorApplication.timeSinceStartup;
            var plan = new System.Collections.Generic.List<(double at, string name, float size, Vector3 c)>
            {
                (0.9, "Stair_1_build", 5.2f, center), (1.35, "Stair_2_build", 5.2f, center), (1.8, "Stair_3_build", 5.2f, center),
                (2.6, "Stair_4_lanterns", 5.2f, center), (5.0, "Stair_5_built", 5.2f, center),
                (5.3, "Stair_6_top", 2.6f, hi + Vector3.up * 1.3f), (5.6, "Stair_7_foot", 2.6f, lo + Vector3.up * 1.3f),
            };
            EditorApplication.CallbackFunction cb = null;
            cb = () =>
            {
                if (!Application.isPlaying) { EditorApplication.update -= cb; return; }
                double now = EditorApplication.timeSinceStartup - t0;
                while (plan.Count > 0 && now >= plan[0].at)
                {
                    var p = plan[0]; plan.RemoveAt(0);
                    Shot(p.name, p.size, p.c);
                }
                if (plan.Count == 0) { EditorApplication.update -= cb; Debug.Log("[Shots] Sunwood stair captured"); }
            };
            EditorApplication.update += cb;
        }

        [MenuItem("Tools/Puzzle Game/Debug/Dump SkyGlass", priority = 209)]
        public static void DumpSkyGlass()
        {
            var root = GameObject.Find("SkyGlass");
            var sb = new System.Text.StringBuilder();
            if (!root) { sb.AppendLine("no SkyGlass"); }
            else
            {
                sb.AppendLine($"root pos {root.transform.position} rot {root.transform.eulerAngles} scale {root.transform.lossyScale} active {root.activeSelf}");
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    var mr = t.GetComponent<MeshRenderer>(); var mf = t.GetComponent<MeshFilter>();
                    string info = "";
                    if (mf && mf.sharedMesh) info += $" mesh {mf.sharedMesh.name} bounds {mf.sharedMesh.bounds.center} {mf.sharedMesh.bounds.size}";
                    if (mr) foreach (var m in mr.sharedMaterials) info += $" mat {(m ? m.name + "/" + m.shader.name : "null")}";
                    foreach (var c in t.GetComponents<Collider>()) info += $" col {c.GetType().Name} trig {c.isTrigger}";
                    sb.AppendLine($"{TPath(t)} lp {t.localPosition} lr {t.localEulerAngles} ls {t.localScale}{info}");
                }
            }
            Directory.CreateDirectory("Reports/Stage2");
            File.WriteAllText("Reports/Stage2/SkyGlassDump.txt", sb.ToString());
        }

        [MenuItem("Tools/Puzzle Game/Debug/Capture Sky-glass", priority = 210)]
        public static void CaptureSkyGlass()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Enter Play mode first."); return; }
            var main = Camera.main;
            var reveal = Object.FindFirstObjectByType<SkyGlassReveal>(FindObjectsInactive.Include);
            if (!main || !reveal) return;
            Directory.CreateDirectory("Reports/Stage2");
            Vector3 center = reveal.transform.position + Vector3.up * 0.4f;
            PlayerAbility tide = null, ember = null;
            foreach (var a in Object.FindObjectsByType<PlayerAbility>(FindObjectsSortMode.None))
                if (a.kind == AbilityKind.Weight) tide = a; else ember = a;
            void Shot(string name, float size, Vector3 at)
            {
                var go = new GameObject("GlassCam");
                try
                {
                    var cam = go.AddComponent<Camera>();
                    cam.CopyFrom(main);
                    cam.orthographic = true;
                    cam.orthographicSize = size;
                    go.transform.rotation = main.transform.rotation;
                    go.transform.position = at - go.transform.forward * 60f;
                    Render(cam, "Reports/Stage2/" + name + ".png");
                }
                finally { Object.DestroyImmediate(go); }
            }
            void Place(PlayerAbility who, float z)
            {
                if (!who) return;
                var rb = who.GetComponent<Rigidbody>();
                Vector3 p = reveal.transform.TransformPoint(new Vector3(0.2f, 0.25f, z));
                rb.position = p; who.transform.position = p; rb.linearVelocity = Vector3.zero;
            }
            Shot("Glass_0_dormant", 4.6f, center);
            foreach (var cue in Object.FindObjectsByType<RevealCue>(FindObjectsSortMode.None))
                if (cue.name.Contains("SkyGlass")) cue.gameObject.SetActive(false);
            reveal.gameObject.SetActive(true);
            double t0 = EditorApplication.timeSinceStartup;
            var plan = new System.Collections.Generic.List<(double at, System.Action act)>
            {
                (0.35, () => Shot("Glass_1_beam", 4.6f, center)),
                (0.95, () => Shot("Glass_2_build", 4.6f, center)),
                (1.35, () => Shot("Glass_3_build", 4.6f, center)),
                (1.8, () => Shot("Glass_4_build", 4.6f, center)),
                (3.2, () => Shot("Glass_5_built", 4.6f, center)),
                (3.4, () => reveal.Showcase(0f)),
                (3.62, () => Shot("Glass_6_steps", 3.2f, center)),
                (4.2, () => reveal.Showcase(1f)),
                (4.3, () => Shot("Glass_7_stress", 3.2f, center)),
                (4.4, () => reveal.Showcase(2f)),
                (4.62, () => Shot("Glass_8_shatter", 3.2f, center)),
            };
            EditorApplication.CallbackFunction cb = null;
            cb = () =>
            {
                if (!Application.isPlaying) { EditorApplication.update -= cb; return; }
                double now = EditorApplication.timeSinceStartup - t0;
                while (plan.Count > 0 && now >= plan[0].at) { var p = plan[0]; plan.RemoveAt(0); p.act(); }
                if (plan.Count == 0) { EditorApplication.update -= cb; Debug.Log("[Shots] Sky-glass captured"); }
            };
            EditorApplication.update += cb;
        }

        [MenuItem("Tools/Puzzle Game/Debug/Dump Sunrail", priority = 211)]
        public static void DumpSunrail()
        {
            var w = Object.FindFirstObjectByType<SunsealWaygate>(FindObjectsInactive.Include);
            var sb = new System.Text.StringBuilder();
            if (!w) sb.AppendLine("no SunsealWaygate");
            else
            {
                var t = w.transform;
                sb.AppendLine($"root {t.position} rot {t.eulerAngles} scale {t.lossyScale}");
                sb.AppendLine($"railHead {t.TransformPoint(w.railHead)} junction {t.TransformPoint(w.junction)} socket {t.TransformPoint(w.socket)}");
                sb.AppendLine($"deck {w.deck.position} travel {w.deckTravel} seed {w.seed.position} guide {w.guide.position} rot {w.guide.eulerAngles} exit {w.guideExit.eulerAngles}");
                sb.AppendLine($"tidePad {w.tidePad.transform.position} emberPad {w.emberPad.transform.position} portal {w.portalSurface.position}");
                foreach (var r in w.GetComponentsInChildren<Renderer>(true))
                    sb.AppendLine($"{r.name} @ {r.bounds.center} size {r.bounds.size}");
                foreach (var c in w.GetComponentsInChildren<Collider>(true))
                    sb.AppendLine($"COL {c.name} {c.GetType().Name} trig {c.isTrigger} @ {c.bounds.center} size {c.bounds.size}");
            }
            Directory.CreateDirectory("Reports/Stage2");
            File.WriteAllText("Reports/Stage2/SunrailDump.txt", sb.ToString());
        }

        [MenuItem("Tools/Puzzle Game/Debug/Capture Sunrail Overview", priority = 212)]
        public static void CaptureSunrailOverview()
        {
            var w = Object.FindFirstObjectByType<SunsealWaygate>(FindObjectsInactive.Include);
            var main = Camera.main ? Camera.main : Object.FindFirstObjectByType<Camera>();
            if (!w || !main) return;
            Directory.CreateDirectory("Reports/Stage2");
            Vector3 c = (w.transform.TransformPoint(w.junction) + w.deck.position) * 0.5f;
            var go = new GameObject("RailCam");
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.CopyFrom(main);
                cam.orthographic = true;
                cam.orthographicSize = 6.5f;
                go.transform.rotation = main.transform.rotation;
                go.transform.position = c - go.transform.forward * 60f;
                Render(cam, "Reports/Stage2/Rail_iso.png");
                go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                go.transform.position = c + Vector3.up * 60f;
                Render(cam, "Reports/Stage2/Rail_top.png");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [MenuItem("Tools/Puzzle Game/Debug/Capture Sun Seed Relay", priority = 213)]
        public static void CaptureSunSeed()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Enter Play mode first."); return; }
            var main = Camera.main;
            var w = Object.FindFirstObjectByType<SunsealWaygate>();
            if (!main || !w) return;
            Directory.CreateDirectory("Reports/Stage2");
            w.ignorePassage = true;
            Vector3 center = (w.transform.TransformPoint(w.junction) + w.deck.position) * 0.5f + Vector3.down * 0.4f;
            void Shot(string name)
            {
                var go = new GameObject("SeedCam");
                try
                {
                    var cam = go.AddComponent<Camera>();
                    cam.CopyFrom(main);
                    cam.orthographic = true;
                    cam.orthographicSize = 5.2f;
                    go.transform.rotation = main.transform.rotation;
                    go.transform.position = center - go.transform.forward * 60f;
                    Render(cam, "Reports/Stage2/" + name + ".png");
                }
                finally { Object.DestroyImmediate(go); }
            }
            var trace = new System.Text.StringBuilder();
            double t0 = EditorApplication.timeSinceStartup;
            var plan = new System.Collections.Generic.List<(double at, System.Action act)>
            {
                (0.3, () => Shot("Seed_0_idle")),
                (0.4, () => w.ForceRelease()),
                (0.85, () => Shot("Seed_1_lowering")),
                (1.5, () => Shot("Seed_2_tip")),
                (2.3, () => Shot("Seed_3_ramp")),
                (3.1, () => Shot("Seed_4_ramp")),
                (6.5, () => Shot("Seed_5_waiting")),
                (6.6, () => w.ForceTurn()),
                (6.95, () => Shot("Seed_6_turn")),
                (7.6, () => Shot("Seed_7_flick")),
                (8.3, () => Shot("Seed_8_cup")),
                (9.8, () => Shot("Seed_9_open")),
            };
            EditorApplication.CallbackFunction cb = null;
            cb = () =>
            {
                if (!Application.isPlaying) { EditorApplication.update -= cb; return; }
                double now = EditorApplication.timeSinceStartup - t0;
                trace.AppendLine($"{now:0.000} seed {w.seed.position} deck {w.deck.position.y:0.000} rel {w.Released} wait {w.IsWaitingAtJunction} guide {w.GuideReady} reveal {w.IsRevealing} open {w.IsOpen}");
                while (plan.Count > 0 && now >= plan[0].at) { var p = plan[0]; plan.RemoveAt(0); p.act(); }
                if (plan.Count == 0)
                {
                    EditorApplication.update -= cb;
                    File.WriteAllText("Reports/Stage2/SunSeedTrace.txt", trace.ToString());
                    Debug.Log("[Shots] Sun seed relay captured");
                }
            };
            EditorApplication.update += cb;
        }

        [MenuItem("Tools/Puzzle Game/Debug/Dump Stage 3 Bridges", priority = 214)]
        public static void DumpStage3Bridges()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var root in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (root.name != "ShadeBridge" && root.name != "LightBridge" && root.name != "MoonLedge" && root.name != "BeamReceiver") continue;
                sb.AppendLine($"=== {TPath(root)} pos {root.position} rot {root.eulerAngles} active {root.gameObject.activeInHierarchy}");
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    var mr = t.GetComponent<MeshRenderer>(); var mf = t.GetComponent<MeshFilter>();
                    string info = "";
                    if (mf && mf.sharedMesh) info += $" mesh {mf.sharedMesh.name} b {mf.sharedMesh.bounds.center} {mf.sharedMesh.bounds.size}";
                    if (mr) foreach (var m in mr.sharedMaterials) info += $" mat {(m ? m.name + "/" + m.shader.name + (m.HasProperty("_Color") ? " " + m.color : "") : "null")}";
                    foreach (var c in t.GetComponents<Collider>()) info += $" col {c.GetType().Name} trig {c.isTrigger} en {c.enabled}";
                    foreach (var c in t.GetComponents<MonoBehaviour>()) info += $" [{c.GetType().Name}]";
                    sb.AppendLine($"{TPath(t)} lp {t.localPosition} lr {t.localEulerAngles} ls {t.localScale} act {t.gameObject.activeSelf}{info}");
                }
            }
            Directory.CreateDirectory("Reports/Stage3");
            File.WriteAllText("Reports/Stage3/BridgesDump.txt", sb.ToString());
        }

        [MenuItem("Tools/Puzzle Game/Debug/Capture Stage 3 Bridges", priority = 215)]
        public static void CaptureStage3Bridges()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Enter Play mode first."); return; }
            var main = Camera.main;
            var shade = Object.FindFirstObjectByType<ShadeBridge>();
            Transform ledge = null, lightRoot = null;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.name == "MoonLedge") ledge = t;
                if (t.name == "LightBridge" && t.parent && t.parent.name == "Bridges") lightRoot = t;
            }
            PlayerAbility ember = null, tide = null;
            foreach (var a in Object.FindObjectsByType<PlayerAbility>(FindObjectsSortMode.None))
                if (a.kind == AbilityKind.Height) ember = a; else tide = a;
            if (!main || !shade || !ledge || !lightRoot || !ember) { Debug.LogWarning("Stage 3 pieces not found"); return; }
            Directory.CreateDirectory("Reports/Stage3");
            void Shot(string name, Vector3 at, float size)
            {
                var go = new GameObject("S3Cam");
                try
                {
                    var cam = go.AddComponent<Camera>();
                    cam.CopyFrom(main);
                    cam.orthographic = true;
                    cam.orthographicSize = size;
                    go.transform.rotation = main.transform.rotation;
                    go.transform.position = at - go.transform.forward * 60f;
                    Render(cam, "Reports/Stage3/" + name + ".png");
                }
                finally { Object.DestroyImmediate(go); }
            }
            void Put(PlayerAbility who, Vector3 p)
            {
                if (!who) return;
                var rb = who.GetComponent<Rigidbody>();
                rb.position = p; who.transform.position = p; rb.linearVelocity = Vector3.zero;
            }
            Vector3 OnLedge(float z) => ledge.TransformPoint(new Vector3(0, 2.6f, z));
            Vector3 shadeAt = shade.transform.position + Vector3.up * 0.8f;
            Vector3 lightAt = lightRoot.position + Vector3.up * 0.4f;
            double t0 = EditorApplication.timeSinceStartup;
            var plan = new System.Collections.Generic.List<(double at, System.Action act)>
            {
                (0.1, () => Shot("S3_Shade_0_idle", shadeAt, 5.5f)),
                (0.2, () => { ember.SetLevel(2); Put(ember, OnLedge(-3.0f)); }),
                (0.8, () => Put(ember, OnLedge(-2.6f))),
                (1.2, () => Shot("S3_Shade_1_forming", shadeAt, 5.5f)),
                (1.6, () => Shot("S3_Shade_2_shadow", shadeAt, 5.5f)),
                (1.7, () => { Put(ember, OnLedge(-0.6f)); Put(tide, shade.transform.TransformPoint(new Vector3(0, 0.3f, -1.2f))); }),
                (2.1, () => Shot("S3_Shade_3_walk", shadeAt, 5.5f)),
                (2.4, () => Shot("S3_Shade_4_walk", shadeAt, 5.5f)),
                (2.6, () => { Put(tide, shade.transform.TransformPoint(new Vector3(-4f, 0.6f, -6f))); ember.SetLevel(1); Put(ember, OnLedge(-8f)); }),
                (3.4, () => Shot("S3_Shade_5_fade", shadeAt, 5.5f)),
                (3.6, () => { lightRoot.gameObject.SetActive(true); }),
                (3.9, () => Shot("S3_Light_1", lightAt, 5f)),
                (4.4, () => Shot("S3_Light_2", lightAt, 5f)),
                (5.0, () => Shot("S3_Light_3", lightAt, 5f)),
                (5.8, () => Shot("S3_Light_4", lightAt, 5f)),
                (7.5, () => Shot("S3_Light_5_built", lightAt, 5f)),
                (7.6, () => Put(tide, lightRoot.TransformPoint(new Vector3(0, 0.3f, -0.6f)))),
                (8.1, () => Shot("S3_Light_6_step", lightAt, 4f)),
            };
            EditorApplication.CallbackFunction cb = null;
            cb = () =>
            {
                if (!Application.isPlaying) { EditorApplication.update -= cb; return; }
                double now = EditorApplication.timeSinceStartup - t0;
                while (plan.Count > 0 && now >= plan[0].at) { var p = plan[0]; plan.RemoveAt(0); p.act(); }
                if (plan.Count == 0) { EditorApplication.update -= cb; Debug.Log("[Shots] Stage 3 bridges captured"); }
            };
            EditorApplication.update += cb;
        }

        static void Render(Camera cam, string path)
        {
            const int w = 1200, h = 900;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.aspect = (float)w / h; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
        }
    }
}
