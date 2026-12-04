using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// A Sink &amp; Soar kid's feet answer the lava-stone floor buttons (<see cref="StoneButton"/>): the caps
    /// have no collider, so a foot sinks into the viscous stone, and where it goes in a molten collar glows
    /// round it in the seam's colour. Heat climbs into the shoe and the foot's outline brightens.
    ///   touch: collar + ripple + a soft sizzle
    ///   standing, not pressed (too light): the heat flickers weakly
    ///   pressed: flare to the active colour, sparks (and light cracks for Heavy Sink / Huge Soar), embers drift up
    ///   step off: a glowing footprint stays and cools, the shoe cools from the button colour to ember red
    /// Each foot tests on its own, so walking across lights left and right in turn. Glow goes through the
    /// foot's own material copies and a property block on its outline: no lights, works in split screen.
    /// KidArt adds this at runtime; KidBuilder also puts it on the prefabs.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(KidArt))]
    public sealed class FootGlow : MonoBehaviour
    {
        [Tooltip("Emission on the sole at full heat.")]
        public float soleGlow = 1.0f;
        [Tooltip("Emission on the shoe upper at full heat (the heat climbing up).")]
        public float shoeGlow = 0.32f;
        [Tooltip("How far the shoe's own colour turns toward the glow at full heat (emission alone just washes white out).")]
        [Range(0f, 1f)] public float shoeTint = 0.55f;
        [Tooltip("How much brighter the foot outline gets at full heat.")]
        public float outlineBoost = 0.4f;
        [Tooltip("Seconds for a foot to cool down after stepping off.")]
        public float coolTime = 1.5f;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int BaseId = Shader.PropertyToID("_BaseColor");
        static readonly Color Ember = new Color(0.85f, 0.2f, 0.04f);

        sealed class Foot
        {
            public bool left;
            public Transform bone;
            public MeshRenderer body;
            public Renderer outline;
            public Bounds meshBounds;
            public Material sole, shoe;
            public Color shoeBase = Color.white;
            public float heat, flicker, touchCool, emberTimer;
            public Color color = Ember;
            public StoneButton on;
            public StoneButton.Mark collar;
            public bool wasPressed, cold = true;
        }

        KidArt art;
        KidAnimator anim;
        PlayerAbility ability;
        Foot[] feet;
        MaterialPropertyBlock block;
        float pressCool;

        void Awake() => Setup();

        void Setup()
        {
            if (feet != null) return;
            art = GetComponent<KidArt>();
            anim = GetComponent<KidAnimator>();
            ability = GetComponentInParent<PlayerAbility>();
            block = new MaterialPropertyBlock();
            feet = new[] { MakeFoot(art.footL, true), MakeFoot(art.footR, false) };
        }

        Foot MakeFoot(Transform bone, bool left)
        {
            var f = new Foot { left = left, bone = bone };
            if (!bone) return f;
            f.body = bone.GetComponent<MeshRenderer>();
            var ol = bone.Find("Outline");
            f.outline = ol ? ol.GetComponent<Renderer>() : null;
            var mf = bone.GetComponent<MeshFilter>();
            f.meshBounds = mf && mf.sharedMesh ? mf.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one * 0.2f);
            if (!f.body) return f;
            // own copies of the sole and shoe materials, with emission switched on (the shared ones are used by the
            // chest / hat too, and have no emission)
            var mats = f.body.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (!m) continue;
                bool isSole = m.name.Contains("Sole"), isShoe = m.name.Contains("White");
                if (!isSole && !isShoe) continue;
                var copy = new Material(m) { name = m.name + " (hot)", hideFlags = HideFlags.DontSave };
                copy.EnableKeyword("_EMISSION");
                copy.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                copy.SetColor(EmissionId, Color.black);
                mats[i] = copy;
                if (isSole) f.sole = copy;
                else { f.shoe = copy; f.shoeBase = copy.HasProperty(BaseId) ? copy.GetColor(BaseId) : copy.color; }
            }
            f.body.sharedMaterials = mats;
            return f;
        }

        void OnEnable()
        {
            Setup();
            if (anim) anim.Footstep += OnFootstep;
        }

        void OnDisable()
        {
            if (anim) anim.Footstep -= OnFootstep;
            if (feet == null) return;
            foreach (var f in feet)
            {
                if (f.on && f.collar != null) f.on.ReleasePrint(f.collar);
                f.on = null; f.collar = null; f.heat = 0f; f.wasPressed = false;
                Paint(f);
                f.cold = true;
            }
        }

        void OnDestroy()
        {
            if (feet == null) return;
            foreach (var f in feet)
                foreach (var m in new[] { f.sole, f.shoe })
                    if (m) { if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); }
        }

        /// <summary>1.3 for Heavy Sink / Huge Soar, 0.7 for Light Sink / Tiny Soar.</summary>
        float Power => Tier == 2 ? 1.3f : Tier == 0 ? 0.7f : 1f;
        bool Big => Tier == 2;
        bool Small => Tier == 0;
        /// <summary>0 Light Sink / Tiny Soar, 1 normal, 2 Heavy Sink / Huge Soar.</summary>
        int Tier => forcedTier >= 0 ? forcedTier : !ability ? 1 : ability.IsHeavy || ability.IsGiant ? 2 : ability.IsFeather || ability.IsTiny ? 0 : 1;
        int forcedTier = -1;

        /// <summary>Middle of the sole in world space, and the foot's size (width, length) in metres.</summary>
        void SoleOf(Foot f, out Vector3 sole, out Vector3 forward, out Vector2 size)
        {
            var b = f.meshBounds;
            var t = f.bone;
            sole = t.TransformPoint(new Vector3(b.center.x, b.min.y, b.center.z));
            forward = Vector3.ProjectOnPlane(t.forward, Vector3.up);
            if (forward.sqrMagnitude < 1e-4f) forward = transform.forward;
            Vector3 ls = t.lossyScale;
            size = new Vector2(b.size.x * Mathf.Abs(ls.x), b.size.z * Mathf.Abs(ls.z));
        }

        void LateUpdate()
        {
            if (feet == null || Time.timeScale == 0f) return;
            Tick(Time.deltaTime);
        }

        void Tick(float dt)
        {
            pressCool -= dt;
            bool anyPress = false;
            StoneButton pressedButton = null;
            foreach (var f in feet)
            {
                if (!f.bone || !f.body) continue;
                SoleOf(f, out var sole, out var fwd, out var size);
                var b = StoneButton.All.Count > 0 ? StoneButton.Under(sole) : null;
                f.touchCool -= dt;

                if (b != f.on)
                {
                    if (f.on && f.collar != null) f.on.ReleasePrint(f.collar);
                    f.collar = null;
                    if (b) Touch(f, b, sole, fwd, size);
                    f.on = b;
                    f.wasPressed = b && b.Pressed;
                }

                if (b)
                {
                    if (f.collar != null) b.HoldPrint(f.collar, sole, fwd);
                    bool pressed = b.Pressed;
                    if (pressed && !f.wasPressed) { anyPress = true; pressedButton = b; }
                    f.wasPressed = pressed;

                    float target;
                    if (pressed) target = 1f;
                    else if (b.Lit) target = 0.75f;                     // a used switch stays warm
                    else if (b.Busy)
                    {
                        // too light (or still sinking): the heat stutters, never settles
                        f.flicker += dt * 11f;
                        float n = Mathf.PerlinNoise(f.flicker, f.left ? 0.3f : 5.1f);
                        target = 0.22f + 0.38f * n * n;
                    }
                    else target = 0.5f;
                    target *= Power;
                    f.heat = Mathf.Lerp(f.heat, target, 1f - Mathf.Exp(-dt * (target > f.heat ? 9f : 5f)));
                    f.color = Color.Lerp(f.color, b.GlowColor, 1f - Mathf.Exp(-dt * 10f));

                    // embers drift up while a foot stands on a lit button
                    if (b.Lit)
                    {
                        f.emberTimer -= dt;
                        if (f.emberTimer <= 0f)
                        {
                            f.emberTimer = Random.Range(0.25f, 0.55f) / Power;
                            LavaSparks.Ember(sole + Random.insideUnitSphere * 0.06f + Vector3.up * 0.13f, b.GlowColor);
                        }
                    }
                }
                else
                {
                    f.heat = Mathf.MoveTowards(f.heat, 0f, dt / Mathf.Max(0.1f, coolTime));
                    f.color = Color.Lerp(f.color, Ember, 1f - Mathf.Exp(-dt * 2.2f));
                }
                Paint(f);
            }

            if (anyPress && pressCool <= 0f && Application.isPlaying)
            {
                pressCool = 0.5f;
                Press(pressedButton);
            }
        }

        void Touch(Foot f, StoneButton b, Vector3 sole, Vector3 fwd, Vector2 size)
        {
            f.collar = b.Print(sole, fwd, size, Power);
            if (!Application.isPlaying || f.touchCool > 0f) return;
            f.touchCool = 0.3f;
            b.Ripple(sole, 0.3f + 0.12f * Power, 0.9f);
            GameAudio.PlayAt("foot.sizzle", sole, Mathf.Lerp(0.7f, 1.1f, (Power - 0.7f) / 0.6f), Big ? 0.85f : Small ? 1.15f : 1f);
        }

        /// <summary>The button seats under this kid: sparks from every foot on it, cracks for the big ones.</summary>
        void Press(StoneButton b)
        {
            int count = Big ? 16 : Small ? 6 : 10;
            Vector3 mid = Vector3.zero; int n = 0;
            foreach (var f in feet)
            {
                if (f.on != b) continue;
                SoleOf(f, out var sole, out _, out _);
                LavaSparks.Burst(sole + Vector3.up * 0.06f, b.GlowColor, count / 2 + 1, Big ? 2.4f : 1.8f);
                b.Ripple(sole, 0.55f + 0.2f * Power, 1f);
                if (Big) b.Cracks(sole, 3, 1f);
                mid += sole; n++;
            }
            if (n > 0) GameAudio.PlayAt("foot.spark", mid / n, Big ? 1.1f : 0.85f, Big ? 0.85f : 1f);
        }

        /// <summary>Every footfall on a button presses a fresh print and kicks a couple of sparks.</summary>
        void OnFootstep(bool left, float strength)
        {
            if (feet == null) return;
            var f = feet[left ? 0 : 1];
            if (!f.on || !f.bone) return;
            SoleOf(f, out var sole, out var fwd, out var size);
            if (f.collar != null) f.on.ReleasePrint(f.collar);
            f.collar = f.on.Print(sole, fwd, size, Power);
            f.heat = Mathf.Max(f.heat, 0.55f * Power);
            if (Application.isPlaying)
            {
                LavaSparks.Burst(sole + Vector3.up * 0.05f, f.on.GlowColor, Big ? 4 : 2, 1.2f);
                if (f.touchCool <= 0f) { f.touchCool = 0.25f; GameAudio.PlayAt("foot.sizzle", sole, 0.6f * strength + 0.3f); }
            }
        }

        void Paint(Foot f)
        {
            if (f.heat < 0.002f)
            {
                if (f.cold) return;
                f.cold = true;
                f.heat = 0f;
            }
            else f.cold = false;
            float h = f.heat;
            Color c = f.color;
            if (f.sole) f.sole.SetColor(EmissionId, c * (h * soleGlow));
            if (f.shoe)
            {
                // heat climbs in slower than it hits the sole. Emission alone washes a white shoe out to white,
                // so the shoe's own colour takes on a deep tint of the glow too
                f.shoe.SetColor(EmissionId, c * (h * h * shoeGlow));
                Color tint = Color.Lerp(f.shoeBase, new Color(c.r * 0.75f, c.g * 0.75f, c.b * 0.75f), Mathf.Clamp01(h) * shoeTint);
                if (f.shoe.HasProperty(BaseId)) f.shoe.SetColor(BaseId, tint); else f.shoe.color = tint;
            }
            if (f.outline && art)
            {
                Color oc = art.OutlineColor;
                Color hot = Color.Lerp(oc, c, 0.35f) * (1f + outlineBoost);
                f.outline.GetPropertyBlock(block);
                block.SetColor(ColorId, Color.Lerp(oc, hot, Mathf.Clamp01(h)));
                f.outline.SetPropertyBlock(block);
            }
        }

        // ================================================================== previews (editor shots)

        /// <summary>
        /// Editor shots: feel the buttons for <paramref name="seconds"/> without play mode (heat, collars and
        /// prints settle as if the kid had stood there that long).
        /// </summary>
        public void Simulate(float seconds, float step = 1f / 30f)
        {
            Setup();
            for (float t = 0f; t < seconds; t += step)
            {
                Tick(step);
                foreach (var b in StoneButton.All) if (b) b.TickMarks(step);
                LavaSparks.Advance(step);
            }
        }

        /// <summary>Editor shots: what a press throws out (sparks, ripple, cracks), shown a moment after it.</summary>
        public void PreviewPress(StoneButton b, float after)
        {
            Setup();
            int count = Big ? 16 : 10;
            foreach (var f in feet)
            {
                if (f.on != b) continue;
                SoleOf(f, out var sole, out _, out _);
                LavaSparks.Burst(sole + Vector3.up * 0.06f, b.GlowColor, count / 2 + 1, Big ? 2.4f : 1.8f);
                b.Ripple(sole, 0.55f + 0.2f * Power, 1f);
                if (Big) b.Cracks(sole, 3, 1f);
            }
            LavaSparks.Advance(after);
            b.TickMarks(after);
        }

        /// <summary>Editor shots: pretend to be at a power tier (0 light / tiny, 1 normal, 2 heavy / huge); -1 reads the player again.</summary>
        public void PreviewTier(int tier) => forcedTier = tier;
    }
}
