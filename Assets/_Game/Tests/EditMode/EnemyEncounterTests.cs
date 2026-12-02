using System.Collections.Generic;
using System.Linq;
using Ashbound.Dungeon;
using Ashbound.Enemies;
using NUnit.Framework;
using UnityEditor;

namespace Ashbound.Tests
{
    public sealed class EnemyEncounterTests
    {
        [Test]
        public void EveryArchetypeHasAValidPrefabAndWeaponConfiguration()
        {
            var roster = AssetDatabase.FindAssets("t:EnemyDefinition").Select(guid =>
                AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            Assert.That(roster.Select(enemy => enemy.kind).Distinct().Count(), Is.EqualTo(6));
            Assert.That(roster.All(enemy => enemy.prefab != null && enemy.health == enemy.prefab.maximum), Is.True);
            foreach (var enemy in roster.Where(enemy => enemy.kind != EnemyKind.Guard))
            {
                Assert.That(enemy.prefab.TryGetComponent<EnemyActor>(out var actor) && actor.definition == enemy, Is.True);
                Assert.That(enemy.attacks.Length, Is.GreaterThan(0));
                Assert.That(enemy.attacks.All(attack => attack.warningSprite != null && attack.impactCue != null), Is.True);
                Assert.That(enemy.prepare, Is.Not.Null);
                Assert.That(enemy.strike, Is.Not.SameAs(enemy.prepare));
            }
        }

        [Test]
        public void AThousandFloorsSelectReproducibleReachableEncountersWithinBudget()
        {
            var catalog = AssetDatabase.FindAssets("t:RoomTemplate").Select(guid =>
                AssetDatabase.LoadAssetAtPath<RoomTemplate>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            foreach (var room in catalog) DungeonValidation.ValidateTemplate(room);
            var seen = new HashSet<EncounterDefinition>();
            var roster = new HashSet<EnemyKind>();
            int mixed = 0;
            for (int seed = 0; seed < 1000; seed++)
            {
                var graph = DungeonGenerator.Generate(seed, catalog);
                var replay = DungeonGenerator.Generate(seed, catalog);
                foreach (var node in graph.Rooms.Where(room => room.Kind == RoomKind.Combat))
                {
                    var encounter = RoomEncounter.Select(node, seed);
                    Assert.That(encounter, Is.SameAs(RoomEncounter.Select(replay.Rooms[node.Id], seed)));
                    if (node.Id == 1) Assert.That(encounter, Is.Null);
                    if (encounter == null) continue;
                    Assert.That(encounter.Cost, Is.LessThanOrEqualTo(RoomEncounter.Budget(node.EncounterDepth)));
                    if (encounter.spawns.Select(spawn => spawn.enemy.kind).Distinct().Count() > 1) mixed++;
                    seen.Add(encounter);
                    roster.UnionWith(encounter.spawns.Select(spawn => spawn.enemy.kind));
                }
            }
            Assert.That(seen.Count, Is.EqualTo(catalog.Sum(room => room.encounters.Length)));
            Assert.That(roster.Count, Is.EqualTo(6));
            Assert.That(mixed, Is.GreaterThan(1500));
        }
    }
}
