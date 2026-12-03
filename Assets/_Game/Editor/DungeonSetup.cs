using System;
using System.IO;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashbound.Editor
{
    public static class DungeonSetup
    {
        public const string ScenePath = "Assets/_Game/Scenes/DungeonRun.unity";
        private const string RoomPath = "Assets/_Game/Data/Rooms/";
        private const string Art = "Assets/_Game/Art/Dungeon/";
        private const string RoomPrefabPath = "Assets/_Game/Prefabs/DungeonRoom.prefab";
        private const string GuardPrefabPath = "Assets/_Game/Prefabs/DungeonGuard.prefab";

        [MenuItem("Ashbound/Build Windows Dungeon Prototype")]
        public static void BuildWindows() =>
            MovementPrototypeSetup.BuildScenes(new[] { ScenePath, SanctuarySetup.ScenePath }, "Builds/Dungeon/Ashbound.exe");

        [MenuItem("Ashbound/Validate Dungeon Templates")]
        public static void ValidateTemplates()
        {
            var catalog = GetCatalog();
            var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(ProgressionSetup.WorldPath);
            var movement = AssetDatabase.LoadAssetAtPath<MovementSettings>("Assets/_Game/Data/PrisonMovement.asset");
            foreach (var template in catalog)
            {
                DungeonValidation.ValidateTemplate(template);
                if (template.advanced) RoomTraversal.Validate(template, movement);
            }
            for (int seed = 0; seed < 1000; seed++)
            {
                if (world == null) DungeonValidation.Validate(DungeonGenerator.Generate(seed, catalog));
                else
                    for (int level = 0; level < world.levels.Length; level++)
                    {
                        var graph = world.Generate(seed, level);
                        foreach (var room in graph.Rooms.Where(room => room.Kind == RoomKind.Combat))
                            EncounterPlanner.Plan(room, graph.Seed, world.enemies);
                    }
            }
            Debug.Log($"Validated {catalog.Length} room assets and 1,000 {(world != null ? "five-level runs" : "prototype floors")}.");
        }

        [MenuItem("Ashbound/Regenerate Dungeon Scene")]
        public static void Generate()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            ImportSprites();
            CreateTemplates();
            ValidateTemplates();
            var source = EditorSceneManager.OpenScene(CombatArenaSetup.ScenePath);
            if (!EditorSceneManager.SaveScene(source, ScenePath, true))
                throw new InvalidOperationException("Could not copy the polished combat scene.");
            var scene = EditorSceneManager.OpenScene(ScenePath);

            var encounter = UnityEngine.Object.FindAnyObjectByType<CombatRoom>();
            var effects = encounter.GetComponent<CombatFeedback>();
            var hud = encounter.GetComponent<CombatHud>();
            var player = encounter.player;
            WeaponsSetup.EnsureEquipment(player);
            var camera = player.GetComponent<PlayerSword>().effects.tracker;
            var guard = SaveGuard(encounter.guards[0]);
            foreach (var fighter in encounter.guards)
                UnityEngine.Object.DestroyImmediate(fighter.gameObject);
            UnityEngine.Object.DestroyImmediate(hud);
            UnityEngine.Object.DestroyImmediate(encounter);
            UnityEngine.Object.DestroyImmediate(GameObject.Find("Guard gallery"));
            UnityEngine.Object.DestroyImmediate(GameObject.Find("Forgotten Prison"));

            effects.name = "Dungeon encounter";
            var run = effects.gameObject.AddComponent<DungeonRun>();
            run.templates = GetCatalog();
            run.player = player;
            run.effects = effects;
            run.cameraRig = camera;
            run.guardPrefab = guard;
            run.roomPrefab = SaveRoomPrefab();
            run.doorClose = effects.guardTelegraph;
            run.doorOpen = effects.pogo;
            RefinementSetup.ConfigureFeedback(effects);
            RefinementSetup.ConfigureRun(run);
            RelicSetup.ConfigureRun(run);
            ProgressionSetup.Wire(run);
            var ui = effects.gameObject.AddComponent<DungeonHud>();
            ui.run = run;

            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save dungeon scene.");
            SanctuarySetup.RegisterScene(ScenePath);
            AssetDatabase.SaveAssets();
        }

        private static PrisonGuard SaveGuard(PrisonGuard guard)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(GuardPrefabPath);
            if (existing != null) return existing.GetComponent<PrisonGuard>();
            // The copied arena supplies the current animations, materials, hitboxes and tuning.
            guard.target = null;
            guard.effects = null;
            return PrefabUtility.SaveAsPrefabAsset(guard.gameObject, GuardPrefabPath).GetComponent<PrisonGuard>();
        }

        private static DungeonRoomView SaveRoomPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(RoomPrefabPath);
            if (existing != null) return existing.GetComponent<DungeonRoomView>();
            var root = new GameObject("Dungeon Room");
            var view = root.AddComponent<DungeonRoomView>();
            const string movement = "Assets/_Game/Art/Movement/";
            const string data = "Assets/_Game/Data/";
            view.stone = Load<Sprite>(movement + "stone.png");
            view.rim = Load<Sprite>(movement + "ledge.png");
            view.backdrop = Load<Sprite>(movement + "prison.png");
            view.lantern = Load<Sprite>(movement + "checkpoint.png");
            view.gate = Load<Sprite>(Art + "gate.png");
            view.hatch = Load<Sprite>(Art + "hatch.png");
            view.chest = Load<Sprite>(Art + "chest.png");
            view.openChest = Load<Sprite>(Art + "chest_open.png");
            view.lanternGlow = Load<Sprite>(Art + "lantern_glow.png");
            view.seal = Load<Sprite>(Art + "seal.png");
            view.material = Load<Material>(data + "MovementSprites.mat");
            view.stonePhysics = Load<PhysicsMaterial2D>(data + "PlayerMovement.physicsMaterial2D");
            var asset = PrefabUtility.SaveAsPrefabAsset(root, RoomPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return asset.GetComponent<DungeonRoomView>();
        }

        internal static void ImportSprites()
        {
            foreach (var file in Directory.GetFiles(Art, "*.png"))
            {
                string path = file.Replace('\\', '/');
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer == null) throw new InvalidOperationException($"No importer for {path}");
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

        private static RoomTemplate[] GetCatalog() => AssetDatabase.FindAssets("t:RoomTemplate", new[] { RoomPath.TrimEnd('/') })
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal).Select(Load<RoomTemplate>).ToArray();

        private static void CreateTemplates()
        {
            Directory.CreateDirectory(RoomPath);
            AssetDatabase.Refresh();
            var none = Array.Empty<RoomTemplate.Platform>();
            var noGuards = Array.Empty<Vector2>();
            Add("01 Intake", "Intake Chamber", RoomKind.Start, 26, 12, 2, 0, 0, noGuards,
                new[] { Ledge(4.6f, 9.2f, 2.25f) });
            Add("02 Cells", "Cellblock", RoomKind.Combat, 24, 12, 1.85f, 1, 1,
                new[] { Feet(4.0f) }, none);
            Add("03 Overlook", "Watchmen’s Overlook", RoomKind.Combat, 30, 13, 1.85f, 1, 1,
                new[] { Feet(4.0f, 2.2f), Feet(8.6f) },
                new[] { Ledge(2.8f, 6.6f, 2.2f), Ledge(7.3f, 10.5f, 3.85f) });
            Add("04 Chainwell", "Chainwell", RoomKind.Combat, 27, 14.5f, 1.75f, 1, 1,
                new[] { Feet(0.65f), Feet(6.35f, 3.45f) },
                new[] { Ledge(2.6f, 5.4f, 1.8f), Ledge(5.35f, 8.9f, 3.45f) }, true);
            Add("05 Sluice", "Sluice Passage", RoomKind.Combat, 23, 12, 1.8f, 1, 1,
                new[] { Feet(4.2f) },
                new[] { Ledge(0.4f, 3.6f, 2.4f), Ledge(5.0f, 7.6f, 2.95f) });
            Add("06 Court", "Jailers’ Court", RoomKind.Combat, 34, 13, 1.85f, 2, 1,
                new[] { Feet(0.1f), Feet(6.0f), Feet(10.65f, 2.3f) },
                new[] { Ledge(-2.5f, 0.5f, 2.35f), Ledge(8.3f, 13.3f, 2.3f) });
            Add("07 Gallery", "Split Gallery", RoomKind.Combat, 29, 13, 1.8f, 1, 1,
                new[] { Feet(5.0f, 2.35f), Feet(8f) },
                new[] { Ledge(-0.8f, 1.0f, 2.5f), Ledge(3.0f, 7f, 2.35f), Ledge(8.1f, 10.6f, 4.0f) });
            Add("08 Lockbox", "Lockbox Vault", RoomKind.Treasure, 23, 12, 2.5f, 3, 3,
                noGuards, new[] { Ledge(4.5f, 8.8f, 2.5f) });
            Add("09 Hearth", "Lantern Refuge", RoomKind.Rest, 23, 12, 2.25f, 2, 0,
                noGuards, none);
            Add("10 Seal", "The Lower Seal", RoomKind.Final, 27, 13, 3f, 0, 0,
                noGuards, new[] { Ledge(6.1f, 9.1f, 2.5f) });
            AssetDatabase.SaveAssets();
        }

        private static void Add(string assetName, string title, RoomKind kind, float width, float height,
            float rewardX, int healing, int marks, Vector2[] guards, RoomTemplate.Platform[] platforms, bool tall = false)
        {
            string path = RoomPath + assetName + ".asset";
            if (AssetDatabase.LoadAssetAtPath<RoomTemplate>(path) != null) return;
            var room = ScriptableObject.CreateInstance<RoomTemplate>();
            float left = -width * 0.5f, right = width * 0.5f;
            float upper = tall ? 7f : 3.25f;
            room.title = title;
            room.kind = kind;
            room.size = new Vector2(width, height);
            room.guards = guards;
            room.platforms = platforms;
            room.upperRoute = tall ? new[]
            {
                Ledge(left + 6.2f, left + 9.1f, 1.55f), Ledge(left + 1.8f, left + 4.9f, 3.32f),
                Ledge(left + 6.2f, left + 9.1f, 5.16f), Ledge(left + 1.8f, left + 4.9f, upper)
            } : new[] { Ledge(left + 6.2f, left + 9.1f, 1.6f), Ledge(left + 1.8f, left + 4.9f, upper) };
            room.sockets = new[]
            {
                Socket(DoorSide.Left, left + 1.35f, 0, left + 2.0f),
                Socket(DoorSide.Right, right - 1.35f, 0, right - 2.0f),
                Socket(DoorSide.Up, left + 3.4f, upper, left + 3.4f),
                Socket(DoorSide.Down, left + 10.55f, 0, left + 10.55f)
            };
            room.reward = Feet(rewardX);
            room.healing = healing;
            room.marks = marks;
            room.lanterns = kind switch
            {
                RoomKind.Final => new[] { new Vector2(0.8f, 1.19f), new Vector2(5.2f, 1.19f) },
                RoomKind.Rest => new[] { new Vector2(0.5f, 1.19f), new Vector2(4.6f, 1.19f) },
                _ => new[] { new Vector2(right - 4.25f, 1.19f) }
            };
            AssetDatabase.CreateAsset(room, path);
        }

        private static RoomTemplate.Socket Socket(DoorSide side, float x, float y, float arrivalX) =>
            new() { side = side, position = Feet(x, y), arrival = Feet(arrivalX, y) };
        private static RoomTemplate.Platform Ledge(float left, float right, float top) =>
            new() { center = new Vector2((left + right) * 0.5f, top - 0.1640625f), size = new Vector2(right - left, 0.328125f) };
        private static Vector2 Feet(float x, float y = 0f) => new(x, y + 0.055f);

        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException($"Missing {path}");
    }
}
