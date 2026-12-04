using System.Collections.Generic;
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
        private Combat.PlayerSword sword;
        private Vector2 standingSize, standingOffset;
        private readonly List<Collider2D> clearanceHits = new(8);
        private bool crouchHeld, crouchPressed;
        public bool IsCrouched { get; private set; }
        public bool WantsCrouch => crouchHeld && IsGrounded && !IsDashing && !IsHurt;
        private ContactFilter2D terrainFilter;
        private float move;
        private float jumpBuffer = -1f;
        private float coyote;
        private float dashRemaining;
        private float dashCooldown;
        private float recoilLockRemaining;
        private float hurtLockRemaining;
        private bool jumpHeld;
        private bool dropQueued;
        private readonly List<Collider2D> ignoredPlatforms = new(2);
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
        public bool CanDash => !IsCrouched && !WantsCrouch && dashCooldown <= 0f && hurtLockRemaining <= 0f && (IsGrounded || airDashAvailable);
        public int Facing { get; private set; } = 1;
        public Vector2 Position => body.position;
        public Vector2 Velocity => body.linearVelocity;

        public event System.Action DashStarted;
        public event System.Action<float> Landed;

        public void SetFacingLocked(bool locked) => facingLocked = locked;

        public void UseSettings(MovementSettings movement) => settings = movement;

#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
        private Vector2 flyHome;
        internal bool Flying { get; private set; }

        internal bool SetFlight(bool fly, bool returnToSafe = false)
        {
            if (Flying == fly) return true;
            if (fly)
            {
                flyHome = body.position;
                RestorePlatforms(true);
                SetCrouched(false);
                body.linearVelocity = Vector2.zero;
                body.simulated = false;
                ClearInput();
                Flying = true;
                return true;
            }

            Vector2 position = body.position;
            if (!CanStandAt(position))
            {
                if (!returnToSafe || !CanStandAt(flyHome)) return false;
                position = flyHome;
            }
            body.simulated = true;
            Flying = false;
            ResetAt(position);
            return true;
        }

        internal void Fly(Vector2 movement)
        {
            Vector2 position = body.position + movement;
            body.position = position;
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            if (CanStandAt(position)) flyHome = position;
        }
