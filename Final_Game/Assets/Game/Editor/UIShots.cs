using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Debug: plays the main menu and Stage 1 and saves a screenshot of every UI screen
    /// (menu, settings, view select, HUD at each level, hint, pause, stage clear, loading)
    /// to Reports/UI. Tools > Puzzle Game > Debug > Capture UI screens.
    /// </summary>
    [InitializeOnLoad]
    public static class UIShots
    {
        const string Key = "SkyIsle.UIShots.Step";
        const string TimeKey = "SkyIsle.UIShots.Time";
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", "UI"));

        static UIShots() => EditorApplication.update += Tick;

        [MenuItem("Tools/Puzzle Game/Debug/Capture UI screens", priority = 220)]
        static void Run()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.playModeStateChanged += AfterStop;
                EditorApplication.isPlaying = false;
                return;
            }
            Begin();
        }

        static void AfterStop(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.playModeStateChanged -= AfterStop;
            EditorApplication.delayCall += Begin;
        }

        static void Begin()
        {
            Directory.CreateDirectory(Dir);
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.MainMenuScene), OpenSceneMode.Single);
            SessionState.SetInt(Key, 1);
            SessionState.SetFloat(TimeKey, -1f);
            EditorApplication.isPlaying = true;
        }

        static Texture2D Read(RenderTexture rt)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            t.Apply();
            RenderTexture.active = prev;
            return t;
        }

        // Renders the camera and every overlay canvas into a 1920x1080 texture (works while the editor is in the background).
        static void Shot(string name)
        {
            var cam = Camera.main;
            if (!cam) foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c.enabled && !c.targetTexture) { cam = c; break; }
            if (!cam) { Debug.LogWarning("[UIShots] no camera for " + name); return; }
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var canvases = new System.Collections.Generic.List<Canvas>();
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay && c.gameObject.activeInHierarchy) canvases.Add(c);
            // world first (with the game's post effects), then the UI from a bare camera on a clear
            // background, blended on the CPU, so the UI looks like the real overlay (no colour grade)
            var oldTarget = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = oldTarget;
            var world = Read(rt);

            var rtUi = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var uiGo = new GameObject("UIShotsCam");
            var ui = uiGo.AddComponent<Camera>();
            ui.clearFlags = CameraClearFlags.SolidColor;
            ui.backgroundColor = new Color(0, 0, 0, 0);
            ui.cullingMask = 1 << 5;
            ui.orthographic = true;
            ui.nearClipPlane = 0.01f; ui.farClipPlane = 1000f;
            ui.targetTexture = rtUi;
            ui.allowHDR = false; ui.allowMSAA = false;
            uiGo.transform.position = new Vector3(0, -5000, 0);
            var layers = new System.Collections.Generic.Dictionary<GameObject, int>();
            canvases.Sort((x, y) => x.sortingOrder.CompareTo(y.sortingOrder));
            float dist = 100f;
            foreach (var c in canvases)
            {
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = ui;
                c.planeDistance = dist; dist -= 5f;
                foreach (var t in c.GetComponentsInChildren<Transform>(true)) { layers[t.gameObject] = t.gameObject.layer; t.gameObject.layer = 5; }
            }
            Canvas.ForceUpdateCanvases();
            ui.Render();
            var over = Read(rtUi);
            foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceOverlay; c.worldCamera = null; }
            foreach (var kv in layers) if (kv.Key) kv.Key.layer = kv.Value;
            Object.DestroyImmediate(uiGo);
            rtUi.Release();

            var a = world.GetPixels32();
            var o = over.GetPixels32();
            for (int i = 0; i < a.Length; i++)
            {
                float k = o[i].a / 255f;
                if (k <= 0f) continue;
                // UI blends colour with alpha but also writes alpha*alpha; undo that to get coverage back
                float cov = Mathf.Sqrt(k);
                a[i] = Color32.Lerp(a[i], new Color32((byte)Mathf.Min(255, o[i].r / cov), (byte)Mathf.Min(255, o[i].g / cov), (byte)Mathf.Min(255, o[i].b / cov), 255), cov);
            }
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.SetPixels32(a);
            tex.Apply();
            Object.DestroyImmediate(world);
            Object.DestroyImmediate(over);
            File.WriteAllBytes(Path.Combine(Dir, name + ".jpg"), tex.EncodeToJPG(88));
            Object.DestroyImmediate(tex);
            rt.Release();
            Debug.Log("[UIShots] " + name);
        }

        static TutorialDirector Director() => Object.FindAnyObjectByType<TutorialDirector>();

        // jump the Training Isle to a lesson and stand the kids near its goal
        static void Lesson(int i, string soarMark, string sinkMark)
        {
            var dir = Director();
            if (dir) dir.DebugGoTo(i);
            var hud = GameHUD.Instance;
            if (!hud || !hud.Coop) return;
            Put(hud.Coop.Height ? hud.Coop.Height.transform : null, soarMark, new Vector3(1.2f, 0, -1.6f));
            Put(hud.Coop.Weight ? hud.Coop.Weight.transform : null, sinkMark, new Vector3(-1.4f, 0, -2.2f));
        }

        static void Put(Transform who, string mark, Vector3 offset)
        {
            if (!who || string.IsNullOrEmpty(mark)) return;
            var m = GameObject.Find(mark);
            if (!m) return;
            Vector3 p = m.transform.position + offset + Vector3.up * 0.8f;
            var rb = who.GetComponent<Rigidbody>();
            if (rb) { rb.position = p; rb.linearVelocity = Vector3.zero; }
            who.position = p;
        }

        static void Tick()
        {
            int step = SessionState.GetInt(Key, 0);
            if (step == 0 || !EditorApplication.isPlaying) return;
            if (step == 1) LaunchIntro.FinishNow();   // menu shots skip the launch cinematic
            if (step > 0) File.WriteAllText(Path.Combine(Dir, "progress.txt"), "step " + step + " t " + EditorApplication.timeSinceStartup);
            float now = (float)EditorApplication.timeSinceStartup;
            float at = SessionState.GetFloat(TimeKey, -1f);
            if (at < 0f) { SessionState.SetFloat(TimeKey, now + 3.5f); return; }
            if (now < at) return;

            float next = 1.6f;
            var menu = Object.FindAnyObjectByType<MainMenuController>();
            var hud = GameHUD.Instance;
            var tut = Object.FindAnyObjectByType<TutorialPanel>(FindObjectsInactive.Include);
            switch (step)
            {
                case 1: Shot("01_Menu"); if (menu) menu.OpenSettings(); break;
                case 2: Shot("02_Settings"); if (menu) menu.CloseSettings(); StoryIntroPlayer.PlayOnStartGame = false; if (menu && menu.modeSelect) menu.modeSelect.Open(); next = 2.2f; break;
                case 3:
                    Shot("03_ViewSelect");
                    if (menu && menu.modeSelect) menu.modeSelect.Close();
                    if (tut) tut.Open();
                    next = 1.6f; break;
                case 4: case 5: case 6: case 7: case 8:
                    Shot("10_Tutorial_" + (step - 3));
                    if (tut) tut.Next();
                    next = step == 8 ? 0.6f : 1.0f; break;
                case 9: SceneManager.LoadScene("Stage1_FloatingForest"); next = 4f; break;
                case 10:
                    Shot("04_HUD");
                    if (hud) hud.ShowHint("Tide, turn Heavy and hold the plate so Ember can cross!", 8f);
                    if (hud && hud.Coop) { hud.Coop.Height.SetLevel(2); hud.Coop.Weight.SetLevel(2); }
                    next = 1.4f; break;
                case 11:
                    Shot("05_HUD_Huge_Heavy");
                    if (hud && hud.Coop) { hud.Coop.Height.SetLevel(0); hud.Coop.Weight.SetLevel(0); }
                    break;
                case 12: Shot("06_HUD_Tiny_Light"); if (hud) hud.Pause(); break;
                case 13:
                    Shot("07_Pause");
                    if (hud) hud.Resume();
                    var panel = Object.FindAnyObjectByType<StageCompletePanel>(FindObjectsInactive.Include);
                    if (panel) panel.gameObject.SetActive(true);
                    next = 2.2f; break;
                case 14: Shot("08_StageClear"); Time.timeScale = 1f; LoadingScreen.Load(GameFlow.TutorialScene, "How to Play", GameFlow.TutorialTitle, 2f); next = 1.2f; break;
                case 15: Shot("09_Loading"); next = 6f; break;
                case 16: Shot("11_Training_1"); Lesson(4, "Mark_Hole", null); next = 1.6f; break;
                case 17: Shot("11_Training_5"); Director()?.DebugCheer(); next = 0.35f; break;
                case 18: Shot("11_Training_Cheer"); Lesson(6, "Mark_Ledge", "Mark_Vent"); next = 1.6f; break;
                case 19: Shot("11_Training_7"); Lesson(8, "Mark_Portal", "Mark_Portal"); next = 1.6f; break;
                case 20: Shot("11_Training_9"); next = 0.5f; break;
                default:
                    SessionState.SetInt(Key, 0);
                    EditorApplication.isPlaying = false;
                    Debug.Log("[UIShots] Saved UI screenshots to " + Dir);
                    return;
            }
            SessionState.SetInt(Key, step + 1);
            SessionState.SetFloat(TimeKey, now + next);
        }
    }
}
