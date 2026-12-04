using System.Collections.Generic;
using UnityEngine;

namespace Ashbound.Combat
{
    public sealed class PrisonGuard : MonoBehaviour
    {
        public enum State
        {
            Idle,
            Patrol,
            Alert,
            Approach,
            Position,
            Telegraph,
            Attack,
            Recovery,
            Stagger,
            Dead
        }

        private static readonly List<PrisonGuard> ActiveGuards = new();
        private static float lastGlobalTelegraphTime = -10f;
        private static PrisonGuard lastGlobalTelegraphGuard;
        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            ActiveGuards.Clear();
            lastGlobalTelegraphTime = -10f;
            lastGlobalTelegraphGuard = null;
        }

        [Header("References")]
        public CombatHealth target;
        public CombatFeedback effects;
        public SpriteRenderer model;
        public SpriteRenderer weapon;

        [Header("Sprites")]
        public Sprite idleSprite;
        public Sprite[] walkSprites;
        public Sprite telegraphSprite;
        public Sprite attackSprite;
        public Sprite recoverSprite;
        public Sprite hurtSprite;
        public Sprite[] deathSprites;
        public Sprite[] guardSlashSprites;

        [Header("Detection & Movement")]
        [Min(0.5f)] public float sight = 12f;
        [Min(0.1f)] public float speed = 3.65f;
        [Min(0.1f)] public float patrolSpeedFactor = 0.38f;
        [Min(0.1f)] public float patrolRadius = 1.6f;
        [Min(0.5f)] public float jumpSpeed = 12.8f;
        [Min(0.1f)] public float preferredDistance = 1.35f;
        [Min(0.1f)] public float separationRadius = 1.35f;
        [Min(0f)] public float reactionDelay = 0.04f;

        [Header("Combat Timing")]
        [Min(0.5f)] public float reach = 1.65f;
        [Min(0.2f)] public float attackWidth = 0.92f;
        [Min(0.05f)] public float anticipation = 0.28f;
        [Min(0.02f)] public float activeTime = 0.11f;
        [Min(0.05f)] public float recovery = 0.34f;
        [Min(0f)] public float attackCooldown = 0.16f;
        [Min(0f)] public float attackLungeSpeed = 3.4f;
        [Min(1)] public int damage = 1;
        [Min(0f)] public float knockback = 6.2f;

        [Header("Knockback & Poise")]
        [Min(0.02f)] public float stagger = 0.18f;
        [Min(0.2f)] public float knockbackResistance = 1.0f;
        [Min(1f)] public float knockbackDeceleration = 30f;
        [Min(1)] public int poiseHitsBeforeCounter = 3;

        public State Phase { get; private set; }
        public int Facing => facing;

        private int facing = -1;
        private float home;
        private float timer;
        private float cooldownTimer;
        private float flashTimer;
        private float walkAnimTime;
        private float jumpCooldown;
        private float losMemoryTimer;
        private Vector2 lastKnownTarget;
        private float staggerFenceTimer;
        private float deathAnimTimer;
        private int consecutiveHits;
        private int patrolDir = 1;
        private bool lungeActive;
        private bool isDyingVisual;
        private bool isGrounded;

        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private CombatHealth health;
        internal Ashbound.Relics.EnemyStatus Status { get; set; }
        public float MovementScale => Status != null ? Status.MovementScale : 1f;
        private MeleeHitbox hitbox;
        private MaterialPropertyBlock propertyBlock;
        private int terrainMask;
        private Rect? roomBounds;
        private Vector2 spawn;
        private readonly List<RaycastHit2D> navigationHits = new(8);
        private readonly ContactPoint2D[] contacts = new ContactPoint2D[8];
        private readonly List<RaycastHit2D> losHits = new(8);
        private ContactFilter2D terrainFilter;

        public void ConfigureRoom(Rect bounds)
        {
            roomBounds = bounds;
            spawn = transform.position;
        }

