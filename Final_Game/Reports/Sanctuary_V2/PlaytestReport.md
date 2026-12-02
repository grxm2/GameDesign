# Sanctuary V2 co-op playtest

Unity 6000.6.7f1, 2026-12-03 02:42. Two players (Ember + Tide) steered with the movement input the keyboard uses; powers changed with PlayerAbility.SetLevel, jumps through CanJump; real physics.

- INFO Co-op: Ember Normal, Tide Normal; fixed step 0.0167s
- PASS The gale blows across the causeway at the start
- PASS Updraft asleep, no light bridge, waygate closed at the start
- PASS Even a Giant angling into the gale cannot cross the causeway
- PASS Heavy Tide walks straight through the gale
- PASS Heavy Tide on the harp plate calms the wind
- PASS Ember crosses the calm causeway
- PASS The gale returns once Tide steps off
- PASS Tide reaches the shadow bridge
- PASS Without a Giant's shadow the moon tiles are see-through: Tide falls
- INFO EMBER could not change to level 1 here
- PASS Ember reaches the moon ledge
- PASS Normal Ember cannot jump onto the 2.4 m moon ledge
- PASS Giant Ember climbs the moon ledge
- INFO Shadow centre at bridge-local (-0.12, 0.00, -4.89)
- PASS Giant Ember on the ledge casts a shadow onto the bridge
- INFO Shadow stayed within 0.12 m of the bridge's centre line
- PASS Tide crosses the shadow bridge in step with Giant Ember
- PASS Giant Ember drops off the ledge onto the court
- PASS At first the moonlight stops at the crescent mirror
- PASS Normal Tide is too light to turn the crescent mirror
- PASS Heavy Tide turns the crescent mirror until it passes the light on
- PASS Heavy Tide cannot turn the star mirror (it wants a Giant)
- PASS Giant Ember turns the star mirror into line
- PASS Giant Ember on the vent plate wakes the updraft
- PASS Feather Tide rides the updraft above the sun perch (peak 7.0 m)
- PASS Tide drifts onto the sun perch
- PASS A Feather on the perch pad does not turn the sun mirror
- PASS Normal/Feather presses on the perch turn the sun mirror: the light reaches the receiver
- PASS The light bridge to the islet forms
- PASS Once lit, the mirrors lock in place
- PASS Pressing the sun pad again does not knock the locked mirror out of line
- PASS Tide steps off the perch back down to the court
- PASS The updraft stops once Ember leaves the plate
- PASS The light stays on the receiver (lit mirrors 3/3)
- PASS The star chart is blank while nobody reads it
- PASS Ember on the chart plate reveals four glyphs
- PASS The order reshuffles when the reader steps off
- PASS Tide crosses the light bridge to the glyph tiles
- PASS A wrong glyph lights no star
- PASS Tide steps the four glyphs in the order Ember reads out
- PASS Four stars light and the star waygate opens
- PASS Ember crosses to the star waygate
- PASS One player alone does not finish the stage
- PASS Both players in the star waygate complete the stage

**Result: 41 passed, 0 failed.**
