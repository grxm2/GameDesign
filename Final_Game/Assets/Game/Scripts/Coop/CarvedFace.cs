using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// The kid's face carved into a lava-stone button (ButtonFaceKit). It turns about the vertical axis so the
    /// face reads upright from the game camera: the top of the face points up the screen. Set when the stage
    /// is built and again when play starts (the camera may differ, e.g. split screen).
    /// </summary>
    public sealed class CarvedFace : MonoBehaviour
    {
        void Start() => AlignTo(Camera.main);

        public void AlignTo(Camera cam)
        {
            if (!cam) return;
            Vector3 f = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            if (f.sqrMagnitude < 1e-4f) f = Vector3.ProjectOnPlane(cam.transform.up, Vector3.up);
            if (f.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.LookRotation(f.normalized, Vector3.up);
        }
    }
}
