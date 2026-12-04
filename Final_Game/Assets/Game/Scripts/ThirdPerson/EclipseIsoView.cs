using UnityEngine;

namespace SkyIsle
{
    /// <summary>Locks the shared view from the star bridge until both players return to the islet.</summary>
    public sealed class EclipseIsoView : MonoBehaviour
    {
        const float EnterPast = 1f, LeavePast = 1.2f;
        LocalCoopSession coop;
        GameplayViewSwitch view;
        Transform bridge;
        SegmentReveal deck;
        Vector3 axis;
        bool locked;

        public string Phase => view.Phase;
        public Transform Bridge => bridge;
        public Vector3 Axis => axis;
        internal float ReturnYaw => Mathf.Atan2(-axis.x, -axis.z) * Mathf.Rad2Deg;

        internal static EclipseIsoView TryAttach(LocalCoopSession session, GameplayViewSwitch view)
        {
            foreach (var root in session.gameObject.scene.GetRootGameObjects())
            {
                var orrery = root.GetComponentInChildren<EclipseOrrery>(true);
                if (!orrery) continue;
                var bridge = FindNamed(root.transform, "StarBridge");
                if (!bridge) continue;
                var zone = session.gameObject.AddComponent<EclipseIsoView>();
                zone.coop = session;
                zone.view = view;
                zone.bridge = bridge;
                zone.deck = bridge.GetComponent<SegmentReveal>();
                Vector3 direction = Vector3.ProjectOnPlane(orrery.transform.position - bridge.position, Vector3.up);
                zone.axis = direction.sqrMagnitude > 1e-4f ? direction.normalized : Vector3.forward;
                return zone;
            }
            return null;
        }

        internal bool CheckLock()
        {
            if (!bridge || !bridge.gameObject.activeInHierarchy) return locked = false;
            // The deck's full length is available even while its sections are appearing.
            float deckHalfLength = deck ? deck.DeckHalfLength : 3f;
            float halfLength = Mathf.Abs(Vector3.Dot(bridge.TransformVector(0f, 0f, deckHalfLength), axis));
            float a = Along(coop.First.transform, out bool firstAboveDeck);
            float b = Along(coop.Second.transform, out bool secondAboveDeck);
            float enter = -halfLength + EnterPast;
            float leave = -halfLength - LeavePast;
            if (locked) locked = a >= leave || b >= leave;
            else locked = (firstAboveDeck && a > enter) || (secondAboveDeck && b > enter);
            return locked;
        }

        static Transform FindNamed(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var f = FindNamed(root.GetChild(i), name);
                if (f) return f;
            }
            return null;
        }

        /// <summary>Metres along the bridge (0 = its middle, + towards the isle) for a player standing on it or beyond.</summary>
        float Along(Transform who, out bool grounded)
        {
            Vector3 p = who.position;
            grounded = p.y > bridge.position.y - 3f; // falling off does not count
            Vector3 d = p - bridge.position;
            return Vector3.Dot(new Vector3(d.x, 0f, d.z), axis);
        }

    }
}
