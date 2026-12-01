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

        public WeaponDefinition GetSlot(int index) => slots[index];
        public bool Carries(WeaponDefinition item) => item == slots[0] || item == slots[1];

        private void Update()
        {
            if (!attacks.enabled || !health.Alive || !Full)
            {
                requestedSlot = -1;
                return;
            }
            var keys = Keyboard.current;
            if (keys?.qKey.wasPressedThisFrame == true || Gamepad.current?.leftShoulder.wasPressedThisFrame == true)
                requestedSlot = requestedSlot < 0 ? 1 - ActiveSlot : -1;
            else if (keys?.digit1Key.wasPressedThisFrame == true)
                requestedSlot = 0;
            else if (keys?.digit2Key.wasPressedThisFrame == true)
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
