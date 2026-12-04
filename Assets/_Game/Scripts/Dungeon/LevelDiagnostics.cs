using System.Collections.Generic;
using System.Linq;

namespace Ashbound.Dungeon
{
    internal static class LevelDiagnostics
    {
        internal static string Describe(DungeonRun run)
        {
            var graph = run.Graph;
            if (graph.IsRoomTest)
                return $"Room test {run.Current.Template.title}, level {run.LevelCode}, seed {graph.Seed}, encounter {run.State.Phase}.";
            DungeonValidation.Validate(graph);
            var path = new Dictionary<DungeonNode, int> { [graph.Start] = 0 };
            var frontier = new Queue<DungeonNode>();
            frontier.Enqueue(graph.Start);
            while (frontier.TryDequeue(out var room))
                foreach (var next in room.Neighbors.Values)
                    if (path.TryAdd(next, path[room] + 1)) frontier.Enqueue(next);
            var specials = graph.Rooms.Where(room => room.Kind.Special()).Select(room => room.Kind);
            string encounters = string.Join(" | ", graph.Rooms.Where(room => room.Kind == RoomKind.Combat).Select(room =>
            {
                var plan = run.StateFor(room).PlannedSpawns;
                return plan == null ? room.Template.title : $"{room.Id} {room.Template.title} " +
                    $"{plan.Sum(spawn => spawn.enemy.difficulty)}/{graph.Level.Budget(room.EncounterDepth)}: " +
                    string.Join(", ", plan.Select(spawn => spawn.enemy.kind));
            }));
            string loot = run.World == null ? "" : string.Join(", ", run.World.combatLoot.categories.Select(entry => $"{entry.kind}/{entry.units} {entry.weight}"));
            return $"Level {run.LevelCode} run {run.RunSeed} floor seed {graph.Seed}, {graph.Rooms.Count} rooms. " +
                $"From {graph.Start.Template.title} to {graph.Destination.Template.title} in {path[graph.Destination]} links. " +
                $"Special rooms: {string.Join(", ", specials)}. Encounters: {encounters}. Combat loot weights: {loot}. Validation passed.";
        }
    }
}
