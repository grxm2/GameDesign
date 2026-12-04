using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Registers this portal as the stage exit: both characters must stand in it together.
    /// Also dresses the gate with its living dimensional surface (<see cref="PortalVortex"/>).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ExitPortal : MonoBehaviour
    {
        public GameObject completePanel;

        void Start()
        {
            PortalVortex.Attach(gameObject);
            var hud = GameHUD.Instance;
            if (hud && hud.Coop) hud.Coop.SetExit(GetComponent<Collider>(), completePanel);
        }
    }
}
