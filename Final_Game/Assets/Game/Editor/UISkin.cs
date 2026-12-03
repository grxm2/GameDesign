using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Cozy UI skin: flat colours, thick brown outlines, parchment cards in wooden frames,
    /// ribbon banners and chunky squishy buttons. Palette is pulled from the game itself
    /// (sage islands, teal/peach sky, warm bridge wood). Restyles the generated UI in place and
    /// keeps every button listener and HUD reference. Safe to run repeatedly.
    /// </summary>
    public static partial class UISkin
    {
        const string Dir = AssetIO.Root + "/UI/Skin";
        const string FontDir = AssetIO.Root + "/UI/Fonts";
        const string Fx = "fx_";

        // ------------------------------------------------------------------ palette
        static Color H(string hex, float a = 1f)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            c.a = a;
            return c;
        }

        static readonly Color Ink = H("#4B3328");
        static readonly Color TextBrown = H("#5B3D2B");
        static readonly Color TextSoft = H("#8A6A4E");
        static readonly Color Parchment = H("#FFF4DF");
        static readonly Color ParchLip = H("#E9D2AC");
        static readonly Color Stitch = H("#E2C59A");
        static readonly Color Wood = H("#CC9363");
        static readonly Color WoodLip = H("#9C6841");
        static readonly Color WoodHi = H("#DFAD7C");
        static readonly Color CreamText = H("#FFF7E8");

        struct Pal
        {
            public Color face, lip, hi, hover;
            public Pal(string f, string l, string h, string hv) { face = H(f); lip = H(l); hi = H(h); hover = H(hv); }
        }

        static readonly Pal Leaf = new Pal("#8DC26F", "#5E9147", "#B4DC95", "#9CD17E");
        static readonly Pal Cream = new Pal("#FFF4DF", "#DCC29A", "#FFFFFF", "#FFFAF0");
        static readonly Pal Rose = new Pal("#EF9B7F", "#C46A54", "#F8C2AC", "#F5AA90");
        static readonly Pal Teal = new Pal("#7FC6C1", "#4E918D", "#AADDD9", "#8FD2CD");
        static readonly Pal Sun = new Pal("#F4B860", "#C9823A", "#FBD9A0", "#F7C578");
        static readonly Pal Slot = new Pal("#F3E1C0", "#E2C9A0", "#F9EBD3", "#F3E1C0");

        public enum Style { Primary, Secondary, Danger }

        static Pal PalOf(Style s) => s == Style.Primary ? Leaf : s == Style.Danger ? Rose : Cream;

        // ------------------------------------------------------------------ assets
        static Sprite sSolid, sRing, sGem, sTailFull, sTailFill, sCircle;
        static Font fBold, fSemi;

        static Texture2D Make(int w, int h, System.Func<float, float, Color> f)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = f(x + 0.5f, y + 0.5f);
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static float RoundedSdf(float x, float y, float hw, float hh, float r)
        {
            float qx = Mathf.Abs(x) - (hw - r);
            float qy = Mathf.Abs(y) - (hh - r);
            return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        static float PolySdf(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i], w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }

        static Sprite Save(Texture2D tex, string file, int border)
        {
            string path = Dir + "/" + file;
            AssetIO.SavePng(tex, path, imp =>
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spriteBorder = new Vector4(border, border, border, border);
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.filterMode = FilterMode.Bilinear;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
            });
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void EnsureAssets()
        {
            fBold = AssetDatabase.LoadAssetAtPath<Font>(FontDir + "/Fredoka-Bold.ttf");
            fSemi = AssetDatabase.LoadAssetAtPath<Font>(FontDir + "/Fredoka-SemiBold.ttf");
            if (!fBold) fBold = AssetDatabase.LoadAssetAtPath<Font>(LibraryBuilder.InstructorFontPath);
            if (!fSemi) fSemi = fBold;
            if (sSolid && sRing && sGem && sTailFull && sTailFill && sCircle && IconsReady) return;

            // Rounded rect, radius 32 (display radius is set per-image with pixelsPerUnitMultiplier).
            sSolid = Save(Make(128, 128, (x, y) =>
                new Color(1, 1, 1, Mathf.Clamp01(0.5f - RoundedSdf(x - 64, y - 64, 64, 64, 32)))), "Cozy_Solid.png", 40);

            sRing = Save(Make(128, 128, (x, y) =>
            {
                float d = RoundedSdf(x - 64, y - 64, 62, 62, 30);
                return new Color(1, 1, 1, Mathf.Clamp01(1.5f - Mathf.Abs(d + 1.5f)));
            }), "Cozy_Ring.png", 40);

            sCircle = Save(Make(128, 128, (x, y) =>
                new Color(1, 1, 1, Mathf.Clamp01(63.5f - new Vector2(x - 64, y - 64).magnitude))), "Cozy_Circle.png", 0);

            // Flat faceted gem with a thick ink outline (colours baked in).
            var gem = new[] { new Vector2(48, 106), new Vector2(88, 66), new Vector2(48, 6), new Vector2(8, 66) };
            Color ink = Ink, g1 = H("#FFF0B0"), g2 = H("#FFD35C"), g3 = H("#F5B53E"), g4 = H("#D98F2D");
            sGem = Save(Make(96, 112, (x, y) =>
            {
                float d = PolySdf(new Vector2(x, y), gem);
                if (d > 0.5f) return Color.clear;
                Color c;
                if (d > -6f) c = ink;
                else if (Mathf.Abs(y - 66f) < 1.6f) c = Color.Lerp(g4, ink, 0.35f);
                else if (y > 66f) c = x < 48f ? g1 : g2;
                else c = x < 48f ? g3 : g4;
                float sx = x - 32f, sy = y - 80f;
                if (Mathf.Abs(sx) + Mathf.Abs(sy) < 7f) c = Color.white;
                c.a = Mathf.Clamp01(0.5f - d);
                return c;
            }), "Cozy_Gem.png", 0);

            // Ribbon tail (notched), as full shape + 4px-eroded fill so each can be tinted.
            var tail = new[] { new Vector2(4, 62), new Vector2(82, 62), new Vector2(82, 6), new Vector2(4, 6), new Vector2(24, 34) };
            sTailFull = Save(Make(84, 68, (x, y) => new Color(1, 1, 1, Mathf.Clamp01(0.5f - PolySdf(new Vector2(x, y), tail)))), "Cozy_TailFull.png", 0);
            sTailFill = Save(Make(84, 68, (x, y) => new Color(1, 1, 1, Mathf.Clamp01(-3.5f - PolySdf(new Vector2(x, y), tail)))), "Cozy_TailFill.png", 0);
            BuildIcons();
        }

        // ------------------------------------------------------------------ menu entry
        [MenuItem("Tools/Puzzle Game/Apply cozy UI skin", priority = 45)]
        public static void ApplyAll()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string previous = EditorSceneManager.GetActiveScene().path;
            EnsureAssets();
            BuildLoadingScreen();

            var scenes = new List<string> { GameFlow.MainMenuScene };
            scenes.AddRange(GameFlow.StageScenes);
            foreach (var name in scenes)
            {
                var scene = EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(name), OpenSceneMode.Single);
                var ui = GameObject.Find("UI");
                if (!ui) { Debug.LogWarning("[UISkin] No UI canvas in " + name); continue; }
                if (name == GameFlow.MainMenuScene) SkinMainMenu(ui.transform);
                else SkinHud(ui.transform);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            if (!string.IsNullOrEmpty(previous) && !Application.isBatchMode) EditorSceneManager.OpenScene(previous);
            Debug.Log("[UISkin] Cozy UI skin applied to " + scenes.Count + " scenes.");
        }

        [MenuItem("Tools/Puzzle Game/Apply cozy UI skin (skip Stage 2)", priority = 47)]
        public static void ApplySkipStage2()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string previous = EditorSceneManager.GetActiveScene().path;
            sSolid = null;
            EnsureAssets();
            BuildLoadingScreen();
            var scenes = new List<string> { GameFlow.MainMenuScene };
            foreach (var n in GameFlow.StageScenes) if (n != "Stage2_AncientRuins") scenes.Add(n);
            foreach (var name in scenes)
            {
                var scene = EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(name), OpenSceneMode.Single);
                var ui = GameObject.Find("UI");
                if (!ui) { Debug.LogWarning("[UISkin] No UI canvas in " + name); continue; }
                if (name == GameFlow.MainMenuScene) SkinMainMenu(ui.transform);
                else SkinHud(ui.transform);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            if (!string.IsNullOrEmpty(previous) && !Application.isBatchMode) EditorSceneManager.OpenScene(previous);
            Debug.Log("[UISkin] Cozy UI skin applied to " + scenes.Count + " scenes (Stage 2 skipped).");
        }

        /// <summary>Removes everything a previous skin pass added, keeping the real UI objects.</summary>
        static void Prepare(Transform ui)
        {
            EnsureAssets();
            foreach (var b in ui.GetComponentsInChildren<Button>(true)) Rescue(b.transform, "Label", "StageName");
            var info = ui.Find("StageInfo");
            if (info) Rescue(info, "StageLabel");
            var all = new List<Transform>(ui.GetComponentsInChildren<Transform>(true));
            foreach (var t in all)
                if (t && t != ui && t.name.StartsWith(Fx)) Object.DestroyImmediate(t.gameObject);
            foreach (var c in ui.GetComponentsInChildren<UIIntro>(true)) Object.DestroyImmediate(c);
            foreach (var c in ui.GetComponentsInChildren<UIOrnament>(true)) Object.DestroyImmediate(c);
            foreach (var c in ui.GetComponentsInChildren<UIButtonFX>(true)) Object.DestroyImmediate(c);
            foreach (var c in ui.GetComponentsInChildren<Mask>(true)) Object.DestroyImmediate(c);
            foreach (var t in ui.GetComponentsInChildren<Text>(true))
            {
                t.font = fSemi;
                t.transform.localEulerAngles = Vector3.zero;
            }
        }

        // ------------------------------------------------------------------ main menu
        public static void SkinMainMenu(Transform ui)
        {
            Prepare(ui);
            var menu = Object.FindAnyObjectByType<MainMenuController>();

            var col = (RectTransform)ui.Find("MenuColumn");
            col.anchoredPosition = new Vector2(110, 24);
            col.sizeDelta = new Vector2(760, 820);

            // Title: chunky cream lettering with a thick brown outline, slightly tilted.
            var title = col.Find("Title").GetComponent<Text>();
            Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(-4, 6), new Vector2(1000, 140));
            title.text = "Waygate Isles";
            StyleText(title, 118, Parchment, TextAnchor.MiddleLeft, fBold);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.rectTransform.localEulerAngles = new Vector3(0, 0, 2f);
            InkText(title, 7f, new Vector2(0, -9), 0.55f);
            Intro(title, 0.05f, new Vector2(0, 30), 0.85f, 1.8f);

            // Subtitle on a teal tag.
            var sub = col.Find("Subtitle").GetComponent<Text>();
            var tag = Host(col, Fx + "SubtitleTag", new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -142), new Vector2(440, 50));
            tag.SetSiblingIndex(sub.transform.GetSiblingIndex());
            Block(tag, Teal, 16, 5, 3.5f, true);
            Place(sub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -142), new Vector2(440, 45));
            sub.text = "a floating-isle puzzle adventure";
            StyleText(sub, 23, CreamText, TextAnchor.MiddleCenter, fBold);
            InkText(sub, 2.5f, Vector2.zero, 0f);
            Intro(tag, 0.2f, new Vector2(-30, 0));
            Intro(sub, 0.2f, new Vector2(-30, 0));

            // Stage select, mode toggle and progress are gone from the front page:
            // the game is played in order, and the player count lives in Settings.
            foreach (var n in new[] { "PlayerCountButton", "Stage1Button", "Stage2Button", "Stage3Button", "StageSelectLabel", "ProgressLabel" })
            {
                var t = col.Find(n);
                if (t) t.gameObject.SetActive(false);
            }

            // Wooden board with the three main buttons.
            var board = Host(col, Fx + "Board", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -210), new Vector2(460, 386));
            board.SetSiblingIndex(sub.transform.GetSiblingIndex() + 1);
            Board(board);
            Intro(board, 0.15f, new Vector2(0, -30), 0.94f, 1.4f);

            var start = col.Find("StartButton").GetComponent<Button>();
            SkinButton(start, Style.Primary, new Vector2(36, -248), new Vector2(388, 102), 40, "Start Game");
            start.GetComponent<UIButtonFX>().idlePulse = true;
            Intro(start, 0.28f, new Vector2(0, -20));

            var settings = col.Find("SettingsButton");
            var settingsButton = settings ? settings.GetComponent<Button>() : NewButton(col, "SettingsButton", menu ? (UnityEngine.Events.UnityAction)menu.OpenSettings : null);
            settingsButton.transform.SetSiblingIndex(start.transform.GetSiblingIndex() + 1);
            SkinButton(settingsButton, Style.Secondary, new Vector2(36, -368), new Vector2(388, 86), 32, "Settings");
            Intro(settingsButton, 0.34f, new Vector2(0, -20));

            var quit = col.Find("QuitButton").GetComponent<Button>();
            SkinButton(quit, Style.Danger, new Vector2(36, -472), new Vector2(388, 86), 32, "Quit");
            Intro(quit, 0.4f, new Vector2(0, -20));

            // Controls note card, bottom right.
            var help = (RectTransform)ui.Find("HowToPlay");
            Place(help, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-44, 48), new Vector2(610, 168));
            Card(help, true);
            var helpText = help.Find("Text").GetComponent<Text>();
            var hrt = helpText.rectTransform;
            hrt.anchorMin = Vector2.zero; hrt.anchorMax = Vector2.one; hrt.pivot = new Vector2(0.5f, 0.5f);
            hrt.offsetMin = new Vector2(34, 22); hrt.offsetMax = new Vector2(-26, -18);
            StyleText(helpText, 20, TextBrown, TextAnchor.MiddleLeft, fSemi, 1.15f);
            Intro(help, 0.55f, new Vector2(0, -30));

            BuildSettings(ui, menu);
            if (menu) BuildModeSelect(ui, menu);
        }

        /// <summary>Plain uGUI button with a Label child and a persistent click listener.</summary>
        static Button NewButton(Transform parent, string name, UnityEngine.Events.UnityAction action)
        {
            var rt = Host(parent, name, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(200, 80));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sSolid; img.type = Image.Type.Sliced; img.color = Color.clear;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var label = Host(rt, "Label", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 80)).gameObject.AddComponent<Text>();
            label.font = fSemi;
            label.text = name;
            if (action != null) UnityEditor.Events.UnityEventTools.AddPersistentListener(b.onClick, action);
            return b;
        }

        // ------------------------------------------------------------------ settings
        static void BuildSettings(Transform ui, MainMenuController menu)
        {
            var old = ui.Find("SettingsPanel");
            if (old) Object.DestroyImmediate(old.gameObject);
            if (!menu) return;

            var panel = Host(ui, "SettingsPanel", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(panel, Vector2.zero, Vector2.zero);
            panel.SetAsLastSibling();
            var dim = panel.gameObject.AddComponent<Image>();
            dim.raycastTarget = true;
            Overlay(panel);

            var box = Host(panel, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(700, 540));
            box.gameObject.AddComponent<Image>();
            Board(box);
            Intro(box, 0f, new Vector2(0, -30), 0.85f, 1.8f, 0.4f);
            var title = Host(box, "Title", new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 64)).gameObject.AddComponent<Text>();
            Ribbon(box, title, "Settings", Teal, 330);

            float y = -112f;
            RowLabel(box, "Volume", y);
            menu.volumeSlider = CozySlider(box, new Vector2(300, y - 10), new Vector2(340, 54), menu.SetVolume);

            y -= 96f;
            RowLabel(box, "Fullscreen", y);
            var full = NewButton(box, "FullscreenButton", menu.ToggleFullscreen);
            SkinButton(full, Style.Secondary, new Vector2(300, y + 4), new Vector2(340, 74), 26, "On");
            menu.fullscreenLabel = full.GetComponentInChildren<Text>();

            var note = Host(box, "Note", new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, y - 82), new Vector2(580, 36)).gameObject.AddComponent<Text>();
            note.text = "Co-op: two players share one keyboard.";
            StyleText(note, 19, TextSoft, TextAnchor.MiddleLeft, fSemi);

            var back = NewButton(box, "BackButton", menu.CloseSettings);
            var brt = (RectTransform)back.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0); brt.pivot = new Vector2(0.5f, 0);
            SkinButton(back, Style.Primary, new Vector2(0, 52), new Vector2(300, 86), 32, "Back");

            foreach (var t in panel.GetComponentsInChildren<Text>(true)) if (!t.font) t.font = fSemi;
            menu.settingsPanel = panel.gameObject;
            EditorUtility.SetDirty(menu);
            panel.gameObject.SetActive(false);
        }

        static void RowLabel(RectTransform box, string text, float y)
        {
            var t = Host(box, text + "Label", new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, y), new Vector2(230, 70)).gameObject.AddComponent<Text>();
            t.text = text;
            StyleText(t, 30, TextBrown, TextAnchor.MiddleLeft, fBold);
        }

        /// <summary>Chunky slider: inset parchment track, leaf-green fill, round cream knob.</summary>
        static Slider CozySlider(RectTransform parent, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction<float> onChange)
        {
            var rt = Host(parent, "VolumeSlider", new Vector2(0, 1), new Vector2(0, 1), pos, size);
            var slider = rt.gameObject.AddComponent<Slider>();

            float th = 30f;
            var track = Host(rt, "Track", new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            track.anchorMin = new Vector2(0, 0.5f); track.anchorMax = new Vector2(1, 0.5f);
            track.sizeDelta = new Vector2(0, th); track.anchoredPosition = Vector2.zero;
            Round(track, Ink, th * 0.5f);
            var trackIn = Host(track, "Inset", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(trackIn, new Vector2(4, 4), new Vector2(-4, -4));
            Round(trackIn, ParchLip, th * 0.5f - 4f);

            var fillArea = Host(track, "Fill Area", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(fillArea, new Vector2(4, 4), new Vector2(-4, -4));
            var fill = Host(fillArea, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(fill, Vector2.zero, Vector2.zero);
            Round(fill, Leaf.face, th * 0.5f - 4f);
            var fillHi = Host(fill, "Hi", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            fillHi.anchorMin = new Vector2(0, 1); fillHi.anchorMax = new Vector2(1, 1); fillHi.pivot = new Vector2(0.5f, 1);
            fillHi.offsetMin = new Vector2(6, -9); fillHi.offsetMax = new Vector2(-6, -4);
            Round(fillHi, Leaf.hi, 2.5f);

            var handleArea = Host(rt, "Handle Slide Area", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(handleArea, new Vector2(22, 0), new Vector2(-22, 0));
            var handle = Host(handleArea, "Handle", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            handle.anchorMin = new Vector2(0, 0); handle.anchorMax = new Vector2(0, 1);
            handle.sizeDelta = new Vector2(48, 0);
            var hit = Img(handle, sCircle, Color.clear, Image.Type.Simple);
            hit.raycastTarget = true;
            var knobOl = Host(handle, "Outline", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48, 48));
            Img(knobOl, sCircle, Ink, Image.Type.Simple);
            var knobLip = Host(handle, "Lip", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(40, 40));
            Img(knobLip, sCircle, Cream.lip, Image.Type.Simple);
            var knob = Host(handle, "Face", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 3), new Vector2(36, 36));
            Img(knob, sCircle, Cream.face, Image.Type.Simple);

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = knob.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f; slider.maxValue = 1f; slider.value = 1f;
            var cb = slider.colors;
            cb.normalColor = Color.white; cb.highlightedColor = new Color(1f, 0.97f, 0.9f); cb.pressedColor = new Color(0.92f, 0.86f, 0.76f);
            cb.selectedColor = Color.white;
            slider.colors = cb;
            UnityEditor.Events.UnityEventTools.AddPersistentListener(slider.onValueChanged, onChange);
            return slider;
        }

        static void SkinStageTile(Button b, int number, Vector2 pos, Vector2 size)
        {
            SkinButton(b, Style.Secondary, pos, size, 52, number.ToString());
            var face = b.GetComponent<UIButtonFX>().face;

            var slot = Host(face, Fx + "Slot", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(size.x - 28, 80));
            slot.SetSiblingIndex(1);
            Round(slot, Slot.lip, 14);
            var slotFill = Host(slot, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(slotFill, new Vector2(0, 4), Vector2.zero);
            Round(slotFill, Slot.face, 14);

            var label = face.Find("Label").GetComponent<Text>();
            var lr = label.rectTransform;
            Place(lr, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(size.x - 28, 78));
            StyleText(label, 52, H("#C07A45"), TextAnchor.MiddleCenter, fBold);
            InkText(label, 0f, new Vector2(0, -3), 0.25f);

            var name = face.Find("StageName").GetComponent<Text>();
            var nrt = name.rectTransform;
            nrt.anchorMin = new Vector2(0, 0); nrt.anchorMax = new Vector2(1, 0); nrt.pivot = new Vector2(0.5f, 0);
            nrt.anchoredPosition = new Vector2(0, 8); nrt.sizeDelta = new Vector2(-12, 42);
            StyleText(name, 17, TextBrown, TextAnchor.MiddleCenter, fBold, 0.9f);
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            name.text = GameFlow.StageTitles[number - 1];
            name.transform.SetAsLastSibling();
        }

        // ------------------------------------------------------------------ in-stage HUD
        public static void SkinHud(Transform ui)
        {
            Prepare(ui);

            // Objective card with a teal stage tag sitting on its top edge.
            var info = (RectTransform)ui.Find("StageInfo");
            Place(info, new Vector2(0, 1), new Vector2(0, 1), new Vector2(32, -46), new Vector2(620, 110));
            var infoBg = Host(info, Fx + "Bg", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(infoBg, Vector2.zero, Vector2.zero);
            infoBg.SetSiblingIndex(0);
            Ignore(infoBg);
            Card(infoBg, false);
            var rootImg = Get<Image>(info.gameObject);
            rootImg.sprite = null; rootImg.color = Color.clear; rootImg.raycastTarget = false;

            var layout = Get<VerticalLayoutGroup>(info.gameObject);
            layout.padding = new RectOffset(30, 26, 34, 28);
            layout.spacing = 0;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            var fit = Get<ContentSizeFitter>(info.gameObject);
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            var tag = Host(info, Fx + "StageTag", new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(22, -2), new Vector2(300, 46));
            Ignore(tag);
            var tagBg = Host(tag, Fx + "TagBg", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(tagBg, Vector2.zero, Vector2.zero);
            Ignore(tagBg);
            Block(tagBg, Teal, 14, 5, 3.5f, false);
            var hl = Get<HorizontalLayoutGroup>(tag.gameObject);
            hl.padding = new RectOffset(20, 20, 2, 7);
            hl.childControlWidth = true; hl.childControlHeight = true;
            hl.childForceExpandWidth = false; hl.childForceExpandHeight = true;
            hl.childAlignment = TextAnchor.MiddleCenter;
            Get<ContentSizeFitter>(tag.gameObject).horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var stageLabel = info.Find("StageLabel").GetComponent<Text>();
            stageLabel.transform.SetParent(tag, false);
            StyleText(stageLabel, 20, CreamText, TextAnchor.MiddleCenter, fBold);
            stageLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkText(stageLabel, 2.5f, Vector2.zero, 0f);

            var objective = info.Find("ObjectiveLabel").GetComponent<Text>();
            StyleText(objective, 24, TextBrown, TextAnchor.UpperLeft, fBold, 1.05f);
            objective.horizontalOverflow = HorizontalWrapMode.Wrap;
            Intro(info, 0.1f, new Vector2(0, 30), 0.9f, 1.6f);

            // Top-right buttons with little key chips.
            var restart = ui.Find("RestartButton").GetComponent<Button>();
            SkinButton(restart, Style.Secondary, new Vector2(-32, -30), new Vector2(196, 66), 22, "Restart", "R");
            Intro(restart, 0.2f, new Vector2(0, 30));
            var pause = ui.Find("PauseButton").GetComponent<Button>();
            SkinButton(pause, Style.Secondary, new Vector2(-244, -30), new Vector2(196, 66), 22, "Pause", "Esc");
            Intro(pause, 0.25f, new Vector2(0, 30));

            // Hint toast.
            var hint = (RectTransform)ui.Find("Hint");
            Place(hint, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 98), new Vector2(1000, 80));
            Card(hint, false);
            var badge = Host(hint, Fx + "LeafBadge", new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(48, 4), new Vector2(54, 54));
            Img(badge, sCircle, Ink, Image.Type.Simple);
            var badgeFill = Host(badge, "Fill", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46, 46));
            Img(badgeFill, sCircle, Teal.face, Image.Type.Simple);
            var leaf = Host(badge, "Leaf", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1, 1), new Vector2(30, 38));
            leaf.localEulerAngles = new Vector3(0, 0, -28f);
            Img(leaf, sLeaf, Color.white, Image.Type.Simple);
            var leafOrn = Get<UIOrnament>(leaf.gameObject);
            leafOrn.bobHeight = 2f; leafOrn.bobSpeed = 2.4f;
            var hintLabel = hint.Find("HintLabel").GetComponent<Text>();
            var hlr = hintLabel.rectTransform;
            hlr.anchorMin = Vector2.zero; hlr.anchorMax = Vector2.one; hlr.pivot = new Vector2(0.5f, 0.5f);
            hlr.offsetMin = new Vector2(80, 10); hlr.offsetMax = new Vector2(-36, -6);
            StyleText(hintLabel, 23, TextBrown, TextAnchor.MiddleCenter, fBold);
            hintLabel.transform.SetAsLastSibling();

            // Controls strip.
            var controls = ui.Find("ControlsHint").GetComponent<Text>();
            var crt = controls.rectTransform;
            var bar = Host(ui, Fx + "ControlsBar", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(1320, 50));
            bar.SetSiblingIndex(crt.GetSiblingIndex());
            Block(bar, Cream, 18, 5, 3.5f, true, false);
            Place(crt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(1300, 42));
            StyleText(controls, 18, TextBrown, TextAnchor.MiddleCenter, fBold);
            controls.horizontalOverflow = HorizontalWrapMode.Overflow;
            controls.text = "WASD / Arrows walk   ·   Space jump   ·   E interact   ·   Q puzzle reset   ·   R restart   ·   Esc pause";

            AbilityCards(ui);

            // Pause screen.
            var pauseRoot = (RectTransform)ui.Find("PausePanel");
            Overlay(pauseRoot);
            var pbox = (RectTransform)pauseRoot.Find("Box");
            Place(pbox, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(560, 500));
            Board(pbox);
            Intro(pbox, 0f, new Vector2(0, -30), 0.85f, 1.8f, 0.4f);
            var ptitle = pbox.Find("Title").GetComponent<Text>();
            Ribbon(pbox, ptitle, "Paused", Teal, 320);
            SkinButton(pbox.Find("ResumeButton").GetComponent<Button>(), Style.Primary, new Vector2(0, -116), new Vector2(380, 92), 32);
            SkinButton(pbox.Find("RestartButton").GetComponent<Button>(), Style.Secondary, new Vector2(0, -232), new Vector2(380, 80), 27, "Restart Stage");
            SkinButton(pbox.Find("MenuButton").GetComponent<Button>(), Style.Danger, new Vector2(0, -336), new Vector2(380, 80), 27);
            Intro(pbox.Find("ResumeButton"), 0.1f, new Vector2(0, -18));
            Intro(pbox.Find("RestartButton"), 0.15f, new Vector2(0, -18));
            Intro(pbox.Find("MenuButton"), 0.2f, new Vector2(0, -18));

            var comp = ui.Find("StageCompletePanel") ?? ui.Find("FinalCompletePanel");
            if (comp) SkinComplete((RectTransform)comp, comp.name == "FinalCompletePanel");
        }

        /// <summary>Ember (height) and Tide (weight) cards, bottom left, driven by AbilityHUD.</summary>
        static void AbilityCards(Transform ui)
        {
            var root = Host(ui, Fx + "AbilityCards", new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 80), new Vector2(320, 200));
            root.SetSiblingIndex(ui.Find("Hint").GetSiblingIndex());
            var hud = root.gameObject.AddComponent<AbilityHUD>();
            hud.emberOn = H("#E58A52");
            hud.tideOn = H("#4C9DA6");
            hud.pipOff = H("#E9D6B4");
            BuildCard(root, "Ember", "EMBER · HEIGHT", new[] { "Tiny", "Normal", "Giant" }, H("#E58A52"), new Vector2(0, 104),
                out hud.emberCard, out hud.emberState, out hud.emberKeys, out hud.emberPips, out hud.emberPop);
            BuildCard(root, "Tide", "TIDE · WEIGHT", new[] { "Feather", "Normal", "Heavy" }, H("#4C9DA6"), new Vector2(0, 0),
                out hud.tideCard, out hud.tideState, out hud.tideKeys, out hud.tidePips, out hud.tidePop);
            Intro(root, 0.3f, new Vector2(-30, 0));
        }

        static void BuildCard(RectTransform root, string id, string title, string[] levels, Color accent, Vector2 pos,
            out CanvasGroup group, out Text state, out Text keys, out Image[] pips, out RectTransform pop)
        {
            var card = Host(root, id, new Vector2(0, 0), new Vector2(0, 0), pos, new Vector2(320, 92));
            group = card.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            var bg = Host(card, Fx + "Bg", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(bg, Vector2.zero, Vector2.zero);
            Card(bg, false);

            // coloured badge with the level icon
            var badge = Host(card, "Badge", new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(46, 2), new Vector2(60, 60));
            Img(badge, sCircle, Ink, Image.Type.Simple);
            var badgeRing = Host(badge, "Ring", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52, 52));
            Img(badgeRing, sCircle, accent, Image.Type.Simple);
            var badgeFill = Host(badge, "Fill", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(42, 42));
            Img(badgeFill, sCircle, Parchment, Image.Type.Simple);
            var buddy = Host(badge, "Buddy", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 5), new Vector2(46, 51));
            Img(buddy, id == "Ember" ? sEmber : sTide, Color.white, Image.Type.Simple);
            pop = badge;

            var t = Host(card, "Title", new Vector2(0, 1), new Vector2(0, 1), new Vector2(86, -12), new Vector2(160, 22)).gameObject.AddComponent<Text>();
            t.text = title;
            StyleText(t, 15, TextSoft, TextAnchor.MiddleLeft, fBold);
            state = Host(card, "State", new Vector2(0, 1), new Vector2(0, 1), new Vector2(86, -32), new Vector2(150, 34)).gameObject.AddComponent<Text>();
            state.text = "Normal";
            StyleText(state, 27, TextBrown, TextAnchor.MiddleLeft, fBold);
            keys = Host(card, "Keys", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -12), new Vector2(110, 22)).gameObject.AddComponent<Text>();
            keys.text = "Q / E";
            StyleText(keys, 15, TextSoft, TextAnchor.MiddleRight, fBold);

            pips = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var pip = Host(card, "Pip" + i, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-16 - (2 - i) * 34, 22), new Vector2(28, 14 + i * 7));
                Round(pip, Ink, 5);
                var fill = Host(pip, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                Stretch(fill, new Vector2(3, 3), new Vector2(-3, -3));
                pips[i] = Img(fill, sSolid, H("#E9D6B4"), Image.Type.Sliced);
                pips[i].pixelsPerUnitMultiplier = 32f / 3f;
            }
        }

        static void SkinComplete(RectTransform comp, bool isFinal)
        {
            Overlay(comp);
            var box = (RectTransform)comp.Find("Box");
            Place(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(820, 500));
            Board(box);
            Intro(box, 0.05f, new Vector2(0, -40), 0.8f, 1.9f, 0.45f);

            var title = box.Find("Title").GetComponent<Text>();
            Ribbon(box, title, isFinal ? "Sanctuary Restored!" : "Stage Clear!", Sun, isFinal ? 600 : 440);

            // Waygate medallion: a spinning portal in a stone ring, Ember and Tide cheering on each side.
            var row = Host(box, Fx + "Waygate", new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -136), new Vector2(420, 130));
            var glow = Host(row, "Glow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(176, 176));
            var glowImg = Img(glow, sCircle, H("#9EEBCB", 0.5f), Image.Type.Simple);
            var glowOrn = Get<UIOrnament>(glow.gameObject);
            glowOrn.breathe = glowImg; glowOrn.breatheAlpha = new Vector2(0.18f, 0.5f); glowOrn.breatheSpeed = 2.2f;
            var portal = Host(row, "Portal", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(128, 128));
            var swirl = Host(portal, "Swirl", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(swirl, Vector2.zero, Vector2.zero);
            Img(swirl, sPortalSwirl, Color.white, Image.Type.Simple);
            Get<UIOrnament>(swirl.gameObject).spinSpeed = -70f;
            var frame = Host(portal, "Frame", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(frame, Vector2.zero, Vector2.zero);
            Img(frame, sPortalFrame, Color.white, Image.Type.Simple);
            Intro(portal, 0.3f, Vector2.zero, 0.2f, 2.4f, 0.45f);
            foreach (var side in new[] { -1, 1 })
            {
                // leaf sprig under each buddy
                var sprig = Host(row, side < 0 ? "SprigL" : "SprigR", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(side * 88, -40), new Vector2(30, 38));
                sprig.localEulerAngles = new Vector3(0, 0, side * -62f);
                Img(sprig, sLeaf, Color.white, Image.Type.Simple);
                var holder = Host(row, side < 0 ? "Tide" : "Ember", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(side * 128, -8), new Vector2(84, 92));
                var art = Host(holder, "Art", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                Stretch(art, Vector2.zero, Vector2.zero);
                art.localEulerAngles = new Vector3(0, 0, side * -8f);
                Img(art, side < 0 ? sTide : sEmber, Color.white, Image.Type.Simple);
                var orn = Get<UIOrnament>(art.gameObject);
                orn.bobHeight = 7f;
                orn.bobSpeed = side < 0 ? 3.1f : 3.6f;
                Intro(holder, side < 0 ? 0.42f : 0.5f, new Vector2(side * 40, -20), 0.3f, 2.4f, 0.42f);
            }

            var sub = box.Find("Subtitle").GetComponent<Text>();
            Place(sub.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -214), new Vector2(680, 100));
            StyleText(sub, 25, TextBrown, TextAnchor.MiddleCenter, fSemi, 1.15f);
            Intro(sub, 0.4f, new Vector2(0, 12));

            var next = box.Find(isFinal ? "PlayAgainButton" : "NextButton").GetComponent<Button>();
            SkinButton(next, Style.Primary, new Vector2(-172, 44), new Vector2(312, 92), 32);
            next.GetComponent<UIButtonFX>().idlePulse = true;
            var menu = box.Find("MenuButton").GetComponent<Button>();
            SkinButton(menu, Style.Secondary, new Vector2(172, 44), new Vector2(312, 92), 30);
            Intro(next, 0.5f, new Vector2(0, -20));
            Intro(menu, 0.56f, new Vector2(0, -20));
        }

        // ------------------------------------------------------------------ building blocks
        /// <summary>Chunky cozy button: flat shadow, ink outline, darker lip, face with a highlight band.</summary>
        public static void SkinButton(Button b, Style style, Vector2 pos, Vector2 size, int fontSize, string text = null, string keycap = null)
        {
            var rt = (RectTransform)b.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            rt.localEulerAngles = Vector3.zero;
            var pal = PalOf(style);
            float lip = size.y >= 84f ? 8f : 6f;
            float radius = Mathf.Min(size.y * 0.3f, 24f);

            var hit = Get<Image>(rt.gameObject);
            hit.sprite = sSolid; hit.type = Image.Type.Sliced; hit.color = Color.clear; hit.raycastTarget = true;
            b.targetGraphic = hit;
            b.transition = Selectable.Transition.None;

            var visual = Host(rt, Fx + "Visual", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(visual, Vector2.zero, Vector2.zero);
            visual.SetSiblingIndex(0);
            var face = Block(visual, pal, radius, lip, 4f, true);

            Text label = null;
            var kids = new List<Transform>();
            foreach (Transform c in rt) if (c != visual) kids.Add(c);
            foreach (var k in kids)
            {
                k.SetParent(face, false);
                if (k.name == "Label") label = k.GetComponent<Text>();
            }

            if (label)
            {
                var lr = label.rectTransform;
                lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.pivot = new Vector2(0.5f, 0.5f);
                lr.offsetMin = new Vector2(12, 2); lr.offsetMax = new Vector2(-12, 0);
                lr.SetAsLastSibling();
                if (text != null) label.text = text;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                if (style == Style.Secondary)
                {
                    StyleText(label, fontSize, TextBrown, TextAnchor.MiddleCenter, fBold);
                }
                else
                {
                    StyleText(label, fontSize, CreamText, TextAnchor.MiddleCenter, fBold);
                    InkText(label, fontSize >= 30 ? 3.5f : 3f, new Vector2(0, -3), 0.35f);
                }

                if (!string.IsNullOrEmpty(keycap))
                {
                    float kw = keycap.Length > 1 ? 50f : 34f;
                    var key = Host(face, Fx + "Key", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(kw, 34));
                    key.SetSiblingIndex(label.transform.GetSiblingIndex());
                    Round(key, Ink, 9);
                    var keyFill = Host(key, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                    Stretch(keyFill, new Vector2(3, 5), new Vector2(-3, -3));
                    Round(keyFill, H("#F1DDB8"), 7);
                    var kt = Object.Instantiate(label.gameObject, key, false).GetComponent<Text>();
                    kt.name = "KeyLabel";
                    foreach (var e in kt.GetComponents<CozyTextOutline>()) Object.DestroyImmediate(e);
                    Stretch(kt.rectTransform, new Vector2(0, 3), Vector2.zero);
                    kt.text = keycap;
                    StyleText(kt, 16, TextBrown, TextAnchor.MiddleCenter, fBold);
                    lr.offsetMin = new Vector2(14, 2);
                    lr.offsetMax = new Vector2(-kw - 18, 0);
                }
            }

            var fx = Get<UIButtonFX>(rt.gameObject);
            fx.visual = visual;
            fx.face = face;
            fx.faceImage = face.GetComponent<Image>();
            fx.faceColor = pal.face;
            fx.faceHoverColor = pal.hover;
            fx.pressDepth = lip;
            fx.hoverScale = size.x > 300 ? 1.035f : 1.06f;
            fx.wobbleDegrees = size.x > 300 ? 1.5f : 3f;
            fx.idlePulse = false;
        }

        /// <summary>Layered flat block inside <paramref name="host"/>. Returns the face (for content).</summary>
        static RectTransform Block(RectTransform host, Pal p, float radius, float lip, float outline, bool shadow, bool highlight = true)
        {
            if (shadow)
            {
                var sh = Layer(host, Fx + "Shadow");
                Stretch(sh, new Vector2(0, -6), new Vector2(0, -6));
                Round(sh, H("#4B3328", 0.28f), radius);
            }
            var ol = Layer(host, Fx + "Outline");
            Stretch(ol, Vector2.zero, Vector2.zero);
            Round(ol, Ink, radius);

            var lipRt = Layer(host, Fx + "Lip");
            Stretch(lipRt, new Vector2(outline, outline), new Vector2(-outline, -outline));
            Round(lipRt, p.lip, radius - outline);

            var face = Layer(host, Fx + "Face");
            Stretch(face, new Vector2(outline, outline + lip), new Vector2(-outline, -outline));
            Round(face, p.face, radius - outline);

            if (highlight)
            {
                float faceH = host.rect.height > 1f ? host.rect.height - outline * 2f - lip : 40f;
                float hh = Mathf.Clamp(faceH * 0.3f, 6f, 22f);
                var hi = Layer(face, Fx + "Hi");
                hi.anchorMin = new Vector2(0, 1); hi.anchorMax = new Vector2(1, 1); hi.pivot = new Vector2(0.5f, 1);
                hi.offsetMin = new Vector2(8, -4 - hh); hi.offsetMax = new Vector2(-8, -4);
                Round(hi, new Color(p.hi.r, p.hi.g, p.hi.b, 0.85f), Mathf.Min(hh * 0.5f, radius - outline - 3f));
            }
            return face;
        }

        /// <summary>Parchment card (outline, tan lip, cream face, optional stitched inner line).</summary>
        static void Card(RectTransform host, bool stitch)
        {
            var bgImg = host.GetComponent<Image>();
            if (bgImg && host.name != Fx + "Bg") { bgImg.sprite = null; bgImg.color = Color.clear; bgImg.raycastTarget = false; }
            var bg = host.name.StartsWith(Fx) ? host : Container(host);
            var sh = Layer(bg, Fx + "Shadow");
            Stretch(sh, new Vector2(0, -7), new Vector2(0, -7));
            Round(sh, H("#4B3328", 0.25f), 22);
            var ol = Layer(bg, Fx + "Outline");
            Stretch(ol, Vector2.zero, Vector2.zero);
            Round(ol, Ink, 22);
            var lip = Layer(bg, Fx + "Lip");
            Stretch(lip, new Vector2(4, 4), new Vector2(-4, -4));
            Round(lip, ParchLip, 18);
            var face = Layer(bg, Fx + "Face");
            Stretch(face, new Vector2(4, 10), new Vector2(-4, -4));
            Round(face, Parchment, 18);
            if (stitch)
            {
                var st = Layer(bg, Fx + "Stitch");
                Stretch(st, new Vector2(12, 18), new Vector2(-12, -12));
                RoundRing(st, Stitch, 12);
            }
        }

        /// <summary>Wooden framed board with a parchment inset (pause, stage clear, menu).</summary>
        static void Board(RectTransform host)
        {
            var img = host.GetComponent<Image>();
            if (img) { img.sprite = null; img.color = Color.clear; }
            var bg = host.name.StartsWith(Fx) ? host : Container(host);
            var sh = Layer(bg, Fx + "Shadow");
            Stretch(sh, new Vector2(0, -10), new Vector2(0, -10));
            Round(sh, H("#4B3328", 0.3f), 30);
            var ol = Layer(bg, Fx + "Outline");
            Stretch(ol, Vector2.zero, Vector2.zero);
            Round(ol, Ink, 30);
            var lip = Layer(bg, Fx + "WoodLip");
            Stretch(lip, new Vector2(4, 4), new Vector2(-4, -4));
            Round(lip, WoodLip, 26);
            var wood = Layer(bg, Fx + "Wood");
            Stretch(wood, new Vector2(4, 11), new Vector2(-4, -4));
            Round(wood, Wood, 26);
            var hi = Layer(bg, Fx + "WoodHi");
            hi.anchorMin = new Vector2(0, 1); hi.anchorMax = new Vector2(1, 1); hi.pivot = new Vector2(0.5f, 1);
            hi.offsetMin = new Vector2(14, -14); hi.offsetMax = new Vector2(-14, -8);
            Round(hi, WoodHi, 3);
            var inOl = Layer(bg, Fx + "InnerOutline");
            Stretch(inOl, new Vector2(17, 24), new Vector2(-17, -17));
            Round(inOl, Ink, 18);
            var parch = Layer(bg, Fx + "Parchment");
            Stretch(parch, new Vector2(20, 27), new Vector2(-20, -20));
            Round(parch, Parchment, 15);
            var st = Layer(bg, Fx + "Stitch");
            Stretch(st, new Vector2(29, 36), new Vector2(-29, -29));
            RoundRing(st, Stitch, 10);
            // little nails in the bottom corners
            foreach (var c in new[] { new Vector2(0, 0), new Vector2(1, 0) })
            {
                var nail = Layer(bg, Fx + "Nail");
                nail.anchorMin = c; nail.anchorMax = c; nail.pivot = new Vector2(0.5f, 0.5f);
                nail.anchoredPosition = new Vector2(c.x < 0.5f ? 11 : -11, c.y < 0.5f ? 16 : -11);
                nail.sizeDelta = new Vector2(8, 8);
                Round(nail, WoodLip, 4);
            }
            // leafy sprigs growing over the top corners
            foreach (var side in new[] { -1f, 1f })
            {
                var corner = new Vector2(side < 0 ? 0 : 1, 1);
                var leaves = new[] { (new Vector2(20, -16), 86f, 0.8f), (new Vector2(20, -16), 48f, 1f), (new Vector2(20, -16), 12f, 0.85f) };
                foreach (var (pos, angle, scale) in leaves)
                {
                    var leaf = Layer(bg, Fx + "Leaf");
                    leaf.anchorMin = corner; leaf.anchorMax = corner; leaf.pivot = new Vector2(0.5f, 0.15f);
                    leaf.anchoredPosition = new Vector2(-side * pos.x, pos.y);
                    leaf.sizeDelta = new Vector2(44, 56) * scale;
                    leaf.localEulerAngles = new Vector3(0, 0, -side * angle);
                    Img(leaf, sLeaf, Color.white, Image.Type.Simple);
                }
            }
        }

        /// <summary>Ribbon banner straddling the top edge of a board; positions the given title on it.</summary>
        static void Ribbon(RectTransform box, Text title, string text, Pal p, float width)
        {
            var rib = Host(box, Fx + "Ribbon", new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(width, 76));
            rib.SetSiblingIndex(title.transform.GetSiblingIndex());

            foreach (var side in new[] { -1f, 1f })
            {
                var tail = Host(rib, "Tail", new Vector2(side < 0 ? 0 : 1, 0.5f), new Vector2(0, 0.5f), new Vector2(side * 52f, -16), new Vector2(84, 68));
                tail.localScale = new Vector3(side < 0 ? 1 : -1, 1, 1);
                var full = Host(tail, "Outline", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                Stretch(full, Vector2.zero, Vector2.zero);
                Img(full, sTailFull, Ink, Image.Type.Simple);
                var fill = Host(tail, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                Stretch(fill, Vector2.zero, Vector2.zero);
                Img(fill, sTailFill, p.lip, Image.Type.Simple);
            }
            var body = Host(rib, "Body", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(body, Vector2.zero, Vector2.zero);
            Block(body, p, 16, 7, 4f, true);

            Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(width, 64));
            title.text = text;
            StyleText(title, 40, CreamText, TextAnchor.MiddleCenter, fBold);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkText(title, 4f, new Vector2(0, -4), 0.35f);
            title.transform.SetSiblingIndex(rib.GetSiblingIndex() + 1);
            Intro(rib, 0.12f, new Vector2(0, 40), 0.7f, 2f, 0.4f);
            Intro(title, 0.12f, new Vector2(0, 40), 0.7f, 2f, 0.4f);
        }

        static void Overlay(RectTransform rt)
        {
            var img = Get<Image>(rt.gameObject);
            img.sprite = null;
            img.color = H("#1F3A44", 0.48f);
            Intro(rt, 0f, Vector2.zero, 1f, 0f, 0.2f);
        }

        // ------------------------------------------------------------------ helpers
        static RectTransform Container(RectTransform host)
        {
            var bg = Host(host, Fx + "Bg", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(bg, Vector2.zero, Vector2.zero);
            bg.SetSiblingIndex(0);
            Ignore(bg);
            return bg;
        }

        static RectTransform Layer(RectTransform parent, string name)
        {
            var rt = Host(parent, name, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            return rt;
        }

        static void Round(RectTransform rt, Color c, float radius)
        {
            var img = Img(rt, sSolid, c, Image.Type.Sliced);
            img.pixelsPerUnitMultiplier = 32f / Mathf.Max(2f, radius);
        }

        static void RoundRing(RectTransform rt, Color c, float radius)
        {
            var img = Img(rt, sRing, c, Image.Type.Sliced);
            img.pixelsPerUnitMultiplier = Mathf.Clamp(32f / Mathf.Max(2f, radius), 0.5f, 1.6f);
        }

        static void Intro(Component c, float delay, Vector2 from, float fromScale = 1f, float overshoot = 1.4f, float duration = 0.45f)
        {
            var intro = Get<UIIntro>(c.gameObject);
            intro.delay = delay;
            intro.fromOffset = from;
            intro.fromScale = fromScale;
            intro.overshoot = overshoot;
            intro.duration = duration;
            intro.fade = true;
        }

        static List<Transform> Rescue(Transform root, params string[] names)
        {
            var found = new List<Transform>();
            foreach (var n in names)
            {
                var t = FindDeep(root, n);
                if (t) { t.SetParent(root, false); found.Add(t); }
            }
            return found;
        }

        static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform c in root)
            {
                if (c.name == name) return c;
                var r = FindDeep(c, name);
                if (r) return r;
            }
            return null;
        }

        static RectTransform Host(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        static void Stretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
        }

        static Image Img(RectTransform rt, Sprite sprite, Color color, Image.Type type)
        {
            var img = Get<Image>(rt.gameObject);
            img.sprite = sprite;
            img.type = type;
            img.color = color;
            img.raycastTarget = false;
            img.preserveAspect = type == Image.Type.Simple;
            return img;
        }

        static void Ignore(RectTransform rt) => Get<LayoutElement>(rt.gameObject).ignoreLayout = true;

        static void StyleText(Text t, int size, Color color, TextAnchor align, Font font, float lineSpacing = 1f)
        {
            foreach (var s in t.GetComponents<Shadow>()) Object.DestroyImmediate(s);
            foreach (var s in t.GetComponents<CozyTextOutline>()) Object.DestroyImmediate(s);
            if (font) t.font = font;
            t.fontSize = size;
            t.fontStyle = FontStyle.Normal;
            t.color = color;
            t.alignment = align;
            t.lineSpacing = lineSpacing;
            t.supportRichText = true;
            t.raycastTarget = false;
        }

        /// <summary>Thick ink outline + solid drop shadow (alpha 0 = no shadow).</summary>
        static void InkText(Text t, float width, Vector2 shadowOffset, float shadowAlpha)
        {
            var o = Get<CozyTextOutline>(t.gameObject);
            o.outlineColor = Ink;
            o.width = width;
            o.samples = width > 4f ? 16 : 12;
            o.shadowColor = new Color(Ink.r, Ink.g, Ink.b, shadowAlpha);
            o.shadowOffset = shadowOffset;
        }

        static T Get<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            if (!c) c = go.AddComponent<T>();
            return c;
        }
    }
}
