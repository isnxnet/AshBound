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
        private bool circle, struck, began, lingeringArt, followOwner, stylized;
        private UnityEngine.Rendering.Universal.Light2D warningLight;
        internal bool Circular => circle;
        internal bool Lingering => began && Time.time >= activeUntil;
        internal bool Damaging => began && Time.time < expires &&
            !(struck && Time.time < activeUntil);
        private Vector2 ownerOffset;
        private float shockwaveFloor;
        private SpriteRenderer fallingDebris;
        private float fallDuration;
        public Vector2 Area => area;
        public bool DebugBounds { get; set; }
        public bool Warning => !began;
        public EnemyAttack Attack => attack;

        public static EnemyHazard Place(EnemyAttack attack, CombatHealth source, CombatHealth target,
            CombatFeedback feedback, Vector2 center, Vector2 motion, bool circle, Transform parent = null,
            float? warning = null, bool follow = false, Sprite debris = null, Vector2? size = null,
            bool stylized = false, bool groundWarning = false)
        {
            var field = Instantiate(attack.hazard, center, Quaternion.identity, parent != null ? parent : feedback.TransientRoot);
            field.Configure(attack, source, target, feedback, motion, circle, warning, follow, debris, size, stylized, groundWarning);
            return field;
        }

        private void Configure(EnemyAttack data, CombatHealth owner, CombatHealth victim,
            CombatFeedback effects, Vector2 velocity, bool circular, float? warning, bool follow, Sprite debris,
            Vector2? size, bool artistic, bool groundWarning)
        {
            source = owner;
            target = victim;
            targetBody = target.GetComponent<Collider2D>();
            feedback = effects;
            attack = data;
            motion = velocity;
            art.flipX = motion.x < 0f;
            circle = circular;
            followOwner = follow;
            ownerOffset = (Vector2)(transform.position - source.transform.position);
            area = size ?? data.area;
            stylized = artistic;
            terrain = LayerMask.GetMask("AshboundTerrain");
            shockwaveFloor = transform.position.y - area.y * 0.55f;
            activates = Time.time + (warning ?? data.warning);
            activeUntil = activates + data.active;
            expires = activeUntil + data.linger;
            nextDamage = activates;
            Paint(stylized ? null : data.warningSprite, 0.67f);
            if (groundWarning)
            {
                warningLight = Ashbound.Visuals.AshboundAtmosphere.CreatePointLight(transform, "Unstable stone",
                    Vector2.down * (area.y * .5f - .14f), data.accent, .42f, .04f, area.x * .54f, .49f);
                float duration = warning ?? data.warning;
                AshboundCombatVfx.BurstSparks(warningLight.transform.position, data.accent, 12,
                    .60f, 2.75f, .7f, duration, Vector2.up, .3f, -1.5f);
            }
            if (debris == null) return;
            var fragment = new GameObject("Falling masonry");
            fragment.transform.SetParent(transform, false);
            fallingDebris = fragment.AddComponent<SpriteRenderer>();
            fallingDebris.sharedMaterial = art.sharedMaterial;
            fallingDebris.sortingOrder = art.sortingOrder + 1;
            fallingDebris.sprite = debris;
            fallingDebris.enabled = false;
            fallDuration = Mathf.Min(0.43f, warning ?? data.warning);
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
                if (warningLight != null)
                    warningLight.intensity = .55f + Mathf.Sin(Time.time * 11f) * .36f;
                if (fallingDebris != null && Time.time >= activates - fallDuration)
                {
                    fallingDebris.enabled = true;
                    float remaining = (activates - Time.time) / fallDuration;
                    fallingDebris.transform.localPosition = Vector3.up * (remaining * (7f + 3f * remaining));
                }
                return;
            }

            if (followOwner) transform.position = (Vector2)source.transform.position + ownerOffset;
            if (!began)
            {
                began = true;
                if (fallingDebris != null) fallingDebris.enabled = false;
                if (warningLight != null)
                {
                    warningLight.enabled = false;
                    AshboundCombatVfx.BurstSparks((Vector2)transform.position - Vector2.up * (area.y * .5f),
                        attack.accent, 13, 1.3f, 5.5f, .9f, .37f, Vector2.up, .5f, -5f);
                }
                Paint(stylized ? null : attack.impactSprite, 0.84f);
                feedback.Play(attack.impactCue, 1f, 0.62f);
            }
            if (motion.sqrMagnitude > 0f && !Advance()) return;

            bool lingering = Time.time >= activeUntil;
            if (lingering && !lingeringArt)
            {
                lingeringArt = true;
                if (!stylized) Paint(attack.lingerSprite != null ? attack.lingerSprite : attack.warningSprite, 0.64f);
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
            var support = Physics2D.Raycast(next + leading, Vector2.down, area.y * 0.55f + 0.4f, terrain);
            if (Physics2D.Linecast(point + leading, next + leading, terrain).collider != null || !support ||
                (attack.kind == EnemyAttackKind.Shockwave && Mathf.Abs(support.point.y - shockwaveFloor) > 0.16f))
            {
                Destroy(gameObject);
                return false;
            }
            transform.position = next;
            return true;
        }

        private void OnDrawGizmos()
        {
            if (!DebugBounds) return;
            Gizmos.color = Warning ? Color.yellow : Color.red;
            if (circle) Gizmos.DrawWireSphere(transform.position, area.x * 0.5f);
            else Gizmos.DrawWireCube(transform.position, area);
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
