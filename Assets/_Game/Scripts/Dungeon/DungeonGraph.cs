using System;
using System.Collections.Generic;
using Ashbound.Combat;
using Ashbound.Relics;
using UnityEngine;

namespace Ashbound.Dungeon
{
    public enum RoomKind { Start, Combat, Treasure, Rest, Final, Exit, Merchant, Forge }

    public static class RoomKinds
    {
        public static bool Special(this RoomKind kind) => kind is RoomKind.Merchant or RoomKind.Treasure or RoomKind.Forge or RoomKind.Rest;
    }
    public enum DoorSide { Left, Right, Up, Down }

    public static class DoorSides
    {
        public static Vector2Int Offset(DoorSide side) => side switch
        {
            DoorSide.Left => Vector2Int.left,
            DoorSide.Right => Vector2Int.right,
            DoorSide.Up => Vector2Int.up,
            DoorSide.Down => Vector2Int.down,
            _ => throw new ArgumentOutOfRangeException(nameof(side))
        };

        public static DoorSide Opposite(DoorSide side) => (DoorSide)((int)side ^ 1);

        public static DoorSide Between(Vector2Int origin, Vector2Int destination)
        {
            for (int side = 0; side < 4; side++)
                if (origin + Offset((DoorSide)side) == destination)
                    return (DoorSide)side;
            throw new ArgumentException("Room cells must share an edge.");
        }
    }

    public sealed class DungeonNode
    {
        public int Id { get; }
        internal int CosmeticSeed { get; set; }
        public int EncounterDepth { get; internal set; }
        public Vector2Int Cell { get; }
        public RoomKind Kind { get; }
        public RoomTemplate Template { get; internal set; }
        public bool OnMainRoute { get; internal set; }
        public LevelDefinition Level { get; internal set; }
        public IReadOnlyDictionary<DoorSide, DungeonNode> Neighbors => neighbors;
        private readonly Dictionary<DoorSide, DungeonNode> neighbors = new();

        internal DungeonNode(int id, Vector2Int cell, RoomKind kind)
        {
            Id = id;
            EncounterDepth = id;
            Cell = cell;
            Kind = kind;
        }

        internal void Connect(DungeonNode other)
        {
            DoorSide side = DoorSides.Between(Cell, other.Cell);
            neighbors.Add(side, other);
            other.neighbors.Add(DoorSides.Opposite(side), this);
        }
    }

    public sealed class DungeonGraph
    {
        public int Seed { get; }
        public IReadOnlyList<DungeonNode> Rooms { get; }
        public DungeonNode Start => Rooms[0];
        public DungeonNode Destination { get; }
        public LevelDefinition Level => Start.Level;

        internal bool IsRoomTest { get; }

        internal DungeonGraph(int seed, List<DungeonNode> rooms, bool isRoomTest = false)
        {
            Seed = seed;
            IsRoomTest = isRoomTest;
            Rooms = rooms.AsReadOnly();
            Destination = rooms.Find(room => room.Kind is RoomKind.Final or RoomKind.Exit);
        }
    }

    public enum EncounterPhase { Unvisited, SpawnWarning, Materializing, ActiveCombat, Cleared }

    public sealed class RoomRuntimeState
    {
        public bool Visited { get; internal set; }
        public bool EncounterStarted { get; internal set; }
        public EncounterDefinition Encounter { get; internal set; }
        public EnemySpawn[] PlannedSpawns { get; internal set; }
        public int EnemiesRemaining { get; internal set; }
        public bool RewardCollected { get; internal set; }
        public bool StationUsed { get; internal set; }
        public MerchantOffer[] Stock { get; internal set; } = Array.Empty<MerchantOffer>();
        public bool BossRewardReady { get; internal set; }
        public ChestReward Bonus { get; internal set; }
        public WeaponDefinition DroppedWeapon { get; internal set; }
        public RelicDefinition GeneratedRelic { get; internal set; }
        public bool RelicClaimed { get; internal set; }
        public RelicDefinition AvailableRelic => RewardCollected && !RelicClaimed ? GeneratedRelic : null;
        public int PendingSpawns { get; internal set; }
        internal bool Materializing { get; set; }
        internal bool PreviewEmpty { get; set; }
        internal bool DoorsUnlocked { get; set; }
        public EncounterPhase Phase => !EncounterStarted ? EncounterPhase.Unvisited :
            Materializing ? EncounterPhase.Materializing : PendingSpawns > 0 ? EncounterPhase.SpawnWarning :
            EnemiesRemaining > 0 ? EncounterPhase.ActiveCombat : EncounterPhase.Cleared;
        public bool Locked => !DoorsUnlocked && EncounterStarted && !Cleared;
        public bool Cleared => EncounterStarted && PendingSpawns == 0 && EnemiesRemaining == 0;
    }
}
