using System;
using System.Linq;
using Ashbound.Dungeon;
using NUnit.Framework;
using UnityEditor;

namespace Ashbound.Tests
{
    public sealed class DungeonGenerationTests
    {
        private RoomTemplate[] catalog;

        [SetUp]
        public void GetTemplates()
        {
            catalog = AssetDatabase.FindAssets("t:RoomTemplate", new[] { "Assets/_Game/Data/Rooms" })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<RoomTemplate>).Where(room => !room.advanced).ToArray();
        }

        [Test]
        public void AuthoredRoomsHaveCompatibleAndClearSpawnMarkers()
        {
            Assert.That(catalog.Length, Is.EqualTo(13));
            foreach (var template in catalog)
                DungeonValidation.ValidateTemplate(template);
            Assert.That(EditorBuildSettings.scenes.Any(scene => scene.enabled &&
                scene.path == "Assets/_Game/Scenes/DungeonRun.unity"), Is.True);
        }

        [Test]
        public void AThousandSeedsAreConnectedReproducibleAndVaried()
        {
            var layouts = new System.Collections.Generic.HashSet<string>();
            int loops = 0;
            for (int i = 0; i < 1000; i++)
            {
                int seed = i % 2 == 0 ? i : -i;
                DungeonGraph floor = DungeonGenerator.Generate(seed, catalog);
                DungeonValidation.Validate(floor);
                Assert.That(Fingerprint(DungeonGenerator.Generate(seed, catalog)), Is.EqualTo(Fingerprint(floor)),
                    $"Seed {seed} changed.");
                layouts.Add(Fingerprint(floor, false));
                if (floor.Rooms.Sum(node => node.Neighbors.Count) / 2 >= floor.Rooms.Count) loops++;
                Assert.That(floor.Rooms.Any(node => node.Neighbors.ContainsKey(DoorSide.Up)), Is.True);
                Assert.That(floor.Rooms.Any(node => node.Neighbors.ContainsKey(DoorSide.Right)), Is.True);
            }
            Assert.That(layouts.Count, Is.GreaterThan(600));
            Assert.That(loops, Is.GreaterThan(0));
            DungeonValidation.Validate(DungeonGenerator.Generate(int.MinValue, catalog));
            DungeonValidation.Validate(DungeonGenerator.Generate(int.MaxValue, catalog));
        }

        private static string Fingerprint(DungeonGraph graph, bool includeTemplates = true) =>
            string.Join("|", graph.Rooms.Select(room => $"{room.Cell}/{room.Kind}/" +
                string.Join(",", room.Neighbors.OrderBy(edge => edge.Key).Select(edge => edge.Value.Id)) +
                (includeTemplates ? "/" + room.Template.name : "")));
    }
}
