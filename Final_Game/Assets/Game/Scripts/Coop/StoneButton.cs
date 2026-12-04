using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Look and sound of a lava-stone floor button (built by FloorButtonKit). The light lives in the
    /// molten seam around the cap and in the inlay on top, never in a floating lamp: idle it breathes
    /// slowly, someone standing on it brightens it, pressed it flares and then glows steady.
    /// Driven either by a <see cref="WeightPlate"/> (weight plates) or, for course-script switches, by the
    /// cap's own movement (HitAndPlayAnimation moves it).
    /// </summary>
    public class StoneButton : MonoBehaviour
    {
        public WeightPlate plate;
        [Tooltip("The part that sinks (plate.pressTop, or the switch's animated Mover).")]
        public Transform cap;
        public float pressDepth = 0.08f;
        [Tooltip("0 small switch, 1 plate, 2 heavy plate: picks button.down.s/m/l etc.")]
        public int size = 1;
        [Tooltip("Switches whose effect is permanent stay lit once used.")]
        public bool latch;

        [Tooltip("Renderers with a glowing material slot (seam bed, inlay) and that slot's index.")]
        public Renderer[] glowRenderers;
        public int[] glowSlots;

        public Color idleColor = new Color(1f, 0.6f, 0.28f);
        public Color activeColor = new Color(0.55f, 1f, 0.6f);
        // kept low on purpose: noticeable, never eye-grabbing (above ~1 the green bloom washes out to white).
        // Constants, not scene data, so tuning them needs no stage rebuild.
        const float idleGlow = 0.7f, busyGlow = 1.0f, activeGlow = 0.9f, flareGlow = 1.0f;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly string[] Sizes = { "s", "m", "l" };

        MaterialPropertyBlock block;
        Vector3 capRest;
        float lastCapY, level, flare, phase;
        Color color;
        bool pressed, busy, used;

        public bool Pressed => pressed;

        void Start()
        {
            block = new MaterialPropertyBlock();
            if (cap) { capRest = cap.localPosition; lastCapY = capRest.y; }
            color = idleColor;
            level = idleGlow;
            phase = (transform.position.x * 0.37f + transform.position.z * 0.61f) % 6.28f;
            Apply();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bool nowPressed, nowBusy = false;
            if (plate)
            {
                nowPressed = plate.Active;
                nowBusy = !nowPressed && plate.Zone && plate.Zone.Occupants.Count > 0;
            }
            else
            {
                // course switch: follow the cap. Moving down from the top = press, moving up from deep = release.
                float y = cap ? cap.localPosition.y : 0f, dy = y - lastCapY;
                lastCapY = y;
                float depth = cap ? capRest.y - y : 0f;
                nowPressed = pressed;
                if (!pressed && dy < -0.0004f && depth < pressDepth * 0.5f) nowPressed = true;
                else if (pressed && dy > 0.0004f) nowPressed = false;
            }

            string sz = Sizes[Mathf.Clamp(size, 0, 2)];
            if (nowPressed != pressed)
            {
                pressed = nowPressed;
                if (pressed) { flare = 1f; used = true; }
                if (Application.isPlaying) GameAudio.PlayAt((pressed ? "button.down." : "button.up.") + sz, transform.position);
            }
            if (nowBusy && !busy && Application.isPlaying) GameAudio.PlayAt("button.nudge", transform.position);
            busy = nowBusy;

            bool lit = pressed || (latch && used);
            Color targetColor = lit ? activeColor : idleColor;
            float breathe = 0.82f + 0.18f * Mathf.Sin(Time.time * 1.3f + phase);
            float target = pressed ? activeGlow : lit ? activeGlow * 0.7f : busy ? busyGlow : idleGlow * breathe;
            color = Color.Lerp(color, targetColor, 1f - Mathf.Exp(-dt * 5f));
            level = Mathf.Lerp(level, target, 1f - Mathf.Exp(-dt * 4f));
            flare = Mathf.MoveTowards(flare, 0f, dt * 0.8f);      // slow ooze back down after the press
            Apply();
        }

        /// <summary>Editor previews / screenshots: show the idle or pressed glow without running Update.</summary>
        public void PreviewState(bool on)
        {
            if (block == null) block = new MaterialPropertyBlock();
            color = on ? activeColor : idleColor;
            level = on ? activeGlow : idleGlow;
            flare = 0f;
            Apply();
        }

        void Apply()
        {
            if (glowRenderers == null || block == null) return;
            Color e = color * (level + flare * flare * flareGlow);
            for (int i = 0; i < glowRenderers.Length; i++)
            {
                var r = glowRenderers[i];
                if (!r) continue;
                int slot = glowSlots != null && i < glowSlots.Length ? glowSlots[i] : 0;
                r.GetPropertyBlock(block, slot);
                block.SetColor(EmissionId, e);
                r.SetPropertyBlock(block, slot);
            }
        }
    }
}
