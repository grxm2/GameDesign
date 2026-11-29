using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle.EditorTools
{
    public static partial class UISkin
    {
        const string LoadingPrefabPath = AssetIO.Root + "/Resources/LoadingScreen.prefab";

        static readonly string[] Tips =
        {
            "Stuck on a puzzle? Press Q to reset it.",
            "Press E to use switches and pick things up.",
            "Pressure plates need something heavy resting on them.",
            "Press Esc at any time to pause.",
            "In co-op, Ember and Tide each have their own keys.",
            "Some doors only open when two players work together.",
            "Take your time. The isles aren't going anywhere."
        };

        [MenuItem("Tools/Puzzle Game/Rebuild loading screen", priority = 46)]
        public static void BuildLoadingScreen()
        {
            EnsureAssets();
            AssetIO.EnsureFolder(AssetIO.Root + "/Resources");

            var go = new GameObject("LoadingScreen", typeof(RectTransform));
            try
            {
                var canvas = go.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 500;
                var scaler = go.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
                go.AddComponent<GraphicRaycaster>();
                var screen = go.AddComponent<LoadingScreen>();
                var root = (RectTransform)go.transform;
                screen.root = root;

                var blocker = Host(root, "Blocker", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                Stretch(blocker, Vector2.zero, Vector2.zero);
                screen.blocker = Img(blocker, null, Color.clear, Image.Type.Simple);

                Color backFill = H("#D8EEEA");
                screen.cloudBackLeft = Cloud(root, "CloudBackLeft", true, backFill, 150f, 11);
                screen.cloudBackRight = Cloud(root, "CloudBackRight", false, backFill, 150f, 23);
                screen.cloudLeft = Cloud(root, "CloudLeft", true, Parchment, 0f, 37);
                screen.cloudRight = Cloud(root, "CloudRight", false, Parchment, 0f, 51);

                BuildCard(root, screen);
                screen.tips = Tips;

                foreach (var t in go.GetComponentsInChildren<Text>(true)) if (!t.font) t.font = fSemi;
                PrefabUtility.SaveAsPrefabAsset(go, LoadingPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
            Debug.Log("[UISkin] Loading screen saved to " + LoadingPrefabPath);
        }

        /// <summary>
        /// One bank of cloud covering half the screen, with a bumpy outlined edge towards the
        /// middle. <paramref name="reach"/> pushes the edge further across (for the back layer).
        /// </summary>
        static RectTransform Cloud(RectTransform root, string name, bool left, Color fill, float reach, int seed)
        {
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            var bank = Host(root, name, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            bank.anchorMin = new Vector2(left ? 0f : 0.5f, 0f);
            bank.anchorMax = new Vector2(left ? 0.5f : 1f, 1f);
            bank.pivot = new Vector2(0.5f, 0.5f);
            // extend past the outer screen edge, and push the inner edge by `reach`
            bank.offsetMin = new Vector2(left ? -300f : -reach, -120f);
            bank.offsetMax = new Vector2(left ? reach : 300f, 120f);

            float edgeX = left ? 1f : 0f;
            const int count = 9;
            var puffs = new (float y, float d, float x)[count];
            for (int i = 0; i < count; i++)
                puffs[i] = (i / (float)(count - 1), R(230f, 330f), R(-50f, 20f));

            // ink outline pass
            var inkBody = Host(bank, "InkBody", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(inkBody, Vector2.zero, Vector2.zero);
            Img(inkBody, null, Ink, Image.Type.Simple);
            foreach (var p in puffs) Puff(bank, "InkPuff", edgeX, p.y, p.x * (left ? 1 : -1), p.d + 14f, Ink);
            // fill pass
            var body = Host(bank, "Body", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(body, new Vector2(left ? 0 : 7, 0), new Vector2(left ? -7 : 0, 0));
            Img(body, null, fill, Image.Type.Simple);
            foreach (var p in puffs) Puff(bank, "Puff", edgeX, p.y, p.x * (left ? 1 : -1), p.d, fill);
            // soft highlights on a few puffs
            Color hi = Color.Lerp(fill, Color.white, 0.6f);
            for (int i = 1; i < count; i += 2)
            {
                var p = puffs[i];
                Puff(bank, "Shine", edgeX, p.y + 0.012f, p.x * (left ? 1 : -1) + (left ? -p.d * 0.12f : p.d * 0.12f), p.d * 0.45f, new Color(hi.r, hi.g, hi.b, 0.7f));
            }
            return bank;
        }

        static void Puff(RectTransform bank, string name, float anchorX, float anchorY, float x, float d, Color c)
        {
            var puff = Host(bank, name, new Vector2(anchorX, anchorY), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(d, d));
            Img(puff, sCircle, c, Image.Type.Simple);
        }

        static void BuildCard(RectTransform root, LoadingScreen screen)
        {
            var card = Host(root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780, 384));
            screen.card = card;
            screen.cardGroup = card.gameObject.AddComponent<CanvasGroup>();
            screen.cardGroup.blocksRaycasts = false;
            Board(card);

            var tag = Host(card, "Tag", new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 64)).gameObject.AddComponent<Text>();
            Ribbon(card, tag, "Stage 1", Teal, 300);
            foreach (var intro in card.GetComponentsInChildren<UIIntro>(true)) Object.DestroyImmediate(intro);
            foreach (var intro in card.GetComponents<UIIntro>()) Object.DestroyImmediate(intro);
            screen.tagLabel = tag;

            var title = Host(card, "Title", new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -112), new Vector2(700, 76)).gameObject.AddComponent<Text>();
            title.text = "Floating Forest";
            StyleText(title, 60, TextBrown, TextAnchor.MiddleCenter, fBold);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkText(title, 0f, new Vector2(0, -4), 0.18f);
            screen.titleLabel = title;

            // Progress bar.
            var bar = Host(card, "Bar", new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -204), new Vector2(560, 44));
            Round(bar, Ink, 22);
            var inset = Host(bar, "Inset", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(inset, new Vector2(4, 4), new Vector2(-4, -4));
            Round(inset, ParchLip, 18);
            var area = Host(bar, "FillArea", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(area, new Vector2(7, 7), new Vector2(-7, -7));
            var fill = Host(area, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0.35f, 1f); fill.offsetMin = fill.offsetMax = Vector2.zero;
            Round(fill, Leaf.face, 15);
            var fillHi = Host(fill, "Hi", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            fillHi.anchorMin = new Vector2(0, 1); fillHi.anchorMax = new Vector2(1, 1); fillHi.pivot = new Vector2(0.5f, 1);
            fillHi.offsetMin = new Vector2(8, -11); fillHi.offsetMax = new Vector2(-8, -5);
            Round(fillHi, Leaf.hi, 3);
            screen.barFill = fill;

            var runner = Host(area, "Runner", new Vector2(0.35f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0, 20), new Vector2(46, 54));
            var art = Host(runner, "Gem", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(46, 54));
            Img(art, sGem, Color.white, Image.Type.Simple);
            screen.barRunner = runner;
            screen.runnerArt = art;

            // "Loading" + bouncing dots.
            var row = Host(card, "LoadingRow", new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -264), new Vector2(220, 40));
            var label = Host(row, "Label", new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(150, 40)).gameObject.AddComponent<Text>();
            label.text = "Loading";
            StyleText(label, 28, TextBrown, TextAnchor.MiddleRight, fBold);
            screen.dots = new RectTransform[3];
            for (int i = 0; i < 3; i++)
            {
                var dot = Host(row, "Dot" + i, new Vector2(0, 0.32f), new Vector2(0.5f, 0.5f), new Vector2(166 + i * 19, 0), new Vector2(11, 11));
                Img(dot, sCircle, TextBrown, Image.Type.Simple);
                screen.dots[i] = dot;
            }

            var tip = Host(card, "Tip", new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -320), new Vector2(680, 40)).gameObject.AddComponent<Text>();
            tip.text = Tips[0];
            StyleText(tip, 21, TextSoft, TextAnchor.MiddleCenter, fSemi);
            screen.tipLabel = tip;

            // Sparkles around the card.
            var spots = new[] { new Vector2(-418, 150), new Vector2(408, 176), new Vector2(-404, -160), new Vector2(424, -140) };
            screen.sparkles = new RectTransform[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                var sp = Host(card, "Sparkle" + i, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), spots[i], new Vector2(34, 40));
                Img(sp, sGem, Color.white, Image.Type.Simple);
                screen.sparkles[i] = sp;
            }
        }
    }
}
