using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SkyIsle
{
    /// <summary>
    /// The sky-glass bridge. When the vault lens fires, its beam reaches the bank and the bridge assembles:
    /// crystal pylons rise on the near bank, ribbons of light trace across the gap to the far pylons, and each
    /// gold-framed glass pane is drawn in by a swirl of light shards, flashing as it locks into place.
    /// Once built it stays alive: the pylon orbs bob and their rings turn, light beads run along the ribbons,
    /// a sheen sweeps the panes, motes drift underneath, and every step a Feather takes sends a ripple across
    /// the glass. Anyone too heavy makes a pane blush orange and crack before it shatters into falling shards;
    /// when it returns it regrows with a flash. FragileTile still owns the rules (weight, breaking, regrowth);
    /// everything built here is visual and has no colliders.
    /// </summary>
    public sealed class SkyGlassReveal : MonoBehaviour
    {
        public GameObject beam;
        public GameObject[] edgeBlockers;
        public Mesh sparkMesh;
        public Material sparkMaterial;                 // glowing cyan
        [Header("Look")]
        public Material pane, ripple, gold, stone;
        public AudioClip assembly, chime;
        public bool Ready { get; private set; }

        const float BeamTime = 0.55f;
        const float Stagger = 0.17f, TileTime = 0.42f, TileLead = 0.1f;
        const float PylonX = 1.15f, PylonZ = 3.38f, RibbonY = 1.52f, RibbonSag = 0.4f;
        const int RibbonSegments = 26;
        static readonly Color Cyan = new Color(0.39f, 0.87f, 1f);
        static readonly Color PaneTint = new Color(0.66f, 0.93f, 1f, 0.42f);
        static readonly Color StressTint = new Color(1f, 0.6f, 0.42f, 0.58f);

        sealed class Tile
        {
            public FragileTile rules;
            public WeightZone zone;
            public Transform visual, dress;
            public Renderer paneRenderer;
            public Renderer[] runes;
            public Transform[] cracks;
            public List<(Transform t, Vector3 scale, Vector3 axis)> frame = new List<(Transform, Vector3, Vector3)>();
            public Vector3 paneScale;
            public float z, glow, stress, regrow = -1f;
            public bool broken, swirled, flashed;
        }

        sealed class Pylon { public Transform root, orb, ring; public Light light; public Vector3 orbPos; public float start, phase; }
        sealed class Segment { public Transform t; public Vector3 pos, scale; public float at; }
        sealed class Shard { public Transform t; public Renderer r; public Vector3 velocity, from, to; public float age, life; public bool homing; }
        sealed class Ripple { public Transform t; public Renderer r; public float age, life, size; }
        sealed class Mote { public Transform t; public Vector3 home; public float phase, speed; }

        Tile[] tiles;
        Collider[] colliders;
        bool[] colliderEnabled;
        Transform spark, life;
        Light glow;
        Vector3 beamScale;
        readonly List<Pylon> pylons = new List<Pylon>();
        readonly List<Segment> ribbon = new List<Segment>();
        readonly List<Transform> beads = new List<Transform>();
        readonly List<Shard> shards = new List<Shard>();
        readonly List<Ripple> ripples = new List<Ripple>();
        readonly List<Mote> motes = new List<Mote>();
        readonly List<Transform> players = new List<Transform>();
        readonly Dictionary<Transform, Vector3> lastStep = new Dictionary<Transform, Vector3>();
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly Dictionary<Vector4, Mesh> boxCache = new Dictionary<Vector4, Mesh>();
        MaterialPropertyBlock block;
        System.Random random;
        Mesh ringMesh, sphereMesh;
        bool built;
        float buildClock = -1f, readyAt, lastSearch = -10f;

        // ------------------------------------------------------------------ setup

        void Awake()
        {
            block = new MaterialPropertyBlock();
            random = new System.Random(4417);
            if (!pane) pane = sparkMaterial;
            if (!ripple) ripple = sparkMaterial;
            if (!gold) gold = sparkMaterial;
            if (!stone) stone = gold;
            ringMesh = Annulus(0.82f, 1f, 40);
            sphereMesh = SphereMesh();

            var pieces = GetComponentsInChildren<FragileTile>(true);
            Array.Sort(pieces, (a, b) => transform.InverseTransformPoint(a.visual.position).z
                .CompareTo(transform.InverseTransformPoint(b.visual.position).z));
            tiles = new Tile[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                var visual = pieces[i].visual;
                foreach (var r in visual.GetComponents<Renderer>()) r.enabled = false;   // the plain model tile is replaced
                tiles[i] = new Tile
                {
                    rules = pieces[i],
                    zone = pieces[i].GetComponent<WeightZone>(),
                    visual = visual,
                    z = transform.InverseTransformPoint(visual.position).z,
                };
                DressTile(tiles[i]);
            }
            colliders = GetComponentsInChildren<Collider>(true);
            colliderEnabled = Array.ConvertAll(colliders, collider => collider.enabled);
            beamScale = beam ? beam.transform.localScale : Vector3.one;

            life = Child("Sky-glass life", transform);
            BuildPylons();
            BuildRibbons();
            BuildMotes();
        }

        void DressTile(Tile tile)
        {
            var d = Child("Sky-glass pane", tile.visual);
            tile.dress = d;
            // glass pane with a bevelled top
            tile.paneRenderer = Box("Glass", d, new Vector3(1.84f, 0.07f, 0.95f), 0.025f, pane, new Vector3(0, 0.075f, 0), Quaternion.identity);
            tile.paneRenderer.shadowCastingMode = ShadowCastingMode.Off;
            tile.paneScale = tile.paneRenderer.transform.localScale;
            // gold frame: long rails, end bars and corner studs
            foreach (float sx in new[] { -1f, 1f })
            {
                var rail = Box("Gold rail", d, new Vector3(0.07f, 0.1f, 1.05f), 0.02f, gold, new Vector3(sx * 0.955f, 0.06f, 0), Quaternion.identity);
                tile.frame.Add((rail.transform, rail.transform.localScale, Vector3.forward));
                var bar = Box("Gold bar", d, new Vector3(1.98f, 0.1f, 0.05f), 0.015f, gold, new Vector3(0, 0.06f, sx * 0.5f), Quaternion.identity);
                tile.frame.Add((bar.transform, bar.transform.localScale, Vector3.right));
                foreach (float sz in new[] { -1f, 1f })
                {
                    var stud = Box("Gold stud", d, new Vector3(0.11f, 0.05f, 0.11f), 0.02f, gold, new Vector3(sx * 0.955f, 0.13f, sz * 0.5f), Quaternion.identity);
                    tile.frame.Add((stud.transform, stud.transform.localScale, Vector3.one));
                }
            }
            // side lines of light set into the glass (the sun rune was removed)
            var runes = new List<Renderer>();
            foreach (float sx in new[] { -1f, 1f })
            {
                var line = Box("Rune line", d, new Vector3(0.02f, 0.006f, 0.8f), 0f, sparkMaterial, new Vector3(sx * 0.78f, 0.113f, 0), Quaternion.identity);
                line.shadowCastingMode = ShadowCastingMode.Off;
                runes.Add(line);
            }
            tile.runes = runes.ToArray();
            // hidden cracks that spread while someone too heavy stands on the pane
            var cracks = new List<Transform>();
            var crackRoot = Child("Cracks", d);
            Vector3 p = new Vector3(Rand(-0.15f, 0.15f), 0.115f, Rand(-0.1f, 0.1f));
            for (int k = 0; k < 7; k++)
            {
                float ang = k * 51f + Rand(-15f, 15f);
                float len = Rand(0.25f, 0.45f);
                Vector3 dir = Quaternion.Euler(0, ang, 0) * Vector3.forward;
                var c = Box("Crack", crackRoot, new Vector3(0.018f, 0.006f, len), 0f, sparkMaterial, p + dir * len * 0.5f, Quaternion.Euler(0, ang, 0));
                c.shadowCastingMode = ShadowCastingMode.Off;
                cracks.Add(c.transform);
                c.gameObject.SetActive(false);
            }
            tile.cracks = cracks.ToArray();
            d.gameObject.SetActive(false);
        }

        void BuildPylons()
        {
            foreach (float sz in new[] { -1f, 1f })
                foreach (float sx in new[] { -1f, 1f })
                {
                    var root = Child("Crystal pylon", life);
                    root.localPosition = new Vector3(sx * PylonX, 0f, sz * PylonZ);
                    Box("Plinth", root, new Vector3(0.4f, 0.18f, 0.4f), 0.03f, stone, new Vector3(0, 0.09f, 0), Quaternion.identity);
                    Box("Shaft", root, new Vector3(0.19f, 1.15f, 0.19f), 0.03f, stone, new Vector3(0, 0.74f, 0), Quaternion.Euler(0, 45, 0));
                    Box("Collar", root, new Vector3(0.27f, 0.06f, 0.27f), 0.015f, gold, new Vector3(0, 0.42f, 0), Quaternion.Euler(0, 45, 0));
                    Box("Collar", root, new Vector3(0.27f, 0.07f, 0.27f), 0.015f, gold, new Vector3(0, 1.3f, 0), Quaternion.Euler(0, 45, 0));
                    Box("Cradle", root, new Vector3(0.32f, 0.05f, 0.32f), 0.02f, gold, new Vector3(0, 1.36f, 0), Quaternion.identity);
                    var orb = Child("Light orb", root);
                    orb.localPosition = new Vector3(0, 1.6f, 0);
                    orb.localScale = Vector3.one * 0.22f;
                    orb.gameObject.AddComponent<MeshFilter>().sharedMesh = sphereMesh;
                    var or = orb.gameObject.AddComponent<MeshRenderer>();
                    or.sharedMaterial = sparkMaterial;
                    or.shadowCastingMode = ShadowCastingMode.Off;
                    var ring = Child("Orbit ring", orb.parent);
                    ring.localPosition = orb.localPosition;
                    ring.localScale = Vector3.one * 0.2f;
                    ring.gameObject.AddComponent<MeshFilter>().sharedMesh = ringMesh;
                    var rr = ring.gameObject.AddComponent<MeshRenderer>();
                    rr.sharedMaterial = gold;
                    rr.shadowCastingMode = ShadowCastingMode.Off;
                    var lightGo = Child("Glow", orb);
                    var light = lightGo.gameObject.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = Cyan;
                    light.range = 3f;
                    light.intensity = 0f;
                    light.shadows = LightShadows.None;
                    pylons.Add(new Pylon { root = root, orb = orb, ring = ring, light = light, orbPos = orb.localPosition, start = sz < 0 ? 0f : 0.85f, phase = Rand(0f, 6.28f) });
                    root.gameObject.SetActive(false);
                }
        }

        static Vector3 RibbonPoint(float side, float p) =>
            new Vector3(side * PylonX, RibbonY - 4f * RibbonSag * p * (1f - p), Mathf.Lerp(-PylonZ, PylonZ, p));

        void BuildRibbons()
        {
            foreach (float sx in new[] { -1f, 1f })
            {
                for (int i = 0; i < RibbonSegments; i++)
                {
                    Vector3 p0 = RibbonPoint(sx, (float)i / RibbonSegments), p1 = RibbonPoint(sx, (i + 1f) / RibbonSegments);
                    var seg = Box("Light ribbon", life, new Vector3(0.04f, 0.04f, (p1 - p0).magnitude + 0.012f), 0f, sparkMaterial, (p0 + p1) * 0.5f,
                        Quaternion.LookRotation(p1 - p0, Vector3.up));
                    seg.shadowCastingMode = ShadowCastingMode.Off;
                    ribbon.Add(new Segment { t = seg.transform, pos = seg.transform.localPosition, scale = seg.transform.localScale, at = 0.15f + (float)i / RibbonSegments * 1.0f });
                    seg.gameObject.SetActive(false);
                }
                for (int k = 0; k < 3; k++)
                {
                    var bead = Child("Light bead", life);
                    bead.gameObject.AddComponent<MeshFilter>().sharedMesh = sphereMesh;
                    var br = bead.gameObject.AddComponent<MeshRenderer>();
                    br.sharedMaterial = sparkMaterial;
                    br.shadowCastingMode = ShadowCastingMode.Off;
                    bead.localScale = Vector3.one * 0.02f;
                    bead.localPosition = RibbonPoint(sx, 0f);
                    bead.gameObject.SetActive(false);
                    beads.Add(bead);
                }
            }
        }

        void BuildMotes()
        {
            for (int i = 0; i < 16; i++)
            {
                var m = Child("Sky mote", life);
                m.gameObject.AddComponent<MeshFilter>().sharedMesh = sphereMesh;
                var mr = m.gameObject.AddComponent<MeshRenderer>();
                mr.sharedMaterial = sparkMaterial;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                Vector3 home = new Vector3(Rand(-1.6f, 1.6f), Rand(-1.7f, -0.35f), Rand(-2.8f, 2.8f));
                m.localPosition = home;
                m.localScale = Vector3.one * 0.02f;
                m.gameObject.SetActive(false);
                motes.Add(new Mote { t = m, home = home, phase = Rand(0f, 6.28f), speed = Rand(0.4f, 0.8f) });
            }
        }

        // ------------------------------------------------------------------ assembly

        void OnEnable()
        {
            if (Ready) return;
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = false;
            foreach (Tile tile in tiles) tile.rules.enabled = false;
            StartCoroutine(Assemble());
        }

        IEnumerator Assemble()
        {
            // the camera flies to the gap first; the glass assembles as it arrives
            bool arrived = false;
            if (RevealShot.Show(new[] { gameObject }, 3.2f, null, () => arrived = true))
                for (float w = 0f; !arrived && w < 12f; w += Time.deltaTime) yield return null;
            Vector3 lens = beam.transform.position;
            Vector3 mouth = tiles[0].rules.transform.position + Vector3.up * 0.23f;
            beam.transform.localScale = new Vector3(beamScale.x, beamScale.y, beamScale.z * 0.02f);
            beam.SetActive(true);
            MakeSpark();
            GameAudio.PlayAt("glass.assemble", mouth);

            for (float t = 0f; t < BeamTime; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / BeamTime);
                beam.transform.localScale = new Vector3(beamScale.x, beamScale.y, beamScale.z * Mathf.Lerp(0.02f, 1f, k));
                spark.position = Vector3.Lerp(lens, mouth, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.54f);
                yield return null;
            }
            beam.transform.localScale = beamScale;

            float duration = TileLead + (tiles.Length - 1) * Stagger + TileTime;
            for (buildClock = 0f; buildClock < duration; buildClock += Time.deltaTime)
            {
                Build(buildClock);
                float next = Mathf.Clamp((buildClock - TileLead) / Stagger, 0f, tiles.Length - 1);
                int index = Mathf.Min(Mathf.FloorToInt(next), tiles.Length - 2);
                spark.position = Vector3.Lerp(tiles[index].rules.transform.position,
                    tiles[index + 1].rules.transform.position, next - index) + Vector3.up * 0.35f;
                yield return null;
            }
            Build(99f);

            foreach (Tile tile in tiles) tile.rules.enabled = true;
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = colliderEnabled[i];
            foreach (GameObject blocker in edgeBlockers) if (blocker) blocker.SetActive(false);
            Ready = true;
            built = true;
            readyAt = Time.time;
            foreach (var m in motes) m.t.gameObject.SetActive(true);
            foreach (var b in beads) b.gameObject.SetActive(true);
            GameAudio.PlayAt("glass.ready", spark.position);
            if (GameHUD.Instance)
                GameHUD.Instance.ShowHint("The sky-glass is ready. Tide, turn Feather before crossing.", 4f);

            glow.intensity = 4f;
            const float fadeTime = 0.35f;
            for (float t = 0f; t < fadeTime; t += Time.deltaTime)
            {
                spark.localScale = Vector3.one * Mathf.Lerp(3.2f, 0.3f, t / fadeTime);
                glow.intensity = Mathf.Lerp(4f, 0f, t / fadeTime);
                yield return null;
            }
            Destroy(spark.gameObject);
        }

        void Build(float t)
        {
            foreach (var p in pylons)
            {
                float u = (t - p.start) / 0.35f;
                if (u <= 0f) continue;
                if (!p.root.gameObject.activeSelf) p.root.gameObject.SetActive(true);
                float e = Mathf.Max(0.02f, EaseOutBack(Mathf.Clamp01(u)));
                p.root.localScale = new Vector3(1f, e, 1f);
                p.light.intensity = 1.1f * Mathf.Clamp01((u - 0.5f) * 2f);
            }
            foreach (var s in ribbon)
            {
                float u = (t - s.at) / 0.12f;
                if (u <= 0f) continue;
                if (!s.t.gameObject.activeSelf) s.t.gameObject.SetActive(true);
                s.t.localScale = new Vector3(s.scale.x, s.scale.y, s.scale.z * Mathf.Max(0.02f, Mathf.Clamp01(u)));
            }
            for (int i = 0; i < tiles.Length; i++)
            {
                var tile = tiles[i];
                float u = (t - TileLead - i * Stagger) / TileTime;
                if (u <= 0f) continue;
                if (!tile.dress.gameObject.activeSelf) tile.dress.gameObject.SetActive(true);
                if (!tile.swirled)
                {
                    tile.swirled = true;
                    Vector3 from = spark ? transform.InverseTransformPoint(spark.position) : Vector3.zero;
                    Vector3 to = new Vector3(0f, 0.12f, tile.z);
                    for (int k = 0; k < 7; k++) Home(from, to + new Vector3(Rand(-0.7f, 0.7f), 0f, Rand(-0.35f, 0.35f)), 0.22f + k * 0.02f);
                }
                float uc = Mathf.Clamp01(u);
                float ef = Mathf.Max(0.02f, 1f - Mathf.Pow(1f - Mathf.Clamp01(uc / 0.55f), 3f));
                foreach (var (ft, scale, axis) in tile.frame)
                    ft.localScale = axis == Vector3.one ? scale * Mathf.Max(0.02f, EaseOutBack(Mathf.Clamp01((uc - 0.3f) / 0.4f)))
                        : Vector3.Scale(scale, Vector3.one + axis * (ef - 1f));
                float ep = Mathf.Max(0.02f, EaseOutBack(Mathf.Clamp01((uc - 0.3f) / 0.7f)));
                tile.paneRenderer.transform.localScale = new Vector3(tile.paneScale.x * ep, tile.paneScale.y, tile.paneScale.z * ep);
                float flash = uc < 0.55f ? 0f : Mathf.Sin(Mathf.Clamp01((uc - 0.55f) / 0.45f) * Mathf.PI);
                Paint(tile, 0.2f + 2.6f * flash, 0f, 0f);
                if (!tile.flashed && uc >= 0.6f)
                {
                    tile.flashed = true;
                    Splash(new Vector3(0f, 0.12f, tile.z), 1.9f, 0.55f);
                }
            }
        }

        // ------------------------------------------------------------------ life

        void Update()
        {
            float t = Time.time, dt = Time.deltaTime;
            foreach (var p in pylons)
            {
                if (!p.root.gameObject.activeSelf) continue;
                p.orb.localPosition = p.orbPos + Vector3.up * (Mathf.Sin(t * 1.6f + p.phase) * 0.06f);
                p.ring.localPosition = p.orb.localPosition;
                p.ring.localRotation = Quaternion.Euler(70f + Mathf.Sin(t * 0.8f + p.phase) * 12f, t * 90f + p.phase * 57f, 0f);
                if (built) p.light.intensity = 1.0f + 0.15f * Mathf.Sin(t * 3.1f + p.phase);
            }
            for (int i = 0; i < ribbon.Count; i++)
            {
                var s = ribbon[i];
                if (!s.t.gameObject.activeSelf) continue;
                int k = i % RibbonSegments;
                s.t.localPosition = s.pos + Vector3.up * (Mathf.Sin(t * 2.2f + k * 0.35f) * 0.03f);
            }
            if (built)
            {
                for (int i = 0; i < beads.Count; i++)
                {
                    float side = i < 3 ? -1f : 1f;
                    float p = Mathf.Repeat(t * 0.22f + (i % 3) / 3f + (side > 0 ? 0.17f : 0f), 1f);
                    float wave = Mathf.Sin(t * 2.2f + p * RibbonSegments * 0.35f) * 0.03f;
                    beads[i].localPosition = RibbonPoint(side, p) + Vector3.up * wave;
                    float fade = Mathf.Sin(p * Mathf.PI);
                    beads[i].localScale = Vector3.one * Mathf.Max(0.02f, 0.09f * fade * Mathf.Clamp01((t - readyAt) / 0.6f));
                }
                foreach (var m in motes)
                {
                    float k = t * m.speed + m.phase;
                    m.t.localPosition = m.home + new Vector3(Mathf.Sin(k) * 0.3f, Mathf.Sin(k * 1.6f) * 0.2f, Mathf.Cos(k * 0.7f) * 0.35f);
                    m.t.localScale = Vector3.one * Mathf.Max(0.02f, 0.06f * Mathf.Clamp01((t - readyAt) / 1f) * (0.6f + 0.4f * Mathf.Sin(k * 3f)));
                }
                Steps();
                showcaseHold -= dt;
                if (showcaseHold > 0f) { foreach (var tile in tiles) if (tile != tiles[3]) LiveTile(tile, t, dt); }
                else
                {
                    if (!tiles[3].broken && !tiles[3].dress.gameObject.activeSelf) tiles[3].dress.gameObject.SetActive(true);
                    foreach (var tile in tiles) LiveTile(tile, t, dt);
                }
            }
            UpdateShards(dt);
            UpdateRipples(dt);
        }

        void LiveTile(Tile tile, float t, float dt)
        {
            bool solid = !tile.rules.solid || tile.rules.solid.enabled;
            if (!solid && !tile.broken)
            {
                tile.broken = true;
                tile.stress = 0f;
                Shatter(tile);
                foreach (var c in tile.cracks) c.gameObject.SetActive(false);
                tile.dress.gameObject.SetActive(false);
            }
            else if (solid && tile.broken)
            {
                tile.broken = false;
                tile.regrow = 0f;
                tile.dress.gameObject.SetActive(true);
                Splash(new Vector3(0f, 0.12f, tile.z), 2.1f, 0.6f);
            }
            if (tile.broken) return;

            if (tile.regrow >= 0f)
            {
                tile.regrow += dt;
                float e = Mathf.Max(0.02f, EaseOutBack(Mathf.Clamp01(tile.regrow / 0.5f)));
                tile.dress.localScale = new Vector3(e, 1f, e);
                if (tile.regrow >= 0.5f) { tile.regrow = -1f; tile.dress.localScale = Vector3.one; }
            }

            bool occupied = tile.zone && tile.zone.Occupants.Count > 0;
            bool heavy = tile.zone && tile.zone.TotalWeight > tile.rules.maxWeight;
            tile.glow = Mathf.MoveTowards(tile.glow, occupied ? 1f : 0f, dt * 4f);
            tile.stress = Mathf.MoveTowards(tile.stress, heavy ? 1f : 0f, dt * (heavy ? 1f / Mathf.Max(0.05f, tile.rules.crackTime) : 3f));
            for (int i = 0; i < tile.cracks.Length; i++)
            {
                float show = Mathf.Clamp01(tile.stress * tile.cracks.Length - i * 0.6f);
                var c = tile.cracks[i];
                if (show <= 0f) { if (c.gameObject.activeSelf) c.gameObject.SetActive(false); continue; }
                if (!c.gameObject.activeSelf) c.gameObject.SetActive(true);
                c.localScale = new Vector3(1f, 1f, Mathf.Max(0.02f, show));
            }

            // a sheen sweeps over the bridge every few seconds
            float cycle = Mathf.Repeat(t - readyAt, 4.2f);
            float front = Mathf.Lerp(-4.5f, 4.5f, cycle / 1.5f);
            float sheen = cycle < 1.5f ? Mathf.Exp(-Mathf.Pow(tile.z - front, 2f) / 0.5f) : 0f;
            Paint(tile, 0.35f + 0.25f * Mathf.Sin(t * 1.7f + tile.z) + 1.1f * sheen + 1.6f * tile.glow, sheen, tile.stress);
        }

        void Paint(Tile tile, float runeGlow, float sheen, float stress)
        {
            tile.paneRenderer.GetPropertyBlock(block);
            Color c = Color.Lerp(PaneTint, StressTint, stress);
            c = Color.Lerp(c, new Color(0.9f, 1f, 1f, 0.6f), sheen * 0.5f);
            block.SetColor("_Color", c);
            Color hot = Color.Lerp(Cyan, new Color(1f, 0.45f, 0.2f), stress);
            block.SetColor("_EmissionColor", hot * (0.12f + 0.35f * sheen + 0.3f * tile.glow + 0.8f * stress));
            tile.paneRenderer.SetPropertyBlock(block);
            foreach (var r in tile.runes)
            {
                r.GetPropertyBlock(block);
                block.SetColor("_Color", Color.Lerp(Cyan, new Color(1f, 0.55f, 0.3f), stress));
                block.SetColor("_EmissionColor", hot * runeGlow);
                r.SetPropertyBlock(block);
            }
        }

        /// <summary>Every step a player takes on the glass sends out a ring of light.</summary>
        void Steps()
        {
            if (players.Count == 0 && Time.time - lastSearch > 1.5f)
            {
                lastSearch = Time.time;
                foreach (var a in FindObjectsByType<PlayerAbility>(FindObjectsSortMode.None)) players.Add(a.transform);
            }
            foreach (var pl in players)
            {
                if (!pl) continue;
                Vector3 lp = transform.InverseTransformPoint(pl.position);
                if (Mathf.Abs(lp.x) > 1f || Mathf.Abs(lp.z) > 3.2f || lp.y < -0.3f || lp.y > 1.6f) { lastStep.Remove(pl); continue; }
                Tile under = null;
                foreach (var tile in tiles) if (Mathf.Abs(lp.z - tile.z) < 0.53f) under = tile;
                if (under == null || under.broken) continue;
                Vector3 foot = new Vector3(lp.x, 0.118f, lp.z);
                if (!lastStep.TryGetValue(pl, out var prev) || (prev - foot).sqrMagnitude > 0.45f * 0.45f)
                {
                    lastStep[pl] = foot;
                    Splash(foot, 1.1f, 0.7f);
                }
            }
        }

        /// <summary>Debug and capture: shows the footstep ripples, a stressed pane and a shatter without moving anyone.</summary>
        public void Showcase(float phase)
        {
            if (!built) return;
            if (phase < 1f)
            {
                for (int i = 0; i < 4; i++) Splash(new Vector3(0.2f, 0.118f, -1.9f + i * 0.5f), 1.1f, 0.7f);
                tiles[1].glow = 1f;
            }
            else if (phase < 2f)
            {
                var tile = tiles[3];
                tile.stress = 0.85f;
                for (int i = 0; i < tile.cracks.Length; i++)
                {
                    float show = Mathf.Clamp01(tile.stress * tile.cracks.Length - i * 0.6f);
                    tile.cracks[i].gameObject.SetActive(show > 0f);
                    tile.cracks[i].localScale = new Vector3(1f, 1f, Mathf.Max(0.02f, show));
                }
                Paint(tile, 2f, 0f, tile.stress);
                showcaseHold = 0.6f;
            }
            else
            {
                Shatter(tiles[3]);
                tiles[3].dress.gameObject.SetActive(false);
                showcaseHold = 1.5f;
            }
        }

        float showcaseHold;

        void Shatter(Tile tile)
        {
            Vector3 c = new Vector3(0f, 0.08f, tile.z);
            for (int k = 0; k < 14; k++)
            {
                var s = TakeShard(k % 3 == 0 ? gold : pane);
                s.homing = false;
                s.t.localPosition = c + new Vector3(Rand(-0.85f, 0.85f), 0f, Rand(-0.45f, 0.45f));
                s.velocity = new Vector3(Rand(-1.2f, 1.2f), Rand(0.6f, 1.8f), Rand(-0.8f, 0.8f));
                s.life = Rand(0.8f, 1.2f);
                s.t.localScale = new Vector3(Rand(0.1f, 0.22f), 0.03f, Rand(0.08f, 0.18f));
            }
            GameAudio.PlayAt("glass.shatter", transform.TransformPoint(c));
        }

        void Home(Vector3 from, Vector3 to, float life)
        {
            var s = TakeShard(sparkMaterial);
            s.homing = true;
            s.from = from + new Vector3(Rand(-0.4f, 0.4f), Rand(0f, 0.5f), Rand(-0.4f, 0.4f));
            s.to = to;
            s.life = life;
            s.t.localPosition = s.from;
            s.t.localScale = Vector3.one * 0.08f;
        }

        Shard TakeShard(Material m)
        {
            Shard s = null;
            foreach (var x in shards) if (!x.t.gameObject.activeSelf) { s = x; break; }
            if (s == null)
            {
                if (shards.Count >= 64) s = shards[0];
                else
                {
                    var t = Child("Glass shard", transform);
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh = BoxMesh(Vector3.one, 0.1f);
                    var r = t.gameObject.AddComponent<MeshRenderer>();
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    s = new Shard { t = t, r = r };
                    shards.Add(s);
                }
            }
            s.r.sharedMaterial = m;
            s.age = 0f;
            s.t.localRotation = Quaternion.Euler(Rand(0, 360), Rand(0, 360), Rand(0, 360));
            s.t.gameObject.SetActive(true);
            return s;
        }

        void UpdateShards(float dt)
        {
            foreach (var s in shards)
            {
                if (!s.t.gameObject.activeSelf) continue;
                s.age += dt;
                float k = s.age / s.life;
                if (k >= 1f) { s.t.gameObject.SetActive(false); continue; }
                if (s.homing)
                {
                    float e = k * k * (3f - 2f * k);
                    Vector3 side = Vector3.Cross(s.to - s.from, Vector3.up).normalized * Mathf.Sin(k * Mathf.PI) * 0.6f;
                    s.t.localPosition = Vector3.Lerp(s.from, s.to, e) + side + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.4f;
                    s.t.localScale = Vector3.one * Mathf.Max(0.02f, 0.09f * (1f - k * 0.6f));
                }
                else
                {
                    s.velocity += Vector3.down * 7f * dt;
                    s.t.localPosition += s.velocity * dt;
                    s.t.localRotation *= Quaternion.Euler(500f * dt, 320f * dt, 0f);
                    if (k > 0.7f) s.t.localScale *= Mathf.Max(0.02f, 1f - dt * 6f);
                }
            }
        }

        void Splash(Vector3 at, float size, float lifeTime)
        {
            Ripple r = null;
            foreach (var x in ripples) if (!x.t.gameObject.activeSelf) { r = x; break; }
            if (r == null)
            {
                var t = Child("Ripple", transform);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh = ringMesh;
                var mr = t.gameObject.AddComponent<MeshRenderer>();
                mr.sharedMaterial = ripple;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                r = new Ripple { t = t, r = mr };
                ripples.Add(r);
            }
            r.t.localPosition = at + Vector3.up * 0.004f;
            r.age = 0f; r.life = lifeTime; r.size = size;
            r.t.localScale = Vector3.one * 0.02f;
            r.t.gameObject.SetActive(true);
        }

        void UpdateRipples(float dt)
        {
            foreach (var r in ripples)
            {
                if (!r.t.gameObject.activeSelf) continue;
                r.age += dt;
                float k = r.age / r.life;
                if (k >= 1f) { r.t.gameObject.SetActive(false); continue; }
                float e = 1f - Mathf.Pow(1f - k, 2.5f);
                r.t.localScale = new Vector3(Mathf.Max(0.02f, r.size * 0.5f * e), 1f, Mathf.Max(0.02f, r.size * 0.5f * e));
                r.r.GetPropertyBlock(block);
                block.SetColor("_Color", new Color(0.75f, 0.97f, 1f, 0.8f * (1f - k)));
                block.SetColor("_EmissionColor", Cyan * (1.6f * (1f - k)));
                r.r.SetPropertyBlock(block);
            }
        }

        void MakeSpark()
        {
            var point = new GameObject("Sky-glass light");
            spark = point.transform;
            spark.SetParent(transform, false);
            spark.localScale = Vector3.one * 1.8f;
            point.AddComponent<MeshFilter>().sharedMesh = sparkMesh ? sparkMesh : sphereMesh;
            var renderer = point.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = sparkMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            glow = point.AddComponent<Light>();
            glow.color = Cyan;
            glow.range = 3.8f;
            glow.intensity = 3.2f;
            glow.shadows = LightShadows.None;
        }

        void OnDisable()
        {
            StopAllCoroutines();
            if (spark) Destroy(spark.gameObject);
            if (Ready || !beam) return;
            beam.transform.localScale = beamScale;
            beam.SetActive(false);
        }

        void OnDestroy()
        {
            foreach (var m in meshes) if (m) Destroy(m);
        }

        // ------------------------------------------------------------------ helpers

        float Rand(float a, float b) => a + (float)random.NextDouble() * (b - a);

        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            x = Mathf.Clamp01(x) - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        static Transform Child(string name, Transform parent)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        MeshRenderer Box(string name, Transform parent, Vector3 size, float bevel, Material m, Vector3 pos, Quaternion rot)
        {
            var t = Child(name, parent);
            t.localPosition = pos;
            t.localRotation = rot;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = BoxMesh(size, bevel);
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            return r;
        }

        /// <summary>A box whose top edges are bevelled so it catches a highlight.</summary>
        Mesh BoxMesh(Vector3 size, float bevel)
        {
            var key = new Vector4(Mathf.Round(size.x * 500f), Mathf.Round(size.y * 500f), Mathf.Round(size.z * 500f), Mathf.Round(bevel * 1000f));
            if (boxCache.TryGetValue(key, out var cached)) return cached;
            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;
            float b = Mathf.Min(bevel, Mathf.Min(hx, Mathf.Min(hy, hz)) * 0.6f);
            Vector3 C(float sx, float y, float sz, float inset) => new Vector3(sx * (hx - inset), y, sz * (hz - inset));
            var lo = new[] { C(-1, -hy, -1, 0), C(-1, -hy, 1, 0), C(1, -hy, 1, 0), C(1, -hy, -1, 0) };
            var mid = new[] { C(-1, hy - b, -1, 0), C(-1, hy - b, 1, 0), C(1, hy - b, 1, 0), C(1, hy - b, -1, 0) };
            var hi = new[] { C(-1, hy, -1, b), C(-1, hy, 1, b), C(1, hy, 1, b), C(1, hy, -1, b) };
            var v = new List<Vector3>(48);
            var tris = new List<int>(72);
            void Quad(Vector3 a, Vector3 c1, Vector3 c2, Vector3 d)
            {
                Vector3 n = Vector3.Cross(c1 - a, c2 - a);
                Vector3 outward = (a + c1 + c2 + d) * 0.25f;
                int s = v.Count;
                if (Vector3.Dot(n, outward) >= 0f) { v.Add(a); v.Add(c1); v.Add(c2); v.Add(d); }
                else { v.Add(d); v.Add(c2); v.Add(c1); v.Add(a); }
                tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
                tris.Add(s); tris.Add(s + 2); tris.Add(s + 3);
            }
            Quad(hi[0], hi[1], hi[2], hi[3]);
            Quad(lo[3], lo[2], lo[1], lo[0]);
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Quad(lo[i], mid[i], mid[j], lo[j]);
                if (b > 0.0005f) Quad(mid[i], hi[i], hi[j], mid[j]);
            }
            var mesh = MeshFrom("Sky-glass block", v.ToArray(), tris.ToArray());
            boxCache[key] = mesh;
            return mesh;
        }

        /// <summary>Flat ring in the XZ plane facing up, outer radius 1.</summary>
        Mesh Annulus(float inner, float outer, int segments)
        {
            var v = new Vector3[segments * 2];
            var tris = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v[i * 2] = d * inner;
                v[i * 2 + 1] = d * outer;
                int n = (i + 1) % segments;
                int t = i * 6;
                tris[t] = i * 2; tris[t + 1] = n * 2; tris[t + 2] = i * 2 + 1;
                tris[t + 3] = i * 2 + 1; tris[t + 4] = n * 2; tris[t + 5] = n * 2 + 1;
            }
            var mesh = MeshFrom("Light ring", v, tris);
            if (mesh.normals[0].y < 0f)
            {
                Array.Reverse(tris);
                mesh.triangles = tris;
                mesh.RecalculateNormals();
            }
            return mesh;
        }

        /// <summary>A low-poly sphere of radius 0.5 (same size as Unity's primitive) built in code, so no collider ever exists.</summary>
        Mesh SphereMesh()
        {
            const int lat = 8, lon = 12;
            var v = new List<Vector3>();
            for (int i = 0; i <= lat; i++)
            {
                float th = Mathf.PI * i / lat;
                for (int j = 0; j <= lon; j++)
                {
                    float ph = 2f * Mathf.PI * j / lon;
                    v.Add(new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph)) * 0.5f);
                }
            }
            var tris = new List<int>();
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int a = i * (lon + 1) + j, b = a + lon + 1;
                    tris.Add(a); tris.Add(a + 1); tris.Add(b);
                    tris.Add(b); tris.Add(a + 1); tris.Add(b + 1);
                }
            var mesh = MeshFrom("Light orb", v.ToArray(), tris.ToArray());
            // make sure the faces point outwards
            var n = mesh.normals;
            if (Vector3.Dot(n[lon + 2], v[lon + 2]) < 0f)
            {
                tris.Reverse();
                mesh.triangles = tris.ToArray();
                mesh.RecalculateNormals();
            }
            return mesh;
        }

        Mesh MeshFrom(string name, Vector3[] vertices, int[] triangles)
        {
            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            meshes.Add(mesh);
            return mesh;
        }
    }
}
