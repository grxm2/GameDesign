using UnityEngine;

namespace SkyIsle
{
    /// <summary>What the body is doing this frame (filled by TrailKeeper from physics, or by a preview walker).</summary>
    public struct KidMotion
    {
        public float speed;          // horizontal speed, m/s
        public float travel;         // horizontal distance moved this frame
        public float stride;         // metres per full left-right cycle
        public bool grounded;
        public float verticalSpeed;
        public float turnRate;       // deg/s of the facing
        public float accel;          // m/s² along the walk
        public bool carrying;
        public float airFlip;        // degrees of an extra somersault (seesaw flights)
        public bool feather, heavy, tiny, giant;
    }

    /// <summary>
    /// Fresh-Animations-style procedural animation for the blocky Sink &amp; Soar kids. Every body part
    /// is a rigid bone; poses snap between key poses (quick through the middle, a hold at each end),
    /// and secondary motion (backpack, hat / hair, hands, eyes) rides on springs so the whole kid feels alive.
    /// Walk, run, idle (breathe, look around, blink, shift weight), jump stretch, rise, fall / flail,
    /// Feather glide, landing squash, carrying, seesaw tuck and a reaction pose for every power change.
    /// </summary>
    [RequireComponent(typeof(KidArt))]
    public sealed class KidAnimator : MonoBehaviour
    {
        [Header("Walk")]
        public float legSwing = 36f;
        public float armSwing = 48f;
        [Range(0.2f, 1f)] public float snappiness = 0.42f;
        public float bobHeight = 0.08f;
        public float stepSquash = 0.055f;
        public float hipSway = 5f;
        public float hipTwist = 9f;
        public float leanDegrees = 9f;
        [Header("Air & landing")]
        public float landSquash = 0.2f;

        /// <summary>0..1 spike at each footfall (camera dip, dust).</summary>
        public float Contact { get; private set; }
        public float Phase => phase;
        public float Strength => strength;
        /// <summary>A foot touched down: (true = left, stride strength 0..1).</summary>
        public event System.Action<bool, float> Footstep;
        /// <summary>Touched down after time in the air (seconds).</summary>
        public event System.Action<float> Landed;

        KidArt art;
        Transform root;
        Vector3 rootScale, hipsRest, chestRest, headRest, eyesRest, browsRest, topperRest, packRest;
        Vector3 armLRest, armRRest, legLRest, legRRest, eyesScale;
        float legLength = 0.48f;
        bool ready;

        float phase, strength, run, air, wAir, wFall, lean, roll, headLead;
        float land, landVel, stretch;
        float packAng, packVel, topAng, topVel, topY, topYVel;
        float idleTime, lookYaw, lookTarget, lookTimer = 2f, shift, shiftTarget, shiftTimer = 3f;
        float blink, blinkTimer = 2.5f, surprise;
        bool wasGrounded = true;
        float prevBob;
        // reactions to a power change
        int reactKind = -1; float react;   // 0 grow, 1 shrink, 2 heavy, 3 feather, 4 back to normal

        void Awake() => Bind();

        public void Bind()
        {
            art = GetComponent<KidArt>();
            root = transform;
            rootScale = root.localScale;
            if (!art || !art.hips) return;
            hipsRest = art.hips.localPosition;
            chestRest = art.chest.localPosition;
            headRest = art.head.localPosition;
            eyesRest = art.eyes ? art.eyes.localPosition : Vector3.zero;
            eyesScale = art.eyes ? art.eyes.localScale : Vector3.one;
            browsRest = art.brows ? art.brows.localPosition : Vector3.zero;
            topperRest = art.topper ? art.topper.localPosition : Vector3.zero;
            packRest = art.pack ? art.pack.localPosition : Vector3.zero;
            armLRest = art.armL.localPosition; armRRest = art.armR.localPosition;
            legLRest = art.legL.localPosition; legRRest = art.legR.localPosition;
            legLength = Mathf.Max(0.2f, hipsRest.y + legLRest.y);
            ready = true;
        }

        /// <summary>Play the short pose for a power change. kind: 0 grow, 1 shrink, 2 heavy, 3 feather, 4 normal.</summary>
        public void React(int kind) { reactKind = kind; react = 1f; }

