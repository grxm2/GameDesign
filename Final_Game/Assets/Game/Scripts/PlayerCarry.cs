using UnityEngine;

namespace SkyIsle
{
    [DefaultExecutionOrder(-30)]
    [RequireComponent(typeof(TravelerMovement))]
    public sealed class PlayerCarry : MonoBehaviour
    {
        public CarryWeight Held { get; private set; }
        public bool ConsumedThisFrame => consumedFrame == Time.frameCount;
        public TravelerMovement Movement { get; private set; }
        WaygateChapter chapter;
        TrailKeeper pose;
        Rigidbody body;
        int consumedFrame = -1;
        string lastPrompt;
        readonly RaycastHit[] floorHits = new RaycastHit[16];
        readonly Collider[] obstacles = new Collider[16];

        void Awake() => Movement = GetComponent<TravelerMovement>();

        void Start()
        {
            chapter = FindAnyObjectByType<WaygateChapter>();
            pose = GetComponentInChildren<TrailKeeper>();
            body = GetComponent<Rigidbody>();
        }

        CarryWeight Nearest()
        {
            CarryWeight closest = null;
            float distance = 2.2f;
            foreach (var item in FindObjectsByType<CarryWeight>(FindObjectsSortMode.None))
            {
                if (item.IsCarried || item.kilograms > 0 && chapter && chapter.Solved) continue;
                float d = Vector3.Distance(transform.position, item.transform.position);
                if (d < distance) { distance = d; closest = item; }
            }
            return closest;
        }

        public bool TryInteract()
        {
            if (Time.timeScale == 0f || GameHUD.Instance.IsCompleted) return false;
            if (Held && Held.IsCarried)
            {
                if (!TryDrop()) return false;
                Held = null;
                pose.IsCarrying = false;
            }
            else
            {
                Held = Nearest();
                if (!Held) return false;
                Held.PickUp(transform);
                pose.IsCarrying = true;
            }
            consumedFrame = Time.frameCount;
            return true;
        }

        bool TryDrop()
        {
            var shape = Held.GetComponent<BoxCollider>();
            Vector3 half = Vector3.Scale(shape.size, Held.transform.lossyScale) * 0.5f;
            if (CanUseTray())
            {
                Vector3 point = chapter.TrayPlacement(transform.position, half.y);
                return PlaceIfClear(point, half, "That socket is blocked. Move sideways to choose another socket.");
            }

            // Existing course plates still listen for the crate's original GameObject name.
            foreach (var plate in FindObjectsByType<HitAndShowHide>(FindObjectsSortMode.None))
            {
                if (plate.objectName != Held.name || !plate.name.StartsWith("PressurePlate")) continue;
                if (Vector3.Distance(transform.position, plate.transform.position) < 1.9f)
                    return PlaceIfClear(plate.transform.position + Vector3.up * (half.y + 0.03f), half);
            }

            Vector3 ahead = transform.position + pose.transform.forward * (0.44f + half.magnitude + 0.25f);
            int count = Physics.RaycastNonAlloc(ahead + Vector3.up, Vector3.down, floorHits, 2.3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == floorHits.Length) return CannotDrop();
            float nearest = float.PositiveInfinity;
            Vector3 floor = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                var hit = floorHits[i];
                if (hit.rigidbody == body || hit.rigidbody == Held.GetComponent<Rigidbody>() || hit.normal.y < 0.7f) continue;
                if (hit.distance < nearest) { nearest = hit.distance; floor = hit.point; }
            }
            return nearest < float.PositiveInfinity
                ? PlaceIfClear(floor + Vector3.up * (half.y + 0.03f), half)
                : CannotDrop();
        }

        bool PlaceIfClear(Vector3 point, Vector3 half, string blockedHint = null)
        {
            int count = Physics.OverlapBoxNonAlloc(point, half * 0.94f, obstacles, Quaternion.identity,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == obstacles.Length) return CannotDrop(blockedHint);
            for (int i = 0; i < count; i++)
                if (obstacles[i].attachedRigidbody != Held.GetComponent<Rigidbody>()) return CannotDrop(blockedHint);
            Held.transform.rotation = Quaternion.identity;
            Held.Place(point);
            return true;
        }

        bool CannotDrop(string hint = null)
        {
            GameHUD.Instance.ShowHint(hint ?? "Move to clear ground, or stand beside the matching plate, then press E.", 4f);
            return false;
        }

        bool CanUseTray()
            => Held && Held.kilograms > 0 && chapter && chapter.Entered && chapter.scaleTray
                && Vector3.ProjectOnPlane(transform.position - chapter.scaleTray.position, Vector3.up).sqrMagnitude < 2.8f * 2.8f
                && System.Array.IndexOf(chapter.weights, Held) >= 0;

        void Update()
        {
            if (Held && !Held.IsCarried) { Held = null; pose.IsCarrying = false; }
            if (Time.timeScale == 0f || GameHUD.Instance.IsCompleted) return;
            if (Input.GetKeyDown(Movement.InteractKey)) TryInteract();
            var nearby = Held ? Held : Nearest();
            string key = Movement.InteractLabel;
            string prompt = CanUseTray() ? $"{key} place {Held.name} in socket {chapter.TraySocketLabel(transform.position)}"
                : Held ? $"{key} place {Held.name}" : nearby ? $"{key} lift {nearby.name}" : "";
            if (prompt == lastPrompt) return;
            lastPrompt = prompt;
            if (prompt.Length > 0) GameHUD.Instance.ShowHint(prompt, 20f);
        }
    }
}
