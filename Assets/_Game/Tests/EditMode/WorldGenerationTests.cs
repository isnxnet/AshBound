using System;
using System.Collections.Generic;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Relics;
using NUnit.Framework;
using UnityEditor;

namespace Ashbound.Tests
{
    public sealed class WorldGenerationTests
    {
        private WorldDefinition world;
        private RelicCatalog relics;

        [SetUp]
        public void ReadAssets()
        {
            world = AssetDatabase.LoadAssetAtPath<WorldDefinition>("Assets/_Game/Data/Progression/ForgottenPrison.asset");
            relics = AssetDatabase.FindAssets("t:RelicCatalog").Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<RelicCatalog>).Single();
        }

        [Test]
        public void OneThousandFullRunsHaveValidAndReproducibleFiveLevelLayouts()
        {
            Assert.That(world.levels, Has.Length.EqualTo(5));
            Assert.That(world.nextWorld, Is.Null);
            Assert.That(AssetDatabase.FindAssets("t:WorldDefinition"), Has.Length.EqualTo(1));
            var combinations = new HashSet<string>();
            int[] extra = new int[5];
            for (int i = 0; i < 1000; i++)
            {
                int seed = i % 2 == 0 ? i : -i;
                var sets = new List<RoomKind[]>();
                var derived = new HashSet<int>();
                int lastSize = 0;
                for (int level = 0; level < 5; level++)
                {
                    var graph = world.Generate(seed, level);
                    var replay = world.Generate(seed, level);
                    Assert.That(Fingerprint(replay), Is.EqualTo(Fingerprint(graph)), $"Run {seed} level {world.Code(level)}");
                    Assert.That(derived.Add(graph.Seed), Is.True);
                    Assert.That(graph.Destination.Kind, Is.EqualTo(level == 4 ? RoomKind.Final : RoomKind.Exit));
                    Assert.That(graph.Rooms.Count(room => room.Kind == RoomKind.Combat), Is.EqualTo(4 + level));
                    var special = graph.Rooms.Where(room => room.Kind.Special()).Select(room => room.Kind).ToArray();
                    Assert.That(special.Length, Is.InRange(2, level < 3 ? 2 : 3));
                    Assert.That(graph.Rooms.Count, Is.GreaterThanOrEqualTo(lastSize));
                    Assert.That(graph.Rooms.All(room => room.Neighbors.Count > 0));
                    lastSize = graph.Rooms.Count;
                    if (special.Length == 3) extra[level]++;
                    sets.Add(special);
                    combinations.Add(world.Code(level) + "/" + string.Join(",", special.OrderBy(kind => kind)));
                }
                Assert.That(sets[0].Concat(sets[1]), Has.Member(RoomKind.Merchant).And.Member(RoomKind.Treasure));
                Assert.That(sets[3].Concat(sets[4]), Has.Member(RoomKind.Merchant));
                Assert.That(sets[0], Has.No.Member(RoomKind.Forge));
            }
            Assert.That(combinations.Count, Is.GreaterThan(20));
            Assert.That(extra[3], Is.InRange(430, 570));
            Assert.That(extra[4], Is.InRange(430, 570));
            foreach (int seed in new[] { int.MinValue, int.MaxValue })
                for (int level = 0; level < 5; level++) DungeonValidation.Validate(world.Generate(seed, level));
            TestContext.Out.WriteLine($"1,000 runs. Third-room rates: 1-4 {extra[3] / 10f:0.0}% and 1-5 {extra[4] / 10f:0.0}%.");
        }

