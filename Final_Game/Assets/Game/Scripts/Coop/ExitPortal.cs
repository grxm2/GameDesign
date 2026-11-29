using UnityEngine;

namespace SkyIsle
{
    /// <summary>Registers this portal as the stage exit: both characters must stand in it together.</summary>
    [RequireComponent(typeof(Collider))]
    public class ExitPortal : MonoBehaviour
    {
        public GameObject completePanel;

        void Start()
        {
            var hud = GameHUD.Instance;
            if (hud && hud.Coop) hud.Coop.SetExit(GetComponent<Collider>(), completePanel);
        }
    }
}
