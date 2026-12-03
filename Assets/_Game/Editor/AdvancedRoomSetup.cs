using System;
using System.Collections.Generic;
using System.Linq;
using Ashbound.Dungeon;
using Ashbound.Visuals;
using UnityEditor;
using UnityEngine;
using Platform = Ashbound.Dungeon.RoomTemplate.Platform;

namespace Ashbound.Editor
{
    public static class AdvancedRoomSetup
    {
        private const string Folder = "Assets/_Game/Data/Rooms";
        private const string Art = "Assets/_Game/Art/Environment/";

        [MenuItem("Ashbound/Rooms/Author Advanced Prison Rooms")]
        public static void Apply()
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(ProgressionSetup.WorldPath);
            var style = AssetDatabase.LoadAssetAtPath<PrisonEnvironmentStyle>(EnvironmentVisualSetup.StylePath);
            if (world == null || style == null) throw new InvalidOperationException("Configure Forgotten Prison and its art first.");
            style.ironWalkway = Sprite("catwalk_bg");
            style.timberWalkway = Sprite("beam_horizontal");
            style.walkwayPost = Sprite("iron_pole");
            EditorUtility.SetDirty(style);

            var rooms = new[]
            {
                Room("14", "Vertical Prison Tower", 20, 19, RoomShape.Tall, 3, 5, 6,
                    Doors((-8,0),(8,1.8f),(-2,10.8f),(0,0)), (3,0),
                    new[] { W(4,10,1.8f), W(0,6,3.6f), H(-5,2,5.4f), S(-9,-4,7.2f,.7f), I(-5,2,9f),
                        H(-5,4,10.8f), I(2,9,12.6f) },
                    new[] { M(-10,-7,12,19), M(8,10,15,19) }, Air((-5,3.1f),(2,7.6f),(5,11.3f),(-2,14.5f))),
                Room("15", "Grand Pillared Hall", 44, 15, RoomShape.Wide, 3, 4, 7,
                    Doors((-20,0),(20,0),(10,4f),(-1,0)), (-5,0),
                    new[] { I(-19,-4,1.95f), W(-7,3,3.95f), S(1,5,1.8f,.75f), I(5,17,4f), H(12,20,2f) },
                    Array.Empty<Platform>(), Air((-13,4.9f),(12,6.3f))),
                Room("16", "Detention Chamber", 30, 17, RoomShape.El, 2, 2, 6,
                    Doors((-13,0),(13,4f),(8,8f),(-1,0)), (1,0),
                    new[] { W(-9,-3,1.65f), I(0,7,2f), W(7,15,4f), I(3,9,6f), H(6,14,8f), S(11,15,10,.65f) },
                    new[] { M(-15,0,8,17) }, Air((-7,4.2f),(5,4f),(12,7.3f))),
                Room("17", "Overhanging Cell Wing", 28, 17, RoomShape.InvertedEl, 3, 4, 6,
                    Doors((-12,4),(12,0),(4,8),(3,0)), (9,0),
                    new[] { W(-4,3,2), H(-7,-2,4), I(-5,4,6), H(1,9,8), W(8,14,2.1f), I(7,14,4.1f) },
                    new[] { M(-14,-7,0,4), M(-14,-9,12,17) }, Air((-1,4.1f),(9,6.55f),(5,10.7f))),
                Room("18", "Cross Vault", 32, 18, RoomShape.Cross, 3, 4, 6,
                    Doors((-14,3),(14,3),(1,10.3f),(-1,0)), (2,0),
                    new[] { I(-8,-3,1.45f), I(3,8,1.45f), W(-7,2,4.5f), S(-3,3,6.3f,.75f), W(1,7,8.3f),
                        H(-3,5,10.3f), I(-6,-2,12.15f) },
                    new[] { M(-16,-8,0,3), M(8,16,0,3), M(-16,-7,10,18), M(7,16,10,18) },
                    Air((-11,5.6f),(11,5.5f),(2,5.7f),(-2,13.1f))),
                Room("19", "Sunken Prison Pit", 32, 14, RoomShape.Pit, 2, 3, 6,
                    Doors((-14,4),(14,4),(5,5.8f),(0,0)), (4,0),
                    new[] { W(-10,-5,2), I(5,10,2), H(-7,-1,4), I(1,7,3.8f), W(3,9,5.8f) },
                    new[] { M(-16,-10,0,4), M(10,16,0,4) }, Air((-6,6f),(0,3.1f),(8,7.15f))),
                Room("20", "Staggered Platform Gallery", 32, 14, RoomShape.Wide, 1, 1, 6,
                    Doors((-14,0),(14,0),(1,5.7f),(7,0)), (-3,0),
                    new[] { I(-15,-5,1.9f), W(-8,2,3.8f), H(-1,7,5.7f), I(4,15,2.05f), S(9,14,4.05f,.65f) },
                    Array.Empty<Platform>(), Air((-11,4.7f),(4,7.8f),(11,6.9f))),
                Room("21", "Suspended Chain Bridge", 36, 16, RoomShape.Wide, 2, 3, 7,
                    Doors((-16,0),(16,2f),(-3,4f),(7,0)), (-7,0),
                    new[] { I(-16,-8,2f), H(-12,4,4f), H(5,16,4f), W(10,18,2f),
                        H(-8,2,6f), S(6,12,6f,.7f) },
                    Array.Empty<Platform>(), Air((-12,6.4f),(5,3.1f),(9,8.25f))),
                Room("22", "Multi-Level Cell Block", 36, 18, RoomShape.Stepped, 3, 5, 7,
                    Doors((-16,0),(16,2),(1,8),(6,0)), (-4,0),
                    new[] { I(-17,1,2), W(4,18,2), I(-9,11,4), W(-16,-7,6), I(-7,5,6), H(5.5f,16,6),
                        H(-5,9,8), S(-12,-7,8.1f,.65f), I(-13,-2,10), W(1,14,10.05f) },
                    new[] { M(12,18,12,18) }, Air((-14,3.9f),(-2,12.9f),(13,7.8f))),
                Room("23", "Twin-Tower Chamber", 34, 18, RoomShape.Complex, 3, 4, 7,
                    Doors((-15,0),(15,2),(0,6),(7,0)), (-1,0),
                    new[] { I(-16,-8,2), W(8,17,2), W(-13,-6,4), I(6,13,4), H(-8,8,6),
                        I(-14,-7,8), H(7,15,8), W(-15,-9,10), S(9,16,10,.7f) },
                    new[] { M(-5,5,13,18) }, Air((-10,11.75f),(0,3.15f),(10,6f))),
                Room("24", "Stepped Stone Chamber", 32, 15, RoomShape.Stepped, 2, 3, 6,
                    Doors((-14,0),(14,4),(7,6f),(2,0)), (-4,0),
                    new[] { I(-13,-6,2), W(-4,3,2), I(3,8,4f), I(4,10,6f), H(8,15,8f) },
                    new[] { M(5,9,0,1), M(9,12,0,2.5f), M(12,16,0,4) }, Air((-9,4.2f),(5,8.5f),(13,6.3f))),
                Room("25", "Great Execution Arena", 42, 17, RoomShape.Wide, 4, 5, 7,
                    Doors((-19,0),(19,0),(14,4f),(6,0)), (-1,0),
                    new[] { S(-17,-11,2,.65f), I(-18,-10,4), H(-20,-11,6), W(11,20,2f), I(10,18,4f) },
                    new[] { M(-8,-5,14,17), M(4,7,13,17) }, Air((-13,6.15f),(13,6.9f),(0,3.1f))),
                Room("26", "Narrow Ascending Passage", 18, 16, RoomShape.Tall, 1, 2, 4,
                    Doors((-7,0),(7,2),(-1,8),(1,0)), (-3,0),
                    new[] { W(2,9,2), I(-3,4,4), H(-8,-1,6), I(-4,3,8), W(0,7,10) },
                    new[] { M(-9,-6,9,16), M(6,9,12,16) }, Air((-2,2.1f),(5,5.5f),(3,12f)), true),
                Room("27", "T-Shaped Guard Chamber", 34, 17, RoomShape.T, 3, 4, 6,
                    Doors((-15,4),(15,4),(1,8f),(-2,0)), (2,0),
                    new[] { I(-7,0,2), W(0,7,4), H(-9,-2,6f), I(-3,6,8f), W(5,13,6f),
                        H(7,14,10), S(-14,-9,7.85f,.65f) },
                    new[] { M(-17,-8,0,4), M(8,17,0,4) }, Air((-5,4.1f),(10,8.25f),(-10,10.3f))),
                Room("28", "Broken Walkway Chamber", 36, 14, RoomShape.Wide, 1, 2, 6,
                    Doors((-16,0),(16.7f,0),(12,4f),(3,0)), (-4,0),
                    new[] { I(-17,-9,2), H(-14,-6,4f), W(-3,2,2f), H(0,5,4f), I(8,17,4f),
                        S(10,15,2f,.38f), W(-8,-4,6f), I(6,10,6) },
                    Array.Empty<Platform>(), Air((-5,3.8f),(6,5.25f),(10,8.15f))),
                Room("29", "Grand Mixed-Level Prison Complex", 42, 20, RoomShape.Complex, 4, 5, 7,
                    Doors((-19,1.9f),(19,4),(0,9.9f),(5,0)), (-2,0),
                    new[] { W(-21,-12,1.9f), H(-18,-7,3.9f), I(-15,-5,5.9f), H(-10,3,7.9f), S(-3,4,9.9f,.65f),
                        H(3,13,7.9f), I(9,19,6), W(13,21,4), S(10,16,1.95f,.65f), I(-4,6,2.05f),
                        H(-18,-12,7.85f), W(13,19,9.9f), I(-2,7,11.85f) },
                    new[] { M(-21,-16,11,20), M(16,21,12,20), M(-9,-4,16,20) },
                    Air((-14,9.75f),(-8,5.1f),(3,13.5f),(15,12f),(8,4f))),
                Room("30", "Square Watch Court", 22, 22, RoomShape.Square, 2, 3, 6,
                    Doors((-9,0),(9,0),(0,7.55f),(1,0)), (-3.5f,0),
                    new[] { I(-10,-4,1.85f), W(-2,4,2), I(4.5f,10,2), W(-7,-1,3.8f), S(7,10,3.85f,.55f),
                        H(-3,6,5.65f), I(-4,4,7.55f), H(2,8,9.4f), W(-6,2,11.25f) },
                    new[] { M(-11,-8,14,22), M(8,11,14,22) }, Air((-7,6.3f),(5,8.4f),(-1,13.6f)))
            };

