# Campaign unit calibration playtest

Unity 6000.6.7f1 on Windows. Tests drive the production movement and interaction methods in Play Mode.
Stages 1 and 2 ran during the full campaign pass. Stage 3 was rerun after moving the pedestal at Sun Garden.

## Stage 1

- INFO [Stage 1] Fixed timestep 0.0167s
- PASS [Stage 1] Falling off the island respawns the traveler at the start (HitAndSetTransform + TeleportGuard)
- PASS [Stage 1] Walking reaches requested speed on the first physics tick
- PASS [Stage 1] Reversing changes direction on the next physics tick
- PASS [Stage 1] Release stops horizontal motion without coasting
- PASS [Stage 1] Walking on meadow grass shows a rendered cube at the boots
- PASS [Stage 1] Crossed the rope bridge
- PASS [Stage 1] Walking across the rope bridge shows no grass cubes
- PASS [Stage 1] Gate starts closed
- PASS [Stage 1] Crate physically pushed onto the gate plate
- PASS [Stage 1] Rune ball seated in socket opens the gate (HitAndShowHide)
- PASS [Stage 1] Plate pressed down (HitAndPlayAnimation)
- PASS [Stage 1] Walked through the open gate
- PASS [Stage 1] Footstep camera motion stays below 1.3 cm
- PASS [Stage 1] Camera follow uses a short responsive smoothing interval
- PASS [Stage 1] Travel arch reaches the far court
- PASS [Stage 1] Far crossing begins closed
- PASS [Stage 1] Distant mechanisms cannot be operated from the arrival court
- PASS [Stage 1] Walking onto an old station does not solve the new puzzle
- PASS [Stage 1] E turns a nearby wind vane
- PASS [Stage 1] Wildrose also carries one turn across to Bluebell
- PASS [Stage 1] Paused menus block puzzle interactions
- PASS [Stage 1] Reset restores the vane without losing the checkpoint
- PASS [Stage 1] Q resets the coupled vane as well
- PASS [Stage 1] Wildrose faces the eastern garden
- PASS [Stage 1] Bluebell turns independently without disturbing Wildrose
- PASS [Stage 1] The original mechanism unlocks unit calibration while the crossing remains shut
- PASS [Stage 1] The undersized or underweight unit is rejected
- PASS [Stage 1] The oversized or overweight unit is rejected
- PASS [Stage 1] The matching unit completes the calibration
- PASS [Stage 1] Calibration restores both the crossing and the final arch
- PASS [Stage 1] Portal shows the StageCompletePanel
- PASS [Stage 1] Stage marked complete and paused

## Stage 2

- INFO [Stage 2] Fixed timestep 0.0167s
- PASS [Stage 2] Falling off the island respawns the traveler at the start (HitAndSetTransform + TeleportGuard)
- PASS [Stage 2] Bridge starts lowered
- PASS [Stage 2] Switch raises the bridge (HitAndPlayAnimation)
- PASS [Stage 2] Crossed the raised bridge
- PASS [Stage 2] Dispenser button spawns a crate (HitAndClone)
- PASS [Stage 2] Repeated dispenser entries keep one live crate
- PASS [Stage 2] Barrier starts active
- PASS [Stage 2] Crate physically pushed onto the barrier plate
- PASS [Stage 2] Crate on plate lowers the golden barrier
- PASS [Stage 2] E lifts the crate from its pressure plate
- PASS [Stage 2] Lifting a crate releases its plate and closes the barrier
- PASS [Stage 2] Carried crate follows the player with its collision disabled
- PASS [Stage 2] E places the crate back on its matching plate
- PASS [Stage 2] Placed crate reopens the barrier and restores the walking arms
- PASS [Stage 2] Traveler climbed the ramp to the sanctum
- PASS [Stage 2] Travel arch reaches the far court
- PASS [Stage 2] Far crossing begins closed
- PASS [Stage 2] Distant mechanisms cannot be operated from the arrival court
- PASS [Stage 2] E picks up the physical 2 kg weight
- PASS [Stage 2] E places the weight on the tray
- PASS [Stage 2] 2 kg is shown as underweight and the exit stays locked
- PASS [Stage 2] Q recalls weights and clears the scale
- PASS [Stage 2] A lost weight returns automatically
- PASS [Stage 2] E carries the 1 kg weight
- PASS [Stage 2] Falling with a weight preserves checkpoint and returns the item
- PASS [Stage 2] Recalled weight can be carried again
- PASS [Stage 2] 1 kg placed in the outer left socket
- PASS [Stage 2] Player body weight is excluded from the balance
- PASS [Stage 2] E carries the 4 kg weight
- PASS [Stage 2] 4 kg placed in the outer right socket
- PASS [Stage 2] An unbalanced 5 kg load keeps the crossing closed
- PASS [Stage 2] E retrieves the misplaced 4 kg weight
- PASS [Stage 2] 4 kg placed in the inner right socket
- PASS [Stage 2] Position and total weight both balance the tray
- PASS [Stage 2] The original mechanism unlocks unit calibration while the crossing remains shut
- PASS [Stage 2] The undersized or underweight unit is rejected
- PASS [Stage 2] The oversized or overweight unit is rejected
- PASS [Stage 2] The matching unit completes the calibration
- PASS [Stage 2] Calibration restores both the crossing and the final arch
- PASS [Stage 2] Portal shows the StageCompletePanel
- PASS [Stage 2] Stage marked complete and paused

## Stage 3

- INFO [Stage 3] Fixed timestep 0.0167s
- PASS [Stage 3] Falling off the island respawns the traveler at the start (HitAndSetTransform + TeleportGuard)
- PASS [Stage 3] Switch raises the western bridge
- PASS [Stage 3] West crystal collected and seal 1 destroyed (HitAndDestroy)
- PASS [Stage 3] Crossed the eastern rope bridge
- PASS [Stage 3] Crate physically pushed onto the shrine plate
- PASS [Stage 3] Shrine gate opens
- PASS [Stage 3] East crystal collected and seal 2 destroyed
- INFO [Stage 3] jumped at speed 3.2 m/s
- PASS [Stage 3] Traveler landed on the plinth top (y = 2.61)
- PASS [Stage 3] Jumped onto the plinth (CanJump impulse) – crystal 3 collected, seal 3 destroyed
- PASS [Stage 3] HUD objective shows all seals broken
- PASS [Stage 3] Sanctuary bridge is open after all seals are gone
- PASS [Stage 3] Travel arch reaches the far court
- PASS [Stage 3] Far crossing begins closed
- PASS [Stage 3] Distant mechanisms cannot be operated from the arrival court
- PASS [Stage 3] A visit alone does not turn the mirrors
- PASS [Stage 3] A misaligned first mirror interrupts the beam
- PASS [Stage 3] Reset restores the incoming beam at Crescent
- PASS [Stage 3] Rotating Star carries light toward Sun
- PASS [Stage 3] Moonlight reaches the receiver but it stays locked
- PASS [Stage 3] Turning the mirror through the side position breaks the final beam
- PASS [Stage 3] The other face sends gold light into the receiver
- PASS [Stage 3] The original mechanism unlocks unit calibration while the crossing remains shut
- PASS [Stage 3] The undersized or underweight unit is rejected
- PASS [Stage 3] The oversized or overweight unit is rejected
- PASS [Stage 3] The matching unit completes the calibration
- PASS [Stage 3] Calibration restores both the crossing and the final arch
- PASS [Stage 3] Portal shows the FinalCompletePanel
- PASS [Stage 3] Stage marked complete and paused

**Result: 101 checks passed.**
