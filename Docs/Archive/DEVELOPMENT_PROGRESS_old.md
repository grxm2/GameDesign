# Development progress

## Co-op puzzle courts

Calibrating each stage unlocks a team arch in local co-op. The court has a departure terrace and two separate lanes. In the forest, Tide unlocks Ember's bridge and both hold the far seals. In the ruins, the players exchange roles between the two bridge crossings. In the sanctuary, Tide keeps the signal plate active while Ember submits the glyph sequence. The campaign exit stays closed until the court is solved, and the exit trigger still requires both guardians.

The [court playtest](Reports/Coop_Courts/Coop_Playtest.md) starts each stage at calibration and uses real Unity physics to walk the courts. It checks wrong-role interactions, released plates, fall recovery, the final arch, and the solo route from calibration.

## Guardians and garden sky

Local co-op starts by default from the main menu and when entering Play Mode from a campaign scene. The main menu still supports solo play. The first co-op version used one shared seal puzzle across all stages after calibration. The sky uses a pastel gradient and wispy clouds. The three stages share a muted palette with warm directional lighting, lavender ground fill, and soft contact shadows.

The [shared-screen spawn and menu checks](Reports/Garden_Look/Coop_Checks.md) verified that both guardians start on walkable terrain, within the camera, and clear of scenery in all three stages. The test also switched from co-op to solo and back through the main menu.

The Windows [guardian playtest](Reports/Guardians/PlaytestReport.md) passed 43 checks, including the required role pairing in all three stages and the solo route in the forest.

## Shared-screen local co-op

The main menu has a player-count selector for the three campaign stages. Two travelers use separate keyboard controls and share a camera that frames both of them. Either traveler can operate the course triggers, carry a weight or use the calibration pedestal. Travel arches bring both travelers to the checkpoint. Each traveler respawns individually after a fall, and both must reach the exit arch to finish a stage.

The Windows [co-op walkthrough](Reports/Local_Coop/CoopPlaytestReport.md) passed 37 checks across the stage progression, including changing back to one player from the menu.

## Campaign unit calibration

Each of the three existing chapters opens its own unit pedestal after the original mechanism is solved. The forest measures a rune core beside the windmill, the ruins calibrate a counterweight at Copper Court, and the sanctuary sizes the causeway at Sun Garden. The pedestals reuse existing stone models and the supplied course font. The forest core uses the course ball mesh and material.

Windows Play Mode passed 101 checks, including rejection of both wrong units and reaching all three chapter exits. See [playtest results](Reports/Campaign_Units/PlaytestReport.md) and [the three pedestal previews](Reports/Campaign_Units/).

## Scene art update

- A shader-based sky dome adds a soft horizon and cloud bands to the menu and all three stages. The forest uses blue-green air, the ruins use warm haze, and the sanctuary uses violet-blue dusk.
- The art pass seats landmarks and puzzle instruments on fitted bases, places bridge anchors on the terrain and adds small outcrops along the cliffs. The new scene details are visual meshes. The original level geometry provides the same collisions and puzzle routes.
- The sanctuary plinth has a continuous stone footing and inset runes on its sides. Its jump surface stays at the original height.
- The saved scenes include the art pass. Tools > Puzzle Game > Apply sky and ground details reapplies it to the saved scenes without running the level generator.
- The Windows editor rendered the [menu and stages](Reports/Art_Pass/) with the new sky. The [scene validator](Reports/Art_Pass/ValidationReport.md) passed with zero errors and warnings, and the [Playtest](Reports/Art_Pass/PlaytestReport.md) passed all 89 gameplay checks on Unity 6000.6.7f1.

## Chapter puzzle revision

- Wildrose now turns both forest vanes. Bluebell can be adjusted independently, with engraved arrows showing the two targets.
- The ruins tray accepts three selectable positions. It needs both a 5 kg total and a level load. Moving sideways beside the tray changes the selected socket.
- The Sun mirror can deliver moonlight or gold light along the same path. Only its gold face opens the receiver.
- The new mechanisms reuse project meshes, materials, and the course scripts. The sketches and source notes in the workspace's `Submission_Preparation/Sketch_Idea` folder describe the revision and its AI assistance.
- The Windows editor run passed 89 checks across all three stages, including the additional locked and unlocked states. See [the playtest report](Reports/Windows_6000.6.5f1/Chapter_Puzzles/PlaytestReport.md) and [scene validation](Reports/Windows_6000.6.5f1/Chapter_Puzzles/ValidationReport.md).

## Previous carry release

The Apple Silicon app and editable Unity project included the carry and camera update. Its Play Mode run passed 81 checks using the production walking and interaction methods with real physics. See Reports/PlaytestReport.md for those results and Reports/ValidationReport.md for the associated scene validation.

New checks include nearby interaction, deliberate vane rotation, local resets, an incorrect scale load, automatic lost-weight recovery, transport and placement of separate 1 and 4 kg weights, mirror beam interruption and restoration, and stage completion. The original walking, grass effects, gates, ramps, respawns and crystal jump remain covered.

## Fixes

- Far-area mechanisms require E in range after checkpoint arrival. Stepping onto an old pad cannot activate them.
- A steady physical load of exactly 5 kg is required. Carrying an item over the tray cannot solve it.
- Reset and automatic recovery prevent lost weights from blocking completion.
- The scene's crate dispenser caps its live output at one crate. A lost crate is destroyed by the fall zone so a replacement can be requested.
- Teleports clear stale jump contacts. Destroyed/disabled support colliders are ignored.
- Pause suppresses walking input and puzzle interactions.
- Completion stays latched so the restored crossing remains safe.

## Team handoff

The source ZIP includes models, albedo textures, editable mechanism prefabs and current documentation. Original video deliverables describe the earlier puzzles and require re-recording if they are submitted with this release. Student IDs still need to be added to the submission name. This release was built and tested on Apple Silicon. A Windows build and evaluation-machine performance profiling remain unverified.

## Carry and camera revision

The current Play Mode report passed 81 checks across three stages, including lifting a crate from an occupied plate, releasing the barrier while carrying, placing the crate back, restoring its gate and checking the walking camera amplitude.

PlayerCarry now handles nearby E interactions for crates and weights. CarryWeight keeps physical state and recovery. Zero kilograms identifies a crate and excludes it from the weight puzzle. Placing checks for a supporting floor and free volume. Carrying uses a two-arm pose. CameraFollow smooths its base position and the reduced foot-contact offset separately. Teleports snap the camera anchor to avoid a long sweep.

The new Apple Silicon app is in CarryBuild. Older video clips and screenshots are retained as prior-release references.
