using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>
    /// Cozy loading screen: two banks of cloud roll in from the sides, a parchment card shows the
    /// stage name, a progress bar with Ember and Tide hopping along it, bouncing dots and a tip, then the clouds part
    /// to reveal the new scene (and the HUD slides in as they open). Lives in Resources so every
    /// scene can use it; survives scene loads.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        public RectTransform root;
        public RectTransform cloudLeft, cloudRight, cloudBackLeft, cloudBackRight;
        public RectTransform card;
        public CanvasGroup cardGroup;
        public Text tagLabel, titleLabel, tipLabel;
        public RectTransform barFill, barRunner, runnerArt, runnerArt2;
        public RectTransform[] dots;
        public RectTransform[] sparkles;
        public Image blocker;
        public Image sky;
        public RectTransform[] banks;
        public float[] bankSide, bankLead, bankReach;
        Vector2[] bankBase;

        void Awake()
        {
            if (banks == null) return;
            bankBase = new Vector2[banks.Length];
            for (int i = 0; i < banks.Length; i++) if (banks[i]) bankBase[i] = banks[i].anchoredPosition;
        }
        [TextArea] public string[] tips;

        static LoadingScreen instance;
        public static bool Busy { get; private set; }
        /// <summary>True while the clouds cover the screen; UI intros wait for this.</summary>
        public static bool HoldIntros { get; private set; }

        float shown;      // drives idle animations
        float progress;   // 0..1 displayed
        float cloudCover; // 0 open .. 1 closed

        const string VolumeKey = "SkyIsle.Volume";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ApplySavedVolume()
        {
            AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
            Busy = false;
            HoldIntros = false;
        }

        static LoadingScreen Instance
        {
            get
            {
                if (instance) return instance;
                var prefab = Resources.Load<LoadingScreen>("LoadingScreen");
                if (!prefab) return null;
                instance = Instantiate(prefab);
                instance.name = "LoadingScreen";
                DontDestroyOnLoad(instance.gameObject);
                instance.SetCover(0f);
                instance.gameObject.SetActive(false);
                return instance;
            }
        }

        /// <summary>Loads a scene behind the cloud transition. Returns false if the screen is unavailable.</summary>
        public static bool Load(string scene, string tag, string title, float minSeconds = 1.7f)
        {
            if (Busy) return true;
            var screen = Instance;
            if (!screen) return false;
            screen.gameObject.SetActive(true);
            screen.SetCover(0f);
            Canvas.ForceUpdateCanvases();
            screen.StartCoroutine(screen.Run(scene, tag, title, minSeconds));
            return true;
        }

        IEnumerator Run(string scene, string tag, string title, float minSeconds)
        {
            Busy = true;
            blocker.raycastTarget = true;
            tagLabel.text = CastNames.Apply(tag);
            titleLabel.text = CastNames.Apply(title);
            if (tips != null && tips.Length > 0) tipLabel.text = CastNames.Apply(tips[Random.Range(0, tips.Length)]);
            progress = 0f;
            SetCard(0f);

            // 1. Clouds roll in.
            yield return Animate(0.85f, t => SetCover(t));
            HoldIntros = true;

            // 2. Card pops up.
            yield return Animate(0.35f, t => SetCard(EaseOutBack(t, 1.7f)));

            // 3. Load in the background, never faster than minSeconds so the screen can be read.
            float start = Time.unscaledTime;
            var op = SceneManager.LoadSceneAsync(scene);
            if (op == null)
            {
                // Scene not in the build list: fall back to a plain load.
                SceneManager.LoadScene(scene);
            }
            else
            {
                op.allowSceneActivation = false;
                while (op.progress < 0.9f || Time.unscaledTime - start < minSeconds)
                {
                    float real = Mathf.Clamp01(op.progress / 0.9f);
                    float timed = Mathf.Clamp01((Time.unscaledTime - start) / minSeconds);
                    float target = Mathf.Min(real, timed) * 0.96f;
                    progress = Mathf.MoveTowards(progress, target, Time.unscaledDeltaTime * 1.4f);
                    yield return null;
                }
                while (progress < 0.999f)
                {
                    progress = Mathf.MoveTowards(progress, 1f, Time.unscaledDeltaTime * 2.5f);
                    yield return null;
                }
                yield return Wait(0.2f);
            }

            // 4. Card tucks away, activate the scene under the clouds.
            yield return Animate(0.25f, t => SetCard(1f - EaseIn(t)));
            if (op != null)
            {
                op.allowSceneActivation = true;
                while (!op.isDone) yield return null;
            }
            yield return null;
            yield return Wait(0.15f);

            // 5. Clouds part to reveal the game; UI intros start as they open.
            bool released = false;
            yield return Animate(1f, t =>
            {
                SetCover(1f - t);
                if (!released && t > 0.25f) { released = true; HoldIntros = false; }
            });
            HoldIntros = false;
            blocker.raycastTarget = false;
            Busy = false;
            gameObject.SetActive(false);
        }

        void Update()
        {
            shown += Time.unscaledDeltaTime;
            float time = shown;
            if (cloudCover > 0.999f) SetCover(cloudCover);

            // Progress bar + the gem hopping along its tip.
            if (barFill)
            {
                barFill.anchorMax = new Vector2(Mathf.Max(0.001f, progress), 1f);
                if (barRunner) barRunner.anchorMin = barRunner.anchorMax = new Vector2(Mathf.Max(0.001f, progress), 0.5f);
            }
            Hop(runnerArt, time * 7f);
            Hop(runnerArt2, time * 7f - 1.1f);

            // Three dots bounce one after another.
            if (dots != null)
                for (int i = 0; i < dots.Length; i++)
                {
                    float k = Mathf.Repeat(time * 1.6f - i * 0.18f, 1f);
                    float up = k < 0.35f ? Mathf.Sin(k / 0.35f * Mathf.PI) : 0f;
                    dots[i].anchoredPosition = new Vector2(dots[i].anchoredPosition.x, 12f * up);
                }

            // Twinkling sparkles around the card.
            if (sparkles != null)
                for (int i = 0; i < sparkles.Length; i++)
                {
                    float s = 0.55f + 0.45f * Mathf.Sin(time * 2.6f + i * 1.7f);
                    sparkles[i].localScale = new Vector3(s, s, 1f);
                    sparkles[i].localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(time * 1.3f + i) * 12f);
                }
        }

        static void Hop(RectTransform art, float phase)
        {
            if (!art) return;
            float hop = Mathf.Abs(Mathf.Sin(phase));
            art.anchoredPosition = new Vector2(art.anchoredPosition.x, 16f * hop);
            float squish = hop < 0.15f ? 1f - (0.15f - hop) * 1.6f : 1f;
            art.localScale = new Vector3(2f - squish, squish, 1f);
            art.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(phase * 0.5f) * 7f);
        }

        void SetCover(float c)
        {
            cloudCover = c;
            float half = HalfWidth();
            if (sky) sky.color = new Color(1f, 1f, 1f, Mathf.Clamp01(c * 1.4f - 0.2f));
            if (banks != null && banks.Length > 0)
            {
                // Back layers lead on the way in and leave last on the way out; once closed the
                // banks breathe a little so the clouds feel alive while the stage loads.
                for (int i = 0; i < banks.Length; i++)
                {
                    if (!banks[i]) continue;
                    float k = EaseInOut(Mathf.Clamp01(c * bankLead[i]));
                    float off = half + bankReach[i] + 320f;
                    float sway = Mathf.Sin(shown * 0.9f + i * 1.3f) * 14f * c;
                    float bob = Mathf.Sin(shown * 0.7f + i * 0.8f) * 8f * c;
                    Vector2 home = bankBase != null && i < bankBase.Length ? bankBase[i] : Vector2.zero;
                    banks[i].anchoredPosition = home + new Vector2(bankSide[i] * (off * (1f - k) + sway), bob);
                }
                return;
            }
            float off0 = half + 420f;
            float back = Mathf.Clamp01(c * 1.15f);
            if (cloudBackLeft) cloudBackLeft.anchoredPosition = new Vector2(-off0 * (1f - back), 0f);
            if (cloudBackRight) cloudBackRight.anchoredPosition = new Vector2(off0 * (1f - back), 0f);
            if (cloudLeft) cloudLeft.anchoredPosition = new Vector2(-off0 * (1f - c), 0f);
            if (cloudRight) cloudRight.anchoredPosition = new Vector2(off0 * (1f - c), 0f);
        }

        float HalfWidth()
        {
            float w = root ? root.rect.width : 0f;
            if (w < 10f)
            {
                // Canvas not laid out yet: same maths as the CanvasScaler (1920x1080, match 0.5).
                float sw = Mathf.Max(1, Screen.width), sh = Mathf.Max(1, Screen.height);
                float scale = Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(sw / 1920f, 2f), Mathf.Log(sh / 1080f, 2f), 0.5f));
                w = sw / scale;
            }
            return w * 0.5f;
        }

        void SetCard(float k)
        {
            if (!card) return;
            float s = Mathf.LerpUnclamped(0.6f, 1f, k);
            card.localScale = new Vector3(s, s, 1f);
            card.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(-60f, 0f, k));
            if (cardGroup) cardGroup.alpha = Mathf.Clamp01(k * 1.5f);
        }

        static IEnumerator Animate(float duration, System.Action<float> step)
        {
            float t = 0f;
            step(0f);
            while (t < duration)
            {
                yield return null;
                t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                step(Mathf.Clamp01(t / duration));
            }
        }

        static IEnumerator Wait(float seconds)
        {
            float end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end) yield return null;
        }

        static float EaseInOut(float x) => x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) / 2f;
        static float EaseIn(float x) => x * x * x;
        static float EaseOutBack(float x, float c1)
        {
            float c3 = c1 + 1f, u = x - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        void OnDestroy()
        {
            if (instance == this) { instance = null; Busy = false; HoldIntros = false; }
        }
    }
}
