using UnityEngine;

namespace SkyIsle
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider), typeof(CanJump))]
    public class TravelerMovement : MonoBehaviour
    {
        [Min(0.1f)] public float walkSpeed = 5f;
        Rigidbody body;
        CanJump footing;
        Vector2 moveInput;

        public bool SecondPlayer { get; private set; }
        public KeyCode InteractKey => SecondPlayer ? KeyCode.RightShift : KeyCode.E;
        public KeyCode ConfirmKey => SecondPlayer ? KeyCode.Slash : KeyCode.F;
        public string InteractLabel => SecondPlayer ? "Right Shift" : "E";

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            footing = GetComponent<CanJump>();
        }

        void Update()
        {
            if (Time.timeScale == 0f) { moveInput = Vector2.zero; return; }
            if (!GameFlow.LocalCoop || GameFlow.CurrentStage == 0)
            {
                SetMoveInput(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")));
                return;
            }
            SetMoveInput(SecondPlayer
                ? new Vector2(Axis(KeyCode.LeftArrow, KeyCode.RightArrow), Axis(KeyCode.DownArrow, KeyCode.UpArrow))
                : new Vector2(Axis(KeyCode.A, KeyCode.D), Axis(KeyCode.S, KeyCode.W)));
            if (SecondPlayer && Input.GetKeyDown(KeyCode.RightControl)) footing.RequestJump();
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

        void FixedUpdate()
        {
            Vector3 walk = new Vector3(moveInput.x, 0f, moveInput.y) * walkSpeed;
            if (footing.TryGetGroundNormal(out Vector3 normal))
            {
                // Follow the surface and counter the part of gravity that would slide idle feet downhill.
                body.linearVelocity = Vector3.ProjectOnPlane(walk, normal).normalized * walk.magnitude;
                body.AddForce(-Vector3.ProjectOnPlane(Physics.gravity, normal), ForceMode.Acceleration);
            }
            else
            {
                walk.y = body.linearVelocity.y;
                body.linearVelocity = walk;
            }
        }
    }
}
