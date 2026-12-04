using UnityEngine;

namespace SkyIsle
{
    public sealed class LocalCoopSession : MonoBehaviour
    {
        public PlayerCarry First { get; private set; }
        public PlayerCarry Second { get; private set; }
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
        float isoSize;
        Collider exit;
        GameObject completePanel;
        bool waitingAtExit;

        /// <summary>The shoulder cameras are created the first time split screen is used.</summary>
        public SplitScreenRig Split { get; private set; }
        internal GameplayViewSwitch ViewSwitch { get; private set; }
        /// <summary>While true the isometric camera is posed by a cinematic, not by the session.</summary>
        internal bool CameraHeld { get; set; }
        /// <summary>True while the session is framing both players for the shared view.</summary>
        public bool IsoActive { get; internal set; }
        public Camera View => view;
        public TextMesh FirstLabel => firstLabel;
        public TextMesh SecondLabel => secondLabel;
        public Quaternion IsoRotation => viewRotation;
        public float IsoDistance => viewOffset.magnitude;

        /// <summary>Two players share one keyboard: Ember (first) and Tide (a clone of the player).</summary>
        internal void StartSession()
        {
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
            firstLabel = Mark(original, "SOAR", new Color(1f, 0.84f, 0.51f));
            secondLabel = Mark(clone.transform, "SINK", new Color(0.59f, 0.91f, 1f));

            // The two co-op powers: Ember changes height (Q / E), Tide changes weight (, / .).
            Height = Ability(original.gameObject);
            Weight = Ability(clone);
            Height.Configure(AbilityKind.Height, KeyCode.Q, KeyCode.E);
            Weight.Configure(AbilityKind.Weight, KeyCode.Comma, KeyCode.Period);
            if (!original.GetComponent<PlayerRespawn>()) original.gameObject.AddComponent<PlayerRespawn>();
            if (!clone.GetComponent<PlayerRespawn>()) clone.AddComponent<PlayerRespawn>();

            // The waygate the kids arrive through gets the same dimensional surface as the exits.
            var arrival = GameObject.Find("ArrivalWaygate");
            if (arrival) PortalVortex.Attach(arrival);

            SnapIso();
            IsoActive = GameFlow.Mode == ViewMode.Isometric;
            First.Movement.Facing = Second.Movement.Facing = viewRotation.eulerAngles.y;
            if (!IsoActive) EnsureSplitRig().StartSplit(this);
            ViewSwitch = gameObject.AddComponent<GameplayViewSwitch>();
            ViewSwitch.Init(this);
            if (GameFlow.IntroPending)
            {
                GameFlow.IntroPending = false;
                gameObject.AddComponent<StageIntroShot>();
            }
        }

        internal SplitScreenRig EnsureSplitRig()
        {
            if (Split) return Split;
            Split = gameObject.AddComponent<SplitScreenRig>();
            Split.Begin(this, view, viewRotation.eulerAngles.y);
            return Split;
        }

        static PlayerAbility Ability(GameObject go)
        {
            var a = go.GetComponent<PlayerAbility>();
            return a ? a : go.AddComponent<PlayerAbility>();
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
            if (!exit || !exit.enabled || !exit.gameObject.activeInHierarchy || Time.timeScale == 0f ||
                PortalEntry.Running || GameFlow.CinematicPlaying) return;
            bool firstIn = AtExit(First.transform.position);
            bool secondIn = AtExit(Second.transform.position);
            // Both in: the portal pulls them through, then shows the stage-clear card.
            if (firstIn && secondIn) PortalEntry.Begin(this, exit, completePanel);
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

        /// <summary>Where the shared isometric camera wants to be this frame.</summary>
        public void IsoPose(out Vector3 position, out Quaternion rotation, out float size)
        {
            position = center + viewOffset;
            rotation = viewRotation;
            size = isoSize;
        }

        /// <summary>Jump the isometric framing straight onto the two players (before taking over the view).</summary>
        internal void SnapIso()
        {
            center = (First.transform.position + Second.transform.position) * 0.5f;
            centerVelocity = Vector3.zero;
            zoomVelocity = 0f;
            isoSize = restingSize;
            Frame(0f);
        }

        void LateUpdate()
        {
            if (Time.timeScale == 0f || !IsoActive) return;
            Frame(Time.deltaTime);
            if (CameraHeld) return;
            view.transform.SetPositionAndRotation(center + viewOffset, viewRotation);
            view.orthographicSize = isoSize;
        }

        void Frame(float dt)
        {
            Vector3 a = First.transform.position;
            Vector3 b = Second.transform.position;
            Vector3 wanted = (a + b) * 0.5f;
            if ((wanted - center).sqrMagnitude > 81f)
            {
                center = wanted;
                centerVelocity = Vector3.zero;
            }
            if (dt > 0f) center = Vector3.SmoothDamp(center, wanted, ref centerVelocity, 0.14f, Mathf.Infinity, dt);
            Vector3 projected = Quaternion.Inverse(viewRotation) * (a - b) * 0.5f;
            // Framed for the whole screen even while a split half is still closing.
            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f;
            float framing = Mathf.Max(Mathf.Abs(projected.y) + 3.2f, (Mathf.Abs(projected.x) + 3.2f) / aspect);
            float size = Mathf.Max(restingSize, framing);
            isoSize = dt > 0f ? Mathf.Max(size, Mathf.SmoothDamp(isoSize, size, ref zoomVelocity, 0.2f, Mathf.Infinity, dt)) : size;
        }
    }
}
