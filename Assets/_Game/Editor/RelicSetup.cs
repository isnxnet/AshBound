using System.IO;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Relics;
using Ashbound.Sanctuary;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashbound.Editor
{
    public static class RelicSetup
    {
        private const string Data = "Assets/_Game/Data/Relics";
        private const string Art = "Assets/_Game/Art/Relics/";
        private const string Audio = "Assets/_Game/Audio/Relics/";
        private const string RelicPrefabPath = "Assets/_Game/Prefabs/RelicPickup.prefab";
        public const string CatalogPath = Data + "/RelicCatalog.asset";

        [MenuItem("Ashbound/Configure Relics")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            AssetDatabase.Refresh();
            ImportSprites();
            if (!AssetDatabase.IsValidFolder(Data)) AssetDatabase.CreateFolder("Assets/_Game/Data", "Relics");
            var catalog = AssetDatabase.LoadAssetAtPath<RelicCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<RelicCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.entries = new[]
            {
                Define("ember-heart", "Ember Heart", "Offense", WeaponRarity.Uncommon, 26, new EmberHeartEffect(),
                    "Weapon hits and relic strikes ignite enemies.",
                    "Weapon hits, split bolts, phantoms, dash lightning, and shockwaves ignite enemies for 3 seconds. Hits refresh the burn.",
                    "A coal from a fire the prison could never put out."),
                Define("fractured-mirror", "Fractured Mirror", "Projectile", WeaponRarity.Rare, 24, new FracturedMirrorEffect(),
                    "Staff bolts split into two smaller bolts on hit.",
                    "A staff bolt splits into two weaker bolts when it hits an enemy. Fragments can ignite enemies with Ember Heart.", "Its reflection never stays whole.", 0.52f),
                Define("thunderstep", "Thunderstep", "Mobility", WeaponRarity.Uncommon, 22, new ThunderstepEffect(),
                    "Dashing releases a damaging lightning burst.",
                    "Each accepted dash strikes nearby enemies once at the start of the dash.", "The sound arrives after the jailer falls."),
                Define("phantom-blade", "Phantom Blade", "Offense", WeaponRarity.Rare, 25, new PhantomBladeEffect(),
                    "Weapon hits can summon a spectral sword.",
                    "The first surviving enemy hit by a weapon attack has a 24% chance to take a spectral follow-up strike.",
                    "No one remembers who carried it first."),
                Define("blood-bloom", "Blood Bloom", "Survival", WeaponRarity.Uncommon, 22, new BloodBloomEffect(),
                    "Eligible kills have a 10% chance to restore 1 health.",
                    "Eligible player-owned kills have a 10% chance to restore 1 health while injured.",
                    "It grows between stones where nothing should grow."),
                Define("gravity-stone", "Gravity Stone", "Aerial", WeaponRarity.Rare, 25, new GravityStoneEffect(),
                    "Downward melee hits release a shockwave.",
                    "A successful downward melee hit sends a shockwave into nearby enemies at the impact height.",
                    "The rune pulls even echoes down."),
                Define("frozen-clock", "Frozen Clock", "Control", WeaponRarity.Uncommon, 22, new FrozenClockEffect(),
                    "Unlocks weapon critical hits that slow enemies.",
                    "Your weapons have a 10% chance to deal 1.5× damage and slow surviving enemies by 36% for 1.7 seconds.",
                    "The hands tick only when the prison is silent."),
                Define("iron-soul", "Iron Soul", "Defense", WeaponRarity.Common, 15, new IronSoulEffect(),
                    "Gain 1 maximum health and fill the new point.",
                    "Gain 1 maximum health and 1 current health for this run.", "A thin plate of iron around a stubborn flame.")
            };
            catalog.acquire = Load<AudioClip>(Audio + "acquire.wav");
            catalog.acquireRare = Load<AudioClip>(Audio + "acquire_rare.wav");
            EditorUtility.SetDirty(catalog);

            var room = Load<DungeonRoomView>("Assets/_Game/Prefabs/DungeonRoom.prefab");
            room.relicPrefab = CreatePickup();
            EditorUtility.SetDirty(room);
            ConfigureLoot();

            var dungeon = EditorSceneManager.OpenScene(DungeonSetup.ScenePath);
            ConfigureRun(Object.FindAnyObjectByType<DungeonRun>());
            Save(dungeon);
            var sanctuary = EditorSceneManager.OpenScene(SanctuarySetup.ScenePath);
            ConfigureHall(Object.FindAnyObjectByType<SanctuaryHall>());
            Save(sanctuary);
            AssetDatabase.SaveAssets();
        }

        internal static void ConfigureRun(DungeonRun run)
        {
            run.relicCatalog = AssetDatabase.LoadAssetAtPath<RelicCatalog>(CatalogPath);
            ConfigurePlayer(run.player, run.relicCatalog, null);
        }

        internal static void ConfigureHall(SanctuaryHall hall)
        {
            ConfigurePlayer(hall.player, AssetDatabase.LoadAssetAtPath<RelicCatalog>(CatalogPath), hall);
        }

        internal static void ConfigurePlayer(CombatHealth player, RelicCatalog catalog, SanctuaryHall hall)
        {
            if (!player.TryGetComponent<RelicInventory>(out var inventory))
                inventory = player.gameObject.AddComponent<RelicInventory>();
            if (catalog == null) return;
            if (!player.TryGetComponent<RelicDebug>(out var debug))
                debug = player.gameObject.AddComponent<RelicDebug>();
            debug.catalog = catalog;
            debug.inventory = inventory;
            debug.hall = hall;
        }

        private static void ConfigureLoot()
        {
            var combat = Load<LootTable>("Assets/_Game/Data/CombatChestLoot.asset");
            if (!combat.entries.Any(entry => entry.kind == LootKind.Relic))
                combat.entries = combat.entries.Append(new LootTable.Entry { kind = LootKind.Relic, weight = 140 }).ToArray();
            EditorUtility.SetDirty(combat);
            var vault = Load<LootTable>("Assets/_Game/Data/VaultChestLoot.asset");
            vault.guaranteesRelic = true;
            EditorUtility.SetDirty(vault);
        }

        private static RelicDefinition Define(string id, string title, string category, WeaponRarity rarity, int weight,
            RelicEffect effect, string summary, string description, string flavor, float compatibility = 1f)
        {
            string path = Data + "/" + id + ".asset";
            var item = AssetDatabase.LoadAssetAtPath<RelicDefinition>(path);
            if (item != null) return item;
            item = ScriptableObject.CreateInstance<RelicDefinition>();
            item.id = id;
            item.title = title;
            item.category = category;
            item.rarity = rarity;
            item.lootWeight = weight;
            item.meleeStarterWeight = compatibility;
            item.effect = effect;
            item.shortDescription = summary;
            item.description = description;
            item.flavor = flavor;
            item.icon = item.pickupSprite = Load<Sprite>(Art + id + ".png");
            item.effectSprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + id + "_fx.png");
            item.activation = AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + id + ".wav");
            AssetDatabase.CreateAsset(item, path);
            return item;
        }

        private static RelicPickup CreatePickup()
        {
            var existing = AssetDatabase.LoadAssetAtPath<RelicPickup>(RelicPrefabPath);
            if (existing != null) return existing;
            var root = new GameObject("Relic pickup");
            var pickup = root.AddComponent<RelicPickup>();
            pickup.item = SpriteChild("Relic", 6, Vector2.up * 0.8f, null);
            pickup.halo = SpriteChild("Relic halo", 4, Vector2.up * 0.78f, Load<Sprite>(Art + "pickup_halo.png"));
            var saved = PrefabUtility.SaveAsPrefabAsset(root, RelicPrefabPath).GetComponent<RelicPickup>();
            Object.DestroyImmediate(root);
            return saved;

            SpriteRenderer SpriteChild(string title, int order, Vector2 position, Sprite sprite)
            {
                var node = new GameObject(title);
                node.transform.SetParent(root.transform, false);
                node.transform.localPosition = position;
                var renderer = node.AddComponent<SpriteRenderer>();
                renderer.sharedMaterial = Load<Material>("Assets/_Game/Data/MovementSprites.mat");
                renderer.sortingOrder = order;
                renderer.sprite = sprite;
                return renderer;
            }
        }

        private static void ImportSprites()
        {
            foreach (string file in Directory.GetFiles(Art, "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(file.Replace('\\', '/'));
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        private static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new System.InvalidOperationException("Missing " + path);

        private static void Save(UnityEngine.SceneManagement.Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.InvalidOperationException("Could not save " + scene.path);
        }
    }
}
