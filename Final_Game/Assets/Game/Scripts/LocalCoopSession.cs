using UnityEngine;

namespace SkyIsle
{
    public sealed class LocalCoopSession : MonoBehaviour
    {
        public PlayerCarry First { get; private set; }
        public PlayerCarry Second { get; private set; }
        /// <summary>Solo: one keyboard, Tab swaps between Ember and Tide.</summary>
        public bool Solo { get; private set; }
        /// <summary>In solo, the character currently taking input.</summary>
        public TravelerMovement Active { get; private set; }
        public PlayerAbility Height { get; private set; }
        public PlayerAbility Weight { get; private set; }
        TextMesh firstLabel, secondLabel;

        Camera view;
        Quaternion viewRotation;
        Vector3 viewOffset;
        Vector3 centerVelocity;
        Vector3 center;
        float restingSize;
        float zoomVelocity;
        Collider exit;
        GameObject completePanel;
        bool waitingAtExit;

        internal void StartSession(bool solo = false)
        {
            Solo = solo;
            view = Camera.main;
            var follow = view.GetComponent<CameraFollow>();
            First = follow.target.GetComponent<PlayerCarry>();
            viewOffset = follow.offset;
            viewRotation = Quaternion.LookRotation(-viewOffset);
            restingSize = view.orthographicSize;
            follow.enabled = false;

            var original = First.transform;
            Vector3 spawn = original.position;
            Vector3 side = viewRotation * Vector3.right * 0.78f;
            var clone = Instantiate(original.gameObject, spawn + side, original.rotation);
            Relocate(First, spawn - side);
            // Course condition components identify a traveler by the GameObject name.
            clone.name = original.name;
            Second = clone.GetComponent<PlayerCarry>();
            Second.Movement.SetSecondPlayer();
            Physics.IgnoreCollision(First.GetComponent<CapsuleCollider>(), Second.GetComponent<CapsuleCollider>());
            center = (First.transform.position + Second.transform.position) * 0.5f;

            var fall = GameObject.Find("FallRespawnZone");
            foreach (var action in fall.GetComponents<HitAndSetTransform>())
            {
                if (action.objectName != original.name) continue;
                action.onSelf = true;
                action.target = null;
            }

            if (original.TryGetComponent<GuardianAppearance>(out var ember)) ember.Dress(false);
            if (clone.TryGetComponent<GuardianAppearance>(out var tide)) tide.Dress(true);
            firstLabel = Mark(original, "EMBER", new Color(1f, 0.84f, 0.51f));
            secondLabel = Mark(clone.transform, "TIDE", new Color(0.59f, 0.91f, 1f));

            // The two co-op powers: Ember changes height (Q / E), Tide changes weight (, / .).
            Height = Ability(original.gameObject);
            Weight = Ability(clone);
            Height.Configure(AbilityKind.Height, KeyCode.Q, KeyCode.E);
            Weight.Configure(AbilityKind.Weight, KeyCode.Comma, KeyCode.Period);
            if (!original.GetComponent<PlayerRespawn>()) original.gameObject.AddComponent<PlayerRespawn>();
            if (!clone.GetComponent<PlayerRespawn>()) clone.AddComponent<PlayerRespawn>();
            Active = First.Movement;
            RefreshLabels();
        }

        static PlayerAbility Ability(GameObject go)
        {
            var a = go.GetComponent<PlayerAbility>();
            return a ? a : go.AddComponent<PlayerAbility>();
        }

        /// <summary>Solo only: hand the keyboard to the other character.</summary>
        public void SwapActive()
        {
            if (!Solo) return;
            Active = Active == First.Movement ? Second.Movement : First.Movement;
            RefreshLabels();
            if (GameHUD.Instance) GameHUD.Instance.PlayClick();
        }

        void RefreshLabels()
        {
            if (!firstLabel || !secondLabel) return;
            bool emberActive = !Solo || Active == First.Movement;
            bool tideActive = !Solo || Active == Second.Movement;
            firstLabel.text = Solo && emberActive ? "▼ EMBER" : "EMBER";
            secondLabel.text = Solo && tideActive ? "▼ TIDE" : "TIDE";
            firstLabel.color = new Color(1f, 0.84f, 0.51f, emberActive ? 1f : 0.45f);
            secondLabel.color = new Color(0.59f, 0.91f, 1f, tideActive ? 1f : 0.45f);
        }

        static TextMesh Mark(Transform traveler, string caption, Color color)
        {
            var marker = new GameObject(caption);
            marker.transform.SetParent(traveler, false);
            marker.transform.localPosition = Vector3.up * 2.07f;
            marker.AddComponent<CameraFacing>();
            var face = new GameObject("Label");
            face.transform.SetParent(marker.transform, false);
            face.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            var text = face.AddComponent<TextMesh>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            face.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.fontSize = 56;
            text.characterSize = 0.047f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;
            text.text = caption;
            return text;
        }

        internal void SetExit(Collider portalTrigger, GameObject panel)
        {
            exit = portalTrigger;
            completePanel = panel;
        }

        internal void RallyAt(Transform arrival)
        {
            Vector3 ground = arrival.position + Vector3.up * 0.55f;
            Vector3 side = viewRotation * Vector3.right * 0.55f;
            Relocate(First, ground - side);
            Relocate(Second, ground + side);
        }

        static void Relocate(PlayerCarry traveler, Vector3 position)
        {
            if (traveler.Held && traveler.Held.IsCarried) traveler.Held.Recall();
            var body = traveler.GetComponent<Rigidbody>();
            traveler.transform.position = position;
            body.position = position;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            traveler.GetComponent<CanJump>().ClearGround();
        }

        void Update()
        {
            if (Solo && Time.timeScale > 0f && Input.GetKeyDown(KeyCode.Tab)) SwapActive();
            if (!exit || !exit.enabled || !exit.gameObject.activeInHierarchy || Time.timeScale == 0f) return;
            bool firstIn = AtExit(First.transform.position);
            bool secondIn = AtExit(Second.transform.position);
            if (firstIn && secondIn) completePanel.SetActive(true);
            else if (firstIn != secondIn)
            {
                if (!waitingAtExit) GameHUD.Instance.ShowHint("Both players must enter the arch.", 4f);
                waitingAtExit = true;
            }
            else waitingAtExit = false;
        }

        bool AtExit(Vector3 point)
        {
            Vector3 sample = point + Vector3.up * 0.4f;
            return (exit.ClosestPoint(sample) - sample).sqrMagnitude < 0.09f;
        }

        void LateUpdate()
        {
            if (Time.timeScale == 0f) return;
            Vector3 a = First.transform.position;
            Vector3 b = Second.transform.position;
            Vector3 wanted = (a + b) * 0.5f;
            if ((wanted - center).sqrMagnitude > 81f)
            {
                center = wanted;
                centerVelocity = Vector3.zero;
            }
            center = Vector3.SmoothDamp(center, wanted, ref centerVelocity, 0.14f);
            view.transform.SetPositionAndRotation(center + viewOffset, viewRotation);
            Vector3 projected = Quaternion.Inverse(viewRotation) * (a - b) * 0.5f;
            float framing = Mathf.Max(Mathf.Abs(projected.y) + 3.2f, (Mathf.Abs(projected.x) + 3.2f) / view.aspect);
            float size = Mathf.Max(restingSize, framing);
            view.orthographicSize = Mathf.Max(size, Mathf.SmoothDamp(view.orthographicSize, size, ref zoomVelocity, 0.2f));
        }
    }
}
