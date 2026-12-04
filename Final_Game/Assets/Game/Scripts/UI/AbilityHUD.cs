using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>
    /// Two cards on the HUD: Soar's size (height ability) and Sink's weight, with a portrait and three
    /// pips each. The portrait, its ring and the pips take the colour of the current level
    /// (Soar: tiny green, med orange, huge purple; Sink: light blue, med yellow, heavy red).
    /// Field names still say ember/tide so existing scenes keep their references.
    /// </summary>
    public class AbilityHUD : MonoBehaviour
    {
        public CanvasGroup emberCard, tideCard;
        public Text emberState, tideState, emberKeys, tideKeys;
        public Image[] emberPips, tidePips;
        public RectTransform emberPop, tidePop;
        public Color emberOn = new Color(0.92f, 0.55f, 0.32f), tideOn = new Color(0.3f, 0.62f, 0.68f);
        public Color pipOff = new Color(0.88f, 0.8f, 0.68f);

        [Header("Per-level look")]
        public Image emberArt, tideArt, emberRing, tideRing;
        public Sprite[] emberLevels, tideLevels;
        public Color[] emberColors, tideColors;
        public float[] emberLevelScale, tideLevelScale;

        int lastEmber = -1, lastTide = -1;
        float emberBump, tideBump;
        Transform tideHome;
        int tideSibling;
        Vector2 tideAnchorMin, tideAnchorMax, tidePivot, tidePosition, tideSize, emberPosition;

        internal void SetSplitLayout(bool split)
        {
            if (!emberCard || !tideCard || split == (tideHome != null)) return;
            var ember = (RectTransform)emberCard.transform;
            var tide = (RectTransform)tideCard.transform;
            if (split)
            {
                tideHome = tide.parent;
                tideSibling = tide.GetSiblingIndex();
                tideAnchorMin = tide.anchorMin;
                tideAnchorMax = tide.anchorMax;
                tidePivot = tide.pivot;
                tidePosition = tide.anchoredPosition;
                tideSize = tide.sizeDelta;
                emberPosition = ember.anchoredPosition;
                Vector2 size = tide.rect.size;
                tide.SetParent(GetComponentInParent<Canvas>().transform, false);
                tide.anchorMin = tide.anchorMax = tide.pivot = Vector2.right;
                tide.sizeDelta = size;
                tide.anchoredPosition = new Vector2(-30f, 80f);
                ember.anchoredPosition = Vector2.zero;
            }
            else
            {
                tide.SetParent(tideHome, false);
                tide.SetSiblingIndex(tideSibling);
                tide.anchorMin = tideAnchorMin;
                tide.anchorMax = tideAnchorMax;
                tide.pivot = tidePivot;
                tide.sizeDelta = tideSize;
                tide.anchoredPosition = tidePosition;
                ember.anchoredPosition = emberPosition;
                tideHome = null;
            }
        }

        void Update()
        {
            var coop = GameHUD.Instance ? GameHUD.Instance.Coop : null;
            // Hidden while the portal carries the kids away and on the stage-clear card.
            bool show = coop && coop.Height && coop.Weight && !PortalEntry.Running && !GameHUD.Instance.IsCompleted;
            if (emberCard) emberCard.alpha = show ? 1f : 0f;
            if (tideCard) tideCard.alpha = show ? 1f : 0f;
            if (!show) return;

            Fill(coop.Height, emberState, emberPips, emberOn, emberColors, emberArt, emberRing, emberLevels, emberLevelScale, ref lastEmber, ref emberBump);
            Fill(coop.Weight, tideState, tidePips, tideOn, tideColors, tideArt, tideRing, tideLevels, tideLevelScale, ref lastTide, ref tideBump);
            if (emberKeys) emberKeys.text = "Q / E";
            if (tideKeys) tideKeys.text = ", / .";
            Bump(emberPop, ref emberBump);
            Bump(tidePop, ref tideBump);
        }

        void Fill(PlayerAbility a, Text state, Image[] pips, Color on, Color[] colors, Image art, Image ring,
            Sprite[] sprites, float[] scales, ref int last, ref float bump)
        {
            if (a.level == last) return;
            if (last >= 0) bump = 1f;
            last = a.level;
            int lv = Mathf.Clamp(a.level, 0, 2);
            Color c = colors != null && colors.Length > lv ? colors[lv] : on;
            if (state) state.text = a.LevelName;
            for (int i = 0; i < pips.Length; i++)
            {
                if (!pips[i]) continue;
                Color own = colors != null && colors.Length > i ? colors[i] : on;
                pips[i].color = i == lv ? own : Color.Lerp(pipOff, own, 0.28f);
            }
            if (ring) ring.color = c;
            if (art && sprites != null && sprites.Length > lv && sprites[lv]) art.sprite = sprites[lv];
            if (art && scales != null && scales.Length > lv) art.rectTransform.localScale = Vector3.one * scales[lv];
        }

        static void Bump(RectTransform rt, ref float bump)
        {
            if (!rt) return;
            bump = Mathf.MoveTowards(bump, 0f, Time.unscaledDeltaTime * 4f);
            float s = 1f + 0.16f * Mathf.Sin(bump * Mathf.PI);
            rt.localScale = new Vector3(s, s, 1f);
            rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(bump * Mathf.PI * 2f) * 8f * bump);
        }
    }
}
