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
