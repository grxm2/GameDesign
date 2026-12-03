using UnityEngine;
using UnityEngine.EventSystems;

namespace SkyIsle
{
    /// <summary>One clickable card on the view mode select screen (picks on press, so a quick tap always counts).</summary>
    public sealed class ModeCard : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler
    {
        public ModeSelectScreen screen;
        public int index;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (screen) screen.Hover(index);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (screen && eventData.button == PointerEventData.InputButton.Left) screen.Choose(index);
        }
    }
}
