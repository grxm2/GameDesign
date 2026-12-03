using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>
    /// "Choose your view" screen between Start Game and Stage 1. Each card shows a live preview
    /// of its camera following Ember and Tide on the menu diorama: the shared isometric view, or
    /// two third-person halves. Picking a card starts the one-take transition: the preview grows
    /// to fill the screen and becomes the real camera, which lifts off and flies up into the
    /// clouds; the stage loads behind them and its opening shot flies back out
    /// (<see cref="SkyDiveTransition"/>, <see cref="StageIntroShot"/>).
    /// Keyboard: ← / → (or A / D) choose, Enter / Space start, Esc back.
    /// </summary>
    public sealed class ModeSelectScreen : MonoBehaviour
    {
        public MainMenuController menu;
        [Tooltip("Card roots, index 0 = isometric, 1 = split screen.")]
        public RectTransform[] cards = new RectTransform[2];
        [Tooltip("The part of each card that grows when selected (not the root: UIIntro owns that).")]
        public RectTransform[] cardBodies = new RectTransform[2];
        public CanvasGroup[] glows = new CanvasGroup[2];
        public RawImage[] previews = new RawImage[2];
        public RectTransform header;
        public CanvasGroup footer;
        public GameObject[] hideWhileOpen;
        public PreviewWalker ember, tide;

        int selected, openedFrame;
        bool choosing;
        RectTransform seam;
        CanvasGroup group;
        Camera isoCam, splitA, splitB;
        ThirdPersonCamera followA, followB;
        RenderTexture isoTexture, splitTexture, splitTextureB;
        RawImage halfA, halfB;
        Vector3 isoFocus;
        float isoSize = 3.4f, isoSizeVelocity;
        Vector3 isoFocusVelocity;

        const float IsoDistance = 30f;

        public bool IsOpen => gameObject.activeSelf;

        public void Open()
        {
            if (IsOpen || choosing) return;
            // Start Game first tells the story (once per launch); it comes back here when it's over.
            if (StoryIntroPlayer.PlayBeforeModeSelect()) return;
            selected = (int)GameFlow.Mode;
            openedFrame = Time.frameCount; // the key that opened the screen must not also pick a card
            gameObject.SetActive(true);
            group = GetComponent<CanvasGroup>();
            if (!group) group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.interactable = group.blocksRaycasts = true;
            if (hideWhileOpen != null) foreach (var g in hideWhileOpen) if (g) g.SetActive(false);
            BuildPreviews();
            for (int i = 0; i < cardBodies.Length; i++) if (cardBodies[i]) cardBodies[i].localScale = Vector3.one;
        }

        public void Close()
        {
            if (choosing) return;
            Click();
            DestroyPreviews();
            if (hideWhileOpen != null) foreach (var g in hideWhileOpen) if (g) g.SetActive(true);
            gameObject.SetActive(false);
        }

        public void Hover(int index)
        {
            if (choosing || index == selected) return;
            selected = index;
        }

        public void Choose(int index)
        {
            if (choosing || SkyDiveTransition.Busy || LoadingScreen.Busy) return;
            selected = index;
            Click();
            StartCoroutine(Transition(index));
        }

        void Click()
        {
            if (menu) menu.Click();
        }

        void Update()
        {
            if (!choosing && Time.frameCount > openedFrame)
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) { selected = 0; Click(); }
                if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) { selected = 1; Click(); }
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)) Choose(selected);
                else if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }

                float dt = Time.unscaledDeltaTime;
                for (int i = 0; i < cardBodies.Length; i++)
                {
                    bool on = i == selected;
                    if (cardBodies[i])
                    {
                        float s = Mathf.Lerp(cardBodies[i].localScale.x, on ? 1.045f : 0.965f, 1f - Mathf.Exp(-12f * dt));
                        float bob = on ? Mathf.Sin(Time.unscaledTime * 2.2f) * 3f : 0f;
                        cardBodies[i].localScale = new Vector3(s, s, 1f);
                        cardBodies[i].anchoredPosition = new Vector2(0f, bob);
                    }
                    if (glows[i]) glows[i].alpha = Mathf.MoveTowards(glows[i].alpha, on ? 1f : 0f, dt * 5f);
                }
            }
        }

        void LateUpdate()
        {
            if (isoCam && !choosing) FrameIso(false);
        }

        // ------------------------------------------------------------------ previews
        void BuildPreviews()
        {
            var main = Camera.main;
            if (!main) return;
            isoTexture = NewTexture(768, 432);
            splitTexture = NewTexture(384, 432);

            isoCam = NewCamera(main, "Preview_Isometric", isoTexture);
            isoCam.orthographic = true;
            isoCam.transform.rotation = main.transform.rotation;
            FrameIso(true);

            // Each half gets its own texture: the post effect blits over the whole target, so two
            // cameras sharing one texture would overwrite each other.
            splitTextureB = NewTexture(384, 432);
            splitA = NewCamera(main, "Preview_Ember", splitTexture);
            splitB = NewCamera(main, "Preview_Tide", splitTextureB);
            followA = Follow(splitA, ember ? ember.transform : null);
            followB = Follow(splitB, tide ? tide.transform : null);

            if (previews[0]) previews[0].texture = isoTexture;
            if (previews[1])
            {
                previews[1].color = Color.clear; // holder only: the halves sit inside it
                halfA = Half(previews[1].rectTransform, "Ember", 0f, splitTexture);
                halfB = Half(previews[1].rectTransform, "Tide", 0.5f, splitTextureB);
            }
        }

        static RawImage Half(RectTransform holder, string name, float x, Texture texture)
        {
            var old = holder.Find("Half_" + name);
            var img = old ? old.GetComponent<RawImage>() : new GameObject("Half_" + name, typeof(RectTransform)).AddComponent<RawImage>();
            var rt = img.rectTransform;
            rt.SetParent(holder, false);
            rt.SetSiblingIndex(x > 0f ? 1 : 0);
            rt.anchorMin = new Vector2(x, 0f);
            rt.anchorMax = new Vector2(x + 0.5f, 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            img.raycastTarget = false;
            img.texture = texture;
            return img;
        }

        static RenderTexture NewTexture(int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "ModePreview", antiAliasing = 2 };
            rt.Create();
            return rt;
        }

        static Camera NewCamera(Camera main, string name, RenderTexture target)
        {
            var go = Instantiate(main.gameObject);
            go.name = name;
            go.tag = "Untagged";
            foreach (var l in go.GetComponentsInChildren<AudioListener>(true)) Destroy(l);
            var c = go.GetComponent<Camera>();
            c.targetTexture = target;
            c.depth = main.depth + 1f;
            return c;
        }

        static ThirdPersonCamera Follow(Camera c, Transform puppet)
        {
            c.orthographic = false;
            c.nearClipPlane = 0.1f;
            c.farClipPlane = 200f;
            var f = c.gameObject.AddComponent<ThirdPersonCamera>();
            f.distance = 4.4f;
            f.pitch = 14f;
            f.pivotHeight = 1.45f;
            f.fieldOfView = 56f;
            f.followRate = 2.2f;
            f.followAnyDirection = true;
            if (puppet) f.Init(puppet, puppet.eulerAngles.y, KeyCode.None, KeyCode.None);
            c.fieldOfView = f.fieldOfView;
            return f;
        }

        void FrameIso(bool snap)
        {
            if (!ember || !tide) return;
            Vector3 a = ember.transform.position, b = tide.transform.position;
            Vector3 wanted = (a + b) * 0.5f + Vector3.up * 0.7f;
            Quaternion rot = isoCam.transform.rotation;
            Vector3 projected = Quaternion.Inverse(rot) * (a - b) * 0.5f;
            float aspect = isoCam.aspect;
            float size = Mathf.Max(3.2f, Mathf.Max(Mathf.Abs(projected.y) + 1.9f, (Mathf.Abs(projected.x) + 1.9f) / aspect));
            if (snap)
            {
                isoFocus = wanted;
                isoSize = size;
            }
            else
            {
                isoFocus = Vector3.SmoothDamp(isoFocus, wanted, ref isoFocusVelocity, 0.2f);
                isoSize = Mathf.SmoothDamp(isoSize, size, ref isoSizeVelocity, 0.3f);
            }
            isoCam.orthographicSize = isoSize;
            isoCam.transform.position = isoFocus - rot * Vector3.forward * IsoDistance;
        }

        void DestroyPreviews()
        {
            foreach (var c in new[] { isoCam, splitA, splitB }) if (c) Destroy(c.gameObject);
            isoCam = splitA = splitB = null;
            foreach (var p in previews) if (p) p.texture = null;
            if (halfA) halfA.texture = null;
            if (halfB) halfB.texture = null;
            foreach (var t in new[] { isoTexture, splitTexture, splitTextureB })
                if (t) { t.Release(); Destroy(t); }
            isoTexture = splitTexture = splitTextureB = null;
        }

        void OnDestroy() => DestroyPreviews();

        // ------------------------------------------------------------------ the one-take transition
        IEnumerator Transition(int index)
        {
            choosing = true;
            var mode = index == 1 ? ViewMode.SplitThirdPerson : ViewMode.Isometric;
            GameFlow.Mode = mode;
            group.interactable = false;

            var dive = SkyDiveTransition.Create();
            dive.Cover = 0f;
            dive.Density = 0f;
            dive.Preload(GameFlow.StageScenes[0]);

            // The preview cameras leave their textures and draw straight to the screen, inside the
            // preview's own rectangle, which then grows to fill the screen (always sharp, no pop).
            bool split = mode == ViewMode.SplitThirdPerson;
            Camera[] shot = split ? new[] { splitA, splitB } : new[] { isoCam };
            var preview = previews[index];
            var canvas = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
            Rect area = canvas.rect;
            Rect from = CanvasRect(preview.rectTransform, canvas);
            from = Rect.MinMaxRect((from.xMin - area.xMin) / area.width, (from.yMin - area.yMin) / area.height,
                                   (from.xMax - area.xMin) / area.width, (from.yMax - area.yMin) / area.height);
            Rect to = new Rect(0f, 0f, 1f, 1f);
            foreach (var c in shot)
            {
                c.targetTexture = null;
                c.depth = 50f;
            }
            System.Action<Rect> place = r =>
            {
                if (split)
                {
                    splitA.rect = new Rect(r.x, r.y, r.width * 0.5f, r.height);
                    splitB.rect = new Rect(r.x + r.width * 0.5f, r.y, r.width * 0.5f, r.height);
                    if (seam)
                    {
                        seam.anchorMin = new Vector2(r.center.x, r.yMin);
                        seam.anchorMax = new Vector2(r.center.x, r.yMax);
                    }
                }
                else isoCam.rect = r;
            };
            if (split)
            {
                seam = Seam(canvas);
                seam.sizeDelta = new Vector2(8f, 0f);
            }
            place(from); // the card (with its last preview frame) fades off to reveal this live view

            // 1. The other card, the title and the footer step aside while the chosen preview grows.
            var other = cards[1 - index];
            var otherGroup = Group(other);
            var headerGroup = header ? Group(header) : null;
            var chosenGroup = Group(cards[index]);
            Vector2 otherStart = other.anchoredPosition;
            Vector2 headerStart = header ? header.anchoredPosition : Vector2.zero;
            var dim = GetComponent<Image>();
            Color dimStart = dim ? dim.color : Color.clear;
            yield return Animate(0.8f, t =>
            {
                float e = EaseInOut(t);
                float away = EaseIn(Mathf.Clamp01(t * 1.6f));
                other.anchoredPosition = otherStart + new Vector2((index == 0 ? 1 : -1) * 260f, -120f) * away;
                otherGroup.alpha = 1f - away;
                if (header) { header.anchoredPosition = headerStart + new Vector2(0f, 160f) * away; headerGroup.alpha = 1f - away; }
                if (footer) footer.alpha = 1f - away;
                // UI draws over cameras: the chosen card dissolves at once, leaving its live view.
                chosenGroup.alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.14f, t));
                if (dim) dim.color = new Color(dimStart.r, dimStart.g, dimStart.b, dimStart.a * (1f - e));
                place(Lerp(from, to, e));
                if (seam) seam.sizeDelta = new Vector2(Mathf.Lerp(8f, 12f, e), 0f);
            });
            place(to);

            // 2. The menu camera behind is no longer seen.
            if (Camera.main) Camera.main.enabled = false;
            group.alpha = 0f;
            if (menu) menu.enabled = false; // stops the menu's own keys

            // 3. Lift off into the clouds.
            yield return mode == ViewMode.SplitThirdPerson ? LiftSplit() : LiftIso();

            // 4. Behind the solid veil: swap scenes; the stage's opening shot flies back out.
            while (!dive.ReadyToActivate) yield return null;
            GameFlow.IntroPending = true;
            dive.BeginActivate();
        }

        IEnumerator LiftIso()
        {
            // Melt the orthographic lens into a perspective one with the same framing, then
            // widen it while the camera rises past the island (a vertigo swoop into the sky).
            var cam = isoCam;
            float size = cam.orthographicSize;
            float narrow = 2f * Mathf.Atan(size / IsoDistance) * Mathf.Rad2Deg;
            float aspect = cam.aspect, near = cam.nearClipPlane, far = Mathf.Max(cam.farClipPlane, 300f);
            cam.farClipPlane = far;
            var ortho = Matrix4x4.Ortho(-size * aspect, size * aspect, -size, size, near, far);
            var persp = Matrix4x4.Perspective(narrow, aspect, near, far);
            yield return Animate(0.45f, t =>
            {
                float k = 1f - Mathf.Pow(1f - t, 3f);
                var m = new Matrix4x4();
                for (int i = 0; i < 16; i++) m[i] = Mathf.Lerp(ortho[i], persp[i], k);
                cam.projectionMatrix = m;
            });
            cam.ResetProjectionMatrix();
            cam.orthographic = false;
            cam.fieldOfView = narrow;
            yield return Rise(cam, narrow, 22f, 7f);
        }

        IEnumerator LiftSplit()
        {
            // The two halves merge into Ember's view, which then climbs into the sky.
            followA.Driving = false;
            followB.Driving = false;
            Vector3 aPos = splitA.transform.position, bPos = splitB.transform.position;
            Quaternion aRot = splitA.transform.rotation, bRot = splitB.transform.rotation;
            yield return Animate(0.6f, t =>
            {
                float e = EaseInOut(t);
                splitA.rect = new Rect(0f, 0f, 0.5f + 0.5f * e, 1f);
                splitB.rect = new Rect(0.5f + 0.5f * e, 0f, Mathf.Max(0.01f, 0.5f * (1f - e)), 1f);
                splitB.enabled = e < 0.98f;
                // Ember's camera drifts up between the two puppets.
                splitA.transform.SetPositionAndRotation(Vector3.Lerp(aPos, (aPos + bPos) * 0.5f + Vector3.up * 1.2f, e),
                    Quaternion.Slerp(aRot, Quaternion.Slerp(aRot, bRot, 0.5f), e));
                if (seam)
                {
                    float x = 0.5f + 0.5f * e;
                    seam.anchorMin = new Vector2(x, 0f);
                    seam.anchorMax = new Vector2(x, 1f);
                }
            });
            splitB.enabled = false;
            if (seam) Destroy(seam.gameObject);
            splitA.rect = new Rect(0f, 0f, 1f, 1f);
            yield return Rise(splitA, splitA.fieldOfView, 74f, 2.2f);
        }

        /// <summary>Climb forward and up while tilting to the sky; clouds thicken into the veil.</summary>
        IEnumerator Rise(Camera cam, float fovFrom, float fovTo, float fovEase)
        {
            var dive = SkyDiveTransition.Active;
            Vector3 p0 = cam.transform.position;
            Vector3 fwd = cam.transform.forward;
            fwd.y = 0f;
            fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
            Quaternion r0 = cam.transform.rotation;
            Quaternion r1 = Quaternion.LookRotation(fwd) * Quaternion.Euler(-14f, 0f, 0f);
            yield return Animate(2.1f, t =>
            {
                float e = EaseIn2(t);
                cam.transform.position = p0 + fwd * (26f * e) + Vector3.up * (16f * Mathf.SmoothStep(0f, 1f, t));
                cam.transform.rotation = Quaternion.Slerp(r0, r1, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.25f)));
                cam.fieldOfView = Mathf.Lerp(fovFrom, fovTo, 1f - Mathf.Pow(1f - Mathf.Clamp01(t * 1.4f), fovEase));
                if (dive)
                {
                    dive.Density = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.75f, t));
                    dive.Cover = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, t));
                    dive.Rush = 0.6f + 1.2f * t;
                }
            });
            if (dive) { dive.Cover = 1f; dive.Density = 1f; }
        }

        // ------------------------------------------------------------------ helpers
        /// <summary>Ink-and-cream divider down the middle of the growing split preview.</summary>
        static RectTransform Seam(RectTransform parent)
        {
            var ink = new GameObject("SplitSeam", typeof(RectTransform)).AddComponent<Image>();
            ink.color = new Color(0.294f, 0.2f, 0.157f);
            ink.raycastTarget = false;
            var rt = ink.rectTransform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(8f, 0f);
            var cream = new GameObject("Cream", typeof(RectTransform)).AddComponent<Image>();
            cream.color = new Color(1f, 0.957f, 0.875f);
            cream.raycastTarget = false;
            var cr = cream.rectTransform;
            cr.SetParent(rt, false);
            cr.anchorMin = new Vector2(0.5f, 0f);
            cr.anchorMax = new Vector2(0.5f, 1f);
            cr.sizeDelta = new Vector2(3f, 0f);
            return rt;
        }

        static CanvasGroup Group(Component c)
        {
            var g = c.GetComponent<CanvasGroup>();
            return g ? g : c.gameObject.AddComponent<CanvasGroup>();
        }

        static Rect CanvasRect(RectTransform rt, RectTransform canvas)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector2 min = canvas.InverseTransformPoint(corners[0]);
            Vector2 max = canvas.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        static Rect Lerp(Rect a, Rect b, float t) => Rect.MinMaxRect(
            Mathf.Lerp(a.xMin, b.xMin, t), Mathf.Lerp(a.yMin, b.yMin, t),
            Mathf.Lerp(a.xMax, b.xMax, t), Mathf.Lerp(a.yMax, b.yMax, t));

        static IEnumerator Animate(float seconds, System.Action<float> step)
        {
            float t = 0f;
            step(0f);
            while (t < seconds)
            {
                yield return null;
                t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                step(Mathf.Clamp01(t / seconds));
            }
        }

        static float EaseInOut(float x) => x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) / 2f;
        static float EaseIn(float x) => x * x * x;
        static float EaseIn2(float x) => x * x;
    }
}
