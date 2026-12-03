using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Stage 3 "Eclipse Isle": a tall crystal orrery. A sun crystal burns on top of its spire and a silver ring
    /// carries the moon around it. The moon's shadow has to fall on the sun dial above the star waygate.
    ///
    ///  • Moon wheel: a hamster wheel at the foot of the spire that only Tiny Ember fits into. Running inside it
    ///    (forward or back along the wheel) turns the ring and the moon; Ember stays in place while the wheel
    ///    spins under them. Near the right spot the ring clicks into line on its own once the wheel stops.
    ///  • Balance pan: the ring leans until someone Heavy (Tide) weighs the balance pan down, then it swings level.
    ///  • Eclipse: moon in line AND ring level for a moment → the shadow covers the dial, the world dims, a corona
    ///    flares around the dial and the waygate wakes (Active latches on).
    ///
    /// Everything animates in code: wheel spin, gears up the spire, ring inertia and the click into line, the
    /// tilt swinging on a spring, the pan sinking, the moon bobbing and turning, the beam and the shadow sliding
    /// across the dial, and the eclipse itself.
    /// Runs after TravelerMovement so it can take the wheel runner's walking speed and turn it into wheel spin.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class EclipseOrrery : PuzzleSensor
    {
        [Header("Ring")]
        public Transform tiltPivot;            // rotates about local x (lean)
        public Transform ring;                 // rotates about local y (azimuth; 0 = moon toward the dial)
        public Transform moon;                 // moon body (visual; bobbing and spin)
        public Transform sun;                  // sun crystal (its centre is the light source)
        public Transform[] sunSpin;            // halo pieces turning around the sun
        public float startAzimuth = 150f;
        public float leanDegrees = 14f;
        public float degreesPerMeter = 10f;    // ring turn per metre run in the wheel
        public float snapDegrees = 9f;

        [Header("Wheel (Tiny only)")]
        public WeightZone wheelZone;
        public Transform wheelSpin;            // rotates about local x
        public float wheelRadius = 0.6f;
        public Transform[] gears;              // spin about their local y with the ring
        public float[] gearRatios;

        [Header("Balance pan (Heavy)")]
        public WeightZone pan;
        public Transform panTop;
        public Transform balanceArm;           // rotates about local x
        public float heavyWeight = 2.9f;

        [Header("Dial")]
        public Transform dial;                 // +z points from the dial toward the orrery
        public float dialRadius = 0.62f;
        public Transform shadowDisc;           // flat disc, scaled to the moon's shadow
        public float moonRadius = 0.3f;
        public Light sunLight, dialLight;
        public Shader lineShader;

        [TextArea] public string leanHint = "The moon passes over the sun... the orrery leans. Weigh its balance pan down (Tide: Heavy).";
        [TextArea] public string offHint = "The ring is level. Now turn the moon in front of the sun: Tiny Ember, run in the moon wheel!";
        [TextArea] public string eclipseHint = "Eclipse! The moon's shadow covers the sun and the star waygate wakes.";
        [TextArea] public string wheelHint = "Run forward or back in the wheel to turn the moon. Watch the dial above the waygate!";

        public override bool Active => eclipsed;
        public float Azimuth => azimuth;
        public float Offset => Mathf.DeltaAngle(azimuth, 0f);
        public float Tilt => tilt;
        public bool Level => Mathf.Abs(tilt) < 1.5f;
        public bool Weighed { get; private set; }
        public PlayerAbility Driver { get; private set; }
        public float RunSpeed { get; private set; }

        bool eclipsed;
        float azimuth, ringVel, tilt, tiltVel, panPress, panVel, wheelAngle, wheelVis, alignedTime, hintCooldown, time;
        bool wheelHintShown;
        Vector3 panRest;
        Light[] daylights;
        float[] dayIntensity;
        Color ambient;
        LineRenderer beam, corona, coronaOuter;
        readonly List<LineRenderer> rays = new List<LineRenderer>();
        readonly List<LineRenderer> sparks = new List<LineRenderer>();
        Material lineMat;
        float coronaT;

        void Awake()
        {
            azimuth = startAzimuth;
            tilt = leanDegrees;
            if (panTop) panRest = panTop.localPosition;
            lineMat = GlowLines.MakeMaterial(lineShader);
            beam = GlowLines.Make(transform, "Sun beam", lineMat, 2);
            corona = GlowLines.Make(transform, "Corona", lineMat);
            coronaOuter = GlowLines.Make(transform, "Corona outer", lineMat);
            for (int i = 0; i < 12; i++) rays.Add(GlowLines.Make(transform, "Corona ray " + (i + 1), lineMat, 2));
            for (int i = 0; i < 16; i++) sparks.Add(GlowLines.Make(transform, "Star spark " + (i + 1), lineMat, 5));
            if (shadowDisc) shadowDisc.gameObject.SetActive(false);
            Pose();
        }

        void Start()
        {
            var lights = new List<Light>();
            foreach (var l in FindObjectsByType<Light>())
                if (l.type == LightType.Directional) lights.Add(l);
            daylights = lights.ToArray();
            dayIntensity = new float[daylights.Length];
            for (int i = 0; i < daylights.Length; i++) dayIntensity[i] = daylights[i].intensity;
            ambient = RenderSettings.ambientLight;
        }

        // ---------------------------------------------------------------- physics: wheel, ring, pan
        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            hintCooldown -= dt;

            // the wheel: Tiny Ember inside runs, the wheel turns under them, they stay put
            Driver = null;
            RunSpeed = 0f;
            if (wheelZone)
                foreach (var a in wheelZone.ExactOccupants(0.05f))
                    if (a.IsTiny) { Driver = a; break; }
            if (Driver)
            {
                var body = Driver.GetComponent<Rigidbody>();
                Vector3 fwd = wheelZone.transform.forward; fwd.y = 0f; fwd.Normalize();
                float along = Vector3.Dot(body.linearVelocity, fwd);
                // keep the runner in the middle of the wheel: the floor moves, not the hamster
                float off = Vector3.Dot(wheelZone.transform.position - body.position, fwd);
                body.linearVelocity += fwd * (-along + off * 4f);
                RunSpeed = Mathf.Abs(along) > 0.25f ? along : 0f;
                if (!wheelHintShown && GameHUD.Instance) { wheelHintShown = true; GameHUD.Instance.ShowHint(wheelHint, 5f); }
            }

            if (!eclipsed)
            {
                float want = RunSpeed * degreesPerMeter;
                ringVel = Mathf.MoveTowards(ringVel, want, (Mathf.Abs(want) > Mathf.Abs(ringVel) ? 70f : 110f) * dt);
                float off = Offset;
                if (Mathf.Abs(RunSpeed) < 0.01f && Mathf.Abs(off) < snapDegrees)
                    ringVel = Mathf.Lerp(ringVel, off * 3.2f, 8f * dt);        // the click into line
                azimuth = Mathf.Repeat(azimuth + ringVel * dt, 360f);
            }
            else
            {
                ringVel = Mathf.Lerp(ringVel, Offset * 3f, 6f * dt);
                azimuth = Mathf.Repeat(azimuth + ringVel * dt, 360f);
            }

            // the balance pan
            float w = 0f;
            if (pan) foreach (var a in pan.ExactOccupants(0.1f)) w += a.Weight;
            Weighed = w >= heavyWeight || eclipsed;
            float leanTarget = Weighed ? 0f : leanDegrees;
            const float k = 55f;
            tiltVel += (k * (leanTarget - tilt) - 2f * 0.28f * Mathf.Sqrt(k) * tiltVel) * dt;
            tilt += tiltVel * dt;

            float panTarget = Weighed ? -0.16f : (w > 0.05f ? -0.04f : 0f);
            panVel += (260f * (panTarget - panPress) - 2f * 0.35f * Mathf.Sqrt(260f) * panVel) * dt;
            panPress = Mathf.Clamp(panPress + panVel * dt, -0.24f, 0.06f);

            // eclipse check
            bool inLine = Mathf.Abs(Offset) < 3f;
            if (!eclipsed && inLine && Level && Mathf.Abs(RunSpeed) < 0.01f) alignedTime += dt; else alignedTime = 0f;
            if (!eclipsed && alignedTime > 0.6f) StartCoroutine(Eclipse());

            if (!eclipsed && hintCooldown <= 0f && GameHUD.Instance)
            {
                if (inLine && Mathf.Abs(tilt) > 6f && Mathf.Abs(ringVel) < 2f) { GameHUD.Instance.ShowHint(leanHint, 5f); hintCooldown = 9f; }
                else if (Weighed && !inLine && !Driver && Mathf.Abs(tilt) < 2f) { GameHUD.Instance.ShowHint(offHint, 5f); hintCooldown = 12f; }
            }
        }

        // ---------------------------------------------------------------- the eclipse
        IEnumerator Eclipse()
        {
            eclipsed = true;
            GameAudio.Play("puzzle.solve");
            if (GameHUD.Instance) GameHUD.Instance.ShowHint(eclipseHint, 5f);
            yield return CoopFlight.HitStop();
            for (float t = 0f; t < 1.4f; t += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0f, 1f, t / 1.4f);
                Dim(Mathf.Lerp(1f, 0.3f, u));
                coronaT = u;
                yield return null;
            }
            CoopFlight.Puffs(dial ? dial.position : transform.position, 10, 0.18f, 2.2f, null, 0.2f);
            yield return new WaitForSeconds(2.2f);
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                Dim(Mathf.Lerp(0.3f, 0.8f, Mathf.SmoothStep(0f, 1f, t / 3f)));
                yield return null;
            }
        }

        void Dim(float k)
        {
            if (daylights != null)
                for (int i = 0; i < daylights.Length; i++) if (daylights[i]) daylights[i].intensity = dayIntensity[i] * k;
            RenderSettings.ambientLight = ambient * Mathf.Lerp(0.55f, 1f, (k - 0.3f) / 0.7f);
        }

        // ---------------------------------------------------------------- visuals
        void Pose()
        {
            if (tiltPivot) tiltPivot.localRotation = Quaternion.Euler(-tilt, 0f, 0f);
            if (ring) ring.localRotation = Quaternion.Euler(0f, azimuth, 0f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            time += dt;
            Pose();

            wheelVis = Mathf.Lerp(wheelVis, RunSpeed, 10f * dt);
            wheelAngle += wheelVis / Mathf.Max(0.1f, wheelRadius) * Mathf.Rad2Deg * dt;
            if (wheelSpin) wheelSpin.localRotation = Quaternion.Euler(wheelAngle, 0f, 0f);
            if (gears != null)
                for (int i = 0; i < gears.Length; i++)
                    if (gears[i]) gears[i].localRotation *= Quaternion.Euler(0f, ringVel * (gearRatios != null && i < gearRatios.Length ? gearRatios[i] : 1f) * dt, 0f);

            if (moon)
            {
                moon.localPosition = new Vector3(0f, 0.06f * Mathf.Sin(time * 1.7f), 0f);
                moon.localRotation = Quaternion.Euler(0f, time * 25f, 8f * Mathf.Sin(time * 0.9f));
            }
            if (sunSpin != null)
                for (int i = 0; i < sunSpin.Length; i++)
                    if (sunSpin[i]) sunSpin[i].localRotation = Quaternion.Euler(0f, time * (i % 2 == 0 ? 30f : -46f), 0f);

            if (panTop) panTop.localPosition = panRest + Vector3.up * panPress;
            if (balanceArm) balanceArm.localRotation = Quaternion.Euler(-panPress * 70f - tilt * 0.6f, 0f, 0f);   // raised while the ring leans, dips under weight

            DrawShadow();
        }

        void DrawShadow()
        {
            if (!sun || !dial || !moon) return;
            Vector3 s = sun.position, m = moon.position, n = dial.forward, d = dial.position;
            float denom = Vector3.Dot(m - s, -n);
            bool cover = false;
            float overlap = 0f;
            if (denom > 0.01f)
            {
                float t = Vector3.Dot(d - s, -n) / denom;
                Vector3 p = s + (m - s) * t;
                Vector3 local = dial.InverseTransformPoint(p);
                float shadowR = moonRadius * t;
                float dist = new Vector2(local.x, local.y).magnitude;
                cover = dist < dialRadius + shadowR;
                overlap = Mathf.Clamp01(1f - dist / (dialRadius + shadowR));
                if (shadowDisc)
                {
                    shadowDisc.gameObject.SetActive(cover);
                    if (cover)
                    {
                        // slides across the dial face; squeezed where it hangs off the edge
                        shadowDisc.localPosition = new Vector3(local.x, local.y, 0.035f);
                        float r = eclipsed ? Mathf.Lerp(shadowR, dialRadius * 1.02f, coronaT) : shadowR;
                        shadowDisc.localScale = new Vector3(r * 2f, r * 2f, 1f);
                    }
                }
            }
            else if (shadowDisc) shadowDisc.gameObject.SetActive(false);

            // the beam: sun → dial, cut short at the moon while the moon blocks the line
            bool blocked = cover && overlap > 0.55f;
            beam.SetPosition(0, s);
            beam.SetPosition(1, blocked ? m : d);
            var c = new Color(1f, 0.86f, 0.5f, eclipsed ? 0.15f : 0.55f);
            GlowLines.Solid(beam, c, eclipsed ? 0.04f : 0.09f + 0.02f * Mathf.Sin(time * 6f));
            if (dialLight) dialLight.intensity = Mathf.Lerp(dialLight.intensity, eclipsed ? 4.5f : blocked ? 0.6f : 2.2f, 4f * Time.deltaTime);
            if (sunLight) sunLight.intensity = 2.6f + 0.5f * Mathf.Sin(time * 3.1f);

            // corona and star sparks once eclipsed
            Vector3 right = dial.right, up = dial.up, front = d + n * 0.06f;
            if (coronaT > 0f)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(time * 2.4f);
                GlowLines.Ring(corona, front, right, up, dialRadius * (1.04f + 0.04f * pulse), new Color(1f, 0.92f, 0.7f, 0.95f * coronaT), 0.07f);
                GlowLines.Ring(coronaOuter, front, right, up, dialRadius * (1.25f + 0.3f * coronaT + 0.06f * pulse), new Color(0.75f, 0.85f, 1f, 0.45f * coronaT), 0.05f);
                for (int i = 0; i < rays.Count; i++)
                {
                    float a = (i * 30f + time * 9f) * Mathf.Deg2Rad;
                    Vector3 dir = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                    float len = (0.35f + 0.25f * Mathf.Sin(time * 3f + i * 1.7f)) * coronaT;
                    rays[i].SetPosition(0, front + dir * dialRadius * 1.1f);
                    rays[i].SetPosition(1, front + dir * (dialRadius * 1.1f + len));
                    GlowLines.Solid(rays[i], new Color(1f, 0.9f, 0.65f, 0.8f * coronaT), 0.035f);
                }
                for (int i = 0; i < sparks.Count; i++)
                {
                    float k = Mathf.Repeat(time * 0.35f + i * 0.137f, 1f);
                    float a = i * 2.39996f;
                    Vector3 at = front + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * (dialRadius * 1.3f + k * 2.6f) - n * k * 0.5f;
                    float sz = 0.08f * (1f - k) * coronaT;
                    GlowLines.Polygon(sparks[i], at, right, up, sz, 4, 45f + time * 90f, new Color(0.9f, 0.95f, 1f, (1f - k) * coronaT), 0.03f);
                }
            }
        }

        void OnDestroy()
        {
            if (eclipsed) Dim(1f);
            if (lineMat) Destroy(lineMat);
        }
    }
}
