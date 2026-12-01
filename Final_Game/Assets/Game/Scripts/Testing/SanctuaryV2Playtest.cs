using System.Collections;
using UnityEngine;

namespace SkyIsle.Testing
{
    /// <summary>
    /// Plays Stage 3 (Crystal Sanctuary layout V2) as two co-op players with real physics, using the helpers of
    /// <see cref="ForestV2Playtest"/>: wind causeway (Heavy only, plate calms it), crystal garden (Tiny in, Giant up
    /// the ledge), updraft to the floating crystal (Feather), the two-seal double gate, and plate + bell at the altar.
    /// </summary>
    public class SanctuaryV2Playtest : ForestV2Playtest
    {
        IEnumerator Jump(Rigidbody who, string wp, float jumpAt, float time)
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

        IEnumerator WaitRespawn(Rigidbody who)
        {
            for (float t = 0; t < 8f; t += Time.fixedDeltaTime)
            {
                if (who.position.y > level.position.y - 0.5f && who.linearVelocity.magnitude < 0.5f && Flat(who.position, W("WP_CauseEnd")) > 3f) break;
                Stop(who);
                yield return new WaitForFixedUpdate();
            }
            yield return Wait(0.5f);
        }

        protected override IEnumerator Run()
        {
            var gate = level.Find("Puzzle/Gate").GetComponent<GateDoor>();
            var wind = level.Find("Puzzle/WindStream").gameObject;
            var calm = level.Find("Puzzle/WindStream_Calm").gameObject;
            var updraft = level.Find("Puzzle/Updraft").gameObject;
            var purple = level.Find("Puzzle/Crystal_RuneCrystal_Purple");
            var blue = level.Find("Puzzle/Crystal_RuneCrystal_Blue");
            var barrier = Find<PuzzleLink>("Puzzle/Barrier");
            var field = barrier.movers[0];
            float fieldUp = field.position.y;

            Check(wind.activeSelf && !calm.activeSelf, "The gale blows across the causeway at the start");
            Check(!updraft.activeSelf, "The updraft starts asleep");
            Check(gate && gate.Angle < 3f, "The sanctum doors start shut");

            // ---- 1. the wind causeway
            yield return SetPower(height, 2);
            yield return Route(ember, "WP_CauseStart");
            Vector3 upwind = level.TransformDirection(Vector3.left) * 3.5f;   // the wind blows towards level +x
            Vector3 end = W("WP_CauseEnd");
            bool crossed = false;
            for (float t = 0; t < 7f; t += Time.fixedDeltaTime)
            {
                Steer(ember, end + upwind, 1f);
                if (Flat(ember.position, end) < 1.2f && ember.position.y > level.position.y - 0.4f) { crossed = true; break; }
                yield return new WaitForFixedUpdate();
            }
            Stop(ember);
            Check(!crossed, "Even a Giant angling into the gale cannot cross the causeway");
            yield return WaitRespawn(ember);
            yield return SetPower(height, 1);

            yield return Route(tide, "WP_CauseStart");
            yield return SetPower(weight, 2);
            yield return Route(tide, "WP_CauseEnd");
            Check(lastReached && tide.position.y > level.position.y - 0.4f, "Heavy Tide walks straight through the gale");
            yield return Route(tide, "WP_WindPlate");
            yield return Wait(1.0f);
            Check(!wind.activeSelf && calm.activeSelf, "Heavy Tide on the plate calms the wind");
            yield return Route(ember, "WP_CauseStart", "WP_CauseEnd");
            Check(lastReached && ember.position.y > level.position.y - 0.4f, "Ember crosses the calm causeway");
            yield return SetPower(weight, 1);
            yield return Route(tide, "WP_HubMid");
            yield return Wait(0.6f);
            Check(wind.activeSelf, "The gale returns once Tide steps off");

            // ---- 2. the crystal garden
            yield return Route(ember, "WP_HubMid", "WP_GardenFront");
            Check(lastReached, "Ember reaches the crystal garden");
            yield return Walk(ember, "WP_GardenIn", 4f);
            Check(!Near(ember, "WP_GardenIn", 1.0f), "Normal Ember cannot squeeze through the bent bars");
            yield return Walk(ember, "WP_GardenFront", 4f);
            yield return SetPower(height, 0);
            yield return Route(ember, "WP_GardenHole", "WP_GardenIn");
            Check(lastReached, "Tiny Ember crawls into the garden to the switch");
            yield return Wait(0.6f);
            Check(updraft.activeSelf, "The garden switch wakes the updraft outside");
            yield return Route(ember, "WP_LedgeFront");
            yield return SetPower(height, 1);
            yield return Jump(ember, "WP_LedgeTop", 2.5f, 3f);
            Check(purple != null, "Normal Ember cannot jump onto the 2.4 m ledge");
            yield return Walk(ember, "WP_LedgeFront", 4f);
            yield return SetPower(height, 2);
            Check(height.level == 2, "There is room to grow into a Giant inside the garden");
            yield return Jump(ember, "WP_LedgeTop", 2.5f, 3f);
            yield return Wait(0.4f);
            Check(purple == null, "Giant Ember climbs the ledge and takes the purple crystal");
            yield return SetPower(height, 0);
            yield return Route(ember, "WP_LedgeFront", "WP_GardenIn", "WP_GardenHole", "WP_GardenFront");
            Check(lastReached, "Tiny Ember crawls back out of the garden");
            yield return SetPower(height, 1);
            Check(gate.Angle < 3f, "One seal gone, the doors still stay shut");

            // ---- the updraft and the floating crystal
            yield return Route(tide, "WP_VentFront");
            yield return SetPower(weight, 0);
            yield return Walk(tide, "WP_Vent", 4f, 0.4f);
            float peak = tide.position.y;
            for (float t = 0; t < 4f; t += Time.fixedDeltaTime) { Stop(tide); peak = Mathf.Max(peak, tide.position.y); yield return new WaitForFixedUpdate(); }
            Check(peak > W("WP_Rock").y, $"Feather Tide rides the updraft above the floating rock (peak {peak - level.position.y:0.0} m)");
            yield return Walk(tide, "WP_Rock", 8f, 0.6f);
            yield return Wait(1.0f);
            Check(blue == null, "Tide drifts onto the floating rock and takes the blue crystal");
            yield return Wait(2.5f);
            Check(gate.Angle > 60f, "With both seals gone the sanctum doors swing open");
            yield return Walk(tide, "WP_GateFront", 10f);
            yield return SetPower(weight, 1);

            // ---- 3. the altar
            yield return Route(ember, "WP_GateFront", "WP_GateBack", "WP_AltarLanding");
            Check(lastReached, "Ember crosses through the sanctum gate to the altar");
            yield return Route(tide, "WP_GateFront", "WP_GateBack", "WP_AltarLanding");
            Check(lastReached, "Tide follows to the altar");
            yield return Walk(ember, "WP_BarrierBack", 5f);
            Check(!Near(ember, "WP_BarrierBack", 1.0f), "The last barrier blocks the bridge to the waygate");
            yield return Route(ember, "WP_BellFront");
            yield return SetPower(height, 2);
            Check(height.level == 2, "Ember grows into a Giant in front of the bell");
            yield return Route(ember, "WP_Bell");
            yield return Wait(1.0f);
            Check(field.position.y > fieldUp - 0.3f, "Giant Ember under the bell alone is not enough");
            yield return Route(tide, "WP_Plate");
            yield return Wait(1.0f);
            Check(field.position.y > fieldUp - 0.3f, "Normal Tide on the plate is not enough");
            yield return SetPower(weight, 2);
            yield return Wait(2.0f);
            Check(barrier.IsOn && field.position.y < fieldUp - 2.5f, "Heavy plate AND Giant bell together drop the barrier");
            yield return SetPower(weight, 1);
            yield return SetPower(height, 1);
            yield return Route(tide, "WP_BarrierFront");
            Check(field.position.y < fieldUp - 2.5f, "The barrier stays down (latched)");

            // ---- the waygate (the complete panel pauses time, so walk in real time)
            yield return Route(ember, "WP_BarrierFront", "WP_BarrierBack", "WP_IsletLanding", "WP_Portal");
            Check(lastReached, "Ember crosses to the portal islet");
            Check(!GameHUD.Instance.IsCompleted, "One player alone does not finish the stage");
            foreach (var wp in new[] { "WP_BarrierBack", "WP_IsletLanding", "WP_Portal" })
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
            float waitEnd = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < waitEnd && !GameHUD.Instance.IsCompleted) yield return null;
            Check(GameHUD.Instance.IsCompleted, "Both players in the violet waygate complete the stage");
        }
    }
}