        [Test]
        public void AuthoredSpawnSpaceSupportsIncreasingEnemyPressure()
        {
            double previousCost = 0, previousCount = 0;
            for (int level = 0; level < world.levels.Length; level++)
            {
                int rooms = 0, cost = 0, actors = 0;
                var kinds = new HashSet<int>();
                for (int seed = 0; seed < 120; seed++)
                {
                    var graph = world.Generate(seed, level);
                    foreach (var node in graph.Rooms.Where(node => node.Kind == RoomKind.Combat))
                    {
                        var plan = EncounterPlanner.Plan(node, graph.Seed, world.enemies);
                        Assert.That(plan.Length, Is.InRange(1, graph.Level.maxEnemies));
                        int pressure = plan.Sum(spawn => spawn.enemy.difficulty);
                        Assert.That(pressure, Is.LessThanOrEqualTo(graph.Level.Budget(node.EncounterDepth)));
                        for (int i = 0; i < plan.Length; i++)
                        {
                            var spawn = plan[i];
                            Assert.That(EncounterPlanner.Fits(node, spawn.enemy, spawn.position), Is.True, node.Template.title);
                            Assert.That(graph.Level.roster, Has.Member(spawn.enemy.kind));
                            kinds.Add((int)spawn.enemy.kind);
                        }
                        rooms++;
                        cost += pressure;
                        actors += plan.Length;
                    }
                }
                double averageCost = (double)cost / rooms, averageCount = (double)actors / rooms;
                Assert.That(averageCost, Is.GreaterThan(previousCost), world.Code(level));
                Assert.That(averageCount, Is.GreaterThan(previousCount), world.Code(level));
                previousCost = averageCost;
                previousCount = averageCount;
                TestContext.Out.WriteLine($"{world.Code(level)}: {averageCount:0.00} actors and {averageCost:0.00} budget of {rooms} rooms. {kinds.Count} archetypes.");
            }
        }

        [Test]
        public void SeededEconomyRetainsPurchasingPowerAndExhaustionHasFallbacks()
        {
            const int samples = 140;
            int[] earned = new int[5], relicsByLevel = new int[5], upgrades = new int[5], affordable = new int[5];
            int[] counts = new int[8];
            int shops = 0, priceSum = 0, offerCount = 0, weaponVaults = 0, unaffordableEarly = 0, buyoutEarly = 0;
            for (int seed = 0; seed < samples; seed++)
            {
                var owned = new HashSet<string>();
                var upgraded = new HashSet<string>();
                var starter = world.merchandise[seed % world.merchandise.Length];
                int balance = 0;
                for (int level = 0; level < 5; level++)
                {
                    var graph = world.Generate(seed, level);
                    var states = RunRewards.Prepare(graph, starter, relics, world, owned);
                    foreach (var node in graph.Rooms.Where(room => room.Kind.Special())) counts[(int)node.Kind]++;
                    int income = 0;
                    foreach (var node in graph.Rooms.Where(room => room.Kind is RoomKind.Combat or RoomKind.Treasure))
                    {
                        var state = states[node.Id];
                        income += state.PlannedSpawns?.Sum(spawn => spawn.enemy.Heavy ? 3 : 1) ?? 0;
                        income += state.Bonus.Kind == LootKind.Marks ? state.Bonus.Units : 0;
                        if (state.GeneratedRelic != null) Assert.That(owned.Add(state.GeneratedRelic.id), Is.True);
                        else if (node.Kind == RoomKind.Treasure)
                        {
                            Assert.That(state.Bonus.Kind, Is.EqualTo(LootKind.Weapon));
                            Assert.That(state.Bonus.Weapon, Is.Not.Null);
                            weaponVaults++;
                        }
                    }
                    earned[level] += income;
                    balance += income;
                    foreach (var shop in states.Where(state => state.Stock.Length > 0))
                    {
                        shops++;
                        Assert.That(shop.Stock.Length, Is.InRange(3, 4));
                        int options = shop.Stock.Count(o => o.Price <= balance);
                        affordable[level] += options;
                        if (level < 2 && options == 0) unaffordableEarly++;
                        if (level < 2 && shop.Stock.Sum(item => item.Price) <= balance) buyoutEarly++;
                        foreach (var offer in shop.Stock) { priceSum += offer.Price; offerCount++; }
                        var buy = shop.Stock.Where(item => item.Price <= balance && item.Reward.Kind == LootKind.Relic)
                            .OrderBy(item => item.Price).FirstOrDefault();
                        if (buy != null) { Assert.That(owned.Add(buy.Reward.Relic.id), Is.True); balance -= buy.Price; }
                        else if (shop.Stock[0].Price <= balance && seed % 2 == 0) balance -= shop.Stock[0].Price;
                    }
                    if (graph.Rooms.Any(room => room.Kind == RoomKind.Forge))
                    {
                        var upgrade = relics.entries.Where(item => owned.Contains(item.id) && !upgraded.Contains(item.id) && item.upgradePrice <= balance)
                            .OrderBy(item => item.upgradePrice).FirstOrDefault();
                        if (upgrade != null) { upgraded.Add(upgrade.id); balance -= upgrade.upgradePrice; upgrades[level]++; }
                    }
                    relicsByLevel[level] += owned.Count;
                    Assert.That(balance, Is.GreaterThanOrEqualTo(0));
                }
            }
            Assert.That(unaffordableEarly, Is.LessThan(samples / 8));
            Assert.That(buyoutEarly, Is.LessThan(samples / 8));
            Assert.That(upgrades.Sum(), Is.Positive);
            Assert.That(weaponVaults, Is.Positive);
            var exhausted = new HashSet<string>(relics.entries.Select(item => item.id));
            var guaranteed = Enumerable.Range(0, 30).Select(seed => world.Generate(seed, 0))
                .First(graph => graph.Rooms.Any(node => node.Kind == RoomKind.Treasure));
            var fallback = RunRewards.Prepare(guaranteed, world.merchandise[0], relics, world, exhausted)
                [guaranteed.Rooms.Single(node => node.Kind == RoomKind.Treasure).Id];
            Assert.That(fallback.GeneratedRelic, Is.Null);
            Assert.That(fallback.Bonus.Kind, Is.EqualTo(LootKind.Weapon));
            Assert.That(fallback.Bonus.Weapon, Is.Not.Null);
            string Averages(int[] values) => string.Join(", ", values.Select(amount => ((double)amount / samples).ToString("0.00")));
            TestContext.Out.WriteLine($"{samples} exploratory runs. Income by level: {Averages(earned)}, total {earned.Sum() / (float)samples:0.0}. " +
                $"Relics by level: {Averages(relicsByLevel)}. Affordable offers: {Averages(affordable)}. Purchasable forge upgrades: {string.Join(", ", upgrades)}. " +
                $"Offers in {shops} shops averaged {priceSum / (float)offerCount:0.0} marks, {weaponVaults} weapon vaults. " +
                $"Merchant {counts[(int)RoomKind.Merchant]}, treasure {counts[(int)RoomKind.Treasure]}, forge {counts[(int)RoomKind.Forge]}, rest {counts[(int)RoomKind.Rest]}.");
        }

