using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle.Testing
{
    /// <summary>
    /// Automated play-mode test used by Tools > Puzzle Game > Run Automated Playtest.
    /// Drives the production walking and jump inputs through the level solutions.
    /// If a physical crate push fails it says so and teleports the crate, so wiring can still be checked.
    /// </summary>
    public class AutoPlaytest : MonoBehaviour
    {
        public static readonly List<string> Log = new List<string>();
        public static bool Finished;
        public static bool Passed = true;
        public static int Stage;

        TravelerMovement walker;
        CanJump jumper;
        Vector2 driveInput;
        Rigidbody playerBody;
        Transform level;
        bool lastWalkOk;
        Transform chipPool;
        int grassFrames, bridgeFrames, bridgeChipFrames;
        float largestWalkBob;

        IEnumerator Start()
        {
            Stage = GameFlow.CurrentStage;
            yield return null;
            yield return new WaitForFixedUpdate();
            var p = GameObject.Find("Player");
            level = GameObject.Find("Level").transform;
            if (p == null || level == null) { Check(false, "Player/Level found"); Done(); yield break; }
            playerBody = p.GetComponent<Rigidbody>();
            walker = p.GetComponent<TravelerMovement>();
            jumper = p.GetComponent<CanJump>();
            Note($"Fixed timestep {Time.fixedDeltaTime:0.0000}s");

            float started = Time.realtimeSinceStartup;
            IEnumerator routine = Stage == 1 ? Stage1() : Stage == 2 ? Stage2() : Stage3();
            while (true)
            {
                bool more;
                try { more = routine.MoveNext(); }
                catch (System.Exception e) { Check(false, "Exception: " + e.Message); break; }
                if (!more) break;
                if (Time.realtimeSinceStartup - started > 420f) { Check(false, "Stage test timed out"); break; }
                yield return routine.Current;
            }
            Done();
        }

        void Done()
        {
            Finished = true;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        // ------------------------------------------------------------------ helpers
        void Check(bool cond, string msg)
        {
            Log.Add((cond ? "PASS" : "FAIL") + $" [Stage {Stage}] {msg}");
            Debug.Log("[Playtest] " + Log[Log.Count - 1]);
            if (!cond) Passed = false;
        }

        void Note(string msg) { Log.Add($"INFO [Stage {Stage}] {msg}"); Debug.Log("[Playtest] " + Log[Log.Count - 1]); }

        Vector3 WP(string name)
        {
            var t = level.Find("_SolutionWaypoints/" + name);
            if (t == null) throw new System.Exception("Waypoint missing: " + name);
            return t.position;
        }

        Transform Find(string path) => level.Find(path);

        void Drive(Vector3 desiredVel)
        {
            driveInput = new Vector2(desiredVel.x, desiredVel.z) / walker.walkSpeed;
            walker.SetMoveInput(driveInput);
        }

        // The test supplies input after the normal keyboard poll each rendered frame.
        void LateUpdate()
        {
            if (walker)
            {
                walker.SetMoveInput(driveInput);
                largestWalkBob=Mathf.Max(largestWalkBob,walker.GetComponentInChildren<TrailKeeper>().StepCameraOffset.magnitude);
            }
            if (!chipPool || driveInput.sqrMagnitude < 0.02f) return;
            bool visible = false;
            foreach (Transform chip in chipPool)
                if (chip.gameObject.activeSelf && chip.GetComponent<MeshFilter>().sharedMesh && chip.GetComponent<MeshRenderer>().sharedMaterial)
                    visible = true;
            Vector3 p = level.InverseTransformPoint(playerBody.position);
            if (p.x < -1.25f && p.z < 2.6f && visible) grassFrames++;
            if (p.z > 7.7f && p.z < 10.6f && Mathf.Abs(p.x) < 0.8f)
            {
                bridgeFrames++;
                if (visible) bridgeChipFrames++;
            }
        }

        IEnumerator WalkTo(string wp, float timeout = 20f, float arrive = 0.6f) => WalkToPos(WP(wp), wp, timeout, arrive);

        IEnumerator WalkToPos(Vector3 target, string label, float timeout = 20f, float arrive = 0.6f)
        {
            float t = 0f;
            lastWalkOk = false;
            while (t < timeout)
            {
                Vector3 d = target - playerBody.position; d.y = 0f;
                if (d.magnitude < arrive || (GameHUD.Instance != null && GameHUD.Instance.IsCompleted)) { lastWalkOk = true; break; }
                Drive(Vector3.ClampMagnitude(d * 1.6f, 4.5f));
                t += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }
            if (GameHUD.Instance != null && GameHUD.Instance.IsCompleted) yield break;
            for (int i = 0; i < 20; i++) { Drive(Vector3.zero); yield return new WaitForFixedUpdate(); }
            if (!lastWalkOk) Check(false, $"Traveler reached {label} (stuck at {playerBody.position})");
        }

        IEnumerator Wait(float seconds) { yield return new WaitForSeconds(seconds); }

        IEnumerator PushCrate(Transform crate, Transform plate, string label)
        {
            Vector3 target = plate.position;
            float t = 0f;
            bool ok = false;
            Vector3 crateStart = crate != null ? crate.position : Vector3.zero;
            float nextDiag = 5f;
            while (t < 25f && crate != null)
            {
                Vector3 toPlate = target - crate.position; toPlate.y = 0f;
                // success = crate centre well inside the plate's 1.5 m trigger
                if (toPlate.magnitude < 0.45f) { ok = true; break; }
                Vector3 dir = toPlate.normalized;
                Vector3 rel = playerBody.position - crate.position; rel.y = 0f;
                float along = Vector3.Dot(rel, dir);
                Vector3 lat = rel - along * dir;
                Vector3 desired;
                if (along > -0.75f)
                {
                    // playerBody is beside or in front of the crate: go around on its own side
                    Vector3 side = lat.sqrMagnitude > 0.01f ? lat.normalized : Vector3.Cross(Vector3.up, dir);
                    Vector3 wp = along > -0.2f ? crate.position + side * 1.4f - dir * 0.2f : crate.position - dir * 1.3f;
                    Vector3 e = wp - playerBody.position; e.y = 0f;
                    desired = Vector3.ClampMagnitude(e * 2f, 2.5f);
                }
                else if (lat.magnitude > 0.3f)
                {
                    Vector3 e = (crate.position - dir * 1.2f) - playerBody.position; e.y = 0f;
                    desired = Vector3.ClampMagnitude(e * 2f, 2f);
                }
                else
                {
                    desired = dir * Mathf.Clamp(toPlate.magnitude * 1.2f, 0.5f, 2f) - lat * 2f;
                }
                Drive(desired);
                t += Time.fixedDeltaTime;
                if (t > nextDiag)
                {
                    nextDiag += 5f;
                    Note($"push diag t={t:0}s crate {crate.position} (start {crateStart}) playerBody {playerBody.position} dist {toPlate.magnitude:0.00}");
                }
                yield return new WaitForFixedUpdate();
            }
            for (int i = 0; i < 40; i++) { Drive(Vector3.zero); yield return new WaitForFixedUpdate(); }
            if (ok) Check(true, $"Crate physically pushed onto {label}");
            else
            {
                Note($"Physical push onto {label} did not finish within 25 s – teleporting the crate to keep testing the wiring");
                Check(false, $"Crate physically pushed onto {label}");
                if (crate != null)
                {
                    crate.position = target + Vector3.up * 0.6f;
                    crate.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                }
            }
            yield return Wait(0.6f);
        }

        IEnumerator RespawnTest()
        {
            Vector3 start = playerBody.position;
            playerBody.transform.position = new Vector3(start.x, -16f, start.z);
            yield return Wait(1.2f);
            Check((playerBody.position - start).magnitude < 1.5f && playerBody.linearVelocity.magnitude < 2f, "Falling off the island respawns the traveler at the start (HitAndSetTransform + TeleportGuard)");
        }

        IEnumerator CompleteWaygates()
        {
            var chapter = Object.FindFirstObjectByType<WaygateChapter>();
            var wp = WP("WP_Portal");
            float until = Time.realtimeSinceStartup + 18;
            while (!chapter.Entered && Time.realtimeSinceStartup < until)
            {
                Vector3 d = wp - playerBody.position;
                d.y = 0;
                Drive(Vector3.ClampMagnitude(d * 2, 3.5f));
                yield return new WaitForFixedUpdate();
            }
            Check(chapter.Entered, "Travel arch reaches the far court");
            if (!chapter.Entered) yield break;
            Check(!chapter.crossing.activeSelf, "Far crossing begins closed");
            Drive(Vector3.zero);
            Check(!chapter.Interact(), "Distant mechanisms cannot be operated from the arrival court");
            if (Stage == 1)
            {
                yield return WalkToPos(chapter.stations[0].position, "Wildrose wind vane", 20f, 0.85f);
                Check(!chapter.Solved, "Walking onto an old station does not solve the new puzzle");
                Check(chapter.Interact(), "E turns a nearby wind vane");
                Check(Quaternion.Angle(chapter.rotors[1].localRotation, Quaternion.Euler(0, 90f, 0)) < 1f,
                    "Wildrose also carries one turn across to Bluebell");
                Time.timeScale=0f;
                Check(!chapter.Interact(), "Paused menus block puzzle interactions");
                Time.timeScale=1f;

                chapter.ResetPuzzle();
                Check(!chapter.signals[0].activeSelf, "Reset restores the vane without losing the checkpoint");
                Check(Quaternion.Angle(chapter.rotors[1].localRotation, Quaternion.identity) < 1f,
                    "Q resets the coupled vane as well");
                Check(chapter.Interact(), "Wildrose faces the eastern garden");
                yield return WalkToPos(chapter.transform.TransformPoint(0,0,0), "windmill hub");
                yield return WalkToPos(chapter.stations[1].position, "Bluebell wind vane", 20f, 0.85f);
                chapter.Interact();
                Check(!chapter.Solved && chapter.signals[0].activeSelf, "Bluebell turns independently without disturbing Wildrose");
                chapter.Interact();
                yield return WalkToPos(chapter.transform.TransformPoint(0,0,0), "windmill hub");
            }
            else if (Stage == 2)
            {
                // Try a wrong weight first. It stays editable and cannot prematurely unlock the exit.
                yield return WalkToPos(chapter.stations[1].position, "2 kg weight", 20f, 0.85f);
                Check(chapter.Interact() && chapter.weights[1].IsCarried, "E picks up the physical 2 kg weight");
                yield return WalkToPos(chapter.transform.TransformPoint(0,0,0), "weigh house");
                Check(chapter.Interact(), "E places the weight on the tray");
                yield return Wait(1.2f);
                Check(chapter.Load==2 && !chapter.Solved, "2 kg is shown as underweight and the exit stays locked");
                chapter.ResetPuzzle();
                yield return Wait(0.4f);
                Check(chapter.Load==0 && !chapter.weights[1].IsCarried, "Q recalls weights and clears the scale");
                // A fallen weight returns to its own island.
                Vector3 home=chapter.weights[0].transform.position;
                chapter.weights[0].transform.position=home+Vector3.down*8f;
                yield return Wait(0.5f);
                Check(Vector3.Distance(home,chapter.weights[0].transform.position)<0.5f, "A lost weight returns automatically");

                yield return WalkToPos(chapter.stations[0].position, "1 kg weight", 20f, 0.85f);
                Check(chapter.Interact() && chapter.weights[0].IsCarried, "E carries the 1 kg weight");
                playerBody.transform.position+=Vector3.down*18f;
                yield return Wait(1.3f);
                Check(chapter.Entered && !chapter.weights[0].IsCarried && Vector3.Distance(home,chapter.weights[0].transform.position)<0.5f, "Falling with a weight preserves checkpoint and returns the item");
                yield return WalkToPos(chapter.stations[0].position, "recover 1 kg", 20f, 0.85f);
                Check(chapter.Interact() && chapter.weights[0].IsCarried, "Recalled weight can be carried again");

                yield return WalkToPos(chapter.scaleTray.TransformPoint(WaygateChapter.FarLeftSocketX, 0, -1.65f),
                    "socket A", 20f, 0.14f);
                Check(chapter.Interact(), "1 kg placed in the outer left socket");
                yield return Wait(0.8f);
                Check(chapter.Load==1 && !chapter.Solved, "Player body weight is excluded from the balance");
                yield return WalkToPos(chapter.transform.TransformPoint(-15,0,0), "west crossing");
                yield return WalkToPos(chapter.stations[2].position, "4 kg weight", 20f, 0.85f);
                Check(chapter.Interact() && chapter.weights[2].IsCarried, "E carries the 4 kg weight");
                yield return WalkToPos(chapter.transform.TransformPoint(0,0,15), "Copper Court");
                yield return WalkToPos(chapter.transform.TransformPoint(0,0,0), "weigh house");
                yield return WalkToPos(chapter.scaleTray.TransformPoint(WaygateChapter.FarRightSocketX, 0, -1.65f),
                    "socket C", 20f, 0.14f);
                Check(chapter.Interact(), "4 kg placed in the outer right socket");
                yield return Wait(1.3f);
                Check(chapter.Load == 5 && !chapter.TrayIsLevel && !chapter.Solved,
                    "An unbalanced 5 kg load keeps the crossing closed");
                Check(chapter.Interact() && chapter.weights[2].IsCarried, "E retrieves the misplaced 4 kg weight");
                yield return WalkToPos(chapter.scaleTray.TransformPoint(WaygateChapter.NearRightSocketX, 0, -1.65f),
                    "socket B", 20f, 0.14f);
                Check(chapter.Interact(), "4 kg placed in the inner right socket");
                yield return Wait(1.3f);
                Check(chapter.Load == 5 && chapter.TrayIsLevel, "Position and total weight both balance the tray");
                yield return WalkToPos(chapter.transform.TransformPoint(0,0,15), "exit approach");
            }
            else
            {
                yield return WalkToPos(chapter.stations[0].position, "Crescent mirror", 20f, 0.85f);
                Check(!chapter.Solved, "A visit alone does not turn the mirrors");
                chapter.Interact();
                Check(chapter.LitMirrors==0, "A misaligned first mirror interrupts the beam");
                chapter.ResetPuzzle();
                Check(chapter.LitMirrors==1, "Reset restores the incoming beam at Crescent");
                yield return WalkToPos(chapter.stations[1].position, "Star mirror", 20f, 0.85f);
                Check(chapter.Interact() && chapter.LitMirrors==2, "Rotating Star carries light toward Sun");
                yield return WalkToPos(chapter.stations[2].position, "Sun mirror", 20f, 0.85f);
                var moonbeam = chapter.rays[2].sharedMaterial;
                Check(chapter.Interact() && chapter.LitMirrors == 3 && !chapter.GoldBeam && !chapter.Solved,
                    "Moonlight reaches the receiver but it stays locked");
                Check(chapter.Interact() && chapter.LitMirrors == 2,
                    "Turning the mirror through the side position breaks the final beam");
                Check(chapter.Interact() && chapter.GoldBeam && chapter.rays[2].sharedMaterial != moonbeam,
                    "The other face sends gold light into the receiver");
            }
            var calibration = chapter.Calibration;
            Check(chapter.Solved && calibration && !chapter.crossing.activeSelf,
                "The original mechanism unlocks unit calibration while the crossing remains shut");
            if (!calibration) yield break;
            yield return WalkToPos(calibration.ActiveConsole.TransformPoint(-0.6f, 0f, 0f), "unit pedestal", 20f, 0.6f);
            Check(!calibration.Confirm() && !chapter.crossing.activeSelf, "The undersized or underweight unit is rejected");
            Check(calibration.Cycle() && calibration.Cycle() && !calibration.Confirm() && !chapter.crossing.activeSelf,
                "The oversized or overweight unit is rejected");
            Check(calibration.ResetSelection() && calibration.Cycle() && calibration.Confirm(),
                "The matching unit completes the calibration");
            Check(calibration.SolvedCount == 1 && chapter.crossing.activeSelf && chapter.exitPortal.activeSelf,
                "Calibration restores both the crossing and the final arch");
            Vector3 target = chapter.exitPortal.transform.position;
            until = Time.realtimeSinceStartup + 20;
            while (!GameHUD.Instance.IsCompleted && Time.realtimeSinceStartup < until)
            {
                Vector3 d = target - playerBody.position;
                d.y = 0;
                Drive(Vector3.ClampMagnitude(d * 2, 4));
                yield return null;
            }
        }

        IEnumerator ExpectComplete()
        {
            yield return new WaitForSecondsRealtime(1f);
            var hud = GameHUD.Instance;
            var panel = hud.finalCompletePanel != null ? hud.finalCompletePanel : hud.stageCompletePanel;
            Check(panel != null && panel.activeSelf, "Portal shows the " + (panel != null ? panel.name : "completion panel"));
            Check(Time.timeScale == 0f && hud.IsCompleted, "Stage marked complete and paused");
        }

        bool Raised(string moverPath)
        {
            var m = Find(moverPath);
            return m != null && m.localPosition.y > -0.05f;
        }

        // ------------------------------------------------------------------ stage scripts
        IEnumerator Stage1()
        {
            yield return RespawnTest();
            Drive(Vector3.right * walker.walkSpeed);
            yield return new WaitForFixedUpdate();
            Check(playerBody.linearVelocity.x > walker.walkSpeed * 0.9f, "Walking reaches requested speed on the first physics tick");
            Drive(Vector3.left * walker.walkSpeed);
            yield return new WaitForFixedUpdate();
            Check(playerBody.linearVelocity.x < -walker.walkSpeed * 0.9f, "Reversing changes direction on the next physics tick");
            Drive(Vector3.zero);
            yield return new WaitForFixedUpdate();
            Check(new Vector2(playerBody.linearVelocity.x, playerBody.linearVelocity.z).magnitude < 0.05f, "Release stops horizontal motion without coasting");
            chipPool = walker.transform.Find("Grass footsteps");
            yield return WalkToPos(level.TransformPoint(-2f, 0f, -2.4f), "meadow grass", 10f, 0.25f);
            yield return WalkToPos(level.TransformPoint(-2f, 0f, 1.8f), "meadow footstep trail", 12f, 0.25f);
            Check(grassFrames > 0, "Walking on meadow grass shows a rendered cube at the boots");
            yield return WalkToPos(level.TransformPoint(0f, 0f, 1.8f), "return to the paved path", 10f, 0.3f);
            yield return WalkTo("WP_BridgeStart");
            yield return WalkTo("WP_BridgeEnd");
            Check(lastWalkOk, "Crossed the rope bridge");
            Check(bridgeFrames > 0 && bridgeChipFrames == 0, "Walking across the rope bridge shows no grass cubes");
            chipPool = null;
            yield return WalkTo("WP_BehindCrate");
            var gate = Find("Puzzle/Gate");
            Check(gate.Find("Closed").gameObject.activeSelf, "Gate starts closed");
            yield return PushCrate(Find("Puzzle/RuneBall"), Find("Puzzle/PressurePlate_Gate"), "the gate plate");
            Check(!gate.Find("Closed").gameObject.activeSelf && gate.Find("Open").gameObject.activeSelf, "Rune ball seated in socket opens the gate (HitAndShowHide)");
            Check(Find("Puzzle/PressurePlate_Gate/Mover").localPosition.y < -0.03f, "Plate pressed down (HitAndPlayAnimation)");
            yield return WalkTo("WP_AfterPush");
            yield return WalkTo("WP_GateFront");
            yield return WalkTo("WP_GateBack");
            Check(lastWalkOk, "Walked through the open gate");
            Check(largestWalkBob>0.001f && largestWalkBob<0.013f, "Footstep camera motion stays below 1.3 cm");
            Check(Camera.main.GetComponent<CameraFollow>().followSmoothTime<=0.1f, "Camera follow uses a short responsive smoothing interval");
            yield return CompleteWaygates();
            yield return ExpectComplete();
        }

        IEnumerator Stage2()
        {
            yield return RespawnTest();
            Check(!Raised("Puzzle/RisingBridge/Mover"), "Bridge starts lowered");
            yield return WalkTo("WP_Switch", 20f, 0.3f);
            yield return Wait(2f);
            Check(Raised("Puzzle/RisingBridge/Mover"), "Switch raises the bridge (HitAndPlayAnimation)");
            yield return WalkTo("WP_BridgeStart");
            yield return WalkTo("WP_BridgeEnd");
            Check(lastWalkOk, "Crossed the raised bridge");
            yield return WalkTo("WP_DispenserButton", 15f, 0.3f);
            yield return Wait(1.8f);
            var clone = GameObject.Find("Crate(Clone)");
            Check(clone != null, "Dispenser button spawns a crate (HitAndClone)");
            yield return WalkTo("WP_BridgeEnd");
            yield return WalkTo("WP_DispenserButton", 15f, 0.3f);
            yield return Wait(0.5f);
            int count=0;
            foreach (var body in Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
                if(body.name=="Crate(Clone)") count++;
            Check(count==1, "Repeated dispenser entries keep one live crate");

            yield return WalkTo("WP_BehindCrate", 10f, 0.4f);
            var barrierField = Find("Puzzle/Barrier/Field");
            Check(barrierField.gameObject.activeSelf, "Barrier starts active");
            if (clone != null) yield return PushCrate(clone.transform, Find("Puzzle/PressurePlate_Barrier"), "the barrier plate");
            Check(!barrierField.gameObject.activeSelf, "Crate on plate lowers the golden barrier");
            var carry=walker.GetComponent<PlayerCarry>();
            Vector3 side=Find("Puzzle/PressurePlate_Barrier").position+level.right*1.4f;
            yield return WalkToPos(side, "crate lifting position", 12f, 0.25f);
            Check(carry.TryInteract() && carry.Held==clone.GetComponent<CarryWeight>(), "E lifts the crate from its pressure plate");
            yield return Wait(0.3f);
            Check(barrierField.gameObject.activeSelf, "Lifting a crate releases its plate and closes the barrier");
            yield return WalkToPos(side+level.forward*0.5f, "carry crate beside plate", 10f, 0.2f);
            Check(carry.Held && carry.Held.IsCarried && !carry.Held.GetComponent<Collider>().enabled,
                "Carried crate follows the player with its collision disabled");
            Check(carry.TryInteract() && !carry.Held, "E places the crate back on its matching plate");
            yield return Wait(0.8f);
            Check(!barrierField.gameObject.activeSelf && !walker.GetComponentInChildren<TrailKeeper>().IsCarrying,
                "Placed crate reopens the barrier and restores the walking arms");

            yield return WalkTo("WP_AfterPush");
            yield return WalkTo("WP_BarrierFront");
            yield return WalkTo("WP_RampBottom");
            yield return WalkTo("WP_RampTop", 20f);
            Check(lastWalkOk && playerBody.position.y > 1.2f, "Traveler climbed the ramp to the sanctum");
            yield return CompleteWaygates();
            yield return ExpectComplete();
        }

        IEnumerator Stage3()
        {
            yield return RespawnTest();
            var seals = new[] { Find("Puzzle/RuneSeal_1"), Find("Puzzle/RuneSeal_2"), Find("Puzzle/RuneSeal_3") };

            // west crystal: switch + rising bridge
            yield return WalkTo("WP_Switch", 20f, 0.3f);
            yield return Wait(2f);
            Check(Raised("Puzzle/RisingBridge_West/Mover"), "Switch raises the western bridge");
            yield return WalkTo("WP_WestBridgeStart");
            yield return WalkTo("WP_WestBridgeEnd");
            yield return WalkTo("WP_CrystalWest", 10f, 0.4f);
            yield return Wait(0.3f);
            Check(Find("Puzzle/RuneCrystal_West") == null && seals[0] == null, "West crystal collected and seal 1 destroyed (HitAndDestroy)");

            // east crystal: crate + plate + gate
            yield return WalkTo("WP_WestBridgeEnd");
            yield return WalkTo("WP_WestBridgeStart");
            yield return WalkTo("WP_HubCenter");
            yield return WalkTo("WP_EastBridgeStart");
            yield return WalkTo("WP_EastBridgeEnd");
            Check(lastWalkOk, "Crossed the eastern rope bridge");
            yield return WalkTo("WP_BehindCrate", 12f, 0.4f);
            yield return PushCrate(Find("Puzzle/Crate"), Find("Puzzle/PressurePlate_Gate"), "the shrine plate");
            Check(!Find("Puzzle/Gate/Closed").gameObject.activeSelf, "Shrine gate opens");
            yield return WalkTo("WP_GateFront");
            yield return WalkTo("WP_CrystalEast", 10f, 0.4f);
            yield return Wait(0.3f);
            Check(Find("Puzzle/RuneCrystal_East") == null && seals[1] == null, "East crystal collected and seal 2 destroyed");

            // plinth crystal: jump
            yield return WalkTo("WP_GateFront");
            yield return WalkTo("WP_EastBridgeEnd");
            yield return WalkTo("WP_EastBridgeStart");
            yield return WalkTo("WP_PlinthApproach", 15f, 0.4f);
            // running jump: roll toward the plinth and press "jump" ~2.3 m before its centre
            {
                Vector3 top = WP("WP_PlinthTop");
                bool jumped = false;
                float tj = 0f;
                while (tj < 8f)
                {
                    Vector3 d = top - playerBody.position; d.y = 0f;
                    if (!jumped && d.magnitude < 2.4f) { jumper.RequestJump(); jumped = true; Note($"jumped at speed {playerBody.linearVelocity.magnitude:0.0} m/s"); }
                    if (jumped && d.magnitude < 0.6f && playerBody.position.y > top.y + 0.3f) break;
                    Drive(Vector3.ClampMagnitude(d.normalized * 3.2f, 3.2f));
                    tj += Time.fixedDeltaTime;
                    yield return new WaitForFixedUpdate();
                }
                for (int i = 0; i < 20; i++) { Drive(Vector3.zero); yield return new WaitForFixedUpdate(); }
                Check(playerBody.position.y > top.y + 0.3f, $"Traveler landed on the plinth top (y = {playerBody.position.y:0.00})");
            }
            yield return Wait(0.4f);
            Check(Find("Puzzle/RuneCrystal_Plinth") == null && seals[2] == null, "Jumped onto the plinth (CanJump impulse) – crystal 3 collected, seal 3 destroyed");
            Check(GameHUD.Instance.objectiveLabel.text.Contains("All seals"), "HUD objective shows all seals broken");

            // final portal
            yield return WalkTo("WP_PlinthExit");
            yield return WalkTo("WP_NorthBridgeStart");
            yield return WalkTo("WP_NorthBridgeEnd");
            Check(lastWalkOk, "Sanctuary bridge is open after all seals are gone");
            yield return CompleteWaygates();
            yield return ExpectComplete();
        }
    }
}
