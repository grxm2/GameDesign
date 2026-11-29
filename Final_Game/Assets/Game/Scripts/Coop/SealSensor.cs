using UnityEngine;

namespace SkyIsle
{
    /// <summary>Active once every seal is gone (the course HitAndDestroy script removes them).</summary>
    public class SealSensor : PuzzleSensor
    {
        public GameObject[] seals;

        public override bool Active
        {
            get
            {
                foreach (var s in seals) if (s) return false;
                return true;
            }
        }
    }
}