        public void ConfigureVariation(float speedScale, float anticipationOffset, float preferredOffset, int initialPatrolDir)
        {
            speed = Mathf.Max(1.5f, speed * speedScale);
            anticipation = Mathf.Clamp(anticipation + anticipationOffset, 0.20f, 0.38f);
            preferredDistance = Mathf.Clamp(preferredDistance + preferredOffset, 1.05f, Mathf.Max(1.05f, reach - 0.25f));
            patrolDir = initialPatrolDir >= 0 ? 1 : -1;
            facing = patrolDir;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            health = GetComponent<CombatHealth>();
            hitbox = GetComponent<MeleeHitbox>();
            propertyBlock = new MaterialPropertyBlock();

            terrainMask = LayerMask.GetMask("AshboundTerrain");
            terrainFilter = new ContactFilter2D { useTriggers = false };
            terrainFilter.SetLayerMask(terrainMask);

            home = transform.position.x;
            health.Damaged += Hurt;
            health.Died += Die;

            if (idleSprite == null && model != null)
                idleSprite = model.sprite;
            if (weapon != null)
                weapon.enabled = false;
        }

        private void OnEnable()
        {
            if (ActiveGuards.Count == 0)
            {
                lastGlobalTelegraphTime = -10f;
                lastGlobalTelegraphGuard = null;
            }
            if (!ActiveGuards.Contains(this))
                ActiveGuards.Add(this);
        }

        private void OnDisable()
        {
            ActiveGuards.Remove(this);
        }

        private void OnDestroy()
        {
            ActiveGuards.Remove(this);
            if (health != null)
            {
                health.Damaged -= Hurt;
                health.Died -= Die;
            }
        }

        private void Start()
        {
            if (target != null && target.TryGetComponent<Collider2D>(out var targetCol))
                Physics2D.IgnoreCollision(bodyCollider, targetCol);

            for (int i = 0; i < ActiveGuards.Count; i++)
            {
                PrisonGuard other = ActiveGuards[i];
                if (other != null && other != this && other.bodyCollider != null)
                    Physics2D.IgnoreCollision(bodyCollider, other.bodyCollider);
            }

            if (hitbox != null && guardSlashSprites != null && guardSlashSprites.Length > 0)
            {
                hitbox.horizontalSlashFrames = guardSlashSprites;
                hitbox.domeSlashFrames = guardSlashSprites;
            }

            Phase = State.Patrol;
        }

        private void Hurt(Strike strike)
        {
            if (!isActiveAndEnabled || !health.Alive || strike.IsRelicDamage)
                return;

            hitbox.End(true);
            lungeActive = false;
            flashTimer = 0.095f;
            SetFlash(1f, new Color(1f, 0.96f, 0.9f, 1f));

            // Track consecutive hits within combo window to prevent endless stunlock.
            if (staggerFenceTimer > 0f)
                consecutiveHits++;
            else
                consecutiveHits = 1;
            staggerFenceTimer = 1.35f;

            Vector2 kb = ComputeKnockback(strike);
            body.linearVelocity = kb;

            // Face toward attacker after getting hit so enemy stays engaged.
            if (strike.Source != null)
            {
                lastKnownTarget = strike.Source.transform.position;
                losMemoryTimer = 1.6f;
                float toSource = lastKnownTarget.x - body.position.x;
                if (Mathf.Abs(toSource) > 0.1f)
                    facing = toSource > 0f ? 1 : -1;
            }

            if (consecutiveHits > poiseHitsBeforeCounter && isGrounded)
            {
                // Brace and immediately threaten a fast counter telegraph.
                consecutiveHits = 0;
                Phase = State.Telegraph;
                timer = anticipation * 0.85f;
                lastGlobalTelegraphTime = Time.time;
                lastGlobalTelegraphGuard = this;
                if (effects != null)
                    effects.PlayGuardTelegraph();
            }
            else
            {
                Phase = State.Stagger;
                timer = stagger * (strike.Weapon != null ? strike.Weapon.staggerScale : 1f);
            }
        }

