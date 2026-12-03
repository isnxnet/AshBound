using System;
using System.Collections.Generic;
using System.Linq;
using Ashbound.Player;
using UnityEngine;

namespace Ashbound.Dungeon
{
    public static class RoomTraversal
    {
        private static readonly Vector2 BodySize = new(0.75f, 1.48f);

        // A conservative single-jump model. Mandatory routes never rely on air jumps or dashes.
        public static void Validate(RoomTemplate room, MovementSettings movement)
        {
            var ground = RoomGeometry.StandingSamples(room, BodySize, 0.65f);
            var required = room.sockets.SelectMany(door => new[] { door.position, door.arrival })
                .Append(room.reward).Append(room.startingPosition)
                .Concat(room.reinforcementMarkers.Where(marker => marker.role != SpawnRole.Air).Select(marker => marker.position))
                .Select(feet => new Vector2(feet.x, SurfaceTop(feet))).ToArray();
            ground.AddRange(required);
            int start = ground.Count - required.Length;
            var edges = new List<int>[ground.Count];
            for (int i = 0; i < ground.Count; i++)
            {
                edges[i] = new List<int>();
                for (int j = 0; j < ground.Count; j++)
                    if (i != j && CanMove(ground[i], ground[j])) edges[i].Add(j);
            }

            var forward = Reachable(edges);
            var reverse = new List<int>[edges.Length];
            for (int i = 0; i < reverse.Length; i++) reverse[i] = new List<int>();
            for (int i = 0; i < edges.Length; i++)
                foreach (int next in edges[i]) reverse[next].Add(i);
            var backward = Reachable(reverse);
            for (int i = start; i < ground.Count; i++)
                if (!forward[i] || !backward[i])
                    throw new InvalidOperationException($"{room.title}: no round trip to {ground[i]} from {ground[start]} (out {forward[i]}, back {backward[i]}).");
            foreach (var platform in room.platforms)
                if (!ground.Where((point, i) => forward[i] && backward[i]).Any(point =>
                    Mathf.Abs(platform.Bounds.yMax - point.y) < 0.05f &&
                    point.x > platform.Bounds.xMin && point.x < platform.Bounds.xMax))
                    throw new InvalidOperationException($"{room.title}: unreachable ledge at {platform.center}.");
            foreach (var marker in room.reinforcementMarkers.Where(marker => marker.role == SpawnRole.Air))
                if (!ground.Where((point, i) => forward[i] && backward[i]).Any(point =>
                    Mathf.Abs(point.x - marker.position.x) <= 2.25f &&
                    marker.position.y >= point.y && marker.position.y - point.y <= 4.1f &&
                    RoomGeometry.OpenLine(room, point + Vector2.up, marker.position + Vector2.up * 0.4f)))
                    throw new InvalidOperationException($"{room.title}: no melee approach to air marker {marker.position}.");

            float SurfaceTop(Vector2 feet)
            {
                if (!RoomGeometry.Support(room, feet, BodySize.x, out var surface) ||
                    !RoomGeometry.Clear(room, RoomGeometry.Body(feet, BodySize)))
                    throw new InvalidOperationException($"{room.title}: unsafe standing position {feet}.");
                return surface.Bounds.yMax;
            }

            bool[] Reachable(List<int>[] links)
            {
                var seen = new bool[links.Length];
                var queue = new Queue<int>();
                queue.Enqueue(start);
                seen[start] = true;
                while (queue.Count != 0)
                    foreach (int next in links[queue.Dequeue()])
                    {
                        if (seen[next]) continue;
                        seen[next] = true;
                        queue.Enqueue(next);
                    }
                return seen;
            }

            bool CanDrop(Vector2 from, Vector2 to, float dx)
            {
                if (!RoomGeometry.Support(room, from, BodySize.x, out var source) || !source.OneWay) return false;
                const float push = 3.5f;
                float duration = (Mathf.Sqrt(push * push + (from.y - to.y) * 2 * movement.fallGravity) - push) / movement.fallGravity;
                if (dx > movement.runSpeed * 0.78f * duration) return false;
                int checks = Mathf.CeilToInt(duration / 0.035f);
                float priorY = from.y;
                for (int i = 1; i < checks; i++)
                {
                    float t = i * duration / checks;
                    float y = from.y - push * t - 0.5f * movement.fallGravity * t * t;
                    var feet = new Vector2(Mathf.Lerp(from.x, to.x, t / duration), y);
                    if (!RoomGeometry.Clear(room, RoomGeometry.Body(feet, BodySize), true) ||
                        HitsHigherDeck(feet, priorY, to.y, source.Bounds.yMax)) return false;
                    priorY = y;
                }
                return true;
            }

            bool HitsHigherDeck(Vector2 feet, float priorY, float goalY, float ignoredTop)
            {
                foreach (var piece in room.platforms)
                {
                    if (!piece.OneWay) continue;
                    Rect deck = piece.Bounds;
                    if (deck.yMax <= goalY + 0.05f || Mathf.Abs(deck.yMax - ignoredTop) < 0.01f ||
                        feet.y > deck.yMax || priorY < deck.yMax || feet.x + 0.34f < deck.xMin || feet.x - 0.34f > deck.xMax) continue;
                    return true;
                }
                return false;
            }

            bool CanMove(Vector2 from, Vector2 to)
            {
                float dx = Mathf.Abs(to.x - from.x);
                float dy = to.y - from.y;
                if (Mathf.Abs(dy) < 0.01f && dx < 0.8f &&
                    RoomGeometry.Support(room, (from + to) * 0.5f, BodySize.x, out _) &&
                    RoomGeometry.Clear(room, RoomGeometry.Body((from + to) * 0.5f, BodySize))) return true;
                if (dy < -0.15f && CanDrop(from, to, dx)) return true;
                float velocity = movement.jumpSpeed - movement.riseGravity * Time.fixedDeltaTime;
                float rise = velocity / movement.riseGravity;
                float apex = velocity * rise * 0.5f;
                if (dy > apex - 0.12f || dy < -5.75f || dx > 5.25f) return false;
                float duration = rise + Mathf.Sqrt(2 * (apex - dy) / movement.fallGravity);
                if (dx > movement.runSpeed * 0.88f * duration - 0.35f) return false;
                int checks = Mathf.CeilToInt(duration / 0.035f);
                for (int i = 1; i < checks; i++)
                {
                    float t = i * duration / checks;
                    float y = t <= rise ? velocity * t - 0.5f * movement.riseGravity * t * t :
                        apex - 0.5f * movement.fallGravity * (t - rise) * (t - rise);
                    var feet = new Vector2(Mathf.Lerp(from.x, to.x, t / duration), from.y + y);
                    if (!RoomGeometry.Clear(room, RoomGeometry.Body(feet, BodySize), true)) return false;
                    if (t <= rise) continue;
                    float before = Mathf.Max(0f, t - duration / checks);
                    float priorY = from.y + (before <= rise ? apex : apex - 0.5f * movement.fallGravity * (before - rise) * (before - rise));
                    if (HitsHigherDeck(feet, priorY, to.y, -1f)) return false;
                }
                return true;
            }
        }
    }
}
