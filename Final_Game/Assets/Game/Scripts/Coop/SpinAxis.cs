using UnityEngine;

namespace SkyIsle
{
    /// <summary>Turns a model part around one of its local axes (portal swirls, updraft tubes, the crystal bell).</summary>
    public class SpinAxis : MonoBehaviour
    {
        public Vector3 axis = Vector3.up;
        public float degreesPerSecond = 90f;
        [Tooltip("Optional gentle swing instead of a full spin (degrees). 0 = spin.")]
        public float swingDegrees;
        public float swingSpeed = 1.6f;
        Quaternion start;

        void Awake() => start = transform.localRotation;

        void Update()
        {
            if (swingDegrees > 0f)
                transform.localRotation = start * Quaternion.AngleAxis(Mathf.Sin(Time.time * swingSpeed) * swingDegrees, axis);
            else
                transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}
