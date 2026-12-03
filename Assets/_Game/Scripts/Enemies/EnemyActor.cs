using System.Collections.Generic;
using Ashbound.Combat;
using Ashbound.Player;
using Ashbound.Relics;
using UnityEngine;

namespace Ashbound.Enemies
{
    [DisallowMultipleComponent, RequireComponent(typeof(CombatHealth), typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class EnemyActor : MonoBehaviour
    {
        public enum Phase { Idle, Position, Telegraph, Attack, Recover, Stagger, Dead }

        public EnemyDefinition definition;
        public SpriteRenderer model;
        public Phase State { get; private set; }
        public EnemyAttack CurrentAttack { get; private set; }
        internal CombatHealth Target => target;
        public Vector2 CommittedPoint { get; private set; }
        public float MovementScale => Status == null ? 1f :
            Mathf.Lerp(Status.MovementScale, 1f, definition.slowResistance);
        internal EnemyStatus Status { get; set; }

        private CombatHealth health, target;
        private CombatFeedback feedback;
        private Rigidbody2D body;
        private Collider2D shape, targetShape;
        private EncounterPressure pressure;
        private IReadOnlyList<BoxCollider2D> roomWalkways;
        private Rect room;
        private Vector2 home, aim;
        private float stateUntil, readyAt, strideTime, lastNear, poise;
        private int terrain, terrainLayer, facing = 1, attackIndex;
        private bool diveHit;
        private readonly List<RaycastHit2D> diveContacts = new(8);
        private readonly List<RaycastHit2D> terrainHits = new(8);
        private float obstacleSide;
        private readonly List<SpriteRenderer> warnings = new(6);

        private Vector2 Center => shape.bounds.center;

        public void Configure(CombatHealth victim, CombatFeedback effects, EncounterPressure coordinator, Rect limits, float offset,
            IReadOnlyList<BoxCollider2D> walkways = null)
        {
            target = victim;
            targetShape = target.GetComponent<Collider2D>();
            feedback = effects;
            pressure = coordinator;
            room = limits;
            roomWalkways = walkways;
            home = transform.position;
            readyAt = Time.time + 0.45f + offset;
        }

        private void Awake()
        {
            health = GetComponent<CombatHealth>();
            body = GetComponent<Rigidbody2D>();
            shape = GetComponent<Collider2D>();
            terrainLayer = LayerMask.NameToLayer("AshboundTerrain");
            terrain = 1 << terrainLayer;
            health.Damaged += Hurt;
            health.Died += Die;
        }

        private void Start()
        {
            pressure?.IgnoreBodies(health, target);
            if (!definition.Flying || roomWalkways == null) return;
            foreach (var deck in roomWalkways) Physics2D.IgnoreCollision(shape, deck);
        }

        private void OnDestroy()
        {
            health.Damaged -= Hurt;
            health.Died -= Die;
        }

        private void FixedUpdate()
        {
            if (State == Phase.Dead || target == null || !target.Alive) return;
            float now = Time.time;
            if (!room.Contains(body.position) && (body.position.y < room.yMin - 0.5f ||
                body.position.y > room.yMax + 0.5f || body.position.x < room.xMin - 0.5f || body.position.x > room.xMax + 0.5f))
            {
                body.position = home;
                body.linearVelocity = Vector2.zero;
                Enter(Phase.Recover, 0.45f);
                if (Debug.isDebugBuild) Debug.Log(definition.title + " recovered to its authored spawn.", this);
                return;
            }

            switch (State)
            {
                case Phase.Telegraph:
                    Brake();
                    if (now >= stateUntil) Execute();
                    return;
                case Phase.Attack:
                    if (CurrentAttack.kind == EnemyAttackKind.Dive && now < stateUntil && StepDive()) return;
                    if (now >= stateUntil || CurrentAttack.kind == EnemyAttackKind.Dive)
                    {
                        Enter(Phase.Recover, CurrentAttack.recovery);
                        Brake();
                    }
                    return;
                case Phase.Recover:
                case Phase.Stagger:
                    Brake(State == Phase.Stagger ? 18f : 28f);
                    if (now >= stateUntil) Enter(Phase.Position);
                    return;
                default:
                    Position();
                    return;
            }
        }

        private void Position()
        {
            Vector2 point = targetShape.bounds.center;
            Vector2 delta = point - Center;
            bool clear = !Blocked(Center, point);
            if (clear && delta.magnitude <= definition.sight) lastNear = Time.time + 1.35f;
            bool aware = (delta.magnitude <= definition.sight && (clear || definition.kind == EnemyKind.Bomber)) ||
                Time.time < lastNear;
            if (!aware)
            {
                Enter(Phase.Idle);
                if (definition.Flying)
                    FlyToward(home + Vector2.up * (Mathf.Sin(Time.time * 2.4f) * 0.14f));
                else Brake();
                return;
            }

            Enter(Phase.Position);
            if (Time.time >= readyAt && StartAnyAttack(point, delta, clear)) return;

            Vector2 separation = pressure.Separation(health);
            if (definition.Flying)
            {
                var goal = new Vector2(point.x - Mathf.Sign(delta.x) * 1.5f,
                    Mathf.Clamp(target.transform.position.y + 2.15f, 0.85f, room.yMax - 1.8f));
                FlyToward(goal + separation);
                return;
            }

            float gap = Mathf.Abs(delta.x);
            float horizontal = Mathf.Sign(delta.x);
            if (definition.Heavy)
                MoveGround(gap > definition.preferredDistance ? horizontal : 0f, false);
            else if (gap < Mathf.Max(1.7f, definition.preferredDistance - 2.2f) && clear && Time.time + 0.22f < readyAt)
                MoveGround(-horizontal, false);
            else if (gap > definition.preferredDistance + 1.05f || !clear)
                MoveGround(horizontal, !clear && delta.y < -1.5f);
            else
                MoveGround(separation.x * 0.5f, false);
        }

        private bool StartAnyAttack(Vector2 point, Vector2 delta, bool clear)
        {
            var attacks = definition.attacks;
            for (int i = 0; i < attacks.Length; i++)
            {
                int index = (attackIndex + i) % attacks.Length;
                var attack = attacks[index];
                if (delta.magnitude < attack.minRange || delta.magnitude > attack.range) continue;
                if (attack.kind == EnemyAttackKind.Dive && delta.y > 0.65f) continue;
                if (definition.Heavy && (Mathf.Abs(delta.y) > 0.9f || !Grounded())) continue;
                if (attack.kind == EnemyAttackKind.Bomb ? !LobPath(point, attack) : !clear) continue;
                if (!pressure.Reserve(health, attack)) return false;
                attackIndex = (index + 1) % attacks.Length;
                CurrentAttack = attack;
                CommittedPoint = point;
                if (Mathf.Abs(delta.x) > 0.14f) facing = delta.x >= 0 ? 1 : -1;
                aim = delta.normalized;
                Enter(Phase.Telegraph, attack.anticipation);
                Telegraph(attack);
                return true;
            }
            return false;
        }

        private Vector2 Muzzle => Center + Vector2.right * (facing * shape.bounds.extents.x * 0.74f);
        private Vector2 SweepCenter => Center + Vector2.right * (facing * CurrentAttack.area.x * 0.52f);
        private Vector2 FloorOrigin => body.position + Vector2.up * (CurrentAttack.area.y * 0.55f);

        private void Telegraph(EnemyAttack attack)
        {
            feedback.Play(attack.prepareCue, 1f, 0.56f);
            if (attack.kind == EnemyAttackKind.Bomb)
            {
                Vector2 origin = Muzzle;
                Vector2 velocity = EnemyProjectile.LobVelocity(origin, CommittedPoint, attack);
                for (int i = 1; i <= 5; i++)
                {
                    float t = i * 0.09f;
                    Vector2 point = origin + velocity * t + Vector2.down * (0.5f * attack.gravity * t * t);
                    warnings.Add(feedback.WeaponEffect(attack.projectileSprite, point, Vector2.right, attack.anticipation, 0.19f));
                }
            }
            else if (attack.kind == EnemyAttackKind.Sweep)
                warnings.Add(feedback.WeaponEffect(attack.warningSprite, SweepCenter, Vector2.right, attack.anticipation, footprint: attack.area));
            else if (attack.kind == EnemyAttackKind.Shockwave)
                warnings.Add(feedback.WeaponEffect(attack.warningSprite, FloorOrigin, Vector2.right, attack.anticipation,
                    footprint: new Vector2(attack.area.x * 1.5f, attack.area.y)));
            else
                warnings.Add(feedback.WeaponEffect(attack.warningSprite, Muzzle + aim * 0.65f, aim,
                    attack.anticipation, attack.kind == EnemyAttackKind.Dive ? 0.68f : 0.5f));
        }

        private void ClearWarnings()
        {
            foreach (var warning in warnings)
                if (warning != null) Destroy(warning.gameObject);
            warnings.Clear();
        }

        private void Execute()
        {
            ClearWarnings();
            var attack = CurrentAttack;
            Enter(Phase.Attack, attack.active);
            readyAt = Time.time + attack.active + attack.recovery + attack.cooldown;
            feedback.Play(attack.releaseCue, 1f, 0.62f);
            switch (attack.kind)
            {
                case EnemyAttackKind.Arrow:
                case EnemyAttackKind.Bolt:
                case EnemyAttackKind.Bomb:
                    if ((CommittedPoint - Muzzle).sqrMagnitude > 0.24f)
                        EnemyProjectile.Fire(attack, health, target, feedback, Muzzle, CommittedPoint);
                    break;
                case EnemyAttackKind.Sweep:
                    EnemyHazard.Place(attack, health, target, feedback, SweepCenter, Vector2.zero, false);
                    break;
                case EnemyAttackKind.Shockwave:
                    EnemyHazard.Place(attack, health, target, feedback, FloorOrigin, Vector2.right * attack.speed, false);
                    EnemyHazard.Place(attack, health, target, feedback, FloorOrigin, Vector2.left * attack.speed, false);
                    break;
                case EnemyAttackKind.Rune:
                    var surface = Physics2D.Raycast(CommittedPoint, Vector2.down, 5.5f, terrain);
                    if (surface) EnemyHazard.Place(attack, health, target, feedback,
                        surface.point + Vector2.up * 0.31f, Vector2.zero, true);
                    break;
                case EnemyAttackKind.Dive:
                    diveHit = false;
                    break;
            }
        }

        private bool StepDive()
        {
            float step = CurrentAttack.speed * Mathf.Max(0.82f, MovementScale) * Time.fixedDeltaTime;
            var hit = CombatSweep.FirstHit(Center, shape.bounds.extents.y * 0.85f, aim, step, terrainLayer, health,
                null, diveContacts, out var victim, !diveHit);
            if (hit.collider != null && victim == null)
            {
                body.linearVelocity = Vector2.zero;
                return false;
            }
            if (victim != null)
            {
                diveHit = true;
                victim.Receive(new Strike(health, CurrentAttack.damage, aim * CurrentAttack.knockback,
                    aim, CurrentAttack.knockback, hit.point));
            }
            body.linearVelocity = aim * CurrentAttack.speed * Mathf.Max(0.82f, MovementScale);
            return true;
        }

        private bool Blocked(Vector2 from, Vector2 to) => OneWaySurface.Blocks(from, to, terrain, terrainHits);

        private bool LobPath(Vector2 point, EnemyAttack attack)
        {
            Vector2 origin = Muzzle;
            Vector2 velocity = EnemyProjectile.LobVelocity(origin, point, attack);
            float duration = EnemyProjectile.LobDuration(origin, point, attack);
            Vector2 previous = origin;
            for (int i = 1; i <= 8; i++)
            {
                float t = i * duration / 8f;
                Vector2 next = origin + velocity * t - Vector2.up * (attack.gravity * t * t * 0.5f);
                Vector2 step = next - previous;
                if (OneWaySurface.BlocksCircle(previous, attack.radius, step, step.magnitude, terrain, terrainHits)) return false;
                previous = next;
            }
            return true;
        }

        private bool Grounded() => body.linearVelocityY <= 0.1f && Physics2D.Raycast(body.position + Vector2.up * 0.1f, Vector2.down, 0.22f, terrain).collider != null;

        private void MoveGround(float intent, bool drop)
        {
            if (Mathf.Abs(intent) < 0.05f) { Brake(); return; }
            float direction = Mathf.Sign(intent);
            Vector2 toe = body.position + new Vector2(direction * (shape.bounds.extents.x + 0.14f), 0.19f);
            bool wall = Blocked(body.position + Vector2.up * 0.47f, toe + Vector2.up * 0.28f);
            bool floor = Physics2D.Raycast(toe, Vector2.down, drop ? 3.8f : 0.61f, terrain).collider != null;
            if (wall || !floor) { Brake(); return; }
            float speed = intent * definition.speed * MovementScale;
            body.linearVelocityX = Mathf.MoveTowards(body.linearVelocityX, speed, definition.acceleration * Time.fixedDeltaTime);
            facing = targetShape.bounds.center.x >= Center.x ? 1 : -1;
        }

        private void FlyToward(Vector2 goal)
        {
            goal.x = Mathf.Clamp(goal.x, room.xMin + 0.65f, room.xMax - 0.65f);
            goal.y = Mathf.Clamp(goal.y, room.yMin + 0.55f, room.yMax - 1.4f);
            Vector2 delta = goal - body.position;
            float radius = Mathf.Min(shape.bounds.extents.x, shape.bounds.extents.y) * 0.88f;
            Vector2 flight = Vector2.ClampMagnitude(delta * 2.8f, definition.speed) * MovementScale;
            if (flight.sqrMagnitude > 0.02f && BlockedFlight(flight, 0.55f))
            {
                Vector2 side = Vector2.Perpendicular(flight).normalized;
                if (obstacleSide == 0f) obstacleSide = BlockedFlight(side, 0.8f) ? -1f : 1f;
                side *= obstacleSide;
                if (BlockedFlight(side, 0.65f))
                {
                    side = -side;
                    obstacleSide = -obstacleSide;
                }
                flight = side * definition.speed * MovementScale * 0.68f;
            }
            else obstacleSide = 0f;

            bool BlockedFlight(Vector2 direction, float distance) =>
                OneWaySurface.BlocksCircle(Center, radius, direction, distance, terrain, terrainHits);
            body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, flight, definition.acceleration * Time.fixedDeltaTime);
            facing = targetShape.bounds.center.x >= Center.x ? 1 : -1;
        }

        private void Brake(float rate = 28f)
        {
            if (definition.Flying)
                body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, Vector2.zero, rate * Time.fixedDeltaTime);
            else body.linearVelocityX = Mathf.MoveTowards(body.linearVelocityX, 0f, rate * Time.fixedDeltaTime);
        }

        private void Enter(Phase phase, float duration = 0f)
        {
            State = phase;
            stateUntil = Time.time + duration;
        }

        private void Hurt(Strike strike)
        {
            if (!health.Alive || strike.IsRelicDamage) return;
            lastNear = Time.time + 1.35f;
            bool armored = CurrentAttack != null && CurrentAttack.armoredWindup &&
                (State == Phase.Telegraph || State == Phase.Attack);
            if (armored && !strike.IsHeavy) return;
            // A brief poise window lets staggered enemies regain agency under repeated hits.
            if (Time.time < poise) return;
            poise = Time.time + definition.stagger + 0.19f;
            Vector2 kick = strike.Direction * (strike.Knockback / definition.knockbackResistance);
            if (!definition.Flying) kick.y = Mathf.Clamp(kick.y, -3.2f, 4.5f);
            body.linearVelocity = Vector2.ClampMagnitude(kick, 10f);
            readyAt = Mathf.Max(readyAt, Time.time + definition.stagger + 0.22f);
            ClearWarnings();
            Enter(Phase.Stagger, definition.stagger * (strike.Weapon?.staggerScale ?? 1f));
        }

        private void Die()
        {
            ClearWarnings();
            Enter(Phase.Dead, 0.34f);
            body.linearVelocity = Vector2.zero;
            Vector2 spot = Center;
            body.simulated = false;
            feedback?.Play(definition.deathCue, 0.88f, 0.48f);
            feedback?.RewardBurst(spot, new Color(0.84f, 0.53f, 0.52f));
        }

        private void LateUpdate()
        {
            strideTime += Time.deltaTime * (definition.Flying ? 9f : Mathf.Abs(body.linearVelocity.x) * 3.6f);
            model.flipX = facing < 0;
            model.sprite = State switch
            {
                Phase.Telegraph => CurrentAttack.preparationPose != null ? CurrentAttack.preparationPose : definition.prepare,
                Phase.Attack => CurrentAttack.executionPose != null ? CurrentAttack.executionPose : definition.strike,
                Phase.Recover => definition.defend,
                Phase.Stagger => definition.hurt,
                Phase.Dead => definition.death,
                _ => Mathf.Repeat(strideTime, 2f) > 1f ? definition.stride : definition.idle
            };
            if (State == Phase.Dead)
            {
                Color tint = Color.white;
                tint.a = Mathf.Clamp01((stateUntil - Time.time) / 0.22f);
                model.color = tint;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (definition == null) return;
            Gizmos.color = new Color(0.9f, 0.7f, 0.4f, 0.45f);
            Gizmos.DrawWireSphere(transform.position, definition.sight);
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, definition.preferredDistance);
            if (State is Phase.Telegraph or Phase.Attack)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawLine(transform.position + Vector3.up, CommittedPoint);
            }
        }
    }
}
