using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SkyIsle.EditorTools
{
    /// <summary>Builds the uGUI hierarchy (HUD, pause, stage-complete, main menu) as editable scene objects.</summary>
    public static class UIBuilder
    {
        public static readonly Color PanelColor = new Color(0.12f, 0.10f, 0.08f, 0.82f);
        public static readonly Color Gold = new Color(0.96f, 0.80f, 0.45f);
        public static readonly Color Cream = new Color(0.98f, 0.95f, 0.87f);
        public static readonly Color ButtonColor = new Color(0.42f, 0.29f, 0.17f, 0.96f);

        public static Canvas CreateCanvas(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void CreateEventSystem()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Panel(RectTransform rt, Sprite sprite, Color color)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            return img;
        }

        public static Text Label(Transform parent, string name, string text, Font font, int size, Color color, TextAnchor align,
            Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 rectSize, bool shadow = true)
        {
            var rt = Rect(parent, name, anchor, pivot, pos, rectSize);
            var t = rt.gameObject.AddComponent<Text>();
            t.text = text;
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            if (shadow)
            {
                var sh = rt.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
                sh.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        public static Button Button(Transform parent, string name, string label, Lib lib, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, int fontSize = 26)
        {
            var rt = Rect(parent, name, anchor, pivot, pos, size);
            var img = Panel(rt, lib.uiButton, Color.white);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = ButtonColor;
            cb.highlightedColor = new Color(0.62f, 0.44f, 0.24f, 1f);
            cb.pressedColor = new Color(0.3f, 0.2f, 0.12f, 1f);
            cb.selectedColor = ButtonColor;
            cb.colorMultiplier = 1f;
            btn.colors = cb;
            var t = Label(rt, "Label", label, lib.font, fontSize, Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return btn;
        }

        public static void OnClick(Button b, UnityAction action) => UnityEventTools.AddPersistentListener(b.onClick, action);
        public static void OnClick(Button b, UnityAction<int> action, int arg) => UnityEventTools.AddIntPersistentListener(b.onClick, action, arg);

        // ---------------------------------------------------------------------------------- in-stage HUD
        public struct HudResult
        {
            public GameHUD hud;
            public GameObject completePanel;
        }

        public static HudResult BuildStageHud(Lib lib, int stage, string title, string objective, bool isFinal)
        {
            CreateEventSystem();
            var canvas = CreateCanvas("UI");
            var root = canvas.transform;
            var hud = canvas.gameObject.AddComponent<GameHUD>();
            hud.stageNumber = stage;
            hud.stageTitle = title;
            hud.objective = objective;
            var audio = canvas.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            hud.sfx = audio;
            hud.clickClip = lib.click;
            hud.chimeClip = lib.chime;
            hud.pickupClip = lib.pickup;

            // stage / objective box
            var box = Rect(root, "StageInfo", new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -24), new Vector2(640, 108));
            Panel(box, lib.uiPanel, PanelColor);
            hud.stageLabel = Label(box, "StageLabel", "STAGE", lib.font, 30, Gold, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -14), new Vector2(600, 40));
            hud.objectiveLabel = Label(box, "ObjectiveLabel", objective, lib.font, 21, Cream, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -56), new Vector2(600, 46));

            // top-right buttons
            var restart = Button(root, "RestartButton", "Restart (R)", lib, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -24), new Vector2(190, 58), 22);
            OnClick(restart, hud.Restart);
            var pause = Button(root, "PauseButton", "Pause (Esc)", lib, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-232, -24), new Vector2(190, 58), 22);
            OnClick(pause, hud.Pause);

            // hint
            var hint = Rect(root, "Hint", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 96), new Vector2(1040, 74));
            Panel(hint, lib.uiPanel, PanelColor);
            hud.hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            hud.hintGroup.alpha = 0f;
            hud.hintGroup.blocksRaycasts = false;
            hud.hintLabel = Label(hint, "HintLabel", "", lib.font, 24, Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 70));

            // controls
            var ctrl = Label(root, "ControlsHint", "WASD / Arrow keys: walk   ·   Space: jump   ·   E: interact   ·   Q: puzzle reset   ·   R: restart   ·   Esc: pause", lib.font, 18,
                new Color(Cream.r, Cream.g, Cream.b, 0.85f), TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 22), new Vector2(1100, 30));
            ctrl.horizontalOverflow = HorizontalWrapMode.Overflow;

            // pause panel
            var pauseRoot = Stretch(root, "PausePanel");
            Panel(pauseRoot, null, new Color(0f, 0f, 0f, 0.5f));
            var pbox = Rect(pauseRoot, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560, 470));
            Panel(pbox, lib.uiPanel, PanelColor);
            Label(pbox, "Title", "PAUSED", lib.font, 48, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(500, 70));
            OnClick(Button(pbox, "ResumeButton", "Resume", lib, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(380, 68)), hud.Resume);
            OnClick(Button(pbox, "RestartButton", "Restart Stage", lib, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -218), new Vector2(380, 68)), hud.Restart);
            OnClick(Button(pbox, "MenuButton", "Main Menu", lib, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -306), new Vector2(380, 68)), hud.LoadMainMenu);
            hud.pausePanel = pauseRoot.gameObject;
            pauseRoot.gameObject.SetActive(false);

            // complete panel
            var comp = Stretch(root, isFinal ? "FinalCompletePanel" : "StageCompletePanel");
            Panel(comp, null, new Color(0f, 0f, 0f, 0.45f));
            var cbox = Rect(comp, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 470));
            Panel(cbox, lib.uiPanel, PanelColor);
            Label(cbox, "Title", isFinal ? "SANCTUARY RESTORED!" : "STAGE CLEAR!", lib.font, 52, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(720, 80));
            Label(cbox, "Subtitle", isFinal
                    ? "The rune seals are broken and the sky isles shine again.\nYou completed all three stages of Waygate Isles!"
                    : $"Stage {stage} · {title} complete.\nThe portal hums, ready to carry you onward.",
                lib.font, 24, Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(700, 90));
            if (isFinal)
            {
                OnClick(Button(cbox, "PlayAgainButton", "Play Again", lib, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-170, 48), new Vector2(300, 70)), hud.PlayFromFirstStage);
                OnClick(Button(cbox, "MenuButton", "Main Menu", lib, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(170, 48), new Vector2(300, 70)), hud.LoadMainMenu);
            }
            else
            {
                OnClick(Button(cbox, "NextButton", "Next Stage", lib, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-170, 48), new Vector2(300, 70)), hud.LoadNextStage);
                OnClick(Button(cbox, "MenuButton", "Main Menu", lib, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(170, 48), new Vector2(300, 70)), hud.LoadMainMenu);
            }
            var scp = comp.gameObject.AddComponent<StageCompletePanel>();
            scp.isFinal = isFinal;
            if (isFinal) hud.finalCompletePanel = comp.gameObject; else hud.stageCompletePanel = comp.gameObject;
            comp.gameObject.SetActive(false);
            UISkin.SkinHud(root);

            return new HudResult { hud = hud, completePanel = comp.gameObject };
        }

        // ---------------------------------------------------------------------------------- main menu
        public static void BuildMainMenu(Lib lib, MainMenuController menu)
        {
            CreateEventSystem();
            var canvas = CreateCanvas("UI");
            var root = canvas.transform;
            var audio = canvas.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            menu.sfx = audio;
            menu.clickClip = lib.click;

            var col = Rect(root, "MenuColumn", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(90, 0), new Vector2(720, 820));
            var title = Label(col, "Title", "WAYGATE ISLES", lib.font, 96, Gold, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -20), new Vector2(900, 120));
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            Label(col, "Subtitle", "A floating-isle puzzle adventure", lib.font, 30, Cream, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -140), new Vector2(800, 44));

            var start = Button(col, "StartButton", "Play Co-op", lib, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -240), new Vector2(420, 84), 34);
            OnClick(start, menu.StartGame);
            Label(col, "StageSelectLabel", "Stage select", lib.font, 22, Cream, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -350), new Vector2(400, 34));
            for (int i = 0; i < 3; i++)
            {
                var b = Button(col, "Stage" + (i + 1) + "Button", (i + 1).ToString(), lib, new Vector2(0, 1), new Vector2(0, 1), new Vector2(i * 142, -392), new Vector2(126, 74), 34);
                OnClick(b, menu.PlayStage, i + 1);
                Label(b.transform, "StageName", GameFlow.StageTitles[i], lib.font, 16, Cream, TextAnchor.UpperCenter, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(140, 24));
            }
            OnClick(Button(col, "QuitButton", "Quit", lib, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -540), new Vector2(260, 68), 28), menu.Quit);
            menu.progressLabel = Label(col, "ProgressLabel", "", lib.font, 20, Cream, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -630), new Vector2(600, 30));

            var help = Rect(root, "HowToPlay", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 40), new Vector2(560, 150));
            Panel(help, lib.uiPanel, PanelColor);
            Label(help, "Text", "",
                lib.font, 19, Cream, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 130));
            AddCoopMode(menu, col, help);
            UISkin.SkinMainMenu(root);
        }

        public static void ApplyLocalCoopMenu()
        {
            var scene = EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.MainMenuScene));
            var menu = Object.FindAnyObjectByType<MainMenuController>();
            var ui = GameObject.Find("UI").transform;
            AddCoopMode(menu, ui.Find("MenuColumn"), ui.Find("HowToPlay"));
            UISkin.SkinMainMenu(ui);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("Could not save the co-op menu.");
        }

        static void AddCoopMode(MainMenuController menu, Transform column, Transform help)
        {
            var start = column.Find("StartButton").GetComponent<Button>();
            var existing = column.Find("PlayerCountButton");
            var mode = existing ? existing.GetComponent<Button>() : null;
            if (!mode)
            {
                var lib = new Lib { font = start.GetComponentInChildren<Text>().font, uiButton = start.image.sprite };
                mode = Button(column, "PlayerCountButton", "Switch to Solo", lib, new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(438, -240), new Vector2(220, 84), 26);
                OnClick(mode, menu.ToggleLocalCoop);
            }
            menu.startLabel = start.GetComponentInChildren<Text>();
            menu.startLabel.text = "Play Co-op";
            menu.modeLabel = mode.GetComponentInChildren<Text>();
            menu.modeLabel.text = "Switch to Solo";
            menu.controlsLabel = help.Find("Text").GetComponent<Text>();
        }
    }
}
