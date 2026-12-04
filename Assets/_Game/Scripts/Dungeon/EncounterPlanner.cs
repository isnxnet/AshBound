using System;
using System.Collections.Generic;
using System.Linq;
using Ashbound.Enemies;
using UnityEngine;

namespace Ashbound.Dungeon
{
    [Serializable]
    public struct EnemyMarker
    {
        public Vector2 position;
        public SpawnRole role;
        public float surfaceWidth, clearance;
        public bool firingLane, heavy;
    }

    public static class EncounterPlanner
    {
        public static EnemySpawn[] Plan(DungeonNode node, int seed, IReadOnlyList<EnemyDefinition> enemies)
        {
            if (node.Kind != RoomKind.Combat || node.Level == null) return Array.Empty<EnemySpawn>();
            var level = node.Level;
            var template = node.Template;
            var random = new System.Random(DungeonSeed.Mix(seed, node.Id, 310));
            var placement = new System.Random(DungeonSeed.Mix(seed, node.Id, 311));
            var roster = enemies.Where(enemy => level.roster.Contains(enemy.kind)).ToArray();
            var chosen = new List<EnemySpawn>(level.maxEnemies);
            var guard = roster.First(enemy => enemy.kind == EnemyKind.Guard);
            bool opening = node.EncounterDepth == 1 && level.minBudget == 4;
            if (opening && !template.advanced)
                return template.guards.Take(level.Budget(node.EncounterDepth) / guard.difficulty)
                    .Select(point => new EnemySpawn { enemy = guard, position = point,
                    role = point.y < 0.14f ? SpawnRole.Floor : SpawnRole.Perch }).ToArray();

            int budget = level.Budget(node.EncounterDepth);
            int capacity = Capacity(template);
            int count = Mathf.Min(capacity, random.Next(level.minEnemies, level.maxEnemies + 1));
            var authored = template.encounters.Where(item => item.firstFight <= node.EncounterDepth && item.Cost <= budget &&
                item.spawns.Length <= count && item.spawns.Count(spawn => spawn.enemy.difficulty >= 3) <= level.majorEnemies &&
                item.spawns.All(spawn => level.roster.Contains(spawn.enemy.kind))).ToArray();
            if (authored.Length > 0 && random.Next(4) != 0)
            {
                var formation = authored[random.Next(authored.Length)];
                chosen.AddRange(formation.spawns);
                budget -= formation.Cost;
            }

            while (chosen.Count < count && budget >= 2)
            {
                int majors = chosen.Count(spawn => spawn.enemy.difficulty >= 3);
                var eligible = new List<(EnemyDefinition Enemy, int Weight, List<(EnemyMarker Marker, int Weight)> Slots)>();
                foreach (var enemy in roster)
                {
                    int peers = chosen.Count(spawn => spawn.enemy == enemy);
                    if (enemy.difficulty > budget || (enemy.difficulty >= 3 && majors >= level.majorEnemies) ||
                        (opening && enemy != guard) || (template.restricted && enemy.kind is EnemyKind.Sentinel or EnemyKind.Acolyte) ||
                        peers >= (enemy.kind == EnemyKind.Guard ? 3 : enemy.difficulty >= 3 ? 1 : 2)) continue;
                    var slots = new List<(EnemyMarker Marker, int Weight)>();
                    foreach (var marker in template.reinforcementMarkers)
                    {
                        if (enemy.Flying != (marker.role == SpawnRole.Air) ||
                            (enemy.Heavy && (marker.role != SpawnRole.Floor || (template.advanced && !marker.heavy))) ||
                            (template.advanced && marker.role != SpawnRole.Air && !Compatible(enemy, marker, template)) ||
                            chosen.Any(spawn => Vector2.Distance(spawn.position, marker.position) < 2.15f) ||
                            !Fits(node, enemy, marker.position)) continue;
                        int preference = enemy.kind switch
                        {
                            EnemyKind.Guard when chosen.Count == 0 => 8,
                            EnemyKind.Guard => 4,
                            EnemyKind.Archer or EnemyKind.Acolyte or EnemyKind.Bomber when marker.role == SpawnRole.Perch => 12,
                            EnemyKind.Bat when template.shape == RoomShape.Tall => 10,
                            _ when enemy.difficulty >= 3 && level.minBudget >= 10 => 7,
                            _ => 3
                        };
                        if (enemy.kind == EnemyKind.Guard && marker.role == SpawnRole.Perch)
                            preference = template.advanced ? (opening ? 1 : 3) : 1;
                        slots.Add((marker, preference));
                    }
                    if (slots.Count != 0) eligible.Add((enemy, slots.Max(slot => slot.Weight), slots));
                }
                if (eligible.Count == 0) break;
                var option = Pick(eligible, item => item.Weight, random);
                var slot = Pick(option.Slots, item => item.Weight, placement).Marker;
                chosen.Add(new EnemySpawn { enemy = option.Enemy, position = slot.position, role = slot.role });
                budget -= option.Enemy.difficulty;
            }
            if (chosen.Count == 0)
                throw new InvalidOperationException($"{template.title} has no usable encounter on {level.title}.");
            return chosen.ToArray();
        }

