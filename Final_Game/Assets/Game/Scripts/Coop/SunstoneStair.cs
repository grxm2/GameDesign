using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SkyIsle
{
    /// <summary>
    /// The sunwood stair: an open-riser wooden staircase that climbs the cliff from the entry island to the
    /// terrace. Before its switch is pressed only the two lantern arches stand, with a faint golden outline of
    /// the steps breathing between them. When the switch fires, a sun spark flies to the top and the stair
    /// assembles itself downhill: treads tumble into place with a shower of sparks, stringers, posts, rails and
    /// rope swags grow in, then the lanterns light one after another, bunting pops out under the arches and a
    /// warm sweep of light runs back up the steps. Once built, the treads dip under the players, the lanterns
    /// sway and flicker, the sign swings and little sun motes drift around the stair.
    /// The walkable surface is one smooth collider that never moves; everything else is visual.
    /// </summary>
    [RequireComponent(typeof(PuzzleLink))]
    public sealed class SunstoneStair : MonoBehaviour
    {
        public Transform switchPoint;
        public GameObject entryBlocker;
        public Vector3 start, crest, landing;
        [Header("Materials")]
        public Material sandstone;          // unused; kept so older scenes keep their references
        public Material gold, spectralGold;
        public Material wood, beam, rope, brass, lanternGlow;
        public Material[] flags;
        public AudioClip chime, assembly;
        public bool IsWalkable => solidDeck && solidDeck.activeSelf;

        const float HalfWidth = 1.02f;
        const int FlightPanels = 5, LandingPanels = 3;
        const float RestHalfLength = 0.58f;
        const float LightFlight = 0.45f, BuildTime = 1.3f, PopTime = 0.32f;
        const float DipDepth = 0.05f, LanternSize = 1.55f;
        static readonly Color Glow = new Color(1f, 0.60f, 0.20f);
        static readonly Color LanternLit = new Color(1f, 0.68f, 0.28f);
        static readonly Color[] WoodTones =
        {
            new Color(0.69f, 0.48f, 0.31f), new Color(0.62f, 0.42f, 0.27f),
            new Color(0.74f, 0.53f, 0.34f), new Color(0.58f, 0.39f, 0.25f),
        };

        enum Kind { Drop, Grow, Pop }

        sealed class Piece
        {
            public Transform t;
            public Vector3 pos, scale, grow, spin;
            public Quaternion rot;
            public float at;               // build order: 0 = top of the stair, 1 = bottom
            public Kind kind;
            public Renderer ghost;
            public bool dips, landed;
            public float dip, dipVelocity;
        }

        sealed class Lantern
        {
            public Transform hook;
            public Quaternion rot;
            public Renderer glass;
            public Light light;
            public float at, lit, phase;
        }

        sealed class Swinger { public Transform t; public Quaternion rot; public float phase, amount, speed; public Vector3 axis; }
        sealed class Chip { public Transform t; public Vector3 velocity; public float age; }
        sealed class Mote { public Transform t; public Vector3 home; public float phase, speed; }

        readonly List<Mesh> meshes = new List<Mesh>();
        readonly Dictionary<Vector4, Mesh> blockCache = new Dictionary<Vector4, Mesh>();
        readonly List<Piece> pieces = new List<Piece>();
        readonly List<Lantern> lanterns = new List<Lantern>();
        readonly List<Swinger> swingers = new List<Swinger>();
        readonly List<Piece> bunting = new List<Piece>();
        readonly List<Chip> chips = new List<Chip>();
        readonly List<Mote> motes = new List<Mote>();
        readonly List<Transform> players = new List<Transform>();
        Vector3[] path;
        float[] pathLength;
        PuzzleLink link;
        GameObject solidDeck;
        Transform deck, ghostRoot, arches, beacon, chipRoot;
        Light beaconLight;
        MaterialPropertyBlock block;
        System.Random random;
        bool started, built;
        float flourish = -1f, lastSearch = -10f;
        Mesh chipMesh;

        void Awake()
        {
            link = GetComponent<PuzzleLink>();
            block = new MaterialPropertyBlock();
            random = new System.Random(5207);
            if (!wood) wood = sandstone;
            if (!beam) beam = wood;
            if (!rope) rope = beam;
            if (!brass) brass = gold;
            if (!lanternGlow) lanternGlow = gold;

            solidDeck = Child("Assembled sandstone", transform).gameObject;   // name kept for tools that look for it
            solidDeck.SetActive(false);
            deck = Child("Sunwood stair", transform);
            ghostRoot = Child("Dormant outline", transform);
            arches = Child("Lantern arches", transform);
            chipRoot = Child("Build sparks", transform);
            BuildCollider();
            BuildStair();
            BuildArches();
            foreach (var p in pieces) p.t.gameObject.SetActive(false);
            foreach (var p in bunting) p.t.gameObject.SetActive(false);
            foreach (var l in lanterns) SetLantern(l, 0f, 0f);
        }

        /// <summary>Builds the stair now, as if its switch had been pressed (debug and capture tools).</summary>
        public void Assemble()
        {
            if (started) return;
            started = true;
            StartCoroutine(Reveal());
        }

        void Update()
        {
            if (!started && link.IsOn)
            {
                started = true;
                StartCoroutine(Reveal());
            }
            float t = Time.time, dt = Time.deltaTime;

            if (!started || !built) BreatheGhost(t);
            foreach (var s in swingers)
                s.t.localRotation = s.rot * Quaternion.AngleAxis(Mathf.Sin(t * s.speed + s.phase) * s.amount, s.axis);
            for (int i = 0; i < lanterns.Count; i++)
            {
                var l = lanterns[i];
                l.hook.localRotation = l.rot * Quaternion.Euler(Mathf.Sin(t * 1.3f + l.phase) * 5f, 0f, Mathf.Sin(t * 1.7f + l.phase * 1.4f) * 4f);
                if (l.lit > 0f)
                {
                    float flicker = 0.86f + 0.14f * Mathf.PerlinNoise(t * 3.1f, l.phase);
                    SetLantern(l, l.lit, flicker);
                }
            }
            UpdateChips(dt);
            if (built)
            {
                Dip(dt);
                Flourish(dt);
                foreach (var m in motes)
                {
                    if (!m.t.gameObject.activeSelf) m.t.gameObject.SetActive(true);
                    float k = t * m.speed + m.phase;
                    m.t.localPosition = m.home + new Vector3(Mathf.Sin(k) * 0.4f, Mathf.Sin(k * 1.7f) * 0.22f, Mathf.Cos(k * 0.8f) * 0.4f);
                    float fade = Mathf.Clamp01((flourish - 0.6f) / 0.8f);
                    m.t.localScale = Vector3.one * Mathf.Max(0.02f, 0.07f * fade * (0.6f + 0.4f * Mathf.Sin(k * 3.3f)));
                }
            }
        }

        // ------------------------------------------------------------------ geometry

        Vector3 RestStart => (start + crest) * 0.5f - Vector3.forward * RestHalfLength;
        Vector3 RestEnd => (start + crest) * 0.5f + Vector3.forward * RestHalfLength;

        /// <summary>The walkable surface: one joined mesh along the stair line, exactly as the puzzle was tuned.</summary>
        void BuildCollider()
        {
            int count = FlightPanels * 2 + 1 + LandingPanels;
            var top = new Vector3[(count + 1) * 2];
            var indices = new int[count * 6];
            Vector3 restStart = RestStart, restEnd = RestEnd;
            int upperFlight = FlightPanels + 1;
            int upperLanding = upperFlight + FlightPanels;
            for (int i = 0; i <= count; i++)
            {
                Vector3 at = i <= FlightPanels ? Vector3.Lerp(start, restStart, (float)i / FlightPanels)
                    : i <= upperLanding ? Vector3.Lerp(restEnd, crest, (float)(i - upperFlight) / FlightPanels)
                    : Vector3.Lerp(crest, landing, (float)(i - upperLanding) / LandingPanels);
                top[i * 2] = at - Vector3.right * HalfWidth;
                top[i * 2 + 1] = at + Vector3.right * HalfWidth;
                if (i == 0) continue;
                int row = i * 2 - 2, triangle = (i - 1) * 6;
                indices[triangle] = row; indices[triangle + 1] = row + 2; indices[triangle + 2] = row + 3;
                indices[triangle + 3] = row; indices[triangle + 4] = row + 3; indices[triangle + 5] = row + 1;
            }
            Mesh tread = MeshFrom("Joined tread", top, indices);
            // GrassStepTrail samples collider UVs. Zero UVs identify the tread as solid ground.
            tread.uv = new Vector2[top.Length];
            solidDeck.AddComponent<MeshCollider>().sharedMesh = tread;

            path = new[] { landing, crest, restEnd, restStart, start };
            pathLength = new float[path.Length];
            for (int i = 1; i < path.Length; i++) pathLength[i] = pathLength[i - 1] + Vector3.Distance(path[i - 1], path[i]);
        }

        void BuildStair()
        {
            Vector3 restStart = RestStart, restEnd = RestEnd;

            // threshold board on the sand at the foot of the stair
            var sill = Block("Threshold board", deck, new Vector3(HalfWidth * 2f + 0.24f, 0.07f, 0.42f), 0.02f, beam,
                start + new Vector3(0, -0.02f, -0.22f), Quaternion.identity);
            Add(sill, Kind.Drop, dips: true, ghost: true);

            Flight(start, restStart);
            Deck(restStart, restEnd, true);
            Flight(restEnd, crest);
            Deck(crest, landing, false);

            // posts, hand rails and rope swags
            var stations = new List<Vector3>
            {
                start + Vector3.forward * 0.06f, (start + restStart) * 0.5f, restStart,
                restEnd, (restEnd + crest) * 0.5f, crest, landing - Vector3.forward * 0.08f,
            };
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * (HalfWidth + 0.07f);
                for (int i = 0; i < stations.Count; i++)
                {
                    Vector3 s = stations[i] + Vector3.right * x;
                    var post = Block("Post", deck, new Vector3(0.13f, 1.38f, 0.13f), 0.02f, beam, s + Vector3.up * 0.31f, Quaternion.identity);
                    Add(post, Kind.Grow, grow: Vector3.up);
                    var cap = Block("Post cap", deck, new Vector3(0.18f, 0.05f, 0.18f), 0.015f, brass, s + Vector3.up * 1.02f, Quaternion.identity);
                    Add(cap, Kind.Pop);
                    var knob = Block("Post knob", deck, new Vector3(0.08f, 0.07f, 0.08f), 0.02f, brass, s + Vector3.up * 1.08f, Quaternion.Euler(0, 45, 0));
                    Add(knob, Kind.Pop);
                    if (i == 0) continue;
                    Vector3 prev = stations[i - 1] + Vector3.right * x;
                    var rail = Beam("Hand rail", prev + Vector3.up * 0.97f, s + Vector3.up * 0.97f, 0.085f, 0.07f, beam, 0.1f);
                    Add(rail, Kind.Grow, grow: Vector3.forward);
                    Swag(prev + Vector3.up * 0.52f, s + Vector3.up * 0.52f, 0.13f, 6);
                }
            }

            // lanterns on the outside of the rest-landing posts, halfway up
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 post = restEnd + Vector3.right * side * (HalfWidth + 0.07f) + Vector3.up * 0.9f;
                var arm = Block("Lantern arm", deck, new Vector3(0.5f, 0.06f, 0.07f), 0.01f, beam, post + Vector3.right * side * 0.24f, Quaternion.identity);
                Add(arm, Kind.Grow, grow: Vector3.right);
                var lantern = MakeLantern(deck, post + new Vector3(side * 0.44f, -0.03f, 0f));
                Add(lantern.hook, Kind.Pop);
            }

            Stilts(restStart, restEnd);
            MidStilts(start, restStart);
            MidStilts(restEnd, crest);

            // sun motes for later
            for (int i = 0; i < 12; i++)
            {
                float s = (i + 0.5f) / 12f;
                Vector3 home = PathAt(s) + new Vector3(Rand(-1.9f, 1.9f), Rand(0.5f, 1.6f), Rand(-0.3f, 0.3f));
                var mote = Block("Sun mote", deck, Vector3.one, 0.2f, gold, home, Quaternion.Euler(Rand(0, 90), Rand(0, 90), 0));
                mote.shadowCastingMode = ShadowCastingMode.Off;
                mote.transform.localScale = Vector3.one * 0.02f;
                mote.gameObject.SetActive(false);
                motes.Add(new Mote { t = mote.transform, home = home, phase = Rand(0, 6.28f), speed = Rand(0.5f, 0.9f) });
            }
        }

        /// <summary>Open-riser treads between two closed stringers, one tread per ~25 cm of rise.</summary>
        void Flight(Vector3 a, Vector3 b)
        {
            float rise = b.y - a.y, run = b.z - a.z;
            int n = Mathf.Max(3, Mathf.RoundToInt(Mathf.Abs(rise) / 0.25f));
            float depth = run / n;
            for (int k = 0; k < n; k++)
            {
                Vector3 c = Vector3.Lerp(a, b, (k + 0.5f) / n);
                var size = new Vector3(HalfWidth * 2f - 0.07f + Rand(-0.03f, 0.03f), 0.075f, depth + 0.07f);
                var tread = Block("Tread", deck, size, 0.018f, wood, c + new Vector3(Rand(-0.02f, 0.02f), -0.06f, 0f),
                    Quaternion.Euler(0f, Rand(-1.4f, 1.4f), Rand(-0.6f, 0.6f)));
                Tint(tread);
                Studs(tread.transform, size);
                Add(tread, Kind.Drop, dips: true, ghost: true);

                Vector3 p0 = Vector3.Lerp(a, b, (float)k / n), p1 = Vector3.Lerp(a, b, (k + 1f) / n);
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 off = new Vector3(side * (HalfWidth + 0.035f), -0.09f, 0f);
                    var stringer = Beam("Stringer", p0 + off, p1 + off, 0.11f, 0.32f, beam, 0f);
                    Add(stringer, Kind.Grow, grow: Vector3.forward);
                }
            }
        }

        /// <summary>A flat boardwalk: planks laid across, two runners underneath and a fascia on each side.</summary>
        void Deck(Vector3 a, Vector3 b, bool joists)
        {
            float len = b.z - a.z;
            int n = Mathf.Max(2, Mathf.RoundToInt(len / 0.3f));
            float pitch = len / n;
            for (int k = 0; k < n; k++)
            {
                Vector3 c = Vector3.Lerp(a, b, (k + 0.5f) / n);
                var size = new Vector3(HalfWidth * 2f - 0.04f + Rand(-0.04f, 0.04f), 0.085f, pitch - 0.028f);
                var plank = Block("Deck plank", deck, size, 0.018f, wood, c + new Vector3(Rand(-0.02f, 0.02f), -0.0425f + Rand(-0.006f, 0.004f), 0f),
                    Quaternion.Euler(0f, Rand(-1.2f, 1.2f), 0f));
                Tint(plank);
                Studs(plank.transform, size);
                Add(plank, Kind.Drop, dips: true, ghost: true);
            }
            foreach (float x in new[] { -0.7f, 0.7f })
                Add(Beam("Runner", a + new Vector3(x, -0.17f, 0f), b + new Vector3(x, -0.17f, 0f), 0.14f, 0.16f, beam, 0f), Kind.Grow, grow: Vector3.forward);
            foreach (float side in new[] { -1f, 1f })
                Add(Beam("Fascia", a + new Vector3(side * (HalfWidth + 0.01f), -0.1f, 0f), b + new Vector3(side * (HalfWidth + 0.01f), -0.1f, 0f),
                    0.07f, 0.2f, beam, 0.02f), Kind.Grow, grow: Vector3.forward);
            if (!joists) return;
            foreach (var z in new[] { a, b })
                Add(Block("Joist", deck, new Vector3(HalfWidth * 2f + 0.34f, 0.14f, 0.16f), 0.02f, beam, z + new Vector3(0, -0.2f, 0), Quaternion.identity),
                    Kind.Grow, grow: Vector3.right);
        }

        /// <summary>Two brass nail heads at each end of a board; they ride along with it.</summary>
        void Studs(Transform board, Vector3 size)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                var stud = Block("Nail", board, new Vector3(0.045f, 0.02f, 0.045f), 0.008f, brass,
                    new Vector3(side * (size.x * 0.5f - 0.09f), size.y * 0.5f + 0.004f, 0f), Quaternion.Euler(0, 45, 0));
                stud.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        void Swag(Vector3 a, Vector3 b, float sag, int segments)
        {
            Vector3 Curve(float u) => Vector3.Lerp(a, b, u) + Vector3.down * (4f * sag * u * (1f - u));
            for (int i = 0; i < segments; i++)
            {
                var r = Beam("Rope", Curve((float)i / segments), Curve((i + 1f) / segments), 0.035f, 0.035f, rope, 0.02f);
                r.shadowCastingMode = ShadowCastingMode.Off;
                Add(r, Kind.Grow, grow: Vector3.forward);
            }
        }

        /// <summary>Legs under the rest landing, down to whatever ground is below, braced with an X on each side.</summary>
        void Stilts(Vector3 a, Vector3 b)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 topA = a + new Vector3(side * (HalfWidth - 0.14f), -0.27f, 0.12f);
                Vector3 topB = b + new Vector3(side * (HalfWidth - 0.14f), -0.27f, -0.12f);
                bool hasA = Ground(topA, out Vector3 footA), hasB = Ground(topB, out Vector3 footB);
                if (hasA) Leg(topA, footA);
                if (hasB) Leg(topB, footB);
                if (hasA && hasB)
                {
                    float low = Mathf.Max(footA.y, footB.y) + 0.35f;
                    if (topA.y - low < 0.6f) continue;
                    Vector3 o = Vector3.right * side * 0.09f;
                    Add(Beam("Brace", new Vector3(topA.x, topA.y - 0.1f, topA.z) + o, new Vector3(topB.x, low, topB.z) + o, 0.05f, 0.1f, beam, 0f), Kind.Grow, grow: Vector3.forward);
                    Add(Beam("Brace", new Vector3(topB.x, topB.y - 0.1f, topB.z) + o * 1.6f, new Vector3(topA.x, low, topA.z) + o * 1.6f, 0.05f, 0.1f, beam, 0f), Kind.Grow, grow: Vector3.forward);
                }
            }
        }

        void MidStilts(Vector3 a, Vector3 b)
        {
            Vector3 mid = (a + b) * 0.5f;
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 top = mid + new Vector3(side * (HalfWidth + 0.035f), -0.3f, 0f);
                if (Ground(top, out Vector3 foot)) Leg(top, foot);
            }
        }

        void Leg(Vector3 top, Vector3 foot)
        {
            float len = top.y - foot.y + 0.12f;
            if (len < 0.3f) return;
            var leg = Block("Stilt", deck, new Vector3(0.16f, len, 0.16f), 0.025f, beam, new Vector3(top.x, (top.y + foot.y - 0.12f) * 0.5f, top.z), Quaternion.identity);
            Add(leg, Kind.Grow, grow: Vector3.up);
            var foot2 = Block("Stilt foot", deck, new Vector3(0.26f, 0.08f, 0.26f), 0.02f, beam, new Vector3(foot.x, foot.y + 0.02f, foot.z), Quaternion.identity);
            Add(foot2, Kind.Pop);
        }

        /// <summary>Finds static ground under a local point (ignores players, lifts and triggers).</summary>
        bool Ground(Vector3 local, out Vector3 hitLocal)
        {
            hitLocal = local;
            Vector3 from = transform.TransformPoint(local);
            var hits = Physics.RaycastAll(from, Vector3.down, 6.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            foreach (var h in hits)
            {
                if (h.collider.attachedRigidbody || h.collider.transform.IsChildOf(transform)) continue;
                if (h.distance < best) { best = h.distance; hitLocal = transform.InverseTransformPoint(h.point); }
            }
            return best < 6.5f && best > 0.25f;
        }

        // ------------------------------------------------------------------ arches, lanterns and bunting

        void BuildArches()
        {
        }

        void Arch(string name, Vector3 foot, bool sign)
        {
            var root = Child(name, arches);
            root.localPosition = foot;
            const float height = 3.3f;
            float px = HalfWidth + 0.32f;
            foreach (float side in new[] { -1f, 1f })
            {
                Block("Arch post", root, new Vector3(0.21f, height + 0.1f, 0.21f), 0.03f, beam, new Vector3(side * px, height * 0.5f - 0.05f, 0), Quaternion.identity);
                Block("Arch post base", root, new Vector3(0.32f, 0.16f, 0.32f), 0.03f, beam, new Vector3(side * px, 0.05f, 0), Quaternion.identity);
                Block("Arch brass band", root, new Vector3(0.24f, 0.06f, 0.24f), 0.015f, brass, new Vector3(side * px, 0.6f, 0), Quaternion.identity);
                Block("Arch brass band", root, new Vector3(0.24f, 0.06f, 0.24f), 0.015f, brass, new Vector3(side * px, height - 0.55f, 0), Quaternion.identity);
                // upswept roof halves
                Block("Arch roof", root, new Vector3(px + 0.55f, 0.08f, 0.46f), 0.025f, wood,
                    new Vector3(side * (px + 0.55f) * 0.5f, height + 0.17f + 0.04f, 0), Quaternion.Euler(0, 0, side * 6f));
                MakeLantern(root, new Vector3(side * (px + 0.3f), height - 0.08f, 0));
            }
            Block("Arch beam", root, new Vector3(px * 2f + 0.9f, 0.2f, 0.27f), 0.035f, beam, new Vector3(0, height + 0.02f, 0), Quaternion.identity);
            Block("Arch lintel", root, new Vector3(px * 2f + 0.3f, 0.12f, 0.17f), 0.025f, beam, new Vector3(0, height - 0.55f, 0), Quaternion.identity);
            Block("Arch brass ridge", root, new Vector3(0.22f, 0.12f, 0.5f), 0.03f, brass, new Vector3(0, height + 0.27f, 0), Quaternion.identity);

            if (sign)
            {
                // a plaque mounted between the lintel and the beam, with a gold sun on both faces
                var plaque = Child("Sign", root);
                plaque.localPosition = new Vector3(0, height - 0.27f, 0);
                Block("Sign board", plaque, new Vector3(0.92f, 0.34f, 0.08f), 0.025f, wood, Vector3.zero, Quaternion.identity);
                foreach (float x in new[] { -0.5f, 0.5f })
                    Block("Sign frame", plaque, new Vector3(0.07f, 0.4f, 0.11f), 0.015f, beam, new Vector3(x, 0, 0), Quaternion.identity);
                foreach (float face in new[] { -1f, 1f })
                {
                    Vector3 c = new Vector3(0, 0, face * 0.045f);
                    var disc = Child("Sun", plaque);
                    disc.localPosition = c;
                    disc.localRotation = Quaternion.Euler(0, face < 0 ? 0f : 180f, 0);
                    disc.gameObject.AddComponent<MeshFilter>().sharedMesh = Disc(0.085f, 18);
                    var dr = disc.gameObject.AddComponent<MeshRenderer>();
                    dr.sharedMaterial = gold;
                    dr.shadowCastingMode = ShadowCastingMode.Off;
                    for (int r = 0; r < 10; r++)
                    {
                        float ang = r * 36f;
                        Vector3 dir = Quaternion.Euler(0, 0, ang) * Vector3.up;
                        var ray = Block("Sun ray", plaque, new Vector3(0.025f, r % 2 == 0 ? 0.06f : 0.04f, 0.012f), 0f, gold,
                            c + dir * (r % 2 == 0 ? 0.13f : 0.12f), Quaternion.Euler(0, 0, ang));
                        ray.shadowCastingMode = ShadowCastingMode.Off;
                    }
                }
                return;
            }

            // bunting under the beam, hidden until the stair wakes
            Vector3 a = new Vector3(-px + 0.1f, height - 0.66f, 0.06f), b = new Vector3(px - 0.1f, height - 0.66f, 0.06f);
            const float sag = 0.12f;
            Vector3 Curve(float u) => Vector3.Lerp(a, b, u) + Vector3.down * (4f * sag * u * (1f - u));
            var line = Child("Bunting", root);
            for (int i = 0; i < 8; i++)
            {
                var seg = Beam("Bunting string", Curve(i / 8f), Curve((i + 1) / 8f), 0.018f, 0.018f, rope, 0.01f, line);
                seg.shadowCastingMode = ShadowCastingMode.Off;
                bunting.Add(new Piece { t = seg.transform, pos = seg.transform.localPosition, rot = seg.transform.localRotation, scale = seg.transform.localScale, at = 0f, kind = Kind.Grow, grow = Vector3.forward });
            }
            const int count = 9;
            for (int i = 0; i < count; i++)
            {
                float u = (i + 0.5f) / count;
                var pivot = Child("Pennant", line);
                pivot.localPosition = Curve(u);
                var mr = pivot.gameObject.AddComponent<MeshRenderer>();
                pivot.gameObject.AddComponent<MeshFilter>().sharedMesh = Pennant(0.2f, 0.27f);
                mr.sharedMaterial = flags != null && flags.Length > 0 ? flags[i % flags.Length] : brass;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                swingers.Add(new Swinger { t = pivot, rot = pivot.localRotation, phase = i * 0.8f, amount = 16f, speed = 3.6f, axis = Vector3.right });
                bunting.Add(new Piece { t = pivot, pos = pivot.localPosition, rot = pivot.localRotation, scale = Vector3.one, at = 0.15f + u * 0.5f, kind = Kind.Pop });
            }
        }

        Lantern MakeLantern(Transform parent, Vector3 at)
        {
            var hook = Child("Lantern", parent);
            hook.localPosition = at;
            hook.localScale = Vector3.one * LanternSize;
            Block("Cord", hook, new Vector3(0.02f, 0.14f, 0.02f), 0f, rope, new Vector3(0, -0.07f, 0), Quaternion.identity);
            Block("Ring", hook, new Vector3(0.07f, 0.04f, 0.07f), 0.01f, brass, new Vector3(0, -0.13f, 0), Quaternion.Euler(0, 45, 0));
            Block("Roof", hook, new Vector3(0.24f, 0.05f, 0.24f), 0.02f, brass, new Vector3(0, -0.18f, 0), Quaternion.identity);
            Block("Roof top", hook, new Vector3(0.13f, 0.05f, 0.13f), 0.015f, brass, new Vector3(0, -0.145f, 0), Quaternion.identity);
            var glass = Block("Glass", hook, new Vector3(0.15f, 0.22f, 0.15f), 0.02f, lanternGlow, new Vector3(0, -0.33f, 0), Quaternion.identity);
            glass.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var c in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
                Block("Bar", hook, new Vector3(0.028f, 0.25f, 0.028f), 0f, beam, new Vector3(c.x * 0.085f, -0.33f, c.y * 0.085f), Quaternion.identity);
            Block("Base", hook, new Vector3(0.21f, 0.045f, 0.21f), 0.015f, brass, new Vector3(0, -0.47f, 0), Quaternion.identity);
            var lightGo = Child("Glow", hook);
            lightGo.localPosition = new Vector3(0, -0.33f, 0);
            var light = lightGo.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.74f, 0.4f);
            light.range = 3.8f;
            light.intensity = 0f;
            light.shadows = LightShadows.None;
            var l = new Lantern { hook = hook, rot = hook.localRotation, glass = glass, light = light, phase = Rand(0f, 6.28f),
                at = At(transform.InverseTransformPoint(hook.position)) };
            lanterns.Add(l);
            return l;
        }

        void SetLantern(Lantern l, float lit, float flicker)
        {
            l.glass.GetPropertyBlock(block);
            block.SetColor("_Color", Color.Lerp(new Color(0.55f, 0.5f, 0.42f), new Color(1f, 0.9f, 0.7f), lit));
            block.SetColor("_EmissionColor", LanternLit * (1.7f * lit * flicker));
            l.glass.SetPropertyBlock(block);
            l.light.intensity = 1.5f * lit * flicker;
            l.light.enabled = lit > 0.01f;
        }

        // ------------------------------------------------------------------ the reveal

        IEnumerator Reveal()
        {
            MakeBeacon();
            Vector3 from = switchPoint ? switchPoint.position + Vector3.up * 0.35f : transform.TransformPoint(landing);
            Vector3 top = transform.TransformPoint(landing + Vector3.up * 0.3f);
            if (chime) AudioSource.PlayClipAtPoint(chime, from, 0.8f);
            for (float t = 0f; t < LightFlight; t += Time.deltaTime)
            {
                float k = t / LightFlight;
                beacon.position = Vector3.Lerp(from, top, Mathf.SmoothStep(0f, 1f, k)) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.85f);
                yield return null;
            }

            if (assembly) AudioSource.PlayClipAtPoint(assembly, top, 0.75f);
            int landedCount = 0;
            for (float clock = 0f; clock < BuildTime + PopTime; clock += Time.deltaTime)
            {
                float front = Mathf.Clamp01(clock / BuildTime);
                beacon.position = transform.TransformPoint(PathAt(front) + Vector3.up * 0.3f);
                foreach (var p in pieces)
                {
                    float u = (clock - p.at * BuildTime) / PopTime;
                    if (u <= 0f) continue;
                    if (!p.t.gameObject.activeSelf)
                    {
                        p.t.gameObject.SetActive(true);
                        if (p.ghost) p.ghost.enabled = false;
                    }
                    Pose(p, Mathf.Clamp01(u));
                    if (p.kind == Kind.Drop && !p.landed && u >= 0.75f)
                    {
                        p.landed = true;
                        Sparks(p.t.localPosition, 3);
                        if (chime && ++landedCount % 9 == 0) AudioSource.PlayClipAtPoint(chime, p.t.position, 0.22f);
                    }
                }
                yield return null;
            }
            foreach (var p in pieces)
            {
                p.t.gameObject.SetActive(true);
                Pose(p, 1f);
                if (p.ghost) p.ghost.enabled = false;
            }
            ghostRoot.gameObject.SetActive(false);

            // The look is finished; the walkable surface arrives with it.
            solidDeck.SetActive(true);
            if (entryBlocker) entryBlocker.SetActive(false);
            built = true;
            flourish = 0f;
            if (GameHUD.Instance) GameHUD.Instance.ShowHint("The sunwood stair is built! Climb up to your partner.", 4.5f);

            // a warm sweep of light runs back up the steps while the lanterns catch
            const float sweep = 1.15f;
            for (float t = 0f; t < sweep; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / sweep);
                beacon.position = transform.TransformPoint(PathAt(1f - k) + Vector3.up * 0.45f);
                beaconLight.intensity = 3.4f;
                yield return null;
            }
            for (float t = 0f; t < 0.45f; t += Time.deltaTime)
            {
                float fade = 1f - Mathf.SmoothStep(0f, 1f, t / 0.45f);
                beaconLight.intensity = 3.4f * fade;
                beacon.localScale = Vector3.one * Mathf.Lerp(0.04f, 0.24f, fade);
                yield return null;
            }
            Destroy(beacon.gameObject);
        }

        void Pose(Piece p, float u)
        {
            switch (p.kind)
            {
                case Kind.Drop:
                {
                    float e = EaseOutBack(u);
                    float fall = 1f - Mathf.Clamp01(u * 1.15f);
                    p.t.localPosition = p.pos + Vector3.up * (0.9f * fall * fall) + Vector3.down * Mathf.Max(0f, e - 1f) * 0.25f;
                    p.t.localRotation = p.rot * Quaternion.Euler(p.spin * (1f - Mathf.Clamp01(e)));
                    p.t.localScale = p.scale * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(e));
                    break;
                }
                case Kind.Grow:
                {
                    float e = Mathf.Max(0.02f, 1f - Mathf.Pow(1f - u, 3f));
                    p.t.localScale = Vector3.Scale(p.scale, Vector3.one + p.grow * (e - 1f));
                    break;
                }
                default:
                    p.t.localScale = p.scale * Mathf.Max(0.02f, EaseOutBack(u));
                    break;
            }
        }

        /// <summary>After the stair is solid: lanterns catch top to bottom, bunting pops out, motes appear.</summary>
        void Flourish(float dt)
        {
            if (flourish < 0f || flourish > 4f) return;
            flourish += dt;
            var order = lanterns;
            for (int i = 0; i < order.Count; i++)
            {
                var l = order[i];
                float startAt = 0.05f + l.at * 0.9f;
                float k = Mathf.Clamp01((flourish - startAt) / 0.35f);
                if (k <= 0f) continue;
                l.lit = k < 1f ? EaseOutBack(k) : 1f;
                if (k < 1f) l.hook.localScale = Vector3.one * LanternSize * (1f + 0.25f * Mathf.Sin(k * Mathf.PI));
                else l.hook.localScale = Vector3.one * LanternSize;
            }
            foreach (var p in bunting)
            {
                float u = Mathf.Clamp01((flourish - 0.25f - p.at) / 0.35f);
                if (u <= 0f) continue;
                if (!p.t.gameObject.activeSelf) p.t.gameObject.SetActive(true);
                if (p.kind == Kind.Grow) p.t.localScale = Vector3.Scale(p.scale, Vector3.one + p.grow * (Mathf.Max(0.02f, 1f - Mathf.Pow(1f - u, 3f)) - 1f));
                else p.t.localScale = p.scale * Mathf.Max(0.02f, EaseOutBack(u));
            }
        }

        /// <summary>Before the reveal: a faint golden outline of every board breathes, with a wave climbing the stair.</summary>
        void BreatheGhost(float t)
        {
            if (!ghostRoot.gameObject.activeSelf) return;
            foreach (var p in pieces)
            {
                if (!p.ghost || !p.ghost.enabled) continue;
                float wave = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 2.2f + p.at * 9f), 3f);
                p.ghost.GetPropertyBlock(block);
                block.SetColor("_Color", new Color(1f, 0.78f, 0.38f, 0.07f + 0.16f * wave));
                block.SetColor("_EmissionColor", Glow * (0.25f + 0.9f * wave));
                p.ghost.SetPropertyBlock(block);
            }
        }

        /// <summary>The boards give a little under the players' feet (visual only).</summary>
        void Dip(float dt)
        {
            if (players.Count == 0 && Time.time - lastSearch > 1.5f)
            {
                lastSearch = Time.time;
                foreach (var a in FindObjectsByType<PlayerAbility>(FindObjectsSortMode.None)) players.Add(a.transform);
            }
            players.RemoveAll(x => !x);
            foreach (var p in pieces)
            {
                if (!p.dips) continue;
                float target = 0f;
                foreach (var pl in players)
                {
                    Vector3 lp = transform.InverseTransformPoint(pl.position);
                    float dz = Mathf.Abs(lp.z - p.pos.z), dx = Mathf.Abs(lp.x - p.pos.x), dy = lp.y - p.pos.y;
                    if (dx < HalfWidth + 0.15f && dz < 0.55f && dy > -0.45f && dy < 1.4f)
                        target = Mathf.Max(target, DipDepth * (1f - dz / 0.55f));
                }
                p.dipVelocity += (target - p.dip) * 170f * dt;
                p.dipVelocity *= Mathf.Exp(-dt * 11f);
                p.dip += p.dipVelocity * dt;
                p.t.localPosition = p.pos + Vector3.down * p.dip;
            }
        }

        void Sparks(Vector3 at, int count)
        {
            if (!chipMesh) chipMesh = BlockMesh(Vector3.one * 0.05f, 0.01f);
            for (int i = 0; i < count; i++)
            {
                Chip c = null;
                if (chips.Count >= 48) { c = chips[0]; chips.RemoveAt(0); }
                if (c == null)
                {
                    var t = Child("Spark", chipRoot);
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh = chipMesh;
                    var r = t.gameObject.AddComponent<MeshRenderer>();
                    r.sharedMaterial = gold;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    c = new Chip { t = t };
                }
                float side = i % 2 == 0 ? -1f : 1f;
                c.t.localPosition = at + new Vector3(side * Rand(0.3f, HalfWidth), 0.05f, Rand(-0.1f, 0.1f));
                c.velocity = new Vector3(side * Rand(0.4f, 1.3f), Rand(1.2f, 2.2f), Rand(-0.5f, 0.5f));
                c.age = 0f;
                c.t.gameObject.SetActive(true);
                chips.Add(c);
            }
        }

        void UpdateChips(float dt)
        {
            foreach (var c in chips)
            {
                if (!c.t.gameObject.activeSelf) continue;
                c.age += dt;
                c.velocity += Vector3.down * 5f * dt;
                c.t.localPosition += c.velocity * dt;
                c.t.localRotation *= Quaternion.Euler(400f * dt, 300f * dt, 0f);
                float life = 1f - c.age / 0.55f;
                if (life <= 0f) c.t.gameObject.SetActive(false);
                else c.t.localScale = Vector3.one * Mathf.Max(0.02f, life);
            }
        }

        void MakeBeacon()
        {
            var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spark.name = "Travelling sun spark";
            var collider = spark.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            beacon = spark.transform;
            beacon.SetParent(transform, false);
            beacon.localScale = Vector3.one * 0.24f;
            spark.GetComponent<Renderer>().sharedMaterial = gold;
            beaconLight = spark.AddComponent<Light>();
            beaconLight.color = Glow;
            beaconLight.range = 3.2f;
            beaconLight.intensity = 3.4f;
        }

        // ------------------------------------------------------------------ helpers

        void Add(Renderer r, Kind kind, bool dips = false, bool ghost = false, Vector3 grow = default) => Add(r.transform, kind, dips, ghost, grow);

        void Add(Transform t, Kind kind, bool dips = false, bool ghost = false, Vector3 grow = default)
        {
            var p = new Piece
            {
                t = t, pos = t.localPosition, rot = t.localRotation, scale = t.localScale, kind = kind, grow = grow, dips = dips,
                at = At(t.localPosition),
                spin = new Vector3(Rand(-14f, 14f), Rand(-32f, 32f), Rand(-18f, 18f)),
            };
            if (ghost)
            {
                var mf = t.GetComponent<MeshFilter>();
                var g = Child("Outline", ghostRoot);
                g.localPosition = t.localPosition;
                g.localRotation = t.localRotation;
                g.localScale = t.localScale * 1.01f;
                g.gameObject.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var gr = g.gameObject.AddComponent<MeshRenderer>();
                gr.sharedMaterial = spectralGold;
                gr.shadowCastingMode = ShadowCastingMode.Off;
                gr.receiveShadows = false;
                p.ghost = gr;
            }
            pieces.Add(p);
        }

        /// <summary>Order along the stair, 0 at the top landing and 1 at the foot.</summary>
        float At(Vector3 local)
        {
            float best = float.MaxValue, at = 0f;
            for (int i = 1; i < path.Length; i++)
            {
                Vector3 a = path[i - 1], b = path[i], ab = b - a;
                float u = Mathf.Clamp01(Vector3.Dot(local - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                float d = (a + ab * u - local).sqrMagnitude;
                if (d < best) { best = d; at = (pathLength[i - 1] + ab.magnitude * u) / pathLength[path.Length - 1]; }
            }
            return Mathf.Clamp01(at);
        }

        Vector3 PathAt(float s)
        {
            float target = Mathf.Clamp01(s) * pathLength[path.Length - 1];
            for (int i = 1; i < path.Length; i++)
                if (target <= pathLength[i] || i == path.Length - 1)
                {
                    float seg = Mathf.Max(1e-4f, pathLength[i] - pathLength[i - 1]);
                    return Vector3.Lerp(path[i - 1], path[i], (target - pathLength[i - 1]) / seg);
                }
            return path[path.Length - 1];
        }

        void Tint(Renderer r)
        {
            r.GetPropertyBlock(block);
            Color c = WoodTones[random.Next(WoodTones.Length)] * Rand(0.94f, 1.06f);
            c.a = 1f;
            block.SetColor("_Color", c);
            r.SetPropertyBlock(block);
        }

        float Rand(float a, float b) => a + (float)random.NextDouble() * (b - a);

        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            x = Mathf.Clamp01(x) - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        MeshRenderer Beam(string name, Vector3 from, Vector3 to, float width, float height, Material m, float extra, Transform parent = null)
        {
            Vector3 d = to - from;
            float len = d.magnitude + extra;
            var rot = d.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > 0.98f ? Vector3.forward : Vector3.up) : Quaternion.identity;
            return Block(name, parent ? parent : deck, new Vector3(width, height, Mathf.Max(0.01f, len)), Mathf.Min(width, height) * 0.18f, m, (from + to) * 0.5f, rot);
        }

        MeshRenderer Block(string name, Transform parent, Vector3 size, float bevel, Material m, Vector3 pos, Quaternion rot)
        {
            var t = Child(name, parent);
            t.localPosition = pos;
            t.localRotation = rot;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = BlockMesh(size, bevel);
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            return r;
        }

        /// <summary>A box whose top edges are bevelled, so boards catch a highlight along their edges.</summary>
        Mesh BlockMesh(Vector3 size, float bevel)
        {
            var key = new Vector4(Mathf.Round(size.x * 500f), Mathf.Round(size.y * 500f), Mathf.Round(size.z * 500f), Mathf.Round(bevel * 1000f));
            if (blockCache.TryGetValue(key, out var cached)) return cached;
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
            var mesh = MeshFrom("Board", v.ToArray(), tris.ToArray());
            blockCache[key] = mesh;
            return mesh;
        }

        Mesh Disc(float radius, int segments)
        {
            var v = new Vector3[segments + 1];
            var tris = new int[segments * 3];
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                v[i + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius;
                // facing -z (towards a viewer standing in front of the sign)
                tris[i * 3] = 0; tris[i * 3 + 1] = (i + 1) % segments + 1; tris[i * 3 + 2] = i + 1;
            }
            var mesh = MeshFrom("Sun disc", v, tris);
            if (Vector3.Dot(mesh.normals[0], Vector3.back) < 0f)
            {
                System.Array.Reverse(tris);
                mesh.triangles = tris;
                mesh.RecalculateNormals();
            }
            return mesh;
        }

        Mesh Pennant(float width, float height)
        {
            var v = new[] { new Vector3(-width * 0.5f, 0, 0), new Vector3(width * 0.5f, 0, 0), new Vector3(0, -height, 0),
                            new Vector3(-width * 0.5f, 0, 0), new Vector3(width * 0.5f, 0, 0), new Vector3(0, -height, 0) };
            var tris = new[] { 0, 1, 2, 5, 4, 3 };
            return MeshFrom("Pennant", v, tris);
        }

        static Transform Child(string name, Transform parent)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        Mesh MeshFrom(string name, Vector3[] vertices, int[] triangles)
        {
            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            meshes.Add(mesh);
            return mesh;
        }

        void OnDestroy()
        {
            foreach (Mesh mesh in meshes) if (mesh) Destroy(mesh);
        }
    }
}
