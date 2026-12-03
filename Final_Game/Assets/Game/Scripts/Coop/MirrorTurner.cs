using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Starlight mirror (Stage 3): each time its sensor switches on (Heavy pad, Giant pad, or the
    /// perch pad), the mirror turns a quarter turn. The beam leaves along the mirror's forward (+z);
    /// <see cref="StarBeamPath"/> decides where that leads.
    /// </summary>
    public class MirrorTurner : MonoBehaviour
    {
        public PuzzleSensor sensor;
        public Transform pivot;
        public int index;
        [Tooltip("Index (0-3) at which the beam reaches the next node.")]
        public int targetIndex;
        public float stepDegrees = 90f;
        public float turnSpeed = 150f;
        [TextArea] public string firstTurnHint;
        [Tooltip("Set by StarBeamPath once the light reaches the receiver: the mirror stays put.")]
        public bool locked;

        Quaternion baseLocal;
        bool was, hinted;

        public bool Settled => pivot && Quaternion.Angle(pivot.localRotation, Target) < 1.5f;
        public bool Aligned => Mod(index) == Mod(targetIndex) && Settled;
        public Vector3 BeamOrigin => pivot ? pivot.position : transform.position;
        /// <summary>World direction the beam leaves in (the resting direction, not the animated one).</summary>
        public Vector3 OutDirection => (pivot && pivot.parent ? pivot.parent.rotation : Quaternion.identity) * Target * Vector3.forward;

        Quaternion Target => baseLocal * Quaternion.Euler(0f, Mod(index) * stepDegrees, 0f);
        static int Mod(int i) => ((i % 4) + 4) % 4;

        void Awake()
        {
            if (!pivot) pivot = transform;
            baseLocal = pivot.localRotation;              // the builder leaves the pivot at index 0
            pivot.localRotation = Target;
        }

        void Update()
        {
            bool now = sensor && sensor.Active;
            if (now && !was && !locked)
            {
                index = Mod(index + 1);
                GameAudio.PlayAt("mirror.turn", pivot.position);
                if (GameHUD.Instance)
                {
                    if (!hinted && !string.IsNullOrEmpty(firstTurnHint)) { hinted = true; GameHUD.Instance.ShowHint(firstTurnHint, 4f); }
                }
            }
            was = now;
            pivot.localRotation = Quaternion.RotateTowards(pivot.localRotation, Target, turnSpeed * Time.deltaTime);
        }
    }
}
