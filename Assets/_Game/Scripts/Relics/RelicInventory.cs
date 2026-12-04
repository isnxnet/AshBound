using System;
using System.Collections.Generic;
using Ashbound.Combat;
using Ashbound.Player;
using UnityEngine;

namespace Ashbound.Relics
{
    [DisallowMultipleComponent, RequireComponent(typeof(CombatHealth), typeof(PlayerMotor))]
    public sealed class RelicInventory : MonoBehaviour
    {
        private readonly List<RelicSlot> items = new(8);
        private readonly List<PendingStrike> pending = new(8);
        private readonly List<Collider2D> contacts = new(16);
        private readonly HashSet<CombatHealth> areaTargets = new();
        private System.Random random = new();
        private int terrainMask;
        private PlayerSword attacks;
        private PlayerMotor motor;

        private struct PendingStrike
        {
            public float At;
            public CombatHealth Target;
            public Strike Original;
            public int Damage;
            public RelicSlot Slot;
        }

        public IReadOnlyList<RelicSlot> Items => items;
        public CombatHealth Owner { get; private set; }
        public bool ActiveRun { get; private set; }
        public int MaxHealthBonus { get; private set; }
        internal PlayerMotor Motor => motor;
        internal CombatFeedback Feedback => attacks.effects;
        public event Action<RelicSlot> Activated;

        public bool ForceProcs { get; set; }

        private void Awake()
        {
            Owner = GetComponent<CombatHealth>();
            motor = GetComponent<PlayerMotor>();
            attacks = GetComponent<PlayerSword>();
            terrainMask = LayerMask.GetMask("AshboundTerrain");
            Owner.PrepareStrike = Prepare;
            Owner.DamageDealt += OnDamage;
            Owner.Died += EndRun;
            motor.DashStarted += OnDash;
        }

        private void OnDestroy()
        {
            Owner.PrepareStrike = null;
            Owner.DamageDealt -= OnDamage;
            Owner.Died -= EndRun;
            motor.DashStarted -= OnDash;
        }

        public void BeginRun(int seed)
        {
            Clear();
            ActiveRun = true;
            random = new System.Random(unchecked(seed * 12289 + 7561));
        }

        internal void ActivateLab() => ActiveRun = UI.GameSession.DeveloperToolsAvailable;

        public void EndRun()
        {
            ActiveRun = false;
            Clear();
        }

        public void LeaveRoom() => pending.Clear();

        public bool Contains(RelicDefinition item) => item != null &&
            items.Exists(slot => slot.Definition.id == item.id);

        public bool Acquire(RelicDefinition item)
        {
            if (!Owner.Alive || item == null || item.effect == null || string.IsNullOrWhiteSpace(item.id) || Contains(item))
                return false;
            var slot = new RelicSlot(item);
            items.Add(slot);
            item.effect.Equip(this, slot, true);
            return true;
        }

        public bool CanUpgrade(RelicDefinition item) => Owner.Alive && item != null &&
            items.Exists(slot => slot.Definition == item && !slot.IsUpgraded && slot.Definition.upgradedEffect != null);

        public bool TryUpgrade(RelicDefinition item)
        {
            if (!CanUpgrade(item)) return false;
            var slot = items.Find(entry => entry.Definition == item);
            var prior = slot.Effect;
            slot.IsUpgraded = true;
            slot.Effect.Upgraded(this, prior);
            return true;
        }

#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
        internal bool Downgrade(RelicDefinition item)
        {
            var slot = items.Find(entry => entry.Definition == item && entry.IsUpgraded);
            if (slot == null) return false;
            var prior = slot.Effect;
            pending.RemoveAll(strike => strike.Slot == slot);
            slot.IsUpgraded = false;
            slot.Effect.Upgraded(this, prior);
            return true;
        }
#endif

        public bool Remove(RelicDefinition item)
        {
            if (!Contains(item)) return false;
            var slot = items.Find(entry => entry.Definition.id == item.id);
            items.Remove(slot);
            pending.RemoveAll(strike => strike.Slot == slot);
            slot.Effect.Equip(this, slot, false);
            return true;
        }

