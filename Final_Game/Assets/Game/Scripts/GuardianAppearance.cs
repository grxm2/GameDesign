using System;
using UnityEngine;

namespace SkyIsle
{
    public sealed class GuardianAppearance : MonoBehaviour
    {
        [Serializable]
        public struct Costume
        {
            public Mesh body;
            public Mesh sleeve;
            public Mesh boot;
        }

        [SerializeField] Costume ember;
        [SerializeField] Costume tide;

        public void Configure(Costume fire, Costume water)
        {
            ember = fire;
            tide = water;
        }

        /// <summary>First player = Soar (height), second = Sink (weight).</summary>
        internal void Dress(bool second)
        {
            var rig = GetComponentInChildren<TrailKeeper>();
            if (rig) rig.Show(second ? AbilityKind.Weight : AbilityKind.Height);
        }
    }
}
