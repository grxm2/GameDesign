using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Builds the narrated story intro (a Witcher-3-style "moving storybook"):
    ///  • paints placeholder watercolour layers into Assets/Game/Art/StoryIntro/Placeholder (sky, far isles,
    ///    cloud sea, waygate island, cliff, leaves…) — the kids use the friend's Sink &amp; Soar drawings;
    ///  • writes the panel list to Assets/Game/Art/StoryIntro/StoryIntro_Data.asset (only if missing, so text,
    ///    voice clips and swapped pictures are kept; "Reset" rewrites it);
    ///  • builds Assets/Game/Scenes/StoryIntro.unity and adds it to Build Settings (after the existing scenes).
    /// Menu: Tools > Puzzle Game > Story Intro. Open editor without clicking: write "build", "test" or
    /// "build+test" to Final_Game/Temp/StoryIntroTask.txt and focus Unity (runs after the next script reload).
    /// </summary>
    [InitializeOnLoad]
    public static partial class StoryIntroBuilder
    {
        internal const string Dir = AssetIO.Root + "/Art/StoryIntro";
        internal const string ArtDir = Dir + "/Placeholder";
        const string DataPath = Dir + "/StoryIntro_Data.asset";
        static string ScenePath => PuzzleGameMenu.ScenePath(StoryIntroPlayer.SceneName);
        const string TaskFile = "Temp/StoryIntroTask.txt";
        const string TestKey = "SkyIsle.StoryIntroTest";
        const string ReportDir = "Reports/StoryIntro";

        static StoryIntroBuilder()
        {
            EditorApplication.delayCall += RunRequestedTask;
            if (SessionState.GetBool(TestKey, false)) EditorApplication.update += TestTick;
            EditorApplication.playModeStateChanged += ReturnToScene;
        }

        static void RunRequestedTask()
        {
            if (!File.Exists(TaskFile) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            string task = File.ReadAllText(TaskFile).Trim();
            File.Delete(TaskFile);
            Debug.Log("[StoryIntro] Requested task: " + task);
            if (task.Contains("scout")) { StoryCapture.Run(true, task.Contains("end") ? "end_" : ""); return; }
            if (task.Contains("capture"))
            {
                // capture → paint → rebuild the story, then (optionally) play it through
                SessionState.SetBool("SkyIsle.StoryCapture.ThenTest", task.Contains("test"));
                StoryCapture.Run(false);
                return;
            }
            if (task.Contains("reset")) Build(true);
            else if (task.Contains("build")) Build(false);
            if (task.Contains("endflow")) RunEndFlowTest();
            else if (task.Contains("flow")) RunFlowTest();
            else if (task.Contains("endtest")) RunTest(true);
            else if (task.Contains("test")) RunTest();
        }

        // ------------------------------------------------------------------ menu

        [MenuItem("Tools/Puzzle Game/Story Intro/Build story intro", priority = 80)]
        public static void BuildMenu() => Build(false);

        [MenuItem("Tools/Puzzle Game/Story Intro/Repaint placeholders + reset story data", priority = 81)]
        public static void ResetMenu()
        {
            if (Application.isBatchMode || EditorUtility.DisplayDialog("Reset story intro",
                    "Repaint the placeholder art and rewrite StoryIntro_Data (text, voice clips and swapped images are lost)?", "Reset", "Cancel"))
                Build(true);
        }

        [MenuItem("Tools/Puzzle Game/Story Intro/Play story intro", priority = 82)]
        public static void PlayMenu()
        {
            if (EditorApplication.isPlaying) return;
            if (!File.Exists(ScenePath)) Build(false);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetString(TestKey + ".Return", EditorSceneManager.GetActiveScene().path);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("Tools/Puzzle Game/Story Intro/Run story intro test (screenshots)", priority = 83)]
        public static void TestMenu() => RunTest();

        // ------------------------------------------------------------------ build

        public static void Build(bool reset)
        {
            Directory.CreateDirectory(ArtDir);
            PaintAll(reset);
            AssetDatabase.Refresh();
            ImportSettings();

            var data = AssetDatabase.LoadAssetAtPath<StoryIntroData>(DataPath);
            if (!data || reset)
            {
                if (!data)
                {
                    data = ScriptableObject.CreateInstance<StoryIntroData>();
                    AssetDatabase.CreateAsset(data, DataPath);
                }
                ApplyLooks(data); // generates the rays / wipe-noise textures the storyboard uses
                var captured = StoryCapture.Load();
                if (captured != null && captured.shots.Count > 0) FillCapturedStory(data, captured);
                else FillPlaceholderStory(data);
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssets();
            }

            ApplyLooks(data);
            BuildScene(data, ScenePath, "Story Intro");
            AddToBuildSettings(ScenePath);
            Debug.Log("[StoryIntro] Built: " + ScenePath + " · data " + DataPath);
            BuildEnding(reset);
        }

        const string EndingDataPath = Dir + "/StoryEnding_Data.asset";
        static string EndingScenePath => PuzzleGameMenu.ScenePath(StoryIntroPlayer.EndingSceneName);

        /// <summary>The ending story (after the last stage), from the captured end_* shots. Skipped until they exist.</summary>
        static void BuildEnding(bool reset)
        {
            var captured = StoryCapture.Load();
            var data = AssetDatabase.LoadAssetAtPath<StoryIntroData>(EndingDataPath);
            if (!data && !HasEndingShots(captured)) { Debug.Log("[StoryIntro] No end_* shots captured yet — ending not built."); return; }
            if (!data || reset)
            {
                if (!data)
                {
                    data = ScriptableObject.CreateInstance<StoryIntroData>();
                    AssetDatabase.CreateAsset(data, EndingDataPath);
                }
                ApplyLooks(data);
                if (HasEndingShots(captured)) FillEndingStory(data, captured);
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssets();
            }
            ApplyLooks(data);
            BuildScene(data, EndingScenePath, "Story Ending");
            AddToBuildSettings(EndingScenePath);
            Debug.Log("[StoryIntro] Built ending: " + EndingScenePath + " · data " + EndingDataPath);
        }

        static Texture2D Tex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        static Texture2D Art(string name) => Tex($"{ArtDir}/{name}.png");

        static void ImportSettings()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
                bool changed = ti.textureType != TextureImporterType.Default || !ti.alphaIsTransparency || ti.wrapMode != TextureWrapMode.Clamp
                               || ti.maxTextureSize < 2048 || ti.textureCompression != TextureImporterCompression.CompressedHQ;
                if (!changed) continue;
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = true;
                ti.maxTextureSize = 2048;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
        }

        static void BuildScene(StoryIntroData data, string scenePath, string playerName)
        {
            // Built in an additive scene, so whatever the user has open stays open and untouched.
            // If the story scene itself is open, it is rebuilt in place.
            var scene = SceneManager.GetSceneByPath(scenePath);
            bool inPlace = scene.IsValid() && scene.isLoaded;
            if (inPlace)
                foreach (var root in scene.GetRootGameObjects()) UnityEngine.Object.DestroyImmediate(root);
            else
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

            var camGo = new GameObject("Story Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.1f, 0.09f, 0.12f);
            camGo.AddComponent<AudioListener>();
            var grade = camGo.AddComponent<CozyGrade>();
            grade.shader = AssetDatabase.LoadAssetAtPath<Shader>(AssetIO.Root + "/Materials/WaygateCozyGrade.shader");
            grade.vignette = 0.55f;   // a little more "old book page" than the stages
            grade.grain = 0.035f;
            grade.bloomIntensity = 0.45f;

            var playerGo = new GameObject(playerName);
            var player = playerGo.AddComponent<StoryIntroPlayer>();
            player.data = data;
            player.cam = cam;

            SceneManager.MoveGameObjectToScene(camGo, scene);
            SceneManager.MoveGameObjectToScene(playerGo, scene);
            EditorSceneManager.SaveScene(scene, scenePath);
            if (!inPlace) EditorSceneManager.CloseScene(scene, true);
        }

        static void AddToBuildSettings(string scenePath)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (list.Exists(s => s.path == scenePath)) return;
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ------------------------------------------------------------------ the story (placeholder)

        static StoryLayer L(string name, Texture2D tex, float depth, bool fill = false, float size = 0.5f, Vector2 offset = default,
                            Vector2 drift = default, float bob = 0f, float sway = 0f, float appearAt = 0f, Color? tint = null, bool flip = false)
            => new StoryLayer
            {
                name = name, image = tex, depth = depth, fillFrame = fill, size = size, offset = offset, drift = drift,
                bob = bob, sway = sway, appearAt = appearAt, fadeSeconds = appearAt > 0f ? 2.2f : 1.2f,
                tint = tint ?? Color.white, flipX = flip
            };

        static StoryLayer Span(StoryLayer l) { l.spanWidth = true; return l; }

        static void FillPlaceholderStory(StoryIntroData d)
        {
            var soar = Tex(AssetIO.Root + "/UI/SinkSoar/SS_Soar_1.png");
            var sink = Tex(AssetIO.Root + "/UI/SinkSoar/SS_Sink_1.png");
            var logo = Tex(AssetIO.Root + "/UI/SinkSoar/SS_Logo.png");
            d.moteTexture = Tex(AssetIO.Root + "/Textures/T_SoftDot.png");
            d.dissolve = 1.6f;
            d.fadeInFromBlack = 1.8f;
            d.fadeOutToBlack = 1.8f;
            d.mouseParallax = 0.1f;
            d.nextScene = GameFlow.MainMenuScene;
            d.panels = new List<StoryPanel>
            {
                new StoryPanel
                {
                    title = "The Isles",
                    subtitle = "เหนือทะเลเมฆ… มีหมู่เกาะลอยฟ้าที่เคยเชื่อมถึงกัน|ด้วยประตูมิติโบราณ ที่ผู้คนเรียกว่า “Waygate”",
                    duration = 9f,
                    cameraFrom = new Vector3(-0.9f, 0.25f, 0f), cameraTo = new Vector3(0.9f, 0.05f, 2.2f), fovFrom = 40f, fovTo = 36f,
                    background = new Color(0.55f, 0.7f, 0.88f),
                    motes = 0.8f, moteColor = new Color(1f, 0.95f, 0.8f, 0.55f),
                    layers =
                    {
                        L("Sky", Art("sky_day"), 60f, fill: true),
                        L("Far isles", Art("isles_far"), 42f, fill: true, drift: new Vector2(0.0015f, 0f)),
                        L("Cloud sea", Art("cloudsea"), 26f, fill: true, drift: new Vector2(0.004f, 0f)),
                        L("Waygate isle", Art("island_gate"), 15f, size: 0.62f, offset: new Vector2(0.2f, -0.04f), bob: 0.006f),
                        L("Near wisps", Art("wisps"), 5f, fill: true, drift: new Vector2(0.008f, 0f)),
                    }
                },
                new StoryPanel
                {
                    title = "The gates go dark",
                    subtitle = "แต่แล้ววันหนึ่ง… กลไกโบราณก็หยุดหมุน|แสงของประตูดับลง และเกาะทุกเกาะก็ค่อยๆ ลอยห่างออกจากกัน",
                    duration = 9.5f,
                    cameraFrom = new Vector3(0f, 0.2f, 0f), cameraTo = new Vector3(0.15f, -0.25f, 3.2f), fovFrom = 38f, fovTo = 34f,
                    background = new Color(0.25f, 0.2f, 0.35f),
                    motes = 0.6f, moteColor = new Color(0.8f, 0.75f, 1f, 0.45f),
                    layers =
                    {
                        L("Sky", Art("sky_dusk"), 60f, fill: true),
                        L("Far isles (apart)", Art("isles_far_broken"), 42f, fill: true, drift: new Vector2(-0.003f, 0f)),
                        L("Cloud sea", Art("cloudsea"), 26f, fill: true, drift: new Vector2(0.003f, 0f), tint: new Color(0.72f, 0.64f, 0.86f)),
                        L("Dark waygate", Art("island_gate_dark"), 13f, size: 0.7f, offset: new Vector2(-0.05f, -0.03f), bob: 0.008f, sway: 0.5f),
                        L("Falling rocks", Art("rocks"), 6f, size: 0.45f, offset: new Vector2(0.27f, 0.08f), drift: new Vector2(-0.006f, -0.004f), bob: 0.01f),
                        L("Near wisps", Art("wisps"), 4.5f, fill: true, drift: new Vector2(-0.008f, 0f), tint: new Color(0.75f, 0.68f, 0.9f, 0.9f)),
                    }
                },
                new StoryPanel
                {
                    title = "Two kids",
                    subtitle = "บนเกาะเล็กๆ ที่ถูกลืม มีเด็กสองคน|Soar… ผู้ยืดตัวได้สูงเสียดฟ้า|และ Sink… ผู้ทำตัวหนักแน่นได้ดั่งหินผา",
                    duration = 11f,
                    cameraFrom = new Vector3(0.7f, 0.15f, 0f), cameraTo = new Vector3(-0.7f, 0.05f, 1.4f), fovFrom = 36f, fovTo = 33f,
                    background = new Color(0.6f, 0.72f, 0.86f),
                    motes = 1.2f, moteColor = new Color(1f, 0.93f, 0.7f, 0.6f),
                    layers =
                    {
                        L("Sky", Art("sky_day"), 60f, fill: true, tint: new Color(1f, 0.93f, 0.84f)),
                        L("Far isles", Art("isles_far"), 45f, fill: true),
                        L("Cloud sea", Art("cloudsea"), 28f, fill: true, drift: new Vector2(0.003f, 0f), tint: new Color(1f, 0.95f, 0.9f)),
                        Span(L("Cliff", Art("cliff"), 9.5f, size: 0.62f, offset: new Vector2(0f, -0.33f))),
                        L("Soar", soar, 8.4f, size: 0.42f, offset: new Vector2(-0.14f, -0.12f), bob: 0.003f),
                        L("Sink", sink, 8.0f, size: 0.4f, offset: new Vector2(0.13f, -0.14f), bob: 0.003f),
                        L("Leaves", Art("leaves_frame"), 3.2f, fill: true, sway: 0.7f),
                    }
                },
                new StoryPanel
                {
                    title = "Together",
                    subtitle = "คนเดียว… ข้ามไปไม่ได้|แต่ถ้าไปด้วยกัน — ทุกเกาะก็ไปถึง",
                    duration = 11f,
                    cameraFrom = new Vector3(0f, -0.1f, 0f), cameraTo = new Vector3(0f, 0.2f, 1.6f), fovFrom = 40f, fovTo = 37f,
                    background = new Color(0.3f, 0.3f, 0.5f),
                    motes = 1f, moteColor = new Color(1f, 0.85f, 0.6f, 0.6f),
                    layers =
                    {
                        L("Sky", Art("sky_dawn"), 60f, fill: true),
                        L("Cloud sea", Art("cloudsea"), 34f, fill: true, drift: new Vector2(0.003f, 0f), tint: new Color(1f, 0.86f, 0.8f)),
                        L("Gate glow", Art("glow"), 26f, size: 0.9f, offset: new Vector2(0.22f, 0.02f), bob: 0.004f),
                        L("Far waygate", Art("island_gate"), 24f, size: 0.42f, offset: new Vector2(0.22f, -0.04f), bob: 0.004f),
                        Span(L("Cliff", Art("cliff"), 10f, size: 0.5f, offset: new Vector2(0f, -0.36f))),
                        L("Soar", soar, 9f, size: 0.3f, offset: new Vector2(-0.2f, -0.17f)),
                        L("Sink", sink, 8.8f, size: 0.29f, offset: new Vector2(-0.04f, -0.18f)),
                        L("Title", logo, 5f, size: 0.26f, offset: new Vector2(-0.18f, 0.27f), appearAt: 0.55f),
                    }
                },
            };
        }

        // ------------------------------------------------------------------ placeholder painting

        static void PaintAll(bool force)
        {
            void Make(string name, int w, int h, Action<Raster> paint, float grain = 0.08f)
            {
                string path = $"{ArtDir}/{name}.png";
                if (!force && File.Exists(path)) return;
                var r = new Raster(w, h);
                paint(r);
                r.Grain(grain, name.GetHashCode());
                File.WriteAllBytes(path, r.ToPng());
            }

            Make("sky_day", 1600, 900, r => Sky(r, new Color(0.38f, 0.58f, 0.86f), new Color(1f, 0.86f, 0.72f), new Vector2(0.72f, 0.6f), new Color(1f, 0.95f, 0.8f), 0, 11));
            Make("sky_dusk", 1600, 900, r => Sky(r, new Color(0.16f, 0.14f, 0.34f), new Color(0.88f, 0.52f, 0.5f), new Vector2(0.3f, 0.32f), new Color(1f, 0.7f, 0.55f), 60, 12));
            Make("sky_dawn", 1600, 900, r => Sky(r, new Color(0.2f, 0.24f, 0.5f), new Color(1f, 0.76f, 0.56f), new Vector2(0.5f, 0.45f), new Color(1f, 0.88f, 0.6f), 90, 13));
            Make("isles_far", 1600, 900, r => FarIsles(r, false));
            Make("isles_far_broken", 1600, 900, r => FarIsles(r, true));
            Make("cloudsea", 1600, 900, CloudSea, 0.05f);
            Make("wisps", 1600, 900, Wisps, 0.03f);
            Make("island_gate", 1024, 1024, r => GateIsland(r, true));
            Make("island_gate_dark", 1024, 1024, r => GateIsland(r, false));
            Make("rocks", 1024, 512, Rocks);
            Make("cliff", 1600, 700, Cliff);
            Make("leaves_frame", 1600, 900, Leaves, 0.06f);
            Make("glow", 512, 512, r => r.Glow(256, 256, 256, new Color(1f, 0.85f, 0.5f, 0.85f), 2.2f), 0f);
        }

        /// <summary>Colour maths (c * 0.8f) scales alpha too; painted solids must stay solid.</summary>
        static Color Opaque(Color c) { c.a = 1f; return c; }

        static void Sky(Raster r, Color top, Color horizon, Vector2 sun, Color sunCol, int stars, int seed)
        {
            r.Fill((x, y) =>
            {
                float v = (float)y / r.H;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 1f, v));
                var c = Color.Lerp(horizon, top, t);
                // painted unevenness
                float n = N.Fbm(x / 420f, y / 260f, seed, 4);
                return c * (0.96f + n * 0.08f);
            });
            r.Glow(sun.x * r.W, sun.y * r.H, r.H * 0.75f, new Color(sunCol.r, sunCol.g, sunCol.b, 0.55f), 2.4f);
            r.Glow(sun.x * r.W, sun.y * r.H, r.H * 0.12f, new Color(1f, 1f, 0.95f, 0.8f), 1.6f);
            // soft high clouds
            var cloud = Color.Lerp(Color.white, horizon, 0.25f);
            r.Shape(0, r.H * 0.35f, r.W, r.H, (x, y) =>
            {
                float n = N.Fbm(x / 520f, y / 140f, seed + 7, 5);
                float band = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.6f, y / r.H)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1f, y / r.H)));
                return (0.58f - n * band) * 400f;
            }, (x, y) => new Color(cloud.r, cloud.g, cloud.b, 0.45f), 60f);
            var rnd = new System.Random(seed);
            for (int i = 0; i < stars; i++)
            {
                float sx = (float)rnd.NextDouble() * r.W, sy = r.H * (0.55f + 0.45f * (float)rnd.NextDouble());
                float a = 0.3f + 0.6f * (float)rnd.NextDouble();
                r.Glow(sx, sy, 2f + 5f * (float)rnd.NextDouble(), new Color(1f, 0.97f, 0.88f, a), 1.5f);
            }
        }

        static readonly Vector3[] FarIslePlaces =
        {
            new Vector3(0.12f, 0.56f, 70f), new Vector3(0.33f, 0.66f, 46f), new Vector3(0.52f, 0.5f, 90f),
            new Vector3(0.71f, 0.63f, 55f), new Vector3(0.9f, 0.53f, 66f)
        };

        static void FarIsles(Raster r, bool apart)
        {
            var haze = new Color(0.62f, 0.68f, 0.86f);
            var tops = new List<Vector2>();
            for (int i = 0; i < FarIslePlaces.Length; i++)
            {
                var p = FarIslePlaces[i];
                float x = p.x * r.W, y = p.y * r.H, w = p.z;
                if (apart) { x += (p.x - 0.5f) * r.W * 0.18f; y += (i % 2 == 0 ? -1 : 1) * r.H * 0.05f; w *= 0.85f; }
                Island(r, x, y, w, w * 1.3f, Color.Lerp(new Color(0.45f, 0.62f, 0.4f), haze, 0.55f),
                    Color.Lerp(new Color(0.5f, 0.4f, 0.42f), haze, 0.6f), 30 + i, true, 0.55f);
                tops.Add(new Vector2(x, y + w * 0.12f));
            }
            for (int i = 0; i + 1 < tops.Count; i++)
            {
                Vector2 a = tops[i], b = tops[i + 1];
                if (!apart)
                {
                    // glowing waygate links
                    r.Shape(Mathf.Min(a.x, b.x) - 20, Mathf.Min(a.y, b.y) - 20, Mathf.Max(a.x, b.x) + 20, Mathf.Max(a.y, b.y) + 20,
                        (x, y) => N.Segment(x, y, a, b) - 9f, (x, y) => new Color(1f, 0.85f, 0.5f, 0.22f), 8f);
                    r.Shape(Mathf.Min(a.x, b.x) - 6, Mathf.Min(a.y, b.y) - 6, Mathf.Max(a.x, b.x) + 6, Mathf.Max(a.y, b.y) + 6,
                        (x, y) => N.Segment(x, y, a, b) - 1.6f, (x, y) => new Color(1f, 0.93f, 0.7f, 0.95f), 1f);
                }
                else
                {
                    // broken, dim stubs
                    Vector2 m1 = Vector2.Lerp(a, b, 0.28f), m2 = Vector2.Lerp(b, a, 0.22f);
                    foreach (var (s, e) in new[] { (a, m1), (b, m2) })
                        r.Shape(Mathf.Min(s.x, e.x) - 4, Mathf.Min(s.y, e.y) - 4, Mathf.Max(s.x, e.x) + 4, Mathf.Max(s.y, e.y) + 4,
                            (x, y) => N.Segment(x, y, s, e) - 1.2f, (x, y) => new Color(0.75f, 0.72f, 0.8f, 0.45f), 1f);
                }
            }
        }

        /// <summary>A floating island: grassy dome on top, rock tapering into a jagged point below.</summary>
        static void Island(Raster r, float cx, float topY, float halfW, float depth, Color grass, Color rock, int seed, bool grassOn, float detail = 1f)
        {
            float Top(float x)
            {
                float t = (x - cx) / halfW;
                return topY + halfW * 0.1f * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)) + (N.Value(x * 0.05f / detail, 0f, seed) - 0.5f) * halfW * 0.05f;
            }
            float Bottom(float x)
            {
                float t = Mathf.Abs((x - cx) / halfW);
                return topY - depth * Mathf.Pow(Mathf.Max(0f, 1f - t), 0.85f) * (0.7f + 0.6f * N.Value(x * 0.025f / detail, 3f, seed + 1));
            }
            r.Shape(cx - halfW - 4, topY - depth * 1.4f, cx + halfW + 4, topY + halfW * 0.2f,
                (x, y) => Mathf.Max(y - Top(x), Mathf.Max(Bottom(x) - y, Mathf.Abs(x - cx) - halfW)),
                (x, y) =>
                {
                    float top = Top(x);
                    float grassLine = top - halfW * 0.08f - N.Value(x * 0.08f, y * 0.01f, seed + 2) * halfW * 0.05f;
                    if (grassOn && y > grassLine)
                        return Opaque(Color.Lerp(grass * 0.85f, grass * 1.15f, Mathf.InverseLerp(grassLine, top, y)));
                    float k = Mathf.InverseLerp(top, top - depth, y);
                    float strata = N.Fbm(x / 30f, y / 9f, seed + 4, 3);
                    var c = Color.Lerp(rock, rock * 0.55f, k) * (0.88f + strata * 0.24f);
                    // warm rim on the left edge, as if lit by the sun
                    float rim = Mathf.Clamp01(1f - (x - (cx - halfW * (1f - k))) / (halfW * 0.25f));
                    c = Color.Lerp(c, c * 1.35f, rim * 0.35f);
                    c.a = 1f;
                    return c;
                }, 1.4f);
        }

        static void Tree(Raster r, float x, float baseY, float size, Color leaf, int seed)
        {
            var trunk = new Color(0.42f, 0.3f, 0.26f);
            r.Shape(x - size * 0.08f, baseY, x + size * 0.08f, baseY + size * 0.9f,
                (px, py) => N.Box(px, py, x, baseY + size * 0.45f, size * 0.05f, size * 0.45f), (px, py) => trunk, 1.2f);
            var rnd = new System.Random(seed);
            for (int i = 0; i < 4; i++)
            {
                float ox = ((float)rnd.NextDouble() - 0.5f) * size * 0.7f, oy = size * (0.85f + 0.4f * (float)rnd.NextDouble());
                float rad = size * (0.35f + 0.18f * (float)rnd.NextDouble());
                float cx = x + ox, cy = baseY + oy;
                r.Shape(cx - rad - 2, cy - rad - 2, cx + rad + 2, cy + rad + 2,
                    (px, py) => Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy)) - rad + (N.Value(px * 0.08f, py * 0.08f, seed + i) - 0.5f) * rad * 0.25f,
                    (px, py) =>
                    {
                        float lit = Mathf.Clamp01(((px - cx) * -0.5f + (py - cy)) / rad * 0.5f + 0.5f);
                        var c = Color.Lerp(leaf * 0.7f, leaf * 1.2f, lit);
                        c.a = 1f;
                        return c;
                    }, 1.3f);
            }
        }

        static void GateIsland(Raster r, bool lit)
        {
            float cx = r.W * 0.5f, top = r.H * 0.5f, halfW = r.W * 0.42f;
            if (lit) r.Glow(cx, top + 230, 420, new Color(1f, 0.82f, 0.45f, 0.45f), 2f);
            Island(r, cx, top, halfW, r.H * 0.45f, lit ? new Color(0.46f, 0.7f, 0.4f) : new Color(0.36f, 0.42f, 0.42f),
                lit ? new Color(0.6f, 0.45f, 0.42f) : new Color(0.38f, 0.33f, 0.4f), 101, true);
            var leaf = lit ? new Color(0.36f, 0.62f, 0.36f) : new Color(0.3f, 0.38f, 0.38f);
            Tree(r, cx - halfW * 0.72f, top + 18, 95, leaf, 5);
            Tree(r, cx - halfW * 0.52f, top + 30, 70, leaf * 1.08f, 6);
            Tree(r, cx + halfW * 0.66f, top + 22, 85, leaf, 7);

            // the waygate: two pillars and an arch
            float gw = 250f, gh = 330f, thick = 44f, baseY = top + 34f;
            var stone = lit ? new Color(0.9f, 0.82f, 0.68f) : new Color(0.5f, 0.47f, 0.52f);
            float archY = baseY + gh - gw * 0.5f;
            if (lit)
            {
                // the portal itself: a swirl of gold and sky-teal
                r.Shape(cx - gw * 0.5f, baseY, cx + gw * 0.5f, archY + gw * 0.5f,
                    (x, y) => Mathf.Max(Mathf.Max(Mathf.Abs(x - cx) - (gw * 0.5f - thick * 0.6f), baseY + 4f - y),
                        y > archY ? Vector2.Distance(new Vector2(x, y), new Vector2(cx, archY)) - (gw * 0.5f - thick * 0.6f) : -1f),
                    (x, y) =>
                    {
                        float ang = Mathf.Atan2(y - archY, x - cx), d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, archY + 30));
                        float swirl = Mathf.Sin(ang * 3f + d * 0.05f) * 0.5f + 0.5f;
                        var c = Color.Lerp(new Color(0.55f, 0.88f, 0.9f), new Color(1f, 0.9f, 0.6f), swirl);
                        c = Color.Lerp(c, Color.white, Mathf.Clamp01(1f - d / 140f) * 0.6f);
                        c.a = 0.95f;
                        return c;
                    }, 2f);
            }
            float Gate(float x, float y)
            {
                float left = N.Box(x, y, cx - gw * 0.5f, baseY + (archY - baseY) * 0.5f, thick * 0.5f, (archY - baseY) * 0.5f);
                float right = N.Box(x, y, cx + gw * 0.5f, baseY + (archY - baseY) * 0.5f, thick * 0.5f, (archY - baseY) * 0.5f);
                float ring = Mathf.Max(Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(cx, archY)) - gw * 0.5f) - thick * 0.5f, archY - y);
                float d = Mathf.Min(left, Mathf.Min(right, ring));
                if (!lit)
                {
                    // a missing chunk on the arch's right shoulder and a crack down the left pillar
                    float bite = Vector2.Distance(new Vector2(x, y), new Vector2(cx + gw * 0.36f, archY + gw * 0.36f)) - 38f;
                    d = Mathf.Max(d, -bite);
                }
                return d;
            }
            r.Shape(cx - gw, baseY - 4, cx + gw, archY + gw, Gate, (x, y) =>
            {
                float k = N.Fbm(x / 14f, y / 14f, 77, 3);
                var c = stone * (0.82f + k * 0.3f);
                // gold inlay band, the game's "this is playable" colour
                if (Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(cx, archY)) - gw * 0.5f) < 5f && y > archY)
                    c = lit ? new Color(1f, 0.8f, 0.42f) : new Color(0.55f, 0.5f, 0.45f);
                c.a = 1f;
                return c;
            }, 1.3f);
            if (!lit)
            {
                Vector2 a = new Vector2(cx - gw * 0.5f + 6, archY + 40), b = new Vector2(cx - gw * 0.5f - 8, baseY + 120), c2 = new Vector2(cx - gw * 0.5f + 10, baseY + 40);
                foreach (var (s, e) in new[] { (a, b), (b, c2) })
                    r.Shape(cx - gw, baseY, cx, archY + 60, (x, y) => N.Segment(x, y, s, e) - 2.2f, (x, y) => new Color(0.15f, 0.12f, 0.18f, 0.9f), 1f);
            }
            if (lit)
            {
                r.Glow(cx, archY - 20, 180, new Color(1f, 0.95f, 0.75f, 0.45f), 2f);
                // little floating sparks round the gate
                var rnd = new System.Random(3);
                for (int i = 0; i < 26; i++)
                    r.Glow(cx + ((float)rnd.NextDouble() - 0.5f) * gw * 1.8f, baseY + (float)rnd.NextDouble() * gh * 1.2f,
                        3f + 6f * (float)rnd.NextDouble(), new Color(1f, 0.92f, 0.6f, 0.8f), 1.6f);
            }
        }

        static void CloudSea(Raster r)
        {
            var rnd = new System.Random(21);
            var puffs = new List<Vector3>();
            for (float x = -60; x < r.W + 80; x += 60f + (float)rnd.NextDouble() * 60f)
                puffs.Add(new Vector3(x, r.H * (0.3f + 0.08f * (float)rnd.NextDouble()), 70f + (float)rnd.NextDouble() * 70f));
            var light = new Color(1f, 0.98f, 0.97f);
            var shade = new Color(0.74f, 0.72f, 0.88f);
            r.Shape(0, 0, r.W, r.H * 0.6f, (x, y) =>
            {
                float d = y - r.H * 0.3f;
                foreach (var p in puffs) d = Mathf.Min(d, Vector2.Distance(new Vector2(x, y), new Vector2(p.x, p.y)) - p.z);
                return d + (N.Fbm(x / 40f, y / 40f, 22, 3) - 0.5f) * 18f;
            }, (x, y) =>
            {
                // lit tops, lavender undersides: find the nearest puff to shade it like a ball
                float best = float.MaxValue; Vector3 bp = default;
                foreach (var p in puffs)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(p.x, p.y)) - p.z;
                    if (d < best) { best = d; bp = p; }
                }
                float lit = Mathf.Clamp01((y - (bp.y - bp.z * 0.8f)) / (bp.z * 1.6f));
                var c = Color.Lerp(shade, light, Mathf.SmoothStep(0f, 1f, lit));
                c = Color.Lerp(c, shade * 0.9f, Mathf.InverseLerp(r.H * 0.22f, 0f, y) * 0.6f);
                c.a = 1f;
                return c;
            }, 3f);
        }

        static void Wisps(Raster r)
        {
            r.Shape(0, 0, r.W, r.H, (x, y) =>
            {
                float u = (float)x / r.W, v = (float)y / r.H;
                // mostly along the bottom and in the corners, clear in the middle
                float edge = Mathf.Max(Mathf.InverseLerp(0.3f, 0f, v), Mathf.Max(Mathf.InverseLerp(0.25f, 0f, u), Mathf.InverseLerp(0.75f, 1f, u)) * Mathf.InverseLerp(0.2f, 0.9f, v) * 0.8f);
                float n = N.Fbm(x / 380f, y / 70f, 41, 5);
                return (0.62f - n * Mathf.Clamp01(edge * 1.4f)) * 300f;
            }, (x, y) => new Color(1f, 0.96f, 0.95f, 0.7f), 50f);
        }

        static void Rocks(Raster r)
        {
            var rock = new Color(0.45f, 0.38f, 0.45f);
            Island(r, 220, 330, 120, 160, rock, rock, 61, false);
            Island(r, 560, 410, 70, 90, rock, rock * 0.95f, 62, false);
            Island(r, 820, 250, 95, 130, rock, rock * 1.05f, 63, false);
            Island(r, 420, 150, 40, 55, rock, rock, 64, false);
        }

        static void Cliff(Raster r)
        {
            var grass = new Color(0.5f, 0.72f, 0.4f);
            var earth = new Color(0.56f, 0.42f, 0.38f);
            float Top(float x) => r.H * 0.62f + (N.Fbm(x / 260f, 0f, 81, 3) - 0.5f) * 90f - Mathf.Pow(Mathf.Abs(x / r.W - 0.5f) * 2f, 3f) * 60f;
            r.Shape(0, 0, r.W, r.H, (x, y) => y - Top(x), (x, y) =>
            {
                float t = Top(x);
                if (y > t - 34f - N.Value(x * 0.1f, 0f, 82) * 20f)
                    return Opaque(Color.Lerp(grass * 0.85f, grass * 1.12f, Mathf.InverseLerp(t - 50f, t, y)));
                var c = Color.Lerp(earth, earth * 0.5f, Mathf.InverseLerp(t, 0f, y)) * (0.88f + N.Fbm(x / 26f, y / 10f, 83, 3) * 0.24f);
                c.a = 1f;
                return c;
            }, 1.5f);
            // tufts and flowers along the edge
            var rnd = new System.Random(84);
            for (int i = 0; i < 90; i++)
            {
                float x = (float)rnd.NextDouble() * r.W, t = Top(x);
                float rad = 6f + 10f * (float)rnd.NextDouble();
                r.Shape(x - rad, t - rad, x + rad, t + rad, (px, py) => Vector2.Distance(new Vector2(px, py), new Vector2(x, t - 2f)) - rad,
                    (px, py) => Opaque(grass * (1.05f + 0.15f * (float)(i % 3))), 1.2f);
            }
            var petals = new[] { new Color(1f, 0.85f, 0.9f), new Color(1f, 0.95f, 0.7f), new Color(0.85f, 0.88f, 1f) };
            for (int i = 0; i < 40; i++)
            {
                float x = (float)rnd.NextDouble() * r.W, t = Top(x) - 6f - (float)rnd.NextDouble() * 30f;
                var col = petals[i % petals.Length];
                r.Shape(x - 6, t - 6, x + 6, t + 6, (px, py) => Vector2.Distance(new Vector2(px, py), new Vector2(x, t)) - 3.5f, (px, py) => col, 1f);
            }
        }

        static void Leaves(Raster r)
        {
            var rnd = new System.Random(91);
            var greens = new[] { new Color(0.2f, 0.33f, 0.24f), new Color(0.26f, 0.4f, 0.27f), new Color(0.17f, 0.28f, 0.22f) };
            void Cluster(float cx, float cy, int count, float spread)
            {
                for (int i = 0; i < count; i++)
                {
                    float x = cx + ((float)rnd.NextDouble() - 0.5f) * spread, y = cy + ((float)rnd.NextDouble() - 0.5f) * spread * 0.7f;
                    float len = 70f + 60f * (float)rnd.NextDouble(), wid = len * 0.38f;
                    float ang = (float)rnd.NextDouble() * Mathf.PI * 2f;
                    float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                    var col = greens[i % greens.Length];
                    r.Shape(x - len, y - len, x + len, y + len, (px, py) =>
                    {
                        float dx = px - x, dy = py - y;
                        float u = dx * ca + dy * sa, v = -dx * sa + dy * ca;
                        // pointed leaf: ellipse narrowed toward its tip
                        float taper = 1f - Mathf.Clamp01(u / len) * 0.6f;
                        return (Mathf.Sqrt(u * u / (len * len) + v * v / (wid * wid * taper * taper)) - 1f) * wid;
                    }, (px, py) =>
                    {
                        float dx = px - x, dy = py - y;
                        float v = -dx * sa + dy * ca;
                        var c = Color.Lerp(col * 0.8f, col * 1.25f, Mathf.Clamp01(v / wid * 0.5f + 0.5f));
                        c.a = 1f;
                        return c;
                    }, 4f); // soft: these are close to the lens, a little out of focus
                }
            }
            Cluster(40, r.H - 30, 26, 380);
            Cluster(r.W - 30, r.H - 50, 22, 340);
            Cluster(-10, 40, 14, 260);
            Cluster(r.W + 10, 60, 16, 280);
        }

        // ------------------------------------------------------------------ test (play the intro, take screenshots)

        static int testFrame;
        static float testStart;
        static int shotIndex;
        static readonly float[] IntroShotTimes = { 4.5f, 9.3f, 13.9f, 22f, 29.6f, 38.3f, 47.4f, 52f };
        static readonly float[] EndingShotTimes = { 1.2f, 5.5f, 13f, 16.5f, 23.5f, 30f, 37f, 44f, 50.5f, 55f };
        static bool TestingEnding => SessionState.GetBool(TestKey + ".Ending", false);
        static float[] ShotTimes => TestingEnding ? EndingShotTimes : IntroShotTimes;
        static string ShotPrefix => TestingEnding ? "end_shot_" : "shot_";
        static readonly List<string> testErrors = new List<string>();

        [MenuItem("Tools/Puzzle Game/Story Intro/Run story ending test (screenshots)", priority = 85)]
        public static void RunEndingTest() => RunTest(true);

        public static void RunTest() => RunTest(false);

        public static void RunTest(bool ending)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[StoryIntro] Stop Play mode first."); return; }
            if (!File.Exists(ScenePath)) Build(false);
            string path = ending ? EndingScenePath : ScenePath;
            if (!File.Exists(path)) { Debug.LogWarning("[StoryIntro] No scene at " + path); return; }
            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty && !Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetString(TestKey + ".Return", active.path);
            SessionState.SetBool(TestKey + ".Ending", ending);
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            Directory.CreateDirectory(ReportDir);
            foreach (var f in Directory.GetFiles(ReportDir, ShotPrefix + "*.png")) File.Delete(f);
            SessionState.SetBool(TestKey, true);
            testFrame = 0;
            shotIndex = 0;
            testErrors.Clear();
            EditorApplication.update -= TestTick;
            EditorApplication.update += TestTick;
            EditorApplication.EnterPlaymode();
        }

        static void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) testErrors.Add(type + ": " + msg);
        }

        static void TestTick()
        {
            if (!EditorApplication.isPlaying) return;
            if (testFrame++ == 0)
            {
                testStart = Time.realtimeSinceStartup;
                Application.logMessageReceived -= OnLog;
                Application.logMessageReceived += OnLog;
                return;
            }
            float t = Time.realtimeSinceStartup - testStart;
            if (SessionState.GetBool(FlowKey, false))
            {
                if (FlowTick(t)) FinishFlow(t);
                return;
            }
            if (SessionState.GetBool(EndFlowKey, false))
            {
                if (EndFlowTick(t)) FinishEndFlow(t);
                return;
            }
            if (shotIndex < ShotTimes.Length && t >= ShotTimes[shotIndex])
            {
                ScreenCapture.CaptureScreenshot($"{ReportDir}/{ShotPrefix}{shotIndex + 1}_{ShotTimes[shotIndex]:0.#}s.png");
                shotIndex++;
            }
            bool done = shotIndex >= ShotTimes.Length && t > ShotTimes[ShotTimes.Length - 1] + 1f;
            if (!done && t < 66f) return;

            Application.logMessageReceived -= OnLog;
            var sb = new StringBuilder();
            sb.AppendLine(TestingEnding ? "# Story ending test" : "# Story intro test");
            sb.AppendLine();
            sb.AppendLine($"- Ran {t:0.0} s, {shotIndex} screenshots in {ReportDir}");
            sb.AppendLine($"- Scene at the end: {SceneManager.GetActiveScene().name} (should be {GameFlow.MainMenuScene} once the story is over)");
            sb.AppendLine($"- Errors: {testErrors.Count}");
            foreach (var e in testErrors) sb.AppendLine("  - " + e.Replace("\n", " "));
            File.WriteAllText($"{ReportDir}/{(TestingEnding ? "EndingTest" : "Test")}.md", sb.ToString());
            Debug.Log("[StoryIntro] Test finished: " + testErrors.Count + " errors. " + ReportDir + (TestingEnding ? "/EndingTest.md" : "/Test.md"));
            SessionState.SetBool(TestKey, false);
            EditorApplication.update -= TestTick;
            EditorApplication.ExitPlaymode();
        }

        // ------------------------------------------------------------------ flow test: Start Game → story → view-mode screen

        const string FlowKey = "SkyIsle.StoryIntroFlowTest";
        static int flowStep;
        static float flowAt;
        static readonly List<string> flowLog = new List<string>();

        [MenuItem("Tools/Puzzle Game/Story Intro/Run Start Game flow test", priority = 84)]
        public static void RunFlowTest()
        {
            if (EditorApplication.isPlaying) return;
            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty && !Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetString(TestKey + ".Return", active.path);
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.MainMenuScene), OpenSceneMode.Single);
            Directory.CreateDirectory(ReportDir);
            SessionState.SetBool(TestKey, true);
            SessionState.SetBool(FlowKey, true);
            flowStep = 0;
            testFrame = 0;
            flowLog.Clear();
            testErrors.Clear();
            EditorApplication.update -= TestTick;
            EditorApplication.update += TestTick;
            EditorApplication.EnterPlaymode();
        }

        static void FlowCheck(bool ok, string what) => flowLog.Add((ok ? "- [x] " : "- [ ] ") + what);

        /// <returns>true when the flow test is finished (or timed out).</returns>
        static bool FlowTick(float t)
        {
            string scene = SceneManager.GetActiveScene().name;
            ModeSelectScreen FindScreen() => UnityEngine.Object.FindAnyObjectByType<ModeSelectScreen>(FindObjectsInactive.Include);
            switch (flowStep)
            {
                case 0 when t > 3f:
                    var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
                    FlowCheck(menu, "main menu is up");
                    ScreenCapture.CaptureScreenshot($"{ReportDir}/flow_0_menu.png");
                    if (menu) menu.StartGame();
                    flowAt = t; flowStep++; break;
                case 1 when t > flowAt + 2.5f:
                    FlowCheck(scene == StoryIntroPlayer.SceneName, "Start Game opens the story (scene: " + scene + ")");
                    ScreenCapture.CaptureScreenshot($"{ReportDir}/flow_1_story.png");
                    flowAt = t; flowStep++; break;
                case 2 when t > flowAt + 2f:
                    StoryIntroPlayer.SkipAll();
                    flowAt = t; flowStep++; break;
                case 3 when t > flowAt + 4.5f:
                    var s = FindScreen();
                    FlowCheck(scene == GameFlow.MainMenuScene, "skipping returns to the menu (scene: " + scene + ")");
                    FlowCheck(s && s.IsOpen, "the view-mode screen is open on return");
                    if (s)
                    {
                        var canvas = s.GetComponentInParent<Canvas>(true);
                        flowLog.Add($"  - canvas: {(canvas ? canvas.name + " " + canvas.renderMode + " order " + canvas.sortingOrder + " enabled " + canvas.isActiveAndEnabled : "none")}");
                        foreach (var g in s.GetComponentsInChildren<CanvasGroup>(true))
                            flowLog.Add($"  - group {g.name}: alpha {g.alpha:0.00} active {g.gameObject.activeInHierarchy}");
                        foreach (var c in s.cards)
                            if (c) flowLog.Add($"  - card {c.name}: active {c.gameObject.activeInHierarchy} pos {c.anchoredPosition} scale {c.localScale}");
                        for (var p = s.transform.parent; p; p = p.parent)
                        {
                            var pg = p.GetComponent<CanvasGroup>();
                            flowLog.Add($"  - parent {p.name}: active {p.gameObject.activeSelf} scale {p.localScale}{(pg ? " alpha " + pg.alpha.ToString("0.00") : "")}");
                        }
                        flowLog.Add($"  - story overlays left: {UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length} canvases; CinematicPlaying {GameFlow.CinematicPlaying}, HoldIntros {LoadingScreen.HoldIntros}");
                    }
                    ScreenCapture.CaptureScreenshot($"{ReportDir}/flow_2_mode_select.png");
                    flowAt = t; flowStep = 10; break;
                case 10 when t > flowAt + 2f:
                    ScreenCapture.CaptureScreenshot($"{ReportDir}/flow_3_mode_select_later.png");
                    var s3 = FindScreen();
                    if (s3 && s3.IsOpen) s3.Close();
                    flowAt = t; flowStep = 4; break;
                case 4 when t > flowAt + 1.5f:
                    var m = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
                    var s4 = FindScreen();
                    flowLog.Add($"  - before 2nd Start Game: menu {(bool)m}, modeSelect wired {(m && m.modeSelect)}, open {(s4 && s4.IsOpen)}, loading busy {LoadingScreen.Busy}, dive busy {SkyDiveTransition.Busy}");
                    if (m) m.StartGame();
                    flowAt = t; flowStep++; break;
                case 5 when t > flowAt + 1.5f:
                    var s2 = FindScreen();
                    FlowCheck(scene == GameFlow.MainMenuScene && s2 && s2.IsOpen, "second Start Game goes straight to the view-mode screen (story once per launch)");
                    return true;
            }
            return t > 40f;
        }

        static void FinishFlow(float t)
        {
            Application.logMessageReceived -= OnLog;
            var sb = new StringBuilder("# Start Game → story intro flow test\n\n");
            foreach (var l in flowLog) sb.AppendLine(l);
            sb.AppendLine($"\nRan {t:0.0} s. Errors: {testErrors.Count}");
            foreach (var e in testErrors) sb.AppendLine("  - " + e.Replace("\n", " "));
            File.WriteAllText($"{ReportDir}/FlowTest.md", sb.ToString());
            Debug.Log("[StoryIntro] Flow test finished. " + ReportDir + "/FlowTest.md");
            SessionState.SetBool(FlowKey, false);
            SessionState.SetBool(TestKey, false);
            EditorApplication.update -= TestTick;
            EditorApplication.ExitPlaymode();
        }

        // ------------------------------------------------------------------ end flow test: Stage 3 portal → tunnel → ending story

        const string EndFlowKey = "SkyIsle.StoryEndingFlowTest";
        static float endTeleportAt = -1f, endLoadedAt = -1f;
        static int endShot;
        static bool endSawPortal, endSawTunnel;

        [MenuItem("Tools/Puzzle Game/Story Intro/Run Stage 3 → ending flow test", priority = 86)]
        public static void RunEndFlowTest()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[StoryIntro] Stop Play mode first."); return; }
            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty && !Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetString(TestKey + ".Return", active.path);
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[GameFlow.StageScenes.Length - 1]), OpenSceneMode.Single);
            Directory.CreateDirectory(ReportDir);
            foreach (var f in Directory.GetFiles(ReportDir, "endflow_*.png")) File.Delete(f);
            flowLog.Clear();
            testErrors.Clear();
            testFrame = 0;
            endTeleportAt = endLoadedAt = -1f;
            endShot = 0;
            endSawPortal = endSawTunnel = false;
            SessionState.SetInt(EndFlowKey + ".Progress", GameFlow.HighestUnlocked); // put back afterwards
            SessionState.SetBool(EndFlowKey, true);
            SessionState.SetBool(TestKey, true);
            EditorApplication.update -= TestTick;
            EditorApplication.update += TestTick;
            EditorApplication.EnterPlaymode();
        }

        static void EndShot(string name) => ScreenCapture.CaptureScreenshot($"{ReportDir}/endflow_{++endShot}_{name}.png");

        static bool EndFlowTick(float t)
        {
            string scene = SceneManager.GetActiveScene().name;
            if (endTeleportAt < 0f)
            {
                if (t < 5f) return false;
                // the exit gate only appears once the stage is solved: show it (its Start registers the exit)
                var portalObj = UnityEngine.Object.FindAnyObjectByType<ExitPortal>(FindObjectsInactive.Include);
                if (portalObj && !portalObj.gameObject.activeInHierarchy)
                {
                    for (var p = portalObj.transform; p; p = p.parent) if (!p.gameObject.activeSelf) p.gameObject.SetActive(true);
                    flowLog.Add("- Exit gate was hidden (stage unsolved) — shown for the test");
                    return false; // let its Start run
                }
                // walk both kids into the exit arch
                var coop = UnityEngine.Object.FindAnyObjectByType<LocalCoopSession>();
                var exit = coop ? typeof(LocalCoopSession).GetField("exit", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(coop) as Collider : null;
                if (!coop || !exit) { flowLog.Add("- [ ] Stage 3 has a co-op session and an exit (none found)"); return true; }
                // the exit only opens once the stage is solved: open it for the test
                if (!exit.enabled || !exit.gameObject.activeInHierarchy)
                {
                    exit.enabled = true;
                    for (var p = exit.transform; p; p = p.parent) if (!p.gameObject.activeSelf) p.gameObject.SetActive(true);
                    flowLog.Add("- Exit was still closed (stage unsolved) — opened it for the test");
                }
                foreach (var kid in new[] { coop.First, coop.Second })
                {
                    if (!kid) continue;
                    var body = kid.GetComponent<Rigidbody>();
                    kid.transform.position = exit.bounds.center;
                    if (body) { body.position = exit.bounds.center; body.linearVelocity = Vector3.zero; }
                }
                endTeleportAt = t;
                flowLog.Add($"- Kids placed in the exit arch at {t:0.0} s");
                return false;
            }
            float since = t - endTeleportAt;
            endSawPortal |= PortalEntry.Running;
            endSawTunnel |= PortalTunnel.Active != null;
            if (endShot == 0 && since > 1.2f) EndShot("pull");
            if (endShot == 1 && since > 3.6f) EndShot("tunnel");
            if (endShot == 2 && since > 5.6f) EndShot("rush");
            if (scene == StoryIntroPlayer.EndingSceneName && endLoadedAt < 0f)
            {
                endLoadedAt = t;
                flowLog.Add($"- Ending scene loaded {since:0.0} s after entering the arch");
            }
            if (endLoadedAt >= 0f)
            {
                if (endShot <= 3 && t - endLoadedAt > 0.4f) { while (endShot < 3) endShot++; EndShot("ending_in"); }
                if (endShot == 4 && t - endLoadedAt > 3.5f) EndShot("ending_open");
                return endShot >= 5 && t - endLoadedAt > 4f;
            }
            return since > 25f; // never got there
        }

        static void FinishEndFlow(float t)
        {
            Application.logMessageReceived -= OnLog;
            var sb = new StringBuilder("# Stage 3 portal → ending flow test\n\n");
            foreach (var l in flowLog) sb.AppendLine(l);
            void Check(bool ok, string what) => sb.AppendLine($"- [{(ok ? "x" : " ")}] {what}");
            Check(endSawPortal, "The portal pulled the kids in (PortalEntry ran)");
            Check(endSawTunnel, "The portal tunnel opened");
            Check(endLoadedAt >= 0f, "The ending story scene loaded");
            Check(Time.timeScale == 1f, $"Time runs in the ending (timeScale {Time.timeScale})");
            Check(GameFlow.HighestUnlocked >= GameFlow.StageScenes.Length, $"Progress saved (highest stage {GameFlow.HighestUnlocked})");
            sb.AppendLine($"\nRan {t:0.0} s. Errors: {testErrors.Count}");
            foreach (var e in testErrors) sb.AppendLine("  - " + e.Replace("\n", " "));
            File.WriteAllText($"{ReportDir}/EndFlowTest.md", sb.ToString());
            Debug.Log("[StoryIntro] End flow test finished. " + ReportDir + "/EndFlowTest.md");
            PlayerPrefs.SetInt("SkyIsle.HighestStage", SessionState.GetInt(EndFlowKey + ".Progress", 1)); // the tester's own progress
            PlayerPrefs.Save();
            SessionState.SetBool(EndFlowKey, false);
            SessionState.SetBool(TestKey, false);
            EditorApplication.update -= TestTick;
            EditorApplication.ExitPlaymode();
        }

        static void ReturnToScene(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode || SessionState.GetBool(TestKey, false)) return;
            string back = SessionState.GetString(TestKey + ".Return", "");
            if (string.IsNullOrEmpty(back)) return;
            SessionState.EraseString(TestKey + ".Return");
            if (File.Exists(back)) EditorSceneManager.OpenScene(back);
        }

        // ------------------------------------------------------------------ tiny raster painter

        class Raster
        {
            public readonly int W, H;
            readonly Color[] px;

            public Raster(int w, int h) { W = w; H = h; px = new Color[w * h]; }

            public void Fill(Func<int, int, Color> f)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++) { var c = f(x, y); c.a = 1f; px[y * W + x] = c; }
            }

            void Over(int i, Color c, float a)
            {
                a *= c.a;
                if (a <= 0.001f) return;
                var d = px[i];
                float oa = a + d.a * (1f - a);
                float k = d.a * (1f - a);
                px[i] = new Color((c.r * a + d.r * k) / oa, (c.g * a + d.g * k) / oa, (c.b * a + d.b * k) / oa, oa);
            }

            /// <summary>Paints where sdf (pixels, negative inside) &lt; 0, with a soft edge of <paramref name="soft"/> px.</summary>
            public void Shape(float x0, float y0, float x1, float y1, Func<float, float, float> sdf, Func<float, float, Color> color, float soft)
            {
                int ax = Mathf.Max(0, Mathf.FloorToInt(x0)), ay = Mathf.Max(0, Mathf.FloorToInt(y0));
                int bx = Mathf.Min(W - 1, Mathf.CeilToInt(x1)), by = Mathf.Min(H - 1, Mathf.CeilToInt(y1));
                for (int y = ay; y <= by; y++)
                    for (int x = ax; x <= bx; x++)
                    {
                        float d = sdf(x + 0.5f, y + 0.5f);
                        if (d > soft) continue;
                        float a = 1f - Mathf.SmoothStep(0f, 1f, (d + soft) / (2f * soft));
                        Over(y * W + x, color(x + 0.5f, y + 0.5f), a);
                    }
            }

            public void Glow(float cx, float cy, float radius, Color c, float power)
            {
                Shape(cx - radius, cy - radius, cx + radius, cy + radius, (x, y) => -1f, (x, y) =>
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) / radius;
                    var k = c;
                    k.a *= Mathf.Pow(Mathf.Clamp01(1f - d), power);
                    return k;
                }, 0.5f);
            }

            /// <summary>Watercolour-ish paper and brush texture over everything painted.</summary>
            public void Grain(float amount, int seed)
            {
                if (amount <= 0f) return;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x;
                        if (px[i].a <= 0f) continue;
                        float n = (N.Fbm(x / 55f, y / 55f, seed, 3) - 0.5f) * 2f * amount + (N.Hash(x, y, seed) - 0.5f) * amount * 0.6f;
                        var c = px[i];
                        px[i] = new Color(Mathf.Clamp01(c.r * (1f + n)), Mathf.Clamp01(c.g * (1f + n)), Mathf.Clamp01(c.b * (1f + n * 0.9f)), c.a);
                    }
            }

            public byte[] ToPng()
            {
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
                // keep the colour under transparent pixels (no dark fringes when filtered)
                tex.SetPixels(px);
                tex.Apply();
                var bytes = tex.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(tex);
                return bytes;
            }
        }

        static class N
        {
            public static float Hash(int x, int y, int seed)
            {
                unchecked
                {
                    uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                    h = (h ^ (h >> 13)) * 1274126177u;
                    return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f;
                }
            }

            public static float Value(float x, float y, int seed)
            {
                int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
                float fx = x - xi, fy = y - yi;
                fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
                float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed), c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
                return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
            }

            public static float Fbm(float x, float y, int seed, int octaves)
            {
                float sum = 0f, amp = 0.5f, norm = 0f;
                for (int i = 0; i < octaves; i++)
                {
                    sum += Value(x, y, seed + i * 17) * amp;
                    norm += amp;
                    x *= 2.03f; y *= 2.03f; amp *= 0.5f;
                }
                return sum / norm;
            }

            public static float Segment(float x, float y, Vector2 a, Vector2 b)
            {
                var p = new Vector2(x, y);
                var ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                return Vector2.Distance(p, a + ab * t);
            }

            public static float Box(float x, float y, float cx, float cy, float hx, float hy)
            {
                float qx = Mathf.Abs(x - cx) - hx, qy = Mathf.Abs(y - cy) - hy;
                return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f);
            }
        }
    }
}
