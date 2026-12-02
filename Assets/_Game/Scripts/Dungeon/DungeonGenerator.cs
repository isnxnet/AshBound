using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace Ashbound.Dungeon
{
    public static class DungeonGenerator
    {
        public static DungeonGraph Generate(int seed, IReadOnlyList<RoomTemplate> catalog)
        {
            var random = new Random(seed);
            var rooms = new List<DungeonNode>();
            var occupied = new HashSet<Vector2Int>();
            DungeonNode Add(Vector2Int cell, RoomKind kind)
            {
                var node = new DungeonNode(rooms.Count, cell, kind);
                rooms.Add(node);
                occupied.Add(cell);
                return node;
            }

            // Two monotone axes guarantee space for the spine and at least one door on each axis.
            var horizontal = random.Next(2) == 0 ? Vector2Int.left : Vector2Int.right;
            var vertical = random.Next(2) == 0 ? Vector2Int.up : Vector2Int.down;
            int fights = random.Next(4, 7);
            var steps = new List<Vector2Int> { horizontal, vertical };
            for (int i = 1; i < fights; i++)
                steps.Add(random.Next(2) == 0 ? horizontal : vertical);
            Shuffle(steps, random);

            var current = Add(Vector2Int.zero, RoomKind.Start);
            foreach (var step in steps)
            {
                var next = Add(current.Cell + step, rooms.Count > fights ? RoomKind.Final : RoomKind.Combat);
                current.Connect(next);
                current = next;
            }

            // Attach safe optional leaves to interior rooms and reserve those sockets before adding loops.
            var hosts = rooms.Where(room => room.Kind == RoomKind.Combat).ToArray();
            AddBranch(RoomKind.Treasure);
            AddBranch(RoomKind.Rest);
            if (random.Next(2) == 0)
                AddBranch(RoomKind.Combat);

            if (random.Next(3) == 0)
            {
                var shortcuts = (from a in rooms
                                 from b in rooms
                                 where a.Id < b.Id && a.Kind == RoomKind.Combat && b.Kind == RoomKind.Combat
                                     && Mathf.Abs(a.Cell.x - b.Cell.x) + Mathf.Abs(a.Cell.y - b.Cell.y) == 1
                                     && !a.Neighbors.Values.Contains(b)
                                 select (a, b)).ToList();
                if (shortcuts.Count > 0)
                {
                    var (a, b) = shortcuts[random.Next(shortcuts.Count)];
                    a.Connect(b);
                }
            }

            SelectTemplates(rooms, catalog, random);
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
                if (kind == RoomKind.Rest)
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

        private static void SelectTemplates(List<DungeonNode> rooms, IReadOnlyList<RoomTemplate> catalog, Random random)
        {
            var used = new HashSet<RoomTemplate>();
            foreach (var room in rooms)
            {
                var compatible = catalog.Where(template =>
                    template.kind == room.Kind && room.Neighbors.Keys.All(template.Supports)).ToList();
                if (compatible.Count == 0)
                    throw new InvalidOperationException($"No template fits {room.Kind} at {room.Cell}.");
                var fresh = compatible.Where(template => !used.Contains(template)).ToList();
                var pool = fresh.Count > 0 ? fresh : compatible;
                // Favor a smaller opening fight while leaving every compatible template possible.
                if (room.Id == 1 && random.Next(3) != 0)
                {
                    int lightest = pool.Min(template => template.guards.Length);
                    pool = pool.Where(template => template.guards.Length <= lightest + 1).ToList();
                }
                room.Template = pool[random.Next(pool.Count)];
                used.Add(room.Template);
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
