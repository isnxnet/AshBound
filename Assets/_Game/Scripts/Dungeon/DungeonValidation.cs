using System;
using System.Collections.Generic;
using System.Linq;
using Ashbound.Enemies;
using UnityEngine;

namespace Ashbound.Dungeon
{
    public static class DungeonValidation
    {
        public static void Validate(DungeonGraph graph)
        {
            var rooms = graph.Rooms;
            if (graph.Level == null) Require(rooms.Count is >= 7 and <= 12, "Room count is outside the floor budget.");
            Require(graph.Start.Kind == RoomKind.Start && rooms.Count(room => room.Kind == RoomKind.Start) == 1,
                "The floor needs one entrance.");
            Require(rooms.Count(room => room.Kind is RoomKind.Exit or RoomKind.Final) == 1 &&
                graph.Destination.Neighbors.Count == 1, "Expected one terminal destination.");
            int combat = rooms.Count(room => room.Kind == RoomKind.Combat);
            if (graph.Level is { } level)
            {
                var specials = rooms.Where(room => room.Kind.Special()).ToArray();
                Require(graph.Destination.Kind == level.Destination, "Wrong terminal room for this level.");
                Require(combat == level.combatCount, "Unexpected combat room count.");
                Require(specials.Length >= level.specialCount && specials.Length <= level.specialCount + (level.extraSpecialChance > 0 ? 1 : 0),
                    "Unexpected special-room count.");
                Require(specials.All(room => room.Neighbors.Count == 1) && specials.Select(room => room.Kind).Distinct().Count() == specials.Length,
                    "Special rooms must be distinct optional branches.");
                Require(rooms.Count == combat + specials.Length + 2, "Unexpected floor size.");
            }
            else
            {
                Require(combat is >= 4 and <= 7, "Unexpected combat room count.");
                Require(rooms.Count(room => room.Kind == RoomKind.Treasure && room.Neighbors.Count == 1) == 1,
                    "Treasure must be reachable through an optional dead end.");
            }
            Require(rooms.Any(room => room.Neighbors.Count >= 3), "Expected a branching route.");
            Require(rooms.Select(room => room.Id).Distinct().Count() == rooms.Count, "Duplicate room ID.");
            Require(rooms.Select(room => room.Cell).Distinct().Count() == rooms.Count, "Overlapping room cells.");

            var distance = new Dictionary<DungeonNode, int> { [graph.Start] = 0 };
            var frontier = new Queue<DungeonNode>();
            frontier.Enqueue(graph.Start);
            while (frontier.Count > 0)
            {
                var room = frontier.Dequeue();
                Require(room.Template.kind == room.Kind, "Template type mismatch.");
                foreach (var connection in room.Neighbors)
                {
                    var side = connection.Key;
                    var other = connection.Value;
                    var opposite = DoorSides.Opposite(side);
                    Require(room.Cell + DoorSides.Offset(side) == other.Cell && rooms.Contains(other), "Invalid room cell.");
                    Require(other.Neighbors.TryGetValue(opposite, out var back) && back == room, "One-sided connection.");
                    Require(room.Template.Supports(side) && other.Template.Supports(opposite), "Incompatible doors.");
                    if (distance.TryAdd(other, distance[room] + 1)) frontier.Enqueue(other);
                }
            }
            Require(distance.Count == rooms.Count, "The floor contains unreachable rooms.");
            if (graph.Level != null)
                Require(distance[graph.Destination] >= Mathf.Max(4, graph.Level.combatCount - graph.Level.optionalFights),
                    "A shortcut bypasses too many encounters.");
        }

