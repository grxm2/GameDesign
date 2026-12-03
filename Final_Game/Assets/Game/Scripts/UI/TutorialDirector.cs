using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>
    /// Runs the playable Training Isle. Each lesson shows a card (who, title, what to press), points
    /// at the goal with a tall beam of light and a bobbing arrow, watches the players until the goal
    /// is met, then celebrates (toast, sparkle burst, chime) and moves on. The last lesson ends when
    /// both kids step into the waygate together.
    /// </summary>
    public sealed class TutorialDirector : MonoBehaviour
    {
        public enum Who { Both, Soar, Sink }
        public enum Goal { PlayersIn, PowersTried, SensorOn, ObjectOn, Portal, ObjectOff }

        [System.Serializable]
        public class Lesson
        {
            public string title;
            [TextArea] public string body;
            public Who who;
            public Goal goal;
            [Tooltip("Box zones (scale = size) Soar / Sink must stand in. Leave empty if not needed.")]
            public Transform soarZone, sinkZone;
            public PuzzleSensor sensor;
            public GameObject target;
            [Tooltip("Where the beams of light point.")]
            public Transform beaconA, beaconB;
        }

        public Lesson[] lessons;

        [Header("Card")]
        public CanvasGroup card;
        public RectTransform cardRect;
        public Text stepLabel, titleLabel, bodyLabel;
        public Image portraitArt, portraitRing;
        public Image[] dots;
        public Sprite soarArt, sinkArt, bothArt;
        public Color soarColor = new Color(0.95f, 0.65f, 0.35f), sinkColor = new Color(0.95f, 0.83f, 0.24f), bothColor = new Color(0.77f, 0.56f, 0.9f);
        public Color dotTodo = new Color(0.91f, 0.87f, 0.95f), dotDone = new Color(0.62f, 0.85f, 0.43f);

        [Header("Celebration")]
        public RectTransform toast;
        public Text toastLabel;
        public Material sparkleMaterial;

        [Header("Beacons")]
        public Shader lightShader;

        int index = -1;
        float cardTime, toastTime = 99f, nextDelay = -1f;
        bool soarTried, sinkTried, finished;
        int soarStart = 1, sinkStart = 1;
        Beacon a, b;
        GameHUD hud;
        static readonly string[] Cheers = { "Nice!", "Great job!", "You got it!", "Awesome!", "Teamwork!" };

        void Start()
        {
            hud = GameHUD.Instance;
            Material m = GlowLines.MakeMaterial(lightShader);
            a = new Beacon(transform, m, "Beacon A");
            b = new Beacon(transform, m, "Beacon B");
            if (toast) toast.gameObject.SetActive(false);
            Begin(0);
        }

        PlayerAbility Soar => hud && hud.Coop ? hud.Coop.Height : null;
        PlayerAbility Sink => hud && hud.Coop ? hud.Coop.Weight : null;

        void Begin(int i)
        {
            index = i;
            if (index >= lessons.Length) { finished = true; a.Hide(); b.Hide(); return; }
            var l = lessons[index];
            if (l.goal == Goal.PowersTried)
            {
                soarTried = sinkTried = false;
                if (Soar) soarStart = Soar.level;
                if (Sink) sinkStart = Sink.level;
            }
            Color c = Colour(l.who);
            if (stepLabel) stepLabel.text = $"TRAINING  ·  {index + 1} / {lessons.Length}";
            if (titleLabel) titleLabel.text = l.title;
            if (bodyLabel) bodyLabel.text = l.body;
            if (portraitArt) portraitArt.sprite = l.who == Who.Soar ? soarArt : l.who == Who.Sink ? sinkArt : bothArt;
            if (portraitRing) portraitRing.color = c;
            for (int d = 0; d < dots.Length; d++)
                if (dots[d]) dots[d].color = d < index ? dotDone : d == index ? c : dotTodo;
            Color world = l.who == Who.Sink ? sinkBeacon : c;
            Color ca = l.beaconB && l.who == Who.Both ? soarColor : world;
            Color cb = l.who == Who.Both ? sinkBeacon : world;
            a.Point(l.beaconA, ca);
            b.Point(l.beaconB, cb);
            cardTime = 0f;
        }

        public int Current => index;
        public bool Finished => finished;
        [Tooltip("Beam colour over Sink's goals (the in-world role colour).")]
        public Color sinkBeacon = new Color(0.44f, 0.85f, 0.94f);

        /// <summary>Debug / capture helpers.</summary>
        public void DebugGoTo(int i) { finished = false; nextDelay = -1f; Begin(Mathf.Clamp(i, 0, lessons.Length - 1)); }
        public void DebugCheer() { Toast(Cheers[0]); if (index >= 0 && index < lessons.Length) Burst(lessons[index]); }

                Color Colour(Who w) => w == Who.Soar ? soarColor : w == Who.Sink ? sinkColor : bothColor;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            AnimateCard(dt);
            AnimateToast(dt);
            if (Time.timeScale > 0f) { a.Tick(Time.time); b.Tick(Time.time); }
            if (finished || index < 0 || index >= lessons.Length) return;

            if (nextDelay >= 0f)
            {
                nextDelay -= dt;
                if (nextDelay < 0f) Begin(index + 1);
                return;
            }
            if (Met(lessons[index])) Complete();
        }

        bool Met(Lesson l)
        {
            switch (l.goal)
            {
                case Goal.PlayersIn:
                    bool okA = !l.soarZone || (Soar && Inside(l.soarZone, Soar.transform.position));
                    bool okB = !l.sinkZone || (Sink && Inside(l.sinkZone, Sink.transform.position));
                    return okA && okB;
                case Goal.PowersTried:
                    if (Soar && Soar.level != soarStart) soarTried = true;
                    if (Sink && Sink.level != sinkStart) sinkTried = true;
                    return soarTried && sinkTried;
                case Goal.SensorOn: return l.sensor && l.sensor.Active;
                case Goal.ObjectOn: return l.target && l.target.activeInHierarchy;
                case Goal.ObjectOff: return l.target && !l.target.activeInHierarchy;
                case Goal.Portal: return hud && hud.IsCompleted;
            }
            return false;
        }

        static bool Inside(Transform zone, Vector3 world)
        {
            Vector3 p = zone.InverseTransformPoint(world);
            return Mathf.Abs(p.x) <= 0.5f && Mathf.Abs(p.y) <= 0.5f && Mathf.Abs(p.z) <= 0.5f;
        }

        void Complete()
        {
            var l = lessons[index];
            if (dots.Length > index && dots[index]) dots[index].color = dotDone;
            if (l.goal != Goal.Portal)
            {
                if (hud) hud.PlayPickup();
                Toast(Cheers[index % Cheers.Length]);
                Burst(l);
            }
            a.Hide(); b.Hide();
            nextDelay = l.goal == Goal.Portal ? 0f : 1.3f;
        }

        // ------------------------------------------------------------------ card and toast
        void AnimateCard(float dt)
        {
            if (!cardRect) return;
            cardTime += dt;
            float u = Mathf.Clamp01(cardTime / 0.45f);
            float pop = 1f + Mathf.Sin(u * Mathf.PI) * 0.05f * (1f - u * 0.4f);
            float slide = (1f - EaseOut(u)) * -40f;
            cardRect.localScale = new Vector3(pop, pop, 1f);
            cardRect.anchoredPosition = new Vector2(cardBase.x + slide, cardBase.y);
            if (card) card.alpha = finished ? Mathf.MoveTowards(card.alpha, 0f, dt * 2f) : Mathf.Clamp01(u * 2.5f);
            if (portraitRing) portraitRing.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(Time.unscaledTime * 1.6f) * 4f);
        }

        Vector2 cardBase;
        void Awake() { if (cardRect) cardBase = cardRect.anchoredPosition; }

        void Toast(string text)
        {
            if (!toast) return;
            if (toastLabel) toastLabel.text = text;
            toast.gameObject.SetActive(true);
            toastTime = 0f;
        }

        void AnimateToast(float dt)
        {
            if (!toast || !toast.gameObject.activeSelf) return;
            toastTime += dt;
            float t = toastTime;
            float s = t < 0.3f ? Mathf.LerpUnclamped(0.3f, 1f, BackOut(t / 0.3f)) : 1f;
            float alpha = t < 0.15f ? t / 0.15f : t > 1.1f ? 1f - (t - 1.1f) / 0.35f : 1f;
            toast.localScale = Vector3.one * s;
            toast.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 7f) * 3f * Mathf.Clamp01(1f - t));
            var g = toast.GetComponent<CanvasGroup>();
            if (g) g.alpha = Mathf.Clamp01(alpha);
            if (t > 1.45f) toast.gameObject.SetActive(false);
        }

        static float EaseOut(float u) => 1f - (1f - u) * (1f - u) * (1f - u);
        static float BackOut(float u) { float c = 1.9f; u -= 1f; return u * u * ((c + 1f) * u + c) + 1f; }

        void Burst(Lesson l)
        {
            if (!sparkleMaterial) return;
            Vector3 at = l.who == Who.Sink && Sink ? Sink.transform.position : Soar ? Soar.transform.position : transform.position;
            if (l.who == Who.Both && Sink) Spawn(Sink.transform.position + Vector3.up);
            Spawn(at + Vector3.up);
        }

        void Spawn(Vector3 at)
        {
            var go = new GameObject("Lesson sparkles");
            go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.5f; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0.9f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.5f), new Color(0.85f, 0.65f, 1f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 34) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 0.4f;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = sparkleMaterial;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
            Destroy(go, 2.5f);
        }

        // ------------------------------------------------------------------ beacon
        /// <summary>A tall beam of light, a pulsing ring on the ground and a bobbing arrow over a goal.</summary>
        sealed class Beacon
        {
            readonly Transform root, arrow;
            readonly LineRenderer beam, ring, ring2, arrowLine;
            Transform target;
            Color color;
            Vector3 pos;
            bool shown;
            float alpha;

            public Beacon(Transform parent, Material m, string name)
            {
                root = new GameObject(name).transform;
                root.SetParent(parent, false);
                beam = GlowLines.Make(root, "Beam", m, 2);
                ring = GlowLines.Make(root, "Ring", m);
                ring2 = GlowLines.Make(root, "Ring wave", m);
                arrow = new GameObject("Arrow").transform;
                arrow.SetParent(root, false);
                arrowLine = GlowLines.Make(arrow, "Chevron", m, 5);
                arrowLine.useWorldSpace = false;
                arrowLine.numCornerVertices = 4;
                arrowLine.alignment = LineAlignment.View;
            }

            public void Point(Transform t, Color c)
            {
                target = t; color = c;
                shown = t;
                if (t) pos = t.position;
            }

            public void Hide() => shown = false;

            public void Tick(float time)
            {
                alpha = Mathf.MoveTowards(alpha, shown ? 1f : 0f, Time.deltaTime * 2.5f);
                if (target && shown) pos = Vector3.Lerp(pos, target.position, 1f - Mathf.Exp(-Time.deltaTime * 6f));
                bool on = alpha > 0.01f;
                beam.enabled = ring.enabled = ring2.enabled = arrowLine.enabled = on;
                if (!on) return;

                Vector3 ground = pos + Vector3.up * 0.06f;
                GlowLines.Segment(beam, ground, ground + Vector3.up * 9f, 2);
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(color, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0.55f * alpha, 0f), new GradientAlphaKey(0f, 1f) });
                beam.colorGradient = g;
                beam.widthMultiplier = 0.7f + 0.08f * Mathf.Sin(time * 3f);

                float pulse = 0.5f + 0.5f * Mathf.Sin(time * 3.2f);
                GlowLines.Ring(ring, ground, Vector3.right, Vector3.forward, 1.05f + 0.08f * pulse, new Color(color.r, color.g, color.b, 0.9f * alpha), 0.09f);
                float w = Mathf.Repeat(time * 0.7f, 1f);
                GlowLines.Ring(ring2, ground, Vector3.right, Vector3.forward, 0.6f + 1.4f * w, new Color(color.r, color.g, color.b, 0.6f * alpha * (1f - w)), 0.06f);

                // chevron arrow pointing down, bobbing and turning to face the camera
                arrow.position = ground + Vector3.up * (3.1f + 0.35f * Mathf.Sin(time * 2.6f));
                var cam = Camera.main;
                if (cam) arrow.rotation = Quaternion.LookRotation(arrow.position - cam.transform.position, Vector3.up);
                arrowLine.positionCount = 3;
                arrowLine.SetPosition(0, new Vector3(-0.55f, 0.45f, 0));
                arrowLine.SetPosition(1, new Vector3(0f, -0.1f, 0));
                arrowLine.SetPosition(2, new Vector3(0.55f, 0.45f, 0));
                GlowLines.Solid(arrowLine, new Color(Mathf.Lerp(color.r, 1f, 0.35f), Mathf.Lerp(color.g, 1f, 0.35f), Mathf.Lerp(color.b, 1f, 0.35f), alpha), 0.24f);
            }
        }
    }
}