        internal static int Capacity(RoomTemplate template) => template.encounterCapacity > 0 ? template.encounterCapacity :
            template.size.x < 25f ? 5 : template.size.x < 31f ? 6 : 7;

        private static T Pick<T>(List<T> items, Func<T, int> weight, System.Random random)
        {
            int roll = random.Next(items.Sum(weight));
            foreach (T item in items)
            {
                roll -= weight(item);
                if (roll < 0) return item;
            }
            throw new InvalidOperationException("Encounter selection needs positive weights.");
        }

        private static bool Compatible(EnemyDefinition enemy, EnemyMarker marker, RoomTemplate room)
        {
            if (marker.clearance + 0.03f < enemy.bodySize.y || marker.surfaceWidth < enemy.bodySize.x + 0.7f) return false;
            if (enemy.kind is EnemyKind.Archer or EnemyKind.Acolyte) return marker.firingLane;
            if (enemy.kind != EnemyKind.Bomber) return true;
            return marker.firingLane && marker.clearance >= (room.restricted ? 3.7f : 2.9f);
        }

        public static bool Fits(DungeonNode node, EnemyDefinition enemy, Vector2 point)
        {
            var template = node.Template;
            var size = enemy.bodySize;
            if (template.advanced)
            {
                if (!RoomGeometry.Clear(template, RoomGeometry.Body(point, size)) ||
                    node.Neighbors.Keys.Any(side => Vector2.Distance(template.Entrance(side).arrival, point) < 3.5f)) return false;
                if (enemy.Flying) return true;
                return RoomGeometry.Support(template, point, size.x + 0.25f, out var surface) &&
                    (!enemy.Heavy || (!surface.OneWay && surface.size.x >= 8f && surface.Bounds.yMin <= 0f));
            }
            var body = new Rect(point + new Vector2(-size.x * 0.5f, 0.016f), size);
            if (body.xMin < -template.size.x * 0.5f || body.xMax > template.size.x * 0.5f ||
                body.yMin <= 0f || body.yMax > template.size.y) return false;
            if (node.Neighbors.Keys.Any(side => Vector2.Distance(template.Entrance(side).arrival, point) < 3.5f)) return false;
            var terrain = template.platforms.Concat(template.upperRoute).Select(platform => platform.Bounds);
            bool supported = enemy.Flying || point.y < 0.14f;
            foreach (var platform in terrain)
            {
                if (body.Overlaps(platform)) return false;
                if (Mathf.Abs(platform.yMax - point.y) < 0.12f &&
                    point.x > platform.xMin + size.x * 0.45f && point.x < platform.xMax - size.x * 0.45f)
                    supported = true;
            }
            return supported && (!enemy.Flying || point.y <= 4.65f);
        }
    }
}
