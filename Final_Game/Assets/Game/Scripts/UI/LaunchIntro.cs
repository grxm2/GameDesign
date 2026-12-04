using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>
    /// The cinematic that plays once when the game launches, over the main menu:
    ///  1. a studio card ("TEAM SINK &amp; SOAR presents") on black,
    ///  2. the logo builds itself in letterbox: SINK slams down (shake + dust), SOAR rockets up (speed streaks),
    ///     the "&amp;" spins in (sparkles), a flash and a shine, and the tagline types in,
    ///  3. the camera glides down from the sky onto the island while the dusk backdrop clears,
    ///  4. the logo flies into its place on the menu and the buttons and kids slide in.
    /// Any key or click skips. Added at runtime by the main menu.
    /// </summary>
    public sealed class LaunchIntro : MonoBehaviour
    {
        /// <summary>Plays once per launch (not when coming back to the menu).</summary>
        public static bool Played;
        public static bool Running { get; private set; }
        public const string Presenter = "TEAM  SINK  &  SOAR";
        public const string Tagline = "a size & weight co-op puzzle adventure";

        // timeline (seconds)
        const float tStudioIn = 0.5f, tStudioOut = 2.6f, tSink = 3.3f, tSoar = 3.9f, tAmp = 4.12f, tFlash = 4.6f,
                    tTag = 5.1f, tReveal = 6.4f, tCamEnd = 9.6f, tFly = 9.0f, tFlyEnd = 10.2f, tMenu = 9.8f, tEnd = 11.2f;

        static LaunchIntro active;
        TitleScreenFX title;
        Camera cam;
        Vector3 camPos; Quaternion camRot; Vector3 camStartPos; Quaternion camStartRot;
        RectTransform root, logo, studio, tagRt, barTop, barBottom, skipRt;
        RawImage[] pieces;
        CanvasGroup black, backdrop, studioGroup, logoGroup, skipGroup, menuGroup, kidsGroup;
        Image flash;
        Text studioText, studioSub, tagText;
        readonly List<(RectTransform rt, Vector2 vel, float life, float max, RawImage img)> bits = new List<(RectTransform, Vector2, float, float, RawImage)>();
        float time;
        bool sinkHit, soarHit, ampHit, flashHit, finishing;
        float finishT, shake;
        Vector2 logoSize;
        RectTransform menuCol;
        Vector2 menuColPos;
        bool done;

        public static void FinishNow() { Played = true; if (active) active.Skip(); }

        void Start()
        {
            active = this;
            Played = true;
            Running = true;
            title = GetComponent<TitleScreenFX>();
            cam = Camera.main;
            if (cam)
            {
                camPos = cam.transform.position; camRot = cam.transform.rotation;
                // start high in the sky, looking out over the clouds
                camStartPos = camPos - cam.transform.forward * 16f + Vector3.up * 9f;
                camStartRot = Quaternion.Euler(camRot.eulerAngles.x - 14f, camRot.eulerAngles.y - 12f, 0f);
                cam.transform.SetPositionAndRotation(camStartPos, camStartRot);
            }
            Build();
            HideMenu();
            GameAudio.Play("amb.chime", 0.6f);
        }

        void HideMenu()
        {
            var col = TitleArt.Find("MenuColumn");
            if (col)
            {
                menuCol = (RectTransform)col;
                menuColPos = menuCol.anchoredPosition;
                menuGroup = col.GetComponent<CanvasGroup>() ? col.GetComponent<CanvasGroup>() : col.gameObject.AddComponent<CanvasGroup>();
                menuGroup.alpha = 0f;
                menuGroup.interactable = false;
            }
            var kids = TitleArt.Find("fx_Kids");
            if (kids)
            {
                kidsGroup = kids.GetComponent<CanvasGroup>() ? kids.GetComponent<CanvasGroup>() : kids.gameObject.AddComponent<CanvasGroup>();
                kidsGroup.alpha = 0f;
            }
        }

        Font MenuFont()
        {
            foreach (var t in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.font && t.name == "Label") return t.font;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        void Build()
        {
            var go = new GameObject("Launch Intro", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root = (RectTransform)go.transform;
            var font = MenuFont();

            // dusk backdrop (fades away to reveal the island), black on top for the studio card
            var bd = TitleArt.Fill(TitleArt.Rect("Backdrop", root));
            backdrop = bd.gameObject.AddComponent<CanvasGroup>();
            var grad = TitleArt.Raw("Dusk", bd, Gradient(), Color.white); TitleArt.Fill(grad.rectTransform);
            var halo = TitleArt.Raw("Halo", bd, TitleArt.Soft, new Color(1f, 0.85f, 0.95f, 0.55f));
            halo.rectTransform.anchorMin = halo.rectTransform.anchorMax = new Vector2(0.5f, 0.55f);
            halo.rectTransform.sizeDelta = new Vector2(1700f, 1100f);
            var rays = TitleArt.Raw("Rays", bd, TitleArt.Rays, new Color(1f, 0.95f, 0.85f, 0.28f));
            rays.rectTransform.anchorMin = rays.rectTransform.anchorMax = new Vector2(0.5f, 0.55f);
            rays.rectTransform.sizeDelta = new Vector2(2200f, 2200f);
            rays.gameObject.AddComponent<UIOrnament>().spinSpeed = 4f;

            // the logo, big and centred, in three layers
            logo = TitleArt.Rect("Logo", root);
            logo.anchorMin = logo.anchorMax = new Vector2(0.5f, 0.5f);
            logoSize = new Vector2(1000f, 638f);
            logo.sizeDelta = logoSize;
            logo.anchoredPosition = new Vector2(0f, 60f);
            logoGroup = logo.gameObject.AddComponent<CanvasGroup>();
            pieces = new RawImage[3];
            for (int i = 0; i < 3; i++)
            {
                pieces[i] = TitleArt.Raw(new[] { "SOAR", "SINK", "Amp" }[i], logo, TitleArt.HasLogo ? TitleArt.Logo[i] : null, Color.white);
                TitleArt.Fill(pieces[i].rectTransform);
                pieces[i].color = new Color(1f, 1f, 1f, 0f);
            }

            tagText = MakeText("Tagline", root, font, 40, new Color(1f, 0.97f, 0.9f));
            tagRt = tagText.rectTransform;
            tagRt.anchorMin = tagRt.anchorMax = new Vector2(0.5f, 0.5f);
            tagRt.anchoredPosition = new Vector2(0f, -310f);
            tagRt.sizeDelta = new Vector2(1400f, 60f);
            var ts = tagText.gameObject.AddComponent<Shadow>(); ts.effectColor = new Color(0.25f, 0.15f, 0.35f, 0.6f); ts.effectDistance = new Vector2(0f, -3f);

            flash = TitleArt.Fill(TitleArt.Rect("Flash", root)).gameObject.AddComponent<Image>();
            flash.color = new Color(1f, 0.98f, 0.92f, 0f); flash.raycastTarget = false;

            // cinematic bars
            barTop = Bar("Bar Top", true); barBottom = Bar("Bar Bottom", false);

            // studio card on black
            var bl = TitleArt.Fill(TitleArt.Rect("Black", root));
            bl.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.03f, 0.06f);
            black = bl.gameObject.AddComponent<CanvasGroup>();
            studio = TitleArt.Rect("Studio", root);
            studio.anchorMin = studio.anchorMax = new Vector2(0.5f, 0.5f);
            studio.sizeDelta = new Vector2(1400f, 300f);
            studioGroup = studio.gameObject.AddComponent<CanvasGroup>();
            studioGroup.alpha = 0f;
            var star = TitleArt.Raw("Star", studio, TitleArt.Soft, new Color(1f, 0.86f, 0.55f, 0.9f));
            star.rectTransform.anchoredPosition = new Vector2(0f, 70f); star.rectTransform.sizeDelta = new Vector2(46f, 46f);
            star.gameObject.AddComponent<UIOrnament>().spinSpeed = 40f;
            studioText = MakeText("Name", studio, font, 46, new Color(1f, 0.96f, 0.9f));
            studioText.rectTransform.sizeDelta = new Vector2(1400f, 70f);
            studioText.text = Presenter;
            studioSub = MakeText("Presents", studio, font, 24, new Color(0.85f, 0.78f, 0.95f));
            studioSub.rectTransform.anchoredPosition = new Vector2(0f, -56f);
            studioSub.rectTransform.sizeDelta = new Vector2(600f, 40f);
            studioSub.text = "p r e s e n t s";

            // skip hint, bottom right
            skipRt = TitleArt.Rect("Skip", root);
            skipRt.anchorMin = skipRt.anchorMax = skipRt.pivot = new Vector2(1f, 0f);
            skipRt.anchoredPosition = new Vector2(-48f, 34f);
            skipRt.sizeDelta = new Vector2(500f, 40f);
            skipGroup = skipRt.gameObject.AddComponent<CanvasGroup>(); skipGroup.alpha = 0f;
            var sk = MakeText("Text", skipRt, font, 22, new Color(1f, 1f, 1f, 0.7f));
            TitleArt.Fill(sk.rectTransform);
            sk.alignment = TextAnchor.MiddleRight;
            sk.text = "Press any key to skip";
        }

        RectTransform Bar(string name, bool top)
        {
            var rt = TitleArt.Rect(name, root);
            rt.anchorMin = new Vector2(0f, top ? 1f : 0f); rt.anchorMax = new Vector2(1f, top ? 1f : 0f);
            rt.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rt.sizeDelta = new Vector2(0f, 130f);
            rt.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.03f, 0.06f);
            return rt;
        }

        static Text MakeText(string name, Transform parent, Font font, int size, Color c)
        {
            var t = TitleArt.Rect(name, parent).gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = c; t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static Texture2D Gradient()
        {
            var t = new Texture2D(4, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Color top = new Color(0.27f, 0.19f, 0.42f), mid = new Color(0.78f, 0.56f, 0.78f), low = new Color(1f, 0.82f, 0.66f);
            for (int y = 0; y < 64; y++)
            {
                float v = y / 63f;
                Color c = v > 0.5f ? Color.Lerp(mid, top, (v - 0.5f) * 2f) : Color.Lerp(low, mid, v * 2f);
                for (int x = 0; x < 4; x++) t.SetPixel(x, y, c);
            }
            t.Apply();
            return t;
        }

        // ------------------------------------------------------------------ effects

        void Burst(Vector2 at, int count, Color color, float speed, float size, float spread, float upBias, float life)
        {
            for (int i = 0; i < count; i++)
            {
                var img = TitleArt.Raw("Bit", logo.parent, TitleArt.Soft, color);
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = at + new Vector2(Random.Range(-spread, spread), 0f);
                float s = size * Random.Range(0.6f, 1.4f);
                rt.sizeDelta = new Vector2(s, s);
                float a = Random.Range(0f, Mathf.PI * 2f);
                var v = new Vector2(Mathf.Cos(a), Mathf.Abs(Mathf.Sin(a)) * upBias + Mathf.Sin(a) * (1f - upBias)) * speed * Random.Range(0.5f, 1.2f);
                float l = life * Random.Range(0.7f, 1.2f);
                bits.Add((rt, v, l, l, img));
            }
        }

        void Streaks(Vector2 at, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var img = TitleArt.Raw("Streak", logo.parent, TitleArt.Streak, new Color(1f, 0.95f, 0.8f, 0.85f));
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = at + new Vector2(Random.Range(-420f, 420f), Random.Range(-260f, 0f));
                rt.sizeDelta = new Vector2(Random.Range(140f, 260f), 5f);
                rt.localEulerAngles = new Vector3(0f, 0f, 90f);
                float l = Random.Range(0.35f, 0.6f);
                bits.Add((rt, new Vector2(0f, Random.Range(900f, 1500f)), l, l, img));
            }
        }

        // ------------------------------------------------------------------ timeline

        void Skip()
        {
            if (finishing || done) return;
            finishing = true;
            finishT = 0f;
        }

        void Update()
        {
            if (done) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            time += dt;
            if (!finishing && time > 1.0f && (Input.anyKeyDown || Input.GetMouseButtonDown(0))) Skip();
            skipGroup.alpha = Mathf.MoveTowards(skipGroup.alpha, !finishing && time > 1.2f && time < tMenu ? 1f : 0f, dt * 2f);

            if (finishing)
            {
                // quick, clean wrap-up: everything snaps to the menu state with a fade
                finishT += dt / 0.6f;
                black.alpha = Mathf.Max(black.alpha - dt * 4f, 0f);
                float k = TitleArt.EaseOutCubic(finishT);
                backdrop.alpha = Mathf.Min(backdrop.alpha, 1f - k);
                logoGroup.alpha = Mathf.Min(logoGroup.alpha, 1f - k);
                studioGroup.alpha = 0f;
                tagText.color = new Color(1f, 0.97f, 0.9f, Mathf.Min(tagText.color.a, 1f - k));
                Bars(1f - k);
                if (cam) cam.transform.SetPositionAndRotation(Vector3.Lerp(cam.transform.position, camPos, k), Quaternion.Slerp(cam.transform.rotation, camRot, k));
                ShowMenu(k);
                if (finishT >= 1f) End();
                UpdateBits(dt);
                return;
            }

            // 1. studio card
            float sIn = Mathf.InverseLerp(tStudioIn, tStudioIn + 0.7f, time), sOut = Mathf.InverseLerp(tStudioOut - 0.5f, tStudioOut, time);
            studioGroup.alpha = sIn * (1f - sOut);
            studio.localScale = Vector3.one * (0.94f + 0.06f * TitleArt.EaseOutCubic(Mathf.InverseLerp(tStudioIn, tStudioOut, time)));
            studioText.text = Spaced(Presenter, Mathf.Lerp(3f, 1f, TitleArt.EaseOutCubic(sIn)));
            black.alpha = 1f - Mathf.InverseLerp(tStudioOut, tStudioOut + 0.6f, time);

            // 2. logo build
            float wSink = Mathf.InverseLerp(tSink, tSink + 0.32f, time);
            if (time >= tSink)
            {
                // SINK falls from above, hits hard, squashes
                float y = Mathf.Lerp(700f, 0f, TitleArt.EaseInQuad(wSink));
                float squash = time > tSink + 0.32f ? Mathf.Exp(-(time - tSink - 0.32f) * 9f) * Mathf.Cos((time - tSink - 0.32f) * 30f) : 0f;
                var r = pieces[1].rectTransform;
                r.anchoredPosition = new Vector2(0f, y);
                r.localScale = new Vector3(1f + 0.12f * squash, 1f - 0.16f * squash, 1f);
                pieces[1].color = new Color(1f, 1f, 1f, Mathf.Clamp01(wSink * 3f));
                if (!sinkHit && wSink >= 1f)
                {
                    sinkHit = true; shake = 1f;
                    Burst(new Vector2(-150f, 40f), 26, new Color(0.98f, 0.9f, 0.65f, 0.9f), 520f, 34f, 260f, 0.85f, 0.9f);
                    GameAudio.Play("ability.heavy", 1f); GameAudio.Play("door.thud", 0.7f);
                }
            }
            float wSoar = Mathf.InverseLerp(tSoar, tSoar + 0.42f, time);
            if (time >= tSoar)
            {
                // SOAR rockets up from below, overshoots and settles
                var r = pieces[0].rectTransform;
                r.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(-760f, 0f, TitleArt.EaseOutBack(wSoar, 1.4f)));
                pieces[0].color = new Color(1f, 1f, 1f, Mathf.Clamp01(wSoar * 2.5f));
                if (!soarHit) { soarHit = true; Streaks(new Vector2(0f, -100f), 16); GameAudio.Play("ability.grow", 1f); }
            }
            float wAmp = Mathf.InverseLerp(tAmp, tAmp + 0.5f, time);
            if (time >= tAmp)
            {
                var r = pieces[2].rectTransform;
                float s = TitleArt.EaseOutBack(wAmp, 2.6f);
                r.localScale = Vector3.one * s;
                r.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(-200f, 0f, TitleArt.EaseOutCubic(wAmp)));
                pieces[2].color = new Color(1f, 1f, 1f, Mathf.Clamp01(wAmp * 3f));
                if (!ampHit)
                {
                    ampHit = true;
                    Burst(new Vector2(150f, 40f), 18, new Color(0.88f, 0.72f, 1f, 0.95f), 620f, 22f, 20f, 0f, 0.8f);
                    GameAudio.Play("ability.normal", 1f);
                }
            }
            if (time >= tFlash && !flashHit)
            {
                flashHit = true;
                if (title) title.Shine();
                Burst(new Vector2(0f, 60f), 30, new Color(1f, 0.93f, 0.7f, 0.9f), 900f, 18f, 40f, 0f, 1.1f);
            }
            flash.color = new Color(1f, 0.98f, 0.92f, 0.85f * Mathf.Exp(-Mathf.Max(0f, time - tFlash) * 5f) * (time >= tFlash ? 1f : 0f));
            // logo breathes while it is on show
            float idle = time > tFlash ? 1f + 0.015f * Mathf.Sin((time - tFlash) * 2.2f) : 1f;

            // tagline types in
            int n = Mathf.Clamp(Mathf.FloorToInt((time - tTag) * 32f), 0, Tagline.Length);
            tagText.text = Tagline.Substring(0, n) + (n < Tagline.Length ? "<color=#00000000>" + Tagline.Substring(n) + "</color>" : "");
            float tagFade = 1f - Mathf.InverseLerp(tFly - 0.3f, tFly + 0.2f, time);
            tagText.color = new Color(1f, 0.97f, 0.9f, tagFade);

            // 3. reveal: the dusk backdrop clears and the camera glides down onto the island
            backdrop.alpha = 1f - TitleArt.EaseInOut(Mathf.InverseLerp(tReveal, tReveal + 2.2f, time));
            if (cam)
            {
                float c = TitleArt.EaseInOut(Mathf.InverseLerp(tReveal - 0.6f, tCamEnd, time));
                cam.transform.SetPositionAndRotation(Vector3.Lerp(camStartPos, camPos, c), Quaternion.Slerp(camStartRot, camRot, c));
            }
            Bars(1f - TitleArt.EaseInOut(Mathf.InverseLerp(tFly, tFlyEnd, time)));

            // 4. the logo flies to its spot on the menu
            float f = TitleArt.EaseInOut(Mathf.InverseLerp(tFly, tFlyEnd, time));
            Vector3 centre = root.TransformPoint(new Vector3(0f, 60f, 0f));
            Vector3 target = centre; float targetScale = 1f;
            if (title && title.LogoArt)
            {
                var corners = new Vector3[4];
                title.LogoArt.GetWorldCorners(corners);
                target = (corners[0] + corners[2]) * 0.5f;
                float worldW = corners[2].x - corners[0].x;
                float myW = logoSize.x * root.lossyScale.x;
                targetScale = worldW / Mathf.Max(1f, myW);
            }
            logo.position = Vector3.Lerp(centre, target, f);
            logo.localScale = Vector3.one * Mathf.Lerp(idle, targetScale, f);
            if (shake > 0f)
            {
                shake = Mathf.Max(0f, shake - dt * 3.5f);
                logo.anchoredPosition += Random.insideUnitCircle * 16f * shake;
                if (cam) cam.transform.position += (Vector3)(Random.insideUnitCircle * 0.12f * shake);
            }
            if (time >= tFlyEnd)
            {
                logoGroup.alpha = 0f;
                if (title) title.SetLogoVisible(true);
            }
            else if (title) title.SetLogoVisible(false);

            ShowMenu(TitleArt.EaseOutCubic(Mathf.InverseLerp(tMenu, tMenu + 0.9f, time)));
            UpdateBits(dt);
            if (time >= tEnd) End();
        }

        void Bars(float k)
        {
            barTop.sizeDelta = new Vector2(0f, 130f * k);
            barBottom.sizeDelta = new Vector2(0f, 130f * k);
        }

        void ShowMenu(float k)
        {
            if (menuGroup)
            {
                menuGroup.alpha = k;
                menuCol.anchoredPosition = menuColPos + new Vector2(-70f * (1f - k), 0f);
            }
            if (kidsGroup)
            {
                kidsGroup.alpha = k;
                kidsGroup.transform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, k);
            }
        }

        void UpdateBits(float dt)
        {
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                b.life -= dt;
                if (b.life <= 0f) { Destroy(b.rt.gameObject); bits.RemoveAt(i); continue; }
                b.vel *= Mathf.Exp(-2.2f * dt);
                b.rt.anchoredPosition += b.vel * dt;
                var c = b.img.color; c.a = Mathf.Clamp01(b.life / b.max) * 0.9f; b.img.color = c;
                bits[i] = b;
            }
        }

        static string Spaced(string s, float gap)
        {
            int n = Mathf.RoundToInt(gap);
            if (n <= 1) return s;
            var pad = new string(' ', n - 1);
            var sb = new System.Text.StringBuilder();
            foreach (char ch in s) { sb.Append(ch); sb.Append(pad); }
            return sb.ToString().TrimEnd();
        }

        void End()
        {
            if (done) return;
            done = true;
            Running = false;
            if (cam) cam.transform.SetPositionAndRotation(camPos, camRot);
            ShowMenu(1f);
            if (menuGroup) menuGroup.interactable = true;
            if (title) title.SetLogoVisible(true);
            Destroy(root.gameObject);
            Destroy(this);
        }

        void OnDestroy()
        {
            if (active == this) active = null;
            if (!done) { Running = false; if (menuGroup) { menuGroup.alpha = 1f; menuGroup.interactable = true; } }
        }
    }
}
