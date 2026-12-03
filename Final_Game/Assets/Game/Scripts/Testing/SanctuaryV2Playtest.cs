using System.Collections;
using UnityEngine;

namespace SkyIsle.Testing
{
    /// <summary>
    /// Plays Stage 3 (Starlight Observatory) as two co-op players with real physics, using the helpers of
    /// <see cref="ForestV2Playtest"/>: wind causeway (Heavy only, harp plate calms it), the shadow bridge (Tide walks in
    /// Giant Ember's shadow), the three starlight mirrors (Heavy / Giant / perch pad via updraft) and the star chart order.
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

        /// <summary>Waits until a character that fell is back on solid ground (respawned) and still.</summary>
        IEnumerator WaitLanded(Rigidbody who, float max = 8f)
        {
            yield return Wait(0.4f);
            for (float t = 0; t < max; t += Time.fixedDeltaTime)
            {
                Stop(who);
                if (who.position.y > level.position.y - 0.5f && who.linearVelocity.magnitude < 0.4f) break;
                yield return new WaitForFixedUpdate();
            }
            yield return Wait(0.4f);
        }

        /// <summary>Steps on a pad and off again until the mirror reaches its target index (or 'max' presses).</summary>
        IEnumerator TurnMirror(Rigidbody who, MirrorTurner m, string pad, string off, int max = 4)
        {
            for (int i = 0; i < max && m.index != m.targetIndex; i++)
            {
                yield return Walk(who, pad, 8f, 0.45f);
                yield return Wait(0.8f);
                yield return Walk(who, off, 8f);
                yield return Wait(0.4f);
            }
            yield return Wait(1.0f);
        }

