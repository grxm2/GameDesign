using System.Collections;
using UnityEngine;

namespace SkyIsle.Testing
{
    /// <summary>
    /// Stage 2 alternate lift route: Heavy Tide is the counterweight and sends Ember up the seesaw lift.
    /// Ember must be allowed onto the terrace, call the sunstone stair from the switch, and Tide must then
    /// walk up the stair. Written for the bug where RuinsPassage returned Ember to the entry after this ride.
    /// </summary>
    public class RuinsV2HeavyLiftPlaytest : ForestV2Playtest
    {
        protected override IEnumerator Run()
        {
            var lift = Object.FindFirstObjectByType<CounterweightLift>();
            var stair = Find<SunstoneStair>("Puzzle/Sunstone stair");
            var stairLink = stair.GetComponent<PuzzleLink>();
            var passage = Find<RuinsPassage>("Puzzle/Ruins passage");
            float up = W("WP_TerraceA").y;

            // this test is about the lift: skip the sunken courtyard and start on the entry island
            yield return Teleport(ember, "WP_EntryStart", new Vector3(-0.8f, 0f, 0f));
            yield return Teleport(tide, "WP_EntryStart", new Vector3(0.8f, 0f, 0f));

            // ---- Heavy Tide sends Normal Ember up
            yield return Route(ember, "WP_LiftFront", "WP_LiftA");
            yield return Route(tide, "WP_LiftFront", "WP_LiftB");
            Check(Near(ember, "WP_LiftA", 0.9f) && Near(tide, "WP_LiftB", 0.9f), "Both players stand on the two lift platforms");

            yield return SetPower(weight, 2);
            yield return Wait(3.5f);
            Check(passage.EmberDocked && !passage.TideDocked, "Heavy Tide (3) sending Normal Ember (1) up counts as a lift dock for Ember");
            Check(ember.position.y > up - 0.6f && Near(ember, "WP_LiftA", 1.2f),
                $"Ember rides to the terrace and is not sent back (Ember at {Local(ember.position)})");

            yield return Walk(ember, "WP_TerraceA");
            Check(lastReached && ember.position.y > up - 0.5f, "Ember steps off the lift onto the terrace and stays there");
            Check(tide.GetComponent<CapsuleCollider>().bounds.min.y < up - 2f, "Tide is still below: the lift never carries both up");

            // ---- Tide leaves the lift; the stair is still closed for her
            yield return SetPower(weight, 1);
            yield return Walk(tide, "WP_LiftFront");
            Check(lastReached, "Tide walks off the lowered lift along the hinged tread");
            yield return Route(tide, "WP_RampFront");
            Check(lastReached, "Tide walks to the sunstone approach");
            Check(!stairLink.IsOn && !stair.IsWalkable, "The sunstone stair stays closed until someone uses the switch");

            // ---- Ember calls the stair, Tide climbs it
            yield return Route(ember, "WP_TerraceMid", "WP_RampSwitch");
            yield return Wait(2.7f);
            Check(stairLink.IsOn && stair.IsWalkable, "Ember's switch assembles a solid sunstone stair");
            if (!stairLink.IsOn)
            {
                var plate = stairLink.sensors.Length > 0 ? stairLink.sensors[0] as WeightPlate : null;
                var zone = plate ? plate.GetComponent<WeightZone>() : null;
                var box = zone ? zone.GetComponent<Collider>().bounds : default;
                Note($"Switch debug: Ember at {Local(ember.position)}, zone centre {Local(box.center)} size {box.size}, " +
                     $"occupants {(zone ? zone.Occupants.Count : -1)}, plate active {(plate && plate.Active)}, " +
                     $"zone enabled {(zone && zone.isActiveAndEnabled)}, WP {Local(W("WP_RampSwitch"))}");
            }

            yield return Walk(tide, "WP_SunstoneMid", 6f, 0.16f);
            Check(lastReached && tide.position.y >= W("WP_SunstoneMid").y - 0.55f, "Normal Tide walks onto the sunstone");
            yield return Walk(tide, "WP_TerraceRamp", 6f);
            yield return Wait(0.5f);
            Check(lastReached && tide.position.y > up - 0.4f && Near(tide, "WP_TerraceRamp", 1.2f),
                $"Tide walks up the stair to Ember and is not sent back (Tide at {Local(tide.position)})");
            Check(ember.position.y > up - 0.5f, "Ember is still on the terrace after Tide arrives");
        }
    }
}
