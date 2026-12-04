using Ashbound.Combat;
using UnityEngine;

namespace Ashbound.Enemies
{
    [DefaultExecutionOrder(20)]
    [DisallowMultipleComponent, RequireComponent(typeof(CombatHealth), typeof(Hurtbox))]
    public sealed class EnemyContactDamage : MonoBehaviour
    {
        [Min(0)] public int damage = 1;
        [Min(0f)] public float knockback = 5.2f;

        private CombatHealth owner;
        private Collider2D body;
        private PrisonGuard guard;
        private EnemyActor actor;
        private CombatHealth target;
        private Collider2D targetBody;
        private bool arrivalProtection;
        private float protectedUntil;

        internal void ProtectArrival()
        {
            arrivalProtection = true;
            protectedUntil = Time.time + .18f;
        }

        private void Awake()
        {
            owner = GetComponent<CombatHealth>();
            body = GetComponent<Collider2D>();
            TryGetComponent(out guard);
            TryGetComponent(out actor);
        }

        private void FixedUpdate()
        {
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
            if (UI.DeveloperConsole.FreezeEnemies) return;
#endif
            if (damage <= 0 || !owner.isActiveAndEnabled || !owner.Alive || !body.enabled ||
                (body.attachedRigidbody != null && !body.attachedRigidbody.simulated) ||
                (guard != null && !guard.isActiveAndEnabled) || (actor != null && !actor.isActiveAndEnabled)) return;
            var player = guard != null ? guard.target : actor != null ? actor.Target : null;
            if (player != target)
            {
                target = player;
                targetBody = player != null ? player.GetComponent<Collider2D>() : null;
            }
            if (target == null || !target.isActiveAndEnabled || !target.Alive || target.IsImmune ||
                targetBody == null || !targetBody.enabled ||
                (targetBody.attachedRigidbody != null && !targetBody.attachedRigidbody.simulated)) return;

            var distance = body.Distance(targetBody);
            bool touching = distance.isValid && (distance.isOverlapped || body.IsTouching(targetBody));
            if (arrivalProtection && Time.time >= protectedUntil && !touching) arrivalProtection = false;
            if (!touching || arrivalProtection) return;
            float away = targetBody.bounds.center.x < body.bounds.center.x ? -1f : 1f;
            Vector2 direction = Vector2.right * away;
            target.Receive(new Strike(owner, damage, direction * knockback + Vector2.up * 1.8f,
                direction, knockback, distance.pointB, kind: DamageKind.Contact));
        }
    }
}
