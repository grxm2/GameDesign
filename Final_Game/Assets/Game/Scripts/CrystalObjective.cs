using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Stage 3 objective counter. Each rune crystal is collected (destroyed) by the instructor's
    /// HitAndDestroy script; this component only watches which crystals are gone and updates the HUD.
    /// </summary>
    public class CrystalObjective : MonoBehaviour
    {
        public GameObject[] crystals;
        public string progressFormat = "Collect the rune crystals to break the seals: {0}/{1}";
        [TextArea] public string completeText = "All seals are broken! Enter the sanctuary portal.";

        int lastCollected = -1;

        void Update()
        {
            if (crystals == null || crystals.Length == 0) return;
            int collected = 0;
            foreach (var c in crystals) if (c == null) collected++;
            if (collected == lastCollected) return;

            var hud = GameHUD.Instance;
            if (hud != null)
            {
                if (lastCollected >= 0 && collected > lastCollected) hud.PlayPickup();
                hud.SetObjective(collected >= crystals.Length
                    ? completeText
                    : string.Format(progressFormat, collected, crystals.Length));
                if (lastCollected >= 0 && collected > lastCollected && collected < crystals.Length)
                    hud.ShowHint("A seal shatters! " + (crystals.Length - collected) + " left.", 3f);
            }
            lastCollected = collected;
        }
    }
}
