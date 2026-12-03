using System.Collections.Generic;
using UnityEngine;

namespace Ashbound.Player
{
    public static class OneWaySurface
    {
        public static bool IsOneWay(Collider2D shape) =>
            shape != null && shape.usedByEffector && shape.TryGetComponent<PlatformEffector2D>(out _);

        public static void Enable(BoxCollider2D shape)
        {
            var effector = shape.gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.useOneWayGrouping = true;
            effector.surfaceArc = 150f;
            effector.useSideFriction = false;
            effector.useSideBounce = false;
            shape.usedByEffector = true;
        }

        public static bool Blocks(Vector2 from, Vector2 to, int mask, List<RaycastHit2D> hits) =>
            BlocksCircle(from, 0f, to - from, (to - from).magnitude, mask, hits);

        public static bool BlocksCircle(Vector2 from, float radius, Vector2 direction, float distance,
            int mask, List<RaycastHit2D> hits)
        {
            if (distance < 0.001f) return false;
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(mask);
            if (radius > 0f)
                Physics2D.CircleCast(from, radius, direction.normalized, filter, hits, distance);
            else
                Physics2D.Raycast(from, direction.normalized, filter, hits, distance);
            foreach (var hit in hits)
                if (!IsOneWay(hit.collider)) return true;
            return false;
        }
    }
}
