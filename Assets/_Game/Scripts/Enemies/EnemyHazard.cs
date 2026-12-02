using Ashbound.Combat;
using UnityEngine;

namespace Ashbound.Enemies
{
    public sealed class EnemyHazard : MonoBehaviour
    {
        public SpriteRenderer art;
        private CombatHealth source, target;
        private CombatFeedback feedback;
        private EnemyAttack attack;
        private Collider2D targetBody;
        private Vector2 area, motion;
        private float activates, activeUntil, expires, nextDamage;
        private int terrain;
        private bool circle, struck, began, lingeringArt;
        public bool Warning => !began;
        public EnemyAttack Attack => attack;

        public static EnemyHazard Place(EnemyAttack attack, CombatHealth source, CombatHealth target,
            CombatFeedback feedback, Vector2 center, Vector2 motion, bool circle)
        {
            var field = Instantiate(attack.hazard, center, Quaternion.identity, feedback.TransientRoot);
            field.Configure(attack, source, target, feedback, motion, circle);
            return field;
        }

        private void Configure(EnemyAttack data, CombatHealth owner, CombatHealth victim,
            CombatFeedback effects, Vector2 velocity, bool circular)
        {
            source = owner;
            target = victim;
            targetBody = target.GetComponent<Collider2D>();
            feedback = effects;
            attack = data;
            motion = velocity;
            art.flipX = motion.x < 0f;
            circle = circular;
            area = data.area;
            terrain = LayerMask.GetMask("AshboundTerrain");
            activates = Time.time + data.warning;
            activeUntil = activates + data.active;
            expires = activeUntil + data.linger;
            nextDamage = activates;
            Paint(data.warningSprite, 0.67f);
        }

        private void Paint(Sprite sprite, float alpha)
        {
            art.sprite = sprite;
            if (sprite == null) return;
            art.transform.localScale = new Vector3(area.x / sprite.bounds.size.x, area.y / sprite.bounds.size.y, 1f);
            Color tint = attack.accent;
            tint.a = alpha;
            art.color = tint;
        }

        private void FixedUpdate()
        {
            if (source == null || !source.Alive || target == null || !target.Alive || Time.time >= expires)
            {
                Destroy(gameObject);
                return;
            }

            if (Time.time < activates)
            {
                Color tint = art.color;
                tint.a = 0.63f + Mathf.Sin(Time.time * 12f) * 0.18f;
                art.color = tint;
                return;
            }

            if (!began)
            {
                began = true;
                Paint(attack.impactSprite, 0.84f);
                feedback.Play(attack.impactCue, 1f, 0.62f);
            }
            if (motion.sqrMagnitude > 0f && !Advance()) return;

            bool lingering = Time.time >= activeUntil;
            if (lingering && !lingeringArt)
            {
                lingeringArt = true;
                Paint(attack.lingerSprite != null ? attack.lingerSprite : attack.warningSprite, 0.64f);
            }

            if (Time.time < nextDamage || (struck && !lingering) || !OverlapsTarget()) return;
            Vector2 center = transform.position;
            Vector2 contact = targetBody.ClosestPoint(center);
            if (Physics2D.Linecast(center, contact, terrain).collider != null) return;
            Vector2 direction = ((Vector2)targetBody.bounds.center - center).normalized;
            if (target.Receive(new Strike(source, lingering ? 1 : attack.damage, direction * attack.knockback,
                direction, attack.knockback, contact)))
            {
                struck = true;
                nextDamage = Time.time + attack.tick;
            }
        }

        private bool Advance()
        {
            Vector2 point = transform.position;
            Vector2 next = point + motion * Time.fixedDeltaTime;
            Vector2 leading = Vector2.right * Mathf.Sign(motion.x) * area.x * 0.46f;
            if (Physics2D.Linecast(point + leading, next + leading, terrain).collider != null ||
                Physics2D.Raycast(next + leading, Vector2.down, area.y * 0.55f + 0.4f, terrain).collider == null)
            {
                Destroy(gameObject);
                return false;
            }
            transform.position = next;
            return true;
        }

        private bool OverlapsTarget()
        {
            if (targetBody == null || !targetBody.enabled) return false;
            Vector2 center = transform.position;
            if (circle)
                return (targetBody.ClosestPoint(center) - center).sqrMagnitude <= area.x * area.x * 0.25f;
            var hit = new Rect(center - area * 0.5f, area);
            var bounds = targetBody.bounds;
            return hit.Overlaps(new Rect(bounds.min, bounds.size));
        }
    }
}
