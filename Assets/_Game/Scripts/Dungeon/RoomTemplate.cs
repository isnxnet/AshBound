using System;
using System.Linq;
using Ashbound.Enemies;
using UnityEngine;

namespace Ashbound.Dungeon
{
    public enum PlatformKind { Solid, Iron, Timber, Suspended }
    public enum RoomShape { Standard, Wide, Tall, Square, El, InvertedEl, Cross, Pit, T, Stepped, Complex }

    [CreateAssetMenu(menuName = "Ashbound/Room Template")]
    public sealed class RoomTemplate : ScriptableObject
    {
        [Serializable]
        public struct Socket
        {
            public DoorSide side;
            public Vector2 position;
            public Vector2 arrival;
        }

        [Serializable]
        public struct Platform
        {
            public Vector2 center;
            public Vector2 size;
            public PlatformKind kind;
            public bool OneWay => kind != PlatformKind.Solid;
            public Rect Bounds => new(center - size * 0.5f, size);
        }

        public RoomKind kind;
        public string title;
        public Vector2 size;
        public bool advanced;
        public RoomShape shape;
        [Range(1, 5)] public int firstLevel = 1;
        [Range(1, 5)] public int preferredLevel = 1;
        [Min(0)] public int encounterCapacity;
        public bool restricted;
        public RoomTemplate primary;
        public RoomTemplate[] variants = Array.Empty<RoomTemplate>();
        public Platform[] masonry = Array.Empty<Platform>();
        public Vector2 startingPosition = new(0, 0.06f);
        public Socket[] sockets;
        public Platform[] platforms;
        public Platform[] upperRoute;
        public Vector2[] guards;
        public EncounterDefinition[] encounters = Array.Empty<EncounterDefinition>();
        public Vector2 reward;
        public Vector2[] lanterns;
        [Min(0)] public int healing;
        [Min(0)] public int marks;
        public LootTable bonusLoot;
        public Sprite station, exhaustedStation, entranceIcon, premiumOpen;
        public EnemyMarker[] reinforcementMarkers = Array.Empty<EnemyMarker>();
        public WardenDefinition warden;
        public Vector2 completionSeal;

        public RoomTemplate Identity => primary != null ? primary : this;
        public Rect Interior => new(-size.x * 0.5f, 0, size.x, size.y);
        public Rect CameraBounds => new(-size.x * 0.5f, -2, size.x, size.y + 2);
        public bool HasChest => healing > 0 || marks > 0 || bonusLoot != null;
        public bool Supports(DoorSide side) => Array.Exists(sockets, socket => socket.side == side);
        public Socket Entrance(DoorSide side) => sockets.First(socket => socket.side == side);
    }
}
