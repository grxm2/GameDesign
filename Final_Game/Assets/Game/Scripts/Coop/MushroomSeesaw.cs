using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Stage 1 mushroom seesaw. A log plank on a squat mushroom at the summit's edge, its low
    /// "launch" end aimed across the gap at the waygate court. Whoever LANDS hard on the high "slam"
    /// end (or suddenly grows heavier on it), or steps onto the bell mushroom on the court that is
    /// tied to the slam end with a vine, slams the plank and flings whoever stands on the launch end.
    ///
    /// The rule players learn: the slam must be at least <see cref="requiredRatio"/> times heavier
    /// than the flyer (weights: Feather 0.1, Tiny 0.5, Normal 1, Giant 2, Heavy 3).
    ///   Giant Ember (2) -> Feather Tide (0.1): flies across.   Heavy Tide (3) -> Tiny Ember (0.5): flies across.
    ///   Anything weaker: a comic "boing" hop back onto the plank.
    ///
    /// Everything moves: the plank springs and wobbles with the weight on it, the fulcrum and the
    /// mushrooms around squash on every slam, the vine snaps taut, the flyer somersaults through a
    /// scripted arc and lands with a puff on the glowing pad.
    /// Local space: plank along +z (launch end) / -z (slam end); angle > 0 tips the launch end down.
    /// </summary>
    public sealed class MushroomSeesaw : MonoBehaviour
    {
        [Header("Parts")]
        public Rigidbody plank;                 // kinematic, rotates about its local X
        public WeightZone launchZone, slamZone, remoteZone;
        public Transform landing;               // where a strong launch lands (top of the pad)
        public Transform fulcrum;               // squashes on every slam
        public Transform remoteCap;             // the court's bell mushroom pad
        public Transform ropeStart, ropePulley, ropeEnd;
        public LineRenderer rope;
        public MushroomJiggle[] jigglers;
        public MushroomJiggle landingPad;
        public Light readyGlow;

        [Header("Feel")]
        public float requiredRatio = 4f;
        public float restTilt = 9f;
        public float slamKick = 340f;           // deg/s the slam end is thrown down with
        public float flightSeconds = 1.45f, featherFlightSeconds = 2.1f;
        public float apex = 6.5f;
        [TextArea] public string weakHint = "Boing! Not enough oomph. The flyer must be much lighter than whoever lands on the other end.";
        [TextArea] public string flyHint = "Wheee! Across the gap!";

        public int Launches { get; private set; }
        public int WeakHops { get; private set; }
        /// <summary>Weight of the last slam (for tests and tuning).</summary>
        public float LastSlam { get; private set; }

        Quaternion plankRest;
        float angle, angVel, cooldown, hintCooldown, ropeTension, remoteWeight, remotePress, remoteVel;
        Vector3 remoteBase;
        readonly HashSet<PlayerAbility> falling = new HashSet<PlayerAbility>();
        readonly HashSet<PlayerAbility> flying = new HashSet<PlayerAbility>();
        readonly List<PlayerAbility> scratch = new List<PlayerAbility>();
        readonly List<PlayerAbility> onSlamEnd = new List<PlayerAbility>();
        readonly Dictionary<PlayerAbility, float> standing = new Dictionary<PlayerAbility, float>();
        readonly Vector3[] ropePoints = new Vector3[22];

        void Awake()
        {
            plankRest = plank.transform.localRotation;
            angle = restTilt;
            if (remoteCap) remoteBase = remoteCap.localPosition;
            if (rope) { rope.positionCount = ropePoints.Length; rope.useWorldSpace = true; }
        }

        // ------------------------------------------------------------------ weights and triggers
        float SideWeight(WeightZone z)
        {
            float w = 0f;
            foreach (var a in z.Occupants) if (!flying.Contains(a)) w += a.Weight;
            return w;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            cooldown -= dt;
            hintCooldown -= dt;

            float launchW = SideWeight(launchZone), slamW = SideWeight(slamZone);
            // rest pose: the heavier side sits down; empty, the launch end rests on the ground (easy to step on)
            float target = slamW > launchW + 0.01f ? -restTilt : restTilt;
            const float k = 120f;
            float c = 2f * 0.3f * Mathf.Sqrt(k);
            angVel += (k * (target - angle) - c * angVel) * dt;
            angle = Mathf.Clamp(angle + angVel * dt, -restTilt - 9f, restTilt + 4f);
            plank.MoveRotation(transform.rotation * plankRest * Quaternion.Euler(angle, 0f, 0f));

            // a hard landing on the high end is a slam
            onSlamEnd.Clear();
            onSlamEnd.AddRange(slamZone.Occupants);
            falling.RemoveWhere(a => !a || !onSlamEnd.Contains(a));
            foreach (var a in onSlamEnd)
            {
                if (flying.Contains(a)) continue;
                var body = a.GetComponent<Rigidbody>();
                if (body.linearVelocity.y < -2.2f) falling.Add(a);
                else if (falling.Contains(a) && a.Grounded())
                {
                    falling.Remove(a);
                    Slam(a.Weight, a.transform.position);
                }
            }
            // growing heavier while standing on the slam end stomps it too (not just walking on)
            foreach (var a in onSlamEnd)
            {
                if (flying.Contains(a)) continue;
                if (standing.TryGetValue(a, out float before) && a.Weight > before + 0.3f)
                    Slam(a.Weight, a.transform.position);
            }
            standing.Clear();
            foreach (var a in onSlamEnd) standing[a] = a.Weight;

            // the bell mushroom on the court: stepping on it (or turning heavier on it) yanks the vine
            if (remoteZone)
            {
                float rw = SideWeight(remoteZone);
                if (rw > remoteWeight + 0.05f)
                {
                    ropeTension = 1f;
                    remoteVel -= 1.6f;
                    Slam(rw, remoteZone.transform.position, true);
                }
                remoteWeight = rw;
            }
        }

        // ------------------------------------------------------------------ the slam
        void Slam(float weight, Vector3 at, bool remote = false)
        {
            if (cooldown > 0f) return;
            cooldown = 1.3f;
            LastSlam = weight;
            angVel = -slamKick * Mathf.Lerp(0.6f, 1.2f, Mathf.Clamp01(weight / 3f));

            if (fulcrum && fulcrum.TryGetComponent<MushroomJiggle>(out var f)) f.Poke(0.8f + weight * 0.15f);
            if (jigglers != null)
                foreach (var j in jigglers)
                    if (j) j.Poke(Mathf.Lerp(0.6f, 0.15f, Mathf.Clamp01(Vector3.Distance(j.transform.position, transform.position) / 9f)));
            Puffs(remote ? remoteZone.transform.position : slamZone.transform.position, 7, 0.24f, 2.2f);
            if (GameHUD.Instance) GameHUD.Instance.PlayClick();

            bool any = false, weak = false;
            int index = 0;
            scratch.Clear();
            scratch.AddRange(launchZone.Occupants);
            foreach (var a in scratch)
            {
                if (flying.Contains(a)) continue;
                any = true;
                float ratio = weight / Mathf.Max(0.05f, a.Weight);
                if (ratio >= requiredRatio - 0.01f) StartCoroutine(Fly(a, index++));
                else { weak = true; StartCoroutine(Hop(a, ratio)); }
            }
            if (any && weak && hintCooldown <= 0f && GameHUD.Instance)
            {
                hintCooldown = 5f;
                GameHUD.Instance.ShowHint(weakHint, 5f);
            }
        }

        // ------------------------------------------------------------------ flights
        IEnumerator Fly(PlayerAbility who, int index)
        {
            flying.Add(who);
            Launches++;
            yield return HitStop();
            if (GameHUD.Instance) GameHUD.Instance.ShowHint(flyHint, 2.5f);

            var body = who.GetComponent<Rigidbody>();
            Vector3 from = body.position;
            Vector3 side = landing.right * (index == 0 ? 0f : (index % 2 == 1 ? 0.9f : -0.9f));
            Vector3 to = landing.position + side + Vector3.up * (0.5f * who.transform.localScale.y + 0.05f);
            float seconds = who.IsFeather ? featherFlightSeconds : flightSeconds;
            yield return Arc(who, from, to, apex, seconds, 1, who.IsFeather);
            Puffs(landing.position, 10, 0.3f, 2.6f);
            if (landingPad) landingPad.Poke(1f);
            flying.Remove(who);
        }

        IEnumerator Hop(PlayerAbility who, float ratio)
        {
            flying.Add(who);
            WeakHops++;
            var body = who.GetComponent<Rigidbody>();
            Vector3 from = body.position;
            // drop back onto the middle of the launch end
            Vector3 to = launchZone.transform.position + Vector3.up * (0.5f * who.transform.localScale.y + 0.35f);
            yield return Arc(who, from, to, 0.6f + 0.45f * ratio, 0.55f + 0.08f * ratio, 0, false);
            flying.Remove(who);
        }

        /// <summary>Carries a character along a parabola: kinematic body, somersaults, then hands back to physics.</summary>
        IEnumerator Arc(PlayerAbility who, Vector3 from, Vector3 to, float height, float seconds, int flips, bool flutter)
        {
            var body = who.GetComponent<Rigidbody>();
            var move = who.GetComponent<TravelerMovement>();
            var jump = who.GetComponent<CanJump>();
            var keeper = who.GetComponentInChildren<TrailKeeper>();
            move.enabled = false;
            jump.ClearGround();
            body.linearVelocity = Vector3.zero;
            body.isKinematic = true;

            float top = Mathf.Max(from.y, to.y) + height;
            float t = 0f;
            Vector3 last = from;
            while (t < 1f)
            {
                yield return new WaitForFixedUpdate();
                if (!who) yield break;
                t = Mathf.Min(1f, t + Time.fixedDeltaTime / seconds);
                // a feather drifts down the last third slowly
                float u = flutter ? (t < 0.6f ? t / 0.6f * 0.55f : 0.55f + 0.45f * Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 0.4f)) : t;
                Vector3 flat = Vector3.Lerp(new Vector3(from.x, 0f, from.z), new Vector3(to.x, 0f, to.z), u);
                // vertical: up from 'from' to 'top', down to 'to' (two half parabolas meeting at the apex)
                float up = top - from.y, down = top - to.y;
                float peakAt = Mathf.Sqrt(up) / (Mathf.Sqrt(up) + Mathf.Sqrt(down));
                float y = u < peakAt
                    ? from.y + up * (1f - Mathf.Pow(1f - u / peakAt, 2f))
                    : top - down * Mathf.Pow((u - peakAt) / (1f - peakAt), 2f);
                Vector3 p = new Vector3(flat.x, y, flat.z);
                body.MovePosition(p);
                last = p;
                if (keeper) keeper.AirFlip = flips * 360f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.8f, u))
                                              + (flips == 0 ? Mathf.Sin(u * Mathf.PI) * 25f : 0f);
            }

            if (keeper) keeper.AirFlip = 0f;
            body.isKinematic = false;
            body.position = last;
            body.linearVelocity = Vector3.down * 3f;   // land with a little weight: the rig squashes
            move.enabled = true;
        }

        /// <summary>A tiny freeze on a big launch, like a punchy impact frame.</summary>
        static IEnumerator HitStop()
        {
            if (Time.timeScale < 0.99f) yield break;
            Time.timeScale = 0.06f;
            float end = Time.unscaledTime + 0.07f;
            while (Time.unscaledTime < end) yield return null;
            if (Mathf.Approximately(Time.timeScale, 0.06f)) Time.timeScale = 1f;
        }

        void Puffs(Vector3 at, int count, float size, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(puff.GetComponent<Collider>());
                puff.name = "SporePuff";
                puff.transform.position = at + Vector3.up * 0.25f;
                puff.transform.localScale = Vector3.one * size * Random.Range(0.8f, 1.25f);
                puff.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                float a = (i + Random.value * 0.5f) * Mathf.PI * 2f / count;
                puff.AddComponent<PoofPuff>().velocity = new Vector3(Mathf.Cos(a), 0.9f, Mathf.Sin(a)) * speed;
            }
        }

        // ------------------------------------------------------------------ visuals every frame
        void Update()
        {
            float dt = Time.deltaTime;
            // bell mushroom pad: springs down under weight, bounces on a yank
            if (remoteCap)
            {
                float target = remoteWeight > 0f ? -0.1f : 0f;
                remoteVel += (260f * (target - remotePress) - 2f * 0.3f * Mathf.Sqrt(260f) * remoteVel) * dt;
                remotePress = Mathf.Clamp(remotePress + remoteVel * dt, -0.25f, 0.12f);
                remoteCap.localPosition = remoteBase + Vector3.up * remotePress;
            }
            if (readyGlow) readyGlow.intensity = cooldown > 0f ? 0.3f : 1.1f + 0.35f * Mathf.Sin(Time.time * 3f);
            ropeTension = Mathf.MoveTowards(ropeTension, 0f, dt * 1.2f);
            DrawRope();
        }

        void DrawRope()
        {
            if (!rope || !ropeStart || !ropePulley || !ropeEnd) return;
            // court post -> sagging span over the gap -> pulley on the summit rim -> down to the slam end
            int span = ropePoints.Length - 6;
            Vector3 a = ropeStart.position, b = ropePulley.position;
            float sag = Mathf.Lerp(1.6f, 0.15f, ropeTension) + Mathf.Sin(Time.time * 1.7f) * 0.05f * (1f - ropeTension);
            for (int i = 0; i < span; i++)
            {
                float t = i / (span - 1f);
                // the snap travels along the vine as a wave
                float wave = ropeTension * Mathf.Sin(t * Mathf.PI * 3f - Time.time * 18f) * 0.15f;
                ropePoints[i] = Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4f * t * (1f - t)) + Vector3.up * wave;
            }
            Vector3 e = ropeEnd.position;
            for (int i = 0; i < 6; i++)
            {
                float t = (i + 1) / 6f;
                ropePoints[span + i] = Vector3.Lerp(b, e, t) + Vector3.down * (0.12f * Mathf.Sin(t * Mathf.PI) * (1f - ropeTension));
            }
            rope.SetPositions(ropePoints);
        }
    }
}
