using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Trigger volume that knows which co-op characters are standing in it and their total
    /// weight points (Tide Feather 0.1 / Normal 1 / Heavy 3, Ember Tiny 0.5 / Normal 1 / Giant 2).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class WeightZone : MonoBehaviour
    {
        readonly Dictionary<PlayerAbility, int> inside = new Dictionary<PlayerAbility, int>();
        readonly List<PlayerAbility> occupants = new List<PlayerAbility>();
        Collider zone;

        void Awake()
        {
            zone = GetComponent<Collider>();
            zone.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            var a = Ability(other);
            if (!a) return;
            inside.TryGetValue(a, out int n);
            inside[a] = n + 1;
        }

        void OnTriggerExit(Collider other)
        {
            var a = Ability(other);
            if (!a || !inside.TryGetValue(a, out int n)) return;
            if (n <= 1) inside.Remove(a); else inside[a] = n - 1;
        }

        void OnDisable() => inside.Clear();

        static PlayerAbility Ability(Collider c) => c.attachedRigidbody ? c.attachedRigidbody.GetComponent<PlayerAbility>() : null;

        /// <summary>Characters currently inside (teleported or destroyed ones are dropped).</summary>
        public List<PlayerAbility> Occupants
        {
            get
            {
                occupants.Clear();
                var bounds = zone.bounds;
                bounds.Expand(0.3f);
                foreach (var pair in inside)
                    if (pair.Key && pair.Key.isActiveAndEnabled && bounds.Contains(pair.Key.transform.position))
                        occupants.Add(pair.Key);
                return occupants;
            }
        }

        public float TotalWeight
        {
            get
            {
                float w = 0f;
                foreach (var a in Occupants) w += a.Weight;
                return w;
            }
        }

        public bool Any(System.Predicate<PlayerAbility> match)
        {
            foreach (var a in Occupants) if (match(a)) return true;
            return false;
        }
    }
}
