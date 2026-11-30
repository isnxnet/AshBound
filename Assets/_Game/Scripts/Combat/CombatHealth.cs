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
        public Strike(CombatHealth source, int damage, Vector2 impulse)
        {
            Source = source;
            Damage = damage;
            Impulse = impulse;
        }
    }

    public sealed class CombatHealth : MonoBehaviour
    {
        public Allegiance faction;
        [Min(1)] public int maximum = 5;
        [Min(0)] public float immunityAfterHit = 0.65f;
        public int Current { get; private set; }
        public bool Alive => Current > 0;
        public event Action<Strike> Damaged;
        public event Action Died;
        private float immuneUntil;

        private void Awake() => Current = maximum;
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
