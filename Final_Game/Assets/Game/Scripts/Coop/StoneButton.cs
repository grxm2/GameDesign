using System.Collections.Generic;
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
        /// <summary>Someone stands on it but it is not down (too light, or still sinking).</summary>
        public bool Busy => busy;
        /// <summary>Glowing its active colour (pressed, or a latched switch that was used).</summary>
        public bool Lit => pressed || (latch && used);
        /// <summary>The seam colour right now (fades between idle and active).</summary>
        public Color GlowColor => color;

        // ================================================================== feet on the stone (FootGlow)

        /// <summary>Every enabled button, so a kid's feet can find the one they stand in.</summary>
        public static readonly List<StoneButton> All = new List<StoneButton>();
        /// <summary>Cap radius per size in the button's own space (FloorButtonKit builds the caps from these).</summary>
        public static readonly float[] CapRadius = { 0.42f, 0.70f, 0.88f };
        /// <summary>Cap top above the button root when idle (rim 0.04 + travel 0.08), in the mover's space.</summary>
        public const float CapTop = 0.12f;

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); ClearMarks(); }

        /// <summary>
        /// The button whose cap a sole point is in or on (the caps have no collider: a kid's feet sink into the
        /// viscous stone). Null when the point is outside every cap or well above / below it.
        /// </summary>
        public static StoneButton Under(Vector3 sole)
        {
            for (int i = 0; i < All.Count; i++)
            {
                var b = All[i];
                if (!b) continue;
                Vector3 l = b.transform.InverseTransformPoint(sole);
                float r = CapRadius[Mathf.Clamp(b.size, 0, 2)] * 1.04f;
                if (l.x * l.x + l.z * l.z > r * r) continue;
                float top = (b.cap ? b.cap.localPosition.y : 0f) + CapTop;
                float dy = l.y - top;
                if (dy > -0.4f && dy < 0.2f) return b;
            }
            return null;
        }

        /// <summary>A glowing mark on the cap: a molten collar round a foot, its fading print, a ripple or a light crack.</summary>
        public sealed class Mark
        {
            internal int kind;               // 0 print / collar, 1 ripple, 2 crack
            internal Renderer quad;
            internal LineRenderer line;
            internal float age, life, strength, size;
            internal bool held;
            internal Vector3[] path;
            public bool Alive => kind >= 0 && (quad ? quad.enabled : line && line.enabled);
        }

        const int MaxPrints = 8;
        static Material markMat, lineMat;
        static Texture2D printTex;
        static Mesh quadMesh;
        readonly List<Mark> marks = new List<Mark>();
        MaterialPropertyBlock markBlock;

        static void EnsureMarkAssets()
        {
            if (!markMat)
            {
                var sh = Shader.Find("Sprites/Default");
                markMat = new Material(sh) { name = "StoneButton marks", hideFlags = HideFlags.DontSave };
                markMat.mainTexture = PrintTexture();
                lineMat = new Material(sh) { name = "StoneButton lines", hideFlags = HideFlags.DontSave };
                lineMat.color = new Color(1.35f, 1.35f, 1.35f, 1f);   // a little HDR so the lines bloom softly
            }
            if (!quadMesh)
            {
                quadMesh = new Mesh { name = "StoneButton mark quad", hideFlags = HideFlags.DontSave };
                quadMesh.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(-0.5f, 0, 0.5f) };
                quadMesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
                quadMesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                quadMesh.RecalculateNormals();
                quadMesh.RecalculateBounds();
            }
        }

        /// <summary>A soft rounded rectangle: a bright molten rim round a dimmer middle (where the shoe is).</summary>
        static Texture2D PrintTexture()
        {
            if (printTex) return printTex;
            const int w = 48, h = 64;
            printTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "StoneButton print", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // rounded box distance in a 0..1 square, box half size 0.36, corner 0.14
                    float u = (x + 0.5f) / w - 0.5f, v = (y + 0.5f) / h - 0.5f;
                    float qx = Mathf.Abs(u) - 0.36f + 0.14f, qy = Mathf.Abs(v) - 0.38f + 0.14f;
                    float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - 0.14f;
                    float rim = Mathf.Exp(-(d * d) / (2f * 0.035f * 0.035f));          // bright band on the edge
                    float fill = d < 0f ? 0.3f : 0f;                                   // dim molten middle
                    float halo = d > 0f ? Mathf.Exp(-d / 0.05f) * 0.45f : 0f;           // soft heat outside
                    float a = Mathf.Clamp01(Mathf.Max(rim, fill) + halo * (1f - rim));
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            printTex.SetPixels32(px);
            printTex.Apply(false, false);
            return printTex;
        }

        /// <summary>Marks live under the cap's mover, so they sink with the stone (the mover rests at the root's origin).</summary>
        Transform MarkSpace => cap ? cap : transform;
        const float MarkY = CapTop + 0.006f;

        /// <summary>
        /// Starts a molten collar round a foot (held: it follows the foot until <see cref="ReleasePrint"/>, then
        /// stays as a glowing footprint that cools). size = foot width / length in metres.
        /// </summary>
        public Mark Print(Vector3 sole, Vector3 forward, Vector2 size, float strength)
        {
            EnsureMarkAssets();
            int prints = 0; Mark oldest = null;
            foreach (var m in marks)
                if (m.kind == 0 && m.quad && m.quad.enabled)
                {
                    prints++;
                    if (!m.held && (oldest == null || m.age / m.life > oldest.age / oldest.life)) oldest = m;
                }
            Mark mark = null;
            if (prints >= MaxPrints && oldest != null) mark = oldest;
            if (mark == null) foreach (var m in marks) if (m.kind == 0 && m.quad && !m.quad.enabled) { mark = m; break; }
            if (mark == null)
            {
                var go = new GameObject("FootPrint") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(MarkSpace, false);
                go.AddComponent<MeshFilter>().sharedMesh = quadMesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = markMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                mark = new Mark { kind = 0, quad = r };
                marks.Add(mark);
            }
            mark.age = 0f; mark.life = 2.6f; mark.held = true; mark.strength = strength;
            var t = mark.quad.transform;
            t.localScale = new Vector3(size.x * 1.45f, 1f, size.y * 1.3f);
            mark.quad.enabled = true;
            HoldPrint(mark, sole, forward);
            return mark;
        }

        /// <summary>Moves a held collar with its foot.</summary>
        public void HoldPrint(Mark mark, Vector3 sole, Vector3 forward)
        {
            if (mark == null || !mark.quad) return;
            var space = MarkSpace;
            Vector3 l = space.InverseTransformPoint(sole);
            Vector3 f = space.InverseTransformDirection(forward); f.y = 0f;
            var t = mark.quad.transform;
            t.localPosition = new Vector3(l.x, MarkY, l.z);
            if (f.sqrMagnitude > 1e-4f) t.localRotation = Quaternion.LookRotation(f.normalized, Vector3.up);
        }

        /// <summary>The foot left: the collar stays where it was as a footprint and cools down.</summary>
        public void ReleasePrint(Mark mark)
        {
            if (mark == null) return;
            mark.held = false;
            mark.age = 0f;
        }

        /// <summary>A ring of light running out across the cap from a foot.</summary>
        public void Ripple(Vector3 at, float radius, float strength)
        {
            var m = Line(1, 2);
            m.life = 0.6f; m.size = radius; m.strength = strength;
            Vector3 l = MarkSpace.InverseTransformPoint(at);
            m.path = new[] { new Vector3(l.x, MarkY + 0.002f, l.z) };
            TickMark(m, 0f);
        }

        /// <summary>Heavy feet: jagged cracks of light run from the foot out toward the cap's edge.</summary>
        public void Cracks(Vector3 at, int count, float strength)
        {
            Vector3 l = MarkSpace.InverseTransformPoint(at);
            Vector2 c = new Vector2(l.x, l.z);
            float capR = CapRadius[Mathf.Clamp(size, 0, 2)] * 0.93f;
            float a0 = Random.value * Mathf.PI * 2f;
            for (int k = 0; k < count; k++)
            {
                const int pts = 6;
                var path = new Vector3[pts];
                float a = a0 + k * Mathf.PI * 2f / count + Random.Range(-0.35f, 0.35f);
                float len = Random.Range(0.3f, 0.55f) * (0.6f + 0.4f * capR);
                Vector2 p = c;
                for (int i = 0; i < pts; i++)
                {
                    path[i] = new Vector3(p.x, MarkY + 0.003f, p.y);
                    a += Random.Range(-0.6f, 0.6f);
                    Vector2 next = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (len / (pts - 1));
                    if (next.magnitude > capR) next = next.normalized * capR;   // stay on the cap
                    p = next;
                }
                var m = Line(2, pts);
                m.path = path; m.life = 1.7f; m.strength = strength;
                TickMark(m, 0f);
            }
        }

        Mark Line(int kind, int points)
        {
            EnsureMarkAssets();
            Mark mark = null;
            foreach (var m in marks) if (m.kind == kind && m.line && !m.line.enabled) { mark = m; break; }
            if (mark == null)
            {
                var line = GlowLines.Make(MarkSpace, kind == 1 ? "FootRipple" : "FootCrack", lineMat, points);
                line.gameObject.hideFlags = HideFlags.DontSave;
                line.useWorldSpace = false;
                line.numCornerVertices = 0;
                mark = new Mark { kind = kind, line = line };
                marks.Add(mark);
            }
            mark.age = 0f; mark.held = false;
            mark.line.enabled = true;
            return mark;
        }

        /// <summary>Ages every mark by dt (Update does this; previews call it by hand).</summary>
        public void TickMarks(float dt)
        {
            for (int i = 0; i < marks.Count; i++) TickMark(marks[i], dt);
        }

        void TickMark(Mark m, float dt)
        {
            if (m.kind == 0)
            {
                if (!m.quad || !m.quad.enabled) return;
                if (!m.held) m.age += dt;
                float u = m.held ? 0f : Mathf.Clamp01(m.age / m.life);
                if (u >= 1f) { m.quad.enabled = false; return; }
                // held: molten collar in the seam's colour; released: cools toward a dark ember and fades
                float cool = Mathf.SmoothStep(0f, 1f, u);
                Color c = Color.Lerp(color, CooledEmber, cool * 0.85f);
                float k = (m.held ? 1.05f : 0.8f) * m.strength * (1f - cool) * (1f - cool * 0.3f);
                if (markBlock == null) markBlock = new MaterialPropertyBlock();
                m.quad.GetPropertyBlock(markBlock);
                markBlock.SetColor("_Color", new Color(c.r * k, c.g * k, c.b * k, Mathf.Clamp01(0.95f * (1f - u))));
                m.quad.SetPropertyBlock(markBlock);
                return;
            }
            if (!m.line || !m.line.enabled) return;
            m.age += dt;
            float t = Mathf.Clamp01(m.age / m.life);
            if (t >= 1f) { m.line.enabled = false; return; }
            if (m.kind == 1)
            {
                var c0 = m.path[0];
                float ease = 1f - (1f - t) * (1f - t);
                float r = Mathf.Lerp(0.08f, m.size, ease);
                GlowLines.Ring(m.line, c0, Vector3.right, Vector3.forward, r, Fade(color, (1f - t) * 0.9f * m.strength), Mathf.Lerp(0.045f, 0.008f, t));
                m.line.enabled = true;
            }
            else
            {
                // the crack draws out fast, glows, then cools from the tips
                float grow = Mathf.Clamp01(m.age / 0.14f);
                int n = Mathf.Max(2, Mathf.CeilToInt(m.path.Length * grow));
                m.line.positionCount = n;
                for (int i = 0; i < n; i++) m.line.SetPosition(i, m.path[i]);
                float fade = t < 0.25f ? 1f : 1f - (t - 0.25f) / 0.75f;
                Color c = Color.Lerp(color, CooledEmber, Mathf.Clamp01((t - 0.3f) * 1.4f));
                GlowLines.Solid(m.line, Fade(c, fade * m.strength), Mathf.Lerp(0.05f, 0.016f, t));
                m.line.enabled = true;
            }
        }

        static readonly Color CooledEmber = new Color(0.85f, 0.2f, 0.04f);
        static Color Fade(Color c, float a) => new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), Mathf.Clamp01(a));

        void ClearMarks()
        {
            foreach (var m in marks)
            {
                if (m.quad) { if (Application.isPlaying) Destroy(m.quad.gameObject); else DestroyImmediate(m.quad.gameObject); }
                if (m.line) { if (Application.isPlaying) Destroy(m.line.gameObject); else DestroyImmediate(m.line.gameObject); }
            }
            marks.Clear();
        }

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
            if (marks.Count > 0) TickMarks(dt);
        }

        /// <summary>Editor previews / screenshots: show the idle or pressed glow without running Update.</summary>
        public void PreviewState(bool on, bool someoneOn = false)
        {
            if (block == null) block = new MaterialPropertyBlock();
            pressed = on;
            busy = someoneOn && !on;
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
