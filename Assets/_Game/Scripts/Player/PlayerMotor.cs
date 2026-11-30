using UnityEngine;

namespace Ashbound.Player
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private MovementSettings settings;
        [SerializeField] private LayerMask terrain;

        private readonly ContactPoint2D[] contacts = new ContactPoint2D[12];
        private Rigidbody2D body;
        private CapsuleCollider2D capsule;
        private ContactFilter2D terrainFilter;
        private float move;
        private float jumpBuffer = -1f;
        private float coyote;
        private float dashRemaining;
        private float dashCooldown;
        private bool jumpHeld;
        private bool dashQueued;
        private bool groundJumpAvailable;
        private bool airJumpAvailable = true;
        private bool airDashAvailable = true;
        private bool cutJumpOnRelease;
        private bool discardPreviousContacts;

        public bool IsGrounded { get; private set; }
        public bool IsDashing => dashRemaining > 0f;
        public float DashTimeLeft => dashRemaining;
        public event System.Action DashStarted;

        public void ApplyImpulse(Vector2 impulse)
        {
            dashRemaining = 0f;
            body.linearVelocity = impulse;
        }

        public void Bounce(float speed)
        {
            dashRemaining = 0f;
            body.linearVelocity = new Vector2(body.linearVelocity.x, speed);
            IsGrounded = groundJumpAvailable = cutJumpOnRelease = false;
            airJumpAvailable = airDashAvailable = true;
            coyote = 0f;
        }
        public bool CanAirJump => airJumpAvailable;
        public bool CanDash => dashCooldown <= 0f && (IsGrounded || airDashAvailable);
        public int Facing { get; private set; } = 1;
        public Vector2 Position => body.position;
        public Vector2 Velocity => body.linearVelocity;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            capsule = GetComponent<CapsuleCollider2D>();
            body.gravityScale = 0f;
            terrainFilter = new ContactFilter2D { useTriggers = false };
            terrainFilter.SetLayerMask(terrain);
        }

        public void SetInput(float horizontal, bool held, bool jumpPressed, bool dashPressed)
        {
            move = Mathf.Clamp(horizontal, -1f, 1f);
            jumpHeld = held;
            if (jumpPressed)
                jumpBuffer = settings.jumpBufferTime;
            dashQueued |= dashPressed;
        }

        public void ClearInput()
        {
            move = 0f;
            jumpHeld = false;
            jumpBuffer = -1f;
            dashQueued = false;
        }

        public void ResetAt(Vector2 position)
        {
            body.position = position;
            discardPreviousContacts = true;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            IsGrounded = false;
            groundJumpAvailable = false;
            airJumpAvailable = true;
            airDashAvailable = true;
            cutJumpOnRelease = false;
            dashRemaining = 0f;
            dashCooldown = 0f;
            coyote = 0f;
            Facing = 1;
            ClearInput();
        }

        private void FixedUpdate()
        {
            float step = Time.fixedDeltaTime;
            Vector2 velocity = body.linearVelocity;
            // Physics refreshes contact pairs on its next simulation after a teleport.
            int count = discardPreviousContacts ? 0 : capsule.GetContacts(terrainFilter, contacts);
            discardPreviousContacts = false;
            UpdateGrounding(count, velocity.y, step);

            dashCooldown = Mathf.Max(0f, dashCooldown - step);
            if (IsDashing && HitDashWall(count))
                dashRemaining = 0f;

            if (!IsDashing && Mathf.Abs(move) > 0.05f)
                Facing = move > 0f ? 1 : -1;

            if (dashQueued && !IsDashing && CanDash && !HitDashWall(count))
            {
                airDashAvailable = false;
                dashRemaining = settings.dashDuration;
                dashCooldown = settings.dashDuration + settings.dashCooldown;
                DashStarted?.Invoke();
                cutJumpOnRelease = false;
            }
            dashQueued = false;

            if (IsDashing)
            {
                float dashStep = Mathf.Min(step, dashRemaining);
                body.linearVelocity = new Vector2(Facing * settings.dashSpeed * dashStep / step, 0f);
                dashRemaining -= dashStep;
            }
            else
            {
                UpdateJump(ref velocity);
                float acceleration = IsGrounded
                    ? (move == 0f ? settings.groundDeceleration : settings.groundAcceleration)
                    : (move == 0f ? settings.airDeceleration : settings.airAcceleration);
                velocity.x = Mathf.MoveTowards(velocity.x, move * settings.runSpeed, acceleration * step);
                float gravity = velocity.y > 0f ? settings.riseGravity : settings.fallGravity;
                velocity.y = Mathf.Max(-settings.maximumFallSpeed, velocity.y - gravity * step);
                body.linearVelocity = velocity;
            }

            // A press stays eligible through the last full physics tick in the buffer.
            if (jumpBuffer >= 0f)
                jumpBuffer -= step;
        }

        private void UpdateGrounding(int count, float verticalSpeed, float step)
        {
            bool grounded = false;
            for (int i = 0; verticalSpeed <= 0.05f && i < count; i++)
                grounded |= contacts[i].normal.y >= settings.groundNormalMinimum;

            if (grounded)
            {
                if (!IsGrounded)
                    airDashAvailable = true;

                groundJumpAvailable = true;
                airJumpAvailable = true;
                coyote = settings.coyoteTime;
            }
            else if (!IsGrounded)
            {
                coyote = Mathf.Max(0f, coyote - step);
            }

            IsGrounded = grounded;
        }

        private bool HitDashWall(int count)
        {
            for (int i = 0; i < count; i++)
                if (contacts[i].normal.x * Facing < -0.75f)
                    return true;

            return false;
        }

        private void UpdateJump(ref Vector2 velocity)
        {
            if (jumpBuffer >= 0f)
            {
                if (groundJumpAvailable && (IsGrounded || coyote > 0f))
                {
                    groundJumpAvailable = false;
                    coyote = 0f;
                    StartJump(ref velocity, settings.jumpSpeed);
                }
                else if (airJumpAvailable)
                {
                    airJumpAvailable = false;
                    StartJump(ref velocity, settings.airJumpSpeed);
                }
            }

            if (cutJumpOnRelease && !jumpHeld && velocity.y > 0f)
            {
                velocity.y *= settings.jumpReleaseMultiplier;
                cutJumpOnRelease = false;
            }
        }

        private void StartJump(ref Vector2 velocity, float speed)
        {
            velocity.y = speed;
            jumpBuffer = -1f;
            IsGrounded = false;
            cutJumpOnRelease = true;
        }
    }
}
