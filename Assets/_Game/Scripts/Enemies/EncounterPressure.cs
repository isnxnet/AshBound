using System.Collections.Generic;
using Ashbound.Combat;
using UnityEngine;

namespace Ashbound.Enemies
{
    public sealed class EncounterPressure
    {
        private readonly List<CombatHealth> enemies = new(5);
        private CombatHealth major;
        private float majorUntil, nextAttack;

        public void Register(CombatHealth enemy) => enemies.Add(enemy);

        public void IgnoreBodies(CombatHealth actor, CombatHealth target)
        {
            var collider = actor.GetComponent<Collider2D>();
            if (target != null) Physics2D.IgnoreCollision(collider, target.GetComponent<Collider2D>());
            foreach (var enemy in enemies)
                if (enemy != null && enemy != actor && enemy.isActiveAndEnabled)
                    Physics2D.IgnoreCollision(collider, enemy.GetComponent<Collider2D>());
        }

        public bool Reserve(CombatHealth actor, EnemyAttack attack)
        {
            if (Time.time < nextAttack) return false;
            if (attack.IsMajor && major != null && major.Alive && Time.time < majorUntil) return false;
            nextAttack = Time.time + 0.20f;
            if (attack.IsMajor)
            {
                major = actor;
                majorUntil = Time.time + attack.Reservation;
            }
            return true;
        }

        public Vector2 Separation(CombatHealth actor)
        {
            Vector2 position = actor.transform.position;
            Vector2 result = Vector2.zero;
            foreach (var enemy in enemies)
            {
                if (enemy == null || enemy == actor || !enemy.Alive) continue;
                Vector2 delta = position - (Vector2)enemy.transform.position;
                float distance = delta.magnitude;
                if (distance < 1.2f)
                    result += (distance > 0.01f ? delta / distance : Vector2.right) * (1.2f - distance);
            }
            return Vector2.ClampMagnitude(result, 1f);
        }
    }
}
