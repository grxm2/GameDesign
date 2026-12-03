using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Stage 2 "Sunken Courtyard": a quicksand pit sunk into the courtyard floor, wired by rune channels to
    /// the Sun Pillar (a piston) and to the sun pump on the entry island.
    ///
    ///  • Quicksand: only Heavy (weight 3) breaks the sand crust and sinks to the cistern floor; everyone else
    ///    walks on top, and anyone who is not Heavy floats back up to the surface (Feather the fastest).
    ///  • Hydraulics: weight on the buried plate pushes the sand piston up to the entry island's ledge
    ///    (Heavy Tide sinks, Ember rides up). It stays up while the plate is pressed and sinks back after.
    ///  • Pump: stomping the brass pump on the entry island (weight 2 or more: Giant Ember) sends a pulse
    ///    down the pipe and blasts a sand geyser out of the cistern. Only someone light enough to float
    ///    (Feather Tide at the surface) rides it up and somersaults onto the entry island; anyone else
    ///    just bobs on the burble.
    ///
    /// Everything animates: the sand swirls (faster while someone sinks) and bubbles, sinking kicks up
    /// sand, the piston grinds up with a shake and dust, glowing pulses run along the pipes, the pump cap
    /// squashes, the geyser bursts up and collapses.
    /// </summary>
    public sealed class SandCistern : MonoBehaviour
    {
        [Header("Quicksand")]
        public BoxCollider crust;
        public WeightZone pool, buriedPlate;
        public Transform swirl;
        public Material sand;

        [Header("Piston")]
        public Rigidbody piston;
        public float pistonTravel = 3.6f, pistonSeconds = 2.2f, pistonHold = 1.2f;
        public Light pistonGlow;
        public Transform[] pipeToPiston;        // path points, basin -> piston
        public Transform[] pulsesToPiston;

        [Header("Pump and geyser")]
        public WeightZone pump;
        public Transform pumpCap;
        [Tooltip("Brass lever beside the pump plate: kicks up when the plate goes down.")]
        public Transform pumpLever;
        public float pumpWeight = 1.9f;
        public Transform[] pipeFromPump;        // path points, pump -> basin
        public Transform[] pulsesFromPump;
        public Transform geyser;                // column art, scaled on y (pivot at the sand surface)
        public Transform landing;
        public MushroomJiggle landingPad;
        public float flightSeconds = 2.0f, apex = 5.5f;

        [TextArea] public string weakHint = "The geyser only carries someone light enough to float on the sand.";
        [TextArea] public string sunkHint = "Whoever is buried under the sand can't ride the geyser. Float up first!";
        [TextArea] public string flyHint = "Whoosh! Up and out of the courtyard!";

        public bool PlatePressed { get; private set; }
        public bool PistonUp => pistonT >= 0.99f;
        public int Geysers { get; private set; }
        public int Rides { get; private set; }
        public int Burbles { get; private set; }

        Vector3 pistonRest, pumpCapBase;
        float pistonT, holdTimer, cooldown, hintCooldown, bubbleTimer, swirlSpeed = 20f, lastPump, pumpPress, pumpVel;
        float pulseA = -1f, pulseB = -1f;
        readonly HashSet<PlayerAbility> ignoring = new HashSet<PlayerAbility>();
        readonly HashSet<PlayerAbility> flying = new HashSet<PlayerAbility>();
        readonly List<PlayerAbility> scratch = new List<PlayerAbility>();

        float CrustTop => crust.bounds.max.y;

        void Awake()
        {
            pistonRest = piston.transform.localPosition;
            if (pumpCap) pumpCapBase = pumpCap.localPosition;
            if (geyser) geyser.localScale = new Vector3(1f, 0.001f, 1f);
            if (geyser) geyser.gameObject.SetActive(false);
        }

        static float Feet(PlayerAbility a) => a.transform.position.y - 0.5f * a.transform.localScale.y;

        /// <summary>
        /// Exact test in the zone's own (rotated) box. WeightZone.Occupants uses the world-axis bounds, which
        /// on the 45-degree-turned level would also count someone standing just outside the cistern's corners.
        /// </summary>
        static bool InBox(WeightZone zone, PlayerAbility a, float margin = 0f)
        {
            var box = zone.GetComponent<BoxCollider>();
            if (!box) return true;
            Vector3 p = box.transform.InverseTransformPoint(a.transform.position) - box.center;
            Vector3 h = box.size * 0.5f + Vector3.one * margin;
            return Mathf.Abs(p.x) <= h.x && Mathf.Abs(p.y) <= h.y && Mathf.Abs(p.z) <= h.z;
        }

        void Occupants(WeightZone zone, List<PlayerAbility> into, float margin = 0f)
        {
            into.Clear();
            foreach (var a in zone.Occupants) if (InBox(zone, a, margin)) into.Add(a);
        }

        float WeightIn(WeightZone zone, float margin = 0f)
        {
            Occupants(zone, weighing, margin);
            float w = 0f;
            foreach (var a in weighing) w += a.Weight;
            return w;
        }

        readonly List<PlayerAbility> weighing = new List<PlayerAbility>();

        void Ignore(PlayerAbility a, bool on)
        {
            var cap = a.GetComponent<CapsuleCollider>();
            if (!cap) return;
            Physics.IgnoreCollision(crust, cap, on);
            if (on) ignoring.Add(a); else ignoring.Remove(a);
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            cooldown -= dt;
            hintCooldown -= dt;

            // ---------------------------------------------------------- quicksand
            Occupants(pool, scratch);
            bool sinking = false;
            foreach (var a in scratch)
            {
                if (flying.Contains(a)) continue;
                var body = a.GetComponent<Rigidbody>();
                if (body.isKinematic) continue;
                float feet = Feet(a);
                if (a.Weight >= 2.9f)
                {
                    // Heavy breaks the crust and sinks slowly through the sand
                    if (!ignoring.Contains(a)) { Ignore(a, true); CoopFlight.Puffs(a.transform.position, 6, 0.22f, 1.6f, sand); }
                    var v = body.linearVelocity;
                    if (v.y < -1.4f) { v.y = -1.4f; body.linearVelocity = v; }
                    if (feet < CrustTop - 0.2f) sinking = true;
                }
                else if (feet < CrustTop - 0.04f)
                {
                    // not Heavy: buoyed back up to the surface. ForceAirborne keeps TravelerMovement from
                    // treating the cistern floor as ground (it would zero the upward velocity every step).
                    if (!ignoring.Contains(a)) Ignore(a, true);
                    var move = a.GetComponent<TravelerMovement>();
                    if (move) move.ForceAirborne(0.15f);
                    body.AddForce(-Physics.gravity, ForceMode.Acceleration);
                    var v = body.linearVelocity;
                    v.y = Mathf.MoveTowards(v.y, a.IsFeather ? 3.2f : 1.9f, 18f * dt);
                    body.linearVelocity = v;
                }
                else if (ignoring.Contains(a)) Ignore(a, false);
            }
            // anyone who left the cistern gets the crust back
            foreach (var a in new List<PlayerAbility>(ignoring))
                if (!a || (!scratch.Contains(a) && Feet(a) > CrustTop - 0.04f)) { if (a) Ignore(a, false); else ignoring.Remove(a); }
            swirlSpeed = Mathf.MoveTowards(swirlSpeed, sinking ? 140f : 20f, 120f * dt);

            // ---------------------------------------------------------- hydraulics: buried plate -> piston
            PlatePressed = WeightIn(buriedPlate) >= 2.9f;
            if (PlatePressed) holdTimer = pistonHold;
            else holdTimer -= dt;
            float target = holdTimer > 0f ? 1f : 0f;
            float before = pistonT;
            pistonT = Mathf.MoveTowards(pistonT, target, dt / pistonSeconds);
            bool moving = !Mathf.Approximately(before, pistonT);
            float e = pistonT * pistonT * (3f - 2f * pistonT);
            Vector3 shake = moving ? new Vector3(Random.Range(-0.02f, 0.02f), 0f, Random.Range(-0.02f, 0.02f)) : Vector3.zero;
            var parent = piston.transform.parent;
            piston.MovePosition(parent.TransformPoint(pistonRest + Vector3.up * (pistonTravel * e) + shake));
            if (moving && Random.value < 0.12f)
                CoopFlight.Puffs(piston.position + Vector3.up * 0.2f, 3, 0.25f, 1.2f, sand, 0.3f);
            if (PlatePressed && pulseA < 0f) pulseA = 0f;

            // ---------------------------------------------------------- pump -> geyser
            if (pump)
            {
                float w = WeightIn(pump, 0.1f);
                if (w >= pumpWeight && lastPump < pumpWeight && cooldown <= 0f) StartCoroutine(Erupt());
                lastPump = w;
            }
        }

        IEnumerator Erupt()
        {
            cooldown = 2.2f;
            Geysers++;
            pumpVel -= 2.4f;
            CoopFlight.Puffs(pump.transform.position, 7, 0.25f, 2f, sand);
            GameAudio.PlayAt("sand.pump", pump.transform.position);
            // the pulse runs down the pipe first, then the sand blows
            pulseB = 0f;
            yield return new WaitForSeconds(0.55f);

            StartCoroutine(Column());
            var origin = swirl ? swirl.position : crust.bounds.center + Vector3.up * crust.bounds.extents.y;
            CoopFlight.Puffs(origin, 12, 0.35f, 3.2f, sand, 1.4f);

            bool weak = false, sunk = false;
            int index = 0;
            Occupants(pool, scratch);
            foreach (var a in scratch)
            {
                if (flying.Contains(a)) continue;
                bool floating = Feet(a) > CrustTop - 0.35f;
                if (a.IsFeather && floating) StartCoroutine(Ride(a, index++));
                else if (!floating) sunk = true;
                else { weak = true; StartCoroutine(Burble(a)); }
            }
            if ((weak || sunk) && hintCooldown <= 0f && GameHUD.Instance)
            {
                hintCooldown = 5f;
                GameHUD.Instance.ShowHint(sunk && !weak ? sunkHint : weakHint, 5f);
            }
        }

        IEnumerator Ride(PlayerAbility who, int index)
        {
            flying.Add(who);
            Rides++;
            Ignore(who, false);
            yield return CoopFlight.HitStop();
            if (GameHUD.Instance) GameHUD.Instance.ShowHint(flyHint, 2.5f);
            var body = who.GetComponent<Rigidbody>();
            Vector3 side = landing.right * (index == 0 ? 0f : 1f);
            Vector3 to = landing.position + side + Vector3.up * (0.5f * who.transform.localScale.y + 0.05f);
            yield return CoopFlight.Arc(who, body.position, to, apex, flightSeconds, 1, true);
            CoopFlight.Puffs(landing.position, 10, 0.3f, 2.6f, sand);
            if (landingPad) landingPad.Poke(1f);
            flying.Remove(who);
        }

        IEnumerator Burble(PlayerAbility who)
        {
            flying.Add(who);
            Burbles++;
            var body = who.GetComponent<Rigidbody>();
            Vector3 at = body.position;
            yield return CoopFlight.Arc(who, at, new Vector3(at.x, CrustTop + 0.5f * who.transform.localScale.y + 0.05f, at.z), 1.1f, 0.7f, 0, false);
            flying.Remove(who);
        }

        /// <summary>The geyser column bursts up, wobbles, then collapses back into the sand.</summary>
        IEnumerator Column()
        {
            if (!geyser) yield break;
            geyser.gameObject.SetActive(true);
            float t = 0f;
            while (t < 1.6f)
            {
                t += Time.deltaTime;
                float y = t < 0.22f ? Mathf.SmoothStep(0f, 1.15f, t / 0.22f)
                        : t < 0.45f ? Mathf.Lerp(1.15f, 1f, (t - 0.22f) / 0.23f)
                        : t < 0.9f ? 1f + 0.05f * Mathf.Sin(t * 30f)
                        : Mathf.Lerp(1f, 0f, Mathf.SmoothStep(0f, 1f, (t - 0.9f) / 0.7f));
                float w = 1f + 0.08f * Mathf.Sin(t * 22f);
                geyser.localScale = new Vector3(w, Mathf.Max(0.001f, y), w);
                yield return null;
            }
            geyser.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------- visuals every frame
        void Update()
        {
            float dt = Time.deltaTime;
            if (swirl) swirl.Rotate(0f, swirlSpeed * dt, 0f, Space.Self);

            bubbleTimer -= dt;
            if (bubbleTimer <= 0f && swirl)
            {
                bubbleTimer = Random.Range(0.4f, 0.9f);
                var b = crust.bounds;
                var at = new Vector3(Random.Range(b.min.x + 0.4f, b.max.x - 0.4f), b.max.y - 0.2f, Random.Range(b.min.z + 0.4f, b.max.z - 0.4f));
                CoopFlight.Puffs(at, 2, 0.16f, 0.5f, sand, 1.6f);
            }

            if (pistonGlow) pistonGlow.intensity = Mathf.Lerp(pistonGlow.intensity, PlatePressed ? 2.2f : 0.5f + 0.25f * Mathf.Sin(Time.time * 2f), dt * 4f);

            if (pumpCap)
            {
                float targetPress = pump && lastPump > 0.05f ? -0.08f : 0f;
                pumpVel += (260f * (targetPress - pumpPress) - 2f * 0.3f * Mathf.Sqrt(260f) * pumpVel) * dt;
                pumpPress = Mathf.Clamp(pumpPress + pumpVel * dt, -0.22f, 0.1f);
                pumpCap.localPosition = pumpCapBase + Vector3.up * pumpPress;
                if (pumpLever) pumpLever.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(-12f, 38f, -pumpPress / 0.1f));
            }

            // glowing pulses run along the pipes
            if (PlatePressed && pulseA < 0f) pulseA = 0f;
            pulseA = RunPulses(pulsesToPiston, pipeToPiston, pulseA, 0.9f, PlatePressed);
            pulseB = RunPulses(pulsesFromPump, pipeFromPump, pulseB, 1.8f, false);
        }

        /// <summary>Moves a little train of glowing orbs along a path. Loops while 'loop', else runs once.</summary>
        static float RunPulses(Transform[] orbs, Transform[] path, float t, float speed, bool loop)
        {
            if (orbs == null || path == null || path.Length < 2) return t;
            if (t < 0f)
            {
                foreach (var o in orbs) if (o && o.gameObject.activeSelf) o.gameObject.SetActive(false);
                return t;
            }
            t += Time.deltaTime * speed;
            if (t > 1.35f) { if (loop) t = 0f; else t = -1f; }
            for (int i = 0; i < orbs.Length; i++)
            {
                float k = t - i * 0.12f;
                bool on = k >= 0f && k <= 1f;
                if (orbs[i].gameObject.activeSelf != on) orbs[i].gameObject.SetActive(on);
                if (on) orbs[i].position = Along(path, k);
            }
            return t;
        }

        static Vector3 Along(Transform[] path, float k)
        {
            float total = 0f;
            for (int i = 1; i < path.Length; i++) total += Vector3.Distance(path[i - 1].position, path[i].position);
            float d = k * total;
            for (int i = 1; i < path.Length; i++)
            {
                float seg = Vector3.Distance(path[i - 1].position, path[i].position);
                if (d <= seg) return Vector3.Lerp(path[i - 1].position, path[i].position, seg > 0f ? d / seg : 0f);
                d -= seg;
            }
            return path[path.Length - 1].position;
        }
    }
}
