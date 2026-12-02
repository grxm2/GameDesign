using UnityEngine;

namespace SkyIsle
{
    /// <summary>Enforces the two routes through Ancient Ruins, including airborne approaches.</summary>
    [DefaultExecutionOrder(30)]
    public sealed class RuinsPassage : MonoBehaviour
    {
        public CounterweightLift lift;
        public SunstoneStair stair;
        public WeightZone lensSwitch;
        public SkyGlassReveal glass;
        public PuzzleLink stormLatch;
        public VineBridgeGrow ropeBridge;
        public Transform entryReturn, glassReturn, stoneReturn;
        public float terraceHeight, terraceStart;
        public float channelMid, glassLanding, stoneLanding;

        /// <summary>Tide rode the seesaw lift up (the other player was the counterweight).</summary>
        public bool TideDocked { get; private set; }
        /// <summary>Ember rode the seesaw lift up (e.g. Heavy Tide as the counterweight).</summary>
        public bool EmberDocked { get; private set; }
        bool AnyDocked => TideDocked || EmberDocked;
        public bool TideAcross { get; private set; }
        public bool EmberAcross { get; private set; }

        const float LaneHalfWidth = 1.55f;
        PlayerAbility ember, tide;
        Rigidbody emberBody, tideBody;
        float lastHint;

        void FixedUpdate()
        {
            if (!ember)
            {
                var coop = GameHUD.Instance ? GameHUD.Instance.Coop : null;
                if (!coop || !coop.Height || !coop.Weight) return;
                ember = coop.Height;
                tide = coop.Weight;
                emberBody = ember.GetComponent<Rigidbody>();
                tideBody = tide.GetComponent<Rigidbody>();
            }

            // Either player may ride up: the lift's weight rule already stops both going up together.
            // Giant Ember can send Feather Tide up, or Heavy Tide can send Ember up.
            if (!AnyDocked)
            {
                TideDocked = AtLiftDock(lift.platformA, lift.zoneA, lift.zoneB, tide, ember)
                    || AtLiftDock(lift.platformB, lift.zoneB, lift.zoneA, tide, ember);
                EmberDocked = !TideDocked && (AtLiftDock(lift.platformA, lift.zoneA, lift.zoneB, ember, tide)
                    || AtLiftDock(lift.platformB, lift.zoneB, lift.zoneA, ember, tide));
            }

            if (AnyDocked && stair.IsWalkable && !glass.gameObject.activeSelf && ember.IsTiny && lensSwitch.Occupants.Contains(ember))
                glass.gameObject.SetActive(true);

            if (!TideAcross)
                TideAcross = CheckRoute(tideBody, TideDocked || (EmberDocked && stair.IsWalkable), glass.Ready && tide.IsFeather, glassReturn, glassLanding,
                    EmberDocked ? "Use the sunstone stair after Ember calls it." : "Ride the seesaw lift: one of you must be MUCH heavier.",
                    "Tide, cross the lit sky-glass bridge as Feather (,).");

            if (!EmberAcross)
                EmberAcross = CheckRoute(emberBody, EmberDocked || (TideDocked && stair.IsWalkable),
                    stormLatch.IsOn && (!ropeBridge || ropeBridge.IsGrown), stoneReturn, stoneLanding,
                    TideDocked ? "Use the sunstone stair after Tide calls it." : "Ride the seesaw lift: one of you must be MUCH heavier.",
                    ropeBridge ? "Ember, wait for Tide to clear the storm and the rope bridge to grow." : "Ember, use the stone bridge once Tide clears the sandstorm.");
        }

        bool AtLiftDock(Rigidbody deck, WeightZone riders, WeightZone counterweight, PlayerAbility rider, PlayerAbility anchor)
        {
            return transform.InverseTransformPoint(deck.position).y >= terraceHeight - 0.85f
                && riders.Occupants.Contains(rider) && counterweight.Occupants.Contains(anchor);
        }

        bool CheckRoute(Rigidbody traveler, bool canEnterTerrace, bool canCross,
            Transform bank, float landing, string terraceHint, string crossingHint)
        {
            Vector3 at = transform.InverseTransformPoint(traveler.position);
            if (!canEnterTerrace && at.y >= terraceHeight && at.z >= terraceStart)
            {
                ReturnTo(traveler, entryReturn, terraceHint);
                return false;
            }

            // A fall still uses the usual checkpoint. Above the cliffs, the whole gap is checked,
            // including routes outside the two bridges and jumps that clear a collider's top.
            if (at.z < channelMid || at.y < terraceHeight - 1.15f) return false;
            if (!canCross || Mathf.Abs(at.x - bank.localPosition.x) > LaneHalfWidth)
            {
                ReturnTo(traveler, bank, crossingHint);
                return false;
            }
            return at.z >= landing;
        }

        void ReturnTo(Rigidbody traveler, Transform bank, string message)
        {
            Vector3 safe = bank.position + Vector3.up * (0.58f * traveler.transform.localScale.y);
            traveler.position = safe;
            traveler.transform.position = safe;
            traveler.linearVelocity = Vector3.zero;
            traveler.angularVelocity = Vector3.zero;
            traveler.GetComponent<CanJump>().ClearGround();
            traveler.GetComponent<PlayerRespawn>().checkpoint = bank;
            if (GameHUD.Instance && Time.time >= lastHint)
            {
                lastHint = Time.time + 2f;
                GameHUD.Instance.ShowHint(message, 5f);
            }
        }
    }
}
