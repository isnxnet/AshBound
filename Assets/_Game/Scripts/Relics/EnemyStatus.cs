using Ashbound.Combat;
using Ashbound.Enemies;
using UnityEngine;

namespace Ashbound.Relics
{
    public sealed class EnemyStatus : MonoBehaviour
    {
        private CombatHealth target;
        private Strike burnSource;
        private float burnUntil, nextTick, tickInterval, damagePerTick, accrued;
        private float frostUntil, frostScale = 1f;
        private SpriteRenderer ember, frost;
        private float nextAmbientVfx;

        public bool Burning => isActiveAndEnabled && burnSource.Source != null && Time.time < burnUntil;
        public float MovementScale => Time.time < frostUntil ? frostScale : 1f;

        internal static EnemyStatus For(CombatHealth target)
        {
            if (target.TryGetComponent<EnemyStatus>(out var status)) return status;
            status = target.gameObject.AddComponent<EnemyStatus>();
            if (target.TryGetComponent<PrisonGuard>(out var guard)) guard.Status = status;
            if (target.TryGetComponent<EnemyActor>(out var actor)) actor.Status = status;
            if (target.TryGetComponent<WardenBoss>(out var warden)) warden.Status = status;
            return status;
        }

        private void Awake()
        {
            target = GetComponent<CombatHealth>();
            target.Died += Clear;
        }

        private void OnDestroy() => target.Died -= Clear;

        internal bool Ignite(Strike source, float duration, float interval, float fraction, Sprite icon, int extraDamage = 0)
        {
            bool fresh = !Burning;
            int totalDamage = Mathf.Max(1, Mathf.RoundToInt(source.BaseDamage * fraction)) + extraDamage;
            float potency = totalDamage * interval / duration;
            if (fresh)
            {
                nextTick = Time.time + interval;
                accrued = 0.5f;
                tickInterval = interval;
                damagePerTick = potency;
                burnSource = source;
            }
            else if (potency > damagePerTick)
            {
                damagePerTick = potency;
                burnSource = source;
            }
            burnUntil = Time.time + duration;
            Display(ref ember, icon, -0.42f, new Color(1f, 0.82f, 0.66f));
            return fresh;
        }

        internal void Chill(float duration, float scale, Sprite icon)
        {
            frostScale = Mathf.Min(MovementScale, scale);
            frostUntil = Time.time + duration;
            Display(ref frost, icon, 0.42f, new Color(0.66f, 0.88f, 1f));
        }

        private void Display(ref SpriteRenderer renderer, Sprite sprite, float offset, Color tint)
        {
            if (sprite == null) return;
            if (renderer == null)
            {
                var indicator = new GameObject("Status indicator");
                indicator.transform.SetParent(transform, false);
                float top = target.GetComponent<Collider2D>().bounds.max.y - transform.position.y;
                indicator.transform.localPosition = new Vector3(offset, top + 0.12f);
                indicator.transform.localScale = Vector3.one * 0.45f;
                renderer = indicator.AddComponent<SpriteRenderer>();
                renderer.sortingOrder = 12;
            }
            renderer.sprite = sprite;
            renderer.color = tint;
            renderer.enabled = true;
        }

        public void Clear()
        {
            burnSource = default;
            burnUntil = frostUntil = 0f;
            frostScale = 1f;
            if (ember != null) ember.enabled = false;
            if (frost != null) frost.enabled = false;
        }

        private void Update()
        {
            bool burning = Burning;
            bool chilled = Time.time < frostUntil;
            if (frost != null && frost.enabled && !chilled) frost.enabled = false;
            if ((burning || chilled) && Time.time >= nextAmbientVfx)
            {
                nextAmbientVfx = Time.time + 0.16f;
                Vector2 center = (Vector2)transform.position + Vector2.up * 0.9f;
                if (burning)
                {
                    AshboundCombatVfx.BurstSparks(center + new Vector2(Random.Range(-0.28f, 0.28f), Random.Range(-0.2f, 0.35f)),
                        new Color(1f, 0.56f, 0.18f), 2, 0.6f, 1.7f, 0.78f, 0.26f, Vector2.up, 0.9f, 1.4f);
                    if (ember != null && ember.enabled)
                        ember.transform.localScale = Vector3.one * (0.45f + Mathf.Sin(Time.time * 16f) * 0.08f);
                }
                if (chilled)
                {
                    AshboundCombatVfx.BurstSparks(center + new Vector2(Random.Range(-0.32f, 0.32f), Random.Range(-0.25f, 0.3f)),
                        new Color(0.60f, 0.94f, 1f), 2, 0.4f, 1.2f, 0.72f, 0.28f, Vector2.down, 0.3f, -0.4f);
                    if (frost != null && frost.enabled)
                        frost.transform.localScale = Vector3.one * (0.45f + Mathf.Cos(Time.time * 10f) * 0.06f);
                }
            }
            if (burnSource.Source == null || !burnSource.Source.Alive)
            {
                if (ember != null) ember.enabled = false;
                return;
            }

            if (Time.time >= nextTick && nextTick <= burnUntil + 0.001f)
            {
                nextTick += tickInterval;
                accrued += damagePerTick;
                int units = Mathf.FloorToInt(accrued);
                if (units > 0)
                {
                    accrued -= units;
                    var tick = new Strike(burnSource.Source, units, Vector2.zero, Vector2.up, 0f,
                        (Vector2)transform.position + Vector2.up, weapon: burnSource.Weapon, kind: DamageKind.Burn);
                    target.Receive(tick);
                }
            }
            if (Time.time >= burnUntil)
            {
                burnSource = default;
                if (ember != null) ember.enabled = false;
            }
        }
    }
}
