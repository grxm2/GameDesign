using UnityEngine;

namespace SkyIsle
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider), typeof(CanJump))]
    public class TravelerMovement : MonoBehaviour
    {
        [Min(0.1f)] public float walkSpeed = 5f;
        Rigidbody body;
        CanJump footing;
        PlayerAbility ability;
        Vector2 moveInput;
        Vector3 push, carrier;
        float airborneTimer;

        public bool SecondPlayer { get; private set; }
        public KeyCode InteractKey => SecondPlayer ? KeyCode.RightShift : KeyCode.E;
        public KeyCode ConfirmKey => SecondPlayer ? KeyCode.Slash : KeyCode.F;
        public string InteractLabel => SecondPlayer ? "Right Shift" : "E";

        /// <summary>Both characters always take keyboard input (shared-keyboard co-op).</summary>
        public bool IsControlled => true;

        public float SpeedMultiplier => ability ? ability.SpeedMultiplier : 1f;

        /// <summary>
        /// Yaw (degrees) of the camera this player steers by. 0 keeps the world axes of the
        /// isometric view; the third-person camera sets its own yaw so W / Up is "away from me".
        /// </summary>
        public float ViewYaw { get; set; }

        /// <summary>
        /// Classic third-person keyboard controls (split screen): left / right turn the character,
        /// forward / back walk along <see cref="Facing"/>, and the camera stays locked behind it.
        /// </summary>
        public bool TankControls { get; set; }
        /// <summary>Yaw (degrees) the character faces with <see cref="TankControls"/>.</summary>
        public float Facing { get; set; }
        public const float TurnSpeed = 165f;
        const float BackwardSpeed = 0.6f;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            footing = GetComponent<CanJump>();
            ability = GetComponent<PlayerAbility>();
        }

        void Update()
        {
            if (Time.timeScale == 0f) { moveInput = Vector2.zero; return; }
            if (GameFlow.CinematicPlaying)
            {
                moveInput = Vector2.zero;
                footing.ReadDefaultInput = false;
                return;
            }
            var coop = GameHUD.Instance ? GameHUD.Instance.Coop : null;
            if (coop == null || !GameFlow.IsPlayScene(gameObject.scene.name))
            {
                SetMoveInput(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")));
                return;
            }
            footing.ReadDefaultInput = !SecondPlayer;
            SetMoveInput(SecondPlayer
                ? new Vector2(Axis(KeyCode.LeftArrow, KeyCode.RightArrow), Axis(KeyCode.DownArrow, KeyCode.UpArrow))
                : new Vector2(Axis(KeyCode.A, KeyCode.D), Axis(KeyCode.S, KeyCode.W)));
            if (TankControls)
            {
                Facing = Mathf.Repeat(Facing + moveInput.x * TurnSpeed * Time.deltaTime, 360f);
                ViewYaw = Facing;
            }
            // Right Ctrl, or Right Option on a Mac keyboard (no right Ctrl key there).
            if (SecondPlayer && (Input.GetKeyDown(KeyCode.RightControl) || Input.GetKeyDown(KeyCode.RightAlt)))
                footing.RequestJump();
        }

        internal void SetSecondPlayer()
        {
            SecondPlayer = true;
            footing.ReadDefaultInput = false;
        }

        static int Axis(KeyCode lower, KeyCode upper) => (Input.GetKey(upper) ? 1 : 0) - (Input.GetKey(lower) ? 1 : 0);

        public void SetMoveInput(Vector2 input)
        {
            moveInput = Vector2.ClampMagnitude(input, 1f);
        }

        /// <summary>Extra horizontal velocity for the next physics step (wind etc.). Accumulates.</summary>
        public void Push(Vector3 velocity) { push += velocity; }

        /// <summary>Velocity of a moving platform the character stands on, for the next physics step.</summary>
        public void Carry(Vector3 velocity) { carrier = velocity; }

        /// <summary>Treat the character as airborne for a moment (updrafts lifting it off the ground).</summary>
        public void ForceAirborne(float seconds) { airborneTimer = Mathf.Max(airborneTimer, seconds); }

        void FixedUpdate()
        {
            Vector3 local = TankControls
                ? new Vector3(0f, 0f, moveInput.y < 0f ? moveInput.y * BackwardSpeed : moveInput.y)
                : new Vector3(moveInput.x, 0f, moveInput.y);
            Vector3 walk = Quaternion.Euler(0f, ViewYaw, 0f) * local * walkSpeed * SpeedMultiplier;
            Vector3 extra = new Vector3(push.x, 0f, push.z);
            push = Vector3.zero;
            Vector3 ride = carrier;
            carrier = Vector3.zero;
            if (airborneTimer > 0f) airborneTimer -= Time.fixedDeltaTime;

            if (airborneTimer <= 0f && footing.TryGetGroundNormal(out Vector3 normal))
            {
                // Follow the surface and counter the part of gravity that would slide idle feet downhill.
                body.linearVelocity = Vector3.ProjectOnPlane(walk, normal).normalized * walk.magnitude + extra + ride;
                body.AddForce(-Vector3.ProjectOnPlane(Physics.gravity, normal), ForceMode.Acceleration);
            }
            else
            {
                walk += extra;
                walk.y = body.linearVelocity.y;
                body.linearVelocity = walk;
            }
        }
    }
}
