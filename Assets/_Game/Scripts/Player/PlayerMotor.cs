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
        private float recoilLockRemaining;
        private float hurtLockRemaining;
        private bool jumpHeld;
        private bool dashQueued;
        private bool groundJumpAvailable;
        private bool airJumpAvailable = true;
        private bool airDashAvailable = true;
        private bool cutJumpOnRelease;
        private bool discardPreviousContacts;
        private bool facingLocked;

        public bool IsGrounded { get; private set; }
        public bool IsDashing => dashRemaining > 0f;
        public bool IsHurt => hurtLockRemaining > 0f;
        public bool IsRecoiling => recoilLockRemaining > 0f;
        public float DashTimeLeft => dashRemaining;
        public float MoveInput => move;
        public MovementSettings Settings => settings;
        public bool CanAirJump => airJumpAvailable;
        public bool CanDash => dashCooldown <= 0f && hurtLockRemaining <= 0f && (IsGrounded || airDashAvailable);
        public int Facing { get; private set; } = 1;
        public Vector2 Position => body.position;
        public Vector2 Velocity => body.linearVelocity;

        public event System.Action DashStarted;
        public event System.Action<float> Landed;

        public void SetFacingLocked(bool locked) => facingLocked = locked;

        public void UseSettings(MovementSettings movement) => settings = movement;

        private float attackMovementScale = 1f;
        public void SetAttackMovementScale(float scale) => attackMovementScale = Mathf.Clamp01(scale);

        public void ApplyImpulse(Vector2 impulse)
        {
            ApplyDamageKnockback(impulse, settings != null ? settings.hurtControlLock : 0.16f);
        }

        public void ApplyDamageKnockback(Vector2 impulse, float controlLock)
        {
            dashRemaining = 0f;
            recoilLockRemaining = 0f;
            hurtLockRemaining = Mathf.Max(hurtLockRemaining, controlLock);
            cutJumpOnRelease = false;
            body.linearVelocity = impulse;
        }

        public void ApplyAttackRecoil(Vector2 recoilVelocity, float controlLock)
        {
            if (IsDashing || hurtLockRemaining > 0f)
                return;

            Vector2 current = body.linearVelocity;
            if (Mathf.Abs(recoilVelocity.x) > 0.01f)
                current.x = recoilVelocity.x;
            if (Mathf.Abs(recoilVelocity.y) > 0.01f)
                current.y = recoilVelocity.y;

            body.linearVelocity = current;
            recoilLockRemaining = Mathf.Max(recoilLockRemaining, controlLock);
        }

        public void Bounce(float speed)
        {
            dashRemaining = 0f;
            recoilLockRemaining = 0f;
            body.linearVelocity = new Vector2(body.linearVelocity.x, speed);
            IsGrounded = groundJumpAvailable = cutJumpOnRelease = false;
            airJumpAvailable = airDashAvailable = true;
            coyote = 0f;
        }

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
            transform.position = new Vector3(position.x, position.y, transform.position.z);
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
            recoilLockRemaining = 0f;
            hurtLockRemaining = 0f;
            facingLocked = false;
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

            float previousFallSpeed = -velocity.y;
            bool wasGrounded = IsGrounded;
            UpdateGrounding(count, velocity.y, step);
            if (!wasGrounded && IsGrounded && previousFallSpeed > 2.5f)
                Landed?.Invoke(previousFallSpeed);

            dashCooldown = Mathf.Max(0f, dashCooldown - step);
            recoilLockRemaining = Mathf.Max(0f, recoilLockRemaining - step);
            hurtLockRemaining = Mathf.Max(0f, hurtLockRemaining - step);

            if (IsDashing && HitDashWall(count))
                dashRemaining = 0f;

            if (!IsDashing && !facingLocked && hurtLockRemaining <= 0f && Mathf.Abs(move) > 0.05f)
                Facing = move > 0f ? 1 : -1;

            if (dashQueued && !IsDashing && CanDash && !HitDashWall(count))
            {
                airDashAvailable = false;
                recoilLockRemaining = 0f;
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
            else if (hurtLockRemaining > 0f)
            {
                velocity.x = Mathf.MoveTowards(velocity.x, 0f, settings.hurtHorizontalDrag * step);
                float gravity = velocity.y > 0f ? settings.riseGravity : settings.fallGravity;
                velocity.y = Mathf.Max(-settings.maximumFallSpeed, velocity.y - gravity * step);
                body.linearVelocity = velocity;
            }
            else
            {
                UpdateJump(ref velocity);
                float acceleration = IsGrounded
                    ? (Mathf.Abs(move) < 0.01f ? settings.groundDeceleration : settings.groundAcceleration)
                    : (Mathf.Abs(move) < 0.01f ? settings.airDeceleration : settings.airAcceleration);

                if (recoilLockRemaining > 0f)
                    acceleration *= 0.22f;

                velocity.x = Mathf.MoveTowards(velocity.x, move * settings.runSpeed * attackMovementScale, acceleration * step);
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
                    recoilLockRemaining = 0f;
                    StartJump(ref velocity, settings.jumpSpeed);
                }
                else if (airJumpAvailable)
                {
                    airJumpAvailable = false;
                    recoilLockRemaining = 0f;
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
