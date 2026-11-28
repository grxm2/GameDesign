using UnityEngine;

namespace SkyIsle
{
    public sealed class GuardianPact : MonoBehaviour
    {
        enum Step { Entry, FirstCrossing, ReturnCrossing, Complete }

        static readonly string[] Glyphs = { "SUN", "MOON", "STAR" };
        static readonly int[] Answer = { 2, 1, 0 };

        public Transform entry;
        public Transform departure;
        public Transform courtSpawn;
        public GameObject court;
        public Transform startSwitch;
        public Transform firstConsole;
        public Transform farSwitch;
        public Transform secondConsole;
        public GameObject firstBridge;
        public GameObject secondBridge;
        public GameObject startGlow;
        public GameObject farGlow;
        public GameObject answerClue;
        public WaygateSign dial;

        public bool Unlocked => step == Step.Complete;
        bool IsForest => chapter.stage == 1;
        bool UsesDial => chapter.stage == 3;
        PlayerCarry FirstRunner => chapter.stage == 2 ? team.First : team.Second;
        PlayerCarry SecondRunner => chapter.stage == 2 ? team.Second : team.First;
        string FirstRole => chapter.stage == 2 ? "Ember" : "Tide";
        string SecondRole => chapter.stage == 2 ? "Tide" : "Ember";

        Step step;
        LocalCoopSession team;
        WaygateChapter chapter;
        int selectedGlyph;
        int matched;
        float held;

        internal void Begin(WaygateChapter owner, LocalCoopSession players)
        {
            if (team) return;
            team = players;
            chapter = owner;
            gameObject.SetActive(true);
#if UNITY_EDITOR
            if (GameFlow.IsCoopCourtPreview)
            {
                EnterCourt();
                return;
            }
#endif
            GameHUD.Instance.SetObjective("Bring Ember and Tide to the team arch.");
            GameHUD.Instance.ShowHint("The team arch opens when both guardians stand beside it.", 6f);
        }

        void Update()
        {
            if (!team || Unlocked || Time.timeScale == 0f) return;
            if (step == Step.Entry)
            {
                if (Near(team.First, entry, 2.4f) && Near(team.Second, entry, 2.4f)) EnterCourt();
                return;
            }

            if (step == Step.FirstCrossing)
            {
                bool heldAtStart = Standing(SecondRunner, startSwitch);
                SetVisible(startGlow, heldAtStart);
                SetVisible(firstBridge, heldAtStart);
                if (Input.GetKeyDown(FirstRunner.Movement.InteractKey)) TryInteract(FirstRunner);
                return;
            }

            bool heldAtFar = Standing(FirstRunner, farSwitch);
            SetVisible(farGlow, heldAtFar);
            SetVisible(secondBridge, IsForest || heldAtFar);
            SetVisible(answerClue, heldAtFar);

            if (IsForest)
            {
                held = heldAtFar && Standing(SecondRunner, secondConsole) ? held + Time.deltaTime : 0f;
                if (held >= 0.45f) Finish();
                return;
            }

            if (Input.GetKeyDown(SecondRunner.Movement.InteractKey)) TryInteract(SecondRunner);
            if (UsesDial && Input.GetKeyDown(SecondRunner.Movement.ConfirmKey)) TryConfirm(SecondRunner);
        }

        void EnterCourt()
        {
            step = Step.FirstCrossing;
            entry.gameObject.SetActive(false);
            court.SetActive(true);
            chapter.MoveTeamCheckpoint(courtSpawn);
            GameHUD.Instance.SetObjective($"{SecondRole}, hold the near plate. {FirstRole}, cross and use the latch.");
            GameHUD.Instance.ShowHint($"{SecondRole}'s plate powers {FirstRole}'s bridge. Stay on it until the latch turns.", 8f);
        }

        public bool TryInteract(PlayerCarry actor)
        {
            if (!team || Time.timeScale == 0f) return false;
            if (step == Step.FirstCrossing && actor == FirstRunner && Near(actor, firstConsole, 1.5f)
                && Standing(SecondRunner, startSwitch))
            {
                LatchFirstBridge();
                return true;
            }

            if (step != Step.ReturnCrossing || IsForest || actor != SecondRunner || !Near(actor, secondConsole, 1.5f))
                return false;
            if (!Standing(FirstRunner, farSwitch))
            {
                GameHUD.Instance.ShowHint($"{FirstRole} must keep holding the far plate.", 4f);
                return false;
            }

            if (!UsesDial) Finish();
            else
            {
                selectedGlyph = (selectedGlyph + 1) % Glyphs.Length;
                RefreshDial();
                GameHUD.Instance.PlayClick();
            }
            return true;
        }

        public bool TryConfirm(PlayerCarry actor)
        {
            if (!team || Time.timeScale == 0f || step != Step.ReturnCrossing || !UsesDial ||
                actor != SecondRunner || !Near(actor, secondConsole, 1.5f) || !Standing(FirstRunner, farSwitch))
                return false;

            if (selectedGlyph != Answer[matched])
            {
                matched = 0;
                RefreshDial();
                GameHUD.Instance.ShowHint("Order reset. Tide, read the signal to Ember again.", 5f);
                return false;
            }

            matched++;
            if (matched == Answer.Length) Finish();
            else
            {
                RefreshDial();
                GameHUD.Instance.PlayClick();
            }
            return true;
        }

        void LatchFirstBridge()
        {
            SetVisible(firstBridge, true);
            SetVisible(startGlow, true);
            SetVisible(secondBridge, IsForest);
            step = Step.ReturnCrossing;
            GameHUD.Instance.PlayPickup();
            if (UsesDial) RefreshDial();
            GameHUD.Instance.SetObjective(IsForest
                ? "Both bridges are locked. Meet on the two far seals."
                : UsesDial
                    ? "Tide, hold the signal plate and read the order. Ember, enter it at the dial."
                    : "Ember, hold the far plate. Tide, cross and use the release.");
            GameHUD.Instance.ShowHint(IsForest
                ? "Tide freed Ember's bridge. Hold both far seals to finish."
                : UsesDial
                    ? "Ember uses E to change glyphs and F to submit. Tide keeps the signal lit."
                    : "The first bridge stays open. Keep Ember on the far plate until Tide uses the release.", 8f);
        }

        void RefreshDial()
        {
            dial.SetCaption($"{Glyphs[selectedGlyph]}   {matched}/{Answer.Length}\nE  change   F  submit");
        }

        void Finish()
        {
            step = Step.Complete;
            chapter.MoveTeamCheckpoint(departure);
            gameObject.SetActive(false);
            chapter.OpenCrossing();
        }

        static bool Near(PlayerCarry actor, Transform point, float range)
        {
            var offset = actor.transform.position - point.position;
            return Mathf.Abs(offset.y) < 1.15f && offset.x * offset.x + offset.z * offset.z <= range * range;
        }

        static bool Standing(PlayerCarry actor, Transform plate)
            => Near(actor, plate, 0.78f) && actor.GetComponent<CanJump>().TryGetGroundNormal(out _);

        static void SetVisible(GameObject item, bool visible)
        {
            if (item && item.activeSelf != visible) item.SetActive(visible);
        }
    }
}
