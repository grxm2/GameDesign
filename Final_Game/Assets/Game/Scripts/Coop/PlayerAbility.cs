using UnityEngine;

namespace SkyIsle
{
    public enum AbilityKind { Height, Weight }

    /// <summary>
    /// The two co-op powers. Ember (Height) steps between Tiny / Normal / Giant; Tide (Weight)
    /// steps between Feather / Normal / Heavy. Each level changes size or mass, jump height,
    /// walking speed and how puzzle pieces react (plates, lifts, glass, wind, updrafts).
    /// Jumping still goes through the course CanJump script: only its jumpPower is tuned per level.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerAbility : MonoBehaviour
    {
        public AbilityKind kind = AbilityKind.Height;
        [Range(0, 2)] public int level = 1;

        public static readonly string[] HeightNames = { "Tiny", "Normal", "Giant" };
        public static readonly string[] WeightNames = { "Feather", "Normal", "Heavy" };
        static readonly float[] HeightScale = { 0.5f, 1f, 1.75f };
        static readonly float[] HeightJump = { 0.9f, 1.5f, 3.0f };   // metres of jump
        static readonly float[] HeightSpeed = { 0.72f, 1f, 1.15f };
        static readonly float[] HeightMass = { 0.6f, 1f, 1.6f };
        static readonly float[] HeightWeight = { 0.5f, 1f, 2f };
        static readonly float[] WeightJump = { 2.0f, 1.5f, 0.55f };
        static readonly float[] WeightSpeed = { 1.05f, 1f, 0.68f };
        static readonly float[] WeightMass = { 0.35f, 1f, 4f };
        static readonly float[] WeightValue = { 0.1f, 1f, 3f };
        const float FeatherGravity = 0.3f;
        const float FeatherFallSpeed = 2.2f;

        public KeyCode lowerKey = KeyCode.Q, raiseKey = KeyCode.E;

        public string LevelName => kind == AbilityKind.Height ? HeightNames[level] : WeightNames[level];
        public string Caption => kind == AbilityKind.Height ? "SOAR" : "SINK";
        /// <summary>Weight points used by plates, lifts and glass (Tide Heavy = 3, Ember Giant = 2...).</summary>
        public float Weight => kind == AbilityKind.Height ? HeightWeight[level] : WeightValue[level];
        public bool IsTiny => kind == AbilityKind.Height && level == 0;
        public bool IsGiant => kind == AbilityKind.Height && level == 2;
        public bool IsFeather => kind == AbilityKind.Weight && level == 0;
        public bool IsHeavy => kind == AbilityKind.Weight && level == 2;
        public float SpeedMultiplier => kind == AbilityKind.Height ? HeightSpeed[level] : WeightSpeed[level];
        public float Scale => scale;

        public event System.Action<PlayerAbility> Changed;

        Rigidbody body;
        CanJump jump;
        TravelerMovement movement;
        CapsuleCollider capsule;
        TrailKeeper rig;
        float baseStride;
        float scale = 1f, scaleFrom = 1f, scaleTo = 1f, scaleT = 1f;
        float squash;
        Renderer[] renderers;
        MaterialPropertyBlock block;
        float blockedHintTimer;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            jump = GetComponent<CanJump>();
            movement = GetComponent<TravelerMovement>();
            capsule = GetComponent<CapsuleCollider>();
            rig = GetComponentInChildren<TrailKeeper>();
            if (rig) baseStride = rig.strideLength;
            block = new MaterialPropertyBlock();
        }

        void Start() => Apply(true);

        public void Configure(AbilityKind k, KeyCode lower, KeyCode raise)
        {
            kind = k;
            lowerKey = lower;
            raiseKey = raise;
            level = 1;
            renderers = null;
            Apply(true);
        }

        void Update()
        {
            if (Time.timeScale == 0f) return;
            blockedHintTimer -= Time.deltaTime;
            // no size or weight changes mid-flight (the mushroom seesaw turns movement off while flying)
            if (!movement || !movement.enabled || GameFlow.CinematicPlaying) return;
            if (Input.GetKeyDown(lowerKey)) SetLevel(level - 1);
            if (Input.GetKeyDown(raiseKey)) SetLevel(level + 1);
        }

        public bool SetLevel(int next)
        {
            next = Mathf.Clamp(next, 0, 2);
            if (next == level) return false;
            if (kind == AbilityKind.Height && HeightScale[next] > HeightScale[level] && !RoomToGrow(HeightScale[next]))
            {
                if (blockedHintTimer <= 0f && GameHUD.Instance)
                    GameHUD.Instance.ShowHint("No room to grow here.", 2f);
                blockedHintTimer = 2f;
                squash = -0.12f;
                GameAudio.PlayAt("ability.blocked", transform.position);
                return false;
            }
            int previous = level;
            level = next;
            Apply(false);
            PlayChangeSound(previous, next);
            Poof();
            Changed?.Invoke(this);
            return true;
        }

