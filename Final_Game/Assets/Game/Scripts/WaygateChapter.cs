using UnityEngine;

namespace SkyIsle
{
    public class WaygateChapter : MonoBehaviour
    {
        public const float FarLeftSocketX = -0.8f;
        public const float NearRightSocketX = 0.2f;
        public const float FarRightSocketX = 0.9f;
        static readonly float[] SocketOffsets = { FarLeftSocketX, NearRightSocketX, FarRightSocketX };
        const float InteractionRange = 2.4f;
        const float LevelTolerance = 0.18f;

        public int stage;
        public Transform instrument;
        public Transform arrival;
        public GameObject crossing;
        public GameObject exitPortal;
        public GameObject[] signals;
        public string[] stationNames;
        public Transform[] stations;
        public Transform[] rotors;
        public CarryWeight[] weights;
        public Transform scaleTray;
        public LineRenderer[] rays;
        public TextMesh statusLabel;
        public bool Solved { get; private set; }
        public UnitWorkshop Calibration { get; private set; }
        public GuardianPact Pact { get; private set; }
        public bool Entered { get; private set; }
        public int Load { get; private set; }
        public int LitMirrors { get; private set; }
        public bool GoldBeam => LitMirrors == 3 && turns[2] == 2;
        public bool TrayIsLevel => Mathf.Abs(loadMoment) <= LevelTolerance;

        readonly int[] turns = new int[3];
        readonly int[] mirrorTargets = { 0, 1, 0 };
        [SerializeField] Material sunbeamMaterial;
        Material moonbeamMaterial;
        HitAndSetTransform fall;
        PlayerCarry playerCarry;
        LocalCoopSession coop;
        float loadMoment;
        float stableTime;
        string lastPrompt;
        int lastLoad = -1, lastLean;

        string Clue => stage == 1
            ? "Wildrose turns both vanes. Bluebell turns alone. Match the engraved arrows."
            : stage == 2
                ? "Balance a 5 kg load. Stand to one side of the tray to choose a socket."
                : "Guide light from Crescent to Star and Sun. The receiver opens for gold light.";

        void Start()
        {
            coop = GameHUD.Instance.Coop;
            playerCarry = coop ? coop.First : GameObject.FindWithTag("Player").GetComponent<PlayerCarry>();
            Calibration = GetComponentInChildren<UnitWorkshop>();
            Pact = GetComponentInChildren<GuardianPact>(true);
            var portal = GameObject.Find(stage == 3 ? "FinalPortal" : "ExitPortal");
            var oldExit = portal.GetComponent<HitAndShowHide>();
            if (!oldExit || !oldExit.target) throw new System.InvalidOperationException("Chapter completion panel is missing.");
            var exit = exitPortal.GetComponent<HitAndShowHide>();
            if (coop)
            {
                if (exit) Destroy(exit);
                foreach (var trigger in exitPortal.GetComponents<Collider>())
                    if (trigger.isTrigger) { coop.SetExit(trigger, oldExit.target); break; }
            }
            else
            {
                if (!exit) exit = exitPortal.AddComponent<HitAndShowHide>();
                exit.checkType = HitAndShowHide.CheckType.Trigger;
                exit.objectName = "Player";
                exit.target = oldExit.target;
                exit.action = HitAndShowHide.ShowHide.Show;
            }
            oldExit.enabled = false;
            Destroy(oldExit);
            var travel = portal.GetComponent<HitAndSetTransform>();
            if (!travel) travel = portal.AddComponent<HitAndSetTransform>();
            travel.checkType = HitAndSetTransform.CheckType.Trigger;
            travel.objectName = "Player";
            travel.onSelf = true;
            travel.space = HitAndSetTransform.Space.World;
            travel.position = arrival.position + Vector3.up * 0.55f;
            foreach (var receiver in GameObject.Find("FallRespawnZone").GetComponents<HitAndSetTransform>())
                if (receiver.objectName == "Player") fall = receiver;
            crossing.SetActive(false);
            exitPortal.SetActive(false);
            if (stage == 3)
            {
                turns[2] = 3;
                moonbeamMaterial = rays[2].sharedMaterial;
            }
            Refresh();
        }

        public void Arrive()
        {
            if (Entered) return;
            Entered = true;
            if (fall) fall.position = arrival.position + Vector3.up * 0.55f;
            if (coop) coop.RallyAt(arrival);
            GameHUD.Instance.SetObjective(Clue);
            GameHUD.Instance.ShowHint("Checkpoint saved. " + Clue, 9f);
        }

