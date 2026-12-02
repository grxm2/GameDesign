using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Plays a short entrance whenever the object is enabled: fades in, slides from an offset
    /// and optionally pops in scale. Uses unscaled time (works while the game is paused).
    /// </summary>
    [DisallowMultipleComponent]
    public class UIIntro : MonoBehaviour
    {
        public float delay;
        public float duration = 0.45f;
        public Vector2 fromOffset = new Vector2(-40f, 0f);
        public float fromScale = 1f;
        [Tooltip("Overshoot for the scale/slide (0 = plain ease-out).")]
        public float overshoot = 1.2f;
        public bool fade = true;

        RectTransform rt;
        CanvasGroup group;
        Vector2 basePos;
        Vector3 baseScale;
        float t = -1f;
        bool captured;

        void Capture()
        {
            if (captured) return;
            rt = (RectTransform)transform;
            basePos = rt.anchoredPosition;
            baseScale = rt.localScale;
            if (fade)
            {
                group = GetComponent<CanvasGroup>();
                if (!group) group = gameObject.AddComponent<CanvasGroup>();
            }
            captured = true;
        }

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            Capture();
            t = -delay;
            Apply(0f);
        }

        void OnDisable()
        {
            if (!captured) return;
            rt.anchoredPosition = basePos;
            rt.localScale = baseScale;
            if (group) group.alpha = 1f;
        }

        void Update()
        {
            if (t >= duration) return;
            if (LoadingScreen.HoldIntros || GameFlow.CinematicPlaying)
            {
                // Wait under the loading clouds so the entrance plays as they part.
                t = -delay;
                Apply(0f);
                return;
            }
            t += Time.unscaledDeltaTime;
            Apply(Mathf.Clamp01(t / duration));
        }

        void Apply(float p)
        {
            float e = EaseOutBack(p, overshoot);
            rt.anchoredPosition = basePos + fromOffset * (1f - e);
            float s = Mathf.LerpUnclamped(fromScale, 1f, e);
            rt.localScale = new Vector3(baseScale.x * s, baseScale.y * s, baseScale.z);
            if (group) group.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p * 1.6f));
        }

        static float EaseOutBack(float x, float c1)
        {
            float c3 = c1 + 1f;
            float u = x - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
