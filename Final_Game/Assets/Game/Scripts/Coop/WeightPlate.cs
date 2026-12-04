using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Pressure plate that needs enough weight points on it (Heavy Tide = 3), or, as a
    /// "giant bell", needs Ember standing in it at Giant size. Animates with the plate clips.
    /// </summary>
    [RequireComponent(typeof(WeightZone))]
    public class WeightPlate : PuzzleSensor
    {
        public float requiredWeight = 3f;
        public bool giantOnly;
        public Animation plateAnimation;
        public string downClip = "Plate_Down", upClip = "Plate_Up";
        public Light glow;
        [Tooltip("Model part that sinks while the plate is pressed (used instead of an Animation).")]
        public Transform pressTop;
        public float pressDepth = 0.12f;
        [Tooltip("Spring of the sinking top. Lava-stone buttons use a soft, over-damped one (slow, no bounce).")]
        public float pressStiffness = 320f, pressDamping = 0.42f;
        [Tooltip("Release spring = stiffness x this (below 1: the stone drags itself back up slowly).")]
        public float releaseScale = 1f;
        [Tooltip("Off when a StoneButton on the same plate plays the sounds.")]
        public bool playSounds = true;
        Vector3 topBase;
        float press, pressVel;
        public Color idleColor = new Color(1f, 0.75f, 0.4f), activeColor = new Color(0.55f, 1f, 0.6f);
        [TextArea] public string tooLightHint = "Too light! This plate needs something much heavier.";

        WeightZone zone;
        bool active, hinted;

        public override bool Active => active;
        public float CurrentWeight => zone ? zone.TotalWeight : 0f;
        public WeightZone Zone => zone;

        void Awake()
        {
            zone = GetComponent<WeightZone>();
            if (pressTop) topBase = pressTop.localPosition;
        }

        void Update()
        {
            bool now = giantOnly ? zone.Any(a => a.IsGiant) : zone.TotalWeight >= requiredWeight - 0.01f;
            if (now != active)
            {
                active = now;
                if (plateAnimation && !string.IsNullOrEmpty(active ? downClip : upClip)) plateAnimation.Play(active ? downClip : upClip);
                if (playSounds) GameAudio.PlayAt(active ? "plate.down" : "plate.up", transform.position);
            }
            if (pressTop)
            {
                // press: dips (springy or, for stone buttons, slow and heavy) and always stays visible above the base
                float target = active ? pressDepth : (zone.Occupants.Count > 0 ? pressDepth * 0.25f : 0f);
                float dt = Time.deltaTime, k = pressStiffness * (target < press ? releaseScale : 1f), c = 2f * pressDamping * Mathf.Sqrt(k);
                pressVel += (k * (target - press) - c * pressVel) * dt;
                press = Mathf.Clamp(press + pressVel * dt, -pressDepth * 0.35f, pressDepth * 1.25f);
                pressTop.localPosition = topBase + Vector3.down * press;
            }
            if (glow) glow.color = Color.Lerp(glow.color, active ? activeColor : idleColor, Time.deltaTime * 6f);

            // first time someone stands here without enough weight, explain once
            if (!active && !hinted && zone.Occupants.Count > 0 && GameHUD.Instance && !string.IsNullOrEmpty(tooLightHint))
            {
                hinted = true;
                GameHUD.Instance.ShowHint(tooLightHint, 4f);
            }
        }
    }
}
