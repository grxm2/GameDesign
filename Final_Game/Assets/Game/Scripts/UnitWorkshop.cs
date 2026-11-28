using System;
using UnityEngine;

namespace SkyIsle
{
    public sealed class UnitWorkshop : MonoBehaviour
    {
        public enum Unit { Mm, Cm, M, Km, G, Kg, T }

        [Serializable]
        public sealed class Station
        {
            public Transform console;
            public TextMesh readout;
            public int number;
            public Unit[] units;
            public int requiredBaseUnits;
            public string objective;
            public GameObject[] appearances;
            public GameObject gate;
            public Collider enabledCrossing;
            public GameObject acceptedLamp;

            internal int choice;
        }

        [SerializeField] Transform player;
        [SerializeField] GameHUD hud;
        [SerializeField] Station[] stations;
        [SerializeField] Collider exitTrigger;
        [SerializeField] WaygateChapter chapter;
        TravelerMovement controls;
        TravelerMovement partner;

        public int SolvedCount { get; private set; }
        public Transform ActiveConsole => Current?.console;
        Station Current => SolvedCount < stations.Length ? stations[SolvedCount] : null;

        public void Configure(Transform traveler, GameHUD gameHud, Station[] route, Collider exit)
        {
            player = traveler;
            hud = gameHud;
            stations = route;
            exitTrigger = exit;
            foreach (var station in stations) Refresh(station, false);
        }

        public void ConfigureChapter(WaygateChapter owner, Station station)
        {
            chapter = owner;
            stations = new[] { station };
            Refresh(station, false);
        }

        internal void BeginCalibration()
        {
            var station = Current;
            Refresh(station, false);
            hud.SetObjective(station.objective);
            hud.ShowHint(partner
                ? "Calibration unlocked. P1 uses E / F. P2 uses Right Shift / slash."
                : "Calibration unlocked. At the pedestal, E changes the unit and F tests it.", 6f);
        }

        void Start()
        {
            if (chapter)
            {
                hud = GameHUD.Instance;
                var coop = hud.Coop;
                player = coop ? coop.First.transform : GameObject.FindWithTag("Player").transform;
                partner = coop ? coop.Second.Movement : null;
            }
            controls = player.GetComponent<TravelerMovement>();
            foreach (var station in stations) Refresh(station, false);
        }

        void Update()
        {
            ReadControls(controls);
            if (partner) ReadControls(partner);
            if (Input.GetKeyDown(KeyCode.Q) && !ResetSelection() && partner) ResetSelection(partner.transform);
        }

        void ReadControls(TravelerMovement actor)
        {
            if (Input.GetKeyDown(actor.InteractKey)) Cycle(actor.transform);
            if (Input.GetKeyDown(actor.ConfirmKey)) Confirm(actor.transform);
        }

        bool CanOperate(Transform actor)
        {
            var station = Current;
            return station != null && (!chapter || chapter.Solved) && Time.timeScale > 0f && !hud.IsCompleted
                && (actor.position - station.console.position).sqrMagnitude < 2.4f * 2.4f;
        }

        public bool Cycle() => Cycle(player);

        public bool Cycle(Transform actor)
        {
            if (!CanOperate(actor)) return false;
            var station = Current;
            station.choice = (station.choice + 1) % station.units.Length;
            Refresh(station, false);
            hud.PlayClick();
            return true;
        }

        public bool Confirm() => Confirm(player);

        public bool Confirm(Transform actor)
        {
            if (!CanOperate(actor)) return false;
            var station = Current;
            var unit = station.units[station.choice];
            int measure = station.number * Factor(unit);
            if (measure != station.requiredBaseUnits)
            {
                string reason = IsMass(unit)
                    ? measure < station.requiredBaseUnits ? "Too light." : "Too heavy."
                    : measure < station.requiredBaseUnits ? "Too short." : "Too long.";
                hud.ShowHint($"{reason}  {Value(station.number, unit)} = {measure:N0} {BaseUnit(unit)}. Change the unit and try again.", 4f);
                hud.PlayClick();
                return false;
            }

            Refresh(station, true);
            if (station.gate) station.gate.SetActive(false);
            if (station.enabledCrossing) station.enabledCrossing.enabled = true;
            SolvedCount++;
            if (chapter)
            {
                chapter.OpenCrossing();
                return true;
            }
            hud.PlayPickup();
            hud.SetObjective(Current == null ? "All three instruments calibrated. Climb to the arch." : Current.objective);
            hud.ShowHint($"Matched {measure:N0} {BaseUnit(unit)}.", 3f);
            if (Current == null) exitTrigger.enabled = true;
            return true;
        }

        public bool ResetSelection() => ResetSelection(player);

        bool ResetSelection(Transform actor)
        {
            if (!CanOperate(actor)) return false;
            Current.choice = 0;
            Refresh(Current, false);
            return true;
        }

        void Refresh(Station station, bool accepted)
        {
            var unit = station.units[station.choice];
            int measure = station.number * Factor(unit);
            station.readout.text = chapter && !chapter.Solved
                ? "UNIT LOCK\nRestore the mechanism"
                : $"{Value(station.number, unit)}  =  {measure:N0} {BaseUnit(unit)}\n"
                    + (accepted ? "LOCKED IN" : partner ? "SELECT UNIT" : "E  UNIT     F  TEST");
            for (int i = 0; i < station.appearances.Length; i++)
                station.appearances[i].SetActive(i == station.choice);
            station.acceptedLamp.SetActive(accepted);
        }

        public static string Value(int number, Unit unit) => $"{number} {Symbol(unit)}";

        static string Symbol(Unit unit) => unit switch
        {
            Unit.Mm => "mm", Unit.Cm => "cm", Unit.M => "m", Unit.Km => "km",
            Unit.G => "g", Unit.Kg => "kg", Unit.T => "t",
            _ => throw new ArgumentOutOfRangeException(nameof(unit))
        };

        static int Factor(Unit unit) => unit switch
        {
            Unit.Mm or Unit.G => 1,
            Unit.Cm => 10,
            Unit.M or Unit.Kg => 1_000,
            Unit.Km or Unit.T => 1_000_000,
            _ => throw new ArgumentOutOfRangeException(nameof(unit))
        };

        static bool IsMass(Unit unit) => unit is Unit.G or Unit.Kg or Unit.T;
        static string BaseUnit(Unit unit) => IsMass(unit) ? "g" : "mm";
    }
}
