using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace SkyIsle
{
    /// <summary>Tide releases the sun seed and Ember turns the rail that leads it to the waygate.</summary>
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

        public bool Released { get; private set; }
        public bool GuideReady { get; private set; }
        public bool IsWaitingAtJunction { get; private set; }
        public bool IsRevealing { get; private set; }
        public bool IsOpen => exitTrigger.enabled;

        const float SeedRadius = 0.43f;
        const int LineSteps = 40;
        static readonly Color TideColor = new Color(0.28f, 0.78f, 1f);
        static readonly Color SunColor = new Color(1f, 0.69f, 0.28f);

        Vector3 deckRest, topRest, seedOnDeck, surfaceScale;
        float baseLight;
        bool guideStarted;
        Material lightMaterial;
        LineRenderer tideRing, guideRing, ray, portalWave;

        void Awake()
        {
            deckRest = deck.localPosition;
            topRest = pressTop.localPosition;
            seedOnDeck = deck.InverseTransformPoint(seed.position);
            surfaceScale = portalSurface.localScale;
            baseLight = portalLight.intensity;

            lightMaterial = new Material(lightShader);
            tideRing = MakeLine("Tide release marker");
            guideRing = MakeLine("Ember rail marker");
            ray = MakeLine("Sun seed light");
            portalWave = MakeLine("Waygate corona");
            DrawMarkers();
        }

        void Update()
        {
            if (Time.deltaTime == 0f || IsOpen) return;
            if (passage && (!passage.TideAcross || !passage.EmberAcross)) return;
            if (!Released && tidePad.Any(IsTide))
            {
                Released = true;
                DrawMarkers();
                StartCoroutine(SendSeed());
            }
            if (!guideStarted && emberPad.Any(IsEmber))
            {
                guideStarted = true;
                DrawMarkers();
                StartCoroutine(TurnGuide());
            }
        }

        static bool IsTide(PlayerAbility player) => player.kind == AbilityKind.Weight;
        static bool IsEmber(PlayerAbility player) => player.kind == AbilityKind.Height;

        void DrawMarkers()
        {
            DrawRing(tideRing, tidePad.transform.position + Vector3.up * 0.25f, Vector3.right, Vector3.forward,
                0.98f, 0.078f, Tint(TideColor, Released ? 0.36f : 0.88f));
            DrawRing(guideRing, emberPad.transform.position + Vector3.up * 0.11f, Vector3.right, Vector3.forward,
                0.95f, 0.095f, Tint(SunColor, guideStarted ? 0.36f : 0.9f));
        }

        IEnumerator TurnGuide()
        {
            var hud = GameHUD.Instance;
            if (hud)
            {
                hud.PlayClick();
                if (!Released) hud.ShowHint("The rail is ready. Tide, walk to the blue release.", 5f);
            }
            Quaternion from = guide.localRotation;
            const float duration = 0.46f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                guide.localRotation = Quaternion.Slerp(from, guideExit, Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
            guide.localRotation = guideExit;
            GuideReady = true;
        }

        IEnumerator SendSeed()
        {
            if (pull) AudioSource.PlayClipAtPoint(pull, deck.position, 0.6f);
            const float lowerTime = 0.7f;
            for (float t = 0f; t < lowerTime; t += Time.deltaTime)
            {
                LowerCradle(Mathf.SmoothStep(0f, 1f, t / lowerTime));
                yield return null;
            }
            LowerCradle(1f);

            yield return RollTo(transform.TransformPoint(railHead), 0.44f, 0.17f);
            yield return RollTo(transform.TransformPoint(junction), 1.25f);
            if (!GuideReady)
            {
                IsWaitingAtJunction = true;
                if (GameHUD.Instance) GameHUD.Instance.ShowHint("The sun seed can wait here. Ember, walk to the amber rail.", 6f);
                while (!GuideReady) yield return null;
                IsWaitingAtJunction = false;
            }
            yield return RollTo(transform.TransformPoint(socket), 0.85f);
            yield return Reveal();
        }

        void LowerCradle(float progress)
        {
            deck.localPosition = deckRest - Vector3.up * (progress * deckTravel);
            pressTop.localPosition = topRest - Vector3.up * (0.1f * progress);
            seed.position = deck.TransformPoint(seedOnDeck);
            for (int i = 0; i < ropes.Length; i++)
            {
                Vector3 top = transform.TransformPoint(ropeTops[i]);
                Vector3 eye = deck.TransformPoint(ropeDeckEyes[i]);
                Vector3 offset = top - eye;
                ropes[i].SetPositionAndRotation((top + eye) * 0.5f, Quaternion.FromToRotation(Vector3.up, offset));
                ropes[i].localScale = new Vector3(0.05f, offset.magnitude * 0.5f, 0.05f);
            }
        }

        IEnumerator RollTo(Vector3 target, float duration, float hop = 0f)
        {
            Vector3 from = seed.position;
            Vector3 direction = Vector3.ProjectOnPlane(target - from, Vector3.up);
            Vector3 axle = Vector3.Cross(Vector3.up, direction).normalized;
            float rotation = direction.magnitude * Mathf.Rad2Deg / SeedRadius;
            Quaternion start = seed.rotation;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0f, 1f, t / duration);
                Vector3 point = Vector3.Lerp(from, target, progress) + Vector3.up * (hop * Mathf.Sin(Mathf.PI * progress));
                seed.SetPositionAndRotation(point, Quaternion.AngleAxis(rotation * progress, axle) * start);
                yield return null;
            }
            seed.SetPositionAndRotation(target, Quaternion.AngleAxis(rotation, axle) * start);
        }

        IEnumerator Reveal()
        {
            IsRevealing = true;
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
            if (ignition) AudioSource.PlayClipAtPoint(ignition, atGate, 0.85f);
            if (hud) hud.PlayPickup();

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
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }

        static void DrawRing(LineRenderer line, Vector3 at, Vector3 right, Vector3 up, float radius, float width, Color color)
        {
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
            line.startColor = line.endColor = color;
            line.startWidth = line.endWidth = width;
            line.enabled = true;
        }

        void OnDestroy()
        {
            if (lightMaterial) Destroy(lightMaterial);
        }
    }
}