        private Vector2 ComputeKnockback(Strike strike)
        {
            float res = Mathf.Max(0.2f, knockbackResistance);
            Vector2 dir = strike.Direction;
            float baseForce = strike.Knockback > 0.01f ? strike.Knockback : strike.Impulse.magnitude;

            if (dir.y > 0.6f)
            {
                // Upward cut: modest pop + slight separation without launching heavy armor sky-high.
                float awayX = target != null ? Mathf.Sign(body.position.x - target.transform.position.x) : -facing;
                if (Mathf.Abs(awayX) < 0.1f) awayX = 1f;
                return new Vector2(awayX * 2.2f / res, Mathf.Min(4.8f, baseForce * 0.9f / res));
            }

            if (dir.y < -0.6f)
            {
                // Downward pogo: keep grounded and nudge slightly aside.
                float awayX = target != null ? Mathf.Sign(body.position.x - target.transform.position.x) : -facing;
                if (Mathf.Abs(awayX) < 0.1f) awayX = 1f;
                return new Vector2(awayX * 2.5f / res, isGrounded ? 0f : -1.5f);
            }

            // Horizontal cut: crisp push away + tiny ground unstick hop.
            float pushSign = Mathf.Abs(dir.x) > 0.1f ? Mathf.Sign(dir.x)
                : (target != null ? Mathf.Sign(body.position.x - target.transform.position.x) : -facing);
            if (Mathf.Abs(pushSign) < 0.1f) pushSign = 1f;

            return new Vector2(pushSign * baseForce / res, isGrounded ? 1.35f / res : Mathf.Max(body.linearVelocity.y, 1.0f));
        }

        private void Die()
        {
            Phase = State.Dead;
            ActiveGuards.Remove(this);
            hitbox.End(true);
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            if (bodyCollider != null)
                bodyCollider.enabled = false;
            if (TryGetComponent<Hurtbox>(out var hurtbox))
                hurtbox.enabled = false;
            if (weapon != null)
                weapon.enabled = false;

            SetFlash(0f, Color.white);
            isDyingVisual = true;
            deathAnimTimer = 0.28f;

            if (effects != null)
                effects.Burst(hitbox.Origin, true);
        }

        private void FixedUpdate()
        {
            if (Phase == State.Dead)
                return;
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
            if (UI.DeveloperConsole.FreezeEnemies)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }
#endif

            if (roomBounds is Rect room && !room.Contains(body.position) &&
                (body.position.y < room.yMin - 0.5f || body.position.y > room.yMax + 0.5f ||
                    body.position.x < room.xMin - 0.5f || body.position.x > room.xMax + 0.5f))
            {
                body.position = spawn;
                body.linearVelocity = Vector2.zero;
                Phase = State.Recovery;
                timer = 0.4f;
                if (Debug.isDebugBuild) Debug.Log("Guard recovered to its authored spawn.", this);
                return;
            }

            float dt = Time.fixedDeltaTime;
            timer -= dt;
            cooldownTimer = Mathf.Max(0f, cooldownTimer - dt);
            jumpCooldown = Mathf.Max(0f, jumpCooldown - dt);
            staggerFenceTimer = Mathf.Max(0f, staggerFenceTimer - dt);
            losMemoryTimer = Mathf.Max(0f, losMemoryTimer - dt);

            UpdateGrounding();

            if (target == null || !target.Alive)
            {
                StopHorizontal();
                hitbox.End(true);
                Phase = State.Idle;
                return;
            }

