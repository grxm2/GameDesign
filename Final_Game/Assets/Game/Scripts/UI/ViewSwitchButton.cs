using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>Round gameplay view control, placed against the stage's existing Pause button.</summary>
    [DefaultExecutionOrder(320)] // reflect the state after the camera and cinematic updates
    public sealed class ViewSwitchButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ICanvasRaycastFilter
    {
        const float Gap = 14f;
        static readonly Color Ink = new Color32(59, 42, 74, 255);
        static readonly Color Gold = new Color32(248, 208, 104, 255);
        static readonly Color Cream = new Color32(255, 244, 213, 255);
        static readonly Color Lavender = new Color32(223, 209, 231, 255);

        GameHUD hud;
        Button button;
        CanvasGroup group, pauseGroup;
        RectTransform buttonRect, pauseRect;
        GameObject isoIcon, splitIcon, lockIcon;
        Text tooltip;
        bool hovered;

        internal static void Attach(GameHUD hud, RectTransform pause, Sprite circle)
        {
            const float size = 62f;
            var root = Rect(hud.transform, "ViewSwitchButton", Vector2.zero, new Vector2(size, size));
            root.anchorMin = root.anchorMax = pause.anchorMin;
            root.SetSiblingIndex(pause.GetSiblingIndex() + 1);

            var control = root.gameObject.AddComponent<ViewSwitchButton>();
            control.hud = hud;
            control.buttonRect = root;
            control.pauseRect = pause;
            control.group = root.gameObject.AddComponent<CanvasGroup>();
            Disc(root, circle, "Shadow", size, new Vector2(0f, -4f), new Color32(59, 42, 74, 85));
            var rim = root.gameObject.AddComponent<Image>();
            rim.sprite = circle;
            rim.color = Ink;
            Disc(root, circle, "Gold rim", 56f, Vector2.zero, Gold);
            var face = Disc(root, circle, "Face", 48f, Vector2.up, Cream);
            Disc(root, circle, "Glint", 5f, new Vector2(-15f, 17f), Color.white);

            control.isoIcon = Icon(root, "Isometric", false);
            control.splitIcon = Icon(root, "Split Screen", true);
            var locked = Rect(root, "Locked", Vector2.up, Vector2.zero);
            Stroke(locked, new Vector2(-5f, 1f), new Vector2(-5f, 7f));
            Stroke(locked, new Vector2(-5f, 7f), new Vector2(0f, 11f));
            Stroke(locked, new Vector2(0f, 11f), new Vector2(5f, 7f));
            Stroke(locked, new Vector2(5f, 7f), new Vector2(5f, 1f));
            Frame(locked, -10f, 10f, -10f, 1f);
            Disc(locked, circle, "Keyhole", 4f, new Vector2(0f, -4f), Ink);
            control.lockIcon = locked.gameObject;

            var label = Rect(root, "Tooltip", new Vector2(0f, -49f), new Vector2(190f, 27f));
            var back = label.gameObject.AddComponent<Image>();
            back.color = Ink;
            back.raycastTarget = false;
            var tooltipRect = Rect(label, "Label", Vector2.zero, label.sizeDelta);
            control.tooltip = tooltipRect.gameObject.AddComponent<Text>();
            var pauseLabel = pause.GetComponentInChildren<Text>();
            control.tooltip.font = pauseLabel && pauseLabel.font ? pauseLabel.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            control.tooltip.fontSize = 16;
            control.tooltip.alignment = TextAnchor.MiddleCenter;
            control.tooltip.color = Cream;
            control.tooltip.raycastTarget = false;

            control.button = root.gameObject.AddComponent<Button>();
            control.button.targetGraphic = face;
            control.button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = control.button.colors;
            colors.highlightedColor = new Color32(255, 239, 176, 255);
            colors.pressedColor = Gold;
            colors.disabledColor = Lavender;
            colors.fadeDuration = 0.12f;
            control.button.colors = colors;
            control.button.onClick.AddListener(control.Switch);
            control.AlignWithPause();
            control.Refresh();
        }

        void Start()
        {
            // UIIntro can create the Pause canvas group during OnEnable.
            pauseGroup = pauseRect.GetComponent<CanvasGroup>();
        }

        void Switch()
        {
            if (!hud.IsPaused && !hud.IsCompleted && hud.Coop.ViewSwitch.TryToggle()) hud.PlayClick();
            Refresh();
        }

        void LateUpdate()
        {
            AlignWithPause();
            Refresh();
        }

        void AlignWithPause()
        {
            // Pause's entrance changes its position after this button has been constructed.
            Rect bounds = pauseRect.rect;
            Vector3 leftCenter = pauseRect.TransformPoint(bounds.xMin, bounds.center.y, 0f);
            Vector3 position = buttonRect.parent.InverseTransformPoint(leftCenter);
            position.x -= Gap + buttonRect.rect.width * 0.5f;
            if (buttonRect.localPosition != position) buttonRect.localPosition = position;
        }

        void Refresh()
        {
            var view = hud.Coop.ViewSwitch;
            bool visible = !hud.IsCompleted && !hud.IsPaused && !PortalEntry.Running;
            float alpha = visible ? (pauseGroup ? pauseGroup.alpha : 1f) : 0f;
            bool locked = view.Locked;
            bool iso = hud.Coop.IsoActive;
            button.interactable = alpha > 0f && view.Available && !locked;
            group.alpha = alpha;
            group.blocksRaycasts = alpha > 0f;
            isoIcon.SetActive(iso && !locked);
            splitIcon.SetActive(!iso && !locked);
            lockIcon.SetActive(locked);
            tooltip.transform.parent.gameObject.SetActive(visible && (locked || (hovered && button.interactable)));
            tooltip.text = locked ? "Isometric locked" : iso ? "Switch to Split Screen" : "Switch to Isometric";
        }

        public void OnPointerEnter(PointerEventData eventData) => hovered = true;
        public void OnPointerExit(PointerEventData eventData) => hovered = false;

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(buttonRect, screenPoint, eventCamera, out var local)) return false;
            float radius = buttonRect.rect.width * 0.5f;
            return local.sqrMagnitude <= radius * radius;
        }

        static GameObject Icon(RectTransform parent, string name, bool split)
        {
            var icon = Rect(parent, name, Vector2.up, Vector2.zero);
            if (split)
            {
                Frame(icon, -15f, -2.5f, -10f, 10f);
                Frame(icon, 2.5f, 15f, -10f, 10f);
            }
            else
            {
                Vector2 left = new Vector2(-15f, 2f), top = new Vector2(0f, 12f);
                Vector2 right = new Vector2(15f, 2f), front = new Vector2(0f, -7f);
                Stroke(icon, left, top);
                Stroke(icon, top, right);
                Stroke(icon, right, front);
                Stroke(icon, front, left);
                Stroke(icon, left + Vector2.down * 6f, front + Vector2.down * 6f);
                Stroke(icon, front + Vector2.down * 6f, right + Vector2.down * 6f);
            }
            return icon.gameObject;
        }

        static void Frame(RectTransform parent, float left, float right, float bottom, float top)
        {
            Stroke(parent, new Vector2(left, bottom), new Vector2(left, top));
            Stroke(parent, new Vector2(left, top), new Vector2(right, top));
            Stroke(parent, new Vector2(right, top), new Vector2(right, bottom));
            Stroke(parent, new Vector2(right, bottom), new Vector2(left, bottom));
        }

        static void Stroke(RectTransform parent, Vector2 a, Vector2 b)
        {
            Vector2 direction = b - a;
            var stroke = Rect(parent, "Stroke", (a + b) * 0.5f, new Vector2(direction.magnitude + 2f, 2.5f));
            stroke.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            var image = stroke.gameObject.AddComponent<Image>();
            image.color = Ink;
            image.raycastTarget = false;
        }

        static Image Disc(RectTransform parent, Sprite sprite, string name, float size, Vector2 position, Color color)
        {
            var image = Rect(parent, name, position, Vector2.one * size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
    }
}
