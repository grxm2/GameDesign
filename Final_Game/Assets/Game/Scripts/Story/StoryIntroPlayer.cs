using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>
    /// Plays a <see cref="StoryIntroData"/> as a narrated "moving storybook" (in the spirit of the painted
    /// story recaps in The Witcher 3): each panel is a stack of flat pictures at different depths, filmed by a
    /// perspective camera that drifts slowly so near layers slide past far ones. Layers can act on cue (grow,
    /// thump, launch, tilt, flash…) with sound, camera shake and particle bursts; name cards slide in; panels
    /// change with an ink wipe while the old one keeps moving underneath (a second camera); black bars frame it
    /// like a film and subtitles follow the voice-over. Tap Space for the next panel, hold to skip.
    /// Everything is built at runtime from the data, so swapping art is an inspector job.
    /// </summary>
    public class StoryIntroPlayer : MonoBehaviour
    {
        public const string SceneName = "StoryIntro";
        /// <summary>The ending story, played after the last stage's waygate (<see cref="PlayEndingAfterFinalStage"/>).</summary>
        public const string EndingSceneName = "StoryEnding";

        /// <summary>Set false to keep the old final-clear card instead of the ending story.</summary>
        public static bool PlayEndingAfterFinalStage = true;

        /// <summary>True when the last stage's portal should lead into the ending story.</summary>
        public static bool EndingAvailable => PlayEndingAfterFinalStage && Application.CanStreamedLevelBeLoaded(EndingSceneName);
        const float PanelSpacing = 3000f;
        const float HoldToSkip = 1.0f, TapMax = 0.35f;
        static readonly int[] TransitionOrder = { 0, 1, 7, 8, 6, 3, 5 };
        static readonly string[] ThaiFonts = { "Leelawadee UI", "Leelawadee", "Tahoma", "Thonburi", "Noto Sans Thai", "Segoe UI", "Arial" };
        static readonly Color Ink = new Color(0.04f, 0.035f, 0.05f);

        public StoryIntroData data;
        public Camera cam;

        /// <summary>Opens the intro scene; when it ends, <paramref name="then"/> loads (default: the data's next scene).</summary>
        public static void Play(string then = null)
        {
            nextOverride = then;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneName);
        }
        static string nextOverride;

        // ------------------------------------------------------------------ Start Game hook

        /// <summary>Set false to never show the story from Start Game.</summary>
        public static bool PlayOnStartGame = true;
        static bool shownThisLaunch, reopenModeSelect;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            shownThisLaunch = reopenModeSelect = false;
            nextOverride = null;
            Playing = false;
        }

        /// <summary>
        /// Called by the view-mode screen as Start Game opens it. The first time per launch it plays the story
        /// instead (returns true) and, once the story is over or skipped, comes back to the menu and opens the
        /// view-mode screen — so the one-take sky dive into Stage 1 stays unbroken.
        /// </summary>
        public static bool PlayBeforeModeSelect()
        {
            if (!PlayOnStartGame || shownThisLaunch || !Application.CanStreamedLevelBeLoaded(SceneName)) return false;
            shownThisLaunch = true;
            reopenModeSelect = true;
            SceneManager.sceneLoaded -= ReturnedToMenu;
            SceneManager.sceneLoaded += ReturnedToMenu;
            Play(GameFlow.MainMenuScene);
            return true;
        }

        static void ReturnedToMenu(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != GameFlow.MainMenuScene || !reopenModeSelect) return;
            SceneManager.sceneLoaded -= ReturnedToMenu;
            reopenModeSelect = false;
            new GameObject("Story → Mode Select").AddComponent<MenuReturn>();
        }

        /// <summary>Fades the menu in from the story's black and opens the view-mode screen.</summary>
        sealed class MenuReturn : MonoBehaviour
        {
            IEnumerator Start()
            {
                var canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 500;
                var img = new GameObject("Black", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                var rt = (RectTransform)img.transform;
                rt.SetParent(transform, false);
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                img.color = Ink;
                img.raycastTarget = false;

                yield return null; // let the menu's own Start run first
                yield return null;
                var screen = FindAnyObjectByType<ModeSelectScreen>(FindObjectsInactive.Include);
                if (screen) screen.Open();

                for (float t = 0f; t < 0.9f; t += Time.unscaledDeltaTime)
                {
                    img.color = new Color(Ink.r, Ink.g, Ink.b, 1f - Mathf.SmoothStep(0f, 1f, t / 0.9f));
                    yield return null;
                }
                Destroy(gameObject);
            }
        }

        // ------------------------------------------------------------------ state

        class Layer
        {
            public StoryLayer def;
            public Transform t;
            public Material mat;
            public Vector3 basePos, baseScale, pivot;
            public float frameH, frameW, phase;
            public bool[] fired;
        }

        class Panel
        {
            public StoryPanel def;
            public Transform root;
            public readonly List<Layer> layers = new List<Layer>();
            public float length;
            public Vector3 origin;
            public ParticleSystem sparkle, dust, light;
        }

        readonly List<Panel> panels = new List<Panel>();
        Camera prevCam;
        RenderTexture prevRT;
        AudioSource voice;
        float soundtrackPanelStart;
        Font font, titleFont;
        Material wipeMat;

        // UI
        CanvasGroup black, subtitleGroup, hintGroup, cardGroup, chapterGroup;
        RawImage prevImage, cardPortrait, cardIcon;
        Image flash, cardAccent;
        Text subtitle, cardTitle, cardSub, chapterTitle, chapterSub;
        RectTransform holdBar, cardRoot, chapterRoot;
        // console-style skip / next prompts (bottom right) and the name card's pieces
        RectTransform skipRoot, cardChip, cardBadge;
        Image skipRing, skipKey, cardDisc, cardChipBg;
        Text skipLabel, nextLabel;
        CanvasGroup promptGroup;
        float skipPop;
        static Sprite sCircle, sRing, sRound;
        float barHeight;

        int current = -1, previous = -1;
        float time, prevTime, dissolveLeft;
        bool advance, skipping;
        float hold, hintUntil, shake, flashLevel;
        Vector2 mouse;
        int shownLine = -1;
        string[] lines;
        float[] lineStarts;

        public static bool Playing { get; private set; }
        static StoryIntroPlayer active;
        public static bool HasSoundtrack => active && active.isActiveAndEnabled && active.data && active.data.soundtrack;

        /// <summary>Ends the story now (same as holding the skip key).</summary>
        public static void SkipAll()
        {
            if (active) active.skipping = true;
        }

        void Awake() => active = this;

        // ------------------------------------------------------------------ setup

        void Start()
        {
            if (!data || data.panels.Count == 0) { Debug.LogWarning("[StoryIntro] No story data — going on."); Finish(); return; }
            if (!cam) cam = Camera.main;
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, 2500f);
            Playing = true;

            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            voice.priority = 0;
            GameAudio.Route(voice, AudioBus.SFX);

            font = Font.CreateDynamicFontFromOSFont(ThaiFonts, 40);
            titleFont = data.titleFont ? data.titleFont : font;
            if (data.wipeMaterial) wipeMat = new Material(data.wipeMaterial);
            BuildUI();

            float aspect = Mathf.Max(1.2f, (float)Screen.width / Mathf.Max(1, Screen.height));
            for (int i = 0; i < data.panels.Count; i++) panels.Add(BuildPanel(data.panels[i], i, aspect));

            // second camera: keeps the outgoing panel alive during the transition
            var go = new GameObject("Story Prev Camera");
            go.transform.SetParent(transform, false);
            prevCam = go.AddComponent<Camera>();
            prevCam.CopyFrom(cam);
            var grade = cam.GetComponent<CozyGrade>();
            if (grade)
            {
                var g = go.AddComponent<CozyGrade>();
                g.shader = grade.shader;
                g.vignette = grade.vignette; g.grain = grade.grain; g.bloomIntensity = grade.bloomIntensity;
            }
            prevCam.enabled = false;

            StartCoroutine(Run());
        }

        void OnDestroy()
        {
            Playing = false;
            if (prevRT) { prevRT.Release(); Destroy(prevRT); }
        }

        Panel BuildPanel(StoryPanel def, int index, float aspect)
        {
            var p = new Panel { def = def, origin = new Vector3(index * PanelSpacing, 0f, 0f) };
            p.root = new GameObject("Panel " + (index + 1) + " · " + def.title).transform;
            p.root.SetParent(transform, false);
            p.root.position = p.origin;

            float voiceNeeds = !data.soundtrack && def.voice ? def.voiceDelay + def.voice.length + 1.4f : 0f;
            p.length = Mathf.Max(def.duration, voiceNeeds, 2f);

            // the camera may overshoot "to" a little while the panel dissolves out: cover that too
            Vector3 overshootTo = def.cameraFrom + (def.cameraTo - def.cameraFrom) * 1.2f;
            float mouseRoom = data.mouseParallax;

            for (int i = 0; i < def.layers.Count; i++)
            {
                var l = def.layers[i];
                if (l == null || !l.image) continue;
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(quad.GetComponent<Collider>());
                quad.name = l.name;
                quad.transform.SetParent(p.root, false);
                var r = quad.GetComponent<MeshRenderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                var m = l.additive && data.additiveMaterial ? new Material(data.additiveMaterial) : new Material(Shader.Find("Sprites/Default"));
                m.mainTexture = l.image;
                m.color = l.tint;
                m.renderQueue = 3000 + i; // layers are listed back to front
                r.sharedMaterial = m;

                float texAspect = (float)l.image.width / Mathf.Max(1, l.image.height);
                float dist0 = Mathf.Max(0.5f, l.depth - def.cameraFrom.z);
                float frameH = 2f * dist0 * Mathf.Tan(def.fovFrom * 0.5f * Mathf.Deg2Rad);
                float frameW = frameH * aspect;
                float w, h;
                Vector3 pos;
                // how much of the plane the moving camera can ever see (both ends of the move + overshoot)
                float needHalfH = 0f, needHalfW = 0f;
                foreach (var (camPos, fov) in new[] { (def.cameraFrom, def.fovFrom), (def.cameraTo, def.fovTo), (overshootTo, def.fovTo) })
                {
                    float dist = Mathf.Max(0.5f, l.depth - camPos.z);
                    float hh = dist * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
                    needHalfH = Mathf.Max(needHalfH, hh + Mathf.Abs(camPos.y) + mouseRoom);
                    needHalfW = Mathf.Max(needHalfW, hh * aspect + Mathf.Abs(camPos.x) + mouseRoom);
                }
                float travel = p.length * 1.3f;
                needHalfW += Mathf.Abs(l.drift.x) * frameW * travel + Mathf.Abs(l.sway) * 0.02f * frameW;
                needHalfH += (Mathf.Abs(l.drift.y) * travel + l.bob) * frameH;
                if (l.fillFrame)
                {
                    h = Mathf.Max(2f * needHalfH, 2f * needHalfW / texAspect) * 1.03f;
                    w = h * texAspect;
                    pos = new Vector3(0f, 0f, l.depth);
                }
                else if (l.spanWidth)
                {
                    // height as authored; stretched sideways if needed so its ends never show
                    h = l.size * frameH;
                    w = Mathf.Max(h * texAspect, 2f * needHalfW * 1.03f);
                    pos = new Vector3(0f, def.cameraFrom.y + l.offset.y * frameH, l.depth);
                }
                else
                {
                    h = l.size * frameH;
                    w = h * texAspect;
                    pos = new Vector3(def.cameraFrom.x + l.offset.x * frameH, def.cameraFrom.y + l.offset.y * frameH, l.depth);
                }
                var scale = new Vector3(l.flipX ? -w : w, h, 1f);
                quad.transform.localPosition = pos;
                quad.transform.localScale = scale;
                var pivot = l.hasPivot ? new Vector3(def.cameraFrom.x + l.pivot.x * frameH, def.cameraFrom.y + l.pivot.y * frameH, l.depth) : pos;
                p.layers.Add(new Layer
                {
                    def = l, t = quad.transform, mat = m, basePos = pos, baseScale = scale, pivot = pivot,
                    frameH = frameH, frameW = frameW, phase = Random.value * 10f, fired = new bool[l.actions.Count]
                });
            }

            if (def.motes > 0.01f) BuildMotes(p, def);
            p.sparkle = BurstSystem(p, "Sparkles", false);
            p.dust = BurstSystem(p, "Dust", true);
            p.light = BurstSystem(p, "Light", false);
            p.root.gameObject.SetActive(false);
            return p;
        }

        Material ParticleMaterial(bool additive)
        {
            var m = additive && data.additiveMaterial ? new Material(data.additiveMaterial) : new Material(Shader.Find("Sprites/Default"));
            m.mainTexture = data.moteTexture;
            m.renderQueue = 3200;
            return m;
        }

        ParticleSystem BurstSystem(Panel p, string name, bool heavy)
        {
            var go = new GameObject(name);
            go.transform.SetParent(p.root, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = 400;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.gravityModifier = heavy ? 0.15f : -0.02f;
            var em = ps.emission; em.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true; limit.drag = heavy ? 2.2f : 1.4f; limit.dampen = 0f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, heavy ? AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.6f) : AnimationCurve.EaseInOut(0f, 1f, 1f, 0.2f));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = ParticleMaterial(!heavy);
            ps.Play();
            return ps;
        }

        void BuildMotes(Panel p, StoryPanel def)
        {
            var go = new GameObject("Motes");
            go.transform.SetParent(p.root, false);
            Vector3 mid = (def.cameraFrom + def.cameraTo) * 0.5f;
            go.transform.localPosition = new Vector3(mid.x, mid.y, mid.z + 6f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 10f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 11f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.075f);
            main.startColor = def.moteColor;
            main.maxParticles = Mathf.RoundToInt(140 * def.motes);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            var em = ps.emission;
            em.rateOverTime = 12f * def.motes;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(9f + Mathf.Abs(def.cameraTo.x - def.cameraFrom.x) * 2f, 5f, 9f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.12f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.03f, 0.08f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.08f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.1f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = ParticleMaterial(false);
            ps.Play();
        }

        // ------------------------------------------------------------------ UI

        void BuildUI()
        {
            var canvasGo = new GameObject("Story UI", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f; // sizes follow the screen height, like the letterbox
            var root = canvasGo.transform;

            prevImage = Stretch(new GameObject("Previous Panel", typeof(RawImage)), root).GetComponent<RawImage>();
            prevImage.raycastTarget = false;
            prevImage.enabled = false;
            if (wipeMat) prevImage.material = wipeMat;

            flash = Stretch(new GameObject("Flash", typeof(Image)), root).GetComponent<Image>();
            flash.color = new Color(1f, 0.97f, 0.9f, 0f);
            flash.raycastTarget = false;

            MakeSprites();
            BuildCard(root);
            BuildChapter(root);

            // film bars
            barHeight = 1080f * data.letterbox;
            foreach (bool top in new[] { false, true })
            {
                var bar = Stretch(new GameObject(top ? "Bar Top" : "Bar Bottom", typeof(Image)), root);
                bar.anchorMin = new Vector2(0f, top ? 1f : 0f);
                bar.anchorMax = new Vector2(1f, top ? 1f : 0f);
                bar.pivot = new Vector2(0.5f, top ? 1f : 0f);
                bar.sizeDelta = new Vector2(0f, barHeight);
                var img = bar.GetComponent<Image>();
                img.color = Ink;
                img.raycastTarget = false;
            }

            var subGo = new GameObject("Subtitle", typeof(RectTransform), typeof(CanvasGroup), typeof(Text), typeof(Shadow));
            var subRt = (RectTransform)subGo.transform;
            subRt.SetParent(root, false);
            subRt.anchorMin = subRt.anchorMax = new Vector2(0.5f, 0f);
            subRt.pivot = new Vector2(0.5f, 0.5f);
            subRt.anchoredPosition = new Vector2(0f, Mathf.Max(54f, barHeight * 0.5f));
            subRt.sizeDelta = new Vector2(1700f, 110f);
            subtitle = subGo.GetComponent<Text>();
            subtitle.font = font;
            subtitle.fontSize = 38;
            subtitle.lineSpacing = 1.1f;
            subtitle.alignment = TextAnchor.MiddleCenter;
            subtitle.color = new Color(1f, 0.95f, 0.86f);
            subtitle.horizontalOverflow = HorizontalWrapMode.Wrap;
            subtitle.verticalOverflow = VerticalWrapMode.Overflow;
            subtitle.raycastTarget = false;
            var shadow = subGo.GetComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
            shadow.effectDistance = new Vector2(2f, -2f);
            subtitleGroup = subGo.GetComponent<CanvasGroup>();
            subtitleGroup.alpha = 0f;

            // console-style prompts, bottom-right in the bar:  [→] Next     (( SPACE )) Hold to skip
            var promptGo = new GameObject("Prompts", typeof(RectTransform), typeof(CanvasGroup));
            skipRoot = (RectTransform)promptGo.transform;
            skipRoot.SetParent(root, false);
            skipRoot.anchorMin = skipRoot.anchorMax = skipRoot.pivot = new Vector2(1f, 0f);
            skipRoot.anchoredPosition = new Vector2(-56f, barHeight * 0.5f);
            skipRoot.sizeDelta = new Vector2(0f, 0f);
            promptGroup = promptGo.GetComponent<CanvasGroup>();
            promptGroup.alpha = 0.55f;
            hintGroup = promptGroup;

            skipLabel = MakeText("Skip Label", skipRoot, font, 26, TextAnchor.MiddleRight);
            skipLabel.rectTransform.anchorMin = skipLabel.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            skipLabel.rectTransform.pivot = new Vector2(1f, 0.5f);
            skipLabel.rectTransform.anchoredPosition = Vector2.zero;
            skipLabel.rectTransform.sizeDelta = new Vector2(220f, 40f);
            skipLabel.text = "\u0E01\u0E14\u0E04\u0E49\u0E32\u0E07\u0E40\u0E1E\u0E37\u0E48\u0E2D\u0E02\u0E49\u0E32\u0E21";   // "hold to skip"
            skipLabel.color = new Color(1f, 0.96f, 0.9f);
            skipLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            float skipW = skipLabel.preferredWidth;

            // the round "button" with a gold ring that fills while held
            var btn = new GameObject("Skip Button", typeof(RectTransform)).GetComponent<RectTransform>();
            btn.SetParent(skipRoot, false);
            btn.anchorMin = btn.anchorMax = new Vector2(1f, 0.5f);
            btn.anchoredPosition = new Vector2(-skipW - 44f, 0f);
            btn.sizeDelta = new Vector2(62f, 62f);
            var ringBack = new GameObject("Ring Back", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            ringBack.rectTransform.SetParent(btn, false); Stretch(ringBack.gameObject, btn);
            ringBack.sprite = sRing; ringBack.color = new Color(1f, 1f, 1f, 0.22f); ringBack.raycastTarget = false;
            skipRing = new GameObject("Ring", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            Stretch(skipRing.gameObject, btn);
            skipRing.sprite = sRing; skipRing.type = Image.Type.Filled; skipRing.fillMethod = Image.FillMethod.Radial360;
            skipRing.fillOrigin = (int)Image.Origin360.Top; skipRing.fillClockwise = true; skipRing.fillAmount = 0f;
            skipRing.color = new Color(0.95f, 0.8f, 0.42f); skipRing.raycastTarget = false;
            skipKey = new GameObject("Key", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var keyRt = skipKey.rectTransform; keyRt.SetParent(btn, false);
            keyRt.anchorMin = keyRt.anchorMax = new Vector2(0.5f, 0.5f); keyRt.sizeDelta = new Vector2(46f, 46f);
            skipKey.sprite = sCircle; skipKey.color = new Color(0.95f, 0.93f, 0.97f); skipKey.raycastTarget = false;
            var keyText = MakeText("Glyph", keyRt, font, 13, TextAnchor.MiddleCenter);
            Stretch(keyText.gameObject, keyRt);
            keyText.text = "SPACE"; keyText.fontStyle = FontStyle.Bold; keyText.color = new Color(0.2f, 0.15f, 0.26f);

            // "next" prompt to the left
            nextLabel = MakeText("Next Label", skipRoot, font, 26, TextAnchor.MiddleRight);
            nextLabel.rectTransform.anchorMin = nextLabel.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            nextLabel.rectTransform.pivot = new Vector2(1f, 0.5f);
            nextLabel.text = "\u0E16\u0E31\u0E14\u0E44\u0E1B";   // "next"
            nextLabel.color = new Color(1f, 0.96f, 0.9f);
            float nextX = -skipW - 44f - 62f - 46f;
            nextLabel.rectTransform.anchoredPosition = new Vector2(nextX, 0f);
            nextLabel.rectTransform.sizeDelta = new Vector2(120f, 40f);
            var cap = new GameObject("Next Key", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var capRt = cap.rectTransform; capRt.SetParent(skipRoot, false);
            capRt.anchorMin = capRt.anchorMax = new Vector2(1f, 0.5f); capRt.pivot = new Vector2(1f, 0.5f);
            capRt.anchoredPosition = new Vector2(nextX - nextLabel.preferredWidth - 12f, 0f);
            capRt.sizeDelta = new Vector2(44f, 40f);
            cap.sprite = sRound; cap.type = Image.Type.Sliced; cap.pixelsPerUnitMultiplier = 3f;
            cap.color = new Color(0.95f, 0.93f, 0.97f); cap.raycastTarget = false;
            var capText = MakeText("Glyph", capRt, font, 24, TextAnchor.MiddleCenter);
            Stretch(capText.gameObject, capRt);
            capText.text = "\u2192"; capText.fontStyle = FontStyle.Bold; capText.color = new Color(0.2f, 0.15f, 0.26f);
            holdBar = btn;

            var blackRt = Stretch(new GameObject("Fade", typeof(Image), typeof(CanvasGroup)), root);
            var fadeIn = data.fadeInColor; fadeIn.a = 1f;
            blackRt.GetComponent<Image>().color = fadeIn;
            black = blackRt.GetComponent<CanvasGroup>();
            black.alpha = 1f;
            black.blocksRaycasts = false;
        }

        /// <summary>
        /// Character name card: a soft cream card with rounded corners and a gentle shadow, the portrait
        /// sitting in a disc of the kid's colour (poking out above the card), the name in that colour and the
        /// power written in a little tinted pill. Cute and minimal; slides in with a pop.
        /// </summary>
        void BuildCard(Transform root)
        {
            var go = new GameObject("Name Card", typeof(RectTransform), typeof(CanvasGroup));
            cardRoot = (RectTransform)go.transform;
            cardRoot.SetParent(root, false);
            cardRoot.sizeDelta = new Vector2(640f, 156f);
            cardGroup = go.GetComponent<CanvasGroup>();
            cardGroup.alpha = 0f;
            cardGroup.blocksRaycasts = false;

            // soft shadow, then the card
            var shadow = Stretch(new GameObject("Shadow", typeof(Image)), cardRoot).GetComponent<Image>();
            shadow.rectTransform.offsetMin = new Vector2(4f, -10f); shadow.rectTransform.offsetMax = new Vector2(4f, -10f);
            shadow.sprite = sRound; shadow.type = Image.Type.Sliced; shadow.pixelsPerUnitMultiplier = 0.9f;
            shadow.color = new Color(0.24f, 0.16f, 0.32f, 0.22f); shadow.raycastTarget = false;
            var bg = Stretch(new GameObject("Card", typeof(Image)), cardRoot).GetComponent<Image>();
            bg.sprite = sRound; bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 0.9f;
            bg.color = new Color(1f, 0.988f, 0.97f, 0.97f); bg.raycastTarget = false;

            // a thin colour line along the bottom of the card (the kid's colour)
            var accent = new GameObject("Accent", typeof(Image));
            var art = (RectTransform)accent.transform;
            art.SetParent(cardRoot, false);
            art.anchorMin = new Vector2(0f, 0f); art.anchorMax = new Vector2(1f, 0f);
            art.pivot = new Vector2(0.5f, 0f);
            art.offsetMin = new Vector2(200f, 14f); art.offsetMax = new Vector2(-40f, 18f);
            cardAccent = accent.GetComponent<Image>();
            cardAccent.sprite = sRound; cardAccent.type = Image.Type.Sliced; cardAccent.pixelsPerUnitMultiplier = 12f;
            cardAccent.raycastTarget = false;

            // portrait in a colour disc with a white rim, poking out of the card's top-left
            cardBadge = new GameObject("Badge", typeof(RectTransform)).GetComponent<RectTransform>();
            cardBadge.SetParent(cardRoot, false);
            cardBadge.anchorMin = cardBadge.anchorMax = new Vector2(0f, 0f);
            cardBadge.pivot = new Vector2(0.5f, 0.5f);
            cardBadge.anchoredPosition = new Vector2(104f, 96f);
            cardBadge.sizeDelta = new Vector2(176f, 176f);
            var rim = Stretch(new GameObject("Rim", typeof(Image)), cardBadge).GetComponent<Image>();
            rim.sprite = sCircle; rim.color = new Color(1f, 0.988f, 0.97f); rim.raycastTarget = false;
            cardDisc = Stretch(new GameObject("Disc", typeof(Image)), cardBadge).GetComponent<Image>();
            cardDisc.rectTransform.offsetMin = new Vector2(8f, 8f); cardDisc.rectTransform.offsetMax = new Vector2(-8f, -8f);
            cardDisc.sprite = sCircle; cardDisc.raycastTarget = false;
            cardPortrait = new GameObject("Portrait", typeof(RawImage)).GetComponent<RawImage>();
            var prt = (RectTransform)cardPortrait.transform;
            prt.SetParent(cardBadge, false);
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(150f, 150f);
            prt.anchoredPosition = Vector2.zero;
            cardPortrait.raycastTarget = false;

            cardTitle = MakeText("Title", cardRoot, titleFont, 68, TextAnchor.LowerLeft);
            var trt = cardTitle.rectTransform;
            trt.anchorMin = trt.anchorMax = new Vector2(0f, 1f);
            trt.pivot = new Vector2(0f, 1f);
            trt.anchoredPosition = new Vector2(212f, -6f);
            trt.sizeDelta = new Vector2(360f, 80f);

            // little sparkle by the name
            cardIcon = new GameObject("Icon", typeof(RawImage)).GetComponent<RawImage>();
            var irt = (RectTransform)cardIcon.transform;
            irt.SetParent(cardRoot, false);
            irt.anchorMin = irt.anchorMax = new Vector2(1f, 1f);
            irt.pivot = new Vector2(1f, 1f);
            irt.anchoredPosition = new Vector2(-22f, -20f);
            irt.sizeDelta = new Vector2(54f, 54f);
            cardIcon.raycastTarget = false;

            // the power, in a tinted pill
            cardChip = new GameObject("Chip", typeof(RectTransform)).GetComponent<RectTransform>();
            cardChip.SetParent(cardRoot, false);
            cardChip.anchorMin = cardChip.anchorMax = new Vector2(0f, 0f);
            cardChip.pivot = new Vector2(0f, 0f);
            cardChip.anchoredPosition = new Vector2(214f, 32f);
            cardChip.sizeDelta = new Vector2(300f, 44f);
            cardChipBg = Stretch(new GameObject("Pill", typeof(Image)), cardChip).GetComponent<Image>();
            cardChipBg.sprite = sRound; cardChipBg.type = Image.Type.Sliced; cardChipBg.pixelsPerUnitMultiplier = 1.2f;
            cardChipBg.raycastTarget = false;
            cardSub = MakeText("Subtitle", cardChip, font, 25, TextAnchor.MiddleCenter);
            Stretch(cardSub.gameObject, cardChip);
            cardSub.fontStyle = FontStyle.Bold;
        }

        void BuildChapter(Transform root)
        {
            var go = new GameObject("Chapter Title", typeof(RectTransform), typeof(CanvasGroup));
            chapterRoot = (RectTransform)go.transform;
            chapterRoot.SetParent(root, false);
            chapterRoot.anchorMin = chapterRoot.anchorMax = new Vector2(0.5f, 0.5f);
            chapterRoot.sizeDelta = new Vector2(1400f, 260f);
            chapterRoot.anchoredPosition = new Vector2(0f, 150f);
            chapterGroup = go.GetComponent<CanvasGroup>();
            chapterGroup.alpha = 0f;
            chapterGroup.blocksRaycasts = false;
            chapterTitle = MakeText("Title", chapterRoot, titleFont, 120, TextAnchor.MiddleCenter);
            var t = chapterTitle.rectTransform;
            t.anchorMin = new Vector2(0f, 0.4f); t.anchorMax = Vector2.one; t.offsetMin = t.offsetMax = Vector2.zero;
            var sh = chapterTitle.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.55f); sh.effectDistance = new Vector2(3f, -4f);
            chapterSub = MakeText("Subtitle", chapterRoot, font, 40, TextAnchor.UpperCenter);
            var s = chapterSub.rectTransform;
            s.anchorMin = Vector2.zero; s.anchorMax = new Vector2(1f, 0.4f); s.offsetMin = s.offsetMax = Vector2.zero;
            chapterSub.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.6f);
        }

        static Text MakeText(string name, Transform parent, Font f, int size, TextAnchor anchor)
        {
            var t = new GameObject(name, typeof(Text)).GetComponent<Text>();
            t.transform.SetParent(parent, false);
            t.font = f;
            t.fontSize = size;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.color = Color.white;
            return t;
        }

        static RectTransform Stretch(GameObject go, Transform parent)
        {
            var rt = go.GetComponent<RectTransform>();
            if (!rt) rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static void MakeSprites()
        {
            if (sCircle) return;
            sCircle = Disc(128, 0f);
            sRing = Disc(128, 0.18f);
            const int R = 64, rad = 26;
            var t = new Texture2D(R, R, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < R; y++) for (int x = 0; x < R; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(rad - x - 0.5f, x + 0.5f - (R - rad))), dy = Mathf.Max(0f, Mathf.Max(rad - y - 0.5f, y + 0.5f - (R - rad)));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(rad - d + 0.5f)));
            }
            t.Apply();
            sRound = Sprite.Create(t, new Rect(0, 0, R, R), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(rad, rad, rad, rad));
        }

        static Sprite Disc(int n, float hole)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float c = (n - 1) * 0.5f, ro = n * 0.5f - 1f, ri = ro * (1f - hole);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                float a = Mathf.Clamp01(ro - d + 0.5f);
                if (hole > 0f) a *= Mathf.Clamp01(d - ri + 0.5f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Horizontal fade: solid on the left, clear on the right (card backing).</summary>
        static Texture2D SideFade()
        {
            var tex = new Texture2D(64, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 64; x++)
            {
                float a = 1f - Mathf.SmoothStep(0.55f, 1f, x / 63f);
                for (int y = 0; y < 4; y++) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return tex;
        }

        // ------------------------------------------------------------------ flow

        IEnumerator Run()
        {
            if (data.soundtrack)
            {
                voice.clip = data.soundtrack;
                voice.Play();
            }
            for (int i = 0; i < panels.Count && !skipping; i++)
            {
                Enter(i);
                if (i == 0) yield return Fade(1f, 0f, data.fadeInFromBlack);
                while (!skipping && !advance && time < panels[i].length) yield return null;
                soundtrackPanelStart += panels[i].length;
                if (data.soundtrack && advance && !skipping && i + 1 < panels.Count)
                {
                    int sample = Mathf.RoundToInt(soundtrackPanelStart * data.soundtrack.frequency);
                    if (sample < data.soundtrack.samples) voice.timeSamples = sample;
                }
                advance = false;
            }
            skipping = true;
            var fadeImage = black.GetComponent<Image>();
            if (fadeImage.color != Ink)
            {
                // skipped while still coming out of a coloured fade-in: go on from that colour
                if (black.alpha > 0.02f) yield return Fade(black.alpha, 0f, 0.25f);
                fadeImage.color = Ink;
            }
            yield return Fade(black.alpha, 1f, data.fadeOutToBlack);
            Finish();
        }

        void Enter(int index)
        {
            if (current >= 0)
            {
                previous = current;
                prevTime = time;
                dissolveLeft = data.dissolve;
            }
            current = index;
            time = 0f;
            shownLine = -1;
            var p = panels[index];
            p.root.gameObject.SetActive(true);
            foreach (var l in p.layers) for (int i = 0; i < l.fired.Length; i++) l.fired[i] = false;
            cam.backgroundColor = p.def.background;
            PrepareLines(p);
            PrepareCard(p.def.card);

            if (data.soundtrack) return;
            voice.Stop();
            voice.volume = 1f;
            var clip = p.def.voice;
            if (clip) { voice.clip = clip; voice.PlayDelayed(p.def.voiceDelay); }
        }

        void PrepareCard(StoryCard c)
        {
            if (c == null || !c.show) return;
            if (c.centred)
            {
                chapterTitle.text = c.title;
                chapterTitle.color = c.accent;
                chapterSub.text = c.subtitle;
                return;
            }
            cardTitle.text = c.title;
            cardTitle.color = Color.Lerp(c.accent, new Color(0.24f, 0.16f, 0.29f), 0.12f);
            cardSub.text = c.subtitle;
            cardSub.color = Color.Lerp(c.accent, new Color(0.24f, 0.16f, 0.29f), 0.45f);
            cardChipBg.color = new Color(c.accent.r, c.accent.g, c.accent.b, 0.16f);
            cardChip.sizeDelta = new Vector2(cardSub.preferredWidth + 46f, 44f);
            cardDisc.color = Color.Lerp(c.accent, Color.white, 0.35f);
            cardAccent.color = new Color(c.accent.r, c.accent.g, c.accent.b, 0.55f);
            cardPortrait.texture = c.portrait;
            cardPortrait.enabled = c.portrait;
            cardIcon.texture = c.icon;
            cardIcon.enabled = c.icon;
            cardIcon.color = c.accent;
            bool right = c.rightSide;
            cardRoot.anchorMin = cardRoot.anchorMax = new Vector2(right ? 1f : 0f, 0f);
            cardRoot.pivot = new Vector2(right ? 1f : 0f, 0f);
            // lay the card out for its side (no mirroring tricks: mirrored rects slid off the screen edge)
            cardRoot.localScale = Vector3.one;
            const float W = 640f;
            float Side(float fromLeft, float width) => right ? W - fromLeft - width : fromLeft;
            cardBadge.anchoredPosition = new Vector2(right ? W - 104f : 104f, 96f);
            var trt = cardTitle.rectTransform;
            trt.anchorMin = trt.anchorMax = new Vector2(0f, 1f); trt.pivot = new Vector2(0f, 1f);
            trt.anchoredPosition = new Vector2(Side(212f, 360f), -6f);
            cardTitle.alignment = right ? TextAnchor.LowerRight : TextAnchor.LowerLeft;
            cardChip.anchorMin = cardChip.anchorMax = new Vector2(0f, 0f); cardChip.pivot = new Vector2(0f, 0f);
            cardChip.anchoredPosition = new Vector2(Side(214f, cardChip.sizeDelta.x), 32f);
            cardSub.alignment = TextAnchor.MiddleCenter;
            var irt = cardIcon.rectTransform;
            irt.anchorMin = irt.anchorMax = new Vector2(right ? 0f : 1f, 1f);
            irt.pivot = new Vector2(right ? 0f : 1f, 1f);
            irt.anchoredPosition = new Vector2(right ? 22f : -22f, -20f);
            var art = cardAccent.rectTransform;
            art.offsetMin = new Vector2(right ? 40f : 200f, 14f); art.offsetMax = new Vector2(right ? -200f : -40f, 18f);
            foreach (var g in new Graphic[] { cardTitle, cardSub, cardPortrait, cardIcon }) g.rectTransform.localScale = Vector3.one;
        }

        void PrepareLines(Panel p)
        {
            var text = p.def.subtitle ?? "";
            lines = text.Split('|');
            for (int i = 0; i < lines.Length; i++) lines[i] = lines[i].Trim();
            lineStarts = new float[lines.Length + 1];
            bool hasPanelVoice = !data.soundtrack && p.def.voice;
            float start = hasPanelVoice ? p.def.voiceDelay : 0.6f;
            float span = hasPanelVoice ? p.def.voice.length : Mathf.Max(1f, p.length - 1.6f);
            float total = 0f;
            foreach (var l in lines) total += l.Length + 8f;
            float at = start;
            for (int i = 0; i < lines.Length; i++)
            {
                lineStarts[i] = at;
                at += span * (lines[i].Length + 8f) / Mathf.Max(1f, total);
            }
            lineStarts[lines.Length] = hasPanelVoice ? at + 0.6f : p.length - 0.5f;
        }

        IEnumerator Fade(float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                black.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                if (to > from) voice.volume = 1f - black.alpha;
                yield return null;
            }
            black.alpha = to;
        }

        void Finish()
        {
            Playing = false;
            string next = !string.IsNullOrEmpty(nextOverride) ? nextOverride : data ? data.nextScene : GameFlow.MainMenuScene;
            nextOverride = null;
            if (string.IsNullOrEmpty(next)) next = GameFlow.MainMenuScene;
            Time.timeScale = 1f;
            SceneManager.LoadScene(next);
        }

        // ------------------------------------------------------------------ per frame

        void Update()
        {
            if (current < 0) return;
            float dt = Time.deltaTime;
            if (data.soundtrack && voice.isPlaying && !skipping)
                time = Mathf.Max(0f, voice.timeSamples / (float)data.soundtrack.frequency - soundtrackPanelStart);
            else
                time += dt;
            ReadInput(dt);

            // mouse parallax, smoothed
            Vector2 m = new Vector2(Input.mousePosition.x / Mathf.Max(1, Screen.width) - 0.5f, Input.mousePosition.y / Mathf.Max(1, Screen.height) - 0.5f);
            if (!Application.isFocused) m = Vector2.zero;
            mouse = Vector2.Lerp(mouse, m * 2f * data.mouseParallax, 1f - Mathf.Exp(-dt * 2f));
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.6f);
            flashLevel = Mathf.MoveTowards(flashLevel, 0f, dt * 1.8f);
            flash.color = new Color(1f, 0.97f, 0.9f, flashLevel * flashLevel);

            Pose(cam, panels[current], time, true);
            Animate(panels[current], time, true);

            if (previous >= 0)
            {
                prevTime += dt;
                dissolveLeft -= dt;
                var p = panels[previous];
                if (dissolveLeft <= 0f)
                {
                    p.root.gameObject.SetActive(false);
                    prevImage.enabled = false;
                    previous = -1;
                }
                else
                {
                    EnsurePrevRT();
                    Pose(prevCam, p, prevTime, false);
                    Animate(p, prevTime, false);
                    prevCam.backgroundColor = p.def.background;
                    prevCam.targetTexture = prevRT;
                    prevCam.Render();
                    prevImage.texture = prevRT;
                    prevImage.enabled = true;
                    float k = 1f - Mathf.Clamp01(dissolveLeft / Mathf.Max(0.01f, data.dissolve));
                    if (wipeMat)
                    {
                        // every page turn gets a different transition (burn, iris, doors, star, swirl, puff, diamonds)
                        int mode = panels[current].def.inkWipe ? TransitionOrder[(current + TransitionOrder.Length - 1) % TransitionOrder.Length] : 3;
                        wipeMat.SetFloat("_Mode", mode);
                        prevImage.material = wipeMat;
                        prevImage.color = Color.white;
                        wipeMat.SetFloat("_Progress", Mathf.SmoothStep(0f, 1f, k));
                        wipeMat.SetFloat("_Aspect", (float)Screen.width / Mathf.Max(1, Screen.height));
                    }
                    else
                    {
                        prevImage.material = null;
                        prevImage.color = new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, k));
                    }
                }
            }

            UpdateCard(panels[current]);
            UpdateSubtitle();
            UpdateAudio();

            UpdatePrompts();
        }

        void EnsurePrevRT()
        {
            if (prevRT && prevRT.width == Screen.width && prevRT.height == Screen.height) return;
            if (prevRT) { prevRT.Release(); Destroy(prevRT); }
            prevRT = new RenderTexture(Mathf.Max(8, Screen.width), Mathf.Max(8, Screen.height), 24, RenderTextureFormat.Default);
        }

        static float Ease(float t)
        {
            // gentle start and end but never fully stopped; continues straight past 1 during the dissolve
            if (t >= 1f) return 1f + (t - 1f) * 0.4f;
            t = Mathf.Max(0f, t);
            float s = t * t * (3f - 2f * t);
            return t + (s - t) * 0.6f;
        }

        static float EaseOutBack(float x, float c1 = 1.70158f)
        {
            x = Mathf.Clamp01(x);
            float c3 = c1 + 1f, u = x - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        void Pose(Camera c, Panel p, float t, bool live)
        {
            float k = Ease(t / p.length);
            var d = p.def;
            Vector3 pos = Vector3.LerpUnclamped(d.cameraFrom, d.cameraTo, k);
            // a breath of hand-held drift
            float scale = 0.02f + 0.004f * Mathf.Abs(d.cameraTo.z - d.cameraFrom.z);
            pos.x += (Mathf.PerlinNoise(t * 0.13f, 1.7f) - 0.5f) * scale * 2.5f;
            pos.y += (Mathf.PerlinNoise(3.1f, t * 0.11f) - 0.5f) * scale * 2f;
            pos.x += mouse.x;
            pos.y += mouse.y * 0.6f;
            float s = live ? shake : 0f;
            float shx = (Mathf.PerlinNoise(t * 23f, 0.3f) - 0.5f) * s * 3f;
            float shy = (Mathf.PerlinNoise(0.7f, t * 21f) - 0.5f) * s * 3f;
            float roll = Mathf.LerpUnclamped(d.rollFrom, d.rollTo, Mathf.Min(k, 1.2f)) + (Mathf.PerlinNoise(t * 0.09f, 5.3f) - 0.5f) * 0.6f;
            c.transform.SetPositionAndRotation(p.origin + pos,
                Quaternion.Euler(-mouse.y * 1.2f + shy, mouse.x * 1.5f + shx, roll));
            c.fieldOfView = Mathf.LerpUnclamped(d.fovFrom, d.fovTo, Mathf.Min(k, 1.1f));
        }

        void Animate(Panel p, float t, bool live)
        {
            foreach (var l in p.layers)
            {
                var d = l.def;
                Vector3 center = l.basePos;
                center.x += d.drift.x * t * l.frameW;
                center.y += d.drift.y * t * l.frameH + d.bob * l.frameH * Mathf.Sin(t * 0.7f + l.phase);
                Vector2 scale = Vector2.one;
                float angle = d.sway != 0f ? d.sway * Mathf.Sin(t * 0.8f + l.phase) : 0f;
                Vector3 move = Vector3.zero;
                float alpha = 1f, bright = 1f;
                if (d.appearAt > 0f) alpha = Mathf.SmoothStep(0f, 1f, (t - d.appearAt * p.length) / Mathf.Max(0.05f, d.fadeSeconds));

                for (int i = 0; i < d.actions.Count; i++)
                {
                    var a = d.actions[i];
                    float start = a.at * p.length;
                    float u = (t - start) / Mathf.Max(0.05f, a.seconds);
                    if (u >= 0f && !l.fired[i])
                    {
                        l.fired[i] = true;
                        if (live) Fire(p, l, a);
                    }
                    switch (a.type)
                    {
                        case StoryActionType.Grow:
                            if (u > 0f) scale *= Mathf.LerpUnclamped(1f, a.amount, EaseOutBack(u, 2.2f));
                            break;
                        case StoryActionType.Thump:
                            if (u > 0f && u < 1f)
                            {
                                float k = Mathf.Sin(Mathf.PI * u) * (1f - u);
                                scale.y *= 1f - 0.22f * a.amount * k;
                                scale.x *= 1f + 0.14f * a.amount * k;
                            }
                            break;
                        case StoryActionType.Launch:
                            if (u > 0f)
                            {
                                float q = Mathf.Clamp01(u);
                                Vector2 v = a.vector * l.frameH;
                                float arc = (0.25f + 0.35f * a.vector.magnitude) * l.frameH;
                                move += new Vector3(v.x * q, v.y * q + 4f * arc * q * (1f - q), 0f);
                                angle += -Mathf.Sign(a.vector.x == 0f ? 1f : a.vector.x) * 360f * a.amount * Mathf.SmoothStep(0f, 1f, q);
                                scale *= 1f + 0.12f * Mathf.Sin(Mathf.PI * q);
                            }
                            break;
                        case StoryActionType.Tilt:
                            if (u > 0f) angle += a.amount * (1f - Mathf.Exp(-4f * u) * Mathf.Cos(9f * u));
                            break;
                        case StoryActionType.Move:
                            if (u > 0f) move += (Vector3)(a.vector * l.frameH * Mathf.SmoothStep(0f, 1f, u));
                            break;
                        case StoryActionType.Pulse:
                            if (u > 0f)
                            {
                                float ramp = Mathf.Clamp01(u);
                                bright += a.amount * ramp * (0.35f + 0.25f * Mathf.Sin(t * 3.2f));
                                scale *= 1f + 0.015f * ramp * Mathf.Sin(t * 3.2f);
                            }
                            break;
                        case StoryActionType.Pop:
                            if (u <= 0f) alpha = 0f;
                            else
                            {
                                alpha *= Mathf.SmoothStep(0f, 1f, u * 2f);
                                scale *= Mathf.LerpUnclamped(0.6f, 1f, EaseOutBack(u, 2f));
                            }
                            break;
                        case StoryActionType.Flash:
                            if (u > 0f)
                            {
                                float env = u < 0.12f ? u / 0.12f : Mathf.Exp(-(u - 0.12f) * 2.5f);
                                bright += a.amount * env;
                            }
                            break;
                        case StoryActionType.Hide:
                            if (u > 0f) alpha *= 1f - Mathf.SmoothStep(0f, 1f, u);
                            break;
                    }
                }

                // scale and turn about the pivot, then move
                Vector3 pivot = l.def.hasPivot ? l.pivot + (center - l.basePos) : center;
                Vector3 rel = center - pivot;
                rel = new Vector3(rel.x * scale.x, rel.y * scale.y, 0f);
                rel = Quaternion.Euler(0f, 0f, angle) * rel;
                l.t.localPosition = pivot + rel + move;
                l.t.localRotation = Quaternion.Euler(0f, 0f, angle);
                l.t.localScale = new Vector3(l.baseScale.x * scale.x, l.baseScale.y * scale.y, 1f);
                var c = d.tint;
                c.r *= bright; c.g *= bright; c.b *= bright;
                c.a *= alpha;
                l.mat.color = c;
            }
        }

        void Fire(Panel p, Layer l, StoryAction a)
        {
            if (!data.soundtrack && !string.IsNullOrEmpty(a.sound)) GameAudio.Play(a.sound);
            if (a.shake > 0f) shake = Mathf.Max(shake, a.shake);
            if (a.screenFlash > 0f) flashLevel = Mathf.Max(flashLevel, a.screenFlash);
            if (a.burst == StoryBurst.None) return;
            foreach (var ps in new[] { p.sparkle, p.dust, p.light }) if (!ps.isPlaying) ps.Play();
            Vector3 at = (l.def.hasPivot ? l.pivot : l.basePos) + new Vector3(0f, 0f, -0.05f);
            float u = l.frameH;
            var e = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            switch (a.burst)
            {
                case StoryBurst.Sparkle:
                    for (int i = 0; i < 46; i++)
                    {
                        Vector2 dir = Random.insideUnitCircle.normalized;
                        e.position = at + (Vector3)(Random.insideUnitCircle * 0.05f * u);
                        e.velocity = new Vector3(dir.x, Mathf.Abs(dir.y) * 1.2f + 0.2f, 0f) * Random.Range(0.12f, 0.5f) * u;
                        e.startSize = Random.Range(0.006f, 0.02f) * u;
                        e.startLifetime = Random.Range(0.7f, 1.6f);
                        e.startColor = Color.Lerp(new Color(1f, 0.9f, 0.55f), Color.white, Random.value);
                        p.sparkle.Emit(e, 1);
                    }
                    break;
                case StoryBurst.Dust:
                    for (int i = 0; i < 34; i++)
                    {
                        float side = Random.value < 0.5f ? -1f : 1f;
                        e.position = at + new Vector3(Random.Range(-0.04f, 0.04f) * u, Random.Range(0f, 0.02f) * u, 0f);
                        e.velocity = new Vector3(side * Random.Range(0.1f, 0.45f), Random.Range(0.02f, 0.14f), 0f) * u;
                        e.startSize = Random.Range(0.03f, 0.07f) * u;
                        e.startLifetime = Random.Range(0.8f, 1.5f);
                        e.startColor = new Color(0.93f, 0.86f, 0.74f, Random.Range(0.5f, 0.85f));
                        p.dust.Emit(e, 1);
                    }
                    break;
                case StoryBurst.Light:
                    for (int i = 0; i < 6; i++)
                    {
                        e.position = at;
                        e.velocity = (Vector3)(Random.insideUnitCircle * 0.05f * u);
                        e.startSize = Random.Range(0.12f, 0.3f) * u;
                        e.startLifetime = Random.Range(0.8f, 1.6f);
                        e.startColor = new Color(1f, 0.85f, 0.55f, 0.25f);
                        p.light.Emit(e, 1);
                    }
                    goto case StoryBurst.Sparkle;
            }
        }

        void UpdateCard(Panel p)
        {
            var c = p.def.card;
            bool on = c != null && c.show && !skipping && time >= c.at * p.length && time < c.until * p.length;
            float since = c != null ? time - c.at * p.length : 0f;
            if (c != null && c.show && c.centred)
            {
                chapterGroup.alpha = Mathf.MoveTowards(chapterGroup.alpha, on ? 1f : 0f, Time.deltaTime * (on ? 1.2f : 2f));
                float s = on ? Mathf.Lerp(1.08f, 1f, EaseOutBack(since / 1.4f, 0.8f)) : 1f;
                chapterRoot.localScale = new Vector3(s, s, 1f);
                cardGroup.alpha = Mathf.MoveTowards(cardGroup.alpha, 0f, Time.deltaTime * 4f);
                return;
            }
            chapterGroup.alpha = Mathf.MoveTowards(chapterGroup.alpha, 0f, Time.deltaTime * 3f);
            cardGroup.alpha = Mathf.MoveTowards(cardGroup.alpha, on ? 1f : 0f, Time.deltaTime * (on ? 4f : 3f));
            if (c == null || !c.show) return;
            bool right = c.rightSide;
            float slide = on ? EaseOutBack(since / 0.55f, 1.4f) : Mathf.Clamp01(cardGroup.alpha);
            float x = Mathf.Lerp(-260f, 70f, slide) * (right ? -1f : 1f);
            cardRoot.anchoredPosition = new Vector2(x, barHeight + 64f + 4f * Mathf.Sin(Time.time * 1.6f) * cardGroup.alpha);
            // the portrait badge pops in a moment after the card, then breathes
            float pop = on ? EaseOutBack(Mathf.Clamp01((since - 0.12f) / 0.45f), 2.2f) : 1f;
            float s2 = pop * (1f + 0.02f * Mathf.Sin(Time.time * 2.2f));
            cardBadge.localScale = new Vector3(s2, s2, 1f);
        }

        void UpdateSubtitle()
        {
            int line = -1;
            for (int i = 0; i < lines.Length; i++)
                if (time >= lineStarts[i] && time < lineStarts[i + 1] && lines[i].Length > 0) line = i;
            if (skipping) line = -1;

            if (line != shownLine)
            {
                // fade the old line out before the new one comes in
                subtitleGroup.alpha = Mathf.MoveTowards(subtitleGroup.alpha, 0f, Time.unscaledDeltaTime * 5f);
                if (subtitleGroup.alpha <= 0f)
                {
                    shownLine = line;
                    subtitle.text = line >= 0 ? lines[line] : "";
                }
            }
            else if (shownLine >= 0)
            {
                subtitleGroup.alpha = Mathf.MoveTowards(subtitleGroup.alpha, 1f, Time.unscaledDeltaTime * 3f);
            }
        }

        void UpdatePrompts()
        {
            float dt = Time.unscaledDeltaTime;
            bool loud = Time.unscaledTime < hintUntil || hold > 0f;
            promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, skipping ? 0f : loud ? 1f : 0.5f, dt * 3f);
            float k = Mathf.Clamp01(hold / HoldToSkip);
            skipRing.fillAmount = skipping ? 1f : k;
            if (skipping) skipPop = Mathf.MoveTowards(skipPop, 1f, dt * 4f);
            float press = hold > 0f ? 0.9f : 1f;
            skipKey.rectTransform.localScale = Vector3.one * (press + 0.25f * Mathf.Sin(skipPop * Mathf.PI));
            skipKey.color = Color.Lerp(new Color(0.95f, 0.93f, 0.97f), new Color(0.98f, 0.85f, 0.5f), k);
            skipLabel.color = Color.Lerp(new Color(1f, 0.96f, 0.9f), new Color(0.98f, 0.85f, 0.5f), k);
        }

        void UpdateAudio()
        {
            if (!data.soundtrack && voice.isPlaying)
            {
                // narration first: music and ambience step back while someone speaks
                GameAudio.Duck(AudioBus.Music, 0.45f, 0.3f);
                GameAudio.Duck(AudioBus.Ambience, 0.6f, 0.3f);
            }
        }

        void ReadInput(float dt)
        {
            if (skipping) return;
            bool down = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter) ||
                        Input.GetKey(KeyCode.Escape) || Input.GetMouseButton(0);
            bool any = Input.anyKeyDown;
            if (any) hintUntil = Time.unscaledTime + 2.5f;
            if (current == 0 && time < 0.1f) hintUntil = Time.unscaledTime + 4f;

            if (down)
            {
                hold += dt;
                if (hold >= HoldToSkip) { skipping = true; hold = 0f; }
                return;
            }
            if (hold > 0f && hold < TapMax && time > 0.8f && previous < 0) advance = true;
            if (Input.GetKeyDown(KeyCode.RightArrow) && time > 0.8f && previous < 0) advance = true;
            hold = 0f;
        }
    }
}
