using System.Collections;
using Ashbound.Combat;
using Ashbound.Enemies;
using Ashbound.Visuals;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ashbound.Dungeon
{
    internal sealed class EnemyArrival : MonoBehaviour
    {
        private static readonly Color Ground = new(1f, .59f, .31f);
        private static readonly Color Air = new(.70f, .61f, 1f);
        private Light2D glow;
        private SpriteRenderer ember;
        private Vector3 emberSize;
        private float elapsed, duration;
        private Color tint;
        private Vector2 point;
        private bool materialized;

        internal static EnemyArrival Warn(DungeonRoomView room, CombatHealth enemy, float duration)
        {
            var warning = new GameObject("Enemy arrival").AddComponent<EnemyArrival>();
            warning.transform.SetParent(room.transform, false);
            bool flying = enemy.TryGetComponent<EnemyActor>(out var actor) && actor.definition.Flying;
            warning.point = (Vector2)enemy.transform.position + Vector2.up * (flying ? actor.definition.bodySize.y * .5f : .16f);
            warning.transform.position = warning.point;
            warning.tint = flying ? Air : Ground;
            warning.duration = duration;
            warning.glow = AshboundAtmosphere.CreatePointLight(warning.transform, "Gathering embers", Vector2.zero,
                warning.tint, .18f, .02f, flying ? .92f : 1.22f, .38f);
            var style = room.environmentStyle;
            if (style != null && style.impactShard != null && style.emissiveSpriteMaterial != null)
            {
                var core = new GameObject("Gathering ember");
                core.transform.SetParent(warning.transform, false);
                warning.ember = core.AddComponent<SpriteRenderer>();
                warning.ember.sprite = style.impactShard;
                warning.ember.sharedMaterial = style.emissiveSpriteMaterial;
                warning.ember.sortingOrder = 5;
                var size = warning.ember.sprite.bounds.size;
                warning.emberSize = new Vector3((flying ? .17f : .21f) / size.x, (flying ? .29f : .16f) / size.y, 1f);
                core.transform.localScale = warning.emberSize * .75f;
                warning.ember.color = new Color(warning.tint.r, warning.tint.g, warning.tint.b, .60f);
            }
            AshboundCombatVfx.BurstSparks(warning.point, warning.tint, 5, .65f, 1.1f, .65f, duration,
                Vector2.up, flying ? .85f : .42f, .12f);
            return warning;
        }

        internal void Release()
        {
            materialized = true;
            elapsed = 0f;
            AshboundCombatVfx.BurstSparks(point, tint, 9, 1.05f, 3f, .75f, .37f, Vector2.up, .68f, -1.8f);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (!materialized)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                glow.intensity = Mathf.Lerp(.18f, 1.63f, t * t);
                if (ember != null)
                {
                    ember.transform.localScale = emberSize * (.75f + t * .4f + Mathf.Sin(t * 16f) * .08f);
                    ember.color = new Color(tint.r, tint.g, tint.b, Mathf.Lerp(.6f, 1f, t));
                }
                return;
            }
            float fade = Mathf.Clamp01(1f - elapsed / .23f);
            glow.intensity = 1.63f * fade;
            if (ember != null) ember.color = new Color(tint.r, tint.g, tint.b, fade);
            if (elapsed >= .23f) Destroy(gameObject);
        }

        internal static IEnumerator Materialize(DungeonRoomView room, Transform root, CombatHealth[] enemies, float delay)
        {
            var warnings = new EnemyArrival[enemies.Length];
            if (delay > 0f)
            {
                for (int i = 0; i < enemies.Length; i++) warnings[i] = Warn(room, enemies[i], delay);
                yield return new WaitForSeconds(delay);
            }

            if (root == null || !root.parent.gameObject.activeInHierarchy)
            {
                foreach (var warning in warnings)
                    if (warning != null) Destroy(warning.gameObject);
                yield break;
            }
            foreach (var enemy in enemies)
                if (enemy != null && enemy.TryGetComponent<EnemyContactDamage>(out var contact))
                    contact.ProtectArrival();
            root.gameObject.SetActive(true);
            foreach (var warning in warnings)
                if (warning != null) warning.Release();
        }
    }
}
