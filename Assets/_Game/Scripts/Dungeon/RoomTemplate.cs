using System;
using System.Linq;
using Ashbound.Enemies;
using UnityEngine;

namespace Ashbound.Dungeon
{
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
            public Rect Bounds => new(center - size * 0.5f, size);
        }

        public RoomKind kind;
        public string title;
        public Vector2 size;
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

        public bool HasChest => healing > 0 || marks > 0 || bonusLoot != null;
        public bool Supports(DoorSide side) => Array.Exists(sockets, socket => socket.side == side);
        public Socket Entrance(DoorSide side) => sockets.First(socket => socket.side == side);
    }
}
