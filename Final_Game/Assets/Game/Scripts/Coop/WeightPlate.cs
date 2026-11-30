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
        Vector3 topBase;
        public Color idleColor = new Color(1f, 0.75f, 0.4f), activeColor = new Color(0.55f, 1f, 0.6f);
        [TextArea] public string tooLightHint = "Too light! This plate needs something much heavier.";

        WeightZone zone;
        bool active, hinted;

        public override bool Active => active;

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
                if (GameHUD.Instance) GameHUD.Instance.PlayClick();
            }
            if (pressTop) pressTop.localPosition = Vector3.MoveTowards(pressTop.localPosition, topBase + (active ? Vector3.down * pressDepth : Vector3.zero), Time.deltaTime * 0.8f);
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