        static float Snap(float x, float p) => Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), p);
        static float Ease(float current, float target, float rate, float dt) => Mathf.Lerp(current, target, 1f - Mathf.Exp(-rate * dt));
        static Quaternion E(float x, float y, float z) => Quaternion.Euler(x, y, z);

        public void ResetPose()
        {
            if (!ready) return;
            phase = strength = run = wAir = wFall = lean = roll = headLead = 0f;
            land = landVel = stretch = packAng = packVel = topAng = topVel = topY = topYVel = 0f;
            react = 0f; reactKind = -1;
            root.localScale = rootScale;
            root.localRotation = Quaternion.identity;
            foreach (var t in new[] { art.hips, art.chest, art.head, art.topper, art.pack, art.armL, art.armR, art.handL, art.handR, art.legL, art.legR, art.footL, art.footR, art.eyes, art.brows })
                if (t) t.localRotation = Quaternion.identity;
            art.hips.localPosition = hipsRest;
            if (art.eyes) art.eyes.localScale = eyesScale;
        }

        public void Drive(in KidMotion m, float dt)
        {
            if (!ready || dt <= 0f) return;
            dt = Mathf.Min(dt, 0.05f);

            // ---------------------------------------------------------------- state
            bool walking = m.grounded && m.speed > 0.15f;
            float prevPhase = phase;
            if (walking) phase = Mathf.Repeat(phase + m.travel / Mathf.Max(0.4f, m.stride), 1f);
            strength = Mathf.MoveTowards(strength, walking ? Mathf.Clamp01(m.speed / 3f) : 0f, dt * (walking ? 8f : 6f));
            if (strength <= 0f) phase = Mathf.MoveTowards(phase, phase < 0.5f ? 0f : 0.5f, dt * 2f);
            run = Ease(run, walking ? Mathf.Clamp01((m.speed - 4.3f) / 1.6f) : 0f, 6f, dt);
            wAir = Ease(wAir, m.grounded ? 0f : 1f, m.grounded ? 22f : 11f, dt);
            wFall = Ease(wFall, Mathf.Clamp01(-m.verticalSpeed / 3f), 6f, dt);

            // take-off stretch and landing squash
            if (!m.grounded && wasGrounded && m.verticalSpeed > 1f) { stretch = 1f; surprise = 0.4f; }
            if (m.grounded && !wasGrounded)
            {
                float impact = Mathf.Clamp01(air / 0.55f) * (m.heavy || m.giant ? 1.35f : m.feather ? 0.45f : 1f);
                landVel -= 7f + 12f * impact;
                packVel += 260f * impact; topVel += 200f * impact; topYVel -= 1.6f * impact;
                Landed?.Invoke(air);
            }
            wasGrounded = m.grounded;
            air = m.grounded ? 0f : air + dt;
            stretch = Mathf.MoveTowards(stretch, 0f, dt * 5f);
            landVel += -land * 280f * dt; landVel *= Mathf.Exp(-13f * dt); land += landVel * dt;

            // ---------------------------------------------------------------- walk cycle
            float a = phase * Mathf.PI * 2f;
            float swing = Snap(Mathf.Cos(a), snappiness);                // +1 left leg forward
            float wave = Mathf.Abs(Mathf.Sin(a));                         // 0 at each contact, 1 passing
            float s = strength * (1f - wAir);
            float pop = Mathf.Pow(wave, m.feather ? 0.4f : 0.65f) * s;
            Contact = Mathf.Pow(1f - wave, 6f) * s;
            float style = m.heavy ? 0.8f : m.giant ? 0.88f : m.tiny ? 1.12f : 1f;
            float legA = legSwing * style * (1f + 0.25f * run);
            float armA = armSwing * (m.heavy ? 0.7f : m.tiny ? 1.2f : 1f) * (1f + 0.35f * run);

            if (walking)
            {
                if (phase < prevPhase) Footstep?.Invoke(true, strength);
                else if (prevPhase < 0.5f && phase >= 0.5f) Footstep?.Invoke(false, strength);
                if (Contact > 0.6f && (m.heavy || m.giant)) { packVel += 30f * dt * 60f * Contact * 0.1f; topYVel -= 0.4f * Contact * dt * 60f * 0.1f; }
            }

            // ---------------------------------------------------------------- idle life
            idleTime += dt;
            float idle = (1f - strength) * (1f - wAir);
            float breathe = Mathf.Sin(idleTime * 2.3f);
            lookTimer -= dt;
            if (lookTimer <= 0f)
            {
                lookTimer = Random.Range(2.2f, 5.5f);
                lookTarget = idle > 0.6f && Random.value < 0.65f ? Random.Range(-38f, 38f) : 0f;
            }
            lookYaw = Ease(lookYaw, lookTarget * idle, 7f, dt);
            shiftTimer -= dt;
            if (shiftTimer <= 0f) { shiftTimer = Random.Range(3f, 6f); shiftTarget = Random.value < 0.5f ? -1f : 1f; }
            shift = Ease(shift, shiftTarget * idle, 2.5f, dt);
            blinkTimer -= dt;
            if (blinkTimer <= 0f) { blink = 1f; blinkTimer = Random.Range(1.8f, 4.8f); if (Random.value < 0.2f) blinkTimer = 0.25f; }
            blink = Mathf.MoveTowards(blink, 0f, dt * 7f);
            surprise = Mathf.MoveTowards(surprise, wAir * wFall, dt * 3f);

            // ---------------------------------------------------------------- lean & turning
            float accelLean = Mathf.Clamp(m.accel * 0.7f, -5f, 7f);
            lean = Ease(lean, m.grounded ? (leanDegrees * (m.heavy ? 0.6f : 1f) * s + 9f * run + accelLean) : 0f, 10f, dt);
            roll = Ease(roll, Mathf.Clamp(-m.turnRate * 0.03f, -10f, 10f) * strength, 8f, dt);
            headLead = Ease(headLead, Mathf.Clamp(m.turnRate * 0.12f, -28f, 28f), 12f, dt);

            // ---------------------------------------------------------------- reaction to a power change
            float r = 0f;
            if (react > 0f) { react = Mathf.MoveTowards(react, 0f, dt / 0.6f); r = Mathf.Sin(react * Mathf.PI) ; }
            int rk = react > 0f ? reactKind : -1;

            // ================================================================ compose the pose
            // hips: drop so the planted foot stays on the ground, pop mid-stride, sway & twist
            float legPitchL = -legA * swing * s, legPitchR = legA * swing * s;
            float drop = legLength * (1f - Mathf.Cos(Mathf.Abs(legPitchL) * Mathf.Deg2Rad));
            float bob = bobHeight * (m.feather ? 1.6f : m.heavy ? 0.7f : 1f) * pop;
            float hipsY = bob - drop - 0.012f * breathe * idle;
            float hipRoll = hipSway * Snap(Mathf.Sin(a), 0.7f) * s * (m.heavy ? 1.5f : 1f) + 3f * shift;
            float hipYaw = hipTwist * swing * s;
            art.hips.localPosition = hipsRest + new Vector3(0.012f * shift, hipsY, 0f);
            art.hips.localRotation = E(0f, hipYaw, hipRoll);

            // chest: lean, counter-twist, breathe, turn roll
            float chestPitch = lean - 1.6f * breathe * idle - 6f * wAir * (1f - wFall) + 4f * wAir * wFall;
            float chestYaw = -1.5f * hipYaw;
            float chestRoll = -0.7f * hipRoll + roll;
            // reactions
            if (rk == 0) chestPitch -= 10f * r;
            if (rk == 1) chestPitch += 18f * r;
            if (rk == 2) chestPitch += 8f * r;
            art.chest.localRotation = E(chestPitch, chestYaw, chestRoll);
            float breatheScale = 1f + 0.018f * breathe * idle;
            art.chest.localScale = new Vector3(1f, breatheScale, 1f);

            // head: keep looking ahead, nod on contact, look around in idle, look up in the air
            float headPitch = -0.55f * lean - 4f * Contact * (m.heavy ? 1.6f : 1f) - 10f * wAir * (1f - wFall) + 6f * wAir * wFall;
            float headYaw = -(hipYaw + chestYaw) * 0.85f + lookYaw + headLead;
            float headRoll = -0.6f * chestRoll - hipRoll * 0.3f + 4f * Mathf.Sin(idleTime * 0.9f) * idle;
            if (rk == 4) headYaw += 22f * Mathf.Sin(react * 24f) * r;
            if (rk == 0) headPitch -= 14f * r;
            if (rk == 1) headPitch += 12f * r;
            art.head.localRotation = E(headPitch, headYaw, headRoll);

            // eyes: blink, open wide when falling / surprised, dart toward the turn
            if (art.eyes)
            {
                float open = Mathf.Max(0.08f, Mathf.Abs(2f * blink - 1f));
                float wide = 1f + 0.25f * surprise + 0.25f * (rk == 0 || rk == 3 ? r : 0f);
                art.eyes.localScale = new Vector3(eyesScale.x * wide, eyesScale.y * open * wide, eyesScale.z);
                art.eyes.localPosition = eyesRest + new Vector3(Mathf.Clamp(headLead + lookYaw, -30f, 30f) * 0.0006f, 0f, 0f);
            }
            if (art.brows)
            {
                float up = 0.035f * Mathf.Max(surprise, rk == 0 || rk == 3 ? r : 0f) - (m.heavy ? 0.012f : 0f) - (rk == 2 ? 0.02f * r : 0f);
                art.brows.localPosition = browsRest + new Vector3(0f, up, 0f);
            }

            // arms: swing opposite the legs, hands lag behind (elbow bend), flare with speed
            float armPhase = Snap(Mathf.Cos(a - 0.3f), snappiness);
            float flare = 6f * s + 2.5f * breathe * idle + (m.heavy ? 14f : 0f) + (m.feather ? 8f : 0f);
            float armL = armA * armPhase * s, armR = -armL;
            float idleSway = 3f * Mathf.Sin(idleTime * 1.3f) * idle;
            float handBend = -10f * s - 55f * run;
            float handL = handBend - 14f * Mathf.Max(0f, -armPhase) * s, handR = handBend - 14f * Mathf.Max(0f, armPhase) * s;
            float rollL = -flare, rollR = flare;

            // air: rising = arms up, falling = flail (or Feather glide)
            if (wAir > 0.001f)
            {
                float t = idleTime;
                float riseL = -145f, riseRoll = 28f;
                float fallL, fallRoll, fallHand;
                if (m.feather)
                {
                    float flap = 14f * Mathf.Sin(t * 5.5f);
                    fallL = -12f; fallRoll = 82f + flap; fallHand = -5f;
                }
                else
                {
                    fallL = -40f + 25f * Mathf.Sin(t * 13f); fallRoll = 62f + 14f * Mathf.Sin(t * 11f + 1f); fallHand = -25f;
                }
                float airL = Mathf.Lerp(riseL, fallL, wFall), airRoll = Mathf.Lerp(riseRoll, fallRoll, wFall);
                float airLR = m.feather ? airL : Mathf.Lerp(riseL, -40f + 25f * Mathf.Sin(t * 13f + 2.2f), wFall);
                armL = Mathf.Lerp(armL, airL, wAir); armR = Mathf.Lerp(armR, airLR, wAir);
                rollL = Mathf.Lerp(rollL, -airRoll, wAir); rollR = Mathf.Lerp(rollR, airRoll, wAir);
                handL = Mathf.Lerp(handL, Mathf.Lerp(-15f, fallHand, wFall), wAir); handR = Mathf.Lerp(handR, Mathf.Lerp(-15f, fallHand, wFall), wAir);
            }
            // landing: arms swing down-forward
            float landK = Mathf.Clamp(-land * 0.09f, 0f, 1f);
            armL = Mathf.Lerp(armL, -25f, landK); armR = Mathf.Lerp(armR, -25f, landK);

            if (m.carrying)
            {
                float jig = 5f * pop;
                armL = -158f + jig; armR = -158f + jig; rollL = -10f; rollR = 10f; handL = handR = -18f;
            }
            if (m.airFlip != 0f) { armL = armR = -80f; rollL = -20f; rollR = 20f; handL = handR = -60f; }
            switch (rk)
            {
                case 0: armL = Mathf.Lerp(armL, -165f, r); armR = Mathf.Lerp(armR, -165f, r); rollL = Mathf.Lerp(rollL, -35f, r); rollR = Mathf.Lerp(rollR, 35f, r); break;
                case 1: armL = Mathf.Lerp(armL, -70f, r); armR = Mathf.Lerp(armR, -70f, r); rollL = Mathf.Lerp(rollL, 15f, r); rollR = Mathf.Lerp(rollR, -15f, r); break;
                case 2: rollL = Mathf.Lerp(rollL, -80f, r); rollR = Mathf.Lerp(rollR, 80f, r); handL = Mathf.Lerp(handL, -110f, r); handR = Mathf.Lerp(handR, -110f, r); break;
                case 3: rollL = Mathf.Lerp(rollL, -88f, r); rollR = Mathf.Lerp(rollR, 88f, r); break;
            }
            art.armL.localRotation = E(armL + idleSway, 0f, rollL);
            art.armR.localRotation = E(armR - idleSway, 0f, rollR);
            if (art.handL) art.handL.localRotation = E(handL, 0f, 0f);
            if (art.handR) art.handR.localRotation = E(handR, 0f, 0f);

            // legs & feet: heel strike toes-up, push-off heel lift; tuck in the air
            float footL = swing > 0f ? -14f * swing * s : 26f * -swing * s;
            float footR = swing < 0f ? -14f * -swing * s : 26f * swing * s;
            float spread = (m.heavy ? 5f : 0f) + 2f * shift * idle;
            float lRoll = -spread, rRoll = spread;
            if (wAir > 0.001f)
            {
                float t = idleTime;
                float riseLL = -48f, riseRL = 22f;
                float fallLL = m.feather ? 8f : 18f * Mathf.Sin(t * 10f), fallRL = m.feather ? 14f : -18f * Mathf.Sin(t * 10f);
                legPitchL = Mathf.Lerp(legPitchL, Mathf.Lerp(riseLL, fallLL, wFall), wAir);
                legPitchR = Mathf.Lerp(legPitchR, Mathf.Lerp(riseRL, fallRL, wFall), wAir);
                footL = Mathf.Lerp(footL, 22f, wAir); footR = Mathf.Lerp(footR, 18f, wAir);
                lRoll = Mathf.Lerp(lRoll, -6f * wFall, wAir); rRoll = Mathf.Lerp(rRoll, 6f * wFall, wAir);
            }
            if (m.airFlip != 0f) { legPitchL = legPitchR = -75f; }
            if (rk == 2) { lRoll -= 9f * r; rRoll += 9f * r; }
            art.legL.localRotation = E(legPitchL, 0f, lRoll);
            art.legR.localRotation = E(legPitchR, 0f, rRoll);
            if (art.footL) art.footL.localRotation = E(footL, 0f, 0f);
            if (art.footR) art.footR.localRotation = E(footR, 0f, 0f);

            // secondary: backpack bounces on a spring, hat / hair lags on a spring
            float bobVel = (hipsY - prevBob) / dt; prevBob = hipsY;
            packVel += (-packAng * 320f - packVel * 14f + Mathf.Clamp(bobVel, -3f, 3f) * 90f) * dt; packAng += packVel * dt;
            topVel += (-topAng * 360f - topVel * 16f + Mathf.Clamp(bobVel, -3f, 3f) * 50f - m.turnRate * 0.4f) * dt; topAng += topVel * dt;
            topYVel += (-topY * 420f - topYVel * 18f) * dt; topY += topYVel * dt;
            if (art.pack) art.pack.localRotation = E(Mathf.Clamp(packAng, -25f, 25f) - 4f * lean * 0.1f, 0f, 0f);
            if (art.topper)
            {
                art.topper.localRotation = E(Mathf.Clamp(topAng, -14f, 14f), 0f, Mathf.Clamp(-roll * 0.5f, -8f, 8f));
                art.topper.localPosition = topperRest + new Vector3(0f, Mathf.Clamp(topY, -0.06f, 0.08f), 0f);
            }

            // ---------------------------------------------------------------- squash & stretch (about the feet)
            float squash = stepSquash * Contact * (m.heavy ? 1.8f : m.giant ? 1.3f : 1f)
                         + landSquash * Mathf.Clamp(-land * 0.08f, -0.6f, 1f)
                         - 0.16f * stretch
                         - 0.04f * wAir * (1f - wFall);
            if (rk == 0) squash -= 0.12f * r;
            if (rk == 1 || rk == 2) squash += 0.12f * r;
            float sy = 1f - squash, sxz = 1f + squash * 0.5f;
            root.localScale = new Vector3(rootScale.x * sxz, rootScale.y * sy, rootScale.z * sxz);
            float spin = rk == 3 ? (1f - react) * 360f : 0f;
            root.localRotation = Quaternion.Euler(0f, spin, 0f);
        }
    }
}
