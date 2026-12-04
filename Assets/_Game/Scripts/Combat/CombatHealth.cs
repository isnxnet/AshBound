using System;
using UnityEngine;

namespace Ashbound.Combat
{
    public enum Allegiance { Player, Prison }
    public enum DamageKind { Other, Melee, Projectile, Split, Phantom, Lightning, Shockwave, Burn, Contact }

    [Flags]
    public enum AttackProc { Phantom = 1, Gravity = 2 }

    public sealed class AttackToken
    {
        private AttackProc used;

        public bool Claim(AttackProc proc)
        {
            if ((used & proc) != 0) return false;
            used |= proc;
            return true;
        }
    }

    public readonly struct DamageReceipt
    {
        public readonly CombatHealth Target;
        public readonly Strike Strike;
        public readonly bool Killed;

        public DamageReceipt(CombatHealth target, Strike strike, bool killed)
        {
            Target = target;
            Strike = strike;
            Killed = killed;
        }
    }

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
        public readonly DamageKind Kind;
        public readonly AttackToken Attack;
        public readonly int BaseDamage;
        public readonly bool Critical;
        public bool Primary => Kind is DamageKind.Melee or DamageKind.Projectile;
        public bool IsRelicDamage => Kind is DamageKind.Split or DamageKind.Phantom or
            DamageKind.Lightning or DamageKind.Shockwave or DamageKind.Burn;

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
            WeaponDefinition weapon = null,
            DamageKind kind = DamageKind.Other,
            AttackToken attack = null,
            bool critical = false,
            int baseDamage = 0)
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
            Kind = kind;
            Attack = attack;
            Critical = critical;
            BaseDamage = baseDamage > 0 ? baseDamage : damage;
        }

        public Strike AsCritical(int damage) => new(Source, damage, Impulse, Direction, Knockback,
            HitPoint, IsPogo, IsHeavy, Weapon, Kind, Attack, true, BaseDamage);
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
        public event Action<DamageReceipt> DamageDealt;
        internal Func<Strike, Strike> PrepareStrike;
        public event Action Died;

#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
        internal bool DeveloperImmune { get; set; }

        internal void DeveloperDamage(int value)
        {
            if (!Alive || value <= 0) return;
            Current = Mathf.Max(0, Current - value);
            Damaged?.Invoke(new Strike(null, value, Vector2.zero));
            if (!Alive) Died?.Invoke();
        }
#endif

        private float immuneUntil;

        private void Awake() => Current = maximum;

        public void InitializeStartingHealth(int value)
        {
            maximum = Mathf.Max(1, value);
            Current = maximum;
            immuneUntil = 0;
        }

        internal void RestoreHealth(int current, int maxHealth)
        {
            maximum = Mathf.Max(1, maxHealth);
            Current = Mathf.Clamp(current, 1, maximum);
            immuneUntil = 0f;
        }

        public void Protect(float seconds) => immuneUntil = Mathf.Max(immuneUntil, Time.time + seconds);

        public bool Receive(Strike strike)
        {
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
            if (DeveloperImmune) return false;
#endif
            if (!Alive || strike.Source == null || !strike.Source.Alive || strike.Source.faction == faction ||
                strike.Damage <= 0 || (Time.time < immuneUntil && (!strike.IsRelicDamage || faction != Allegiance.Prison)))
                return false;

            if (strike.Primary && strike.Source.PrepareStrike != null)
                strike = strike.Source.PrepareStrike(strike);
            Current = Mathf.Max(0, Current - strike.Damage);
            bool killed = !Alive;
            // A relic can follow a weapon hit without extending the target's immunity window.
            if (!strike.IsRelicDamage) Protect(immunityAfterHit);
            Damaged?.Invoke(strike);
            if (killed) Died?.Invoke();
            strike.Source.DamageDealt?.Invoke(new DamageReceipt(this, strike, killed));
            return true;
        }

        public void ChangeMaxHealth(int amount)
        {
            maximum = Mathf.Max(1, maximum + amount);
            if (Alive) Current = Mathf.Clamp(Current + Mathf.Max(0, amount), 1, maximum);
        }

        public void Heal(int units)
        {
            if (Alive && units > 0)
                Current += Mathf.Min(units, maximum - Current);
        }
    }
}
