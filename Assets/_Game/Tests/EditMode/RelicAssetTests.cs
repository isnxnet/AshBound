using System.Collections.Generic;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Relics;
using NUnit.Framework;
using UnityEditor;

namespace Ashbound.Tests
{
    public sealed class RelicAssetTests
    {
        private static T Load<T>(string file) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>("Assets/_Game/Data/" + file + ".asset");

        [Test]
        public void EightRelicsHaveDistinctAssetsAndWeightedEligibleDefinitions()
        {
            var catalog = Load<RelicCatalog>("Relics/RelicCatalog");
            Assert.That(catalog.entries.Length, Is.EqualTo(8));
            Assert.That(catalog.entries.Select(item => item.id).Distinct().Count(), Is.EqualTo(8));
            Assert.That(catalog.entries.Select(item => item.effect.GetType()).Distinct().Count(), Is.EqualTo(8));
            Assert.That(catalog.entries.All(item => item.icon != null && item.pickupSprite != null && item.lootWeight > 0), Is.True);

            var sword = Load<SwordDefinition>("StraightSword");
            var staff = Load<WeaponDefinition>("MagicStaff");
            var empty = new HashSet<string>();
            int swordMirrors = 0, staffMirrors = 0;
            for (int i = 0; i < 1500; i++)
            {
                if (catalog.Choose(new System.Random(i * 761), sword, empty).id == "fractured-mirror") swordMirrors++;
                if (catalog.Choose(new System.Random(i * 761), staff, empty).id == "fractured-mirror") staffMirrors++;
            }
            TestContext.Progress.WriteLine($"1,500 draws each. Mirror with Sword {swordMirrors}, with Staff {staffMirrors}.");
            Assert.That(swordMirrors, Is.Positive.And.LessThan(staffMirrors));

            var occupied = new HashSet<string>(catalog.entries.Select(item => item.id));
            Assert.That(catalog.Choose(new System.Random(8), staff, occupied), Is.Null);
            var combat = Load<LootTable>("CombatChestLoot");
            Assert.That(Enumerable.Range(1, 100).All(i => combat.Roll(i, 2, staff).Kind != LootKind.Relic), Is.True);
        }

        [Test]
        public void SeededChestsReserveUniqueRelicsAndMaintainRewardPacing()
        {
            var catalog = Load<RelicCatalog>("Relics/RelicCatalog");
            var templates = AssetDatabase.FindAssets("t:RoomTemplate")
                .Select(guid => AssetDatabase.LoadAssetAtPath<RoomTemplate>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            var starter = Load<SwordDefinition>("StraightSword");
            int total = 0, spineRelics = 0, complete = 0;
            var distribution = new Dictionary<LootKind, int>();
            for (int seed = 0; seed < 1500; seed++)
            {
                var graph = DungeonGenerator.Generate(seed, templates);
                var result = RunRewards.Prepare(graph, starter, catalog);
                var replay = RunRewards.Prepare(graph, starter, catalog);
                Assert.That(result.Select(state => state.GeneratedRelic), Is.EqualTo(replay.Select(state => state.GeneratedRelic)));
                var unique = result.Select(state => state.GeneratedRelic).Where(item => item != null).ToArray();
                Assert.That(unique.Select(item => item.id).Distinct().Count(), Is.EqualTo(unique.Length));
                Assert.That(result[graph.Rooms.Single(room => room.Kind == RoomKind.Treasure).Id].GeneratedRelic, Is.Not.Null);

                int awards = 0;
                foreach (var room in graph.Rooms.TakeWhile(room => room.Kind != RoomKind.Final).Where(room => room.Kind == RoomKind.Combat))
                {
                    var state = result[room.Id];
                    distribution.TryGetValue(state.Bonus.Kind, out int count);
                    distribution[state.Bonus.Kind] = count + 1;
                    if (state.GeneratedRelic != null) awards++;
                }
                if (awards > 0) complete++;
                total += unique.Length;
                spineRelics += awards;
            }

            TestContext.Progress.WriteLine($"1,500 seeds, {total} relics including branches, {spineRelics} on spine and {complete} floors with a spine relic.");
            TestContext.Progress.WriteLine(string.Join(", ", distribution.Select(pair => $"{pair.Key} {pair.Value}")));
            Assert.That(total / 1500f, Is.InRange(2f, 4.5f));
            Assert.That(complete, Is.EqualTo(1500));
            Assert.That(distribution[LootKind.Weapon], Is.Positive);
            Assert.That(distribution[LootKind.Healing], Is.Positive);
        }
    }
}