        internal void MoveTeamCheckpoint(Transform point)
        {
            if (fall) fall.position = point.position + Vector3.up * 0.55f;
            coop.RallyAt(point);
        }

        public void Press(int station)
        {
            // Numbered floor triggers are retained as serialized course examples.
            // Puzzle actions now require a deliberate nearby E interaction.
            if (station < 0) Arrive();
        }

        public bool Interact() => Interact(playerCarry);

        public bool Interact(PlayerCarry actor)
        {
            if (!Entered || Solved || Time.timeScale == 0f || !actor) return false;
            if (stage == 2) return actor.TryInteract();
            int closest = NearbyStation(actor.transform.position);
            if (closest < 0) return false;
            turns[closest] = (turns[closest] + 1) % 4;
            if (stage == 1 && closest == 0) turns[1] = (turns[1] + 1) % 4;
            GameHUD.Instance.PlayClick();
            Refresh();
            bool correct = stage == 1
                ? turns[0] == 1 && turns[1] == 3
                : GoldBeam;
            if (correct) Complete();
            else if (stage == 1 && closest == 0)
                GameHUD.Instance.ShowHint("Wildrose sent a turn across to Bluebell.", 4f);
            else if (stage == 3 && LitMirrors == 3)
                GameHUD.Instance.ShowHint("Moonlight reaches the lock. Turn Sun twice to send gold light.", 7f);
            return true;
        }

        int NearbyStation(Vector3 position)
        {
            int closest = -1;
            float distance = InteractionRange * InteractionRange;
            for (int i = 0; i < stations.Length; i++)
            {
                float candidate = (position - stations[i].position).sqrMagnitude;
                if (candidate >= distance) continue;
                closest = i;
                distance = candidate;
            }
            return closest;
        }

        internal Vector3 TrayPlacement(Vector3 playerPosition, float weightHalfHeight)
            => scaleTray.TransformPoint(SocketOffsets[TraySocket(playerPosition)], 0.24f + weightHalfHeight, 0f);

        internal char TraySocketLabel(Vector3 playerPosition) => (char)('A' + TraySocket(playerPosition));

        int TraySocket(Vector3 playerPosition)
        {
            float x = scaleTray.InverseTransformPoint(playerPosition).x;
            if (x < (FarLeftSocketX + NearRightSocketX) * 0.5f) return 0;
            return x < (NearRightSocketX + FarRightSocketX) * 0.5f ? 1 : 2;
        }

        public void ResetPuzzle()
        {
            if (!Entered || Solved || Time.timeScale == 0f) return;
            foreach (var weight in weights) weight.Recall();
            System.Array.Clear(turns, 0, turns.Length);
            if (stage == 3) turns[2] = 3;
            stableTime = 0f;
            Load = 0;
            loadMoment = 0f;
            lastLoad = -1;
            Refresh();
            GameHUD.Instance.ShowHint("Puzzle reset. " + Clue, 7f);
        }

        void Complete()
        {
            Solved = true;
            if (Calibration) Calibration.BeginCalibration();
            else OpenCrossing();
        }

        internal void OpenCrossing()
        {
            if (coop && !Pact)
                throw new System.InvalidOperationException("Co-op court is missing from chapter " + stage);
            if (coop && !Pact.Unlocked)
            {
                Pact.Begin(this, coop);
                return;
            }
            crossing.SetActive(true);
            exitPortal.SetActive(true);
            GameHUD.Instance.SetObjective(coop ? "The causeway is restored. Both players must enter the final arch."
                : "The causeway is restored. Cross to the final arch.");
            GameHUD.Instance.ShowHint("Mechanism locked in place. Your checkpoint keeps this progress.", 5f);
            GameHUD.Instance.PlayPickup();
        }

        void Update()
        {
#if UNITY_EDITOR
            if (GameFlow.IsCoopCourtPreview && coop && !Entered)
            {
                Entered = true;
                Solved = true;
                if (Calibration) Calibration.gameObject.SetActive(false);
                OpenCrossing();
            }
#endif
            if (!playerCarry || !Entered || Time.timeScale == 0f) return;
            if (Solved) return;
            ReadInteraction(playerCarry);
            if (coop) ReadInteraction(coop.Second);
            if (Input.GetKeyDown(KeyCode.Q)) ResetPuzzle();
            if (stage == 2) { UpdateScale(); return; }
            string prompt = InteractionPrompt(playerCarry);
            if (prompt.Length == 0 && coop) prompt = InteractionPrompt(coop.Second);
            if (prompt != lastPrompt)
            {
                lastPrompt = prompt;
                if (prompt.Length > 0) GameHUD.Instance.ShowHint(prompt, 30f);
                else GameHUD.Instance.ShowHint(Clue, 5f);
            }
        }

