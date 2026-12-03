using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// UI for the playable Training Isle (the lesson card and toast driven by <see cref="TutorialDirector"/>)
    /// plus small shared helpers (keycaps, chips, portraits, text).
    /// </summary>
    public static partial class UISkin
    {
        // ------------------------------------------------------------------ pages
        static Text Txt(RectTransform parent, string name, string text, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box)
        {
            var t = Host(parent, name, anchor, new Vector2(0.5f, 0.5f), pos, box).gameObject.AddComponent<Text>();
            t.text = text;
            StyleText(t, size, color, align, fBold, 1.15f);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static RectTransform Keycap(RectTransform parent, string key, Vector2 anchor, Vector2 pos)
        {
            float w = Mathf.Max(44f, 20f + key.Length * 14f);
            var k = Host(parent, "Key_" + key, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(w, 46));
            Round(k, Ink, 11);
            var lip = Host(k, "Lip", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(lip, new Vector2(3, 3), new Vector2(-3, -3));
            Round(lip, Cream.lip, 9);
            var face = Host(k, "Face", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(face, new Vector2(3, 8), new Vector2(-3, -3));
            Round(face, Parchment, 9);
            var t = Host(face, "Label", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(t, Vector2.zero, Vector2.zero);
            var label = t.gameObject.AddComponent<Text>();
            label.text = key;
            StyleText(label, 21, TextBrown, TextAnchor.MiddleCenter, fBold);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return k;
        }

        static Pal Tint(Color c) => new Pal { face = c, lip = Color.Lerp(c, Ink, 0.3f), hi = Color.Lerp(c, Color.white, 0.55f), hover = c };

        static RectTransform Chip(RectTransform parent, string text, Color c, Vector2 anchor, Vector2 pos, float width)
        {
            var chip = Host(parent, "Chip", anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(width, 44));
            Block(chip, Tint(c), 14, 5, 3.5f, false);
            var t = Host(chip, "Label", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(t, new Vector2(0, 5), Vector2.zero);
            var label = t.gameObject.AddComponent<Text>();
            label.text = text;
            StyleText(label, 20, CreamText, TextAnchor.MiddleCenter, fBold);
            InkText(label, 2.5f, Vector2.zero, 0f);
            return chip;
        }

        static RectTransform Portrait(RectTransform parent, Sprite art, Color ring, Vector2 anchor, Vector2 pos, float size, float artScale = 1f)
        {
            var b = Host(parent, "Portrait", anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            Img(Host(b, "Shadow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(size, size)), sCircle, H("#3B2A4A", 0.22f), Image.Type.Simple);
            Img(Host(b, "Outline", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size)), sCircle, Ink, Image.Type.Simple);
            Img(Host(b, "Ring", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size - 8, size - 8)), sCircle, ring, Image.Type.Simple);
            Img(Host(b, "Fill", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size - 24, size - 24)), sCircle, Parchment, Image.Type.Simple);
            var a = Host(b, "Art", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size - 24, size - 24));
            a.localScale = Vector3.one * artScale;
            Img(a, art, Color.white, Image.Type.Simple);
            return b;
        }

        /// <summary>The material for the lesson sparkle bursts (Sprites/Default + the sparkle texture), saved once.</summary>
        public static Material SparkleParticleMaterial()
        {
            const string path = AssetIO.Root + "/Materials/SS_SparkleParticle.mat";
            var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            EnsureAssets();
            if (!mat)
            {
                mat = new Material(Shader.Find("Sprites/Default"));
                UnityEditor.AssetDatabase.CreateAsset(mat, path);
            }
            if (aSparkle) mat.mainTexture = aSparkle.texture;
            UnityEditor.EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Training Isle lesson card (top-left, replaces the objective card) and the big "Nice!" toast,
        /// wired to the scene's <see cref="TutorialDirector"/>. Rebuilt by every skin pass.
        /// </summary>
        public static void BuildLessonCard(Transform ui, TutorialDirector dir)
        {
            EnsureAssets();
            foreach (var nm in new[] { "LessonCard", "LessonToast" }) { var old = ui.Find(nm); if (old) Object.DestroyImmediate(old.gameObject); }
            var info = ui.Find("StageInfo");
            if (info) info.gameObject.SetActive(false);

            var card = Host(ui, "LessonCard", new Vector2(0, 1), new Vector2(0, 1), new Vector2(34, -50), new Vector2(800, 206));
            card.SetSiblingIndex(info ? info.GetSiblingIndex() + 1 : 0);
            var group = card.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            var bg = Host(card, Fx + "Bg", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(bg, new Vector2(56, 0), Vector2.zero);
            Card(bg, true);

            // "TRAINING · 1 / 9" tag on the top edge
            var tag = Host(card, "Tag", new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(150, -2), new Vector2(290, 46));
            Block(tag, Teal, 14, 5, 3.5f, false);
            var tl = Host(tag, "Label", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(tl, new Vector2(0, 5), Vector2.zero);
            var step = tl.gameObject.AddComponent<Text>();
            step.text = "TRAINING  ·  1 / 9";
            StyleText(step, 19, CreamText, TextAnchor.MiddleCenter, fBold);
            InkText(step, 2.5f, Vector2.zero, 0f);

            // who: a big portrait popping out of the card's left edge
            var portrait = Host(card, "Portrait", new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(70, -4), new Vector2(136, 136));
            Img(Host(portrait, "Shadow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -7), new Vector2(136, 136)), sCircle, H("#3B2A4A", 0.25f), Image.Type.Simple);
            Img(Host(portrait, "Outline", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(136, 136)), sCircle, Ink, Image.Type.Simple);
            var ring = Img(Host(portrait, "Ring", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(126, 126)), sCircle, Leaf.face, Image.Type.Simple);
            Img(Host(portrait, "Fill", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104, 104)), sCircle, Parchment, Image.Type.Simple);
            var art = Img(Host(portrait, "Art", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104, 104)), aAmp, Color.white, Image.Type.Simple);
            var shine = Host(portrait, "Shine", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-34, 40), new Vector2(20, 9));
            shine.localEulerAngles = new Vector3(0, 0, 38f);
            Round(shine, Color.white, 4.5f);

            var title = Txt(card, "Title", "Meet Soar & Sink", 36, TextBrown, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(456, -62), new Vector2(580, 50));
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            var body = Txt(card, "Body", "", 22, TextBrown, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(456, -128), new Vector2(580, 84));
            body.font = fSemi;
            body.lineSpacing = 1.12f;

            int n = dir.lessons != null ? dir.lessons.Length : 9;
            var dots = new Image[n];
            for (int i = 0; i < n; i++)
            {
                var d = Host(card, "Dot" + i, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-30 - (n - 1 - i) * 24, 22), new Vector2(16, 16));
                Img(d, sCircle, Ink, Image.Type.Simple);
                dots[i] = Img(Host(d, "Fill", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(11, 11)), sCircle, H("#E7DDF0"), Image.Type.Simple);
            }
            Intro(card, 0.2f, new Vector2(-40, 0), 0.9f, 1.6f);

            // "Nice!" toast
            var toast = Host(ui, "LessonToast", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(700, 150));
            toast.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            var tt = Host(toast, "Label", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(tt, Vector2.zero, Vector2.zero);
            var toastLabel = tt.gameObject.AddComponent<Text>();
            toastLabel.text = "Nice!";
            StyleText(toastLabel, 96, CreamText, TextAnchor.MiddleCenter, fBold);
            toastLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            var o = Get<CozyTextOutline>(toastLabel.gameObject);
            o.outlineColor = Leaf.lip; o.width = 8f; o.samples = 16;
            o.shadowColor = new Color(Ink.r, Ink.g, Ink.b, 0.5f); o.shadowOffset = new Vector2(0, -10);
            Sparkle(toast, new Vector2(0, 0.5f), new Vector2(70, 40), 56, 120f, 3f);
            Sparkle(toast, new Vector2(1, 0.5f), new Vector2(-70, -30), 46, -120f, 3.4f);
            Sparkle(toast, new Vector2(0.5f, 1), new Vector2(150, 10), 34, 90f, 2.6f);
            toast.gameObject.SetActive(false);

            dir.card = group;
            dir.cardRect = card;
            dir.stepLabel = step;
            dir.titleLabel = title;
            dir.bodyLabel = body;
            dir.portraitArt = art;
            dir.portraitRing = ring;
            dir.dots = dots;
            dir.soarArt = aSoarBust[1];
            dir.sinkArt = aSinkBust[1];
            dir.bothArt = aAmp;
            dir.soarColor = SoarLevels[1];
            dir.sinkColor = SinkLevels[1];
            dir.bothColor = Leaf.face;
            dir.dotTodo = H("#E7DDF0");
            dir.dotDone = SoarLevels[0];
            dir.toast = toast;
            dir.toastLabel = toastLabel;
            UnityEditor.EditorUtility.SetDirty(dir);
        }
    }
}
