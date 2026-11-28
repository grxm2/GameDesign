# Waygate Isles · CMM310

An isometric puzzle adventure across three sets of floating islands. The player is a human traveler with a capsule Rigidbody controller, distance-based walk animation and grass cube footsteps. WASD or arrows walk, Space jumps, E interacts, Q resets the current chapter puzzle, Esc pauses and R restarts the stage.

## Stage design

| Stage | First area | Far islands |
| --- | --- | --- |
| Floating Forest | Push a rune ball into a socket to hold the grove gate open. | Wildrose turns both vanes, and Bluebell adjusts only its own. Follow the engraved arrows. Wildrose faces east and Bluebell faces west. |
| Ancient Ruins | Raise a bridge, summon one crate and push it onto the barrier plate. Climb the ramp. | Carry weights with E and choose a socket by moving sideways around the tray. The load must be exactly 5 kg and level for 0.65 seconds. The 1 kg weight goes in the outer left socket A. The 4 kg weight goes in the inner right socket B. |
| Crystal Sanctuary | Open routes, push a crate and jump for three crystals to break the seals. | Rotate the mirrors with E. The receiver accepts the gold face of the Sun mirror after aligning Crescent, Star and Sun. Moonlight reaches it without opening the crossing. |

Vanes and mirrors turn through four right-angle orientations. Merely walking over their old locations has no effect. The scale counts CarryWeight objects on the tray and excludes carried items, the player and ordinary crates. Each far-area mechanism unlocks its own calibration pedestal. Press E to change the unit and F to test it. The forest fits a 120 mm rune core, the ruins set a 5,000 g counterweight, and the sanctuary spans 600 cm. A calibrated chapter latches the crossing so it cannot close underfoot.

## Recovery and balance

The first arch saves an arrival checkpoint. A fall preserves puzzle progress. Weights falling below their island return to their own starting locations. A player teleport recalls their carried weight. Q restores an unsolved far puzzle and preserves its checkpoint. R restarts the whole stage. Puzzle completion requires nearby E input or the physical scale condition and a live, unpaused stage.

There are exactly three gameplay scenes and a main menu. Numbered WaygatePad components retain their serialized station numbers but only the arrival trigger acts automatically. WaygateChapter owns the chapter state, interaction range, live scale and connected mirror beam. CarryWeight owns physical transport and recovery. Course HitAndShowHide, HitAndPlayAnimation, HitAndClone, HitAndDestroy and HitAndSetTransform remain integrated.

## Authoring and provenance

Assets/Game/Prefabs/Waygates/Chapter1–3 contain the saved mechanisms, landmarks and routes. Tools > Puzzle Game > Apply balanced puzzles rebuilds the extra mechanisms on the existing prefabs. The normal stage generator reinstantiates those prefabs. Additional meshes and OBJ exports are original procedural work, created with the existing MeshBuilder and palette. Team source meshes and instructor packages remain in the project. No member names or IDs were invented.

The project uses Unity 6000.6.7f1, the built-in renderer and legacy input. The original assignment and instructor/AI contribution records are in INSTRUCTOR_MECHANICS.md and MERGE_REPORT.md.

PlayerCarry uses E to lift supported crates and the physical scale weights. Crates keep their original names for course pressure-plate conditions. While carried they have a kinematic Rigidbody and a disabled solid collider. Placing requires floor and collision clearance. The player rig holds the item with both arms. The camera uses a 1.2 cm footstep dip, 0.08-second follow smoothing and 0.10-second step smoothing.
