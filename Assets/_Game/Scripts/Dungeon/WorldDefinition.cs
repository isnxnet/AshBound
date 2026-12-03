using System;
using System.Collections.Generic;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Enemies;
using UnityEngine;

namespace Ashbound.Dungeon
{
    [CreateAssetMenu(menuName = "Ashbound/World")]
    public sealed class WorldDefinition : ScriptableObject
    {
        [Serializable]
        public struct SpecialRule
        {
            public RoomKind kind;
            [Min(0)] public int weight;
            [Min(1)] public int firstLevel;
        }

        [Min(1)] public int number = 1;
        public string title;
        public LevelDefinition[] levels;
        public RoomTemplate[] rooms;
        public EnemyDefinition[] enemies;
        public WeaponDefinition[] merchandise;
        public SpecialRule[] specialRooms;
        public LootTable combatLoot, treasureLoot;
        public MerchantPrices prices = new();
        public WorldDefinition nextWorld;
        public Sprite coin, entranceIcon, combatIcon, exitIcon, bossIcon;
        public AudioClip earn, trade, decline, descend, upgrade, heal;

        public string Code(int index) => $"{number}-{index + 1}";

        public DungeonGraph Generate(int runSeed, int index, bool forgeEligible = true)
        {
            LevelDefinition level = levels[index];
            int levelSeed = DungeonSeed.Mix(runSeed, number, index + 1);
            return DungeonGenerator.Generate(levelSeed, rooms, level, Allocate(runSeed, index, forgeEligible));
        }

        public RoomKind[] Allocate(int runSeed, int index, bool forgeEligible = true)
        {
            var random = new System.Random(DungeonSeed.Mix(runSeed, number, 200 + index));
            var level = levels[index];
            var picked = new List<RoomKind>(3);
            var early = new System.Random(DungeonSeed.Mix(runSeed, number, 220));
            if (index == early.Next(2)) picked.Add(RoomKind.Merchant);
            if (index == early.Next(2)) picked.Add(RoomKind.Treasure);
            if (index == levels.Length - 2 + early.Next(2)) picked.Add(RoomKind.Merchant);
            int count = level.specialCount + (random.NextDouble() < level.extraSpecialChance ? 1 : 0);

            while (picked.Count < count)
            {
                int total = specialRooms.Sum(Weight);
                if (total <= 0) throw new InvalidOperationException($"No eligible special room for {Code(index)}.");
                int roll = random.Next(total);
                foreach (var rule in specialRooms)
                {
                    roll -= Weight(rule);
                    if (roll >= 0) continue;
                    picked.Add(rule.kind);
                    break;
                }
            }
            return picked.ToArray();

            int Weight(SpecialRule rule) => rule.firstLevel <= index + 1 && !picked.Contains(rule.kind) &&
                (rule.kind != RoomKind.Forge || forgeEligible) ? rule.weight : 0;
        }
    }

    internal static class DungeonSeed
    {
        internal static int Mix(int seed, int value, int stream)
        {
            unchecked
            {
                uint bits = (uint)seed ^ (uint)value * 0x9E3779B9u ^ (uint)stream * 0x85EBCA6Bu;
                bits ^= bits >> 16;
                bits *= 0x7FEB352Du;
                bits ^= bits >> 15;
                bits *= 0x846CA68Bu;
                return (int)(bits ^ (bits >> 16));
            }
        }
    }
}
