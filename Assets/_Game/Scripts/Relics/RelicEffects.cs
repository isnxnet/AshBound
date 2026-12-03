using System;
using Ashbound.Combat;
using Ashbound.Enemies;
using UnityEngine;

namespace Ashbound.Relics
{
    [Serializable]
    public sealed class EmberHeartEffect : RelicEffect
    {
        [Min(0.1f)] public float duration = 3f;
        [Min(0.05f)] public float tickInterval = 0.5f;
        [Range(0f, 1f)] public float damageFraction = 0.5f;
        public bool lightning = true, shockwave = true;
        [Min(0)] public int extraBurnDamage;

        internal override void Hit(RelicInventory inventory, RelicSlot slot, DamageReceipt receipt)
        {
            var strike = receipt.Strike;
            bool allowed = strike.Primary || strike.Kind is DamageKind.Split or DamageKind.Phantom ||
                (lightning && strike.Kind == DamageKind.Lightning) || (shockwave && strike.Kind == DamageKind.Shockwave);
            if (receipt.Killed || !allowed) return;
            var status = EnemyStatus.For(receipt.Target);
            if (status.Ignite(strike, duration, Mathf.Min(tickInterval, duration), damageFraction, slot.Definition.effectSprite, extraBurnDamage))
            {
                inventory.Signal(slot, strike.HitPoint, Vector2.up, 0.43f);
                AshboundCombatVfx.SpawnRelicVfx("ember-heart", strike.HitPoint, Vector2.up, slot.IsUpgraded);
            }
        }
    }

    [Serializable]
    public sealed class FracturedMirrorEffect : RelicEffect
    {
        [Range(0.1f, 1f)] public float damageFraction = 0.5f;
        [Range(5f, 65f)] public float spread = 32f;
        [Range(2, 3)] public int fragments = 2;

        internal override void Hit(RelicInventory inventory, RelicSlot slot, DamageReceipt receipt)
        {
            var strike = receipt.Strike;
            if (strike.Kind != DamageKind.Projectile || strike.Weapon?.projectile == null || inventory.Feedback == null) return;
            inventory.Signal(slot, strike.HitPoint, strike.Direction, 0.70f);
            AshboundCombatVfx.SpawnRelicVfx("fractured-mirror", strike.HitPoint, strike.Direction, slot.IsUpgraded);
            int count = Mathf.Clamp(fragments, 2, 3);
            for (int i = 0; i < count; i++)
            {
                float angle = Mathf.Lerp(-spread, spread, (float)i / (count - 1));
                Vector2 aim = Quaternion.Euler(0f, 0f, angle) * strike.Direction;
                var fragment = UnityEngine.Object.Instantiate(strike.Weapon.projectile, strike.HitPoint, Quaternion.identity,
                    inventory.Feedback.TransientRoot);
                fragment.LaunchFragment(strike, inventory.Feedback, aim,
                    Mathf.Max(1, Mathf.RoundToInt(strike.BaseDamage * damageFraction)), receipt.Target, slot.Definition.effectSprite);
            }
        }
    }

    [Serializable]
    public sealed class ThunderstepEffect : RelicEffect
    {
        [Min(1)] public int damage = 1;
        public Vector2 size = new(3.0f, 1.60f);

        internal override void Dash(RelicInventory inventory, RelicSlot slot)
        {
            Vector2 center = inventory.Motor.Position + new Vector2(inventory.Motor.Facing * 0.90f, 0.85f);
            inventory.Signal(slot, center, Vector2.right * inventory.Motor.Facing, duration: 0.22f, footprint: size);
            AshboundCombatVfx.SpawnRelicVfx("thunderstep", center, Vector2.right * inventory.Motor.Facing, slot.IsUpgraded);
            inventory.Area(DamageKind.Lightning, center, size, damage, null);
        }
    }

    [Serializable]
    public sealed class PhantomBladeEffect : RelicEffect
    {
        [Range(0f, 1f)] public float chance = 0.24f, damageFraction = 0.60f;
        [Min(0f)] public float cooldown = 0.40f, delay = 0.12f;

