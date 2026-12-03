using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>
    /// "How to Play" tutorial on the main menu: a few illustrated pages (meet the kids, controls,
    /// Soar's sizes, Sink's weights, teamwork tips) with Back / Next, page dots and keyboard paging
    /// (Left / Right or A / D, Enter for next, Esc to close). Built by the UI skin pass.
    /// </summary>
    public sealed class TutorialPanel : MonoBehaviour
    {
        public RectTransform[] pages;
        public Image[] dots;
        public Button prevButton, nextButton;
        public Text nextLabel, pageLabel;
        public CanvasGroup prevGroup;
        public Color dotOn = new Color(0.77f, 0.56f, 0.9f), dotOff = new Color(0.91f, 0.87f, 0.95f);
        public GameObject[] hideWhileOpen;
        public AudioSource sfx;
        public AudioClip clickClip;

        int page;
        float pop;

        public bool IsOpen => gameObject.activeSelf;

        public void Open()
        {
            if (IsOpen || LoadingScreen.Busy) return;
            Click();
            gameObject.SetActive(true);
            if (hideWhileOpen != null) foreach (var g in hideWhileOpen) if (g) g.SetActive(false);
            page = 0;
            Show();
        }

        public void Close()
        {
            if (!IsOpen) return;
            Click();
            if (hideWhileOpen != null) foreach (var g in hideWhileOpen) if (g) g.SetActive(true);
            gameObject.SetActive(false);
        }

        public void Next()
        {
            if (pages == null || page >= pages.Length - 1) { Close(); return; }
            Click();
            page++;
            Show();
        }

        public void Prev()
        {
            if (page <= 0) return;
            Click();
            page--;
            Show();
        }

        void Click()
        {
            GameAudio.Play(clickClip, 1f, AudioBus.UI, GameAudio.Vary(0.04f));
        }

        void Show()
        {
            for (int i = 0; i < pages.Length; i++) if (pages[i]) pages[i].gameObject.SetActive(i == page);
            for (int i = 0; i < dots.Length; i++)
            {
                if (!dots[i]) continue;
                dots[i].color = i == page ? dotOn : dotOff;
                dots[i].rectTransform.localScale = Vector3.one * (i == page ? 1.25f : 1f);
            }
            if (prevGroup) { prevGroup.alpha = page > 0 ? 1f : 0.35f; prevGroup.interactable = page > 0; }
            if (nextLabel) nextLabel.text = page >= pages.Length - 1 ? "Let's go!" : "Next";
            if (pageLabel) pageLabel.text = (page + 1) + " / " + pages.Length;
            pop = 1f;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Next();
            else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Prev();

            // the new page pops in with a little bounce
            if (pop > 0f && pages != null && page < pages.Length && pages[page])
            {
                pop = Mathf.MoveTowards(pop, 0f, Time.unscaledDeltaTime * 3.2f);
                float u = 1f - pop;
                float s = 1f + Mathf.Sin(u * Mathf.PI) * 0.035f * (1f - u * 0.5f) - pop * 0.06f;
                pages[page].localScale = new Vector3(s, s, 1f);
                var g = pages[page].GetComponent<CanvasGroup>();
                if (g) g.alpha = Mathf.Clamp01(u * 2.2f);
            }
        }
    }
}
