using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Stone double door for a gate. When its PuzzleLink turns on, the door shudders and unlocks
    /// (rune seam glows), cracks open, then both leaves swing out on their hinges and thud against
    /// the gate posts. When the link turns off they swing shut with a heavy slam and a dust puff.
    /// Motion is a damped spring chasing an eased target, so the leaves feel heavy and settle naturally.
    /// </summary>
    public class GateDoor : MonoBehaviour
    {
        public PuzzleLink link;
        [Header("Leaves (hinge pivots)")]
        public Transform leftLeaf, rightLeaf;
        [Tooltip("Rotation sign that swings each leaf open (set by the stage builder).")]
        public float leftSign = 1f, rightSign = -1f;
        public float openAngle = 100f;

        [Header("Feel")]
        public float unlockTime = 0.5f;
        public float openTime = 1.25f;
        public float closeTime = 0.85f;
        public float stiffness = 140f;
        [Range(0.2f, 1.2f)] public float dampingRatio = 0.62f;

        [Header("Blocking")]
        public Collider doorwayBlocker;
        public Collider[] leafColliders;

        [Header("Juice")]
        public Transform frame;
        public Light seamGlow;
        public float seamGlowPeak = 3.2f;
        public AudioSource audioSource;
        public AudioClip unlockClip, rumbleClip, thudClip;
        public Color dustColor = new Color(0.93f, 0.9f, 0.82f);
        [Tooltip("Free edge of each leaf at its foot, in the leaf's own space (dust spawns there).")]
        public Vector3 leftTip, rightTip;

        enum Phase { Closed, Unlocking, Opening, Open, Closing }
        Phase phase = Phase.Closed;
        float angle, vel, t, startAngle, jitter, frameShake;
        Quaternion leftBase, rightBase;
        Vector3 frameBase;
        bool slammedOpen;

        public bool IsOpen => phase == Phase.Open;
        public float Angle => angle;

        void Awake()
        {
            if (!link) link = GetComponent<PuzzleLink>();
            if (leftLeaf) leftBase = leftLeaf.localRotation;
            if (rightLeaf) rightBase = rightLeaf.localRotation;
            if (frame) frameBase = frame.localPosition;
            if (seamGlow) seamGlow.intensity = 0f;
            ApplyPose();
            ApplyColliders();
        }

        void Update()
        {
            bool want = link && link.IsOn;
            float dt = Time.deltaTime;

            if (want && (phase == Phase.Closed)) Begin(Phase.Unlocking, unlockClip);
            else if (want && phase == Phase.Closing) Begin(Phase.Opening, rumbleClip);
            else if (!want && (phase == Phase.Open || phase == Phase.Opening || phase == Phase.Unlocking)) Begin(Phase.Closing, rumbleClip, 0.55f);

            t += dt;
            jitter = 0f;
            switch (phase)
            {
                case Phase.Unlocking:
                {
                    // shudder while the lock releases, then crack the leaves a few degrees
                    float k = Mathf.Clamp01(t / unlockTime);
                    jitter = Mathf.Sin(t * 75f) * 1.4f * (1f - k) * Mathf.Clamp01(t * 8f);
                    SpringTo(Mathf.Lerp(0f, 6f, Smooth(Mathf.InverseLerp(0.65f, 1f, k))), dt, 3f);
                    if (seamGlow) seamGlow.intensity = seamGlowPeak * Mathf.Sin(k * Mathf.PI * 0.5f);
                    if (t >= unlockTime)
                    {
                        Puff(SeamBottom(), 6, 1.6f);
                        Begin(Phase.Opening, rumbleClip);
                    }
                    break;
                }
                case Phase.Opening:
                {
                    float k = Mathf.Clamp01(t / openTime);
                    SpringTo(Mathf.Lerp(startAngle, openAngle + 12f, Smooth(k)), dt, 1f);  // aim past the post so it lands with a thunk
                    if (seamGlow) seamGlow.intensity = Mathf.MoveTowards(seamGlow.intensity, 0f, dt * seamGlowPeak * 1.5f);
                    if (k >= 1f && Mathf.Abs(angle - openAngle) < 0.6f && Mathf.Abs(vel) < 8f)
                    {
                        angle = openAngle; vel = 0f;
                        phase = Phase.Open;
                    }
                    break;
                }
                case Phase.Open:
                    SpringTo(openAngle, dt, 1f);
                    if (seamGlow) seamGlow.intensity = Mathf.MoveTowards(seamGlow.intensity, 0f, dt * seamGlowPeak);
                    break;
                case Phase.Closing:
                {
                    // accelerate like a heavy slab; aim a little past shut so it lands with a slam
                    float k = Mathf.Clamp01(t / closeTime);
                    SpringTo(Mathf.Lerp(startAngle, -8f, k * k), dt, 1f);
                    if (seamGlow) seamGlow.intensity = Mathf.MoveTowards(seamGlow.intensity, 0f, dt * seamGlowPeak * 2f);
                    break;
                }
                case Phase.Closed:
                    SpringTo(0f, dt, 1f);
                    break;
            }

            // frame jolt after a slam
            if (frame)
            {
                frameShake = Mathf.MoveTowards(frameShake, 0f, dt * 3.5f);
                float s = frameShake * frameShake;
                frame.localPosition = frameBase + new Vector3(Mathf.Sin(Time.time * 90f), 0f, Mathf.Cos(Time.time * 77f)) * 0.035f * s;
            }

            ApplyPose();
            ApplyColliders();
        }

        void Begin(Phase p, AudioClip clip, float volume = 0.8f)
        {
            phase = p; t = 0f; startAngle = angle; slammedOpen = false;
            Sfx(clip, volume);
        }

        // Through GameAudio: mixer bus + heard by whichever player is nearer (split screen).
        void Sfx(AudioClip clip, float volume) =>
            GameAudio.PlayAt(clip, audioSource ? audioSource.transform.position : transform.position, volume, AudioBus.SFX, GameAudio.Vary(0.05f));

        void SpringTo(float target, float dt, float stiffMul)
        {
            // sub-stepped damped spring with hard stops at shut (0) and against the post (open)
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / (1f / 240f)));
            float h = dt / steps, k = stiffness * stiffMul, c = 2f * dampingRatio * Mathf.Sqrt(k);
            for (int i = 0; i < steps; i++)
            {
                vel += (k * (target - angle) - c * vel) * h;
                angle += vel * h;
                if (angle < 0f)
                {
                    float impact = -vel;
                    angle = 0f;
                    vel = impact * 0.22f;  // bounce back off the other leaf
                    if (phase == Phase.Closing || impact > 60f) Slam(impact);
                }
                float stop = openAngle;
                if (angle > stop)
                {
                    float impact = vel;
                    angle = stop; vel = -impact * 0.25f;
                    if (!slammedOpen && impact > 20f)
                    {
                        slammedOpen = true;
                        Sfx(thudClip, 0.45f);
                        Puff(LeafTip(leftLeaf, leftTip), 4, 1.1f);
                        Puff(LeafTip(rightLeaf, rightTip), 4, 1.1f);
                    }
                }
            }
        }

        void Slam(float impact)
        {
            if (phase == Phase.Closing) { phase = Phase.Closed; t = 0f; }
            if (impact < 25f) return;
            float loud = Mathf.Clamp01(impact / 220f);
            Sfx(thudClip, 0.5f + 0.5f * loud);
            frameShake = 0.6f + 0.4f * loud;
            Puff(SeamBottom(), 10, 2.2f);
        }

        void ApplyPose()
        {
            if (leftLeaf) leftLeaf.localRotation = leftBase * Quaternion.Euler(0f, leftSign * (angle + jitter), 0f);
            if (rightLeaf) rightLeaf.localRotation = rightBase * Quaternion.Euler(0f, rightSign * (angle - jitter), 0f);
        }

        void ApplyColliders()
        {
            if (doorwayBlocker) doorwayBlocker.enabled = angle < 40f;
            if (leafColliders != null)
                foreach (var c in leafColliders) if (c) c.enabled = angle > openAngle - 12f;
        }

        static float Smooth(float x) => x * x * x * (x * (x * 6f - 15f) + 10f);

        Vector3 SeamBottom()
        {
            if (leftLeaf && rightLeaf) return (leftLeaf.position + rightLeaf.position) * 0.5f + Vector3.up * 0.1f;
            return transform.position;
        }

        Vector3 LeafTip(Transform leaf, Vector3 localTip) => leaf ? leaf.TransformPoint(localTip) : transform.position;

        void Puff(Vector3 at, int count, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(puff.GetComponent<Collider>());
                puff.name = "DoorDust";
                puff.transform.position = at + Random.insideUnitSphere * 0.25f;
                puff.transform.localScale = Vector3.one * Random.Range(0.22f, 0.4f);
                var r = puff.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.material.color = dustColor;
                float a = Random.value * Mathf.PI * 2f;
                puff.AddComponent<PoofPuff>().velocity = new Vector3(Mathf.Cos(a), Random.Range(0.25f, 0.7f), Mathf.Sin(a)) * speed * Random.Range(0.7f, 1.2f);
            }
        }
    }
}