        internal override void Hit(RelicInventory inventory, RelicSlot slot, DamageReceipt receipt)
        {
            var strike = receipt.Strike;
            if (receipt.Killed || !strike.Primary || strike.Attack?.Claim(AttackProc.Phantom) != true ||
                Time.time < slot.NextProc || !inventory.Roll(chance)) return;
            slot.NextProc = Time.time + cooldown;
            int damage = Mathf.Max(1, Mathf.RoundToInt(strike.BaseDamage * damageFraction));
            inventory.QueuePhantom(slot, receipt, damage, delay);
        }
    }

    [Serializable]
    public sealed class BloodBloomEffect : RelicEffect
    {
        [Range(0f, 1f)] public float chance = 0.10f;
        [Min(1)] public int healing = 1;

        internal override void Hit(RelicInventory inventory, RelicSlot slot, DamageReceipt receipt)
        {
            var owner = inventory.Owner;
            if (!inventory.ActiveRun || !receipt.Killed || !EnemyIdentity.IsEnemy(receipt.Target) ||
                (!receipt.Strike.Primary && !receipt.Strike.IsRelicDamage) ||
                !owner.Alive || owner.Current == owner.maximum || !inventory.Roll(chance)) return;
            owner.Heal(healing);
            var point = (Vector2)owner.transform.position + Vector2.up * 0.8f;
            inventory.Signal(slot, point, Vector2.up, 0.9f);
            AshboundCombatVfx.SpawnRelicVfx("blood-bloom", point, Vector2.up, slot.IsUpgraded);
            inventory.Feedback?.RewardBurst(point, new Color(1f, 0.54f, 0.64f));
        }
    }

    [Serializable]
    public sealed class GravityStoneEffect : RelicEffect
    {
        [Range(0f, 1f)] public float damageFraction = 0.65f;
        public Vector2 size = new(4f, 1.25f);

        internal override void Hit(RelicInventory inventory, RelicSlot slot, DamageReceipt receipt)
        {
            var strike = receipt.Strike;
            if (strike.Kind != DamageKind.Melee || strike.Direction.y > -0.8f ||
                strike.Attack?.Claim(AttackProc.Gravity) != true) return;
            Vector2 center = (Vector2)receipt.Target.transform.position + Vector2.up * 0.75f;
            inventory.Signal(slot, center, Vector2.right, duration: 0.22f, footprint: size);
            AshboundCombatVfx.SpawnRelicVfx("gravity-stone", center, Vector2.down, slot.IsUpgraded);
            inventory.Area(DamageKind.Shockwave, center, size,
                Mathf.Max(1, Mathf.RoundToInt(strike.BaseDamage * damageFraction)), receipt.Target, strike.Weapon);
        }
    }

    [Serializable]
    public sealed class FrozenClockEffect : RelicEffect
    {
        [Min(0.1f)] public float duration = 1.7f;
        [Range(0.1f, 1f)] public float movementScale = 0.64f;

        internal override Strike Prepare(RelicInventory inventory, Strike strike)
        {
            var weapon = strike.Weapon;
            if (strike.Critical || weapon == null || !inventory.Roll(weapon.criticalChance)) return strike;
            return strike.AsCritical(Mathf.Max(strike.Damage + 1,
                Mathf.RoundToInt(strike.Damage * weapon.criticalMultiplier)));
        }

        internal override void Hit(RelicInventory inventory, RelicSlot slot, DamageReceipt receipt)
        {
            if (!receipt.Strike.Primary || !receipt.Strike.Critical || receipt.Killed) return;
            EnemyStatus.For(receipt.Target).Chill(duration, movementScale, slot.Definition.effectSprite);
            inventory.Signal(slot, receipt.Strike.HitPoint, Vector2.up, 0.67f);
            AshboundCombatVfx.SpawnRelicVfx("frozen-clock", receipt.Strike.HitPoint, Vector2.up, slot.IsUpgraded);
        }
    }

    [Serializable]
    public sealed class IronSoulEffect : RelicEffect
    {
        [Min(1)] public int maxHealth = 1;

        internal override void Equip(RelicInventory inventory, RelicSlot slot, bool acquired) =>
            inventory.AdjustMaxHealth(acquired ? maxHealth : -maxHealth);

        internal override void Upgraded(RelicInventory inventory, RelicEffect prior) =>
            inventory.AdjustMaxHealth(maxHealth - ((IronSoulEffect)prior).maxHealth);
    }
}
