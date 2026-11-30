using System.Collections.Generic;
using UnityEngine;

namespace Ashbound.Combat
{
    public sealed class MeleeHitbox : MonoBehaviour
    {
        public SpriteRenderer slash;
        public float originHeight = 0.8f;
        private readonly HashSet<CombatHealth> struck = new();
        private readonly List<Collider2D> overlaps = new(12);
        private readonly ContactFilter2D filter = new() { useTriggers = true };
        private CombatHealth owner;
        private Vector2 direction, size;
        private float reach;
        public bool Active { get; private set; }
        public Vector2 Origin => (Vector2)transform.position + Vector2.up * originHeight;
        private Vector2 Center => Origin + direction * (reach * 0.5f);

        private void Awake() => owner = GetComponent<CombatHealth>();

        public void Begin(Vector2 aim, float length, float width, bool reverse = false)
        {
            struck.Clear();
            direction = aim;
            reach = length;
            size = new Vector2(length, width);
            slash.transform.position = Center;
            slash.transform.rotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.right, aim));
            slash.transform.localScale = new Vector3(length / slash.sprite.bounds.size.x,
                width / slash.sprite.bounds.size.y, 1);
            slash.flipY = reverse;
            slash.enabled = Active = true;
        }

        public bool Sample(int damage, float shove)
        {
            if (!Active || !owner.Alive)
                return false;
            Physics2D.OverlapBox(Center, size, slash.transform.eulerAngles.z, filter, overlaps);
            bool hit = false;
            foreach (var collider in overlaps)
            {
                if (!collider.TryGetComponent<Hurtbox>(out var hurt) || struck.Contains(hurt.Health))
                    continue;
                if (direction == Vector2.down && collider.bounds.center.y >= Origin.y)
                    continue;
                if (hurt.Health.Receive(new Strike(owner, damage, direction * shove + Vector2.up * 1.8f)))
                {
                    struck.Add(hurt.Health);
                    hit = true;
                }
            }
            return hit;
        }

        public void End()
        {
            Active = false;
            slash.enabled = false;
        }

        private void OnDrawGizmosSelected()
        {
            if (!Active) return;
            Gizmos.color = Color.yellow;
            Gizmos.matrix = Matrix4x4.TRS(Center, slash.transform.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
