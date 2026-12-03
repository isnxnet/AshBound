using System.Collections.Generic;
using System.Linq;
using Ashbound.Dungeon;
using Ashbound.Enemies;
using Ashbound.Player;
using NUnit.Framework;
using UnityEditor;

namespace Ashbound.Tests
{
    public sealed class AdvancedRoomTests
    {
        private const string WorldPath = "Assets/_Game/Data/Progression/ForgottenPrison.asset";

        [Test]
        public void NewRoomsAndMirrorsHaveRoundTripRoutesBetweenTheirDoorsAndCombatSurfaces()
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(WorldPath);
            var movement = AssetDatabase.LoadAssetAtPath<MovementSettings>("Assets/_Game/Data/PrisonMovement.asset");
            var rooms = world.rooms.Where(room => room.advanced).ToArray();
            Assert.That(rooms, Has.Length.EqualTo(17));
            Assert.That(rooms.Sum(room => room.variants.Length), Is.EqualTo(6));
            foreach (var room in rooms.SelectMany(primary => primary.variants.Prepend(primary)))
            {
                DungeonValidation.ValidateTemplate(room);
                RoomTraversal.Validate(room, movement);
                Assert.That(room.platforms.Any(platform => platform.OneWay), Is.True, room.name);
            }
        }

        [Test]
        public void OneThousandFiveLevelRunsUseValidatedRoomsAndCompatibleEncounters()
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(WorldPath);
            var used = new HashSet<RoomTemplate>();
            var visitedLevels = new int[5];
            int encounters = 0, elevated = 0, air = 0, heavy = 0;
            for (int i = 0; i < 1000; i++)
            for (int level = 0; level < world.levels.Length; level++)
            {
                int seed = i % 2 == 0 ? i : -i;
                var graph = world.Generate(seed, level);
                var combat = graph.Rooms.Where(node => node.Kind == RoomKind.Combat).ToArray();
                Assert.That(combat.Select(node => node.Template.Identity).Distinct().Count(), Is.EqualTo(combat.Length));
                Assert.That(combat.Any(node => node.Template.advanced) && combat.Any(node => !node.Template.advanced), Is.True);
                foreach (var node in combat)
                {
                    if (!node.Template.advanced) continue;
                    string label = $"{seed} / {world.Code(level)} / {node.Template.name}";
                    Assert.That(node.Template.firstLevel, Is.LessThanOrEqualTo(level + 1), label);
                    var actors = EncounterPlanner.Plan(node, graph.Seed, world.enemies);
                    var replay = EncounterPlanner.Plan(node, graph.Seed, world.enemies);
                    Assert.That(actors, Is.EqualTo(replay), label);
                    Assert.That(actors.Length, Is.InRange(1, node.Template.encounterCapacity), label);
                    Assert.That(actors.Sum(actor => actor.enemy.difficulty), Is.LessThanOrEqualTo(graph.Level.Budget(node.EncounterDepth)), label);
                    foreach (var actor in actors)
                    {
                        Assert.That(EncounterPlanner.Fits(node, actor.enemy, actor.position), Is.True, label);
                        Assert.That(graph.Level.roster, Has.Member(actor.enemy.kind), label);
                        if (actor.role == SpawnRole.Perch && actor.enemy.kind is EnemyKind.Archer or EnemyKind.Bomber or EnemyKind.Acolyte)
                            elevated++;
                        if (actor.enemy.Flying) air++;
                        if (!actor.enemy.Heavy) continue;
                        heavy++;
                        Assert.That(node.Template.reinforcementMarkers.Any(marker =>
                            marker.heavy && marker.position == actor.position), Is.True, label);
                    }
                    used.Add(node.Template);
                    encounters++;
                    visitedLevels[level]++;
                }
            }
            Assert.That(used.Count, Is.EqualTo(23));
            Assert.That(elevated, Is.Positive);
            Assert.That(air, Is.Positive);
            Assert.That(heavy, Is.Positive);
            TestContext.Out.WriteLine($"{encounters} advanced encounters ({string.Join(", ", visitedLevels)} per floor), " +
                $"{elevated} elevated ranged spawns, {air} aerial spawns and {heavy} Sentinel spawns.");
        }
    }
}
