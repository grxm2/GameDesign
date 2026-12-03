using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle.Testing
{
    /// <summary>
    /// Plays Stage 1 (Forest layout V2) as two local co-op players with real physics: it steers Ember and
    /// Tide with the same movement input the keyboard uses, changes their powers with PlayerAbility.SetLevel
    /// and requests jumps through CanJump. It checks both that each puzzle opens with the intended moves
    /// and that the shortcuts it should block stay blocked. Added by ForestV2PlaytestRunner in play mode.
    /// </summary>
    [DefaultExecutionOrder(500)]   // after the third-person cameras, so the world-axis override below wins
    public class ForestV2Playtest : MonoBehaviour
    {
        public static readonly List<string> Log = new List<string>();
        public static bool Passed = true, Finished;

        protected Transform level, waypoints;
        protected LocalCoopSession coop;
        protected Rigidbody ember, tide;
        protected PlayerAbility height, weight;
        protected readonly Dictionary<Rigidbody, Vector2> input = new Dictionary<Rigidbody, Vector2>();

        protected IEnumerator Start()
        {
            Log.Clear(); Passed = true; Finished = false;
            for (int i = 0; i < 30 && (GameHUD.Instance == null || GameHUD.Instance.Coop == null || GameHUD.Instance.Coop.Second == null); i++)
                yield return null;
            coop = GameHUD.Instance ? GameHUD.Instance.Coop : null;
            level = GameObject.Find("Level").transform;
            waypoints = level.Find("_SolutionWaypoints");
            if (!coop || coop.Second == null || !waypoints) { Check(false, "Co-op session and solution waypoints found"); Done(); yield break; }
            ember = coop.First.GetComponent<Rigidbody>();
            tide = coop.Second.GetComponent<Rigidbody>();
            height = coop.Height; weight = coop.Weight;
            Note($"Co-op: Ember {height.LevelName}, Tide {weight.LevelName}; fixed step {Time.fixedDeltaTime:0.0000}s");

            float started = Time.realtimeSinceStartup;
            var routine = Run();
            while (true)
            {
                bool more;
                try { more = routine.MoveNext(); }
                catch (System.Exception e) { Check(false, "Exception: " + e.Message); break; }
                if (!more) break;
                if (Time.realtimeSinceStartup - started > 480f) { Check(false, "Playtest timed out"); break; }
                yield return routine.Current;
            }
            Done();
        }

        protected void Done()
        {
            Finished = true;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        // ---------------------------------------------------------------- helpers
        protected void Check(bool ok, string msg)
        {
            Log.Add((ok ? "PASS" : "FAIL") + " " + msg);
            Debug.Log("[ForestV2 Playtest] " + Log[Log.Count - 1]);
            if (!ok) Passed = false;
        }

        protected void Note(string msg) { Log.Add("INFO " + msg); Debug.Log("[ForestV2 Playtest] INFO " + msg); }

        protected Vector3 W(string name)
        {
            var t = waypoints.Find(name);
            if (!t) throw new System.Exception("Waypoint missing: " + name);
            return t.position;
        }

        protected T Find<T>(string path) where T : Component
        {
            var t = level.Find(path);
            if (!t) throw new System.Exception("Missing " + path);
            return t.GetComponent<T>();
        }

        // keyboard input is polled in Update; the test writes after it, before physics
        protected void LateUpdate()
        {
            // the test steers in world axes, so it also works in the split-screen view
            // (no turn-and-walk controls, no camera-relative movement while it drives)
            if (ember && tide)
                foreach (var body in new[] { ember, tide })
                {
                    var move = body.GetComponent<TravelerMovement>();
                    move.TankControls = false;
                    move.ViewYaw = 0f;
                }
            foreach (var kv in input)
                kv.Key.GetComponent<TravelerMovement>().SetMoveInput(kv.Value);
        }

        protected void Steer(Rigidbody who, Vector3 target, float maxSpeed = 1f)
        {
            Vector3 d = target - who.position; d.y = 0f;
            Vector2 v = new Vector2(d.x, d.z) * 0.9f;
            input[who] = Vector2.ClampMagnitude(v, maxSpeed);
        }

        protected void Stop(Rigidbody who) => input[who] = Vector2.zero;

        protected float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return (a - b).magnitude; }

        /// <summary>Walks one character to a waypoint; returns through 'reached' whether it arrived.</summary>
        protected IEnumerator Walk(Rigidbody who, string wp, float timeout = 14f, float arrive = 0.5f)
        {
            Vector3 target = W(wp);
            float t = 0f;
            lastReached = false;
            while (t < timeout)
            {
                if (Flat(who.position, target) < arrive) { lastReached = true; break; }
                Steer(who, target);
                t += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }
            Stop(who);
            for (int i = 0; i < 12; i++) yield return new WaitForFixedUpdate();
        }
        protected bool lastReached;

        protected IEnumerator Route(Rigidbody who, params string[] wps)
        {
            bool all = true;
            foreach (var wp in wps)
            {
                yield return Walk(who, wp);
                if (!lastReached) { all = false; Note($"{Name(who)} stuck before {wp} at {Local(who.position)}"); break; }
            }
            lastReached = all;
        }

        protected string Name(Rigidbody who) => who == ember ? "Ember" : "Tide";
        protected Vector3 Local(Vector3 world) { var l = level.InverseTransformPoint(world); return new Vector3(Mathf.Round(l.x * 10) / 10, Mathf.Round(l.y * 10) / 10, Mathf.Round(l.z * 10) / 10); }

        protected IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

        /// <summary>Puts a character on a waypoint (for tests that start partway through a stage).</summary>
        protected IEnumerator Teleport(Rigidbody who, string wp, Vector3 offset)
        {
            Vector3 p = W(wp) + offset + Vector3.up * (0.5f * who.transform.localScale.y + 0.05f);
            who.position = who.transform.position = p;
            who.linearVelocity = Vector3.zero;
            who.GetComponent<CanJump>().ClearGround();
            yield return Wait(0.4f);
        }

        protected IEnumerator SetPower(PlayerAbility who, int lvl)
        {
            bool ok = who.SetLevel(lvl);
            if (!ok) Note($"{who.Caption} could not change to level {lvl} here");
            yield return Wait(0.6f);
        }

        protected bool Near(Rigidbody who, string wp, float r = 1.2f) => Flat(who.position, W(wp)) < r;

        // ---------------------------------------------------------------- the stage
        protected virtual IEnumerator Run()
        {
            var gateLink = Find<PuzzleLink>("Puzzle/Gate");
            var door = gateLink.GetComponent<GateDoor>();
            var vine = level.Find("Bridges/VineBridge").gameObject;
            var updraft = level.Find("Puzzle/Updraft").gameObject;
            var barrier = Find<PuzzleLink>("Puzzle/Barrier");
            var field = barrier.movers[0];
            float fieldUp = field.position.y;

            Check(!vine.activeSelf, "Vine bridge starts hidden");
            Check(!updraft.activeSelf, "Updraft starts asleep");

            // ---- 1. garden gate
            yield return Route(ember, "WP_MeadowMid", "WP_GateFront");
            Check(lastReached, "Ember walks across the wider meadow to the garden gate");
            yield return Walk(ember, "WP_GateBack", 4f);
            Check(!Near(ember, "WP_GateBack", 0.9f), "Closed garden gate blocks Ember");
            yield return Walk(ember, "WP_GateFront", 4f);

            yield return Route(tide, "WP_TidePlate");
            Check(lastReached, "Tide reaches the blue plate");
            yield return Wait(0.8f);
            Check(door.Angle < 3f, "Normal Tide (weight 1) does not open the gate");
            yield return SetPower(weight, 2);
            yield return Wait(2.3f);
            Check(door.Angle > door.openAngle - 10f, "Heavy Tide on the blue plate swings the gate doors open");

            yield return Route(ember, "WP_GateBack", "WP_GroveRope");
            Check(lastReached, "Ember passes the gate and crosses the rope bridge to the grove");

            yield return SetPower(weight, 1);
            yield return Route(tide, "WP_MeadowMid");
            yield return Wait(1.8f);
            Check(door.Angle < 3f, "Gate doors swing shut again once Tide steps off");
            yield return Walk(tide, "WP_GateFront");
            yield return Walk(tide, "WP_GateBack", 4f);
            Check(!Near(tide, "WP_GateBack", 0.9f), "Tide cannot follow through the closed gate");

            // ---- 2. hedge hollow
            yield return Route(ember, "WP_HollowFront");
            Check(lastReached, "Ember reaches the hedge hollow");
            yield return Walk(ember, "WP_HollowIn", 5f);
            Check(!Near(ember, "WP_HollowIn", 1.0f), "Normal Ember cannot squeeze into the hollow");
            yield return Walk(ember, "WP_HollowFront", 4f);
            yield return SetPower(height, 0);
            yield return Route(ember, "WP_HollowHole", "WP_HollowIn");
            Check(lastReached, "Tiny Ember crawls through the 1.0 x 1.1 hole to the switch");
            yield return Wait(0.6f);
            Check(vine.activeSelf, "Vine switch grows the vine bridge");
            yield return SetPower(height, 1);
            yield return Walk(ember, "WP_HollowFront", 4f);
            Check(!Near(ember, "WP_HollowFront", 1.2f), "Normal Ember is shut inside the hollow until shrinking again");
            yield return SetPower(height, 0);
            yield return Route(ember, "WP_HollowHole", "WP_HollowFront");
            Check(lastReached, "Tiny Ember crawls back out");
            yield return SetPower(height, 1);

            yield return Route(tide, "WP_GateFront", "WP_VineMeadow", "WP_VineGrove");
            Check(lastReached, "Tide crosses the vine bridge to the grove");

            // ---- 3. summit
            yield return Route(ember, "WP_StepFront");
            Check(lastReached, "Ember reaches the stone step");
            yield return ClimbStep(false);
            Check(ember.position.y < W("WP_StepTop").y - 0.8f, "Normal Ember cannot jump onto the 2.4 m step");
            yield return Route(tide, "WP_StepFront");
            yield return SetPower(weight, 0);
            yield return ClimbStep(true);
            Check(tide.position.y < W("WP_StepTop").y - 0.8f, "Feather Tide cannot jump onto the step either");
            yield return SetPower(weight, 1);
            yield return Route(tide, "WP_VentFront");

            yield return Walk(ember, "WP_StepFront");
            yield return SetPower(height, 2);
            yield return ClimbStep(false);
            Check(ember.position.y > W("WP_StepTop").y - 0.3f, "Giant Ember jumps onto the step");
            yield return Route(ember, "WP_SummitStep", "WP_WindSwitch");
            Check(lastReached && ember.position.y > W("WP_WindSwitch").y - 0.4f, "Giant Ember reaches the wind switch on the summit");
            yield return Wait(0.6f);
            Check(updraft.activeSelf, "Wind switch wakes the updraft");
            yield return Wait(3.6f);   // the wake-up show: gust down the wisps, vent burst, tubes rise

            yield return Walk(tide, "WP_Vent", 4f);
            yield return Wait(1.0f);
            Check(tide.position.y < 1.0f + level.position.y, "Normal Tide is not lifted by the updraft");
            yield return Walk(tide, "WP_VentFront", 4f);
            yield return SetPower(weight, 0);
            yield return Walk(tide, "WP_Vent", 4f, 0.4f);
            float peak = tide.position.y;
            for (float t = 0; t < 4f; t += Time.fixedDeltaTime)
            {
                Stop(tide);
                peak = Mathf.Max(peak, tide.position.y);
                yield return new WaitForFixedUpdate();
            }
            Check(peak > W("WP_SummitVent").y + 1.4f, $"Feather Tide rides the updraft (peak {peak - level.position.y:0.0} m)");
            yield return Walk(tide, "WP_SummitVent", 8f);
            yield return Wait(1.5f);
            Check(Near(tide, "WP_SummitVent", 1.4f) && tide.position.y > W("WP_SummitVent").y - 0.4f, "Tide drifts onto the summit");
            yield return SetPower(weight, 1);

            // ---- 3b. mushroom seesaw across the gap (slam must be 4x the flyer's weight)
            var seesaw = level.GetComponentInChildren<MushroomSeesaw>();
            Check(seesaw != null, "The mushroom seesaw stands on the summit");
            yield return Walk(ember, "WP_SeesawLane");
            yield return Walk(ember, "WP_CourtLanding", 5f);
            Check(!Near(ember, "WP_CourtLanding", 2.5f), "Nobody can walk across the gap to the court");

            // round 1, too heavy a flyer: Normal Tide on the low end, Giant Ember lands on the high end
            yield return Route(tide, "WP_SeesawLane", "WP_SeesawLaneFront", "WP_SeesawLaunch");
            Check(lastReached, "Tide walks onto the low launch end of the seesaw");
            yield return Slam(ember);
            yield return Wait(1.6f);
            Check(seesaw.WeakHops > 0 && !Near(tide, "WP_CourtLanding", 3f), $"Giant Ember (2) cannot fling Normal Tide (1): a boing hop back onto the plank (slam {seesaw.LastSlam:0.0})");
            yield return Walk(ember, "WP_SeesawRun");

            // round 1, right: Feather Tide flies
            yield return SetPower(weight, 0);
            yield return Walk(tide, "WP_SeesawLaunch");
            yield return Slam(ember);
            yield return Wait(2.8f);
            Check(Near(tide, "WP_CourtLanding", 1.8f) && tide.position.y > W("WP_CourtLanding").y - 0.4f,
                $"Giant Ember lands on the high end and Feather Tide flies across to the court (launches {seesaw.Launches})");
            yield return SetPower(weight, 1);
            yield return Walk(ember, "WP_SeesawRun");

            // round 2 from the court: the bell mushroom yanks the vine
            yield return SetPower(height, 1);
            yield return Route(ember, "WP_SeesawLane", "WP_SeesawLaneFront", "WP_SeesawLaunch");
            Check(lastReached, "Ember walks onto the low launch end");
            yield return Route(tide, "WP_BellFront", "WP_Bell");
            yield return Wait(1.6f);
            Check(!Near(ember, "WP_CourtLanding", 3f), "Normal Tide on the bell mushroom cannot fling Normal Ember");
            yield return SetPower(weight, 2);
            yield return Wait(1.6f);
            Check(!Near(ember, "WP_CourtLanding", 3f), "Turning Heavy on the bell (3) still cannot fling Normal Ember (1)");
            yield return Walk(tide, "WP_BellFront");
            yield return SetPower(height, 0);
            yield return Walk(ember, "WP_SeesawLaunch");
            yield return Walk(tide, "WP_Bell");
            yield return Wait(2.8f);
            Check(Near(ember, "WP_CourtLanding", 1.8f) && ember.position.y > W("WP_CourtLanding").y - 0.4f,
                "Heavy Tide steps on the bell mushroom and flings Tiny Ember across");
            yield return SetPower(weight, 1);
            yield return SetPower(height, 2);

            // ---- 4. Team Arch two-key lock
            yield return Route(ember, "WP_CourtMid");
            Check(lastReached, "Giant Ember walks from the landing pad to the waygate court");
            yield return Route(tide, "WP_CourtMid");
            Check(lastReached, "Tide walks to the waygate court");
            yield return Walk(ember, "WP_ArchBack", 5f);
            Check(!Near(ember, "WP_ArchBack", 1.0f), "Leaf barrier blocks the arch");

            yield return Route(ember, "WP_ArchFront", "WP_TideSeat");
            yield return Wait(1.0f);
            Check(field.position.y > fieldUp - 0.3f, "Giant Ember alone on the blue seat (weight 2) keeps the barrier up");
            yield return Route(ember, "WP_ArchFront", "WP_EmberSeat");
            yield return Route(tide, "WP_ArchFront", "WP_TideSeat");
            yield return Wait(1.0f);
            Check(field.position.y > fieldUp - 0.3f, "Normal Tide + Giant Ember is not enough");
            yield return SetPower(weight, 2);
            yield return Wait(2.0f);
            Check(barrier.IsOn && field.position.y < fieldUp - 2.5f, "Heavy Tide + Giant Ember together drop the barrier");
            yield return SetPower(weight, 1);
            yield return SetPower(height, 1);
            yield return Route(tide, "WP_ArchFront");
            yield return Wait(1.0f);
            Check(field.position.y < fieldUp - 2.5f, "Barrier stays down after both step off (latched)");

            // ---- the waygate
            yield return Route(ember, "WP_ArchFront", "WP_ArchBack", "WP_IsletLanding", "WP_Portal");
            Check(lastReached, "Ember crosses the extending bridge to the portal islet");
            Check(!GameHUD.Instance.IsCompleted, "One player alone does not finish the stage");
            // the complete panel pauses the game (timeScale 0), so this last leg waits in real time
            foreach (var wp in new[] { "WP_ArchBack", "WP_IsletLanding", "WP_Portal" })
            {
                float until = Time.realtimeSinceStartup + 14f;
                while (Time.realtimeSinceStartup < until && !GameHUD.Instance.IsCompleted && Flat(tide.position, W(wp)) > 0.5f)
                {
                    Steer(tide, W(wp));
                    yield return null;
                }
                if (GameHUD.Instance.IsCompleted) break;
            }
            Stop(tide);
            float end = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < end && !GameHUD.Instance.IsCompleted) yield return null;
            Check(GameHUD.Instance.IsCompleted, "Both players in the green waygate complete the stage");
            Check(Time.timeScale == 0f, "Stage complete panel pauses the game");
        }

        /// <summary>Runs up behind the seesaw and jumps onto its high end (a slam).</summary>
        protected IEnumerator Slam(Rigidbody who)
        {
            yield return Walk(who, "WP_SeesawRun");
            Vector3 end = W("WP_SeesawSlam");
            bool jumped = false;
            for (float t = 0; t < 3f; t += Time.fixedDeltaTime)
            {
                if (Flat(who.position, end) > 0.25f) Steer(who, end, 0.7f); else Stop(who);
                if (!jumped && Flat(who.position, end) < 2.0f)
                {
                    who.GetComponent<CanJump>().RequestJump();
                    jumped = true;
                }
                yield return new WaitForFixedUpdate();
            }
            Stop(who);
            yield return Wait(0.4f);
        }

        /// <summary>Runs at the step and jumps (Ember or Tide) at the face.</summary>
        protected IEnumerator ClimbStep(bool useTide)
        {
            var who = useTide ? tide : ember;
            Vector3 top = W("WP_StepTop");
            bool jumped = false;
            for (float t = 0; t < 3.5f; t += Time.fixedDeltaTime)
            {
                Steer(who, top);
                if (!jumped && Flat(who.position, top) < 1.9f)
                {
                    who.GetComponent<CanJump>().RequestJump();
                    jumped = true;
                }
                yield return new WaitForFixedUpdate();
            }
            Stop(who);
            yield return Wait(0.5f);
        }
    }
}
