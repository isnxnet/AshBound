using System;
using System.IO;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Player;
using Ashbound.Sanctuary;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace Ashbound.Editor
{
    public static class SanctuarySetup
    {
        public const string ScenePath = "Assets/_Game/Scenes/SanctuaryHall.unity";
        private const string Art = "Assets/_Game/Art/Sanctuary/";
        private const string Data = "Assets/_Game/Data/";

        [InitializeOnLoadMethod]
        private static void RestoreDefaultEditorScene()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode ||
                    EditorSceneManager.playModeStartScene != null || SceneManager.sceneCount != 1)
                    return;

                var scene = SceneManager.GetActiveScene();
                if (!scene.isDirty && scene.path == "Assets/Scenes/SampleScene.unity" &&
                    AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                    EditorSceneManager.OpenScene(ScenePath);
            };
        }

        [MenuItem("Ashbound/Open Sanctuary Hall")]
        private static void OpenHall()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Ashbound/Build Windows Sanctuary Prototype")]
        public static void BuildWindows() =>
            MovementPrototypeSetup.BuildScenes(new[] { ScenePath, DungeonSetup.ScenePath }, "Builds/Sanctuary/Ashbound.exe");

        [MenuItem("Ashbound/Regenerate Sanctuary Hall")]
        public static void Generate()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            AssetDatabase.Refresh();
            ImportSprites();

            var source = EditorSceneManager.OpenScene(DungeonSetup.ScenePath);
            if (!EditorSceneManager.SaveScene(source, ScenePath, true))
                throw new InvalidOperationException("Could not copy the polished player and camera.");
            var scene = EditorSceneManager.OpenScene(ScenePath);

            var dungeon = UnityEngine.Object.FindAnyObjectByType<DungeonRun>();
            var player = dungeon.player;
            var feedback = dungeon.effects;
            var camera = dungeon.cameraRig;
            UnityEngine.Object.DestroyImmediate(dungeon.GetComponent<DungeonHud>());
            UnityEngine.Object.DestroyImmediate(dungeon);
            feedback.name = "Sanctuary Hall flow";

            var hall = feedback.gameObject.AddComponent<SanctuaryHall>();
            hall.player = player;
            hall.cameraRig = camera;
            hall.effects = feedback;
            RefinementSetup.ConfigureFeedback(feedback);
            var sword = player.GetComponent<PlayerSword>().weapon;
            AddSwordPresentation(sword);
            hall.characters = new[] { CreateExile(sword, player.maximum) };
            WeaponsSetup.ConfigureHall(hall);
            RelicSetup.ConfigureHall(hall);
            hall.gameObject.AddComponent<SanctuaryHud>().hall = hall;
            hall.spawn = Anchor("Hall spawn", hall.transform, new Vector2(-0.6f, 0.055f));
            player.transform.position = hall.spawn.position;

            var scenery = new GameObject("Sanctuary architecture").transform;
            var material = Load<Material>(Data + "MovementSprites.mat");
            var physics = Load<PhysicsMaterial2D>(Data + "PlayerMovement.physicsMaterial2D");
            Draw("Candlelit vaults", scenery, "hall", material, new Vector2(0, 5.2f), -25);
            MovementPrototypeSetup.AddPlatform("Sanctuary floor", scenery, physics, material, -13f, 13f, 0, 2.5f);
            MovementPrototypeSetup.AddPlatform("West foundation", scenery, physics, material, -14f, -13f, 13f, 15.5f);
            MovementPrototypeSetup.AddPlatform("East foundation", scenery, physics, material, 13f, 14f, 13f, 15.5f);

            hall.stations = new GameObject("Preparation stations").transform;
            AddStation(hall, "Character pedestal", "Select character", "pedestal", -8.3f, material, hall.InspectCharacters);
            AddStation(hall, "Weapon rack", "Choose weapon", "rack", -4.2f, material, hall.InspectWeapons);
            AddStation(hall, "Dungeon gate", "Enter dungeon", "entry", 7.8f, material, hall.EnterDungeon);

            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save Sanctuary Hall.");
            RegisterScene(ScenePath);
            AssetDatabase.SaveAssets();
        }

        internal static void RegisterScene(string scenePath)
        {
            var scenes = EditorBuildSettings.scenes.Where(item => item.path != scenePath && item.path != ScenePath).ToList();
            if (scenePath != ScenePath)
                scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static CharacterDefinition CreateExile(WeaponDefinition sword, int health)
        {
            string path = Data + "Exile.asset";
            var existing = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);
            if (existing != null) return existing;
            var exile = ScriptableObject.CreateInstance<CharacterDefinition>();
            exile.displayName = "The Exile";
            exile.description = "A fugitive of the Forgotten Prison. Light armor and quick footwork leave room for a second jump and an aerial dash.";
            exile.portrait = Load<Sprite>("Assets/_Game/Art/Movement/idle.png");
            exile.startingHealth = health;
            exile.movement = Load<MovementSettings>(Data + "PrisonMovement.asset");
            exile.startingWeapon = sword;
            AssetDatabase.CreateAsset(exile, path);
            return exile;
        }

        private static void AddSwordPresentation(WeaponDefinition sword)
        {
            if (string.IsNullOrWhiteSpace(sword.description))
                sword.description = "A balanced blade for quick cuts. Aim up at targets overhead or strike down in the air to bounce off an enemy.";
            if (sword.icon == null)
                sword.icon = Load<Sprite>("Assets/_Game/Art/Combat/sword.png");
            EditorUtility.SetDirty(sword);
        }

        private static void AddStation(SanctuaryHall hall, string name, string prompt, string art, float x,
            Material material, UnityAction action)
        {
            var anchor = Anchor(name, hall.stations, new Vector2(x, 0.055f));
            var interaction = anchor.gameObject.AddComponent<ProximityInteractable>();
            interaction.prompt = prompt;
            UnityEventTools.AddPersistentListener(interaction.onInteract, action);
            float height = Load<Sprite>(Art + art + ".png").bounds.extents.y;
            Draw(name + " sprite", anchor, art, material, new Vector2(0, height - 0.055f), -1);
        }

        private static Transform Anchor(string name, Transform parent, Vector2 localPosition)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = localPosition;
            return node;
        }

        private static void Draw(string name, Transform parent, string art, Material material, Vector2 localPosition, int order)
        {
            var sprite = Anchor(name, parent, localPosition).gameObject.AddComponent<SpriteRenderer>();
            sprite.sprite = Load<Sprite>(Art + art + ".png");
            sprite.sharedMaterial = material;
            sprite.sortingOrder = order;
        }

        private static void ImportSprites()
        {
            foreach (string file in Directory.GetFiles(Art, "*.png"))
            {
                string path = file.Replace('\\', '/');
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }

        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException($"Missing {path}");
    }
}
