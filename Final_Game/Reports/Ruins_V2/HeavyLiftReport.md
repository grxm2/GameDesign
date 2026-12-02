# Ruins V2 heavy-lift route co-op playtest

Unity 6000.6.7f1, 2569-12-02 16:14. Two players (Ember + Tide) steered with the movement input the keyboard uses; powers changed with PlayerAbility.SetLevel, jumps through CanJump; real physics.

- INFO Co-op: Ember Normal, Tide Normal; fixed step 0.0167s
- PASS Both players stand on the two lift platforms
- PASS Heavy Tide (3) sending Normal Ember (1) up counts as a lift dock for Ember
- PASS Ember rides to the terrace and is not sent back (Ember at (1.50, 5.80, 5.90))
- PASS Ember steps off the lift onto the terrace and stays there
- PASS Tide is still below: the lift never carries both up
- PASS Tide walks off the lowered lift along the hinged tread
- PASS Tide walks to the sunstone approach
- PASS The sunstone stair stays closed until someone uses the switch
- PASS Ember's switch assembles a solid sunstone stair
- PASS Normal Tide walks onto the sunstone
- PASS Tide walks up the stair to Ember and is not sent back (Tide at (4.70, 5.70, 9.00))
- PASS Ember is still on the terrace after Tide arrives

**Result: 12 passed, 0 failed.**
