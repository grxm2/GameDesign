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

        internal void Dress(bool second)
        {
            var costume = second ? tide : ember;
            var rig = GetComponentInChildren<TrailKeeper>();
            rig.transform.Find("Traveler_Coat_Head").GetComponent<MeshFilter>().sharedMesh = costume.body;
            rig.leftArm.GetComponent<MeshFilter>().sharedMesh = costume.sleeve;
            rig.rightArm.GetComponent<MeshFilter>().sharedMesh = costume.sleeve;
            rig.leftLeg.GetComponent<MeshFilter>().sharedMesh = costume.boot;
            rig.rightLeg.GetComponent<MeshFilter>().sharedMesh = costume.boot;
        }
    }
}
