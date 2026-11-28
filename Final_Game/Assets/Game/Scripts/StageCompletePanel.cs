using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Placed on the stage-complete / final-complete UI panel. The panel starts hidden and is
    /// revealed by the instructor's HitAndShowHide component on the exit portal; when it becomes
    /// active it notifies the HUD, which freezes the stage and records progress.
    /// </summary>
    public class StageCompletePanel : MonoBehaviour
    {
        public bool isFinal;

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            if (GameHUD.Instance != null) GameHUD.Instance.OnStageComplete(this);
        }
    }
}