#endif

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
            standingSize = capsule.size;
            standingOffset = capsule.offset;
            sword = GetComponent<Combat.PlayerSword>();
            body.gravityScale = 0f;
            terrainFilter = new ContactFilter2D { useTriggers = false };
            terrainFilter.SetLayerMask(terrain);
        }

        public void SetInput(float horizontal, bool held, bool jumpPressed, bool dashPressed, bool dropHeld = false)
        {
            move = Mathf.Clamp(horizontal, -1f, 1f);
            jumpHeld = held;
            if (jumpPressed)
            {
                dropQueued = dropHeld;
                jumpBuffer = settings.jumpBufferTime;
            }
            dashQueued |= dashPressed;
        }

        public void SetCrouchInput(bool held, bool pressed)
        {
            crouchHeld = held;
            crouchPressed |= pressed;
        }

        public void ClearInput()
        {
            move = 0f;
            jumpHeld = false;
            jumpBuffer = -1f;
            dashQueued = dropQueued = crouchHeld = crouchPressed = false;
        }

        private void OnDisable() => RestorePlatforms(true);

        public void ResetAt(Vector2 position)
        {
            RestorePlatforms(true);
            SetCrouched(false);
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
            Flying = false;
#endif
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
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
            if (Flying) return;
#endif
            float step = Time.fixedDeltaTime;
            RestorePlatforms(false);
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

            bool committed = sword != null && sword.IsSwinging;
            if ((dropQueued || crouchPressed) && IsGrounded && !IsDashing && !IsHurt && !committed && DropThrough(count))
                velocity.y = Mathf.Min(velocity.y, -3.5f);
            dropQueued = crouchPressed = false;

            if (IsCrouched)
            {
                bool jump = jumpBuffer >= 0f && !IsHurt;
                if ((!WantsCrouch || jump) && CanStandAt(body.position)) SetCrouched(false);
                if (IsCrouched && jump) jumpBuffer = -1f;
            }
            else if (WantsCrouch && !committed && jumpBuffer < 0f)
                SetCrouched(true);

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
                if (!IsCrouched) UpdateJump(ref velocity);
                float acceleration = IsGrounded
                    ? (Mathf.Abs(move) < 0.01f ? settings.groundDeceleration : settings.groundAcceleration)
                    : (Mathf.Abs(move) < 0.01f ? settings.airDeceleration : settings.airAcceleration);

                if (recoilLockRemaining > 0f)
                    acceleration *= 0.22f;

                float speed = settings.runSpeed * (IsCrouched ? settings.crouchSpeed : 1f);
                velocity.x = Mathf.MoveTowards(velocity.x, move * speed * attackMovementScale, acceleration * step);
                float gravity = velocity.y > 0f ? settings.riseGravity : settings.fallGravity;
                velocity.y = Mathf.Max(-settings.maximumFallSpeed, velocity.y - gravity * step);
                body.linearVelocity = velocity;
            }

            // A press stays eligible through the last full physics tick in the buffer.
            if (jumpBuffer >= 0f)
                jumpBuffer -= step;
        }

        private void SetCrouched(bool crouched)
        {
            if (IsCrouched == crouched) return;
            float height = crouched ? Mathf.Max(standingSize.x, standingSize.y * settings.crouchHeight) : standingSize.y;
            capsule.size = new Vector2(standingSize.x, height);
            capsule.offset = standingOffset + Vector2.up * ((height - standingSize.y) * 0.5f);
            IsCrouched = crouched;
        }

        internal bool CanStandAt(Vector2 position)
        {
            Vector2 scale = transform.lossyScale;
            Vector2 center = position + Vector2.Scale(standingOffset, scale);
            // Contract slightly so resting contacts and rounded corners allow standing.
            Vector2 size = Vector2.Scale(standingSize, scale) - Vector2.one * 0.026f;
            Physics2D.OverlapCapsule(center, size, capsule.direction, body.rotation, terrainFilter, clearanceHits);
            foreach (var hit in clearanceHits)
                if (!OneWaySurface.IsOneWay(hit)) return false;
            return true;
        }

        private void UpdateGrounding(int count, float verticalSpeed, float step)
        {
            bool grounded = false;
            for (int i = 0; verticalSpeed <= 0.05f && i < count; i++)
                grounded |= contacts[i].normal.y >= settings.groundNormalMinimum &&
                    !ignoredPlatforms.Contains(Support(contacts[i]));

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

        private Collider2D Support(ContactPoint2D contact) =>
            contact.collider == capsule ? contact.otherCollider : contact.collider;

        private bool DropThrough(int count)
        {
            Collider2D platform = null;
            for (int i = 0; i < count; i++)
            {
                if (contacts[i].normal.y < settings.groundNormalMinimum) continue;
                var support = Support(contacts[i]);
                if (ignoredPlatforms.Contains(support)) continue;
                if (!OneWaySurface.IsOneWay(support)) return false;
                if (platform == null || support.bounds.max.y > platform.bounds.max.y)
                    platform = support;
            }
            if (platform == null) return false;
            // All colliders participating in the same effector form one support.
            foreach (var support in platform.GetComponents<Collider2D>())
            {
                if (!OneWaySurface.IsOneWay(support) || ignoredPlatforms.Contains(support)) continue;
                Physics2D.IgnoreCollision(capsule, support, true);
                ignoredPlatforms.Add(support);
            }
            IsGrounded = groundJumpAvailable = cutJumpOnRelease = false;
            jumpBuffer = -1f;
            coyote = 0f;
            return true;
        }

        private void RestorePlatforms(bool force)
        {
            if (ignoredPlatforms.Count == 0) return;
            Bounds playerBounds = capsule.bounds;
            for (int i = ignoredPlatforms.Count - 1; i >= 0; i--)
            {
                var platform = ignoredPlatforms[i];
                if (platform != null && platform.enabled && platform.gameObject.activeInHierarchy)
                {
                    Bounds surface = platform.bounds;
                    if (!force && playerBounds.max.y > surface.max.y - 0.02f &&
                        playerBounds.max.x > surface.min.x && playerBounds.min.x < surface.max.x &&
                        playerBounds.min.y < surface.max.y + 0.1f) continue;
                    Physics2D.IgnoreCollision(capsule, platform, false);
                }
                ignoredPlatforms.RemoveAt(i);
            }
        }

        private bool HitDashWall(int count)
        {
            for (int i = 0; i < count; i++)
                if (contacts[i].normal.x * Facing < -0.75f && !OneWaySurface.IsOneWay(Support(contacts[i])))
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
