using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Star chart lock (Stage 3). The chart shows a 4-glyph order only while someone stands on its read
    /// plate; the order reshuffles whenever the reader steps off. The other player steps the glyph tiles in
    /// that order: each right step lights a star on the waygate, a wrong one puts them all out. Active
    /// (and latched) once all four are lit.
    /// </summary>
    public class GlyphSequence : PuzzleSensor
    {
        public WeightZone reader;
        public Transform readerTop;
        [Tooltip("Floor tiles; tileSymbols[i] is the glyph of tiles[i].")]
        public WeightZone[] tiles;
        public int[] tileSymbols;
        public Transform[] tileTops;
        [Tooltip("Chart icons, slot-major: icons[slot * 4 + symbol].")]
        public GameObject[] icons;
        public GameObject[] starsLit;
        public Light chartGlow;
        public Light[] tileGlows;
        [TextArea] public string readHint, wrongHint, rightHint, doneHint;

        int[] order = { 0, 1, 2, 3 };
        int progress;
        bool complete, wasReading, hintedRead;
        bool[] wasOn;
        Vector3[] topBase;
        float[] flash;
        Vector3 readerBase;

        public override bool Active => complete;
        public int[] Order => order;
        public int Progress => progress;
        public bool Reading { get; private set; }

        void Start()
        {
            wasOn = new bool[tiles.Length];
            flash = new float[tiles.Length];
            topBase = new Vector3[tiles.Length];
            for (int i = 0; i < tiles.Length; i++) if (tileTops != null && i < tileTops.Length && tileTops[i]) topBase[i] = tileTops[i].localPosition;
            if (readerTop) readerBase = readerTop.localPosition;
            Shuffle();
            Show(false);
            Stars();
        }

        void Shuffle()
        {
            var prev = (int[])order.Clone();
            for (int tries = 0; tries < 8; tries++)
            {
                for (int i = order.Length - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    (order[i], order[j]) = (order[j], order[i]);
                }
                if (order[0] != prev[0]) break;
            }
        }

        void Show(bool reading)
        {
            for (int slot = 0; slot < 4; slot++)
                for (int s = 0; s < 4; s++)
                {
                    var g = icons != null && slot * 4 + s < icons.Length ? icons[slot * 4 + s] : null;
                    if (g) g.SetActive((reading || complete) && order[slot] == s);
                }
            if (chartGlow) chartGlow.intensity = reading || complete ? 2.4f : 0.4f;
        }

        void Stars()
        {
            for (int i = 0; i < starsLit.Length; i++) if (starsLit[i]) starsLit[i].SetActive(complete || i < progress);
        }

        void Update()
        {
            Reading = reader && reader.Occupants.Count > 0;
            if (readerTop) readerTop.localPosition = Vector3.Lerp(readerTop.localPosition, readerBase + (Reading ? Vector3.down * 0.07f : Vector3.zero), Time.deltaTime * 12f);
            if (Reading != wasReading)
            {
                if (!Reading && !complete)
                {
                    Shuffle();
                    if (progress > 0) { progress = 0; Stars(); }
                }
                if (Reading && !hintedRead && GameHUD.Instance && !string.IsNullOrEmpty(readHint)) { hintedRead = true; GameHUD.Instance.ShowHint(readHint, 5f); }
                Show(Reading);
                wasReading = Reading;
                GameAudio.PlayAt("glyph.reader", reader ? reader.transform.position : transform.position);
            }

            for (int i = 0; i < tiles.Length; i++)
            {
                bool on = tiles[i] && tiles[i].Occupants.Count > 0;
                if (on && !wasOn[i] && !complete) Step(i);
                wasOn[i] = on;
                flash[i] = Mathf.MoveTowards(flash[i], 0f, Time.deltaTime * 1.6f);
                if (tileTops != null && i < tileTops.Length && tileTops[i])
                    tileTops[i].localPosition = Vector3.Lerp(tileTops[i].localPosition, topBase[i] + (on ? Vector3.down * 0.06f : Vector3.zero), Time.deltaTime * 12f);
                if (tileGlows != null && i < tileGlows.Length && tileGlows[i]) tileGlows[i].intensity = 0.5f + flash[i] * 3f;
            }
        }

        void Step(int tile)
        {
            int symbol = tileSymbols[tile];
            var hud = GameHUD.Instance;
            if (symbol == order[progress])
            {
                progress++;
                flash[tile] = 1f;
                if (progress >= order.Length)
                {
                    complete = true;
                    Show(true);
                    GameAudio.Play("puzzle.solve");
                    if (hud) { if (!string.IsNullOrEmpty(doneHint)) hud.ShowHint(doneHint, 5f); }
                }
                else if (hud) { GameAudio.Play("glyph.right", 1f, 1f + 0.06f * (progress - 1)); if (progress == 1 && !string.IsNullOrEmpty(rightHint)) hud.ShowHint(rightHint, 3f); }
            }
            else
            {
                bool hadProgress = progress > 0;
                progress = 0;
                if (hud && !string.IsNullOrEmpty(wrongHint)) hud.ShowHint(wrongHint, 3f);
                if (hadProgress) GameAudio.Play("glyph.wrong");
            }
            Stars();
        }
    }
}
