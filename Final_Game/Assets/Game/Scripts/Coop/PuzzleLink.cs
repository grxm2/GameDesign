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
        [Header("Optional sliding parts (doors, barrier fields)")]
        public Transform[] movers;
        public Vector3 moveOffset = new Vector3(0f, -3.3f, 0f);
        public float moveSpeed = 2.4f;
        Vector3[] moverBase;
        public bool IsOn => on;

        bool on, latched, started;

        void Start()
        {
            if (movers != null)
            {
                moverBase = new Vector3[movers.Length];
                for (int i = 0; i < movers.Length; i++) if (movers[i]) moverBase[i] = movers[i].localPosition;
            }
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
            Slide();
            if (latched) return;
            bool now = Evaluate();
            if (now == on) return;
            Apply(now, false);
        }

        void Slide()
        {
            if (movers == null || moverBase == null) return;
            for (int i = 0; i < movers.Length; i++)
            {
                if (!movers[i]) continue;
                Vector3 target = moverBase[i] + (on ? moveOffset : Vector3.zero);
                movers[i].localPosition = Vector3.MoveTowards(movers[i].localPosition, target, moveSpeed * Time.deltaTime);
            }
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
                GameAudio.Play("puzzle.solve"); // non-positional: both players should hear progress
                if (!string.IsNullOrEmpty(onHint)) GameHUD.Instance.ShowHint(onHint, 4f);
                if (!string.IsNullOrEmpty(onObjective)) GameHUD.Instance.SetObjective(onObjective);
            }
        }
    }
}
