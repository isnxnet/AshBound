using System.Collections.Generic;
using UnityEngine;

namespace Ashbound.Combat
{
    public sealed class MeleeHitbox : MonoBehaviour
    {
        public SpriteRenderer slash;
        public Sprite[] horizontalSlashFrames;
        public Sprite[] domeSlashFrames;
        public float originHeight = 0.8f;

        private readonly HashSet<CombatHealth> struck = new();
        private readonly List<Collider2D> overlaps = new(16);
        private readonly ContactFilter2D filter = new() { useTriggers = true };
        private CombatHealth owner;
        private int terrainMask;
        private readonly System.Collections.Generic.List<RaycastHit2D> terrainHits = new(8);
        private SlashEffect slashEffect;
        private Vector2 direction;
        private Vector2 size;
        private float reach;
        private float angle;

        public bool Active { get; private set; }
        public Vector2 Origin => (Vector2)transform.position + Vector2.up * originHeight;
        private Vector2 Center => Origin + direction * (reach * 0.5f + (direction == Vector2.down ? 0.08f : 0f));

        internal Vector2 QueryCenter => Center;
        internal Vector2 QuerySize => size;
        internal float QueryAngle => angle;

        public struct HitResult
        {
            public int HitCount;
            public bool KilledAny;
            public Vector2 LastHitPoint;
        }

        private void Awake()
        {
            owner = GetComponent<CombatHealth>();
            terrainMask = LayerMask.GetMask("AshboundTerrain");
            EnsureSlashEffect();
        }

        private void EnsureSlashEffect()
        {
            if (slashEffect == null && slash != null)
            {
                slashEffect = slash.GetComponent<SlashEffect>();
                if (slashEffect == null)
                    slashEffect = slash.gameObject.AddComponent<SlashEffect>();
                slashEffect.Setup(slash);
            }
        }

        public void Begin(
            Vector2 aim,
            float length,
            float width,
            bool reverse = false,
            float visualDuration = 0.14f,
            Color? tint = null,
            Sprite[] weaponFrames = null)
        {
            EnsureSlashEffect();
            struck.Clear();
            direction = aim.sqrMagnitude > 0.001f ? aim.normalized : Vector2.right;
            reach = length;
            size = new Vector2(length, width);
            angle = Vector2.SignedAngle(Vector2.right, direction);
            Active = true;

            if (slash == null)
                return;

            bool useDome = Mathf.Abs(direction.y) > 0.5f && domeSlashFrames != null && domeSlashFrames.Length > 0;
            Sprite[] frames = weaponFrames != null && weaponFrames.Length > 0 ? weaponFrames : useDome
                ? domeSlashFrames
                : (horizontalSlashFrames != null && horizontalSlashFrames.Length > 0
                    ? horizontalSlashFrames
                    : new[] { slash.sprite });

            if (slashEffect != null)
            {
                slashEffect.Play(
                    frames,
                    Center,
                    angle,
                    size,
                    reverse,
                    visualDuration,
                    tint ?? Color.white);
            }
            else
            {
                slash.transform.position = Center;
                slash.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                slash.transform.localScale = new Vector3(
                    length / Mathf.Max(0.01f, slash.sprite.bounds.size.x),
                    width / Mathf.Max(0.01f, slash.sprite.bounds.size.y),
                    1f);
                slash.flipY = reverse;
                slash.enabled = true;
            }
        }

        public bool Sample(int damage, float shove)
        {
            return SampleHits(damage, shove).HitCount > 0;
        }

        public HitResult SampleHits(int damage, float shove, bool isPogo = false, bool isHeavy = false,
            WeaponDefinition weapon = null, AttackToken attack = null)
        {
            HitResult result = default;
            if (!Active || owner == null || !owner.Alive)
                return result;

            Physics2D.OverlapBox(Center, size, angle, filter, overlaps);
            for (int i = 0; i < overlaps.Count; i++)
            {
                Collider2D col = overlaps[i];
                if (!col.TryGetComponent<Hurtbox>(out var hurt) || hurt.Health == null || struck.Contains(hurt.Health))
                    continue;

                if (direction == Vector2.down && col.bounds.min.y > Origin.y + 0.12f)
                    continue;

                Vector2 probePoint = Origin + direction * (reach * 0.45f);
                Vector2 hitPoint = col.ClosestPoint(probePoint);
                if ((hitPoint - probePoint).sqrMagnitude < 0.0001f)
                    hitPoint = col.bounds.center;

                // Preserve vertical slash and pogo behavior across ledge lips.
                if (Mathf.Abs(direction.x) > 0.5f &&
                    Ashbound.Player.OneWaySurface.Blocks(Origin, hitPoint, terrainMask, terrainHits))
                    continue;

                Vector2 legacyImpulse = direction * shove + Vector2.up * 1.8f;
                var strike = new Strike(owner, damage, legacyImpulse, direction, shove, hitPoint, isPogo, isHeavy, weapon,
                    weapon != null ? DamageKind.Melee : DamageKind.Other, attack);
                if (hurt.Health.Receive(strike))
                {
                    struck.Add(hurt.Health);
                    result.HitCount++;
                    result.LastHitPoint = hitPoint;
                    if (!hurt.Health.Alive)
                        result.KilledAny = true;
                }
            }

            return result;
        }

        public void End(bool hideSlashImmediately = false)
        {
            Active = false;
            if (hideSlashImmediately)
            {
                if (slashEffect != null)
                    slashEffect.Stop();
                else if (slash != null)
                    slash.enabled = false;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (!Active)
                return;
            Gizmos.color = Color.yellow;
            Gizmos.matrix = Matrix4x4.TRS(Center, Quaternion.Euler(0f, 0f, angle), Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
