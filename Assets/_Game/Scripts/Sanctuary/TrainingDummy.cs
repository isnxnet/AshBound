using Ashbound.Combat;
using UnityEngine;

namespace Ashbound.Sanctuary
{
    [RequireComponent(typeof(CombatHealth), typeof(Hurtbox))]
    public sealed class TrainingDummy : MonoBehaviour
    {
        public SpriteRenderer art;
        private CombatHealth health;
        private float flashUntil, resetAt;
        public int LastDamage { get; private set; }
        public string LastWeapon { get; private set; }
        public float ReportUntil { get; private set; }

        private void Awake()
        {
            health = GetComponent<CombatHealth>();
            health.Damaged += OnDamaged;
        }

        private void OnDestroy() => health.Damaged -= OnDamaged;

        private void OnDamaged(Strike strike)
        {
            float now = Time.unscaledTime;
            LastDamage = strike.Damage;
            LastWeapon = strike.Weapon != null ? strike.Weapon.DisplayName : "Practice hit";
            flashUntil = now + 0.12f;
            resetAt = now + 1.1f;
            ReportUntil = now + 1.35f;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            art.color = now < flashUntil ? new Color(1f, 0.62f, 0.33f) : Color.white;
            if (resetAt > 0f && now >= resetAt)
            {
                health.InitializeStartingHealth(health.maximum);
                resetAt = 0f;
            }
        }
    }
}
