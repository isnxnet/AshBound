using System.Collections.Generic;
using Ashbound.Combat;
using UnityEngine;

namespace Ashbound.Enemies
{
    public sealed class EnemyProjectile : MonoBehaviour
    {
        public SpriteRenderer art;
        private readonly List<RaycastHit2D> contacts = new(8);
        private CombatHealth source, target;
        private CombatFeedback feedback;
        private EnemyAttack attack;
        private Vector2 velocity;
        private float expires, distanceLeft, trailAt;
        private int terrain;
        public EnemyAttack Attack => attack;

        public static EnemyProjectile Fire(EnemyAttack attack, CombatHealth source, CombatHealth target,
            CombatFeedback feedback, Vector2 origin, Vector2 committedPoint)
        {
            var bolt = Instantiate(attack.projectile, origin, Quaternion.identity, feedback.TransientRoot);
            bolt.Launch(attack, source, target, feedback, committedPoint);
            return bolt;
        }

        private void Launch(EnemyAttack definition, CombatHealth owner, CombatHealth victim,
            CombatFeedback effects, Vector2 point)
        {
            attack = definition;
            source = owner;
            target = victim;
            feedback = effects;
            art.sprite = attack.projectileSprite;
            Vector2 delta = point - (Vector2)transform.position;
            if (attack.kind == EnemyAttackKind.Bomb)
            {
                velocity = LobVelocity(transform.position, point, attack);
            }
            else velocity = delta.normalized * attack.speed;
            expires = Time.time + attack.lifetime;
            distanceLeft = attack.range + 3f;
            terrain = LayerMask.NameToLayer("AshboundTerrain");
            Orient();
        }

        internal static Vector2 LobVelocity(Vector2 origin, Vector2 point, EnemyAttack attack)
        {
            Vector2 delta = point - origin;
            float flight = LobDuration(origin, point, attack);
            return delta / flight + Vector2.up * (0.5f * attack.gravity * flight);
        }

        internal static float LobDuration(Vector2 origin, Vector2 point, EnemyAttack attack) =>
            Mathf.Clamp(Mathf.Abs(point.x - origin.x) / attack.speed, 0.48f, 0.92f);

        private void Orient() => transform.rotation = Quaternion.Euler(0f, 0f,
            Vector2.SignedAngle(Vector2.right, velocity));

        private void FixedUpdate()
        {
            if (source == null || !source.Alive || target == null || !target.Alive)
            {
                Destroy(gameObject);
                return;
            }
            bool bomb = attack.kind == EnemyAttackKind.Bomb;
            Vector2 origin = transform.position;
            float dt = Time.fixedDeltaTime;
            Vector2 step = (velocity + Vector2.down * (attack.gravity * dt * 0.5f)) * dt;
            velocity.y -= attack.gravity * dt;
            float distance = step.magnitude;
            var hit = CombatSweep.FirstHit(origin, attack.radius, step.normalized, distance, terrain, source, null,
                contacts, out var victim, hitTargets: !bomb);
            if (hit.collider != null)
            {
                if (bomb)
                    EnemyHazard.Place(attack, source, target, feedback, hit.centroid + hit.normal * 0.08f, Vector2.zero, true);
                else
                {
                    Vector2 direction = velocity.normalized;
                    if (victim != null)
                        victim.Receive(new Strike(source, attack.damage, direction * attack.knockback,
                            direction, attack.knockback, hit.point));
                    feedback.WeaponEffect(attack.impactSprite, hit.point, direction, 0.14f, 0.42f);
                    feedback.Play(attack.impactCue, 1f, 0.45f);
                }
                Destroy(gameObject);
                return;
            }

            transform.position = origin + step;
            Orient();
            distanceLeft -= distance;
            if (Time.time >= expires || distanceLeft <= 0f)
            {
                if (bomb)
                {
                    var ground = Physics2D.Raycast(transform.position, Vector2.down, 5f, 1 << terrain);
                    if (ground.collider != null)
                        EnemyHazard.Place(attack, source, target, feedback, ground.point + Vector2.up * 0.24f, Vector2.zero, true);
                }
                Destroy(gameObject);
                return;
            }
            if (Time.time >= trailAt)
            {
                feedback.WeaponEffect(attack.projectileSprite, origin, velocity, 0.08f, 0.48f);
                trailAt = Time.time + 0.065f;
            }
        }
    }
}
