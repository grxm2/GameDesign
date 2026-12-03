using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>
    /// Cozy, squishy button feel: a bouncy grow + little wobble on hover, the face sinks onto
    /// its lip when pressed and springs back with a pop on release. Unscaled time, so it also
    /// works on the pause and stage-clear screens.
    /// </summary>
    [DisallowMultipleComponent]
    public class UIButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler, ISubmitHandler
    {
        [Tooltip("Container that is scaled and wobbled (all the button's art).")]
        public RectTransform visual;
        [Tooltip("Top face that sinks onto the lip when pressed.")]
        public RectTransform face;
        public Image faceImage;
        public Color faceColor = Color.white;
        public Color faceHoverColor = Color.white;

        [Header("Feel")]
        public float pressDepth = 7f;
        public float hoverScale = 1.05f;
        public float wobbleDegrees = 2.5f;
        [Tooltip("Slow breathing scale while idle; use on the main call to action.")]
        public bool idlePulse;

        Button button;
        bool hovered, pressed, selected;
        float scale = 1f, scaleVel, press, hoverBlend, wobbleT = 10f;
        Vector2 faceBase;
        bool captured;

        void Capture()
        {
            if (captured) return;
            button = GetComponent<Button>();
            if (face) faceBase = face.anchoredPosition;
            captured = true;
        }

        void Awake() => Capture();

        void OnDisable()
        {
            hovered = pressed = selected = false;
            scale = 1f; scaleVel = 0f; press = 0f; hoverBlend = 0f; wobbleT = 10f;
            if (captured) Apply();
        }

        bool Interactable => button == null || button.IsInteractable();

        public void OnPointerEnter(PointerEventData e)
        {
            hovered = true;
            Wobble();
            if (Interactable) GameAudio.Play("ui.hover");
        }
        public void OnPointerExit(PointerEventData e) { hovered = false; pressed = false; }
        public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left && Interactable) pressed = true; }
        public void OnPointerUp(PointerEventData e)
        {
            if (pressed) scaleVel += 2.2f; // pop on release
            pressed = false;
        }
        public void OnSelect(BaseEventData e) { selected = true; if (!(e is PointerEventData)) Wobble(); }
        public void OnDeselect(BaseEventData e) { selected = false; }
        public void OnSubmit(BaseEventData e) { scaleVel -= 2.5f; press = 1f; }

        void Wobble()
        {
            if (Interactable) wobbleT = 0f;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            bool hot = (hovered || selected) && Interactable;

            float target = pressed ? 0.96f : hot ? hoverScale : 1f;
            if (idlePulse && !hot && !pressed && Interactable) target += 0.018f * Mathf.Sin(Time.unscaledTime * 3f);
            // under-damped spring = bouncy
            scaleVel += (target - scale) * 520f * dt;
            scaleVel *= Mathf.Exp(-20f * dt);
            scale += scaleVel * dt;

            press = Mathf.MoveTowards(press, pressed ? 1f : 0f, dt * (pressed ? 30f : 12f));
            hoverBlend = Mathf.MoveTowards(hoverBlend, hot ? 1f : 0f, dt * 8f);
            wobbleT += dt;
            Apply();
        }

        void Apply()
        {
            if (visual)
            {
                visual.localScale = new Vector3(scale, scale, 1f);
                float w = wobbleT < 1f ? wobbleDegrees * Mathf.Sin(wobbleT * 30f) * Mathf.Exp(-wobbleT * 7f) : 0f;
                visual.localEulerAngles = new Vector3(0f, 0f, w);
            }
            if (face) face.anchoredPosition = faceBase + new Vector2(0f, -pressDepth * press);
            if (faceImage) faceImage.color = Color.Lerp(faceColor, faceHoverColor, hoverBlend);
        }
    }
}