        public void Clear()
        {
            pending.Clear();
            foreach (var slot in items)
                slot.Effect.Equip(this, slot, false);
            items.Clear();
        }

        internal void AdjustMaxHealth(int amount)
        {
            MaxHealthBonus += amount;
            Owner.ChangeMaxHealth(amount);
        }

        private Strike Prepare(Strike strike)
        {
            foreach (var slot in items) strike = slot.Effect.Prepare(this, strike);
            return strike;
        }

        private void OnDamage(DamageReceipt receipt)
        {
            if (receipt.Target.faction != Allegiance.Prison) return;
            foreach (var slot in items) slot.Effect.Hit(this, slot, receipt);
        }

        private void OnDash()
        {
            foreach (var slot in items) slot.Effect.Dash(this, slot);
        }

        internal bool Roll(float chance)
        {
            if (Debug.isDebugBuild && ForceProcs && chance > 0f) return true;
            return random.NextDouble() < chance;
        }

        internal void Signal(RelicSlot slot, Vector2 point, Vector2 direction, float size = 1f, float duration = 0.18f,
            Vector2? footprint = null)
        {
            slot.LastActivation = Time.unscaledTime;
            if (Feedback != null)
            {
                Feedback.WeaponEffect(slot.Definition.effectSprite, point, direction, duration, size, footprint);
                Feedback.Play(slot.Definition.activation, 1f, 0.55f, 0.09f);
            }
            Activated?.Invoke(slot);
        }

        internal void QueuePhantom(RelicSlot slot, DamageReceipt receipt, int damage, float delay)
        {
            if (pending.Count >= 8) return;
            pending.Add(new PendingStrike
            {
                At = Time.time + delay,
                Target = receipt.Target,
                Original = receipt.Strike,
                Damage = damage,
                Slot = slot
            });
            Signal(slot, receipt.Strike.HitPoint + Vector2.up * 0.63f, Vector2.down, 0.85f, delay + 0.16f);
        }

        private void FixedUpdate()
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var next = pending[i];
                if (Time.time < next.At) continue;
                pending.RemoveAt(i);
                if (!CanStrike(next.Target)) continue;
                Vector2 point = (Vector2)next.Target.transform.position + Vector2.up * 0.85f;
                if (Physics2D.Linecast(next.Original.HitPoint, point, terrainMask).collider != null) continue;
                Feedback?.RewardBurst(point, next.Slot.Definition.Accent);
                AshboundCombatVfx.SpawnRelicVfx("phantom-blade", point, Vector2.down, next.Slot.IsUpgraded);
                Deal(next.Target, DamageKind.Phantom, next.Damage, point, Vector2.down, next.Original.Weapon);
            }
        }

        internal void Area(DamageKind kind, Vector2 center, Vector2 size, int damage, CombatHealth exclude,
            WeaponDefinition weapon = null)
        {
            var filter = new ContactFilter2D { useTriggers = true };
            Physics2D.OverlapBox(center, size, 0f, filter, contacts);
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
            UI.RuntimeHitboxes.RecordArea(center, size);
#endif
            areaTargets.Clear();
            foreach (var contact in contacts)
            {
                if (!contact.TryGetComponent<Hurtbox>(out var hurt)) continue;
                var target = hurt.Health;
                if (target == exclude || !CanStrike(target) || areaTargets.Contains(target)) continue;
                Vector2 point = contact.bounds.center;
                Vector2 nearest = contact.ClosestPoint(center);
                if (Physics2D.Linecast(center, nearest, terrainMask).collider != null) continue;
                areaTargets.Add(target);
                Deal(target, kind, damage, point, point - center, weapon);
            }
        }

        private bool CanStrike(CombatHealth target) => Owner.Alive && target != null && target.Alive &&
            target.isActiveAndEnabled && target.faction != Owner.faction;

        private void Deal(CombatHealth target, DamageKind kind, int damage, Vector2 point, Vector2 direction,
            WeaponDefinition weapon) =>
            target.Receive(new Strike(Owner, damage, Vector2.zero, direction, 0f, point, weapon: weapon, kind: kind));
    }
}