        void ReadInteraction(PlayerCarry actor)
        {
            if (Input.GetKeyDown(actor.Movement.InteractKey) && !actor.ConsumedThisFrame) Interact(actor);
        }

        string InteractionPrompt(PlayerCarry actor)
        {
            int station = actor.Held ? -1 : NearbyStation(actor.transform.position);
            return station < 0 ? "" : $"{actor.Movement.InteractLabel} turn {stationNames[station]} | Q reset";
        }

        void UpdateScale()
        {
            int total = 0;
            float moment = 0f;
            bool settled = true;
            foreach (var weight in weights)
            {
                Vector3 p = scaleTray.InverseTransformPoint(weight.transform.position);
                if (!weight.IsCarried && Mathf.Abs(p.x) < 1.2f && Mathf.Abs(p.z) < 0.8f && p.y > 0.05f && p.y < 0.85f)
                {
                    total += weight.kilograms;
                    moment += weight.kilograms * p.x;
                    settled &= weight.GetComponent<Rigidbody>().linearVelocity.sqrMagnitude < 0.08f;
                }
            }
            Load = total;
            loadMoment = moment;
            int lean = TrayIsLevel ? 0 : moment < 0f ? -1 : 1;
            stableTime = total == 5 && lean == 0 && settled ? stableTime + Time.deltaTime : 0f;
            if (lastLoad != total || lastLean != lean)
            {
                lastLoad = total;
                lastLean = lean;
                Refresh();
            }
            if (stableTime > 0.65f) Complete();
        }

        void Refresh()
        {
            for (int i = 0; i < rotors.Length; i++)
                rotors[i].localRotation = Quaternion.Euler(0f, turns[i] * 90f, 0f);
            if (stage == 3) UpdateBeams();
            for (int i = 0; i < signals.Length; i++)
                signals[i].SetActive(stage == 1 ? turns[i] == (i == 0 ? 1 : 3)
                    : stage == 2 ? Load == 5 && TrayIsLevel : i < LitMirrors);
            if (stage == 2 && instrument)
                instrument.localRotation = Quaternion.Euler(0, 0, Mathf.Clamp(-loadMoment * 7f, -24f, 24f));
            if (statusLabel)
                statusLabel.text = stage == 2 ? $"{Load} / 5 kg  ·  {ScaleReading()}"
                    : stage == 1 ? "Match the arrows on both vanes" : $"Beam reaches {LitMirrors} / 3 mirrors";
        }

        string ScaleReading()
        {
            if (Load == 0) return "EMPTY";
            if (TrayIsLevel) return "LEVEL";
            return loadMoment < 0f ? "LEFT HEAVY" : "RIGHT HEAVY";
        }

        void UpdateBeams()
        {
            LitMirrors = 0;
            for (int i = 0; i < rays.Length; i++)
            {
                var ray = rays[i];
                bool lit = LitMirrors == i;
                ray.enabled = lit;
                Vector3 start = stations[i].position + Vector3.up * 1.55f;
                Vector3 incoming = i == 0 ? transform.TransformDirection(Vector3.left)
                    : (start - (stations[i - 1].position + Vector3.up * 1.55f)).normalized;
                Vector3 normal = transform.TransformDirection(Quaternion.Euler(0,45f+turns[i]*90f,0)*Vector3.forward);
                Vector3 direction = Vector3.Reflect(incoming, normal);
                bool aligned = turns[i] % 2 == mirrorTargets[i];
                Vector3 end = i < 2 ? stations[i + 1].position + Vector3.up * 1.55f
                    : transform.TransformPoint(0f,1.55f,12f);
                ray.SetPosition(0,start);
                ray.SetPosition(1,aligned ? end : start + direction*4f);
                if (lit && aligned) LitMirrors++;
            }
            rays[2].sharedMaterial = GoldBeam && sunbeamMaterial ? sunbeamMaterial : moonbeamMaterial;
        }
    }
}
