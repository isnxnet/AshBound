using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashbound.Combat
{
    [RequireComponent(typeof(PlayerSword))]
    public sealed class PlayerEquipment : MonoBehaviour
    {
        private readonly WeaponDefinition[] slots = new WeaponDefinition[2];
        private PlayerSword attacks;
        private CombatHealth health;
        private int requestedSlot = -1;
        public float LastSwitchTime { get; private set; } = -10f;
        public int ActiveSlot { get; private set; }
        public WeaponDefinition Current => slots[ActiveSlot];
        public bool Full => slots[1] != null;
        public event Action<WeaponDefinition> EquippedChanged;

        private void Awake()
        {
            attacks = GetComponent<PlayerSword>();
            health = GetComponent<CombatHealth>();
        }

        public void Initialize(WeaponDefinition startingWeapon)
        {
            slots[0] = startingWeapon;
            slots[1] = null;
            ActiveSlot = 0;
            requestedSlot = -1;
            LastSwitchTime = -10f;
            attacks.Equip(startingWeapon);
            EquippedChanged?.Invoke(startingWeapon);
        }

        internal void Restore(WeaponDefinition first, WeaponDefinition second, int active)
        {
            Initialize(first);
            slots[1] = second;
            if (active == 1 && second != null) Switch(1);
        }

        public WeaponDefinition GetSlot(int index) => slots[index];
        public bool Carries(WeaponDefinition item) => item == slots[0] || item == slots[1];

        private void Update()
        {
            if (UI.GamePause.BlockGameplay || !attacks.enabled || !health.Alive || !Full)
            {
                requestedSlot = -1;
                return;
            }
            if (UI.GameBindings.Pressed(UI.GameAction.Swap) || Gamepad.current?.leftShoulder.wasPressedThisFrame == true)
                requestedSlot = requestedSlot < 0 ? 1 - ActiveSlot : -1;
            else if (UI.GameBindings.Pressed(UI.GameAction.Slot1))
                requestedSlot = 0;
            else if (UI.GameBindings.Pressed(UI.GameAction.Slot2))
                requestedSlot = 1;

            if (requestedSlot >= 0 && !attacks.IsSwinging)
            {
                Switch(requestedSlot);
                requestedSlot = -1;
            }
        }

        public bool Switch(int index)
        {
            if (index is < 0 or > 1 || !health.Alive || !attacks.enabled ||
                index == ActiveSlot || slots[index] == null || attacks.IsSwinging) return false;
            ActiveSlot = index;
            ChangeWeapon(slots[index]);
            return true;
        }

        public bool TryCollect(WeaponDefinition weapon, out WeaponDefinition dropped)
        {
            dropped = null;
            if (weapon == null || Carries(weapon) || !health.Alive || !attacks.enabled) return false;
            if (!Full)
            {
                slots[1] = weapon;
                return true;
            }
            if (attacks.IsSwinging) return false;
            dropped = slots[ActiveSlot];
            slots[ActiveSlot] = weapon;
            ChangeWeapon(weapon);
            return true;
        }

#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
        internal void DeveloperEquip(int slot, WeaponDefinition weapon, WeaponDefinition fallback)
        {
            if (slot == 0) weapon ??= fallback;
            if (weapon != null && slots[1 - slot] == weapon)
            {
                slots[1 - slot] = slots[slot];
                if (slots[0] == null && slot == 1)
                {
                    slots[0] = fallback == weapon ? weapon : fallback;
                    if (slots[0] == weapon) { Initialize(fallback); return; }
                }
            }
            slots[slot] = weapon;
            if (slots[ActiveSlot] == null) ActiveSlot = 0;
            if (Current != null) ChangeWeapon(Current);
        }
#endif

        private void ChangeWeapon(WeaponDefinition weapon)
        {
            requestedSlot = -1;
            LastSwitchTime = Time.unscaledTime;
            attacks.Equip(weapon);
            var feedback = attacks.effects;
            if (feedback != null) feedback.Play(feedback.weaponEquip, 1f, 0.48f);
            EquippedChanged?.Invoke(weapon);
        }
    }
}
