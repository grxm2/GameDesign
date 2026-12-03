using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Sky-glass tile: holds a Feather (weight 0.1) but cracks and drops away under anyone
    /// heavier, then grows back after a moment.
    /// </summary>
    [RequireComponent(typeof(WeightZone))]
    public class FragileTile : MonoBehaviour
    {
        public Collider solid;
        public Transform visual;
        public float maxWeight = 0.3f;
        public float crackTime = 0.22f;
        public float regrowTime = 2.6f;

        WeightZone zone;
        float stress, downTimer;
        bool broken;
        Vector3 visualBase;
        static bool hinted;

        void Awake()
        {
            zone = GetComponent<WeightZone>();
            if (visual) visualBase = visual.localPosition;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (broken)
            {
                downTimer -= dt;
                if (visual) visual.localPosition = Vector3.Lerp(visual.localPosition, visualBase + Vector3.down * 6f, dt * 3f);
                if (downTimer <= 0f && zone.Occupants.Count == 0) Restore();
                return;
            }
            bool overloaded = zone.TotalWeight > maxWeight;
            stress = overloaded ? stress + dt : Mathf.Max(0f, stress - dt * 2f);
            if (visual)
            {
                float shake = stress > 0f ? Mathf.Sin(Time.time * 60f) * 0.03f * (stress / crackTime) : 0f;
                visual.localPosition = visualBase + new Vector3(shake, 0f, -shake);
            }
            if (stress >= crackTime) Break();
        }

        void Break()
        {
            broken = true;
            stress = 0f;
            downTimer = regrowTime;
            if (solid) solid.enabled = false;
            GameAudio.PlayAt("glass.shatter", transform.position);
            if (GameHUD.Instance)
            {
                if (!hinted) { hinted = true; GameHUD.Instance.ShowHint("Sky-glass only holds someone as light as a feather.", 4f); }
            }
        }

        void Restore()
        {
            broken = false;
            if (solid) solid.enabled = true;
            if (visual) visual.localPosition = visualBase;
        }
    }
}
