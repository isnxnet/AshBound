using System;
using UnityEngine;

namespace Ashbound.Combat
{
    public enum Allegiance { Player, Prison }

    public readonly struct Strike
    {
        public readonly CombatHealth Source;
        public readonly int Damage;
        public readonly Vector2 Impulse;
        public readonly Vector2 Direction;
        public readonly float Knockback;
        public readonly Vector2 HitPoint;
        public readonly bool IsPogo;
        public readonly bool IsHeavy;
        public readonly WeaponDefinition Weapon;

        public Strike(CombatHealth source, int damage, Vector2 impulse)
            : this(source, damage, impulse, impulse.sqrMagnitude > 0.001f ? impulse.normalized : Vector2.right,
                impulse.magnitude, source != null ? (Vector2)source.transform.position : Vector2.zero)
        {
        }

        public Strike(
            CombatHealth source,
            int damage,
            Vector2 impulse,
            Vector2 direction,
            float knockback,
            Vector2 hitPoint,
            bool isPogo = false,
            bool isHeavy = false,
            WeaponDefinition weapon = null)
        {
            Source = source;
            Damage = damage;
            Impulse = impulse;
            Direction = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
            Knockback = knockback;
            HitPoint = hitPoint;
            IsPogo = isPogo;
            IsHeavy = isHeavy;
            Weapon = weapon;
        }
    }

    public sealed class CombatHealth : MonoBehaviour
    {
        public Allegiance faction;
        [Min(1)] public int maximum = 5;
        [Min(0)] public float immunityAfterHit = 0.65f;

        public int Current { get; private set; }
        public bool Alive => Current > 0;
        public bool IsImmune => Time.time < immuneUntil;
        public float ImmunityRemaining => Mathf.Max(0f, immuneUntil - Time.time);

        public event Action<Strike> Damaged;
        public event Action Died;

        private float immuneUntil;

        private void Awake() => Current = maximum;

        public void InitializeStartingHealth(int value)
        {
            maximum = Mathf.Max(1, value);
            Current = maximum;
            immuneUntil = 0;
        }

        public void Protect(float seconds) => immuneUntil = Mathf.Max(immuneUntil, Time.time + seconds);

        public bool Receive(Strike strike)
        {
            if (!Alive || strike.Source == null || !strike.Source.Alive || strike.Source.faction == faction ||
                strike.Damage <= 0 || Time.time < immuneUntil)
                return false;

            Current = Mathf.Max(0, Current - strike.Damage);
            Protect(immunityAfterHit);
            Damaged?.Invoke(strike);
            if (!Alive)
                Died?.Invoke();
            return true;
        }

        public void Heal(int units)
        {
            if (Alive && units > 0)
                Current += Mathf.Min(units, maximum - Current);
        }
    }
}