        void PlayChangeSound(int from, int to)
        {
            string id;
            if (to == 1) id = "ability.normal";
            else if (kind == AbilityKind.Height) id = to > from ? "ability.grow" : "ability.shrink";
            else id = to > from ? "ability.heavy" : "ability.light";
            // Back to normal: a touch deeper when coming down from Giant / Heavy than up from Tiny / Feather.
            var src = GameAudio.PlayAt(id, transform.position);
            if (src && to == 1 && from == 2) src.pitch *= 0.85f;
        }

        bool RoomToGrow(float target)
        {
            // Capsule at the target size, standing on the same feet.
            float feet = transform.position.y - 0.5f * scale;
            float r = capsule.radius * target * 0.92f;
            float h = capsule.height * target;
            Vector3 bottom = new Vector3(transform.position.x, feet + r + 0.06f, transform.position.z);
            Vector3 top = new Vector3(transform.position.x, feet + h - r, transform.position.z);
            var hits = Physics.OverlapCapsule(bottom, top, r, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            foreach (var h2 in hits)
            {
                if (h2.attachedRigidbody == body) continue;
                if (h2.attachedRigidbody && h2.attachedRigidbody.GetComponent<PlayerAbility>()) continue;
                return false;
            }
            return true;
        }

        void Apply(bool instant)
        {
            float jumpHeight, gEff = Physics.gravity.magnitude;
            if (kind == AbilityKind.Height)
            {
                scaleFrom = scale;
                scaleTo = HeightScale[level];
                scaleT = instant ? 1f : 0f;
                if (instant) SetScale(scaleTo);
                body.mass = HeightMass[level];
                jumpHeight = HeightJump[level];
            }
            else
            {
                body.mass = WeightMass[level];
                jumpHeight = WeightJump[level];
                if (IsFeather) gEff *= FeatherGravity;
            }
            // CanJump applies an impulse of jumpPower / 60, so v = jumpPower / 60 / mass.
            float v = Mathf.Sqrt(2f * gEff * jumpHeight);
            jump.jumpPower = v * body.mass * 60f;
            if (rig) rig.strideLength = baseStride * (kind == AbilityKind.Height ? HeightScale[level] : 1f);
            squash = instant ? 0f : 0.25f;
            Tint();
        }

        void SetScale(float s)
        {
            float old = scale;
            scale = s;
            transform.localScale = Vector3.one * s;
            // keep the feet planted: the pivot sits 0.5 * scale above the soles
            var p = body.position + Vector3.up * ((s - old) * 0.5f);
            body.position = p;
            transform.position = p;
        }

        void FixedUpdate()
        {
            if (kind == AbilityKind.Height && scaleT < 1f)
            {
                scaleT = Mathf.Min(1f, scaleT + Time.fixedDeltaTime / 0.28f);
                float e = 1f + 2.2f * Mathf.Pow(scaleT - 1f, 3f) + 1.2f * Mathf.Pow(scaleT - 1f, 2f); // ease-out-back
                SetScale(Mathf.LerpUnclamped(scaleFrom, scaleTo, e));
            }

            if (IsFeather && !Grounded())
            {
                // Floaty: most of gravity cancelled and a capped fall speed, so Tide glides down.
                body.AddForce(-Physics.gravity * (1f - FeatherGravity), ForceMode.Acceleration);
                var v = body.linearVelocity;
                if (v.y < -FeatherFallSpeed) { v.y = -FeatherFallSpeed; body.linearVelocity = v; }
            }
        }

        public bool Grounded() => jump && jump.TryGetGroundNormal(out _);

        void LateUpdate()
        {
            // Little squash-and-stretch on every change (visual only, on the art under the root).
            if (!rig) return;
            squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 1.2f);
            float wob = squash * Mathf.Cos(squash * 40f);
            float heavyBulk = IsHeavy ? 0.1f : 0f;
            var t = rig.transform.parent == transform ? rig.transform : null;
            if (t)
            {
                // the TrailKeeper rig animates its own local position/rotation, so scale only
                t.localScale = new Vector3(1f + wob * 0.6f + heavyBulk, 1f - wob - heavyBulk * 0.6f, 1f + wob * 0.6f + heavyBulk);
            }
        }

        void Tint()
        {
            if (renderers == null) renderers = GetComponentsInChildren<Renderer>(true);
            Color c = Color.white;
            if (IsHeavy) c = new Color(0.72f, 0.74f, 0.84f);       // iron-grey, dense
            else if (IsFeather) c = new Color(1.12f, 1.12f, 1.18f); // pale and airy
            foreach (var r in renderers)
            {
                if (!r || r is ParticleSystemRenderer || r.GetComponent<TextMesh>()) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_Color", c);
                r.SetPropertyBlock(block);
            }
        }

        void Poof()
        {
            // ring of little cloud puffs around the feet
            Vector3 feet = transform.position + Vector3.down * (0.45f * scale);
            for (int i = 0; i < 8; i++)
            {
                var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(puff.GetComponent<Collider>());
                puff.name = "Poof";
                puff.transform.position = feet;
                puff.transform.localScale = Vector3.one * 0.28f * Mathf.Max(0.6f, scale);
                var r = puff.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                float a = i * Mathf.PI * 2f / 8f;
                puff.AddComponent<PoofPuff>().velocity = new Vector3(Mathf.Cos(a), 0.6f, Mathf.Sin(a)) * (2.2f + scale);
            }
        }
    }
}
