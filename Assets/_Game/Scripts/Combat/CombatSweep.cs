using System.Collections.Generic;
using Ashbound.Player;
using UnityEngine;

namespace Ashbound.Combat
{
    public static class CombatSweep
    {
        public static RaycastHit2D FirstHit(Vector2 origin, float radius, Vector2 direction, float distance,
            int terrainLayer, CombatHealth owner, CombatHealth excludedTarget, List<RaycastHit2D> contacts,
            out CombatHealth target, bool hitTargets = true)
        {
            var filter = new ContactFilter2D { useTriggers = true };
            Physics2D.CircleCast(origin, radius, direction, filter, contacts, distance);
            RaycastHit2D closest = default;
            target = null;
            foreach (var hit in contacts)
            {
                bool terrain = hit.collider.gameObject.layer == terrainLayer;
                if (terrain && OneWaySurface.IsOneWay(hit.collider)) continue;
                CombatHealth candidate = null;
                if (!terrain)
                {
                    if (!hitTargets || !hit.collider.TryGetComponent<Hurtbox>(out var hurtbox)) continue;
                    candidate = hurtbox.Health;
                    if (candidate == null || candidate == excludedTarget || !candidate.Alive ||
                        candidate.faction == owner.faction) continue;
                }

                if (closest.collider != null && (hit.distance > closest.distance ||
                    (hit.distance == closest.distance && !terrain))) continue;
                closest = hit;
                target = candidate;
            }
            return closest;
        }
    }
}
