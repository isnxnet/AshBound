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
    }

    public static class EncounterPlanner
    {
        public static EnemySpawn[] Plan(DungeonNode node, int seed, IReadOnlyList<EnemyDefinition> enemies)
        {
            if (node.Kind != RoomKind.Combat || node.Level == null) return Array.Empty<EnemySpawn>();
            var level = node.Level;
            var template = node.Template;
            var random = new System.Random(DungeonSeed.Mix(seed, node.Id, 310));
            var roster = enemies.Where(enemy => level.roster.Contains(enemy.kind)).ToArray();
            var chosen = new List<EnemySpawn>(level.maxEnemies);
            var guard = roster.First(enemy => enemy.kind == EnemyKind.Guard);
            if (node.EncounterDepth == 1 && level.minBudget == 4)
                return template.guards.Take(level.Budget(node.EncounterDepth) / guard.difficulty)
                    .Select(point => new EnemySpawn { enemy = guard, position = point,
                    role = point.y < 0.14f ? SpawnRole.Floor : SpawnRole.Perch }).ToArray();

            int budget = level.Budget(node.EncounterDepth);
            int capacity = template.size.x < 25f ? 5 : template.size.x < 31f ? 6 : 7;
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
                var eligible = new List<(EnemySpawn Spawn, int Weight)>();
                foreach (var enemy in roster)
                {
                    int peers = chosen.Count(spawn => spawn.enemy == enemy);
                    if (enemy.difficulty > budget || (enemy.difficulty >= 3 && majors >= level.majorEnemies) ||
                        peers >= (enemy.kind == EnemyKind.Guard ? 3 : enemy.difficulty >= 3 ? 1 : 2)) continue;
                    foreach (var marker in template.reinforcementMarkers)
                    {
                        if (enemy.Flying != (marker.role == SpawnRole.Air) ||
                            (enemy.Heavy && marker.role != SpawnRole.Floor) ||
                            chosen.Any(spawn => Vector2.Distance(spawn.position, marker.position) < 2.15f) ||
                            !Fits(node, enemy, marker.position)) continue;
                        int preference = enemy.kind switch
                        {
                            EnemyKind.Guard when chosen.Count == 0 => 8,
                            EnemyKind.Guard => 4,
                            EnemyKind.Archer or EnemyKind.Acolyte when marker.role == SpawnRole.Perch => 8,
                            _ when enemy.difficulty >= 3 && level.minBudget >= 10 => 7,
                            _ => 3
                        };
                        if (enemy.kind == EnemyKind.Guard && marker.role == SpawnRole.Perch) preference = 1;
                        eligible.Add((new EnemySpawn { enemy = enemy, position = marker.position, role = marker.role }, preference));
                    }
                }
                if (eligible.Count == 0) break;
                int roll = random.Next(eligible.Sum(option => option.Weight));
                foreach (var option in eligible)
                {
                    roll -= option.Weight;
                    if (roll >= 0) continue;
                    chosen.Add(option.Spawn);
                    budget -= option.Spawn.enemy.difficulty;
                    break;
                }
            }
            if (chosen.Count == 0)
                throw new InvalidOperationException($"{template.title} has no usable encounter on {level.title}.");
            return chosen.ToArray();
        }

        public static bool Fits(DungeonNode node, EnemyDefinition enemy, Vector2 point)
        {
            var template = node.Template;
            var size = enemy.bodySize;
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
