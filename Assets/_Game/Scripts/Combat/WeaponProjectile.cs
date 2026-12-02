using System.Collections.Generic;
using UnityEngine;

namespace Ashbound.Combat
{
    public sealed class WeaponProjectile : MonoBehaviour
    {
        private readonly List<RaycastHit2D> contacts = new(8);
        private CombatHealth owner;
        private CombatFeedback effects;
        private WeaponDefinition weapon;
        private Vector2 direction;
        private float remainingDistance, remainingTime, nextTrail;
        private int terrainLayer;
        private DamageKind kind;
        private int damage;
        private float radius;
        private AttackToken attack;
        private CombatHealth excludedTarget;
        private Sprite impactSprite;

        public DamageKind Kind => kind;

        public void Launch(CombatHealth source, CombatFeedback feedback, WeaponDefinition definition, Vector2 aim,
            AttackToken parent = null)
        {
            owner = source;
            effects = feedback;
            weapon = definition;
            direction = aim.normalized;
            kind = DamageKind.Projectile;
            damage = definition.damage;
            radius = definition.projectileRadius;
            attack = parent;
            impactSprite = definition.impactSprite;
            remainingDistance = weapon.projectileRange;
            remainingTime = weapon.projectileLifetime;
            terrainLayer = LayerMask.NameToLayer("AshboundTerrain");
            transform.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.right, direction));
        }

        public void LaunchFragment(Strike parent, CombatFeedback feedback, Vector2 aim, int fragmentDamage,
            CombatHealth excluded, Sprite fragmentImpact)
        {
            Launch(parent.Source, feedback, parent.Weapon, aim);
            kind = DamageKind.Split;
            damage = fragmentDamage;
            radius *= 0.65f;
            remainingDistance *= 0.66f;
            remainingTime *= 0.75f;
            excludedTarget = excluded;
            impactSprite = fragmentImpact != null ? fragmentImpact : parent.Weapon.impactSprite;
            transform.localScale *= 0.65f;
        }

        private void FixedUpdate()
        {
            if (owner == null || !owner.Alive)
            {
                Destroy(gameObject);
                return;
            }

            float dt = Mathf.Min(Time.fixedDeltaTime, remainingTime);
            float distance = Mathf.Min(remainingDistance, dt * weapon.projectileSpeed);
            Vector2 origin = transform.position;
            var filter = new ContactFilter2D { useTriggers = true };
            Physics2D.CircleCast(origin, radius, direction, filter, contacts, distance);

            RaycastHit2D closest = default;
            CombatHealth target = null;
            foreach (var contact in contacts)
            {
                bool isTerrain = contact.collider.gameObject.layer == terrainLayer;
                CombatHealth candidate = null;
                if (!isTerrain)
                {
                    if (!contact.collider.TryGetComponent<Hurtbox>(out var hurtbox)) continue;
                    candidate = hurtbox.Health;
                    if (candidate == null || candidate == excludedTarget || !candidate.Alive ||
                        candidate.faction == owner.faction) continue;
                }

                if (closest.collider != null && (contact.distance > closest.distance ||
                    (contact.distance == closest.distance && !isTerrain))) continue;
                closest = contact;
                target = candidate;
            }

            if (closest.collider != null)
            {
                enabled = false;
                Impact(closest, target);
                return;
            }

            transform.position = origin + direction * distance;
            remainingDistance -= distance;
            remainingTime -= dt;
            if (remainingDistance <= 0f || remainingTime <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (Time.time >= nextTrail)
            {
                effects.WeaponEffect(impactSprite, origin - direction * 0.15f, direction, 0.06f, 0.18f);
                nextTrail = Time.time + 0.042f;
            }
        }

        private void Impact(RaycastHit2D hit, CombatHealth target)
        {
            Vector2 point = hit.distance > 0f ? hit.point : (Vector2)transform.position;
            float shove = kind == DamageKind.Projectile ? weapon.knockback : 0f;
            var strike = new Strike(owner, damage, direction * shove, direction, shove, point,
                weapon: weapon, kind: kind, attack: attack);
            bool hitEnemy = target != null && target.Receive(strike);
            if (hitEnemy && kind == DamageKind.Projectile)
            {
                effects.ImpactStrike(point, direction, !target.Alive, false, false,
                    target.Alive ? weapon.hitStop : weapon.killHitStop,
                    weapon.cameraShake, weapon.cameraImpulse, weapon);
            }
            else
            {
                float scale = kind == DamageKind.Split ? 0.55f : 1f;
                effects.WeaponEffect(impactSprite, point, direction, 0.14f, scale);
                if (kind == DamageKind.Projectile) effects.Play(weapon.impactSound, 1.1f, 0.38f);
            }
            Destroy(gameObject);
        }
    }
}
