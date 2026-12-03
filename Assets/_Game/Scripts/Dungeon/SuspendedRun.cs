using System;
using System.Linq;
using Ashbound.UI;
using UnityEngine;

namespace Ashbound.Dungeon
{
    [Serializable]
    public sealed class SuspendedRun
    {
        public int schema = 1;
        public string id;
        public int seed, world, level, levelSeed, room;
        public string layout;
        public Vector2 feet;
        public string character, firstWeapon, secondWeapon;
        public int activeSlot, health, maxHealth, marks;
        public float elapsed;
        public int levels, cleared, kills, earned, spent, collected, upgraded, purchases;
        public RelicSave[] relics;
        public RoomSave[] rooms;

        public bool Validate(ApplicationCatalog catalog)
        {
            if (schema != 1 || !Guid.TryParseExact(id, "N", out _) || catalog?.world == null || world != catalog.world.number ||
                level < 0 || level >= catalog.world.levels.Length || health <= 0 || health > maxHealth ||
                maxHealth > 99 || marks < 0 || !Finite(elapsed) || elapsed < 0 || !Finite(feet.x) || !Finite(feet.y) ||
                activeSlot < 0 || activeSlot > 1 || catalog.Character(character) == null ||
                catalog.Weapon(firstWeapon) == null || (!string.IsNullOrEmpty(secondWeapon) &&
                (catalog.Weapon(secondWeapon) == null || firstWeapon == secondWeapon)) ||
                (activeSlot == 1 && string.IsNullOrEmpty(secondWeapon)) || relics == null ||
                relics.Any(item => item == null || catalog.Relic(item.id) == null ||
                    (item.upgraded && catalog.Relic(item.id).upgradedEffect == null) || !Finite(item.cooldown) || item.cooldown < 0) ||
                relics.Select(item => item.id).Distinct().Count() != relics.Length || rooms == null ||
                room < 0 || room >= rooms.Length || rooms[room] == null || !rooms[room].visited || levels != level ||
                cleared < 0 || kills < 0 || earned < 0 || spent < 0 || collected < 0 || upgraded < 0 || purchases < 0) return false;
            var graph = catalog.world.Generate(seed, level);
            if (graph.Seed != levelSeed || layout != LayoutOf(graph) || graph.Rooms.Count != rooms.Length ||
                graph.Rooms[room].Kind == RoomKind.Final) return false;
            for (int i = 0; i < rooms.Length; i++)
                if (!rooms[i].Validate(graph.Rooms[i], catalog)) return false;
            return true;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        internal static string LayoutOf(DungeonGraph graph) => LocalGameStore.Fingerprint(string.Join("|", graph.Rooms.Select(node =>
            $"{node.Id},{node.Cell.x},{node.Cell.y},{node.Kind},{node.Template.name}:" +
            string.Join(",", node.Neighbors.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}/{pair.Value.Id}")))));

        [Serializable]
        public sealed class RelicSave
        {
            public string id;
            public bool upgraded;
            public float cooldown;
        }

        [Serializable]
        public sealed class RewardSave
        {
            public LootKind kind;
            public string weapon, relic;
            public int units;

            public static RewardSave From(ChestReward reward) => new()
            {
                kind = reward.Kind, weapon = reward.Weapon?.id, relic = reward.Relic?.id, units = reward.Units
            };

            public bool Validate(ApplicationCatalog catalog) => Enum.IsDefined(typeof(LootKind), kind) && units >= 0 &&
                (kind != LootKind.Weapon || catalog.Weapon(weapon) != null) &&
                (kind != LootKind.Relic || catalog.Relic(relic) != null);

            public ChestReward Restore(ApplicationCatalog catalog) =>
                new(kind, units, catalog.Weapon(weapon), catalog.Relic(relic));
        }

        [Serializable]
        public sealed class OfferSave
        {
            public int id, price;
            public bool sold;
            public RewardSave reward;
        }

        [Serializable]
        public sealed class RoomSave
        {
            public bool visited, cleared, used, opened, claimed;
            public string relic, droppedWeapon;
            public RewardSave chest;
            public OfferSave[] stock;

            public bool Validate(DungeonNode node, ApplicationCatalog catalog) =>
                (!cleared || (visited && node.Kind == RoomKind.Combat)) &&
                (!visited || node.Kind != RoomKind.Combat || cleared) &&
                (string.IsNullOrEmpty(relic) || catalog.Relic(relic) != null) &&
                (string.IsNullOrEmpty(droppedWeapon) || catalog.Weapon(droppedWeapon) != null) &&
                chest != null && chest.Validate(catalog) && stock != null && stock.Length <= 4 &&
                (node.Kind == RoomKind.Merchant || stock.Length == 0) &&
                stock.All(item => item != null && item.price > 0 && item.reward != null && item.reward.Validate(catalog)) &&
                stock.Select(item => item.id).Distinct().Count() == stock.Length;
        }
    }
}
