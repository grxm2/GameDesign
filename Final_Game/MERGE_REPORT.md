# Integration and provenance

| Area | RollingRunes | Asterwake in TestGayDesign | Decision and evidence |
|---|---|---|---|
| Source and platform | Assets, .meta files, ProjectSettings, Packages, C# sources, procedural generators, native scenes and a Windows build inside SkyIslePuzzle. ProjectVersion identifies Unity 6000.6.5f1. | Asterwake.exe, Mono runtime, Assembly-CSharp.dll and three serialized player levels. Serialized version string 6000.6.5f1. The ZIP contains no editable project or package manifest. | Use the editable project as the foundation. Test and build its working copy in 6000.6.7f1 on Mac. |
| Visuals | The supplied forest overview shows faceted cliffs and a legible yellow path, with two playable islands on one axis. Shared palette atlas and OBJ exports give reproducible shading. | Recovered actual mesh positions, normals, UVs, index buffers and original material group boundaries from sharedassets0.assets. | Use A's islands and materials. Integrate five of B's mechanical/crystal meshes as landmarks, with UV cells remapped to A's palette for the game. |
| Level design | Two, three and four main playable landmasses. Gates, ramps and seals have concrete physical prerequisites. | Level 0 contains named village, mill, temple, observatory, checkpoint, turntable and weight locations. Level 2 contains a ferry-weight instruction. | Expand each stage with four or five connected playable islands and an arrival checkpoint. Preserve route choice and visible mechanisms. No wholesale map concatenation. |
| Gameplay and camera | Inspectors bind the course ball, jump, camera, clone, show/hide, destroy, animation and respawn actions. | Compiled assembly includes TrailPlayer, StageDirector, LiftPuzzle and WeightPuzzle. Source settings, dependencies, editable prefabs and precise inspector wiring are unavailable. | Reuse A's player, camera, menu, stage progression and audio. Implement weight selection and a resetting constellation sequence directly against the existing HUD. |
| Runtime comparison | Supplied playtest report covers the original puzzle solutions. | Windows-only executable; no Windows runtime was used on this Mac. | Runtime timing, artistic superiority and performance of B were not inferred from counts. Current Unity validation and gameplay results are in Reports. |

## Recovered meshes

| Asterwake mesh | Triangles | Final use |
|---|---:|---|
| Mill Tower | 1,360 | Forest hub landmark |
| Mill Sails | 516 | Rotates above the forest arrival court |
| Counterweight Frame | 592 | Scale housing |
| Counterweight Balance Beam | 96 | Tilts with selected weight and settles level at 5 kg |
| Blue Crystal Cluster | 146 | Sanctuary wayfinding |

Recovered OBJ files in Assets/Game/SourceAssets/Meshes_OBJ~/Asterwake retain the geometric data, original UVs and per-slot face groups. In-game assets use one shared palette material. Original authoring files from B, including Blender scenes or original texture paintings, were absent from the Windows build. The game includes the team's existing OBJ collection and albedo in Assets/Game/Textures. No external model downloads were used. Team ownership of the supplied material is based on the project brief; original authorship and the instructor's permitted AI scope require team confirmation.

## Technical changes

A clean checkpoint was made before edits. Only Assets, Packages and ProjectSettings from the foundation were copied. The build list has four entries with three playable stages. B contributes geometry without its compiled assembly, binary scene references, shaders or project settings. Each recovered asset received a fresh GUID, leaving A's serialized links intact. The course camera-facing script retained its supplied GUID. Each saved chapter uses local references for its instruments and shares original mesh, audio and material dependencies where applicable. None of B's managers or controllers is loaded. Inspector references in the foundation were retained.

AI-assisted work covers inspection, extracting the five meshes, UV remapping, level assemblies, bridge logic, checkpoints, labels, testing and submission documentation. The inherited game, instructor scripts and the geometry recovered from the team's build are credited separately. Performance profiling on an evaluation machine remains a separate step.
## Player revision

The playable character is a human traveler in a teal coat with a satchel, neckerchief, ponytail and a five-part animated mesh. TravelerMovement drives an upright capsule with raw directional input and keeps the character balanced on slopes. The visible rune ball is a separate rigidbody and prefab in the forest. A physical push guides it into its socket. The course show/hide and plate-animation scripts open the gate. The traveler mesh and gait are AI-assisted additions. Exported OBJ parts and the albedo texture are included.

Unity updated the Rigidbody velocity API in the working copies of BallController.cs and CanJump.cs. Eight of the twelve Session 3 scripts match the package after line-ending normalization. CameraFollow also reads the traveler’s foot-contact offset for the isometric camera. The original rolling example keeps BallController. The playable character uses TravelerMovement with direct planar speed. CanJump reads button presses every frame and checks floor contact normals before jumping. The build and source use the same serialized player prefab. The forest socket snaps the pushed ball to the center before holding it still. The ruins far arch faces its approach so the traveler can reach its completion trigger.

The latest all-stage physics playtest passed all 47 checks, including the correct completion panel in each stage. The scene validator reported zero errors and zero warnings. Detailed output is in Reports. The standalone app was rebuilt for Apple Silicon after the walking change.

## Balanced puzzle revision · 28 November 2026

The two far-area step puzzles were replaced by nearby E-controlled vanes and a mirror light route. The scale now weighs physical carried objects instead of toggled numeric bits. Saved chapter prefab references are preserved. Additional meshes use the project palette and export authentic OBJ sources.

HitAndClone gained an optional maxActiveClones setting. Zero preserves the instructor example behavior. The Stage 2 dispenser sets it to one. CanJump and TeleportGuard now clear or reject stale floor contacts. Numbered WaygatePad inputs are inert, and the arrival checkpoint still uses its trigger.

The latest runtime report contains 74 passing checks. Documentation and the source archive describe the new mechanics. Earlier trailers and tutorials remain labeled as footage of the previous release.

The carry revision reuses CarryWeight for the existing crate prefab, with kilograms set to zero. PlayerCarry dispatches nearby E input before the chapter mechanism so one input has one result. Pickup notifies existing course pressure plates of object removal before disabling collision. Existing physical push solutions remain playable. The camera follows an interpolated anchor and filters the reduced footstep offset.
