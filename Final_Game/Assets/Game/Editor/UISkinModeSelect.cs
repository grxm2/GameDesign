using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// "Choose your view" screen of the main menu (isometric or split-screen third person) in the
    /// cozy skin, plus the Ember / Tide puppets that stroll across the menu diorama so each card's
    /// live preview has someone to follow. Rebuilt by the cozy skin pass, or on its own from
    /// Tools > Puzzle Game > Build view mode select (main menu).
    /// </summary>
    public static partial class UISkin
    {
        const string PlayerPrefabPath = AssetIO.Root + "/Prefabs/Puzzle/Player.prefab";

        [MenuItem("Tools/Puzzle Game/Build view mode select (main menu)", priority = 48)]
        public static void BuildModeSelectInMenu()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string previous = EditorSceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.MainMenuScene), OpenSceneMode.Single);
            var ui = GameObject.Find("UI");
            var menu = Object.FindAnyObjectByType<MainMenuController>();
            if (!ui || !menu) { Debug.LogError("[ModeSelect] Main menu UI or MainMenuController missing."); return; }
            EnsureAssets();
            BuildModeSelect(ui.transform, menu);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (!string.IsNullOrEmpty(previous) && previous != scene.path && !Application.isBatchMode) EditorSceneManager.OpenScene(previous);
            Debug.Log("[ModeSelect] View mode select screen built in the main menu.");
        }

        [MenuItem("Tools/Puzzle Game/View mode/Isometric", priority = 70)]
        static void UseIsometric() { GameFlow.Mode = ViewMode.Isometric; Debug.Log("[ViewMode] Isometric (shared camera)."); }

        [MenuItem("Tools/Puzzle Game/View mode/Split-screen third person", priority = 71)]
        static void UseSplit() { GameFlow.Mode = ViewMode.SplitThirdPerson; Debug.Log("[ViewMode] Split-screen third person."); }

        [MenuItem("Tools/Puzzle Game/View mode/Play the fly-in shot on Play", priority = 90)]
        static void ToggleIntroOnPlay()
        {
            bool on = PlayerPrefs.GetInt("SkyIsle.IntroOnPlay", 0) == 0;
            PlayerPrefs.SetInt("SkyIsle.IntroOnPlay", on ? 1 : 0);
            PlayerPrefs.Save();
            Debug.Log("[ViewMode] Fly-in shot on entering Play mode: " + (on ? "on" : "off"));
        }

        [MenuItem("Tools/Puzzle Game/View mode/Isometric", true)]
        static bool IsoCheck() { Menu.SetChecked("Tools/Puzzle Game/View mode/Isometric", GameFlow.Mode == ViewMode.Isometric); return true; }

        [MenuItem("Tools/Puzzle Game/View mode/Split-screen third person", true)]
        static bool SplitCheck() { Menu.SetChecked("Tools/Puzzle Game/View mode/Split-screen third person", GameFlow.Mode == ViewMode.SplitThirdPerson); return true; }

        [MenuItem("Tools/Puzzle Game/View mode/Play the fly-in shot on Play", true)]
        static bool IntroCheck() { Menu.SetChecked("Tools/Puzzle Game/View mode/Play the fly-in shot on Play", PlayerPrefs.GetInt("SkyIsle.IntroOnPlay", 0) == 1); return true; }

        // ------------------------------------------------------------------ screen
        static void BuildModeSelect(Transform ui, MainMenuController menu)
        {
            var old = ui.Find("ModeSelectPanel");
            if (old) Object.DestroyImmediate(old.gameObject);

            var panel = Host(ui, "ModeSelectPanel", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(panel, Vector2.zero, Vector2.zero);
            var settings = ui.Find("SettingsPanel");
            if (settings) panel.SetSiblingIndex(settings.GetSiblingIndex());
            else panel.SetAsLastSibling();
            var dim = panel.gameObject.AddComponent<Image>();
            dim.color = H("#2A1D3A", 0.34f);
            dim.raycastTarget = true;
            panel.gameObject.AddComponent<CanvasGroup>();
            var screen = panel.gameObject.AddComponent<ModeSelectScreen>();
            screen.menu = menu;

            // Ribbon title.
            var header = Host(panel, "Header", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(620, 10));
            var title = Host(header, "Title", new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 64)).gameObject.AddComponent<Text>();
            Ribbon(header, title, "Choose Your View", Teal, 520);
            screen.header = header;

            screen.cards = new RectTransform[2];
            screen.cardBodies = new RectTransform[2];
            screen.glows = new CanvasGroup[2];
            screen.previews = new RawImage[2];
            Card(panel, screen, 0, new Vector2(-370, -6), "Isometric", "Classic shared view",
                "One camera floats above the island\nand frames you both together.", "Original", Cream);
            Card(panel, screen, 1, new Vector2(370, -6), "Split Screen", "Third-person co-op",
                "Each player gets their own camera\nright over the shoulder.", "New!", Sun);

            // Footer: key hints and a back button.
            var footer = Host(panel, "Footer", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1300, 90));
            screen.footer = footer.gameObject.AddComponent<CanvasGroup>();
            var hint = Host(footer, "Keys", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(760, 54));
            Block(hint, Cream, 18, 5, 3.5f, true, false);
            var hintText = Host(hint, "Text", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero).gameObject.AddComponent<Text>();
            Stretch(hintText.rectTransform, new Vector2(10, 6), new Vector2(-10, 0));
            hintText.text = "←  →  choose      Enter  start      Esc  back";
            StyleText(hintText, 21, TextBrown, TextAnchor.MiddleCenter, fBold);
            Intro(hint, 0.35f, new Vector2(0, -24));

            var back = NewButton(footer, "BackButton", screen.Close);
            var brt = (RectTransform)back.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0, 0.5f);
            brt.pivot = new Vector2(0, 0.5f);
            SkinButton(back, Style.Secondary, new Vector2(0, 4), new Vector2(210, 74), 26, "Back", "Esc");
            Intro(back, 0.4f, new Vector2(0, -20));

            foreach (var t in panel.GetComponentsInChildren<Text>(true)) if (!t.font) t.font = fSemi;

            var hide = new System.Collections.Generic.List<GameObject>();
            foreach (var n in new[] { "MenuColumn", Fx + "Kids" })
            {
                var t = ui.Find(n);
                if (t) hide.Add(t.gameObject);
            }
            screen.hideWhileOpen = hide.ToArray();
            BuildPuppets(screen);

            menu.modeSelect = screen;
            EditorUtility.SetDirty(menu);
            EditorUtility.SetDirty(screen);
            panel.gameObject.SetActive(false);
        }

        static void Card(RectTransform panel, ModeSelectScreen screen, int index, Vector2 pos, string name, string tagline, string body, string chip, Pal chipPal)
        {
            var card = Host(panel, index == 0 ? "IsometricCard" : "SplitCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(660, 640));
            var hit = card.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            var mc = card.gameObject.AddComponent<ModeCard>();
            mc.screen = screen;
            mc.index = index;
            Intro(card, 0.12f + index * 0.08f, new Vector2(0, -50), 0.9f, 1.6f, 0.5f);

            var bodyRt = Host(card, "Body", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(bodyRt, Vector2.zero, Vector2.zero);

            // Golden selection glow behind the board.
            var glow = Host(bodyRt, Fx + "Glow", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(glow, new Vector2(-12, -16), new Vector2(12, 12));
            Round(glow, H("#FFD35C"), 40);
            var glowGroup = glow.gameObject.AddComponent<CanvasGroup>();
            glowGroup.alpha = 0f;
            glowGroup.blocksRaycasts = false;

            var board = Host(bodyRt, "Board", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(board, Vector2.zero, Vector2.zero);
            board.gameObject.AddComponent<Image>().raycastTarget = false;
            Board(board);

            // Live preview in an ink frame.
            var frame = Host(bodyRt, "PreviewFrame", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -46), new Vector2(586, 334));
            Round(frame, Ink, 18);
            var view = Host(frame, "Preview", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(view, new Vector2(5, 5), new Vector2(-5, -5));
            var raw = view.gameObject.AddComponent<RawImage>();
            raw.color = Color.white;
            raw.raycastTarget = false;
            // A sky-tinted backing shows until the first frame arrives.
            var backing = Host(frame, Fx + "Backing", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(backing, new Vector2(5, 5), new Vector2(-5, -5));
            backing.SetSiblingIndex(0);
            Round(backing, H("#D9C2EC"), 14);

            if (index == 1)
            {
                var seam = Host(view, "Divider", new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                seam.anchorMin = new Vector2(0.5f, 0); seam.anchorMax = new Vector2(0.5f, 1);
                seam.sizeDelta = new Vector2(7, 0);
                Img(seam, null, Ink, Image.Type.Simple);
                var cream = Host(seam, "Cream", new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                cream.anchorMin = new Vector2(0.5f, 0); cream.anchorMax = new Vector2(0.5f, 1);
                cream.sizeDelta = new Vector2(3, 0);
                Img(cream, null, Parchment, Image.Type.Simple);
                NameChip(view, "SOAR", sEmber, H("#E58A52"), new Vector2(0.25f, 0));
                NameChip(view, "SINK", sTide, H("#4C9DA6"), new Vector2(0.75f, 0));
            }
            else
            {
                var duo = Host(view, "Duo", new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 12), new Vector2(150, 40));
                Round(duo, H("#3B2A4A", 0.55f), 14);
                foreach (var (sprite, x) in new[] { (sEmber, 10f), (sTide, 44f) })
                {
                    var icon = Host(duo, "Icon", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 2), new Vector2(30, 34));
                    Img(icon, sprite, Color.white, Image.Type.Simple);
                }
                var both = Host(duo, "Label", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(80, 0), new Vector2(70, 34)).gameObject.AddComponent<Text>();
                both.text = "1 view";
                StyleText(both, 17, CreamText, TextAnchor.MiddleLeft, fBold);
            }

            // Title, tagline, description.
            var nameText = Host(bodyRt, "Name", new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -392), new Vector2(380, 56)).gameObject.AddComponent<Text>();
            nameText.text = name;
            StyleText(nameText, 42, TextBrown, TextAnchor.MiddleLeft, fBold);

            var chipRt = Host(bodyRt, Fx + "Chip", new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-54, -420), new Vector2(150, 46));
            Block(chipRt, chipPal, 14, 5, 3.5f, false, false);
            var chipText = Host(chipRt, "Text", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero).gameObject.AddComponent<Text>();
            Stretch(chipText.rectTransform, new Vector2(6, 5), new Vector2(-6, 0));
            chipText.text = chip;
            StyleText(chipText, 21, chipPal.Equals(Cream) ? TextBrown : CreamText, TextAnchor.MiddleCenter, fBold);
            if (!chipPal.Equals(Cream)) InkText(chipText, 2.5f, Vector2.zero, 0f);

            var tag = Host(bodyRt, "Tagline", new Vector2(0, 1), new Vector2(0, 1), new Vector2(58, -446), new Vector2(560, 34)).gameObject.AddComponent<Text>();
            tag.text = tagline.ToUpperInvariant();
            StyleText(tag, 19, H("#9661BF"), TextAnchor.MiddleLeft, fBold);

            var desc = Host(bodyRt, "Description", new Vector2(0, 1), new Vector2(0, 1), new Vector2(58, -484), new Vector2(560, 90)).gameObject.AddComponent<Text>();
            desc.text = body;
            StyleText(desc, 22, TextSoft, TextAnchor.UpperLeft, fSemi, 1.1f);

            screen.cards[index] = card;
            screen.cardBodies[index] = bodyRt;
            screen.glows[index] = glowGroup;
            screen.previews[index] = raw;
        }

        static void NameChip(RectTransform parent, string text, Sprite icon, Color color, Vector2 anchor)
        {
            var chip = Host(parent, text + "Chip", anchor, new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(116, 36));
            Round(chip, Ink, 12);
            var fill = Host(chip, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(fill, new Vector2(3, 3), new Vector2(-3, -3));
            Round(fill, color, 10);
            var art = Host(chip, "Icon", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4, 3), new Vector2(28, 32));
            Img(art, icon, Color.white, Image.Type.Simple);
            var label = Host(chip, "Label", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero).gameObject.AddComponent<Text>();
            Stretch(label.rectTransform, new Vector2(30, 2), new Vector2(-6, 0));
            label.text = text;
            StyleText(label, 17, CreamText, TextAnchor.MiddleCenter, fBold);
            InkText(label, 2f, Vector2.zero, 0f);
        }

        // ------------------------------------------------------------------ preview puppets
        static void BuildPuppets(ModeSelectScreen screen)
        {
            var pivot = GameObject.Find("DioramaPivot");
            if (!pivot) { Debug.LogWarning("[ModeSelect] No DioramaPivot in the menu: previews will have no puppets."); return; }
            Transform level = pivot.transform.childCount > 0 ? pivot.transform.GetChild(0) : pivot.transform;
            foreach (var w in pivot.GetComponentsInChildren<PreviewWalker>(true)) Object.DestroyImmediate(w.gameObject);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            var keeper = prefab ? prefab.GetComponentInChildren<TrailKeeper>(true) : null;
            var look = prefab ? prefab.GetComponentInChildren<GuardianAppearance>(true) : null;
            if (!keeper) { Debug.LogWarning("[ModeSelect] Player prefab / TrailKeeper not found at " + PlayerPrefabPath); return; }

            screen.ember = Puppet(level, keeper, look, "ember", "PreviewPuppet_Ember", -0.36f, 0.05f, false);
            screen.tide = Puppet(level, keeper, look, "tide", "PreviewPuppet_Tide", 0.36f, 0.55f, true);
        }

        static PreviewWalker Puppet(Transform level, TrailKeeper keeper, GuardianAppearance look, string costume, string name, float lane, float startAt, bool backwards)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(level, false);
            var art = Object.Instantiate(keeper.gameObject, holder.transform, false);
            art.name = "Art";
            art.transform.localPosition = new Vector3(0f, keeper.transform.localPosition.y + 0.5f, 0f);
            art.transform.localRotation = Quaternion.identity;
            // Visual copy only: keep just this puppet's kid (Soar or Sink) with its rig and animator.
            var wanted = costume == "tide" ? AbilityKind.Weight : AbilityKind.Height;
            foreach (var k in art.GetComponentsInChildren<KidArt>(true))
            {
                if (k.kind == wanted) k.gameObject.SetActive(true);
                else Object.DestroyImmediate(k.gameObject);
            }
            for (int pass = 0; pass < 3; pass++)
                foreach (var mb in art.GetComponentsInChildren<MonoBehaviour>(true))
                    if (mb && !(mb is KidArt) && !(mb is KidAnimator)) Object.DestroyImmediate(mb);
            foreach (var c in art.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var kidArt = art.GetComponentInChildren<KidArt>(true);

            Transform Find(string n)
            {
                foreach (var t in art.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
                return null;
            }

            var walker = holder.AddComponent<PreviewWalker>();
            walker.art = art.transform;
            walker.body = Find("Traveler_Coat_Head");
            walker.leftArm = Find("Traveler_Arm_L");
            walker.rightArm = Find("Traveler_Arm_R");
            walker.leftLeg = Find("Traveler_Leg_L");
            walker.rightLeg = Find("Traveler_Leg_R");
            walker.lane = lane;
            walker.startAt = startAt;
            walker.startBackwards = backwards;
            walker.speed = backwards ? 1.6f : 1.75f;

            if (kidArt) { walker.stride = 1.3f; return walker; }
            if (look)
            {
                var so = new SerializedObject(look);
                var c = so.FindProperty(costume);
                SetMesh(walker.body, c.FindPropertyRelative("body"));
                SetMesh(walker.leftArm, c.FindPropertyRelative("sleeve"));
                SetMesh(walker.rightArm, c.FindPropertyRelative("sleeve"));
                SetMesh(walker.leftLeg, c.FindPropertyRelative("boot"));
                SetMesh(walker.rightLeg, c.FindPropertyRelative("boot"));
            }
            return walker;
        }

        static void SetMesh(Transform t, SerializedProperty mesh)
        {
            if (!t || mesh == null || !(mesh.objectReferenceValue is Mesh m)) return;
            var mf = t.GetComponent<MeshFilter>();
            if (mf) mf.sharedMesh = m;
        }
    }
}
