# Ruins V2 co-op playtest

Unity 6000.6.7f1, 2569-12-03 14:26. Two players (Ember + Tide) steered with the movement input the keyboard uses; powers changed with PlayerAbility.SetLevel, jumps through CanJump; real physics.

- INFO Co-op: Ember Normal, Tide Normal; fixed step 0.0167s
- PASS Glass bridge and lens beam start dark
- PASS Sunstone stays out of reach before Tide uses the switch
- PASS All four corners of the vault footing sit on the terrace
- PASS The quicksand cistern stands in the sunken courtyard
- PASS Both players start in the sunken courtyard below the entry
- PASS Walking along the pit's rim neither sinks nor floats (height -3.10..-3.07)
- PASS Ember walks onto the resting Sun Pillar
- PASS Normal Tide walks straight onto the quicksand and stands on the crust
- PASS Heavy Tide sinks through the quicksand to the buried floor (at (-0.60, -4.20, -16.40))
- PASS Sunk to the chest, Tide's head still pokes out of the sand
- PASS Buried Heavy Tide stays inside the pit (can't wander under the rim) (local -1.4, -1.8)
- PASS The Sun Pillar lifts Ember up to the balcony on the entry island
- PASS Ember steps off the piston onto the entry island
- PASS Normal Ember (1) is too light to work the sand pump
- PASS A geyser while Tide is buried under the sand carries nobody
- PASS No longer Heavy, Tide floats back up to the sand surface
- PASS Ember steps off the sand pump
- PASS The geyser only bobs Normal Tide (too heavy to ride it) [geysers 2, pump weight 2.0, Ember at (2.90, 1.00, -5.40), Tide at (-1.90, -3.10, -17.60)]
- FAIL Play mode ended before the test finished

**Result: 18 passed, 1 failed.**
