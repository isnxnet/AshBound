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
        public Entry[] categories = Array.Empty<Entry>();
        public bool guaranteesRelic;

        public ChestReward Roll(int floorSeed, int roomId, WeaponDefinition startingWeapon, RelicDefinition candidate = null) =>
            Roll(floorSeed, roomId, startingWeapon, null, candidate);

        public ChestReward RollSingle(int floorSeed, int roomId, int marks, WeaponDefinition starter,
            WeaponDefinition previousWeapon, RelicDefinition candidate)
        {
            var random = new System.Random(DungeonSeed.Mix(floorSeed, roomId, 0x61C3));
            int total = 0;
            var markReward = Array.Find(categories, entry => entry.kind == LootKind.Marks && entry.weight > 0);
            foreach (var category in categories) total += category.weight;
            if (total <= 0) throw new InvalidOperationException($"{name} needs a chest category distribution.");
            int roll = random.Next(total);
            foreach (var category in categories)
            {
                roll -= category.weight;
                if (roll >= 0) continue;
                switch (category.kind)
                {
                    case LootKind.Relic when candidate != null:
                        return new ChestReward(LootKind.Relic, relic: candidate);
                    case LootKind.Relic when markReward.kind != LootKind.Marks:
                    case LootKind.Weapon:
                        var weapon = RollSingleWeapon(random, starter, previousWeapon) ?? RollSingleWeapon(random, starter, null);
                        if (weapon != null) return new ChestReward(LootKind.Weapon, weapon: weapon);
                        if (markReward.kind != LootKind.Marks) throw new InvalidOperationException($"{name} needs an eligible vault weapon.");
                        break;
                    case LootKind.Healing:
                        return new ChestReward(LootKind.Healing, category.units);
                }
                return new ChestReward(LootKind.Marks, marks + markReward.units);
            }
            throw new InvalidOperationException($"{name} has invalid chest category weights.");
        }

        private WeaponDefinition RollSingleWeapon(System.Random random, WeaponDefinition starter, WeaponDefinition previousWeapon)
        {
            int total = 0;
            foreach (var entry in entries)
                if (entry.kind == LootKind.Weapon) total += Weight(entry, starter, previousWeapon, null);
            if (total <= 0) return null;
            int roll = random.Next(total);
            foreach (var entry in entries)
            {
                if (entry.kind != LootKind.Weapon) continue;
                roll -= Weight(entry, starter, previousWeapon, null);
                if (roll < 0) return entry.weapon;
            }
            return null;
        }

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
