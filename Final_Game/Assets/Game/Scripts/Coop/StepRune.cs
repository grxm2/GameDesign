using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// The carved rune on the summit step. It breathes softly to catch the eye, wakes up when Ember
    /// comes near, and blazes when Ember is a Giant close enough to climb, so the hint reads by itself.
    /// </summary>
    public class StepRune : MonoBehaviour
    {
        public Renderer rune;
        public Light glowLight;
        public Color color = new Color(1f, 0.74f, 0.36f);
        public float nearRange = 6f;

        Material mat;
        PlayerAbility[] players;
        float level, lookTimer;

        void Start()
        {
            if (rune) { mat = rune.material; mat.EnableKeyword("_EMISSION"); }
        }

        void Update()
        {
            if ((lookTimer -= Time.deltaTime) <= 0f) { players = FindObjectsByType<PlayerAbility>(FindObjectsSortMode.None); lookTimer = 1f; }
            float target = 0f;
            if (players != null)
                foreach (var p in players)
                {
                    if (!p || p.kind != AbilityKind.Height) continue;
                    float d = Vector3.Distance(p.transform.position, transform.position);
                    if (d > nearRange) continue;
                    target = Mathf.Max(target, p.IsGiant ? 1f : 0.45f);
                }
            level = Mathf.MoveTowards(level, target, Time.deltaTime * 2.5f);

            float breathe = 0.5f + 0.5f * Mathf.Sin(Time.time * (2f + 3f * level));
            float k = Mathf.Lerp(0.35f + 0.3f * breathe, 1.6f + 0.5f * breathe, level);
            if (mat) mat.SetColor("_EmissionColor", color * k);
            if (glowLight) glowLight.intensity = level * (0.9f + 0.4f * breathe);
        }
    }
}
