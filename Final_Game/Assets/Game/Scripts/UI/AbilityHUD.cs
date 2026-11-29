using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>Two cards on the HUD: Ember's height and Tide's weight, with three pips each.</summary>
    public class AbilityHUD : MonoBehaviour
    {
        public CanvasGroup emberCard, tideCard;
        public Text emberState, tideState, emberKeys, tideKeys;
        public Image[] emberPips, tidePips;
        public RectTransform emberPop, tidePop;
        public Color emberOn = new Color(0.92f, 0.55f, 0.32f), tideOn = new Color(0.3f, 0.62f, 0.68f);
        public Color pipOff = new Color(0.88f, 0.8f, 0.68f);

        int lastEmber = -1, lastTide = -1;
        float emberBump, tideBump;

        void Update()
        {
            var coop = GameHUD.Instance ? GameHUD.Instance.Coop : null;
            bool show = coop && coop.Height && coop.Weight;
            if (emberCard) emberCard.alpha = show ? Alpha(coop, true) : 0f;
            if (tideCard) tideCard.alpha = show ? Alpha(coop, false) : 0f;
            if (!show) return;

            Fill(coop.Height, emberState, emberPips, emberOn, ref lastEmber, ref emberBump);
            Fill(coop.Weight, tideState, tidePips, tideOn, ref lastTide, ref tideBump);
            if (emberKeys) emberKeys.text = coop.Solo ? (coop.Active == coop.First.Movement ? "Q / E" : "Tab to use") : "Q / E";
            if (tideKeys) tideKeys.text = coop.Solo ? (coop.Active == coop.Second.Movement ? "Q / E" : "Tab to use") : ", / .";
            Bump(emberPop, ref emberBump);
            Bump(tidePop, ref tideBump);
        }

        static float Alpha(LocalCoopSession coop, bool ember)
        {
            if (!coop.Solo) return 1f;
            bool active = ember ? coop.Active == coop.First.Movement : coop.Active == coop.Second.Movement;
            return active ? 1f : 0.55f;
        }

        void Fill(PlayerAbility a, Text state, Image[] pips, Color on, ref int last, ref float bump)
        {
            if (a.level != last)
            {
                if (last >= 0) bump = 1f;
                last = a.level;
                if (state) state.text = a.LevelName;
                for (int i = 0; i < pips.Length; i++)
                    if (pips[i]) pips[i].color = i == a.level ? on : pipOff;
            }
        }

        static void Bump(RectTransform rt, ref float bump)
        {
            if (!rt) return;
            bump = Mathf.MoveTowards(bump, 0f, Time.unscaledDeltaTime * 4f);
            float s = 1f + 0.12f * Mathf.Sin(bump * Mathf.PI);
            rt.localScale = new Vector3(s, s, 1f);
        }
    }
}