        public static void ValidateTemplate(RoomTemplate template)
        {
            void Check(bool condition, string message) => Require(condition, $"{template.name}: {message}");
            Check(template.size.x >= (template.advanced ? 16 : 22) && template.size.y >= 12, "Room dimensions are too small.");
            Check(template.sockets.Length > 0 && template.sockets.Select(socket => socket.side).Distinct().Count() == template.sockets.Length,
                "Door sockets must be unique.");
            Check((template.kind == RoomKind.Combat) == (template.guards.Length > 0), "Only combat rooms should have guards.");
            var terrain = template.platforms.Concat(template.upperRoute).Concat(template.masonry).Select(platform => platform.Bounds).ToArray();
            var interior = template.Interior;

            for (int i = 0; i < terrain.Length; i++)
            {
                var rect = terrain[i];
                Check(rect.width > 0 && rect.height > 0 && rect.xMin >= interior.xMin && rect.xMax <= interior.xMax &&
                    rect.yMin >= 0f && rect.yMax <= interior.yMax, "Terrain must be inside the room.");
                if (!template.advanced) continue;
                for (int j = i + 1; j < terrain.Length; j++)
                    Check(!rect.Overlaps(terrain[j]), $"Terrain overlaps at {rect.center} and {terrain[j].center}.");
            }
            foreach (var socket in template.sockets)
            {
                Check(interior.Contains(socket.position) && interior.Contains(socket.arrival), "Door marker outside the room.");
                Check(Standing(socket.position, 1.5f) && Standing(socket.arrival, 1.5f), $"{socket.side} door at {socket.position} needs floor and headroom at the gate and arrival {socket.arrival}.");
                foreach (var guard in template.guards)
                    Check(Vector2.Distance(socket.arrival, guard) >= 3.5f, "Guard spawn too close to a door arrival.");
                if (!template.advanced && socket.side == DoorSide.Up && socket.position.y >= 0.14f)
                {
                    float height = 0;
                    Rect? previous = null;
                    foreach (var step in template.upperRoute.OrderBy(platform => platform.Bounds.yMax))
                    {
                        var bounds = step.Bounds;
                        Check(bounds.yMax - height <= 1.85f, "Upper gate staircase rises too far in one step.");
                        if (previous is Rect last)
                            Check(Mathf.Max(bounds.xMin - last.xMax, last.xMin - bounds.xMax) <= 3.4f,
                                "Upper gate staircase crosses too far in one step.");
                        height = bounds.yMax;
                        previous = bounds;
                    }
                    Check(Mathf.Abs(height - socket.position.y) <= 0.14f, "Upper gate needs an authored staircase.");
                }
            }
            foreach (var guard in template.guards)
                Check(Standing(guard, 1.8f), "Guard spawn needs floor and headroom.");
            foreach (var encounter in template.encounters)
            {
                Check(template.kind == RoomKind.Combat && encounter != null && encounter.spawns.Length > 0 &&
                    encounter.Cost <= 8, "Encounter must fit the room budget.");
                for (int i = 0; i < encounter.spawns.Length; i++)
                {
                    var slot = encounter.spawns[i];
                    Check(slot.enemy != null && slot.enemy.prefab != null, "Encounter has an incomplete enemy reference.");
                    var size = slot.enemy.bodySize;
                    var marker = slot.position;
                    var bounds = new Rect(marker + new Vector2(-size.x * 0.5f, 0.012f), size);
                    string label = $"{encounter.title} / {slot.enemy.title}";
                    Check(interior.Contains(bounds.min) && interior.Contains(bounds.max) &&
                        !terrain.Any(rect => rect.Overlaps(bounds)), $"{label} intersects terrain.");
                    Check(slot.enemy.Flying == (slot.role == SpawnRole.Air), $"{label} has an incompatible movement marker.");
                    if (!slot.enemy.Flying)
                        Check(Standing(marker, size.y), $"{label} needs a supported position and headroom.");
                    if (slot.enemy.Heavy)
                        Check(slot.role == SpawnRole.Floor && marker.y < 0.14f, $"{label} needs a floor marker.");
                    if (slot.role == SpawnRole.Perch)
                        Check(marker.y >= 0.14f, $"{label} needs an elevated firing position.");
                    if (slot.enemy.Flying)
                        Check(marker.y <= 4.65f, $"{label} must stay within an ordinary jump route.");
                    foreach (var socket in template.sockets)
                        Check(Vector2.Distance(socket.arrival, marker) >= 3.5f, $"{label} is too close to a doorway.");
                    for (int j = 0; j < i; j++)
                        Check(Vector2.Distance(encounter.spawns[j].position, marker) >= 1.05f, $"{label} overlaps a spawn.");
                }
            }
            Check(Standing(template.reward, 1.5f), "Reward or finish point needs floor and headroom.");
            if (template.kind == RoomKind.Final)
            {
                Check(template.warden != null && template.warden.prefab != null, "Final room needs the Warden prefab.");
                Check(Standing(template.warden.spawn, 4f) && Standing(template.completionSeal, 2f), "Warden and seal need clear floor.");
                Check(Mathf.Abs(template.completionSeal.x - template.reward.x) >= 4f, "Separate the reward and exit.");
                Check(template.size.x >= 35f && terrain.Length == 0, "The Warden needs a wide, uninterrupted arena.");
                foreach (var socket in template.sockets)
                    Check(Mathf.Abs(socket.arrival.x - template.warden.spawn.x) >= 7f, "Warden spawn is too close to an arrival.");
            }
            if (template.kind == RoomKind.Start)
                Check(Standing(template.startingPosition, 1.5f), "Starting point needs floor and headroom.");

            bool Standing(Vector2 point, float height)
            {
                if (Mathf.Abs(point.x) > template.size.x * 0.5f - 0.55f || point.y < 0 || point.y + height > template.size.y)
                    return false;
                bool supported = point.y < 0.14f || terrain.Any(rect => point.x > rect.xMin + 0.45f &&
                    point.x < rect.xMax - 0.45f && Mathf.Abs(point.y - rect.yMax) < 0.14f);
                var body = new Rect(point.x - 0.45f, point.y + 0.02f, 0.9f, height);
                return supported && !terrain.Any(rect => rect.Overlaps(body));
            }
        }

        private static void Require(bool value, string message)
        {
            if (!value) throw new InvalidOperationException(message);
        }
    }
}
