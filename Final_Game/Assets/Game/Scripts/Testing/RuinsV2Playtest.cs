using System.Collections;
using UnityEngine;

namespace SkyIsle.Testing
{
    /// <summary>
    /// Plays Stage 2 (Ruins layout V2) as two co-op players with real physics, using the helpers of
    /// <see cref="ForestV2Playtest"/>: seesaw lift, sunstone stair, Tiny-only lens vault, sky-glass for Feather,
    /// Heavy plate clearing the sandstorm and golden barrier, and the sun seed relay that opens the waygate.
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

        IEnumerator ObserveGlassStart(SkyGlassReveal reveal)
        {
            float deadline = Time.time + 10f;
            while (!reveal.gameObject.activeSelf && Time.time < deadline) yield return null;
            bool closed = reveal.gameObject.activeSelf && reveal.beam.activeSelf && !reveal.Ready;
            foreach (GameObject blocker in reveal.edgeBlockers) closed &= blocker && blocker.activeSelf;
            foreach (Collider collider in reveal.GetComponentsInChildren<Collider>()) closed &= !collider.enabled;
            Check(closed, "The lens fires first and the crossing stays locked while the original glass tiles assemble");
        }

        void PlaceInGlide(Rigidbody traveler, Vector3 at, float speed)
        {
            traveler.position = traveler.transform.position = level.TransformPoint(at);
            traveler.linearVelocity = level.forward * speed;
            traveler.GetComponent<CanJump>().ClearGround();
        }

        void CheckLowerDock(Rigidbody deck, Rigidbody rider, LiftBoardingRamp ramp, float restHeight, string side)
        {
            var platform = deck.GetComponent<BoxCollider>();
            var traveler = rider.GetComponent<CapsuleCollider>();
            bool intersectsIsland = false;
            foreach (var terrain in level.Find("Islands").GetComponentsInChildren<MeshCollider>())
            {
                intersectsIsland |= Physics.ComputePenetration(platform, deck.position, deck.rotation,
                    terrain, terrain.transform.position, terrain.transform.rotation, out _, out _);
            }
            float sunk = restHeight - deck.position.y;
            float feetGap = traveler.bounds.min.y - platform.bounds.max.y;
            float jointGap = ramp.board.TransformPoint(new Vector3(0f, 0.5f, 0.5f)).y - platform.bounds.max.y;
            Check(sunk >= 0.22f && !intersectsIsland, $"{side} deck settles visibly and clears the island ({sunk:0.00} m down)");
            Check(Mathf.Abs(feetGap) < 0.09f && Mathf.Abs(jointGap) < 0.045f,
                $"{side} rider stays on the planks and the hinged tread meets the lowered deck");
            if (Mathf.Abs(feetGap) >= 0.09f || Mathf.Abs(jointGap) >= 0.045f)
                Note($"{side} dock clearances: feet {feetGap:0.000} m, tread {jointGap:0.000} m.");
        }

        IEnumerator ObserveDescent(Rigidbody deck, Rigidbody rider, int tidePower, string side)
        {
            var plank = deck.GetComponent<BoxCollider>();
            var feet = rider.GetComponent<CapsuleCollider>();
            float minGap = float.MaxValue, maxGap = float.MinValue;
            weight.SetLevel(tidePower);
            for (float t = 0f; t < 0.72f; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                float gap = feet.bounds.min.y - plank.bounds.max.y;
                minGap = Mathf.Min(minGap, gap);
                maxGap = Mathf.Max(maxGap, gap);
            }
            Check(minGap >= -0.035f && maxGap <= 0.09f,
                $"{side} rider follows the deck throughout descent (foot gap {minGap:0.000} to {maxGap:0.000} m)");
        }

