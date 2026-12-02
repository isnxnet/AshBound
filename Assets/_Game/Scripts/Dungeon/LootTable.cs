using System;
using Ashbound.Combat;
using Ashbound.Relics;
using UnityEngine;

namespace Ashbound.Dungeon
{
    public enum LootKind { None, Weapon, Marks, Healing, Relic }

    public readonly struct ChestReward
    {
        public LootKind Kind { get; }
        public WeaponDefinition Weapon { get; }
        public int Units { get; }
        public RelicDefinition Relic { get; }

        public ChestReward(LootKind kind, int units = 0, WeaponDefinition weapon = null, RelicDefinition relic = null)
        {
            Kind = kind;
            Units = units;
            Relic = relic;
            Weapon = weapon;
        }
    }

    [CreateAssetMenu(menuName = "Ashbound/Chest Loot")]
    public sealed class LootTable : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public LootKind kind;
            [Min(0)] public int weight;
            [Min(0)] public int units;
            public WeaponDefinition weapon;
        }

        public Entry[] entries = Array.Empty<Entry>();
        public bool guaranteesRelic;

        public ChestReward Roll(int floorSeed, int roomId, WeaponDefinition startingWeapon, RelicDefinition candidate = null) =>
            Roll(floorSeed, roomId, startingWeapon, null, candidate);

        internal ChestReward RollAlternativeWeapon(int floorSeed, int roomId, WeaponDefinition startingWeapon,
            WeaponDefinition previousWeapon) => Roll(floorSeed, roomId, startingWeapon, previousWeapon, null);

        private ChestReward Roll(int floorSeed, int roomId, WeaponDefinition startingWeapon, WeaponDefinition previousWeapon,
            RelicDefinition candidate)
        {
            var random = new System.Random(unchecked(floorSeed * 397 ^ (roomId + 1) * 7919 ^ 0x61C3));
            int total = 0;
            foreach (var entry in entries)
                total += Weight(entry, startingWeapon, previousWeapon, candidate);
            if (total == 0) return default;

            int roll = random.Next(total);
            foreach (var entry in entries)
            {
                roll -= Weight(entry, startingWeapon, previousWeapon, candidate);
                if (roll < 0) return new ChestReward(entry.kind, entry.units, entry.weapon,
                    entry.kind == LootKind.Relic ? candidate : null);
            }
            return default;
        }

        private static int Weight(Entry entry, WeaponDefinition startingWeapon, WeaponDefinition previousWeapon,
            RelicDefinition candidate)
        {
            if (entry.weight <= 0 || (entry.kind == LootKind.Relic && candidate == null)) return 0;
            if (entry.kind != LootKind.Weapon) return previousWeapon == null ? entry.weight : 0;
            if (entry.weapon == null || !entry.weapon.lootAvailable ||
                entry.weapon == startingWeapon || entry.weapon == previousWeapon) return 0;
            return Mathf.Max(1, entry.weight / (1 + (int)entry.weapon.rarity));
        }
    }
}
