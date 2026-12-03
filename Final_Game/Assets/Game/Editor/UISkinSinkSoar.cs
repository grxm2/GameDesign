using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Sink &amp; Soar theme pieces for the UI skin: the team's logo and character drawings
    /// (Assets/Game/UI/SinkSoar), logo-style shine marks on buttons and boards, the dumbbell and
    /// height-arrow charms on board corners, sparkles, and the two kids standing on the main menu.
    /// </summary>
    public static partial class UISkin
    {
        const string ArtDir = AssetIO.Root + "/UI/SinkSoar";

        static Sprite aLogo, aAmp, aDumbbell, aRuler, aSparkle, aSinkBody, aSoarBody, aSoarHuge;
        static Sprite[] aSinkBust = new Sprite[3], aSoarBust = new Sprite[3];

        static Sprite Art(string file)
        {
            string path = ArtDir + "/" + file;
            if (AssetImporter.GetAtPath(path) is TextureImporter imp)
            {
                bool dirty = imp.textureType != TextureImporterType.Sprite || imp.mipmapEnabled
                    || imp.textureCompression != TextureImporterCompression.Uncompressed || !imp.alphaIsTransparency
                    || imp.spriteImportMode != SpriteImportMode.Single;
                if (dirty)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.alphaIsTransparency = true;
                    imp.mipmapEnabled = false;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.filterMode = FilterMode.Bilinear;
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.maxTextureSize = 2048;
                    imp.SaveAndReimport();
                }
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite) Debug.LogWarning("[UISkin] Missing Sink & Soar art: " + path);
            return sprite;
        }

        static void LoadArt()
        {
            aLogo = Art("SS_Logo.png");
            aAmp = Art("SS_Amp.png");
            aDumbbell = Art("SS_Dumbbell.png");
            aRuler = Art("SS_Ruler.png");
            aSparkle = Art("SS_Sparkle.png");
            aSinkBody = Art("SS_Sink_1.png");
            aSoarBody = Art("SS_Soar_1.png");
            aSoarHuge = Art("SS_Soar_2.png");
            for (int i = 0; i < 3; i++)
            {
                aSinkBust[i] = Art("SS_Bust_Sink_" + i + ".png");
                aSoarBust[i] = Art("SS_Bust_Soar_" + i + ".png");
            }
        }

        /// <summary>The logo's shine mark: a short white pill and a dot near the top-left of a face.</summary>
        static void Shine(RectTransform face, Color color, float h, float hostWidth, float radius)
        {
            if (hostWidth < 40f) return;
            float w = Mathf.Clamp(hostWidth * 0.12f, 14f, 44f);
            float x = Mathf.Max(radius * 0.55f, 6f) + 6f;
            var pill = Layer(face, Fx + "Shine");
            pill.anchorMin = pill.anchorMax = new Vector2(0, 1); pill.pivot = new Vector2(0, 1);
            pill.anchoredPosition = new Vector2(x, -h * 0.9f);
            pill.sizeDelta = new Vector2(w, h);
            Round(pill, new Color(color.r, color.g, color.b, 1f), h * 0.5f);
            var dot = Layer(face, Fx + "ShineDot");
            dot.anchorMin = dot.anchorMax = new Vector2(0, 1); dot.pivot = new Vector2(0, 1);
            dot.anchoredPosition = new Vector2(x + w + h * 0.7f, -h * 0.9f);
            dot.sizeDelta = new Vector2(h, h);
            Round(dot, new Color(color.r, color.g, color.b, 1f), h * 0.5f);
        }

        /// <summary>A small twinkling four-point star.</summary>
        static RectTransform Sparkle(RectTransform parent, Vector2 anchor, Vector2 pos, float size, float spin, float speed)
        {
            var rt = Host(parent, Fx + "Sparkle", anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            Ignore(rt);
            var img = Img(rt, aSparkle ? aSparkle : sLeaf, Color.white, Image.Type.Simple);
            var orn = Get<UIOrnament>(rt.gameObject);
            orn.spinSpeed = spin * 0.25f;
            orn.bobHeight = size * 0.08f;
            orn.bobSpeed = speed;
            orn.breathe = img;
            orn.breatheAlpha = new Vector2(0.55f, 1f);
            orn.breatheSpeed = speed * 1.4f;
            return rt;
        }

        /// <summary>Board corners: a Sink dumbbell top-left, a Soar height arrow top-right, and a shine on the frame.</summary>
        static void BoardCharms(RectTransform bg)
        {
            // shine on the yellow frame
            var shine = Layer(bg, Fx + "FrameShine");
            shine.anchorMin = shine.anchorMax = new Vector2(0, 1); shine.pivot = new Vector2(0, 1);
            shine.anchoredPosition = new Vector2(34, -7); shine.sizeDelta = new Vector2(46, 7);
            Round(shine, Color.white, 3.5f);
            var dot = Layer(bg, Fx + "FrameShine");
            dot.anchorMin = dot.anchorMax = new Vector2(0, 1); dot.pivot = new Vector2(0, 1);
            dot.anchoredPosition = new Vector2(86, -7); dot.sizeDelta = new Vector2(7, 7);
            Round(dot, Color.white, 3.5f);

            if (aDumbbell)
            {
                var db = Layer(bg, Fx + "Dumbbell");
                db.anchorMin = db.anchorMax = new Vector2(0, 1); db.pivot = new Vector2(0.5f, 0.5f);
                db.anchoredPosition = new Vector2(10, -6); db.sizeDelta = new Vector2(66, 53);
                db.localEulerAngles = new Vector3(0, 0, 24f);
                Img(db, aDumbbell, Color.white, Image.Type.Simple);
            }
            if (aRuler)
            {
                var ru = Layer(bg, Fx + "HeightArrow");
                ru.anchorMin = ru.anchorMax = new Vector2(1, 1); ru.pivot = new Vector2(0.5f, 0.5f);
                ru.anchoredPosition = new Vector2(-8, -10); ru.sizeDelta = new Vector2(42, 54);
                ru.localEulerAngles = new Vector3(0, 0, -14f);
                Img(ru, aRuler, Color.white, Image.Type.Simple);
            }
        }

        /// <summary>Sink and Soar, drawn by the team, standing on the main menu beside the buttons.</summary>
        static void MenuKids(Transform ui, RectTransform help)
        {
            if (!aSinkBody || !aSoarHuge) return;
            var row = Host(ui, Fx + "Kids", new Vector2(0, 0), new Vector2(0, 0), new Vector2(600, 26), new Vector2(520, 380));
            row.SetSiblingIndex(help.GetSiblingIndex());
            Ignore(row);
            Kid(row, "Soar", aSoarHuge, new Vector2(96, 0), new Vector2(240, 350), 4f, 2.1f, 0.65f, -4f);
            Kid(row, "Sink", aSinkBody, new Vector2(318, 0), new Vector2(300, 338), 3f, 2.6f, 0.75f, 5f);
            Sparkle(row, new Vector2(0, 0), new Vector2(20, 250), 38, 60f, 1.9f);
            Sparkle(row, new Vector2(0, 0), new Vector2(510, 360), 28, -50f, 2.4f);
        }

        /// <summary>"How to play" tag and the two kids' portraits peeking over the controls card.</summary>
        static void HelpCharms(RectTransform help)
        {
            var tag = Host(help, Fx + "HelpTag", new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(190, 42));
            Ignore(tag);
            Block(tag, Teal, 14, 5, 3.5f, false);
            var t = Host(tag, "Label", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(t, new Vector2(0, 5), Vector2.zero);
            var label = t.gameObject.AddComponent<Text>();
            label.text = "How to play";
            StyleText(label, 19, CreamText, TextAnchor.MiddleCenter, fBold);
            InkText(label, 2.5f, Vector2.zero, 0f);
            float x = -40f;
            foreach (var (bust, ring) in new[] { (aSinkBust[1], SinkLevels[1]), (aSoarBust[1], SoarLevels[1]) })
            {
                if (!bust) continue;
                var b = Host(help, Fx + "HelpFace", new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(64, 64));
                Ignore(b);
                Img(Host(b, "Outline", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64)), sCircle, Ink, Image.Type.Simple);
                Img(Host(b, "Ring", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(57, 57)), sCircle, ring, Image.Type.Simple);
                Img(Host(b, "Art", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(47, 47)), bust, Color.white, Image.Type.Simple);
                var orn = Get<UIOrnament>(b.gameObject);
                orn.bobHeight = 3f; orn.bobSpeed = x < -60f ? 2.2f : 2.7f;
                x -= 62f;
            }
        }

        static void Kid(RectTransform row, string name, Sprite art, Vector2 pos, Vector2 size, float bob, float speed, float delay, float tilt)
        {
            var holder = Host(row, name, new Vector2(0, 0), new Vector2(0, 0), pos, size);
            var shadow = Host(holder, "Shadow", new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 8), new Vector2(size.x * 0.62f, 26));
            Img(shadow, sCircle, H("#3B2A4A", 0.22f), Image.Type.Simple).preserveAspect = false;
            var body = Host(holder, "Art", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(body, Vector2.zero, Vector2.zero);
            body.localEulerAngles = new Vector3(0, 0, tilt);
            Img(body, art, Color.white, Image.Type.Simple);
            var orn = Get<UIOrnament>(body.gameObject);
            orn.bobHeight = bob; orn.bobSpeed = speed;
            Intro(holder, delay, new Vector2(0, -60), 0.6f, 2.2f, 0.55f);
        }
    }
}
