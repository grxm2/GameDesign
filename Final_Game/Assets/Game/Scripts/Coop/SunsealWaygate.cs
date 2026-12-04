using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SkyIsle
{
    /// <summary>
    /// Tide releases the sun seed and Ember turns the rail that leads it to the waygate.
    /// The seed is moved by a small rolling-ball simulation (gravity along the slope, rolling
    /// resistance, corner knocks, bounces and a settling dish), so it behaves like a heavy ball
    /// but stays deterministic for the playtests. Light paths show where the seed will go and
    /// which traveler unlocks each part.
    /// </summary>
    public sealed class SunsealWaygate : MonoBehaviour
    {
        public RuinsPassage passage;
        public WeightZone tidePad, emberPad;
        public Transform deck, pressTop, seed, guide;
        public Transform[] ropes;
        public Vector3[] ropeTops, ropeDeckEyes;
        public float deckTravel;
        public Vector3 railHead, junction, socket;
        public Quaternion guideExit;
        public Collider exitTrigger;
        public Transform portalSurface;
        public Light portalLight;
        public Shader lightShader;
        public AudioClip pull, ignition;
        [Tooltip("Optional: heavy knock played when the seed lands or hits something.")]
        public AudioClip thud;
        [Tooltip("Optional: top of Ember's plate, pressed down when Ember turns the rail.")]
        public Transform leverTop;

        public bool Released { get; private set; }
        public bool GuideReady { get; private set; }
        public bool IsWaitingAtJunction { get; private set; }
        public bool IsRevealing { get; private set; }
        public bool IsOpen => exitTrigger.enabled;

        /// <summary>Debug/capture only: lets the pads work before both travelers reach the sanctum.</summary>
        [System.NonSerialized] public bool ignorePassage;

        // ---- ball physics (metres, seconds)
        const float SeedRadius = 0.43f;
        const float Gravity = 9.81f;
        const float RollFactor = 5f / 7f;          // a solid rolling ball accelerates at 5/7 g sin(slope)
        const float RollingResistance = 0.11f;     // stone on sandstone, m/s²
        const float AirDrag = 0.012f;              // per metre
        const float HopRestitution = 0.3f;
        const float TiltAngle = 18f;
        const float LowerTime = 0.75f;
        const float FlickSpeed = 1.7f;
        const float CurveKeep = 0.72f;             // speed kept when the seed curves through an open turntable
        const float Step = 1f / 240f;

        const int LineSteps = 40;
        static readonly Color TideColor = new Color(0.28f, 0.78f, 1f);
        static readonly Color SunColor = new Color(1f, 0.69f, 0.28f);
        static readonly Color SeedGold = new Color(1f, 0.82f, 0.4f);

        Vector3 deckRest, topRest, leverRest, seedOnDeck, surfaceScale, lastSeed;
        Quaternion deckRestRot;
        float baseLight, time, cradleBounce, receiverFlash, tilt;
        bool guideStarted, seedInGuide, seedOnCradle = true, leftTurntable;
        Material lightMaterial;
        LineRenderer tideRing, guideRing, ray, portalWave;
        LineRenderer tideLink, emberLink, routeIn, routeOut, turnArrow, receiverRing;
        readonly List<LineRenderer> ripples = new List<LineRenderer>();
        TrailRenderer trail;
        AudioSource rollAudio, knockAudio;

        void Awake()
        {
            deckRest = deck.localPosition;
            deckRestRot = deck.localRotation;
            topRest = pressTop.localPosition;
            if (leverTop) leverRest = leverTop.localPosition;
            seedOnDeck = deck.InverseTransformPoint(seed.position);
            surfaceScale = portalSurface.localScale;
            baseLight = portalLight.intensity;
            lastSeed = seed.position;

            lightMaterial = new Material(lightShader);
            tideRing = MakeLine("Tide release marker");
            guideRing = MakeLine("Ember rail marker");
            ray = MakeLine("Sun seed light");
            portalWave = MakeLine("Waygate corona");
            tideLink = MakeLine("Tide to cradle link");
            emberLink = MakeLine("Ember to turntable link");
            routeIn = MakeLine("Seed route to turntable");
            routeOut = MakeLine("Seed route to waygate");
            turnArrow = MakeLine("Turntable turn arrow");
            receiverRing = MakeLine("Seed receiver ring");
            for (int i = 0; i < 3; i++) ripples.Add(MakeLine("Seed impact ripple " + (i + 1)));

            var trailObject = new GameObject("Sun seed trail");
            trailObject.transform.SetParent(transform, false);
            trailObject.transform.position = seed.position;
            trail = trailObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = lightMaterial;
            trail.time = 0.3f;
            trail.minVertexDistance = 0.04f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.46f), new Keyframe(1f, 0f));
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(SeedGold, 0f), new GradientColorKey(SunColor, 1f) },
                new[] { new GradientAlphaKey(0.5f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = fade;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.emitting = false;

            rollAudio = seed.gameObject.AddComponent<AudioSource>();
            var roll = GameAudio.Find("stone.roll"); rollAudio.clip = roll != null ? roll.PickClip() : null;
            rollAudio.loop = true;
            rollAudio.playOnAwake = false;
            rollAudio.spatialBlend = 0f;
            rollAudio.volume = 0f;
            knockAudio = gameObject.AddComponent<AudioSource>();
            knockAudio.playOnAwake = false;
            knockAudio.spatialBlend = 0f;
            GameAudio.Route(rollAudio, AudioBus.SFX);
            GameAudio.Route(knockAudio, AudioBus.SFX);

            DrawGuides();
        }

        void Update()
        {
            if (Time.deltaTime == 0f || IsOpen) return;
            time += Time.deltaTime;
            if (!Released) IdleCradle();
            DrawGuides();

            if (!ignorePassage && passage && (!passage.TideAcross || !passage.EmberAcross)) return;
            if (!Released && tidePad.Any(IsTide)) ForceRelease();
            if (!guideStarted && emberPad.Any(IsEmber)) ForceTurn();
        }

        void LateUpdate()
        {
            if (trail) trail.transform.position = seed.position;
        }

        /// <summary>Same as Tide stepping on the blue ring.</summary>
        public void ForceRelease()
        {
            if (Released) return;
            Released = true;
            StartCoroutine(SendSeed());
        }

        /// <summary>Same as Ember stepping on the amber plate.</summary>
        public void ForceTurn()
        {
            if (guideStarted) return;
            guideStarted = true;
            StartCoroutine(TurnGuide());
        }

        static bool IsTide(PlayerAbility player) => player.kind == AbilityKind.Weight;
        static bool IsEmber(PlayerAbility player) => player.kind == AbilityKind.Height;

        // ================================================================== the turntable

        IEnumerator TurnGuide()
        {
            var hud = GameHUD.Instance;
            if (hud)
            {
                GameAudio.PlayAt("sunseal.turn", guide ? guide.position : transform.position);
                if (!Released) hud.ShowHint("The rail now points at the waygate. Tide, step on the blue ring.", 5f);
            }
            Quaternion from = guide.localRotation;
            float sweep = Vector3.SignedAngle(from * Vector3.forward, guideExit * Vector3.forward, Vector3.up);
            float lastYaw = 0f;
            const float duration = 0.55f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                // a heavy stone wheel: it swings round, overshoots a little and clunks into place
                float u = t / duration;
                float ease = 1f + 2.2f * Mathf.Pow(u - 1f, 3f) + 1.2f * Mathf.Pow(u - 1f, 2f);
                guide.localRotation = Quaternion.SlerpUnclamped(from, guideExit, ease);
                if (leverTop) leverTop.localPosition = leverRest - Vector3.up * (0.09f * Mathf.Min(1f, u * 3f));
                if (seedInGuide)
                {
                    // the seed sitting in the guide is carried round with it
                    float yaw = sweep * ease;
                    seed.rotation = Quaternion.AngleAxis(yaw - lastYaw, Vector3.up) * seed.rotation;
                    lastYaw = yaw;
                }
                yield return null;
            }
            guide.localRotation = guideExit;
            Knock(0.45f);
            Ripple(guide.position + Vector3.up * 0.12f, 1.35f, SunColor);
            GuideReady = true;
        }

        // ================================================================== the seed's journey

        IEnumerator SendSeed()
        {
            GameAudio.PlayAt("sunseal.winch", deck.position);

            // 1. the winch lets the cradle down
            for (float t = 0f; t < LowerTime; t += Time.deltaTime)
            {
                float u = t / LowerTime;
                PoseCradle(u * u * (3f - 2f * u), 0f);
                yield return null;
            }
            PoseCradle(1f, 0f);
            cradleBounce = 1f;
            Knock(0.35f);

            // 2. the cradle tips and the seed rolls across its planks
            Vector3 head = transform.TransformPoint(railHead);
            Vector3 flatRun = Vector3.ProjectOnPlane(head - seed.position, Vector3.up);
            float lip = Mathf.Max(0.3f, flatRun.magnitude - 0.18f);
            Vector3 runLocal = deck.InverseTransformDirection(flatRun.normalized);
            float scale = Mathf.Max(0.001f, deck.lossyScale.x);
            float s = 0f, v = 0f;
            seedOnCradle = false;
            for (float t = 0f; s < lip; t += Time.deltaTime)
            {
                tilt = TiltAngle * Mathf.SmoothStep(0f, 1f, t / 0.3f);
                cradleBounce = Mathf.Max(0f, cradleBounce - Time.deltaTime * 2.4f);
                PoseCradle(1f, tilt);
                float a = RollFactor * Gravity * Mathf.Sin(tilt * Mathf.Deg2Rad) - RollingResistance;
                if (a > 0f || v > 0f)
                {
                    v = Mathf.Max(0f, v + a * Time.deltaTime);
                    s = Mathf.Min(lip, s + v * Time.deltaTime);
                }
                MoveSeed(deck.TransformPoint(seedOnDeck + runLocal * (s / scale)), v);
                yield return null;
            }

            // 3. off the lip, down onto the ramp and along it to the turntable
            float arrive = 0f;
            yield return Roll(new List<Vector3> { seed.position, head, transform.TransformPoint(junction) }, v, speed => arrive = speed);
            StartCoroutine(LevelCradle());

            if (GuideReady)
            {
                // the turntable already faces the waygate: the seed curves straight through
                leftTurntable = true;
                Knock(0.3f);
                yield return Roll(new List<Vector3> { seed.position, transform.TransformPoint(socket) },
                    Mathf.Max(1.1f, arrive * CurveKeep), speed => arrive = speed);
            }
            else
            {
                // the closed guide stops it: it rattles in the turntable's dish and comes to rest
                Vector3 inAxis = Vector3.ProjectOnPlane(transform.TransformPoint(junction) - head, Vector3.up).normalized;
                Knock(Mathf.Clamp01(arrive / 3f) + 0.2f);
                Ripple(seed.position - Vector3.up * (SeedRadius * 0.85f), 1.1f, SunColor);
                seedInGuide = true;
                yield return Settle(transform.TransformPoint(junction), inAxis, arrive * 0.35f, 9.5f, 0.55f, arrive * 0.06f);

                if (!GuideReady)
                {
                    IsWaitingAtJunction = true;
                    if (GameHUD.Instance)
                        GameHUD.Instance.ShowHint("The sun seed waits on the turntable. Ember, step on the amber plate.", 6f);
                    while (!GuideReady) yield return null;
                    IsWaitingAtJunction = false;
                }
                seedInGuide = false;
                leftTurntable = true;

                // the guide flicks the seed out toward the waygate
                yield return Roll(new List<Vector3> { seed.position, transform.TransformPoint(socket) },
                    FlickSpeed, speed => arrive = speed);
            }

            // 4. it drops into the receiver cup, lights the waygate and rattles still
            Vector3 cup = transform.TransformPoint(socket);
            Vector3 outAxis = Vector3.ProjectOnPlane(cup - transform.TransformPoint(junction), Vector3.up).normalized;
            Knock(Mathf.Clamp01(arrive / 2.5f) + 0.25f);
            Ripple(cup - Vector3.up * (SeedRadius * 0.9f), 1.05f, SeedGold);
            receiverFlash = 1f;
            StartCoroutine(Reveal());
            yield return Settle(cup, outAxis, arrive * 0.5f, 10.5f, 0.4f, arrive * 0.06f);
        }

        /// <summary>Rolls the seed along a polyline under gravity, then reports its speed at the end.</summary>
        IEnumerator Roll(List<Vector3> path, float speed, System.Action<float> done)
        {
            float hop = 0f, hopSpeed = 0f, along = 0f;
            int segment = 0;
            Vector3 position = path[0];
            while (segment < path.Count - 1)
            {
                float remaining = Time.deltaTime;
                while (remaining > 0f && segment < path.Count - 1)
                {
                    float dt = Mathf.Min(Step, remaining);
                    remaining -= dt;
                    Vector3 run = path[segment + 1] - path[segment];
                    float length = run.magnitude;
                    if (length < 0.0001f) { segment++; along = 0f; continue; }
                    Vector3 dir = run / length;
                    float accel = RollFactor * Gravity * -dir.y - RollingResistance - AirDrag * speed * speed;
                    speed = Mathf.Max(0.25f, speed + accel * dt);        // the rails always lean toward the waygate
                    along += speed * dt;
                    if (along >= length)
                    {
                        along -= length;
                        segment++;
                        if (segment < path.Count - 1)
                        {
                            // a corner in the track: momentum is projected onto the new direction,
                            // and the downward speed that is lost becomes a little bounce
                            Vector3 next = (path[segment + 1] - path[segment]).normalized;
                            float knock = speed * Mathf.Max(0f, next.y - dir.y);
                            speed *= Mathf.Lerp(0.85f, 1f, Mathf.Clamp01(Vector3.Dot(dir, next)));
                            if (knock > 0.2f)
                            {
                                hopSpeed = Mathf.Max(hopSpeed, knock * HopRestitution);
                                Knock(Mathf.Clamp01(knock / 1.2f));
                                Ripple(path[segment] - Vector3.up * (SeedRadius * 0.85f), 0.8f, SeedGold);
                            }
                        }
                    }

                    // the bounce layer: gravity pulls the seed back onto the rail in shrinking hops
                    if (hop > 0f || hopSpeed > 0f)
                    {
                        hopSpeed -= Gravity * dt;
                        hop += hopSpeed * dt;
                        if (hop <= 0f)
                        {
                            hop = 0f;
                            if (-hopSpeed > 0.35f) { Knock(Mathf.Clamp01(-hopSpeed / 1.5f) * 0.6f); hopSpeed = -hopSpeed * HopRestitution; }
                            else hopSpeed = 0f;
                        }
                    }
                    if (segment >= path.Count - 1) position = path[path.Count - 1];
                    else
                    {
                        float segmentLength = Vector3.Distance(path[segment], path[segment + 1]);
                        position = Vector3.Lerp(path[segment], path[segment + 1], segmentLength > 0f ? Mathf.Clamp01(along / segmentLength) : 1f);
                    }
                }
                MoveSeed(position + Vector3.up * hop, speed);
                yield return null;
            }
            MoveSeed(path[path.Count - 1], speed);
            done(speed);
        }

        /// <summary>A ball dropped into a shallow dish: a damped swing along one axis plus a small hop, until it is still.</summary>
        IEnumerator Settle(Vector3 rest, Vector3 axis, float speed, float frequency, float damping, float bounce)
        {
            float x = 0f, v = speed, hop = 0f, hopSpeed = Mathf.Min(bounce, 0.9f);
            float k = frequency * frequency, c = 2f * damping * frequency;
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                float remaining = Time.deltaTime;
                while (remaining > 0f)
                {
                    float dt = Mathf.Min(Step, remaining);
                    remaining -= dt;
                    v += (-k * x - c * v) * dt;
                    x += v * dt;
                    if (hop > 0f || hopSpeed > 0f)
                    {
                        hopSpeed -= Gravity * dt;
                        hop += hopSpeed * dt;
                        if (hop <= 0f) { hop = 0f; hopSpeed = -hopSpeed > 0.3f ? -hopSpeed * HopRestitution : 0f; }
                    }
                }
                MoveSeed(rest + axis * x + Vector3.up * hop, Mathf.Abs(v));
                if (Mathf.Abs(x) < 0.006f && Mathf.Abs(v) < 0.05f && hop <= 0f && hopSpeed <= 0f) break;
                yield return null;
            }
            MoveSeed(rest, 0f);
        }

        /// <summary>Places the seed and turns it exactly as far as it really rolled.</summary>
        void MoveSeed(Vector3 position, float speed)
        {
            Vector3 travel = Vector3.ProjectOnPlane(position - lastSeed, Vector3.up);
            float distance = travel.magnitude;
            if (distance > 0.00001f)
            {
                Vector3 axle = Vector3.Cross(Vector3.up, travel / distance);
                seed.rotation = Quaternion.AngleAxis(distance / SeedRadius * Mathf.Rad2Deg, axle) * seed.rotation;
            }
            seed.position = position;
            lastSeed = position;

            if (trail) trail.emitting = speed > 0.7f;
            if (rollAudio && rollAudio.clip)
            {
                var roll = GameAudio.Find("stone.roll"); rollAudio.volume = Mathf.Clamp01(speed / 3f) * (roll != null ? roll.volume : 0.3f);
                rollAudio.pitch = Mathf.Lerp(0.8f, 1.3f, Mathf.Clamp01(speed / 3.5f));
                if (speed > 0.15f && !rollAudio.isPlaying) rollAudio.Play();
                else if (speed <= 0.15f && rollAudio.isPlaying) rollAudio.Stop();
            }
        }

        // ================================================================== the cradle

        void IdleCradle()
        {
            // a gentle hang-and-sway so the eye finds the seed
            float sway = Mathf.Sin(time * 1.3f) * 1.2f;
            deck.localPosition = deckRest + Vector3.up * (Mathf.Sin(time * 2.1f) * 0.012f);
            deck.localRotation = deckRestRot * Quaternion.Euler(sway, 0f, sway * 0.6f);
            seed.position = lastSeed = deck.TransformPoint(seedOnDeck);
            UpdateRopes();
        }

        void PoseCradle(float progress, float tiltDegrees)
        {
            float bob = cradleBounce > 0f ? Mathf.Sin((1f - cradleBounce) * 22f) * 0.05f * cradleBounce : 0f;
            deck.localPosition = deckRest - Vector3.up * (progress * deckTravel - bob);
            deck.localRotation = deckRestRot;
            pressTop.localPosition = topRest - Vector3.up * (0.1f * progress);
            if (tiltDegrees > 0.0001f)
            {
                // the winch pays out the front rope: the cradle tips about its middle, the rail side dips
                Vector3 head = transform.TransformPoint(railHead);
                Vector3 seedAt = deck.TransformPoint(seedOnDeck);
                Vector3 run = Vector3.ProjectOnPlane(head - seedAt, Vector3.up).normalized;
                deck.RotateAround(seedAt - Vector3.up * SeedRadius, Vector3.Cross(Vector3.up, run), tiltDegrees);
            }
            if (seedOnCradle) seed.position = lastSeed = deck.TransformPoint(seedOnDeck);
            UpdateRopes();
        }

        IEnumerator LevelCradle()
        {
            float from = tilt;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                tilt = Mathf.Lerp(from, 0f, Mathf.SmoothStep(0f, 1f, t / 0.6f));
                PoseCradle(1f, tilt);
                yield return null;
            }
            tilt = 0f;
            PoseCradle(1f, 0f);
        }

        void UpdateRopes()
        {
            for (int i = 0; i < ropes.Length; i++)
            {
                Vector3 top = transform.TransformPoint(ropeTops[i]);
                Vector3 eye = deck.TransformPoint(ropeDeckEyes[i]);
                Vector3 offset = top - eye;
                ropes[i].SetPositionAndRotation((top + eye) * 0.5f, Quaternion.FromToRotation(Vector3.up, offset));
                ropes[i].localScale = new Vector3(0.05f, offset.magnitude * 0.5f, 0.05f);
            }
        }

        // ================================================================== reading aids

        void DrawGuides()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(time * 4f);
            Vector3 tideAt = tidePad.transform.position;
            Vector3 emberAt = emberPad.transform.position;
            Vector3 turn = transform.TransformPoint(junction);
            Vector3 cup = transform.TransformPoint(socket);
            Vector3 head = transform.TransformPoint(railHead);
            Vector3 floor = Vector3.up * (SeedRadius * 0.78f);

            // who stands where: rings that breathe while each job is still to do
            DrawRing(tideRing, tideAt + Vector3.up * 0.25f, Vector3.right, Vector3.forward,
                0.98f + (Released ? 0f : 0.05f * pulse), Released ? 0.06f : 0.08f + 0.03f * pulse,
                Tint(TideColor, Released ? 0.3f : 0.7f + 0.25f * pulse));
            DrawRing(guideRing, emberAt + Vector3.up * 0.11f, Vector3.right, Vector3.forward,
                0.95f + (guideStarted ? 0f : 0.05f * pulse), guideStarted ? 0.07f : 0.09f + 0.03f * pulse,
                Tint(SunColor, guideStarted ? 0.3f : 0.72f + 0.25f * pulse));

            // blue ring -> cradle: "standing here drops that"
            if (!Released)
                Flow(tideLink, Arc(tideAt + Vector3.up * 0.3f, deck.position, 0.9f), TideColor, 0.16f, 0.85f, time * 0.7f, 0.11f);
            else Fade(tideLink);

            // amber plate -> turntable: "standing here turns that"
            if (!guideStarted && Vector3.Distance(emberAt, turn) > 0.5f)
                Flow(emberLink, Arc(emberAt + Vector3.up * 0.15f, turn - Vector3.up * 0.45f, 0.35f), SunColor, 0.16f, 0.85f, time * 0.7f, 0.11f);
            else Fade(emberLink);

            // the seed's route: down the ramp to the turntable, then turntable to the waygate
            if (!leftTurntable)
                Flow(routeIn, Line(head - floor, turn - floor), SeedGold,
                    Released ? 0.35f : 0.12f, Released ? 0.9f : 0.55f, time * (Released ? 1.4f : 0.45f), 0.08f);
            else Fade(routeIn);
            Flow(routeOut, Line(turn - floor, cup - floor), GuideReady ? SeedGold : SunColor,
                GuideReady ? 0.35f : 0.06f, GuideReady ? 0.9f : 0.28f, time * (GuideReady ? 1.4f : 0.3f), GuideReady ? 0.08f : 0.05f);

            // a curved arrow on the turntable: which way Ember's plate will turn it
            if (!guideStarted) DrawTurnArrow(turn, head, cup, pulse);
            else Fade(turnArrow);

            // the goal: a gold ring on the receiver that flares when the seed lands
            receiverFlash = Mathf.Max(0f, receiverFlash - Time.deltaTime * 1.6f);
            DrawRing(receiverRing, cup - Vector3.up * (SeedRadius * 0.95f), Vector3.right, Vector3.forward,
                0.62f + 0.03f * pulse, 0.06f + 0.1f * receiverFlash, Tint(SeedGold, 0.4f + 0.2f * pulse + 0.4f * receiverFlash));
        }

        void DrawTurnArrow(Vector3 turn, Vector3 head, Vector3 cup, float pulse)
        {
            Vector3 from = Vector3.ProjectOnPlane(head - turn, Vector3.up).normalized;
            Vector3 to = Vector3.ProjectOnPlane(cup - turn, Vector3.up).normalized;
            float signed = Vector3.SignedAngle(from, to, Vector3.up);
            const float radius = 1.05f;
            Vector3 at = turn - Vector3.up * (SeedRadius * 0.7f);
            const int body = 32;
            turnArrow.positionCount = body + 4;
            for (int i = 0; i <= body; i++)
                turnArrow.SetPosition(i, at + Quaternion.AngleAxis(signed * (0.15f + 0.85f * i / body), Vector3.up) * from * radius);
            Vector3 tip = at + Quaternion.AngleAxis(signed, Vector3.up) * from * radius;
            Vector3 back = Quaternion.AngleAxis(signed * 0.84f, Vector3.up) * from;
            turnArrow.SetPosition(body + 1, at + back * (radius + 0.2f));
            turnArrow.SetPosition(body + 2, tip);
            turnArrow.SetPosition(body + 3, at + back * (radius - 0.2f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(SunColor, 0f), new GradientColorKey(SunColor, 1f) },
                new[] { new GradientAlphaKey(0.1f, 0f), new GradientAlphaKey(0.6f + 0.35f * pulse, 0.8f), new GradientAlphaKey(0.95f, 1f) });
            turnArrow.colorGradient = g;
            turnArrow.widthMultiplier = 0.14f;
            turnArrow.enabled = true;
        }

        static Vector3[] Line(Vector3 a, Vector3 b)
        {
            var points = new Vector3[LineSteps + 1];
            for (int i = 0; i <= LineSteps; i++) points[i] = Vector3.Lerp(a, b, (float)i / LineSteps);
            return points;
        }

        static Vector3[] Arc(Vector3 a, Vector3 b, float lift)
        {
            var points = new Vector3[LineSteps + 1];
            for (int i = 0; i <= LineSteps; i++)
            {
                float u = (float)i / LineSteps;
                points[i] = Vector3.Lerp(a, b, u) + Vector3.up * (lift * Mathf.Sin(Mathf.PI * u));
            }
            return points;
        }

        /// <summary>A line with two bright pulses running from its start to its end.</summary>
        static void Flow(LineRenderer line, Vector3[] points, Color color, float baseAlpha, float peakAlpha, float phase, float width)
        {
            line.positionCount = points.Length;
            line.SetPositions(points);
            const float w = 0.07f;
            float p1 = w + Mathf.Repeat(phase, 1f) * (1f - 2f * w);
            float p2 = w + Mathf.Repeat(phase + 0.5f, 1f) * (1f - 2f * w);
            if (p2 < p1) { float swap = p1; p1 = p2; p2 = swap; }
            p2 = Mathf.Max(p2, p1 + 2.01f * w);
            var keys = new List<GradientAlphaKey> { new GradientAlphaKey(baseAlpha * 0.5f, 0f) };
            void Bump(float p)
            {
                keys.Add(new GradientAlphaKey(baseAlpha, Mathf.Clamp01(p - w)));
                keys.Add(new GradientAlphaKey(peakAlpha, Mathf.Clamp01(p)));
                keys.Add(new GradientAlphaKey(baseAlpha, Mathf.Clamp01(p + w)));
            }
            Bump(p1);
            if (p2 + w < 1f) Bump(p2);
            keys.Add(new GradientAlphaKey(baseAlpha, 1f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) }, keys.ToArray());
            line.colorGradient = g;
            line.widthMultiplier = width;
            line.enabled = true;
        }

        static void Fade(LineRenderer line)
        {
            if (!line.enabled) return;
            float w = line.widthMultiplier - Time.deltaTime * 0.3f;
            if (w <= 0.005f) line.enabled = false;
            else line.widthMultiplier = w;
        }

        void Knock(float strength)
        {
            if (strength < 0.05f) return;
            GameAudio.PlayAt("sunseal.knock", seed ? seed.position : transform.position, Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(strength)), Random.Range(0.9f, 1.15f) + (1f - Mathf.Clamp01(strength)) * 0.3f);
        }

        void Ripple(Vector3 at, float size, Color color)
        {
            foreach (var line in ripples)
                if (!line.enabled) { StartCoroutine(RippleRun(line, at, size, color)); return; }
        }

        IEnumerator RippleRun(LineRenderer line, Vector3 at, float size, Color color)
        {
            line.enabled = true;
            const float life = 0.5f;
            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                float u = t / life;
                float ease = 1f - (1f - u) * (1f - u);
                DrawRing(line, at, Vector3.right, Vector3.forward, Mathf.Lerp(0.25f, size, ease), 0.09f * (1f - u), Tint(color, 0.8f * (1f - u)));
                yield return null;
            }
            line.enabled = false;
        }

        // ================================================================== the waygate wakes

        IEnumerator Reveal()
        {
            IsRevealing = true;
            // the camera flies to the waygate first; it lights up as the camera arrives
            bool arrived = false;
            if (RevealShot.Show(new[] { PortalVortex.GateRoot(exitTrigger.transform).gameObject }, 2.6f, null, () => arrived = true))
                for (float w = 0f; !arrived && w < 12f; w += Time.deltaTime) yield return null;
            var hud = GameHUD.Instance;
            if (hud) hud.ShowHint("The sun seed lights the waygate!", 3f);
            Vector3 atGate = portalSurface.position;
            Color dawn = new Color(1f, 0.9f, 0.53f);
            const float rayTime = 0.48f;
            for (float t = 0f; t < rayTime; t += Time.deltaTime)
            {
                DrawRay(seed.position, atGate, Mathf.SmoothStep(0f, 1f, t / rayTime), dawn);
                yield return null;
            }

            portalSurface.localScale = Vector3.Scale(surfaceScale, new Vector3(0.15f, 0.48f, 1f));
            portalSurface.gameObject.SetActive(true);
            portalLight.enabled = true;
            GameAudio.PlayAt("sunseal.ignite", atGate);
            GameAudio.Play("puzzle.solve");

            const float bloomTime = 0.65f;
            Transform gate = exitTrigger.transform;
            for (float t = 0f; t < bloomTime; t += Time.deltaTime)
            {
                float progress = t / bloomTime;
                float ease = 1f - Mathf.Pow(1f - progress, 3f);
                portalSurface.localScale = Vector3.Scale(surfaceScale,
                    new Vector3(Mathf.Lerp(0.15f, 1f, ease), Mathf.Lerp(0.48f, 1f, ease), 1f));
                portalLight.intensity = baseLight + 3.5f * (1f - progress);
                DrawRing(portalWave, atGate, gate.right, gate.up, Mathf.Lerp(0.6f, 2.35f, ease),
                    0.19f * (1f - progress), Tint(dawn, 0.8f * (1f - progress)));
                DrawRay(seed.position, atGate, 1f, Tint(dawn, 1f - progress));
                yield return null;
            }

            portalSurface.localScale = surfaceScale;
            portalLight.intensity = baseLight;
            ray.enabled = portalWave.enabled = tideRing.enabled = guideRing.enabled = false;
            tideLink.enabled = emberLink.enabled = routeIn.enabled = routeOut.enabled = turnArrow.enabled = false;
            DrawRing(receiverRing, transform.TransformPoint(socket) - Vector3.up * (SeedRadius * 0.95f), Vector3.right, Vector3.forward,
                0.62f, 0.07f, Tint(SeedGold, 0.75f));
            exitTrigger.enabled = true;
            IsRevealing = false;
            if (hud)
            {
                hud.SetObjective("Enter the golden waygate together.");
                hud.ShowHint("The golden waygate is open. Enter together!", 4f);
            }
        }

        void DrawRay(Vector3 start, Vector3 end, float fraction, Color color)
        {
            ray.positionCount = LineSteps + 1;
            for (int i = 0; i <= LineSteps; i++)
            {
                float u = fraction * i / LineSteps;
                ray.SetPosition(i, Vector3.Lerp(start, end, u) + Vector3.up * (0.45f * Mathf.Sin(Mathf.PI * u)));
            }
            Paint(ray, 0.19f, color);
        }

        LineRenderer MakeLine(string name)
        {
            var effect = new GameObject(name);
            effect.transform.SetParent(transform, false);
            var line = effect.AddComponent<LineRenderer>();
            line.sharedMaterial = lightMaterial;
            line.positionCount = LineSteps + 1;
            line.startWidth = line.endWidth = 1f;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.numCapVertices = 2;
            line.enabled = false;
            return line;
        }

        static void DrawRing(LineRenderer line, Vector3 at, Vector3 right, Vector3 up, float radius, float width, Color color)
        {
            line.positionCount = LineSteps + 1;
            for (int i = 0; i <= LineSteps; i++)
            {
                float angle = Mathf.PI * 2f * i / LineSteps;
                line.SetPosition(i, at + radius * (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)));
            }
            Paint(line, width, color);
        }

        static Color Tint(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        static void Paint(LineRenderer line, float width, Color color)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(color.a, 0f), new GradientAlphaKey(color.a, 1f) });
            line.colorGradient = g;
            line.startWidth = line.endWidth = 1f;
            line.widthMultiplier = width;
            line.enabled = true;
        }

        void OnDestroy()
        {
            if (lightMaterial) Destroy(lightMaterial);
        }
    }
}
