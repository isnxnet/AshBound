using UnityEngine;

namespace Ashbound.Combat
{
    public sealed class PrisonGuard : MonoBehaviour
    {
        public enum State { Patrol, Approach, Telegraph, Attack, Recovery, Stagger, Dead }
        public CombatHealth target;
        public CombatFeedback effects;
        public SpriteRenderer model, weapon;
        public float sight = 7f, speed = 2.1f, patrolRadius = 1.15f, reach = 1.55f;
        public float anticipation = 0.58f, activeTime = 0.14f, recovery = 0.68f, stagger = 0.19f;
        public int damage = 1;
        public float knockback = 6f;
        public State Phase { get; private set; }
        private int facing = -1;
        private float home, timer, flashUntil;
        private Rigidbody2D body;
        private CombatHealth health;
        private MeleeHitbox hitbox;
        private int terrain;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<CombatHealth>();
            hitbox = GetComponent<MeleeHitbox>();
            terrain = LayerMask.GetMask("AshboundTerrain");
            home = transform.position.x;
            health.Damaged += Hurt;
            health.Died += Die;
        }

        private void Start() => Physics2D.IgnoreCollision(GetComponent<Collider2D>(), target.GetComponent<Collider2D>());

        private void Hurt(Strike strike)
        {
            hitbox.End();
            Phase = State.Stagger;
            timer = stagger;
            flashUntil = Time.time + 0.13f;
            body.linearVelocity = strike.Impulse;
            effects.Impact(hitbox.Origin, health.Alive);
        }

        private void Die()
        {
            Phase = State.Dead;
            hitbox.End();
            body.simulated = false;
            model.enabled = weapon.enabled = false;
            effects.Burst(hitbox.Origin, true);
            enabled = false;
        }

        private void FixedUpdate()
        {
            timer -= Time.fixedDeltaTime;
            if (!target.Alive)
            {
                Stop();
                hitbox.End();
                Phase = State.Patrol;
                return;
            }
            switch (Phase)
            {
                case State.Telegraph:
                    if (timer <= 0)
                    {
                        Phase = State.Attack;
                        timer = activeTime;
                        hitbox.Begin(Vector2.right * facing, reach, 0.85f);
                        effects.Play(effects.swing, 0.68f);
                        hitbox.Sample(damage, knockback);
                    }
                    break;
                case State.Attack:
                    hitbox.Sample(damage, knockback);
                    if (timer <= 0)
                    {
                        hitbox.End();
                        Phase = State.Recovery;
                        timer = recovery;
                    }
                    break;
                case State.Stagger:
                case State.Recovery:
                    if (timer <= 0) Phase = State.Approach;
                    break;
                default:
                    Navigate();
                    break;
            }
        }

        private void Navigate()
        {
            Vector2 delta = (Vector2)target.transform.position - body.position;
            bool sees = Mathf.Abs(delta.x) <= sight && Mathf.Abs(delta.y) <= 2.4f;
            Phase = sees ? State.Approach : State.Patrol;
            if (sees && Mathf.Abs(delta.x) > 0.04f)
                facing = delta.x > 0 ? 1 : -1;
            if (sees && Mathf.Abs(delta.x) < reach - 0.1f && Mathf.Abs(delta.y) < 1.1f)
            {
                Stop();
                Phase = State.Telegraph;
                timer = anticipation;
                return;
            }
            if (!sees && (body.position.x - home) * facing > patrolRadius) facing *= -1;
            Vector2 ahead = body.position + new Vector2(facing * 0.65f, 0.3f);
            bool safe = Physics2D.Raycast(ahead, Vector2.down, 0.72f, terrain) &&
                !Physics2D.Raycast(body.position + Vector2.up * 0.7f, Vector2.right * facing, 0.65f, terrain);
            if (!safe && !sees) facing *= -1;
            body.linearVelocityX = safe ? facing * speed * (sees ? 1f : 0.35f) : 0f;
        }

        private void Stop() => body.linearVelocityX = 0;

        private void LateUpdate()
        {
            model.flipX = facing < 0;
            model.color = Time.time < flashUntil ? new Color(1, 0.54f, 0.48f) :
                Phase == State.Telegraph ? new Color(1f, 0.68f, 0.36f) : Color.white;
            float bob = Mathf.Abs(body.linearVelocityX) > 0.1f ? Mathf.Abs(Mathf.Sin(Time.time * 10)) * 0.055f : 0f;
            model.transform.localPosition = Vector2.up * (1f + bob);
            float angle = Phase == State.Telegraph ? 115f : Phase == State.Attack ? -7f : 55f;
            weapon.transform.localPosition = new Vector2(facing * 0.33f, 0.95f + bob);
            weapon.transform.rotation = Quaternion.Euler(0, 0, facing > 0 ? angle : 180f - angle);
        }
    }
}
