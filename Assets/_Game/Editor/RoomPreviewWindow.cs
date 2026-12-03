using System.Linq;
using Ashbound.Dungeon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashbound.Editor
{
    public sealed class RoomPreviewWindow : EditorWindow
    {
        private RoomTemplate[] catalog;
        private int roomIndex, seed = 349, level, entrance, variant;
        private bool drawSurfaces = true;
        private string status;

        [MenuItem("Ashbound/Rooms/Preview Prison Room")]
        private static void Open() => GetWindow<RoomPreviewWindow>("Prison Room Preview");

        private void OnEnable()
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(ProgressionSetup.WorldPath);
            catalog = world != null ? world.rooms : System.Array.Empty<RoomTemplate>();
        }

        private void OnGUI()
        {
            if (catalog.Length == 0) return;
            int selection = EditorGUILayout.Popup("Room", roomIndex, catalog.Select(room => room.title).ToArray());
            if (selection != roomIndex) entrance = variant = 0;
            roomIndex = selection;
            var template = catalog[roomIndex];
            if (template.variants.Length > 0)
                variant = EditorGUILayout.Popup("Geometry", variant, new[] { "Original", "Mirrored" });
            if (variant > 0) template = template.variants[variant - 1];
            if (template.kind == RoomKind.Final) level = 4;
            if (template.kind == RoomKind.Exit && level == 4) level = 3;
            level = EditorGUILayout.IntSlider("Level 1-", level + 1, 1, 5) - 1;
            seed = EditorGUILayout.IntField("Run seed", seed);
            entrance = EditorGUILayout.Popup("Arrive at", entrance, template.sockets.Select(socket => socket.side.ToString()).ToArray());
            drawSurfaces = EditorGUILayout.Toggle("Show surfaces and camera", drawSurfaces);

            if (Application.isPlaying)
            {
                if (GUILayout.Button("Load room / reset encounter"))
                {
                    var run = Object.FindAnyObjectByType<DungeonRun>();
                    status = run != null && run.PreviewRoom(template, seed, level, template.sockets[entrance].side, drawSurfaces)
                        ? "Loaded with production lighting, terrain and encounters. Select the room in the Hierarchy to see gizmos."
                        : "Open DungeonRun in Play Mode. Check that the selected floor supports the room type.";
                }
            }
            else if (GUILayout.Button("Open DungeonRun and play") && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(DungeonSetup.ScenePath);
                EditorApplication.isPlaying = true;
            }

            if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Info);
        }
    }
}
