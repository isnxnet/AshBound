using System;

namespace Ashbound.Dungeon
{
    internal sealed class DungeonLevelState
    {
        internal DungeonGraph Graph { get; }
        private readonly RoomRuntimeState[] rooms;

        internal DungeonLevelState(DungeonGraph graph, RoomRuntimeState[] rooms)
        {
            Graph = graph;
            this.rooms = rooms;
        }

        internal RoomRuntimeState For(DungeonNode node)
        {
            if (node == null || node.Id < 0 || node.Id >= rooms.Length || Graph.Rooms[node.Id] != node)
                throw new ArgumentException("Room belongs to a different level.", nameof(node));
            return rooms[node.Id];
        }
    }
}
