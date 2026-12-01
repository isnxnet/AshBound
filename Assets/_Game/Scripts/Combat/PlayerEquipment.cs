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
            attacks.Equip(startingWeapon);
            EquippedChanged?.Invoke(startingWeapon);
        }

        public WeaponDefinition GetSlot(int index) => slots[index];
        public bool Carries(WeaponDefinition item) => item == slots[0] || item == slots[1];

        private void Update()
        {
            if (!attacks.enabled || !health.Alive || !Full) return;
            var keys = Keyboard.current;
            if (keys?.qKey.wasPressedThisFrame == true || Gamepad.current?.leftShoulder.wasPressedThisFrame == true)
                Switch(1 - ActiveSlot);
            else if (keys?.digit1Key.wasPressedThisFrame == true)
                Switch(0);
            else if (keys?.digit2Key.wasPressedThisFrame == true)
                Switch(1);
        }

        public bool Switch(int index)
        {
            if (index is < 0 or > 1 || !health.Alive || !attacks.enabled ||
                index == ActiveSlot || slots[index] == null || attacks.IsSwinging) return false;
            ActiveSlot = index;
            attacks.Equip(slots[index]);
            EquippedChanged?.Invoke(slots[index]);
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
            attacks.Equip(weapon);
            EquippedChanged?.Invoke(weapon);
            return true;
        }
    }
}
