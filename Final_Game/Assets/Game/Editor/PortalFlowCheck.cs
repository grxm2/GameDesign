using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Plays the portal exit end to end and saves Game-view frames to Reports/Portal/flow_*:
    /// both kids are placed in Stage 1's portal (pull-in, flare, iris into the tunnel, stage-clear
    /// card), then "Next Stage" is pressed (warp, cloud bank, Stage 2 fly-in).
    /// Menu: Tools > Puzzle Game > Debug > Portal flow check (iso / split). It can also be started by
    /// writing "iso", "split" or "shots" into Temp/PortalFlowCheck.trigger while the editor is open.
    /// </summary>
    [InitializeOnLoad]
    public static class PortalFlowCheck
    {
        const string Trigger = "Temp/PortalFlowCheck.trigger";
        const string StepKey = "SkyIsle.PortalFlow.Step", TimeKey = "SkyIsle.PortalFlow.Time", ModeKey = "SkyIsle.PortalFlow.Mode",
                     OldModeKey = "SkyIsle.PortalFlow.OldMode", BackKey = "SkyIsle.PortalFlow.Back", ShotKey = "SkyIsle.PortalFlow.Shot";
        const string OutDir = "Reports/Portal";

        static readonly float[] EntryShots = { 0.3f, 0.7f, 1.1f, 1.5f, 1.8f, 2.1f, 2.4f, 2.8f, 4.8f };
        static readonly float[] WarpShots = { 0.3f, 0.8f, 1.3f, 1.8f, 2.2f, 2.6f, 3.2f, 4.0f, 5.0f, 6.0f, 7.5f, 9.0f };

        static double lastPoll;

        static PortalFlowCheck() => EditorApplication.update += Tick;

        [MenuItem("Tools/Puzzle Game/Debug/Portal flow check (iso)")]
        static void RunIso() => Begin("iso");

        [MenuItem("Tools/Puzzle Game/Debug/Portal flow check (split)")]
        static void RunSplit() => Begin("split");

        static void Begin(string mode)
        {
            if (EditorApplication.isPlaying) return;
            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty) { Debug.LogWarning("[PortalFlowCheck] Save the open scene first."); return; }
            Directory.CreateDirectory(OutDir);
            SessionState.SetString(BackKey, active.path);
            SessionState.SetInt(OldModeKey, (int)GameFlow.Mode);
            GameFlow.Mode = mode == "split" || mode == "eclipse" || mode == "revealsplit" || mode == "arrivalshotsplit" ? ViewMode.SplitThirdPerson : ViewMode.Isometric;
            SessionState.SetString(ModeKey, mode);
            SessionState.SetInt(StepKey, 1);
            SessionState.SetFloat(TimeKey, -1f);
            SessionState.SetInt(ShotKey, 0);
            int stage = mode == "reveal2" || mode == "s2" ? 1 : mode == "s3" || mode == "eclipse" || mode.StartsWith("reveal") || mode.StartsWith("arrivalshot") ? 2 : 0;
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[stage]), OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            int step = SessionState.GetInt(StepKey, 0);
            if (step == 0)
            {
                if (now - lastPoll < 1.0 || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
                lastPoll = now;
                if (!File.Exists(Trigger)) return;
                string what = File.ReadAllText(Trigger).Trim();
                File.Delete(Trigger);
                if (what == "shots") PortalShots.Run();
                else if (what == "arrival" || what == "arrival-apply") ArrivalGateTool.Run(what == "arrival-apply");
                else Begin(what == "split" || what == "s3" || what == "s2" || what == "eclipse" || what == "reveal" || what == "revealsplit" || what == "reveal2" || what == "arrivalshot" || what == "arrivalshotsplit" ? what : "iso");
                return;
            }
            if (step == 99)
            {
                if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
                SessionState.SetInt(StepKey, 0);
                GameFlow.Mode = (ViewMode)SessionState.GetInt(OldModeKey, 0);
                string back = SessionState.GetString(BackKey, "");
                if (File.Exists(back)) EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
                Debug.Log("[PortalFlowCheck] done");
                return;
            }
            if (!EditorApplication.isPlaying)
            {
                // play mode was stopped mid-run (by hand, or a script reload): clean up
                if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling) SessionState.SetInt(StepKey, 99);
                return;
            }
            if (step >= 2 && !GameHUD.Instance) { Debug.LogWarning("[PortalFlowCheck] the stage went away mid-run"); Stop(); return; }

            float t = (float)now;
            float at = SessionState.GetFloat(TimeKey, -1f);
            string mode = SessionState.GetString(ModeKey, "iso");
            switch (step)
            {
                case 1: // wait for the stage (and any opening shot) to settle
                    if (!GameHUD.Instance || GameHUD.Instance.Coop == null || GameFlow.CinematicPlaying || Time.timeSinceLevelLoad < 2.5f) return;
                    if (mode == "eclipse") { EclipseStep(0, 0f, t); return; }
                    if (mode.StartsWith("reveal")) { RevealStep(0, 0f, t, mode); return; }
                    if (mode.StartsWith("arrivalshot"))
                    {
                        if (Time.timeSinceLevelLoad < 5f) return;
                        var arrival = GameObject.Find("ArrivalWaygate");
                        var av = arrival ? arrival.GetComponentInChildren<PortalVortex>() : null;
                        Debug.Log($"[PortalFlowCheck] arrival: gate={(bool)arrival} vortex={(av ? "open=" + av.IsOpen : "MISSING")}");
                        RenderShot($"{OutDir}/{mode}.png");
                        Stop();
                        return;
                    }
                    var exit = Object.FindAnyObjectByType<ExitPortal>(FindObjectsInactive.Include);
                    var coop = GameHUD.Instance.Coop;
                    if (exit && !exit.gameObject.activeInHierarchy)
                    {
                        // puzzle-locked waygate: open it the way its link would
                        foreach (var link in Object.FindObjectsByType<PuzzleLink>())
                            if (System.Array.IndexOf(link.showWhenOn, exit.gameObject) >= 0)
                                foreach (var g in link.showWhenOn) if (g) g.SetActive(true);
                    }
                    if (exit)
                    {
                        // Ruins: the swirl and trigger are switched on by its puzzle
                        var gate = PortalVortex.GateRoot(exit.transform);
                        var swirl = gate.Find("Swirl");
                        if (swirl && !swirl.gameObject.activeSelf) swirl.gameObject.SetActive(true);
                        var col = exit.GetComponent<Collider>();
                        if (!col.enabled) col.enabled = true;
                    }
                    if (!exit) { Debug.LogError("[PortalFlowCheck] no exit portal"); Stop(); return; }
                    {
                        // stand them in front of the arch first so the camera has caught up
                        Vector3 p = exit.GetComponent<Collider>().bounds.center;
                        var right = Vector3.Cross(Vector3.up, exit.transform.forward).normalized * 0.6f;
                        Vector3 front = -exit.transform.forward * 2.4f;
                        Put(coop.First, p - right + front);
                        Put(coop.Second, p + right + front);
                    }
                    SessionState.SetFloat(TimeKey, t);
                    SessionState.SetInt(StepKey, 10);
                    return;
                case 10:
                    if (t - at < 2.6f) return;
                    if (SessionState.GetInt(ShotKey, 0) == 0)
                    {
                        // the waygate as the players see it, before stepping in
                        var v = PortalVortex.Find(Object.FindAnyObjectByType<ExitPortal>());
                        Debug.Log($"[PortalFlowCheck] {mode}: vortex={(v ? v.name + " open=" + v.IsOpen : "MISSING")}");
                        RenderShot($"{OutDir}/flow_{mode}_gate.png");
                        SessionState.SetInt(ShotKey, 1);
                        SessionState.SetFloat(TimeKey, t - 1.4f);
                        return;
                    }
                    {
                        var ex = Object.FindAnyObjectByType<ExitPortal>();
                        var c2 = GameHUD.Instance.Coop;
                        Vector3 p = ex.GetComponent<Collider>().bounds.center;
                        var right = Vector3.Cross(Vector3.up, ex.transform.forward).normalized * 0.35f;
                        Put(c2.First, p - right);
                        Put(c2.Second, p + right);
                    }
                    SessionState.SetFloat(TimeKey, t);
                    SessionState.SetInt(ShotKey, 0);
                    SessionState.SetInt(StepKey, 2);
                    return;
                case 2: // pulled in, the card appears
                    if (Shots(t - at, EntryShots, $"flow_{mode}_A")) return;
                    if (t - at < 5.2f) return;
                    Debug.Log($"[PortalFlowCheck] entry: completed={GameHUD.Instance && GameHUD.Instance.IsCompleted} tunnel={(bool)PortalTunnel.Active} timeScale={Time.timeScale}");
                    GameHUD.Instance.LoadNextStage();
                    SessionState.SetFloat(TimeKey, t);
                    SessionState.SetInt(ShotKey, 0);
                    SessionState.SetInt(StepKey, 3);
                    return;
                case 30: case 31: case 32:
                    RevealStep(step - 29, t - at, t, mode);
                    return;
                case 20: case 21: case 22: case 23:
                    EclipseStep(step - 19, t - at, t);
                    return;
                case 3: // warp, clouds, the next stage flies in
                    if (Shots(t - at, WarpShots, $"flow_{mode}_B")) return;
                    if (t - at < 10f) return;
                    Debug.Log($"[PortalFlowCheck] warp: scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} cinematic={GameFlow.CinematicPlaying} timeScale={Time.timeScale}");
                    Stop();
                    return;
            }
        }

        static readonly float[] ToIsoShots = { 0.15f, 0.45f, 0.8f, 1.15f, 1.5f, 1.85f, 2.15f, 2.5f, 3.4f };
        static readonly float[] ToSplitShots = { 0.2f, 0.45f, 0.8f, 1.2f, 1.6f, 2.0f, 2.4f, 2.8f, 3.6f };

        /// <summary>
        /// Stage 3 in split screen: one kid steps onto the star bridge (split → isometric over the Eclipse
        /// Isle), both stand at the orrery, then both go back to the islet (isometric → split).
        /// </summary>
        static void EclipseStep(int phase, float elapsed, float now)
        {
            var coop = GameHUD.Instance.Coop;
            var view = coop.GetComponent<EclipseIsoView>();
            if (!view) { Debug.LogError("[PortalFlowCheck] eclipse: no EclipseIsoView on the session"); Stop(); return; }
            Vector3 mid = view.Bridge.position, axis = view.Axis;
            var side = Vector3.Cross(Vector3.up, axis) * 0.6f;
            int shot = SessionState.GetInt(ShotKey, 0);
            switch (phase)
            {
                case 0:
                    view.Bridge.gameObject.SetActive(true);
                    Put(coop.First, Ground(mid - axis * 6.5f - side));
                    Put(coop.Second, Ground(mid - axis * 6.5f + side));
                    Next(20, now);
                    return;
                case 1:
                    if (elapsed < 2.2f) return;
                    RenderShot($"{OutDir}/eclipse_00_split.png");
                    Put(coop.First, Ground(mid));
                    Put(coop.Second, Ground(mid - axis * 2.6f + side));
                    Next(21, now);
                    return;
                case 2:
                    if (shot < ToIsoShots.Length)
                    {
                        if (elapsed < ToIsoShots[shot]) return;
                        RenderShot($"{OutDir}/eclipse_A{shot:00}.png");
                        SessionState.SetInt(ShotKey, shot + 1);
                        return;
                    }
                    if (elapsed < 4f) return;
                    Debug.Log($"[PortalFlowCheck] eclipse: after the bridge phase={view.Phase} ortho={coop.View.orthographic} cinematic={GameFlow.CinematicPlaying}");
                    var orrery = Object.FindAnyObjectByType<EclipseOrrery>().transform.position;
                    Put(coop.First, Ground(orrery - axis * 2.8f - side * 2f));
                    Put(coop.Second, Ground(orrery - axis * 2.8f + side * 2f));
                    Next(22, now);
                    return;
                case 3:
                    if (elapsed < 1.6f) return;
                    RenderShot($"{OutDir}/eclipse_B_isle.png");
                    Debug.Log($"[PortalFlowCheck] eclipse: on the isle phase={view.Phase} ortho={coop.View.orthographic}");
                    Put(coop.First, Ground(mid - axis * 6.5f - side));
                    Put(coop.Second, Ground(mid - axis * 6.5f + side));
                    Next(23, now);
                    return;
                case 4:
                    if (shot < ToSplitShots.Length)
                    {
                        if (elapsed < ToSplitShots[shot]) return;
                        RenderShot($"{OutDir}/eclipse_C{shot:00}.png");
                        SessionState.SetInt(ShotKey, shot + 1);
                        return;
                    }
                    if (elapsed < 4.5f) return;
                    Debug.Log($"[PortalFlowCheck] eclipse: back on the islet phase={view.Phase} ortho={coop.View.orthographic} tank={coop.First.Movement.TankControls} cinematic={GameFlow.CinematicPlaying}");
                    Stop();
                    return;
            }
        }

        static readonly float[] RevealShots = { 0.3f, 0.8f, 1.4f, 2.0f, 2.8f, 3.6f, 4.4f, 5.2f, 5.9f, 6.6f };

        /// <summary>Stage 3: both kids on the islet, the glyph link fires for real, the camera shows the star bridge forming.</summary>
        static void RevealStep(int phase, float elapsed, float now, string mode)
        {
            var coop = GameHUD.Instance.Coop;
            PuzzleLink link = null;
            foreach (var l in Object.FindObjectsByType<PuzzleLink>())
                foreach (var g in l.showWhenOn) if (g && g.name == "StarBridge") link = l;
            if (mode == "reveal2")
            {
                // Stage 2: the sunwood stair's switch, players left where they stand
                var stair = Object.FindAnyObjectByType<SunstoneStair>();
                if (phase == 0) { Next(30, now); return; }
                if (phase == 1) { if (elapsed < 1.5f) return; RenderShot($"{OutDir}/reveal_{mode}_00.png"); stair.GetComponent<PuzzleLink>().Solve(); Next(31, now); return; }
                link = null;
            }
            else if (!link) { Debug.LogError("[PortalFlowCheck] reveal: no star bridge link"); Stop(); return; }
            if (!link) { RevealShots2(elapsed, mode, coop); return; }
            Transform bridge = System.Array.Find(link.showWhenOn, g => g && g.name == "StarBridge").transform;
            var orrery = Object.FindAnyObjectByType<EclipseOrrery>().transform.position;
            Vector3 axis = orrery - bridge.position; axis.y = 0f; axis.Normalize();
            var side = Vector3.Cross(Vector3.up, axis) * 0.6f;
            int shot = SessionState.GetInt(ShotKey, 0);
            switch (phase)
            {
                case 0:
                    Put(coop.First, Ground(bridge.position - axis * 7.5f - side));
                    Put(coop.Second, Ground(bridge.position - axis * 7.5f + side));
                    Next(30, now);
                    return;
                case 1:
                    if (elapsed < 2.5f) return;
                    RenderShot($"{OutDir}/reveal_{mode}_00.png");
                    link.Solve();
                    Debug.Log($"[PortalFlowCheck] reveal: link fired, queued shot");
                    Next(31, now);
                    return;
                case 2:
                    if (shot < RevealShots.Length)
                    {
                        if (elapsed < RevealShots[shot]) return;
                        RenderShot($"{OutDir}/reveal_{mode}_A{shot:00}.png");
                        if (shot == 4) ScreenCapture.CaptureScreenshot($"{OutDir}/reveal_{mode}_screen.png");
                        Debug.Log($"[PortalFlowCheck] reveal t={elapsed:0.0}: playing={RevealShot.Playing} cinematic={GameFlow.CinematicPlaying} ortho={coop.View.orthographic}");
                        SessionState.SetInt(ShotKey, shot + 1);
                        return;
                    }
                    if (elapsed < 8f) return;
                    Debug.Log($"[PortalFlowCheck] reveal done: playing={RevealShot.Playing} cinematic={GameFlow.CinematicPlaying} ortho={coop.View.orthographic} hudAlpha={coop.GetComponent<CanvasGroup>().alpha}");
                    Stop();
                    return;
            }
        }

        static readonly float[] StairShots = { 0.5f, 1.2f, 2.0f, 2.8f, 3.6f, 4.4f, 5.2f, 6.0f, 6.8f, 7.6f };

        static void RevealShots2(float elapsed, string mode, LocalCoopSession coop)
        {
            int shot = SessionState.GetInt(ShotKey, 0);
            if (shot < StairShots.Length)
            {
                if (elapsed < StairShots[shot]) return;
                RenderShot($"{OutDir}/reveal_{mode}_A{shot:00}.png");
                if (shot == 5) ScreenCapture.CaptureScreenshot($"{OutDir}/reveal_{mode}_screen.png");
                SessionState.SetInt(ShotKey, shot + 1);
                return;
            }
            if (elapsed < 9.5f) return;
            Debug.Log($"[PortalFlowCheck] reveal2 done: playing={RevealShot.Playing} cinematic={GameFlow.CinematicPlaying} stairOn={Object.FindAnyObjectByType<SunstoneStair>().GetComponent<PuzzleLink>().IsOn}");
            Stop();
        }

        static void Next(int step, float now)
        {
            SessionState.SetInt(StepKey, step);
            SessionState.SetFloat(TimeKey, now);
            SessionState.SetInt(ShotKey, 0);
        }

        static Vector3 Ground(Vector3 p)
        {
            return Physics.Raycast(p + Vector3.up * 15f, Vector3.down, out var hit, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? hit.point + Vector3.up * 0.6f
                : p + Vector3.up * 0.6f;
        }

        static bool Shots(float elapsed, float[] times, string prefix)
        {
            int i = SessionState.GetInt(ShotKey, 0);
            if (i >= times.Length || elapsed < times[i]) return false;
            ScreenCapture.CaptureScreenshot($"{OutDir}/{prefix}{i:00}.png");
            SessionState.SetInt(ShotKey, i + 1);
            return true;
        }

        /// <summary>Renders the game cameras straight to a file (works with the Game view hidden; no UI).</summary>
        static void RenderShot(string file)
        {
            const int W = 1280, H = 720;
            var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32);
            var cams = new System.Collections.Generic.List<Camera>(Camera.allCameras);
            cams.Sort((a, b) => a.depth.CompareTo(b.depth));
            foreach (var c in cams)
            {
                var old = c.targetTexture;
                c.targetTexture = rt;
                c.Render();
                c.targetTexture = old;
            }
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        static void Put(PlayerCarry who, Vector3 p)
        {
            if (!who) return;
            var rb = who.GetComponent<Rigidbody>();
            if (rb) { rb.position = p; rb.linearVelocity = Vector3.zero; }
            who.transform.position = p;
        }

        static void Stop()
        {
            SessionState.SetInt(StepKey, 99);
            EditorApplication.isPlaying = false;
        }
    }
}
