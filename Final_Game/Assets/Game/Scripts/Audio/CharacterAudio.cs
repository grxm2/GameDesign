using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Footsteps (by surface), jump and landing sounds for one player. GameAudio adds it to every
    /// <see cref="TravelerMovement"/> when a scene loads, so no scene or builder changes are needed.
    /// Steps come from the TrailKeeper walk cycle, so they land exactly on the animated footfalls.
    /// Size / weight colour the sound: Tiny and Feather are lighter and higher, Giant and Heavy deeper.
    /// </summary>
    [DisallowMultipleComponent]
    public class CharacterAudio : MonoBehaviour
    {
        public enum Surface { Grass, Stone, Wood, Sand, Crystal }

        [Tooltip("Seconds in the air before a landing makes a sound (skips stair hops).")]
        public float minAirTime = 0.18f;
        [Tooltip("Upward speed that counts as a jump take-off (m/s).")]
        public float jumpSpeed = 1.8f;

        TrailKeeper rig;
        CanJump footing;
        PlayerAbility ability;
        Rigidbody body;
        bool wasGrounded = true;
        float lastJump = -1f;

        static readonly Dictionary<Collider, Surface?> NameCache = new Dictionary<Collider, Surface?>();
        static readonly RaycastHit[] Hits = new RaycastHit[8];

        /// <summary>Surface the player stands on (for debugging / other sounds).</summary>
        public Surface Current { get; private set; } = Surface.Grass;

        public static void AttachToPlayers()
        {
            foreach (var m in FindObjectsByType<TravelerMovement>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!m.GetComponent<CharacterAudio>()) m.gameObject.AddComponent<CharacterAudio>();
        }

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            footing = GetComponent<CanJump>();
            ability = GetComponent<PlayerAbility>();
            rig = GetComponentInChildren<TrailKeeper>(true);
        }

        void OnEnable()
        {
            if (!rig) return;
            rig.Footstep += OnFootstep;
            rig.Landed += OnLanded;
        }

        void OnDisable()
        {
            if (!rig) return;
            rig.Footstep -= OnFootstep;
            rig.Landed -= OnLanded;
        }

        void FixedUpdate()
        {
            if (!footing || !body) return;
            bool grounded = footing.TryGetGroundNormal(out _);
            // take-off: support lost while moving up fast (CanJump clears its supports when it jumps)
            if (wasGrounded && !grounded && body.linearVelocity.y > jumpSpeed && Time.time - lastJump > 0.25f)
            {
                lastJump = Time.time;
                Play("jump", 1f);
            }
            wasGrounded = grounded;
        }

        void OnFootstep(Transform foot, float strength)
        {
            if (Time.timeScale == 0f || GameFlow.CinematicPlaying) return;
            Current = Probe();
            Play(StepId(Current), Mathf.Lerp(0.55f, 1f, strength), foot ? foot.position : transform.position);
        }

        void OnLanded(float airTime)
        {
            if (airTime < minAirTime || Time.timeScale == 0f) return;
            float impact = Mathf.Clamp01(airTime / 0.8f);
            Current = Probe();
            Play("land", Mathf.Lerp(0.45f, 1f, impact));
            Play(StepId(Current), Mathf.Lerp(0.8f, 1.2f, impact)); // the ground answers too
        }

        static string StepId(Surface s)
        {
            switch (s)
            {
                case Surface.Stone: return "step.stone";
                case Surface.Wood: return "step.wood";
                case Surface.Sand: return "step.sand";
                case Surface.Crystal: return "step.crystal";
                default: return "step.grass";
            }
        }

        void Play(string id, float volume, Vector3? at = null)
        {
            // character size / weight: small & light = higher and softer, big & heavy = deeper and louder
            float pitch = 1f, loud = 1f;
            if (ability)
            {
                if (ability.IsTiny) { pitch = 1.3f; loud = 0.6f; }
                else if (ability.IsGiant) { pitch = 0.75f; loud = 1.35f; }
                else if (ability.IsFeather) { pitch = 1.15f; loud = 0.55f; }
                else if (ability.IsHeavy) { pitch = 0.78f; loud = 1.4f; }
                if (ability.kind == AbilityKind.Weight) pitch *= 0.96f; // Tide a hair lower than Ember
            }
            var src = GameAudio.PlayAt(id, at ?? transform.position, volume * loud);
            if (src) src.pitch *= pitch;
        }

        // ------------------------------------------------------------------ surface detection

        /// <summary>Surface under this player right now.</summary>
        public Surface ProbeSurface() => Probe();

        Surface Probe()
        {
            float scale = ability ? Mathf.Max(0.5f, ability.Scale) : 1f;
            Vector3 origin = transform.position + Vector3.up * 0.2f * scale;
            int n = Physics.RaycastNonAlloc(origin, Vector3.down, Hits, 1.6f * scale, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            RaycastHit best = default;
            float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var h = Hits[i];
                if (h.rigidbody == body || h.collider.transform.IsChildOf(transform)) continue;
                if (h.distance < bestDist) { bestDist = h.distance; best = h; }
            }
            return best.collider ? Classify(best) : Current;
        }

        static Surface Classify(RaycastHit hit)
        {
            var key = hit.collider;
            if (!NameCache.TryGetValue(key, out var byName))
            {
                byName = ByName(hit.collider.transform);
                NameCache[key] = byName;
            }
            return byName ?? ByColour(hit) ?? StageDefault();
        }

        /// <summary>Object names along the hierarchy decide most surfaces (builders name things clearly).</summary>
        public static Surface? ByName(Transform t)
        {
            for (int depth = 0; t && depth < 4; depth++, t = t.parent)
            {
                string n = t.name.ToLowerInvariant();
                if (Has(n, "light", "star", "shade", "moon", "glass", "crystal", "glyph", "segment")) return Surface.Crystal;
                if (Has(n, "plank", "deck", "wood", "log", "board", "rope", "vine", "ramp", "seesaw", "mushroom")) return Surface.Wood;
                if (Has(n, "sand")) return Surface.Sand;
                if (Has(n, "path", "flag", "paver", "tile", "stone", "rock", "rubble", "step", "stair", "pillar", "slab",
                        "plate", "gate", "boulder", "sill", "brass", "ruin", "ledge", "pan", "lift")) return Surface.Stone;
                if (Has(n, "bridge")) return Surface.Wood;
            }
            return null; // generic ground (Terrain, Isle_*, Top...): look at its colour
        }

        static bool Has(string n, params string[] words)
        {
            foreach (var w in words) if (n.Contains(w)) return true;
            return false;
        }

        /// <summary>Island tops mix grass, sand and rock in one mesh: read the material under the foot.</summary>
        static Surface? ByColour(RaycastHit hit)
        {
            var r = hit.collider.GetComponent<Renderer>();
            if (!r) return null;
            var mats = r.sharedMaterials;
            if (mats == null || mats.Length == 0) return null;
            int sub = 0;
            if (mats.Length > 1 && hit.collider is MeshCollider mc && mc.sharedMesh && mc.sharedMesh.isReadable && hit.triangleIndex >= 0)
                sub = SubmeshOf(mc.sharedMesh, hit.triangleIndex);
            var m = mats[Mathf.Clamp(sub, 0, mats.Length - 1)];
            if (!m) return null;
            Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.color : Color.gray;
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (s > 0.2f && h > 0.17f && h < 0.47f) return Surface.Grass;
            if (s > 0.15f && h >= 0.07f && h <= 0.17f && v > 0.55f) return GameFlow.CurrentStage == 2 ? Surface.Sand : Surface.Stone;
            if (s > 0.25f && h < 0.1f && v < 0.55f) return Surface.Wood;
            if (s < 0.2f) return Surface.Stone;
            return null;
        }

        static int SubmeshOf(Mesh mesh, int triangle)
        {
            int start = 0;
            for (int i = 0; i < mesh.subMeshCount; i++)
            {
                int count = (int)mesh.GetIndexCount(i) / 3;
                if (triangle < start + count) return i;
                start += count;
            }
            return 0;
        }

        static Surface StageDefault() => GameFlow.CurrentStage == 2 ? Surface.Sand : Surface.Grass;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => NameCache.Clear();
    }
}
