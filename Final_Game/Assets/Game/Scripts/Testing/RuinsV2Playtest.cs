using System.Collections;
using UnityEngine;

namespace SkyIsle.Testing
{
    /// <summary>
    /// Plays Stage 2 (Ruins layout V2) as two co-op players with real physics, using the helpers of
    /// <see cref="ForestV2Playtest"/>: seesaw lift, rising step, Tiny-only lens vault, sky-glass for Feather,
    /// Heavy plate holding the golden barrier, and the two-player waygate.
    /// </summary>
    public class RuinsV2Playtest : ForestV2Playtest
    {
        /// <summary>Runs at a target and requests one jump when close.</summary>
        IEnumerator Jump(Rigidbody who, string wp, float jumpAt = 1.9f, float time = 3.2f)
        {
            Vector3 target = W(wp);
            bool jumped = false;
            for (float t = 0; t < time; t += Time.fixedDeltaTime)
            {
                Steer(who, target);
                if (!jumped && Flat(who.position, target) < jumpAt) { who.GetComponent<CanJump>().RequestJump(); jumped = true; }
                yield return new WaitForFixedUpdate();
            }
            Stop(who);
            yield return Wait(0.5f);
        }

        protected override IEnumerator Run()
        {
            var lift = Object.FindFirstObjectByType<CounterweightLift>();
            var rampLink = level.Find("Puzzle/Stone step (rises)").GetComponent<PuzzleLink>();
            var ramp = rampLink.transform;
            float rampDown = ramp.position.y;
            var glass = level.Find("Puzzle/SkyGlass").gameObject;
            var beam = level.Find("Environment/Props/Lens beam").gameObject;
            var barrier = Find<PuzzleLink>("Puzzle/Barrier");
            var field = barrier.movers[0];
            float fieldUp = field.position.y;
            float up = W("WP_TerraceA").y;

            Check(!glass.activeSelf && !beam.activeSelf, "Glass bridge and lens beam start dark");
            Check(!rampLink.IsOn, "The stone step starts buried");

            // ---- 1. the seesaw lift
            yield return Route(ember, "WP_LiftFront", "WP_LiftA");
            yield return Route(tide, "WP_LiftFront", "WP_LiftB");
            Check(Near(ember, "WP_LiftA", 0.9f) && Near(tide, "WP_LiftB", 0.9f), "Both players stand on the two lift platforms");
            float aY = lift.platformA.position.y, bY = lift.platformB.position.y;
            yield return Wait(1.5f);
            Check(Mathf.Abs(lift.platformA.position.y - aY) < 0.1f && Mathf.Abs(lift.platformB.position.y - bY) < 0.1f,
                "Equal weights (Normal + Normal) leave the lift still");
            yield return SetPower(height, 2);
            yield return SetPower(weight, 0);
            yield return Wait(3.0f);
            Check(tide.position.y > up - 0.6f, $"Giant Ember (2) lifts Feather Tide (0.1) to the terrace (Tide at {tide.position.y - level.position.y:0.0} m)");
            // Tide stays Feather until she is off the platform (turning Normal on it would lower the lift again)
            yield return Route(tide, "WP_TerraceB");
            Check(lastReached && tide.position.y > up - 0.5f, "Tide steps off the lift onto the terrace");
            yield return SetPower(weight, 1);
            Check(ember.position.y < 1.0f, "Ember is still below: the lift never carries both up");

            // ---- the rising step
            yield return Route(ember, "WP_LiftFront", "WP_RampFront");
            Check(lastReached, "Giant Ember walks to the buried step under the cliff");
            yield return Jump(ember, "WP_TerraceRamp");
            Check(ember.position.y < up - 1.5f, "Without the step even a Giant cannot jump the 3.6 m cliff");
            yield return Walk(ember, "WP_RampFront", 4f);
            yield return Route(tide, "WP_TerraceMid", "WP_RampSwitch");
            yield return Wait(2.0f);
            Check(rampLink.IsOn && ramp.position.y > rampDown + 0.8f, "Tide's switch raises the old step out of the sand");
            yield return Walk(ember, "WP_RampTop", 5f, 0.4f);
            Note($"Ember on the step at {Local(ember.position)}");
            yield return Jump(ember, "WP_TerraceRamp", 99f, 3.0f);
            Check(ember.position.y > up - 0.4f, "Giant Ember climbs step + cliff to the terrace");

            // ---- 2. the lens vault
            yield return SetPower(height, 1);
            yield return Route(ember, "WP_TerraceMid", "WP_VaultFront");
            Check(lastReached, "Ember reaches the lens vault");
            yield return Walk(ember, "WP_VaultIn", 4f);
            Check(!Near(ember, "WP_VaultIn", 1.0f), "Normal Ember cannot squeeze through the bent bars");
            yield return Walk(ember, "WP_VaultFront", 4f);
            yield return SetPower(height, 0);
            yield return Route(ember, "WP_VaultHole", "WP_VaultIn");
            Check(lastReached, "Tiny Ember crawls into the vault to the lens switch");
            yield return Wait(0.6f);
            Check(glass.activeSelf && beam.activeSelf, "The lens lights up and its beam raises the sky-glass bridge");
            yield return Route(ember, "WP_VaultHole", "WP_VaultFront");
            Check(lastReached, "Tiny Ember crawls back out");
            yield return SetPower(height, 1);

            // ---- 3. sky-glass and the golden barrier
            yield return Route(tide, "WP_TerraceMid", "WP_GlassStart");
            yield return SetPower(weight, 0);
            yield return Route(tide, "WP_GlassEnd");
            Check(lastReached && tide.position.y > up - 0.5f, "Feather Tide floats over the sky-glass to the sanctum");
            yield return SetPower(weight, 1);

            yield return Route(ember, "WP_TerraceMid", "WP_StoneStart");
            yield return Walk(ember, "WP_StoneEnd", 6f);
            Check(!Near(ember, "WP_StoneEnd", 1.0f), "The golden barrier stops Ember at the end of the stone bridge");
            yield return Route(tide, "WP_Plate");
            yield return Wait(1.0f);
            Check(field.position.y > fieldUp - 0.3f, "Normal Tide on the plate is too light for the barrier");
            yield return SetPower(weight, 2);
            yield return Wait(2.0f);
            Check(field.position.y < fieldUp - 2.5f, "Heavy Tide holds the barrier down");
            yield return Route(ember, "WP_StoneEnd");
            Check(lastReached, "Ember crosses the stone bridge into the sanctum");
            yield return SetPower(weight, 1);

            // ---- the waygate (the complete panel pauses time, so walk in real time)
            yield return Route(ember, "WP_Portal");
            Check(!GameHUD.Instance.IsCompleted, "One player alone does not finish the stage");
            float until = Time.realtimeSinceStartup + 16f;
            while (Time.realtimeSinceStartup < until && !GameHUD.Instance.IsCompleted)
            {
                Steer(tide, W("WP_Portal"));
                yield return null;
            }
            Stop(tide);
            Check(GameHUD.Instance.IsCompleted, "Both players in the golden waygate complete the stage");
        }
    }
}