        void Blockers(Rigidbody who)
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (var c in Physics.OverlapSphere(who.position, 1.4f))
                if (!c.isTrigger && c.attachedRigidbody != who) names.Add(c.transform.parent ? c.transform.parent.name + "/" + c.name : c.name);
            Note($"{Name(who)} at {Local(who.position)} touches: {string.Join(", ", names)}");
        }

        protected override IEnumerator Run()
        {
            var wind = level.Find("Puzzle/WindStream").gameObject;
            var calm = level.Find("Puzzle/WindStream_Calm").gameObject;
            var bridge = Find<ShadeBridge>("Puzzle/ShadeBridge");
            var crescent = Find<MirrorTurner>("Puzzle/Mirrors/Mirror_Crescent");
            var star = Find<MirrorTurner>("Puzzle/Mirrors/Mirror_Star");
            var sun = Find<MirrorTurner>("Puzzle/Mirrors/SunPerch/Mirror_Sun");
            var path = Find<StarBeamPath>("Puzzle/StarBeams");
            var updraft = level.Find("Puzzle/Updraft/Column").gameObject;
            var lightBridge = level.Find("Bridges/LightBridge").gameObject;
            var glyphs = Find<GlyphSequence>("Puzzle/StarChart");
            var exit = level.Find("Puzzle/StarWaygate/ExitPortal").gameObject;
            var starBridge = level.Find("Bridges/StarBridge").gameObject;
            var orrery = Find<EclipseOrrery>("Puzzle/EclipseOrrery");
            string[] kinds = { "Crescent", "Star", "Sun", "Wave" };

            Check(wind.activeSelf && !calm.activeSelf, "The gale blows across the causeway at the start");
            Check(!updraft.activeSelf && !lightBridge.activeSelf && !starBridge.activeSelf && !exit.activeSelf, "Updraft asleep, no light or star bridge, waygate closed at the start");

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
            yield return WaitLanded(ember);
            yield return SetPower(height, 1);

            yield return Route(tide, "WP_CauseStart");
            yield return SetPower(weight, 2);
            yield return Route(tide, "WP_CauseEnd");
            Check(lastReached && tide.position.y > level.position.y - 0.4f, "Heavy Tide walks straight through the gale");
            yield return Route(tide, "WP_WindPlate");
            yield return Wait(1.0f);
            Check(!wind.activeSelf && calm.activeSelf, "Heavy Tide on the harp plate calms the wind");
            yield return Route(ember, "WP_CauseStart", "WP_CauseEnd");
            Check(lastReached && ember.position.y > level.position.y - 0.4f, "Ember crosses the calm causeway");
            yield return SetPower(weight, 1);
            yield return Route(tide, "WP_HubMid");
            yield return Wait(0.6f);
            Check(wind.activeSelf, "The gale returns once Tide steps off");

            // ---- 2. the shadow bridge
            yield return Route(tide, "WP_ShadeStart");
            Check(lastReached, "Tide reaches the shadow bridge");
            yield return Walk(tide, "WP_ShadeIn", 4f);
            yield return Wait(0.6f);
            Check(tide.position.y < level.position.y - 1f, "Without a Giant's shadow the moon tiles are see-through: Tide falls");
            yield return WaitLanded(tide);
            yield return Route(tide, "WP_HubMid", "WP_ShadeStart");

            yield return SetPower(height, 1);
            yield return Route(ember, "WP_HubMid", "WP_LedgeFront");
            Check(lastReached, "Ember reaches the moon ledge");
            yield return Jump(ember, "WP_LedgeTop", 2.5f, 3f);
            Check(ember.position.y < W("WP_LedgeTop").y - 0.8f, "Normal Ember cannot jump onto the 2.4 m moon ledge");
            yield return Walk(ember, "WP_LedgeFront", 4f);
            yield return SetPower(height, 2);
            yield return Jump(ember, "WP_LedgeTop", 2.5f, 3f);
            Check(ember.position.y > W("WP_LedgeTop").y - 0.3f, "Giant Ember climbs the moon ledge");
            yield return Wait(0.3f);
            if (bridge.HasShadow) Note($"Shadow centre at bridge-local {bridge.transform.InverseTransformPoint(bridge.ShadowPoint)}");
            Check(bridge.HasShadow, "Giant Ember on the ledge casts a shadow onto the bridge");

            // walk together: Ember along the ledge, Tide keeping inside his shadow
            Vector3 ledgeEnd = W("WP_LedgeEnd"), shadeEnd = W("WP_ShadeEnd"), shadeStart = W("WP_ShadeStart");
            float tideLow = tide.position.y;
            float maxOff = 0f;
            for (float t = 0; t < 30f; t += Time.fixedDeltaTime)
            {
                bool emberDone = Flat(ember.position, ledgeEnd) < 0.5f;
                if (!emberDone) Steer(ember, ledgeEnd, 0.55f); else Stop(ember);
                Vector3 el = level.InverseTransformPoint(ember.position);
                Vector3 sl = level.InverseTransformPoint(shadeStart);
                Vector3 target = emberDone ? shadeEnd : level.TransformPoint(new Vector3(sl.x, 0, Mathf.Max(el.z, sl.z)));
                Steer(tide, target, 0.8f);
                tideLow = Mathf.Min(tideLow, tide.position.y);
                if (bridge.HasShadow)
                {
                    var l = bridge.transform.InverseTransformPoint(bridge.ShadowPoint);
                    maxOff = Mathf.Max(maxOff, Mathf.Abs(l.x));
                }
                if (emberDone && Flat(tide.position, shadeEnd) < 0.6f) break;
                yield return new WaitForFixedUpdate();
            }
            Stop(ember); Stop(tide);
            Note($"Shadow stayed within {maxOff:0.00} m of the bridge's centre line");
            Check(Flat(tide.position, shadeEnd) < 1.0f && tideLow > level.position.y - 0.5f, "Tide crosses the shadow bridge in step with Giant Ember");
            yield return Route(ember, "WP_LedgeDown");
            if (!lastReached) Blockers(ember);
            Check(lastReached && ember.position.y < W("WP_LedgeTop").y - 1.2f, "Giant Ember drops off the ledge onto the court");

            // ---- 3. the starlight mirrors
            Check(path.LitMirrors == 0 && !path.Active, "At first the moonlight stops at the crescent mirror");
            yield return Route(tide, "WP_CourtMid", "WP_CrescentOff");
            int before = crescent.index;
            yield return Walk(tide, "WP_CrescentPad", 8f, 0.45f);
            yield return Wait(0.8f);
            Check(crescent.index == before, "Normal Tide is too light to turn the crescent mirror");
            yield return Walk(tide, "WP_CrescentOff", 6f);
            yield return SetPower(weight, 2);
            yield return TurnMirror(tide, crescent, "WP_CrescentPad", "WP_CrescentOff");
            Check(crescent.Aligned && path.LitMirrors >= 1, "Heavy Tide turns the crescent mirror until it passes the light on");

            yield return Route(tide, "WP_CourtMid", "WP_StarOff");
            before = star.index;
            yield return Walk(tide, "WP_StarPad", 8f, 0.45f);
            yield return Wait(0.8f);
            Check(star.index == before, "Heavy Tide cannot turn the star mirror (it wants a Giant)");
            yield return Walk(tide, "WP_StarOff", 6f);
            yield return SetPower(weight, 1);
            yield return Route(ember, "WP_CourtMid", "WP_StarOff");
            yield return TurnMirror(ember, star, "WP_StarPad", "WP_StarOff");
            Check(star.Aligned && path.LitMirrors >= 2, "Giant Ember turns the star mirror into line");

            yield return Route(ember, "WP_CourtMid", "WP_VentPlate");
            yield return Wait(0.8f);
            Check(updraft.activeSelf, "Giant Ember on the vent plate wakes the updraft");
            yield return Route(tide, "WP_CourtMid", "WP_VentFront");
            yield return SetPower(weight, 0);
            yield return Walk(tide, "WP_Vent", 4f, 0.4f);
            float peak = tide.position.y;
            for (float t = 0; t < 4f; t += Time.fixedDeltaTime) { Stop(tide); peak = Mathf.Max(peak, tide.position.y); yield return new WaitForFixedUpdate(); }
            Check(peak > W("WP_Perch").y, $"Feather Tide rides the updraft above the sun perch (peak {peak - level.position.y:0.0} m)");
            yield return Walk(tide, "WP_Perch", 8f, 0.4f);
            yield return Wait(1.0f);
            Check(tide.position.y > W("WP_Perch").y - 0.5f, "Tide drifts onto the sun perch");
            before = sun.index;
            yield return Wait(0.6f);
            Check(sun.index == before, "A Feather on the perch pad does not turn the sun mirror");
            for (int i = 0; i < 4 && sun.index != sun.targetIndex; i++)
            {
                yield return SetPower(weight, 1);
                yield return Wait(0.6f);
                yield return SetPower(weight, 0);
                yield return Wait(0.4f);
            }
            yield return Wait(1.0f);
            Check(sun.Aligned && path.Active, "Normal/Feather presses on the perch turn the sun mirror: the light reaches the receiver");
            yield return Wait(1.2f);
            Check(lightBridge.activeSelf, "The light bridge to the islet forms");

            Check(sun.locked && crescent.locked && star.locked, "Once lit, the mirrors lock in place");
            yield return SetPower(weight, 1);
            yield return Wait(0.6f);
            Check(sun.Aligned, "Pressing the sun pad again does not knock the locked mirror out of line");
            yield return Walk(tide, "WP_VentFront", 6f);
            yield return WaitLanded(tide);
            Check(tide.position.y > level.position.y - 0.5f && tide.position.y < level.position.y + 1f, "Tide steps off the perch back down to the court");
            yield return Route(ember, "WP_CourtMid");
            yield return Wait(0.8f);
            Check(!updraft.activeSelf, "The updraft stops once Ember leaves the plate");
            Check(path.Active && lightBridge.activeSelf, $"The light stays on the receiver (lit mirrors {path.LitMirrors}/3)");

            // ---- 4. the star chart
            int shown = 0;
            foreach (var g in glyphs.icons) if (g && g.activeSelf) shown++;
            Check(shown == 0, "The star chart is blank while nobody reads it");
            yield return SetPower(height, 1);
            yield return Route(ember, "WP_ChartRead");
            yield return Wait(0.6f);
            shown = 0;
            foreach (var g in glyphs.icons) if (g && g.activeSelf) shown++;
            Check(glyphs.Reading && shown == 4, "Ember on the chart plate reveals four glyphs");
            int first = glyphs.Order[0];
            yield return Walk(ember, "WP_CourtMid", 4f);
            yield return Wait(0.4f);
            Check(glyphs.Order[0] != first, "The order reshuffles when the reader steps off");
            yield return Route(ember, "WP_ChartRead");
            yield return Wait(0.6f);

            yield return Route(tide, "WP_CourtMid", "WP_BridgeFront", "WP_IsletLanding", "WP_TileWalk");
            Check(lastReached, "Tide crosses the light bridge to the glyph tiles");
            int wrong = glyphs.Order[1];
            yield return Walk(tide, "WP_Tile_" + kinds[wrong], 6f, 0.4f);
            yield return Wait(0.5f);
            Check(glyphs.Progress == 0 && !glyphs.starsLit[0].activeSelf, "A wrong glyph lights no star");
            yield return Walk(tide, "WP_TileWalk", 6f);
            for (int k = 0; k < 4; k++)
            {
                yield return Walk(tide, "WP_Tile_" + kinds[glyphs.Order[k]], 6f, 0.4f);
                yield return Wait(0.5f);
                yield return Walk(tide, "WP_TileWalk", 6f);
            }
            Check(glyphs.Active && glyphs.Progress == 4, "Tide steps the four glyphs in the order Ember reads out");
            yield return Wait(0.6f);
            bool allLit = true;
            foreach (var s in glyphs.starsLit) allLit &= s && s.activeSelf;
            yield return Wait(1.6f);
            Check(allLit && starBridge.activeSelf && !exit.activeSelf, "Four stars light and a star bridge reaches the Eclipse Isle (the waygate still sleeps)");

            // ---- 5. the Eclipse Isle orrery
            yield return Route(tide, "WP_TileWalk", "WP_IsletFar", "WP_StarBridgeEnd", "WP_EclipseMid");
            Check(lastReached, "Tide crosses the star bridge to the Eclipse Isle");
            yield return Route(ember, "WP_CourtMid", "WP_BridgeFront", "WP_IsletLanding", "WP_TileWalk", "WP_IsletFar", "WP_StarBridgeEnd", "WP_EclipseMid");
            if (!lastReached) Blockers(ember);
            Check(lastReached, "Ember crosses the star bridge too");
            Note($"Orrery starts at azimuth {orrery.Azimuth:0}, lean {orrery.Tilt:0.0}");

            // Heavy on the pan levels the ring, but the moon is out of line
            yield return Route(tide, "WP_PanFront");
            yield return SetPower(weight, 2);
            yield return Walk(tide, "WP_Pan", 8f, 0.35f);
            yield return Wait(2.0f);
            Check(orrery.Level && !orrery.Active, $"Heavy Tide on the balance pan levels the ring, but out of line there is no eclipse (lean {orrery.Tilt:0.0})");
            yield return Walk(tide, "WP_PanFront", 8f);
            yield return Wait(2.0f);
            Check(orrery.Tilt > 8f, "The ring leans again once the pan is empty");
            yield return SetPower(weight, 1);

            // the moon wheel: only Tiny fits
            yield return SetPower(height, 1);
            yield return Route(ember, "WP_WheelSide", "WP_WheelFront");
            Check(lastReached, "Ember reaches the moon wheel");
            yield return Walk(ember, "WP_WheelIn", 3f, 0.3f);
            Check(orrery.Driver == null && Flat(ember.position, W("WP_WheelIn")) > 0.6f, "Normal Ember does not fit into the moon wheel");
            yield return Walk(ember, "WP_WheelFront", 3f);
            yield return SetPower(height, 0);
            yield return Walk(ember, "WP_WheelIn", 5f, 0.25f);
            Check(orrery.Driver == height, "Tiny Ember climbs into the moon wheel");

            Vector3 fwd = orrery.wheelZone.transform.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 wheel = W("WP_WheelIn");
            float az0 = orrery.Azimuth;
            for (float t = 0; t < 1.5f; t += Time.fixedDeltaTime) { Steer(ember, wheel + fwd * 6f); yield return new WaitForFixedUpdate(); }
            Check(Mathf.Abs(Mathf.DeltaAngle(az0, orrery.Azimuth)) > 15f && Flat(ember.position, wheel) < 0.5f,
                $"Running in the wheel turns the moon ring while Ember stays put (turned {Mathf.DeltaAngle(az0, orrery.Azimuth):0} degrees)");
            for (float t = 0; t < 30f && Mathf.Abs(orrery.Offset) > 4f; t += Time.fixedDeltaTime)
            {
                float off = orrery.Offset;
                Steer(ember, wheel + fwd * Mathf.Sign(off) * 6f, Mathf.Abs(off) < 25f ? 0.45f : 1f);
                yield return new WaitForFixedUpdate();
            }
            Stop(ember);
            yield return Wait(2.0f);
            Check(Mathf.Abs(orrery.Offset) < 3f, $"Ember stops near the mark and the ring clicks into line (off by {orrery.Offset:0.0} degrees)");
            Check(!orrery.Active && orrery.Tilt > 8f, "Moon in line but the ring leans: the shadow misses the dial, no eclipse");

            yield return Route(tide, "WP_Pan");
            yield return Wait(1.5f);
            Check(!orrery.Active && orrery.Tilt > 8f, "Normal Tide is too light to level the orrery");
            yield return SetPower(weight, 2);
            yield return Wait(2.5f);
            Check(orrery.Active && exit.activeSelf, "Heavy Tide levels the aligned ring: eclipse! The star waygate wakes");
            yield return Wait(1.0f);

            // ---- the waygate (the complete panel pauses time, so walk in real time)
            yield return SetPower(weight, 1);
            yield return Route(tide, "WP_GateLeft");
            yield return Walk(ember, "WP_WheelFront", 4f);
            yield return Route(ember, "WP_GateRight", "WP_Portal");
            if (!lastReached) Blockers(ember);
            Check(lastReached, "Ember crosses to the star waygate");
            Check(!GameHUD.Instance.IsCompleted, "One player alone does not finish the stage");
            float until = Time.realtimeSinceStartup + 14f;
            while (Time.realtimeSinceStartup < until && !GameHUD.Instance.IsCompleted && Flat(tide.position, W("WP_Portal")) > 0.5f)
            {
                Steer(tide, W("WP_Portal"));
                yield return null;
            }
            Stop(tide);
            float waitEnd = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < waitEnd && !GameHUD.Instance.IsCompleted) yield return null;
            Check(GameHUD.Instance.IsCompleted, "Both players in the star waygate complete the stage");
        }
    }
}