            switch (Phase)
            {
                case State.Alert:
                    FaceTarget();
                    StopHorizontal();
                    if (timer <= 0f)
                        Phase = State.Approach;
                    break;

                case State.Telegraph:
                    StopHorizontal();
                    if (timer <= 0f)
                        StartAttack();
                    break;

                case State.Attack:
                    if (lungeActive)
                    {
                        bool canMoveForward = HasFloorAhead(facing) && !HasWallAhead(facing);
                        body.linearVelocityX = canMoveForward ? facing * attackLungeSpeed : 0f;
                    }
                    hitbox.SampleHits(damage, knockback, false, false);
                    if (timer <= 0f)
                    {
                        hitbox.End(false);
                        lungeActive = false;
                        Phase = State.Recovery;
                        timer = recovery;
                        cooldownTimer = recovery + attackCooldown;
                    }
                    break;

                case State.Recovery:
                    body.linearVelocityX = Mathf.MoveTowards(body.linearVelocityX, 0f, 22f * dt);
                    if (timer <= 0f)
                    {
                        // Re-assess spacing immediately after recovery.
                        Vector2 delta = (Vector2)target.transform.position - body.position;
                        Phase = Mathf.Abs(delta.x) < 1.0f ? State.Position : State.Approach;
                    }
                    break;

                case State.Stagger:
                    body.linearVelocityX = Mathf.MoveTowards(body.linearVelocityX, 0f, knockbackDeceleration * dt);
                    if (timer <= 0f)
                    {
                        consecutiveHits = Mathf.Max(0, consecutiveHits);
                        Phase = State.Approach;
                    }
                    break;

                default:
                    Navigate(dt);
                    break;
            }
        }

        private void StartAttack()
        {
            Phase = State.Attack;
            timer = activeTime;
            lungeActive = true;
            hitbox.Begin(Vector2.right * facing, reach, attackWidth, false, activeTime + 0.05f, new Color(1f, 0.92f, 0.85f, 1f));
            if (effects != null)
                effects.PlayGuardSwing();
            hitbox.SampleHits(damage, knockback, false, false);
        }

        private void Navigate(float dt)
        {
            Vector2 targetPos = target.transform.position;
            Vector2 delta = targetPos - body.position;
            float absDx = Mathf.Abs(delta.x);
            float absDy = Mathf.Abs(delta.y);

            bool hasLos = absDx <= sight && absDy <= 4.6f && HasLineOfSight(targetPos);
            if (hasLos)
            {
                lastKnownTarget = targetPos;
                losMemoryTimer = 1.6f;
            }
            else
            {
                delta = lastKnownTarget - body.position;
                absDx = Mathf.Abs(delta.x);
                absDy = Mathf.Abs(delta.y);
            }

            bool aware = hasLos || (losMemoryTimer > 0f && absDx <= sight * 1.15f);
            if (!aware || (!hasLos && absDx < 0.35f && absDy < 0.65f))
            {
                Patrol();
                return;
            }

            if (Phase == State.Idle || Phase == State.Patrol)
            {
                Phase = State.Alert;
                timer = reactionDelay;
                FaceTarget();
                StopHorizontal();
                return;
            }

            // 1. Check if in melee strike window
            float strikeRange = Mathf.Max(0.6f, reach - 0.12f);
            bool inStrikeRange = absDx <= strikeRange && absDy <= 1.15f && hasLos;
            if (inStrikeRange && cooldownTimer <= 0f)
            {
                FaceTarget();
                if (CanStartTelegraphNow())
                {
                    StopHorizontal();
                    Phase = State.Telegraph;
                    timer = anticipation;
                    lastGlobalTelegraphTime = Time.time;
                    lastGlobalTelegraphGuard = this;
                    if (effects != null)
                        effects.PlayGuardTelegraph();
                    return;
                }
                else
                {
                    // Another guard just started swinging; hold slight spacing briefly.
                    Phase = State.Position;
                }
            }

            // 2. Elevated player handling
            if (delta.y > 1.2f && isGrounded)
            {
                if (TryJumpTowardElevatedTarget(delta))
                    return;

                // Avoid running endlessly directly under an unreachable ledge.
                if (absDx < 1.8f)
                {
                    Phase = State.Position;
                    FaceTarget();
                    int stepOutDir = absDx > 0.15f ? (delta.x > 0f ? -1 : 1) : patrolDir;
                    MoveAlongGround(stepOutDir, speed * 0.72f, false);
                    return;
                }
            }

            // 3. Peer separation & aggressive flanking
            float peerPush = ComputePeerSeparation();
            bool peerBusyInRange = IsPeerCloserAndEngaging(delta.x);
            float engageDist = Mathf.Min(preferredDistance, strikeRange - 0.22f);
            float desiredDist = peerBusyInRange
                ? preferredDistance + 0.65f
                : (cooldownTimer > 0f ? preferredDistance : engageDist);
            float approachThreshold = cooldownTimer <= 0f && !peerBusyInRange
                ? Mathf.Min(desiredDist + 0.08f, strikeRange - 0.05f)
                : desiredDist + 0.16f;

            // 4. Too close during cooldown -> backstep slightly to keep readable combat space
            if (absDx < 0.85f && absDy <= 1.2f && cooldownTimer > 0f)
            {
                Phase = State.Position;
                FaceTarget();
                int retreatDir = delta.x >= 0f ? -1 : 1;
                MoveAlongGround(retreatDir, speed * 0.65f, delta.y < -1.0f);
                return;
            }

            // 5. Approach or hold ready position
            bool allowDrop = delta.y < -1.0f && absDx < sight * 0.85f;
            if (absDx > approachThreshold)
            {
                Phase = State.Approach;
                int moveDir = delta.x >= 0f ? 1 : -1;
                if (Mathf.Abs(peerPush) > 0.55f && absDx < desiredDist + 1.0f)
                    moveDir = peerPush > 0f ? 1 : -1;

                facing = delta.x >= 0f ? 1 : -1;
                MoveAlongGround(moveDir, speed, allowDrop);
            }
            else if (Mathf.Abs(peerPush) > 0.35f)
            {
                Phase = State.Position;
                FaceTarget();
                MoveAlongGround(peerPush > 0f ? 1 : -1, speed * 0.7f, allowDrop);
            }
            else
            {
                Phase = State.Position;
                FaceTarget();
                StopHorizontal();
            }
        }

        private void Patrol()
        {
            Phase = State.Patrol;
            if ((body.position.x - home) * patrolDir > patrolRadius)
                patrolDir *= -1;

            bool floorAhead = HasFloorAhead(patrolDir);
            bool wallAhead = HasWallAhead(patrolDir);
            if (!floorAhead || wallAhead)
                patrolDir *= -1;

            facing = patrolDir;
            bool safe = HasFloorAhead(patrolDir) && !HasWallAhead(patrolDir);
            body.linearVelocityX = safe ? patrolDir * speed * patrolSpeedFactor : 0f;
        }

        private void MoveAlongGround(int moveDir, float moveSpeed, bool allowLedgeDrop)
        {
            moveSpeed *= MovementScale;
            bool wall = HasWallAhead(moveDir);
            if (wall)
            {
                if (isGrounded && jumpCooldown <= 0f && CanHopObstacle(moveDir))
                {
                    body.linearVelocity = new Vector2(moveDir * moveSpeed * 0.8f, jumpSpeed * 0.82f);
                    jumpCooldown = 0.85f;
                    return;
                }
                StopHorizontal();
                return;
            }

            bool floor = HasFloorAhead(moveDir);
            if (!floor && !allowLedgeDrop)
            {
                if (isGrounded && jumpCooldown <= 0f && roomBounds.HasValue && TryHopGap(moveDir, moveSpeed)) return;
                StopHorizontal();
                return;
            }

            body.linearVelocityX = moveDir * moveSpeed;
        }

        private bool TryHopGap(int direction, float moveSpeed)
        {
            Vector2 origin = body.position;
            Vector2 landingProbe = origin + new Vector2(direction * 1.7f, 1.3f);
            var floor = Physics2D.Raycast(landingProbe, Vector2.down, 1.85f, terrainMask);
            if (!floor || Ashbound.Player.OneWaySurface.Blocks(origin + Vector2.up * 1.8f,
                landingProbe + Vector2.up * 1.65f, terrainMask, navigationHits)) return false;
            body.linearVelocity = new Vector2(direction * moveSpeed, jumpSpeed * 0.84f);
            jumpCooldown = 1f;
            return true;
        }

        private bool TryJumpTowardElevatedTarget(Vector2 delta)
        {
            if (jumpCooldown > 0f || Mathf.Abs(delta.x) > 5.2f)
                return false;

            int jumpDir = Mathf.Abs(delta.x) > 0.25f ? (delta.x > 0f ? 1 : -1) : facing;
            if (HasWallAhead(jumpDir) || Ashbound.Player.OneWaySurface.Blocks(body.position + Vector2.up * 1.79f,
                body.position + new Vector2(jumpDir * 0.8f, 3.75f), terrainMask, navigationHits))
                return false;

            // Check if a platform exists above and slightly ahead within jump arc (~2.8 units).
            Vector2 probeOrigin = body.position + new Vector2(jumpDir * 1.35f, 3.3f);
            RaycastHit2D landing = Physics2D.Raycast(probeOrigin, Vector2.down, 2.3f, terrainMask);
            if (landing.collider != null && landing.point.y > body.position.y + 0.9f && landing.point.y <= body.position.y + 2.85f)
            {
                facing = jumpDir;
                body.linearVelocity = new Vector2(jumpDir * speed * 1.05f, jumpSpeed);
                jumpCooldown = 1.05f;
                return true;
            }

            return false;
        }

        private bool CanStartTelegraphNow()
        {
            if (Time.time < lastGlobalTelegraphTime)
            {
                lastGlobalTelegraphTime = -10f;
                lastGlobalTelegraphGuard = null;
                return true;
            }
            if (lastGlobalTelegraphGuard == null || lastGlobalTelegraphGuard == this || !lastGlobalTelegraphGuard.isActiveAndEnabled)
                return true;
            return Time.time - lastGlobalTelegraphTime >= 0.18f;
        }

        private float ComputePeerSeparation()
        {
            float push = 0f;
            for (int i = 0; i < ActiveGuards.Count; i++)
            {
                PrisonGuard other = ActiveGuards[i];
                if (other == null || other == this || other.Phase == State.Dead)
                    continue;

                float dx = body.position.x - other.body.position.x;
                float dy = Mathf.Abs(body.position.y - other.body.position.y);
                if (dy < 1.5f && Mathf.Abs(dx) < separationRadius)
                {
                    float sign = Mathf.Abs(dx) > 0.05f ? Mathf.Sign(dx) : (ActiveGuards.IndexOf(this) > i ? 1f : -1f);
                    push += sign * (separationRadius - Mathf.Abs(dx)) / separationRadius;
                }
            }
            return push;
        }

        private bool IsPeerCloserAndEngaging(float myDeltaX)
        {
            float mySide = Mathf.Sign(myDeltaX);
            float myDist = Mathf.Abs(myDeltaX);
            for (int i = 0; i < ActiveGuards.Count; i++)
            {
                PrisonGuard other = ActiveGuards[i];
                if (other == null || other == this || other.Phase == State.Dead)
                    continue;
                if (Mathf.Abs(other.body.position.y - body.position.y) > 1.5f)
                    continue;
                if (other.Phase == State.Stagger || other.Phase == State.Recovery)
                    continue;

                float otherDeltaX = target.transform.position.x - other.body.position.x;
                if (Mathf.Sign(otherDeltaX) == mySide && Mathf.Abs(otherDeltaX) + 0.35f < myDist && Mathf.Abs(otherDeltaX) < reach + 0.4f)
                    return true;
            }
            return false;
        }

        private bool HasLineOfSight(Vector2 targetPos)
        {
            Vector2 eye = body.position + Vector2.up * 1.25f;
            Vector2 chest = targetPos + Vector2.up * 0.8f;
            int count = Physics2D.Linecast(eye, chest, terrainFilter, losHits);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = losHits[i].collider;
                if (col == null || Ashbound.Player.OneWaySurface.IsOneWay(col)) continue;
                // Allow looking downward across thin ledge platforms directly beneath the guard's own feet.
                if (targetPos.y < body.position.y - 0.4f &&
                    col.bounds.max.y <= body.position.y + 0.12f &&
                    col.bounds.size.y < 1.2f)
                    continue;
                return false;
            }
            return true;
        }

        private bool HasFloorAhead(int dir)
        {
            Vector2 ahead = body.position + new Vector2(dir * 0.68f, 0.3f);
            return Physics2D.Raycast(ahead, Vector2.down, 0.78f, terrainMask);
        }

        private bool HasWallAhead(int dir)
        {
            Vector2 start = body.position + Vector2.up * 0.72f;
            return Ashbound.Player.OneWaySurface.Blocks(start, start + Vector2.right * dir * 0.65f, terrainMask, navigationHits);
        }

        private bool CanHopObstacle(int dir)
        {
            Vector2 start = body.position + Vector2.up * 1.9f;
            return !Ashbound.Player.OneWaySurface.Blocks(start, start + Vector2.right * dir * 0.85f, terrainMask, navigationHits);
        }

        private void UpdateGrounding()
        {
            int count = body.linearVelocityY > 0.05f ? 0 : bodyCollider.GetContacts(terrainFilter, contacts);
            isGrounded = false;
            for (int i = 0; i < count; i++)
            {
                if (contacts[i].normal.y >= 0.64f)
                {
                    isGrounded = true;
                    break;
                }
            }
        }

        private void FaceTarget()
        {
            if (target == null) return;
            float dx = target.transform.position.x - body.position.x;
            if (Mathf.Abs(dx) > 0.08f)
                facing = dx > 0f ? 1 : -1;
        }

        private void StopHorizontal() => body.linearVelocityX = 0f;

        private void LateUpdate()
        {
            if (model == null)
                return;

            if (isDyingVisual)
            {
                deathAnimTimer -= Time.deltaTime;
                if (deathAnimTimer <= 0f)
                {
                    model.enabled = false;
                    isDyingVisual = false;
                    enabled = false;
                    return;
                }

                float progress = 1f - (deathAnimTimer / 0.28f);
                if (deathSprites != null && deathSprites.Length > 0)
                {
                    int idx = Mathf.Clamp(Mathf.FloorToInt(progress * deathSprites.Length), 0, deathSprites.Length - 1);
                    if (deathSprites[idx] != null)
                        model.sprite = deathSprites[idx];
                }
                model.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - progress * 0.9f));
                return;
            }

            if (flashTimer > 0f)
            {
                flashTimer = Mathf.Max(0f, flashTimer - Time.deltaTime);
                SetFlash(flashTimer > 0f ? 1f : 0f, new Color(1f, 0.96f, 0.9f, 1f));
            }

            model.flipX = facing < 0;
            if (weapon != null)
                weapon.enabled = false;

            if (Phase == State.Telegraph)
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 38f);
                model.color = Color.Lerp(Color.white, new Color(1f, 0.72f, 0.36f), pulse);
            }
            else
            {
                model.color = Color.white;
            }

            UpdatePoseSprite();
        }

        private void UpdatePoseSprite()
        {
            Sprite chosen = idleSprite;
            switch (Phase)
            {
                case State.Telegraph:
                    if (telegraphSprite != null) chosen = telegraphSprite;
                    break;
                case State.Attack:
                    if (attackSprite != null) chosen = attackSprite;
                    break;
                case State.Recovery:
                    if (recoverSprite != null) chosen = recoverSprite;
                    break;
                case State.Stagger:
                    if (hurtSprite != null) chosen = hurtSprite;
                    break;
                default:
                    if (Mathf.Abs(body.linearVelocityX) > 0.2f && walkSprites != null && walkSprites.Length > 0)
                    {
                        float rate = Mathf.Abs(body.linearVelocityX) * 2.8f;
                        walkAnimTime = Mathf.Repeat(walkAnimTime + Time.deltaTime * rate, walkSprites.Length);
                        chosen = walkSprites[(int)walkAnimTime];
                    }
                    else
                    {
                        walkAnimTime = 0f;
                    }
                    break;
            }

            if (chosen != null)
                model.sprite = chosen;
            model.transform.localPosition = Vector3.up;
        }

        private void SetFlash(float amount, Color color)
        {
            if (model == null) return;
            if (propertyBlock == null)
                propertyBlock = new MaterialPropertyBlock();
            model.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat(FlashAmountId, amount);
            propertyBlock.SetColor(FlashColorId, color);
            model.SetPropertyBlock(propertyBlock);
        }
    }
}
