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
        internal float QueryRadius => radius;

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
            AshboundCombatVfx.SpawnStaffLaunch(transform.position, direction);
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
            var closest = CombatSweep.FirstHit(origin, radius, direction, distance, terrainLayer, owner,
                excludedTarget, contacts, out var target);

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
                AshboundCombatVfx.SpawnStaffTrail(origin - direction * 0.12f, kind == DamageKind.Split);
                nextTrail = Time.time + 0.036f;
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
                AshboundCombatVfx.BurstSparks(point, new Color(0.45f, 0.94f, 1f),
                    kind == DamageKind.Split ? 4 : 7, 1.8f, 4.4f, 0.85f * scale, 0.18f, -direction, 0.5f, -1.5f);
                Ashbound.Visuals.CombatLightPool.SpawnBurst(point, new Color(0.42f, 0.92f, 1f),
                    1.25f * scale, 0.25f, 2.8f, 0.14f);
                if (kind == DamageKind.Projectile) effects.Play(weapon.impactSound, 1.1f, 0.38f);
            }
            Destroy(gameObject);
        }
    }
}
