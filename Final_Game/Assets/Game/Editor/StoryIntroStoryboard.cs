using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// The story told with pictures filmed from the real stages (<see cref="StoryCapture"/>): where each captured
    /// layer goes, what it does on cue, the cards, the narration and the sounds. Also makes the intro's look
    /// assets (ink-wipe and glow materials, wipe noise, light rays).
    /// </summary>
    public static partial class StoryIntroBuilder
    {
        static readonly Color SoarColor = new Color(0.85f, 0.4f, 0.23f);   // #D9663A, as on the menu's controls card
        static readonly Color SinkColor = new Color(0.27f, 0.62f, 0.68f);  // a lighter #2F8C9C so it reads on dark
        static readonly Color Gold = new Color(0.95f, 0.78f, 0.45f);

        // ------------------------------------------------------------------ look assets

        static void ApplyLooks(StoryIntroData data)
        {
            string noisePath = Dir + "/StoryWipe_Noise.png";
            string raysPath = ArtDir + "/rays.png";
            if (!File.Exists(noisePath)) File.WriteAllBytes(noisePath, NoisePng(256));
            if (!File.Exists(raysPath)) File.WriteAllBytes(raysPath, RaysPng(1024));
            AssetDatabase.Refresh();
            if (AssetImporter.GetAtPath(noisePath) is TextureImporter ni && (ni.wrapMode != TextureWrapMode.Repeat || ni.sRGBTexture))
            {
                ni.wrapMode = TextureWrapMode.Repeat;
                ni.sRGBTexture = false;
                ni.textureCompression = TextureImporterCompression.Uncompressed;
                ni.SaveAndReimport();
            }

            data.wipeMaterial = MaterialAsset(Dir + "/StoryWipe.mat", "SkyIsle/StoryWipe", m =>
            {
                m.SetTexture("_Noise", AssetDatabase.LoadAssetAtPath<Texture2D>(noisePath));
                m.SetColor("_EdgeColor", new Color(1f, 0.78f, 0.4f));
                m.SetFloat("_Edge", 0.07f);
            });
            data.additiveMaterial = MaterialAsset(Dir + "/StoryAdditive.mat", "SkyIsle/StoryAdditive", null);
            if (!data.titleFont) data.titleFont = AssetDatabase.LoadAssetAtPath<Font>(AssetIO.Root + "/UI/Fonts/Fredoka-Bold.ttf");
            if (data.letterbox <= 0f) data.letterbox = 0.1f;
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
        }

        static Material MaterialAsset(string path, string shaderName, System.Action<Material> setup)
        {
            var shader = Shader.Find(shaderName);
            if (!shader) { Debug.LogWarning("[StoryIntro] Shader missing: " + shaderName); return null; }
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            setup?.Invoke(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Tileable fbm (value noise on a wrapped lattice), greyscale.</summary>
        static byte[] NoisePng(int size)
        {
            float V(float x, float y, int period, int seed)
            {
                int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
                float fx = x - xi, fy = y - yi;
                fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
                float H(int a, int b) => N.Hash(((a % period) + period) % period, ((b % period) + period) % period, seed);
                return Mathf.Lerp(Mathf.Lerp(H(xi, yi), H(xi + 1, yi), fx), Mathf.Lerp(H(xi, yi + 1), H(xi + 1, yi + 1), fx), fy);
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float sum = 0f, amp = 0.5f, norm = 0f;
                    for (int o = 0; o < 5; o++)
                    {
                        int period = 4 << o;
                        sum += V(x * period / (float)size, y * period / (float)size, period, 11 + o) * amp;
                        norm += amp; amp *= 0.5f;
                    }
                    float v = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.75f, sum / norm));
                    px[y * size + x] = new Color(v, v, v, 1f);
                }
            tex.SetPixels(px);
            tex.Apply();
            var bytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            return bytes;
        }

        /// <summary>Soft god-rays fanning out from the centre (drawn additively over a glowing gate).</summary>
        static byte[] RaysPng(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float beams = 0f;
                    for (int k = 0; k < 3; k++)
                        beams += Mathf.Pow(Mathf.Max(0f, Mathf.Sin(ang * (7 + k * 4) + k * 1.7f + N.Fbm(ang * 2f, k, 5, 2) * 3f)), 6f) * (0.5f - k * 0.12f);
                    float fall = Mathf.Pow(Mathf.Clamp01(1f - r), 1.6f);
                    float core = Mathf.Pow(Mathf.Clamp01(1f - r * 2.2f), 2.5f);
                    float a = Mathf.Clamp01(beams * fall * 1.4f + core * 0.8f);
                    px[y * size + x] = new Color(1f, 0.9f, 0.68f, a);
                }
            tex.SetPixels(px);
            tex.Apply();
            var bytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            return bytes;
        }

        // ------------------------------------------------------------------ captured layers → story layers

        static float K(StoryCapture.ShotInfo s) => Mathf.Tan(s.fov * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(s.displayFov * 0.5f * Mathf.Deg2Rad);

        /// <summary>A full-frame pixel position → frame-height units from the centre of the shown frame.</summary>
        static Vector2 Px(StoryCapture.ShotInfo s, float x, float y) => new Vector2((x - s.width * 0.5f) / s.height, (y - s.height * 0.5f) / s.height) * K(s);

        static StoryLayer Cap(StoryCapture.ShotInfo s, string layer, params StoryAction[] actions)
        {
            var li = s.Layer(layer);
            if (li == null) return null;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{StoryCapture.OutDir}/{li.file}");
            if (!tex) return null;
            var l = new StoryLayer
            {
                name = layer, image = tex, depth = li.depth,
                size = li.h / (float)s.height * K(s),
                offset = Px(s, li.x + li.w * 0.5f, li.y + li.h * 0.5f),
            };
            var p = s.Point(layer);
            if (p != null) { l.hasPivot = true; l.pivot = Px(s, p.x, p.y); }
            l.actions.AddRange(actions);
            return l;
        }

        /// <summary>A glow / rays sprite centred on a captured point, just in front of it.</summary>
        static StoryLayer GlowAt(StoryCapture.ShotInfo s, string point, Texture2D tex, float size, Color tint, params StoryAction[] actions)
        {
            var p = s.Point(point);
            if (p == null || p.depth <= 0.5f || !tex) return null;
            var l = new StoryLayer
            {
                name = point + " " + tex.name, image = tex, additive = true, tint = tint,
                depth = Mathf.Max(0.6f, p.depth - 0.4f), size = size, offset = Px(s, p.x, p.y), hasPivot = true,
            };
            l.pivot = l.offset;
            l.actions.AddRange(actions);
            return l;
        }

        static StoryAction Act(StoryActionType type, float at, float seconds = 0.6f, float amount = 1f, Vector2 vector = default,
                               string sound = null, float shake = 0f, StoryBurst burst = StoryBurst.None, float flash = 0f)
            => new StoryAction { type = type, at = at, seconds = seconds, amount = amount, vector = vector, sound = sound, shake = shake, burst = burst, screenFlash = flash };

        static StoryPanel Shot(StoryCapture.ShotInfo s, string title, float duration, Vector3 move, float zoom = 3f, float roll = 0f)
        {
            float d = Mathf.Max(1f, s.focus);
            return new StoryPanel
            {
                title = title, duration = duration,
                cameraFrom = Vector3.zero,
                cameraTo = new Vector3(move.x * d, move.y * d, move.z * d),
                fovFrom = s.displayFov, fovTo = s.displayFov - zoom,
                rollFrom = -roll * 0.5f, rollTo = roll * 0.5f,
                background = s.sky,
            };
        }

        static void AddLayers(StoryPanel p, params StoryLayer[] layers)
        {
            foreach (var l in layers) if (l != null) p.layers.Add(l);
        }

        static void FillCapturedStory(StoryIntroData d, StoryCapture.Manifest m)
        {
            var bustSoar = Tex(AssetIO.Root + "/UI/SinkSoar/SS_Bust_Soar_1.png");
            var bustSink = Tex(AssetIO.Root + "/UI/SinkSoar/SS_Bust_Sink_1.png");
            var ruler = Tex(AssetIO.Root + "/UI/SinkSoar/SS_Ruler.png");
            var dumbbell = Tex(AssetIO.Root + "/UI/SinkSoar/SS_Dumbbell.png");
            var logo = Tex(AssetIO.Root + "/UI/SinkSoar/SS_Logo.png");
            var glow = Art("glow");
            var rays = Art("rays");
            d.moteTexture = Tex(AssetIO.Root + "/Textures/T_SoftDot.png");
            d.dissolve = 1.3f;
            d.fadeInFromBlack = 1.6f;
            d.fadeOutToBlack = 1.8f;
            d.mouseParallax = 0.06f;
            d.letterbox = 0.1f;
            d.nextScene = GameFlow.MainMenuScene;
            d.panels = new List<StoryPanel>();

            StoryCapture.ShotInfo S(string id) => m.shots.Find(x => x.id == id);

            // 1 · the isles ---------------------------------------------------------------------------------
            var s = S("isles");
            if (s != null)
            {
                var p = Shot(s, "The isles", 8.5f, new Vector3(0.06f, 0.015f, 0.12f), 3f, 1.2f);
                p.inkWipe = false;
                p.subtitle = "เหนือทะเลเมฆ… มีหมู่เกาะลอยฟ้า|ที่เชื่อมถึงกันด้วยประตูมิติโบราณ “Waygate”";
                p.card = new StoryCard { show = true, centred = true, title = "Waygate Isles", subtitle = "หมู่เกาะลอยฟ้าเหนือทะเลเมฆ", accent = Gold, at = 0.08f, until = 0.55f };
                p.motes = 0.8f;
                AddLayers(p, Cap(s, "far"), Cap(s, "mid"),
                    GlowAt(s, "gate", glow, 0.35f, new Color(1f, 0.85f, 0.55f, 0.7f), Act(StoryActionType.Pulse, 0.05f, 2f, 0.6f)),
                    Cap(s, "near"));
                d.panels.Add(p);
            }

            // 2 · the storm ---------------------------------------------------------------------------------
            s = S("storm");
            if (s != null)
            {
                var p = Shot(s, "The storm", 8.5f, new Vector3(-0.04f, -0.01f, 0.16f), 4f, -2f);
                p.subtitle = "แต่แล้วคืนหนึ่ง พายุโหมกระหน่ำ… ประตูทุกบานดับลง|เกาะต่างๆ ถูกตัดขาดจากกัน";
                p.motes = 0.4f; p.moteColor = new Color(0.75f, 0.8f, 1f, 0.45f);
                var far = Cap(s, "far", Act(StoryActionType.Flash, 0.2f, 0.9f, 0.9f), Act(StoryActionType.Flash, 0.62f, 1.1f, 1.2f));
                if (far != null) far.tint = new Color(0.78f, 0.8f, 0.95f);
                var mid = Cap(s, "mid",
                    Act(StoryActionType.Flash, 0.2f, 0.9f, 0.6f, sound: "amb.thunder", shake: 0.35f, flash: 0.55f),
                    Act(StoryActionType.Flash, 0.62f, 1.1f, 0.8f, sound: "amb.thunder", shake: 0.55f, flash: 0.8f));
                if (mid != null) mid.tint = new Color(0.82f, 0.84f, 0.96f);
                AddLayers(p, far, mid, Cap(s, "near"));
                d.panels.Add(p);
            }

            // 3 · Soar --------------------------------------------------------------------------------------
            s = S("soar");
            if (s != null)
            {
                var p = Shot(s, "Soar", 8.5f, new Vector3(0.05f, 0.03f, 0.1f), 2f);
                p.subtitle = "เหลือเพียงเด็กสองคน… คนแรกคือ Soar|ยืดตัวได้สูงเสียดฟ้า หรือย่อจนจิ๋วนิดเดียว";
                p.card = new StoryCard { show = true, title = "SOAR", subtitle = "ยืดตัวสูง · ย่อตัวเล็ก", portrait = bustSoar, icon = ruler, accent = SoarColor, at = 0.12f, until = 0.9f };
                p.motes = 1.1f;
                AddLayers(p, Cap(s, "far"), Cap(s, "mid"),
                    Cap(s, "soar",
                        Act(StoryActionType.Grow, 0.42f, 0.7f, 1.3f, sound: "ability.grow", burst: StoryBurst.Sparkle, shake: 0.12f),
                        Act(StoryActionType.Grow, 0.8f, 0.5f, 1f / 1.3f, sound: "ability.shrink", burst: StoryBurst.Sparkle)),
                    Cap(s, "near"));
                d.panels.Add(p);
            }

            // 4 · Sink --------------------------------------------------------------------------------------
            s = S("sink");
            if (s != null)
            {
                var p = Shot(s, "Sink", 8.5f, new Vector3(-0.05f, 0.02f, 0.1f), 2f);
                p.subtitle = "คนที่สองคือ Sink|ตัวเบาเหมือนขนนก หรือหนักแน่นดั่งหินผา";
                p.card = new StoryCard { show = true, rightSide = true, title = "SINK", subtitle = "ตัวเบา · ตัวหนัก", portrait = bustSink, icon = dumbbell, accent = SinkColor, at = 0.12f, until = 0.9f };
                p.motes = 0.9f;
                AddLayers(p, Cap(s, "far"), Cap(s, "mid"),
                    Cap(s, "plate", Act(StoryActionType.Move, 0.45f, 0.35f, 1f, new Vector2(0f, -0.018f), sound: "plate.down")),
                    Cap(s, "sink",
                        Act(StoryActionType.Thump, 0.44f, 0.7f, 1.3f, sound: "ability.heavy", shake: 0.6f, burst: StoryBurst.Dust),
                        Act(StoryActionType.Move, 0.45f, 0.35f, 1f, new Vector2(0f, -0.018f))),
                    Cap(s, "near"));
                d.panels.Add(p);
            }

            // 5 · the seesaw: together they cross -------------------------------------------------------------
            s = S("seesaw");
            if (s != null)
            {
                var p = Shot(s, "Together", 10f, new Vector3(0.04f, 0.025f, 0.08f), 2f);
                p.subtitle = "คนเดียว… ข้ามไปไม่ได้|แต่ถ้าช่วยกัน ไม่มีเกาะไหนไกลเกินไป";
                p.motes = 1f;
                var plankPt = s.Point("plank"); var slamPt = s.Point("slam"); var soarPt = s.Point("soar"); var landPt = s.Point("landing");
                Vector2 plank = plankPt != null ? Px(s, plankPt.x, plankPt.y) : Vector2.zero;
                Vector2 slam = slamPt != null ? Px(s, slamPt.x, slamPt.y) : plank + new Vector2(-0.3f, 0f);
                Vector2 soar = soarPt != null ? Px(s, soarPt.x, soarPt.y) : plank + new Vector2(0.3f, 0f);
                float dir = slam.x < plank.x ? 1f : -1f;           // +angle (counter-clockwise) lowers a left-hand slam end
                const float tilt = 13f;
                float drop = Mathf.Abs(slam.x - plank.x) * Mathf.Sin(tilt * Mathf.Deg2Rad);
                Vector2 fly = landPt != null && landPt.depth > 0.5f ? Px(s, landPt.x, landPt.y) - soar : new Vector2(-dir * 0.75f, 0.25f);
                // land inside the frame (2.4:1 → x within ±1.2 frame heights), arcing up and over
                Vector2 dest = soar + fly;
                dest.x = Mathf.Clamp(dest.x, -0.9f, 0.9f);
                dest.y = Mathf.Clamp(dest.y, -0.25f, 0.28f);
                fly = dest - soar;
                AddLayers(p, Cap(s, "far"), Cap(s, "mid"),
                    Cap(s, "plank", Act(StoryActionType.Tilt, 0.34f, 1.2f, dir * tilt, sound: "mushroom.slam", shake: 0.7f)),
                    Cap(s, "sink",
                        Act(StoryActionType.Thump, 0.33f, 0.7f, 1.4f, sound: "ability.heavy", burst: StoryBurst.Dust),
                        Act(StoryActionType.Move, 0.34f, 0.25f, 1f, new Vector2(0f, -drop))),
                    Cap(s, "soar",
                        Act(StoryActionType.Launch, 0.36f, 1.5f, 1f, fly, sound: "wake.whoosh", burst: StoryBurst.Sparkle)),
                    Cap(s, "near"));
                if (landPt != null && landPt.depth > 0.5f)
                    AddLayers(p, GlowAt(s, "landing", glow, 0.25f, new Color(1f, 0.85f, 0.5f, 0.8f),
                        Act(StoryActionType.Pop, 0.5f, 0.5f), Act(StoryActionType.Flash, 0.5f, 1f, 1f, sound: "puzzle.solve", burst: StoryBurst.Sparkle)));
                d.panels.Add(p);
            }

            // 6 · the waygate opens -------------------------------------------------------------------------
            s = S("finale");
            if (s != null)
            {
                var p = Shot(s, "Waygate", 10.5f, new Vector3(0f, 0.035f, 0.14f), 4f);
                p.subtitle = "ไปด้วยกันนะ…|เปิดประตูทุกบาน แล้วพาเกาะกลับมาเชื่อมกันอีกครั้ง!";
                p.motes = 1.4f; p.moteColor = new Color(1f, 0.88f, 0.6f, 0.65f);
                AddLayers(p, Cap(s, "far"), Cap(s, "mid"),
                    Cap(s, "gate", Act(StoryActionType.Flash, 0.28f, 1.4f, 0.5f), Act(StoryActionType.Pulse, 0.35f, 2f, 0.25f)),
                    GlowAt(s, "gate", rays, 0.75f, new Color(1f, 0.88f, 0.62f, 0.45f), Act(StoryActionType.Pop, 0.29f, 1.2f), Act(StoryActionType.Pulse, 0.4f, 2f, 0.3f)),
                    GlowAt(s, "gate", glow, 0.38f, new Color(0.7f, 1f, 0.8f, 0.55f),
                        Act(StoryActionType.Pop, 0.28f, 0.6f),
                        Act(StoryActionType.Flash, 0.28f, 1.5f, 0.6f, sound: "sunseal.ignite", shake: 0.3f, burst: StoryBurst.Light, flash: 0.3f),
                        Act(StoryActionType.Pulse, 0.4f, 2f, 0.5f)),
                    Cap(s, "soar"), Cap(s, "sink"),
                    Cap(s, "near"));
                if (logo)
                {
                    var title = new StoryLayer
                    {
                        name = "Title", image = logo, depth = Mathf.Max(2f, s.focus * 0.45f), size = 0.32f, offset = new Vector2(0f, 0.02f),   // centred on screen
                        hasPivot = true, pivot = new Vector2(0f, 0.02f),
                    };
                    title.actions.Add(Act(StoryActionType.Pop, 0.58f, 0.9f, 1f, sound: "music.final_clear", burst: StoryBurst.Sparkle));
                    p.layers.Add(title);
                }
                d.panels.Add(p);
            }
        }
    }
}
