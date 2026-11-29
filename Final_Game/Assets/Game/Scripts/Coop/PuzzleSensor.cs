using UnityEngine;

namespace SkyIsle
{
    /// <summary>Anything a <see cref="PuzzleLink"/> can listen to.</summary>
    public abstract class PuzzleSensor : MonoBehaviour
    {
        public abstract bool Active { get; }
    }
}
