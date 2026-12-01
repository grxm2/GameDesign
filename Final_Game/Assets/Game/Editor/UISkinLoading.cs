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
            "Ember changes height (Q / E). Tide changes weight (, / .).",
            "Only a Feather-light Tide can ride the wind vents.",
            "Glowing seed trails show you where a puzzle leads.",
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

                // Soft sky wash behind the clouds (fades in with them).
                var sky = Host(root, "Sky", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                Stretch(sky, Vector2.zero, Vector2.zero);
                screen.sky = Img(sky, SkySprite(), Color.white, Image.Type.Simple);
                screen.sky.preserveAspect = false;

                // Three layers of fluffy cloud per side, back to front. The banks reach past the
                // middle so the two sides interlock and merge instead of meeting on a seam.
                var layers = new[]
                {
                    (fill: H("#BCDDE6"), shade: H("#AED0DA"), reach: 260f, lead: 1.3f, seed: 11),
                    (fill: H("#E4F1F0"), shade: H("#BFD9DB"), reach: -170f, lead: 1.14f, seed: 29),
                    (fill: H("#FFF8EC"), shade: H("#E6D3B8"), reach: -470f, lead: 1f, seed: 47),
                };
                var banks = new System.Collections.Generic.List<RectTransform>();
                var sides = new System.Collections.Generic.List<float>();
                var leads = new System.Collections.Generic.List<float>();
                var reaches = new System.Collections.Generic.List<float>();
                foreach (var l in layers)
                    foreach (var left in new[] { true, false })
                    {
                        banks.Add(CloudBank(root, (left ? "CloudL_" : "CloudR_") + banks.Count / 2, left, l.fill, l.shade, l.reach, l.seed + (left ? 0 : 100)));
                        sides.Add(left ? -1f : 1f);
                        leads.Add(l.lead);
                        reaches.Add(l.reach);
                    }
                screen.banks = banks.ToArray();
                screen.bankSide = sides.ToArray();
                screen.bankLead = leads.ToArray();
                screen.bankReach = reaches.ToArray();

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

        static Sprite SkySprite()
        {
            Color top = H("#BFE3E6"), mid = H("#E9F1E8"), bottom = H("#FBE6CC");
            return Save(Make(4, 256, (x, y) =>
            {
                float t = y / 256f;
                return t > 0.5f ? Color.Lerp(mid, top, (t - 0.5f) * 2f) : Color.Lerp(bottom, mid, t * 2f);
            }), "Cozy_LoadingSky.png", 0);
        }

        /// <summary>
        /// Half-screen bank of cloud with a fluffy inner edge built from overlapping puffs, each with
        /// a darker underside so the cloud reads as round and soft. No outline, so two banks merge.
        /// </summary>
        static RectTransform CloudBank(RectTransform root, string name, bool left, Color fill, Color shade, float reach, int seed)
        {
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            float dir = left ? 1f : -1f;

            var bank = Host(root, name, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            bank.anchorMin = new Vector2(left ? 0f : 0.5f, 0f);
            bank.anchorMax = new Vector2(left ? 0.5f : 1f, 1f);
            bank.pivot = new Vector2(0.5f, 0.5f);
            bank.offsetMin = new Vector2(left ? -320f : -reach, -160f);
            bank.offsetMax = new Vector2(left ? reach : 320f, 160f);
            float edgeX = left ? 1f : 0f;

            // puffs: big ones along the edge, a scallop of smaller ones poking out further,
            // and a few huge ones inside so the body itself looks billowy.
            var puffs = new System.Collections.Generic.List<(float ay, float x, float d)>();
            int big = 11;
            for (int i = 0; i < big; i++)
                puffs.Add(((i + R(-0.3f, 0.3f)) / (big - 1), dir * R(-150f, -40f), R(260f, 380f)));
            int small = 15;
            for (int i = 0; i < small; i++)
                puffs.Add(((i + R(-0.35f, 0.35f)) / (small - 1), dir * R(10f, 90f), R(120f, 200f)));
            for (int i = 0; i < 6; i++)
                puffs.Add((R(0f, 1f), dir * R(-520f, -260f), R(380f, 520f)));

            // body behind the puffs
            var body = Host(bank, "Body", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(body, Vector2.zero, Vector2.zero);
            body.offsetMin = new Vector2(left ? 0 : 160, 0);
            body.offsetMax = new Vector2(left ? -160 : 0, 0);
            Img(body, null, fill, Image.Type.Simple);

            // undersides first, then the faces: only the lower rims of the silhouette stay shaded
            for (int i = 0; i < big + small; i++) { var p = puffs[i]; Puff(bank, "Shade", edgeX, p.ay, p.x, -p.d * 0.06f, p.d, shade); }
            foreach (var p in puffs) Puff(bank, "Puff", edgeX, p.ay, p.x, 0f, p.d, fill);
            return bank;
        }

        static void Puff(RectTransform bank, string name, float anchorX, float anchorY, float x, float y, float d, Color c)
        {
            var puff = Host(bank, name, new Vector2(anchorX, anchorY), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(d, d));
            Img(puff, sCircle, c, Image.Type.Simple);
        }

        static void BuildCard(RectTransform root, LoadingScreen screen)
        {
            var card = Host(root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800, 400));
            screen.card = card;
            screen.cardGroup = card.gameObject.AddComponent<CanvasGroup>();
            screen.cardGroup.blocksRaycasts = false;
            Board(card);

            var tag = Host(card, "Tag", new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 64)).gameObject.AddComponent<Text>();
            Ribbon(card, tag, "Stage 1", Teal, 300);
            foreach (var intro in card.GetComponentsInChildren<UIIntro>(true)) Object.DestroyImmediate(intro);
            foreach (var intro in card.GetComponents<UIIntro>()) Object.DestroyImmediate(intro);
            screen.tagLabel = tag;

            var title = Host(card, "Title", new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -102), new Vector2(720, 76)).gameObject.AddComponent<Text>();
            title.text = "Floating Forest";
            StyleText(title, 60, TextBrown, TextAnchor.MiddleCenter, fBold);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkText(title, 0f, new Vector2(0, -4), 0.18f);
            screen.titleLabel = title;

            // Progress bar.
            var bar = Host(card, "Bar", new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -212), new Vector2(580, 44));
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

            // "Loading" + bouncing dots.
            var row = Host(card, "LoadingRow", new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -274), new Vector2(220, 40));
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

            var tip = Host(card, "Tip", new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -330), new Vector2(680, 40)).gameObject.AddComponent<Text>();
            tip.text = Tips[0];
            StyleText(tip, 21, TextSoft, TextAnchor.MiddleCenter, fSemi);
            screen.tipLabel = tip;

            screen.sparkles = new RectTransform[0];
        }
    }
}