        protected override IEnumerator Run()
        {
            var lift = Object.FindFirstObjectByType<CounterweightLift>();
            var stair = Find<SunstoneStair>("Puzzle/Sunstone stair");
            var stairLink = stair.GetComponent<PuzzleLink>();
            var glass = level.Find("Puzzle/SkyGlass").gameObject;
            var glassReveal = glass.GetComponent<SkyGlassReveal>();
            var beam = level.Find("Environment/Props/Lens beam").gameObject;
            var barrier = Find<PuzzleLink>("Puzzle/Barrier");
            var sunrail = Find<SunsealWaygate>("Puzzle/Sunrail waygate");
            var passage = Find<RuinsPassage>("Puzzle/Ruins passage");
            var storm = Find<RuinsSandstorm>("Puzzle/Sandstorm");
            var ropeBridge = Find<VineBridgeGrow>("Puzzle/VineBridgeLink");
            var field = barrier.movers[0];
            float fieldUp = field.position.y;
            float up = W("WP_TerraceA").y;

            Check(!glass.activeSelf && !beam.activeSelf, "Glass bridge and lens beam start dark");
            Check(!stairLink.IsOn && !stair.IsWalkable, "Sunstone stays out of reach before Tide uses the switch");

            var footing = level.Find("Environment/Ruins/Lens vault sandstone footing");
            var terrain = level.Find("Islands/Isle_Hub_L").GetComponentInChildren<MeshCollider>();
            bool supported = true;
            foreach (float x in new[] { -0.46f, 0.46f })
                foreach (float z in new[] { -0.46f, 0.46f })
                {
                    Vector3 point = footing.TransformPoint(new Vector3(x, -0.5f, z));
                    supported &= terrain.Raycast(new Ray(point + Vector3.up * 1.2f, Vector3.down), out _, 1.23f);
                }
            Check(supported, "All four corners of the vault footing sit on the terrace");

            // ---- 0. sunken courtyard: quicksand cistern, sand piston, sand pump + geyser
            var cistern = level.GetComponentInChildren<SandCistern>();
            Check(cistern != null, "The quicksand cistern stands in the sunken courtyard");
            float entryY = W("WP_EntryStart").y, sandY = W("WP_Cistern").y;
            Check(ember.position.y < entryY - 2f && tide.position.y < entryY - 2f, "Both players start in the sunken courtyard below the entry");

            // walking along the pit's flagstone rim (the terrain collider is cut there) must feel like solid ground
            float rimLow = float.MaxValue, rimHigh = float.MinValue;
            foreach (var wp in new[] { "WP_CisternEdge", "WP_PitRimA", "WP_PitRimB" })
            {
                yield return Walk(ember, wp);
                rimLow = Mathf.Min(rimLow, ember.position.y); rimHigh = Mathf.Max(rimHigh, ember.position.y);
            }
            Check(rimHigh - rimLow < 0.35f && rimLow > W("WP_PitRimA").y + 0.2f,
                $"Walking along the pit's rim neither sinks nor floats (height {rimLow:0.00}..{rimHigh:0.00})");

            yield return Route(ember, "WP_PistonFront", "WP_Piston");
            Check(lastReached, "Ember walks onto the resting Sun Pillar");
            yield return Route(tide, "WP_CisternEdge", "WP_Cistern");
            yield return Wait(1f);
            Check(lastReached && Mathf.Abs(tide.position.y - 0.5f - sandY) < 0.3f && !cistern.PlatePressed,
                "Normal Tide walks straight onto the quicksand and stands on the crust");
            yield return SetPower(weight, 2);
            yield return Wait(2.5f);
            Check(cistern.PlatePressed, $"Heavy Tide sinks through the quicksand to the buried floor (at {Local(tide.position)})");
            Check((tide.position.y - 0.5f) + 1.55f > cistern.crust.bounds.max.y, "Sunk to the chest, Tide's head still pokes out of the sand");

            // a sunk Heavy can't walk away under the rim
            yield return Walk(tide, "WP_PitRimA", 2.0f);
            {
                Vector3 p = cistern.crust.transform.InverseTransformPoint(tide.position) - cistern.crust.center;
                float half = cistern.crust.size.x * 0.5f + 0.2f;
                Check(Mathf.Abs(p.x) < half && Mathf.Abs(p.z) < half && cistern.PlatePressed,
                    $"Buried Heavy Tide stays inside the pit (can't wander under the rim) (local {p.x:0.0}, {p.z:0.0})");
            }
            yield return Wait(2.6f);
            Check(cistern.PistonUp && ember.position.y > entryY + 0.2f, "The Sun Pillar lifts Ember up to the balcony on the entry island");
            yield return Route(ember, "WP_Ledge", "WP_LedgeIn");
            Check(lastReached && ember.position.y > entryY + 0.3f, "Ember steps off the piston onto the entry island");

            yield return Walk(ember, "WP_Pump");
            yield return Wait(1.2f);
            Check(cistern.Geysers == 0, "Normal Ember (1) is too light to work the sand pump");
            yield return SetPower(height, 2);   // growing on the pump stomps it
            yield return Wait(1.6f);
            Check(cistern.Geysers == 1 && cistern.Rides == 0 && tide.position.y < entryY - 2f, "A geyser while Tide is buried under the sand carries nobody");

            yield return SetPower(weight, 1);
            yield return Wait(2.5f);
            Check(tide.position.y - 0.5f > sandY - 0.2f && !cistern.PlatePressed, "No longer Heavy, Tide floats back up to the sand surface");
            yield return Walk(ember, "WP_PumpFront");
            Check(lastReached, "Ember steps off the sand pump");
            yield return Wait(1.0f);
            yield return Walk(ember, "WP_Pump");
            yield return Wait(1.8f);
            Check(cistern.Burbles > 0 && tide.position.y < entryY - 1f,
                $"The geyser only bobs Normal Tide (too heavy to ride it) [geysers {cistern.Geysers}, pump weight {cistern.pump.TotalWeight:0.0}, Ember at {Local(ember.position)}, Tide at {Local(tide.position)}]");

            yield return Walk(ember, "WP_PumpFront");
            yield return SetPower(weight, 0);
            yield return Wait(1.6f);
            yield return Walk(ember, "WP_Pump");
            yield return Wait(3.4f);
            Check(Near(tide, "WP_GeyserLanding", 1.8f) && tide.position.y > entryY - 0.4f,
                $"Giant Ember stomps the pump and the geyser flings Feather Tide onto the entry island (rides {cistern.Rides}, geysers {cistern.Geysers}, Tide at {Local(tide.position)})");
            yield return SetPower(weight, 1);
            yield return SetPower(height, 1);
            yield return Walk(ember, "WP_PumpFront");

            // ---- 1. the seesaw lift
            yield return SetPower(weight, 0);
            PlaceInGlide(tide, level.InverseTransformPoint(W("WP_TerraceB")) + Vector3.up * 1.25f, 5f);
            yield return Wait(0.3f);
            Check(!passage.TideDocked && tide.position.y < up - 1f,
                "A Feather landing above the first cliff is sent back until the co-op lift docks");
            yield return SetPower(weight, 1);

            yield return Route(ember, "WP_LiftFront", "WP_LiftA");
            yield return Route(tide, "WP_LiftFront", "WP_LiftB");
            Check(Near(ember, "WP_LiftA", 0.9f) && Near(tide, "WP_LiftB", 0.9f), "Both players stand on the two lift platforms");
            float aY = lift.platformA.position.y, bY = lift.platformB.position.y;
            yield return Wait(1.5f);
            Check(Mathf.Abs(lift.platformA.position.y - aY) < 0.1f && Mathf.Abs(lift.platformB.position.y - bY) < 0.1f,
                "Equal weights (Normal + Normal) leave the lift still");

            yield return ObserveDescent(lift.platformB, tide, 2, "Right");
            CheckLowerDock(lift.platformB, tide, lift.boardingB, bY, "Right");
            yield return SetPower(weight, 1);
            yield return Wait(1.1f);
            Check(Mathf.Abs(lift.platformA.position.y - aY) < 0.08f && Mathf.Abs(lift.platformB.position.y - bY) < 0.08f,
                "Both decks return to the boarding dock when their loads balance again");

            yield return SetPower(height, 2);
            yield return ObserveDescent(lift.platformA, ember, 0, "Left");
            yield return Wait(2.9f);
            Check(passage.TideDocked && tide.position.y > up - 0.6f,
                $"Giant Ember (2) lifts Feather Tide (0.1) to the terrace (Tide at {tide.position.y - level.position.y:0.0} m)");
            CheckLowerDock(lift.platformA, ember, lift.boardingA, aY, "Left");
            // Tide stays Feather until she is off the platform (turning Normal on it would lower the lift again)
            yield return Route(tide, "WP_TerraceB");
            Check(lastReached && tide.position.y > up - 0.5f, "Tide steps off the lift onto the terrace");
            yield return SetPower(weight, 1);
            Check(ember.GetComponent<CapsuleCollider>().bounds.min.y < up - 2f,
                "Ember is still below: the lift never carries both up");

            // ---- the sunstone stair
            yield return Walk(ember, "WP_LiftFront");
            Check(lastReached, "Giant Ember walks off the lowered lift along the hinged tread");
            yield return Route(ember, "WP_RampFront");
            Check(lastReached, "Giant Ember walks to the sunstone approach");
            yield return Jump(ember, "WP_TerraceRamp", 99f);
            Check(ember.position.y < up - 1.5f, "Before the reveal, Giant Ember cannot jump to the terrace");
            yield return Walk(ember, "WP_RampFront", 4f);
            yield return Route(tide, "WP_TerraceMid", "WP_RampSwitch");
            yield return Wait(2.7f);
            Check(stairLink.IsOn && stair.IsWalkable, "Tide's switch assembles a solid sunstone stair");
            yield return Walk(ember, "WP_SunstoneMid", 6f, 0.16f);
            Check(lastReached && ember.position.y >= W("WP_SunstoneMid").y - 0.55f, "Giant Ember walks onto the sunstone");
            var jump = ember.GetComponent<CanJump>();
            yield return Wait(0.25f);
            bool wasGrounded = jump.TryGetGroundNormal(out _);
            float standingY = ember.position.y;
            jump.RequestJump();
            yield return Wait(0.24f);
            float jumpRise = ember.position.y - standingY;
            // Wait for the physics contact instead of estimating Giant Ember's airtime.
            float deadline = Time.time + 2.2f;
            while (!jump.TryGetGroundNormal(out _) && Time.time < deadline)
                yield return new WaitForFixedUpdate();
            bool landed = jump.TryGetGroundNormal(out _);
            float landingOffset = ember.position.y - standingY;
            bool jumpPassed = wasGrounded && jumpRise > 0.5f && Mathf.Abs(landingOffset) < 0.25f && landed;
            Check(jumpPassed,
                "Giant Ember can jump and land back on the sunstone");
            if (!jumpPassed) Note($"Sunstone jump: supported initially {wasGrounded}, rise {jumpRise:0.00} m, landing offset {landingOffset:0.00} m, supported on landing {landed}.");
            yield return Walk(ember, "WP_TerraceRamp", 6f);
            Check(lastReached && ember.position.y > up - 0.4f, "Giant Ember walks all the way up to Tide");

            // ---- 2. the lens vault
            yield return Route(tide, "WP_TerraceMid", "WP_GlassApproach", "WP_GlassStart");
            yield return SetPower(weight, 0);
            yield return Jump(tide, "WP_GlassEnd", 99f);
            Check(!passage.TideAcross && !Near(tide, "WP_GlassEnd", 1f) && !glass.activeSelf,
                "Feather Tide jumping at the gap cannot cross before Tiny Ember fires the lens");
            yield return Route(tide, "WP_GlassStart", "WP_GlassApproach", "WP_TerraceMid");
            yield return SetPower(weight, 1);

            yield return SetPower(height, 1);
            yield return Route(ember, "WP_TerraceMid", "WP_VaultFront");
            Check(lastReached, "Ember reaches the lens vault");
            yield return Walk(ember, "WP_VaultIn", 4f);
            Check(!Near(ember, "WP_VaultIn", 1.0f), "Normal Ember cannot squeeze through the bent bars");
            yield return Walk(ember, "WP_VaultFront", 4f);
            yield return SetPower(height, 0);
            StartCoroutine(ObserveGlassStart(glassReveal));
            yield return Route(ember, "WP_VaultHole", "WP_VaultIn");
            Check(lastReached, "Tiny Ember crawls into the vault to the lens switch");
            float revealDeadline = Time.time + 2.5f;
            while (!glassReveal.Ready && Time.time < revealDeadline) yield return null;
            Check(glassReveal.Ready && beam.activeSelf, "All sky-glass tiles settle before the banks open");
            yield return Route(ember, "WP_VaultHole", "WP_VaultFront");
            Check(lastReached, "Tiny Ember crawls back out");
            yield return SetPower(height, 1);

            // ---- 3. sky-glass and the sandstorm
            yield return Route(ember, "WP_TerraceMid", "WP_StoneStart");
            yield return SetPower(height, 2);
            yield return Jump(ember, "WP_StoneEnd", 99f);
            Check(storm.Blowing && !passage.EmberAcross && !Near(ember, "WP_StoneEnd", 1f),
                "Giant Ember cannot jump past the sandstorm or the golden barrier");
            yield return SetPower(height, 1);

            yield return Route(tide, "WP_TerraceMid", "WP_GlassApproach", "WP_GlassStart");
            yield return SetPower(weight, 0);
            // Recreate an airborne arrival above the rim, lateral to both legal crossings.
            PlaceInGlide(tide, new Vector3(8f, passage.terraceHeight + 2.1f, passage.channelMid + 0.35f), weight.SpeedMultiplier * 5f);
            yield return Wait(0.2f);
            Check(!passage.TideAcross && Near(tide, "WP_GlassStart", 1f),
                "An airborne Feather outside both bridge lanes is returned to the sky-glass bank");

            yield return Route(tide, "WP_GlassEnd");
            Check(lastReached && tide.position.y > up - 0.5f && passage.TideAcross,
                "Feather Tide floats over the sky-glass to the sanctum");
            if (!passage.TideAcross) Note($"Sky-glass crossing ended at {Local(tide.position)} with {weight.LevelName} Tide.");
            yield return SetPower(weight, 1);

            yield return Walk(ember, "WP_StoneEnd", 6f);
            Check(!passage.EmberAcross && !Near(ember, "WP_StoneEnd", 1.0f), "The storm stops Normal Ember from walking across");
            yield return Route(tide, "WP_Plate");
            yield return Wait(1.0f);
            Check(storm.Blowing && field.position.y > fieldUp - 0.3f, "Normal Tide on the plate is too light to clear the storm");
            yield return SetPower(weight, 2);
            yield return Wait(2.0f);
            Check(!storm.Blowing && field.position.y < fieldUp - 2.5f, "Heavy Tide clears the storm and lowers the golden barrier");
            yield return SetPower(weight, 1);
            Check(!storm.Blowing && barrier.IsOn, "The storm and barrier stay clear after Tide leaves Heavy form");
            yield return Wait(3.0f);
            Check(ropeBridge && ropeBridge.IsGrown && ropeBridge.gapBlockers.Length == 2
                && !ropeBridge.gapBlockers[0].activeSelf && !ropeBridge.gapBlockers[1].activeSelf,
                "The rope bridge finishes growing and both entrances open after Tide leaves Heavy form");
            yield return Route(ember, "WP_StoneEnd");
            Check(lastReached && passage.EmberAcross, "Ember crosses the grown rope bridge into the sanctum");

            // ---- 4. the sun seed relay
            Check(!sunrail.IsOpen && !sunrail.portalSurface.gameObject.activeSelf, "The golden waygate begins dormant");
            yield return Route(ember, "WP_Portal");
            yield return Route(tide, "WP_Portal");
            Check(Near(ember, "WP_Portal", 0.6f) && Near(tide, "WP_Portal", 0.6f) && !GameHUD.Instance.IsCompleted,
                "Even both travelers inside the dormant arch cannot clear the stage");

            float deckRest = sunrail.deck.position.y;
            yield return Route(tide, "WP_WaygateFront", "WP_SeedRelease");
            yield return Route(tide, "WP_WaygateFront");
            float junctionDeadline = Time.time + 7f;   // the seed now really rolls: cradle, tip, ramp, settle
            while (!sunrail.IsWaitingAtJunction && Time.time < junctionDeadline) yield return null;
            Check(weight.level == 1 && sunrail.Released && sunrail.deck.position.y < deckRest - 0.7f,
                "Normal Tide releases the sun seed by walking past the blue marker, and can leave immediately");
            Vector3 parkedSeed = sunrail.seed.position;
            yield return Wait(1.6f);
            Check(sunrail.IsWaitingAtJunction && !sunrail.GuideReady && !sunrail.IsOpen
                && (sunrail.seed.position - parkedSeed).sqrMagnitude < 0.001f,
                "The sun seed waits safely at the junction for Ember with no timing window");

            yield return Route(ember, "WP_WaygateFront", "WP_RailLever");
            float seedDeadline = Time.time + 5f;
            while (!sunrail.IsRevealing && Time.time < seedDeadline) yield return null;
            Check(height.level == 1 && sunrail.GuideReady && sunrail.IsRevealing
                && !sunrail.IsOpen && !sunrail.portalSurface.gameObject.activeSelf,
                "Normal Ember turns the rail and the rolling seed reaches the still-locked waygate");
            float gateDeadline = Time.time + 2f;
            while (!sunrail.IsOpen && Time.time < gateDeadline) yield return null;
            Check(sunrail.IsOpen && sunrail.portalSurface.gameObject.activeSelf && !sunrail.IsRevealing,
                "The golden waygate opens after the seed lights the arch");

            // The complete panel pauses time, so walk in real time when the second traveler enters.
            yield return Route(ember, "WP_WaygateFront", "WP_Portal");
            Check(!GameHUD.Instance.IsCompleted, "One player alone does not finish the stage");
            float until = Time.realtimeSinceStartup + 16f;
            while (Time.realtimeSinceStartup < until && !GameHUD.Instance.IsCompleted)
            {
                Steer(tide, W("WP_Portal"));
                yield return null;
            }
            Stop(tide);
            Check(GameHUD.Instance.IsCompleted, "Both players in the golden waygate complete the stage");
            if (!GameHUD.Instance.IsCompleted) Note($"Waygate positions: Ember {Local(ember.position)}, Tide {Local(tide.position)}.");
        }
    }
}