            foreach (int index in new[] { 2, 3, 5, 10, 13, 15 })
                Mirror(rooms[index]);

            world.rooms = AssetDatabase.FindAssets("t:RoomTemplate", new[] { Folder })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<RoomTemplate>).Where(room => room.primary == null).ToArray();
            EditorUtility.SetDirty(world);
            AssetDatabase.SaveAssets();
            Debug.Log($"Authored {rooms.Length} advanced rooms and {rooms.Sum(room => room.variants.Length)} mirrored variants.");
        }

        private static Sprite Sprite(string file) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + file + ".png");
        private static Platform S(float left, float right, float top, float height) => Piece(left, right, top, height, PlatformKind.Solid);
        private static Platform I(float left, float right, float top) => Piece(left, right, top, 0.18f, PlatformKind.Iron);
        private static Platform W(float left, float right, float top) => Piece(left, right, top, 0.18f, PlatformKind.Timber);
        private static Platform H(float left, float right, float top) => Piece(left, right, top, 0.18f, PlatformKind.Suspended);
        private static Platform M(float left, float right, float bottom, float top) => S(left, right, top, top - bottom);
        private static Platform Piece(float left, float right, float top, float height, PlatformKind kind) =>
            new() { center = new((left + right) * 0.5f, top - height * 0.5f), size = new(right - left, height), kind = kind };

        private static Vector2[] Air(params (float x, float y)[] positions) =>
            positions.Select(position => new Vector2(position.x, position.y)).ToArray();

        private static RoomTemplate.Socket[] Doors((float x, float y) left, (float x, float y) right,
            (float x, float y) up, (float x, float y) down)
        {
            return new[] { Socket(left, DoorSide.Left, 0.9f), Socket(right, DoorSide.Right, -0.9f),
                Socket(up, DoorSide.Up, 0.9f), Socket(down, DoorSide.Down, -0.9f) };

            RoomTemplate.Socket Socket((float x, float y) point, DoorSide side, float nudge) =>
                new() { side = side, position = new(point.x, point.y), arrival = new(point.x + nudge, point.y + 0.055f) };
        }

        private static RoomTemplate Room(string id, string title, int width, int height, RoomShape shape, int first,
            int preferred, int capacity, RoomTemplate.Socket[] doors, (float x, float y) reward, Platform[] platforms,
            Platform[] masonry, Vector2[] air, bool restricted = false)
        {
            RoomTemplate room = Asset($"{Folder}/{id} {title}.asset");
            room.title = title;
            room.kind = RoomKind.Combat;
            room.advanced = true;
            room.size = new(width, height);
            room.shape = shape;
            room.firstLevel = first;
            room.preferredLevel = preferred;
            room.encounterCapacity = capacity;
            room.restricted = restricted;
            room.sockets = doors;
            room.platforms = platforms;
            room.upperRoute = Array.Empty<Platform>();
            room.masonry = masonry;
            room.reward = new(reward.x, reward.y);
            room.startingPosition = doors[(int)DoorSide.Down].arrival;
            room.marks = 4;
            room.variants = Array.Empty<RoomTemplate>();
            room.reinforcementMarkers = Markers(room, air);
            room.guards = room.reinforcementMarkers.Where(marker => marker.role != SpawnRole.Air).Select(marker => marker.position)
                .OrderBy(point => point.y).ThenBy(point => Mathf.Abs(point.x)).ToArray();
            room.lanterns = Lanterns(room);
            EditorUtility.SetDirty(room);
            return room;
        }

        private static EnemyMarker[] Markers(RoomTemplate room, Vector2[] air)
        {
            var markers = new List<EnemyMarker>();
            foreach (Vector2 feet in RoomGeometry.StandingSamples(room, new Vector2(1.1f, 1.9f), 2.65f))
            {
                if (NearDoor(feet) || Vector2.Distance(room.reward, feet) < 1.25f ||
                    markers.Any(marker => Vector2.Distance(marker.position, feet) < 1.4f)) continue;
                RoomGeometry.Support(room, feet, 1.1f, out var surface);
                float width = surface.Bounds.width;
                Vector2 eye = feet + Vector2.up * 1.4f;
                float clearance = 1.9f;
                while (clearance < 4.5f && RoomGeometry.Clear(room, RoomGeometry.Body(feet, new(1.1f, clearance + 0.25f)))) clearance += 0.25f;
                bool firingLane = RoomGeometry.OpenLine(room, eye, eye + new Vector2(3.25f, -0.75f)) ||
                    RoomGeometry.OpenLine(room, eye, eye + new Vector2(-3.25f, -0.75f));
                bool stoneFloor = !surface.OneWay && surface.size.y >= 1f && surface.Bounds.yMin <= 0f;
                markers.Add(new EnemyMarker { position = feet + Vector2.up * 0.045f,
                    role = stoneFloor ? SpawnRole.Floor : SpawnRole.Perch, surfaceWidth = width, clearance = clearance,
                    firingLane = firingLane, heavy = stoneFloor && width >= 8f && clearance >= 3.15f });
            }
            foreach (var point in air)
                if (!NearDoor(point) && RoomGeometry.Clear(room, RoomGeometry.Body(point, new(1.12f, 0.84f))))
                    markers.Add(new EnemyMarker { position = point, role = SpawnRole.Air });
            return markers.ToArray();

            bool NearDoor(Vector2 point) => room.sockets.Any(socket => Vector2.Distance(socket.arrival, point) < 3.6f);
        }

        private static Vector2[] Lanterns(RoomTemplate room)
        {
            var points = new List<Vector2>();
            for (float y = 2.45f; y < room.size.y - 1.5f; y += 4.25f)
                for (float x = -room.size.x * 0.5f + 3.4f + (points.Count % 2) * 1.5f; x < room.size.x * 0.5f - 1.6f; x += 8f)
                {
                    var pt = new Vector2(x, y);
                    if (RoomGeometry.Clear(room, new Rect(pt - Vector2.one * 0.35f, Vector2.one * 0.7f)) &&
                        !room.sockets.Any(socket => Vector2.Distance(socket.position + Vector2.up * 1.4f, pt) < 1.8f))
                        points.Add(pt);
                }
            return points.ToArray();
        }

        private static void Mirror(RoomTemplate source)
        {
            var path = AssetDatabase.GetAssetPath(source);
            var mirror = Asset(path.Insert(path.Length - 6, " Mirrored"));
            EditorUtility.CopySerialized(source, mirror);
            mirror.name = source.name + " Mirrored";
            mirror.primary = source;
            mirror.sockets = source.sockets.Select(socket => new RoomTemplate.Socket
            {
                side = socket.side is DoorSide.Left or DoorSide.Right ? DoorSides.Opposite(socket.side) : socket.side,
                position = Flip(socket.position), arrival = Flip(socket.arrival)
            }).ToArray();
            mirror.platforms = source.platforms.Select(FlipPiece).ToArray();
            mirror.masonry = source.masonry.Select(FlipPiece).ToArray();
            mirror.reward = Flip(source.reward);
            mirror.startingPosition = Flip(source.startingPosition);
            mirror.guards = source.guards.Select(Flip).ToArray();
            mirror.lanterns = source.lanterns.Select(Flip).ToArray();
            mirror.reinforcementMarkers = source.reinforcementMarkers.Select(marker =>
            {
                marker.position = Flip(marker.position);
                return marker;
            }).ToArray();
            source.variants = new[] { mirror };
            EditorUtility.SetDirty(mirror);
            EditorUtility.SetDirty(source);

            Vector2 Flip(Vector2 point) => new(-point.x, point.y);
            Platform FlipPiece(Platform piece) { piece.center = Flip(piece.center); return piece; }
        }

        private static RoomTemplate Asset(string path)
        {
            var room = AssetDatabase.LoadAssetAtPath<RoomTemplate>(path);
            if (room == null)
            {
                room = ScriptableObject.CreateInstance<RoomTemplate>();
                AssetDatabase.CreateAsset(room, path);
            }
            return room;
        }
    }
}