        [Test]
        public void EightUpgradesHaveCompatibleTypesAndChangeTheirIntendedEffect()
        {
            Assert.That(relics.entries.Length, Is.EqualTo(8));
            foreach (var item in relics.entries)
            {
                Assert.That(item.upgradePrice, Is.InRange(25, 45));
                Assert.That(item.upgradeDescription, Is.Not.Empty);
                Assert.That(item.upgradedEffect.GetType(), Is.EqualTo(item.effect.GetType()));
                switch (item.upgradedEffect)
                {
                    case EmberHeartEffect value: Assert.That(value.extraBurnDamage, Is.EqualTo(1)); break;
                    case FracturedMirrorEffect value: Assert.That(value.fragments, Is.EqualTo(3)); break;
                    case ThunderstepEffect value: Assert.That(value.damage, Is.GreaterThan(((ThunderstepEffect)item.effect).damage)); break;
                    case PhantomBladeEffect value: Assert.That(value.chance, Is.GreaterThan(((PhantomBladeEffect)item.effect).chance)); break;
                    case BloodBloomEffect value: Assert.That(value.chance, Is.GreaterThan(((BloodBloomEffect)item.effect).chance)); break;
                    case GravityStoneEffect value: Assert.That(value.size.x, Is.GreaterThan(((GravityStoneEffect)item.effect).size.x)); break;
                    case FrozenClockEffect value: Assert.That(value.duration, Is.GreaterThan(((FrozenClockEffect)item.effect).duration)); break;
                    case IronSoulEffect value: Assert.That(value.maxHealth, Is.EqualTo(((IronSoulEffect)item.effect).maxHealth + 1)); break;
                    default: Assert.Fail(item.title); break;
                }
            }
        }

        private static string Fingerprint(DungeonGraph graph) => string.Join("|", graph.Rooms.Select(room =>
            $"{room.Id}/{room.Cell}/{room.Template.name}/{string.Join(",", room.Neighbors.Values.Select(other => other.Id).OrderBy(id => id))}"));
    }
}
