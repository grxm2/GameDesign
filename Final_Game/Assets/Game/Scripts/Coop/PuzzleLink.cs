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

        bool on, latched, started, revealing;
        float revealAsked;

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
            if (revealing)
            {
                // the reveal shot opens it when the camera arrives; never stay shut if that goes wrong
                if (Time.time - revealAsked > 14f) Open();
                return;
            }
            if (latched) return;
            bool now = Evaluate();
            if (now == on) return;
            if (now) Solve();
            else Apply(false, false);
        }

        /// <summary>
        /// The sensors are satisfied. Something opening for good is shown off first: the camera flies to it
        /// and it opens as the camera arrives (the hint becomes the shot's caption).
        /// </summary>
        public void Solve()
        {
            if (latch && started && GameHUD.Instance)
            {
                string caption = !string.IsNullOrEmpty(onHint) ? onHint : onObjective;
                if (RevealShot.Show(RevealTargets(), GetComponent<SunstoneStair>() ? 4.6f : 3.0f, caption, Open))
                {
                    revealing = true;
                    revealAsked = Time.time;
                    GameAudio.Play("puzzle.solve"); // the solve is heard at once
                    return;
                }
            }
            Apply(true, false);
        }

        void Open()
        {
            if (!revealing) return;
            revealing = false;
            Apply(true, false, true);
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

        /// <summary>What this link opens: the shown objects, the sliding parts, or the host (doors, stairs).</summary>
        System.Collections.Generic.List<GameObject> RevealTargets()
        {
            var list = new System.Collections.Generic.List<GameObject>();
            foreach (var g in showWhenOn)
            {
                if (!g) continue;
                list.Add(g);
                if (g.GetComponent<ExitPortal>()) list.Add(PortalVortex.GateRoot(g.transform).gameObject); // the whole waygate
            }
            if (movers != null) foreach (var m in movers) if (m) list.Add(m.gameObject);
            if (list.Count == 0 || GetComponent<GateDoor>() || GetComponent<SunstoneStair>()) list.Add(gameObject);
            return list;
        }

        void Apply(bool value, bool silent, bool revealed = false)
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
                if (!revealed)
                {
                    GameAudio.Play("puzzle.solve"); // non-positional: both players should hear progress
                    if (!string.IsNullOrEmpty(onHint)) GameHUD.Instance.ShowHint(onHint, 4f);
                }
                if (!string.IsNullOrEmpty(onObjective)) GameHUD.Instance.SetObjective(onObjective);
            }
        }
    }
}
