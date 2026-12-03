using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace Ashbound.Dungeon
{
    public static class DungeonGenerator
    {
        public static DungeonGraph Generate(int seed, IReadOnlyList<RoomTemplate> catalog) => Build(seed, seed, catalog, null, null, true);

        internal static DungeonGraph Generate(int seed, IReadOnlyList<RoomTemplate> catalog, LevelDefinition level, RoomKind[] specials)
        {
            InvalidOperationException last = null;
            for (int attempt = 0; attempt < 5; attempt++)
            {
                int layoutSeed = attempt == 0 ? seed : DungeonSeed.Mix(seed, attempt, 31);
                try
                {
                    var graph = Build(seed, layoutSeed, catalog, level, specials, attempt < 4);
                    DungeonValidation.Validate(graph);
                    if (last != null) Debug.LogWarning($"Recovered invalid dungeon {level.title} seed {seed}: {last.Message}");
                    return graph;
                }
                catch (InvalidOperationException failure) { last = failure; }
            }
            throw new InvalidOperationException($"Could not generate {level.title} with seed {seed}.", last);
        }

        private static DungeonGraph Build(int seed, int layoutSeed, IReadOnlyList<RoomTemplate> catalog,
            LevelDefinition level, RoomKind[] specials, bool allowLoop)
        {
            var random = new Random(layoutSeed);
            var rooms = new List<DungeonNode>();
            var occupied = new HashSet<Vector2Int>();
            DungeonNode Add(Vector2Int cell, RoomKind kind)
            {
                var node = new DungeonNode(rooms.Count, cell, kind) { Level = level, CosmeticSeed = DungeonSeed.Mix(seed, rooms.Count, 510) };
                rooms.Add(node);
                occupied.Add(cell);
                return node;
            }

            // Two monotone axes guarantee space for the spine and at least one door on each axis.
            var horizontal = random.Next(2) == 0 ? Vector2Int.left : Vector2Int.right;
            var vertical = random.Next(2) == 0 ? Vector2Int.up : Vector2Int.down;
            int fights = level != null ? level.combatCount - level.optionalFights : random.Next(4, 7);
            var steps = new List<Vector2Int> { horizontal, vertical };
            for (int i = 1; i < fights; i++)
                steps.Add(random.Next(2) == 0 ? horizontal : vertical);
            Shuffle(steps, random);

            var current = Add(Vector2Int.zero, RoomKind.Start);
            current.OnMainRoute = true;
            foreach (var step in steps)
            {
                var next = Add(current.Cell + step, rooms.Count > fights ? level?.Destination ?? RoomKind.Final : RoomKind.Combat);
                next.OnMainRoute = true;
                current.Connect(next);
                current = next;
            }

            // Attach safe optional leaves to interior rooms and reserve those sockets before adding loops.
            var hosts = rooms.Where(room => room.Kind == RoomKind.Combat).ToArray();
            if (level == null)
            {
                AddBranch(RoomKind.Treasure);
                AddBranch(RoomKind.Rest);
                if (random.Next(2) == 0) AddBranch(RoomKind.Combat);
            }
            else
            {
                for (int i = 0; i < level.optionalFights; i++) AddBranch(RoomKind.Combat);
                foreach (var kind in specials) AddBranch(kind);
            }

            if (allowLoop && (level == null ? random.Next(3) == 0 : random.NextDouble() < level.loopChance))
            {
                var shortcuts = (from a in rooms
                                 from b in rooms
                                 where a.Id < b.Id && a.Kind == RoomKind.Combat && b.Kind == RoomKind.Combat
                                     && Mathf.Abs(a.Cell.x - b.Cell.x) + Mathf.Abs(a.Cell.y - b.Cell.y) == 1
                                     && !a.Neighbors.Values.Contains(b)
                                     && (level == null || !a.OnMainRoute || !b.OnMainRoute)
                                 select (a, b)).ToList();
                if (shortcuts.Count > 0)
                {
                    var (a, b) = shortcuts[random.Next(shortcuts.Count)];
                    a.Connect(b);
                }
            }

            SelectTemplates(rooms, catalog, level == null ? random : new Random(DungeonSeed.Mix(layoutSeed, 0, 101)), seed);
            return new DungeonGraph(seed, rooms);

            void AddBranch(RoomKind kind)
            {
                var candidates = (from host in hosts
                                  from side in Enum.GetValues(typeof(DoorSide)).Cast<DoorSide>()
                                  let cell = host.Cell + DoorSides.Offset(side)
                                  where !occupied.Contains(cell)
                                  select (host, cell)).ToList();
                if (candidates.Count == 0)
                    throw new InvalidOperationException("The spine has no space for an optional room.");
                if (kind.Special() && level != null && level.boss)
                {
                    int threshold = hosts.Max(host => host.Id) - 2;
                    if (candidates.Any(option => option.host.Id >= threshold))
                        candidates.RemoveAll(option => option.host.Id < threshold);
                }
                else if (kind == RoomKind.Rest)
                {
                    float halfway = (hosts.Length + 1) * 0.5f;
                    float closest = candidates.Min(option => Mathf.Abs(option.host.Id - halfway));
                    candidates.RemoveAll(option => Mathf.Abs(option.host.Id - halfway) > closest);
                }
                var (from, destination) = candidates[random.Next(candidates.Count)];
                var branch = Add(destination, kind);
                branch.EncounterDepth = from.EncounterDepth + 1;
                from.Connect(branch);
            }
        }

        private static void SelectTemplates(List<DungeonNode> rooms, IReadOnlyList<RoomTemplate> catalog, Random random, int seed)
        {
            var used = new HashSet<RoomTemplate>();
            RoomTemplate previousCombat = null;
            int advancedCount = 0;
            int levelNumber = rooms[0].Level == null ? 0 : rooms[0].Level.combatCount - 3;
            int combatIndex = 0;
            foreach (var room in rooms)
            {
                var compatible = catalog.Where(template =>
                    template.kind == room.Kind && template.primary == null &&
                    (!template.advanced || levelNumber >= template.firstLevel) &&
                    room.Neighbors.Keys.All(template.Supports)).ToList();
                if (compatible.Count == 0)
                    throw new InvalidOperationException($"No template fits {room.Kind} at {room.Cell}.");
                var fresh = compatible.Where(template => !used.Contains(template)).ToList();
                var pool = fresh.Count > 0 ? fresh : compatible;
                if (room.Level != null && room.Kind == RoomKind.Combat && pool.Count > 1) pool.Remove(previousCombat);
                // Favor a smaller opening fight while leaving every compatible template possible.
                if (room.Id == 1 && levelNumber == 0 && random.Next(3) != 0)
                {
                    int lightest = pool.Min(template => template.guards.Length);
                    pool = pool.Where(template => template.guards.Length <= lightest + 1).ToList();
                }
                var selected = room.Kind == RoomKind.Combat && levelNumber != 0 ? ChooseCombat(pool) : pool[random.Next(pool.Count)];
                used.Add(selected);
                room.Template = selected;
                if (room.Kind != RoomKind.Combat) continue;
                combatIndex++;
                previousCombat = selected;
                if (!selected.advanced) continue;
                advancedCount++;
                var variation = new Random(DungeonSeed.Mix(seed, room.Id, 102));
                var variants = selected.variants.Where(candidate => room.Neighbors.Keys.All(candidate.Supports)).ToArray();
                if (variants.Length > 0 && variation.Next(3) == 0) room.Template = variants[variation.Next(variants.Length)];
            }

            RoomTemplate ChooseCombat(List<RoomTemplate> pool)
            {
                // Leave an ordinary grounded room in the mix and introduce a catwalk early in the run.
                if (combatIndex == 1 && advancedCount == 0 && pool.Any(template => template.advanced))
                    pool = pool.Where(template => template.advanced).ToList();
                if (combatIndex >= 3 && combatIndex == advancedCount && pool.Any(template => !template.advanced))
                    pool = pool.Where(template => !template.advanced).ToList();
                int roll = random.Next(pool.Sum(Weight));
                foreach (var candidate in pool)
                {
                    roll -= Weight(candidate);
                    if (roll < 0) return candidate;
                }
                return pool[^1];
            }

            int Weight(RoomTemplate template)
            {
                if (!template.advanced) return previousCombat?.advanced == false ? 3 : 6;
                int weight = Mathf.Max(4, 18 - Mathf.Abs(levelNumber - template.preferredLevel) * 4);
                if (previousCombat?.shape == template.shape) weight = Mathf.Max(1, weight / 5);
                if (combatIndex == 0 && levelNumber == 1 && template.shape == RoomShape.Tall) weight /= 3;
                return Mathf.Max(1, weight);
            }
        }

        private static void Shuffle<T>(IList<T> values, Random random)
        {
            for (int i = values.Count - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                (values[i], values[other]) = (values[other], values[i]);
            }
        }
    }
}
