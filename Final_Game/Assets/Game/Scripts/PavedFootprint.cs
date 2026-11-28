using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle
{
    // These decorative floor tiles have no physics collider. Their footprint masks the turf beneath.
    public sealed class PavedFootprint : MonoBehaviour
    {
        static readonly List<PavedFootprint> activeTiles = new List<PavedFootprint>();
        void OnEnable() => activeTiles.Add(this);
        void OnDisable() => activeTiles.Remove(this);

        public static bool Covers(Vector3 point)
        {
            foreach (var tile in activeTiles)
            {
                if (!tile) continue;
                Vector3 p = tile.transform.InverseTransformPoint(point);
                if (Mathf.Abs(p.y) < 0.15f && Mathf.Abs(p.x) <= 0.48f && Mathf.Abs(p.z) <= 0.48f)
                    return true;
            }
            return false;
        }
    }
}
