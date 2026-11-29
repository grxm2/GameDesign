using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Wires sensors to the world: while all (or any) sensors are active it shows/hides objects
    /// and can play a legacy animation clip (e.g. the course Bridge_Rise). With latch on, the
    /// result stays once reached, e.g. a bridge that rises for good.
    /// </summary>
    public class PuzzleLink : MonoBehaviour
    {
        public PuzzleSensor[] sensors;
        public bool requireAll = true;
        public bool latch;
        public GameObject[] showWhenOn;
        public GameObject[] hideWhenOn;
        public Animation animationTarget;
        public string onClip, offClip;
        [TextArea] public string onHint;
        public string onObjective;

        bool on, latched, started;

        void Start()
        {
            Apply(false, true);
            started = true;
        }

        bool Evaluate()
        {
            if (sensors == null || sensors.Length == 0) return false;
            bool all = true, any = false;
            foreach (var s in sensors)
            {
                bool a = s && s.Active;
                all &= a;
                any |= a;
            }
            return requireAll ? all : any;
        }

        void Update()
        {
            if (latched) return;
            bool now = Evaluate();
            if (now == on) return;
            Apply(now, false);
        }

        void Apply(bool value, bool silent)
        {
            on = value;
            if (on && latch) latched = true;
            foreach (var g in showWhenOn) if (g) g.SetActive(on);
            foreach (var g in hideWhenOn) if (g) g.SetActive(!on);
            if (!silent && animationTarget)
            {
                string clip = on ? onClip : offClip;
                if (!string.IsNullOrEmpty(clip)) animationTarget.Play(clip);
            }
            if (!silent && on && started && GameHUD.Instance)
            {
                GameHUD.Instance.PlayPickup();
                if (!string.IsNullOrEmpty(onHint)) GameHUD.Instance.ShowHint(onHint, 4f);
                if (!string.IsNullOrEmpty(onObjective)) GameHUD.Instance.SetObjective(onObjective);
            }
        }
    }
}
