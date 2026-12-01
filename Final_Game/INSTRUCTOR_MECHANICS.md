# Course package mechanics

Original relative paths and component settings are listed below. The full package inventories include the prefabs, materials, meshes and example scenes.

## 01

| Original asset | Components, settings and use |
|---|---|
| Assets/Animation/Spin.anim | Legacy spin clip used on shrine, portal and rune crystal prefabs. |
| Assets/Script/Fly.cs | WASD/mouse preview camera with Shift acceleration. Retained as a course source. |

Example scenes: none supplied.

## create_world

| Original asset | Components, settings and use |
|---|---|
| Assets/Session2/Laterns and candles/scripts/CameraFacing.cs | Faces Camera.main in yaw. Used on far-island inscriptions. |
| Assets/Session2/Laterns and candles/scripts/ExtendedFlycam.cs | Demo free-flight inspection camera. |
| Assets/Session2/Resources/Standard Assets/Character Controllers/Sources/Scripts/CharacterMotor.js | Legacy UnityScript character motor. |
| Assets/Session2/Resources/Standard Assets/Character Controllers/Sources/Scripts/FPSInputController.js | Legacy UnityScript input for CharacterMotor. |
| Assets/Session2/Resources/Standard Assets/Character Controllers/Sources/Scripts/MouseLook.cs | Legacy first-person mouse-look sample. |

Example scenes: Assets/Session2/Laterns and candles/Laterns demo.unity, Assets/Session2/Scenes/FullRoom.unity.

## grant_life

| Original asset | Components, settings and use |
|---|---|
| Assets/Downloads/Session3/FBX/chaosball.fbx and Materials/BallMat.mat | The Forest calibration pedestal uses the course mesh and material for its three scale previews. |
| Assets/Downloads/Session3/Fonts/Futura Bold.TTF | The campaign calibration targets and readouts use the supplied font and the course CameraFacing component. |
| Assets/Downloads/Session3/Scripts/Ball/BallController.cs | Course example of torque-driven motion. The traveler in all three playable stages uses TravelerMovement and an upright capsule. |
| Assets/Downloads/Session3/Scripts/Ball/CanJump.cs | The adapted script queues Space from Update and consumes the request in FixedUpdate. Walkable contact normals authorize one jump. The impulse preserves the original jump height at the course reference timestep. |
| Assets/Downloads/Session3/Scripts/Camera/CameraFollow.cs | Target and offset define the fixed isometric view. The gameplay camera adds a short screen-space dip after each grounded footfall. |
| Assets/Downloads/Session3/Scripts/ConditionAndAction/HitAndClone.cs | Trigger, Player, source crate prefab, dispenser spawn point and parent. Creates replacement crates. An optional maxActiveClones limit is enabled for the Stage 2 dispenser. |
| Assets/Downloads/Session3/Scripts/ConditionAndAction/HitAndDestroy.cs | Trigger, Player and target seal. Picking each crystal destroys a seal and the crystal itself. |
| Assets/Downloads/Session3/Scripts/ConditionAndAction/HitAndLoadScene.cs | Object name and target scene. Available in the course kit. The menu uses GameFlow to save progression. |
| Assets/Downloads/Session3/Scripts/ConditionAndAction/HitAndPlayAnimation.cs | Trigger, exact incoming name, legacy Animation and entry/exit clips. Plays Plate_Down, Plate_Up and Bridge_Rise. |
| Assets/Downloads/Session3/Scripts/ConditionAndAction/HitAndSetTransform.cs | World position, exact incoming name, target or onSelf. Used for fall recovery and far-island travel. TeleportGuard clears jump contacts and residual Rigidbody speed after travel. |
| Assets/Downloads/Session3/Scripts/ConditionAndAction/HitAndShowHide.cs | Trigger, incoming name, Show or Hide and cancel-on-exit. The forest listens for RuneBall. Final arches enable completion UI. |
| Assets/Downloads/Session3/Scripts/Misc/DisplayWorldPos.cs | World-position inspector display for debugging. |
| Assets/Downloads/Session3/Scripts/Misc/LookAtTarget.cs | Faces a target Transform. Teaching example. |
| Assets/Downloads/Session3/Scripts/Misc/ScrollingUVs.cs | Renderer and UV rate. Animates magical surface materials. |

Example scenes: Assets/Downloads/Session3/Scenes/LocalWorld.unity, Assets/Downloads/Session3/Scenes/MainGame.unity, Assets/Downloads/Session3/Scenes/TimerSample.unity.

Session 2 includes old first-person UnityScript and instructor-bundled example props. Only the camera-facing script was integrated for shipped scene labels. See Docs/Archive/QA_STATIC_old.md for references in the unused course examples.
