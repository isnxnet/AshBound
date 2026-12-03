using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Enemies;
using Ashbound.Relics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ashbound.Editor
{
    public static class ProgressionSetup
    {
        private const string Root = "Assets/_Game/";
        private const string Folder = Root + "Data/Progression";
        private const string Art = Root + "Art/Progression/";
        public const string WorldPath = Folder + "/ForgottenPrison.asset";

        [MenuItem("Ashbound/Configure World Progression")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                AssetDatabase.Refresh();
                if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(Root + "Data", "Progression");
                ImportSprites();
                var world = Asset<WorldDefinition>(WorldPath);
                world.number = 1;
                world.title = "The Forgotten Prison";
                world.enemies = new[] { "PrisonGuard", "BoneArcher", "HollowBat", "AshBomber", "IronSentinel", "CursedAcolyte" }
                    .Select(name => Load<EnemyDefinition>(Root + "Data/Enemies/" + name + ".asset")).ToArray();
                world.merchandise = new[] { "StraightSword", "Greatsword", "MagicStaff" }
                    .Select(name => Load<WeaponDefinition>(Root + "Data/" + name + ".asset")).ToArray();
                world.specialRooms = new[]
                {
                    Rule(RoomKind.Merchant, 35), Rule(RoomKind.Treasure, 30), Rule(RoomKind.Forge, 20, 2), Rule(RoomKind.Rest, 15)
                };
                ConfigureChestLoot(world);
                world.prices.relic = 27;
                world.coin = Sprite("icon_coin");
                world.entranceIcon = Sprite("icon_start");
                world.combatIcon = Sprite("icon_combat");
                world.exitIcon = Sprite("icon_exit");
                world.bossIcon = Sprite("icon_boss");
                world.earn = Clip("Dungeon/loot_pickup");
                world.trade = Clip("Dungeon/weapon_equip");
                world.decline = Clip("Combat/impact_alt");
                world.descend = Clip("Warden/chain");
                world.upgrade = Clip("Relics/acquire_rare");
                world.heal = Clip("Relics/blood-bloom");

                var standard = new[] { EnemyKind.Guard, EnemyKind.Archer, EnemyKind.Bat };
                var mixed = standard.Append(EnemyKind.Bomber).ToArray();
                var full = mixed.Append(EnemyKind.Sentinel).Append(EnemyKind.Acolyte).ToArray();
                world.levels = new[]
                {
                    Level(1, "Prison Entrance", 4, 0, 4, 6, 2, 3, 0, 0f, 0f, standard, new Color(1f, 1f, 1f)),
                    Level(2, "Detention Block", 5, 1, 6, 9, 3, 4, 1, 0.18f, 0f, mixed, new Color(0.91f, 0.94f, 1f)),
                    Level(3, "Lower Cells", 6, 1, 8, 12, 3, 5, 1, 0.26f, 0f, full, new Color(0.86f, 0.91f, 0.98f)),
                    Level(4, "Execution Chambers", 7, 1, 11, 16, 4, 6, 2, 0.40f, 0.50f, full, new Color(0.94f, 0.84f, 0.92f)),
                    Level(5, "The Warden’s Domain", 8, 1, 14, 20, 5, 7, 2, 0.48f, 0.50f, full, new Color(0.86f, 0.79f, 0.91f), true)
                };

                MakeRoom("11 Descent", RoomKind.Exit, "Iron Descent", 24f, 2.5f, "descent", "icon_exit",
                    new[] { Ledge(5.5f, 9f, 2.1f) });
                MakeRoom("12 Trader", RoomKind.Merchant, "The Wandering Trader", 27f, 0.7f, "trader", "icon_merchant",
                    new[] { Ledge(6.3f, 10.6f, 2.12f) });
                MakeRoom("13 Relic Forge", RoomKind.Forge, "The Relic Forge", 25f, 0.8f, "forge", "icon_forge",
                    new[] { Ledge(-8.9f, -6f, 2.1f), Ledge(5.9f, 9.4f, 2.05f) }, "forge_cold");
                UpgradeStation("08 Lockbox", "treasure", "treasure_open", "icon_vault");
                UpgradeStation("09 Hearth", "shrine", "shrine_dry", "icon_shrine");

                world.rooms = AssetDatabase.FindAssets("t:RoomTemplate", new[] { Root + "Data/Rooms" })
                    .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal)
                    .Select(Load<RoomTemplate>).Where(room => room.primary == null).ToArray();
                foreach (var room in world.rooms)
                {
                    if (room.kind == RoomKind.Combat && !room.advanced)
                    {
                        room.reinforcementMarkers = Markers(room);
                        EditorUtility.SetDirty(room);
                    }
                    DungeonValidation.ValidateTemplate(room);
                }
                ConfigureUpgrades();
                EditorUtility.SetDirty(world);
                AssetDatabase.SaveAssets();
                var scene = EditorSceneManager.OpenScene(DungeonSetup.ScenePath);
                Wire(Object.FindAnyObjectByType<DungeonRun>());
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save DungeonRun.");
            }
            finally
            {
                if (previous.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(previous);
            }
        }

        internal static void Wire(DungeonRun run)
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(WorldPath);
            if (world == null) return;
            run.initialWorld = world;
            run.templates = world.rooms;
        }

        private static WorldDefinition.SpecialRule Rule(RoomKind kind, int weight, int first = 1) =>
            new() { kind = kind, weight = weight, firstLevel = first };

        private static LevelDefinition Level(int index, string title, int combat, int optional, int minBudget,
            int maxBudget, int minEnemies, int maxEnemies, int majors, float loop, float third, EnemyKind[] roster, Color tint, bool boss = false)
        {
            var item = Asset<LevelDefinition>($"{Folder}/Level1-{index}.asset");
            item.title = title;
            item.combatCount = combat;
            item.optionalFights = optional;
            item.minBudget = minBudget;
            item.maxBudget = maxBudget;
            item.minEnemies = minEnemies;
            item.maxEnemies = maxEnemies;
            item.majorEnemies = majors;
            item.loopChance = loop;
            item.specialCount = 2;
            item.extraSpecialChance = third;
            item.roster = roster;
            item.atmosphere = tint;
            item.boss = boss;
            EditorUtility.SetDirty(item);
            return item;
        }

        internal static void ConfigureChestLoot(WorldDefinition world)
        {
            var loot = Asset<LootTable>(Folder + "/PrisonCombatLoot.asset");
            loot.entries = world.merchandise.Select((weapon, index) => new LootTable.Entry
                { kind = LootKind.Weapon, weight = (1 + (int)weapon.rarity) * (index == 0 ? 16 : 24), weapon = weapon }).ToArray();
            loot.categories = new[]
            {
                new LootTable.Entry { kind = LootKind.Marks, weight = 70, units = 3 },
                new LootTable.Entry { kind = LootKind.Healing, weight = 10, units = 1 },
                new LootTable.Entry { kind = LootKind.Relic, weight = 5 },
                new LootTable.Entry { kind = LootKind.Weapon, weight = 10 },
                new LootTable.Entry { kind = LootKind.Healing, weight = 5, units = 2 }
            };
            world.combatLoot = loot;
            EditorUtility.SetDirty(loot);

            var vault = Asset<LootTable>(Folder + "/PrisonTreasureLoot.asset");
            vault.entries = Load<LootTable>(Root + "Data/VaultChestLoot.asset").entries;
            vault.categories = new[]
            {
                new LootTable.Entry { kind = LootKind.Relic, weight = 50 },
                new LootTable.Entry { kind = LootKind.Weapon, weight = 50 }
            };
            world.treasureLoot = vault;
            EditorUtility.SetDirty(vault);
            EditorUtility.SetDirty(world);
        }

        private static void MakeRoom(string name, RoomKind kind, string title, float width, float x, string art, string icon,
            RoomTemplate.Platform[] ledges, string exhausted = null)
        {
            var room = Asset<RoomTemplate>(Root + "Data/Rooms/" + name + ".asset");
            float edge = width * 0.5f;
            room.kind = kind;
            room.title = title;
            room.size = new Vector2(width, 13f);
            room.startingPosition = Floor(-4);
            room.reward = Floor(x);
            room.platforms = ledges;
            room.guards = Array.Empty<Vector2>();
            room.upperRoute = Array.Empty<RoomTemplate.Platform>();
            room.lanterns = new[] { new Vector2(-6f, 1.35f), new Vector2(5f, 2.72f) };
            room.sockets = new[]
            {
                Socket(DoorSide.Left, -edge + 1.25f, -edge + 2f), Socket(DoorSide.Right, edge - 1.25f, edge - 2f),
                Socket(DoorSide.Up, -edge + 4.1f, -edge + 3.9f), Socket(DoorSide.Down, edge - 4.1f, edge - 3.9f)
            };
            room.station = Sprite(art);
            room.entranceIcon = Sprite(icon);
            room.exhaustedStation = exhausted != null ? Sprite(exhausted) : null;
            EditorUtility.SetDirty(room);
        }

        private static void UpgradeStation(string name, string art, string used, string icon)
        {
            var room = Load<RoomTemplate>(Root + "Data/Rooms/" + name + ".asset");
            room.station = Sprite(art);
            room.entranceIcon = Sprite(icon);
            if (room.kind == RoomKind.Treasure) room.premiumOpen = Sprite(used);
            else room.exhaustedStation = Sprite(used);
            EditorUtility.SetDirty(room);
        }

        private static RoomTemplate.Socket Socket(DoorSide side, float marker, float arrival) =>
            new() { side = side, position = Floor(marker), arrival = Floor(arrival) };
        private static Vector2 Floor(float x) => new(x, 0.055f);
        private static RoomTemplate.Platform Ledge(float from, float to, float top) =>
            new() { center = new Vector2((from + to) * 0.5f, top - 0.165f), size = new Vector2(to - from, 0.33f) };

        private static EnemyMarker[] Markers(RoomTemplate room)
        {
            var candidates = new List<EnemyMarker>();
            for (float x = -room.size.x * 0.5f + 1.85f; x < room.size.x * 0.5f - 1.4f; x += 2.15f)
            {
                candidates.Add(new EnemyMarker { position = Floor(x), role = SpawnRole.Floor });
                if ((candidates.Count / 2) % 2 == 0)
                    candidates.Add(new EnemyMarker { position = new Vector2(x, 2.75f), role = SpawnRole.Air });
                else
                    candidates.Add(new EnemyMarker { position = new Vector2(x, 4.45f), role = SpawnRole.Air });
            }
            foreach (var ledge in room.platforms.Concat(room.upperRoute).Where(item => item.Bounds.yMax <= 4.2f))
                candidates.Add(new EnemyMarker { position = new Vector2(ledge.center.x, ledge.Bounds.yMax + 0.055f), role = SpawnRole.Perch });
            return candidates.ToArray();
        }

        private static void ConfigureUpgrades()
        {
            var catalog = Load<RelicCatalog>(RelicSetup.CatalogPath);
            foreach (var relic in catalog.entries)
            {
                var effect = (RelicEffect)JsonUtility.FromJson(JsonUtility.ToJson(relic.effect), relic.effect.GetType());
                switch (effect)
                {
                    case EmberHeartEffect ember:
                        ember.extraBurnDamage = 1;
                        relic.upgradeDescription = "Each burn deals one additional health unit over its duration. Repeated hits refresh the same burn.";
                        break;
                    case FracturedMirrorEffect mirror:
                        mirror.fragments = 3;
                        relic.upgradeDescription = "Staff hits fire three fragments. Fragments pass through the original target and cannot split again.";
                        break;
                    case ThunderstepEffect thunder:
                        thunder.damage++;
                        relic.upgradeDescription = $"Dash lightning deals {thunder.damage} damage and still triggers once per dash.";
                        break;
                    case PhantomBladeEffect phantom:
                        phantom.chance = 0.36f;
                        relic.upgradeDescription = "Weapon hits have a 36% chance to call a delayed spectral blade. Each attack qualifies once.";
                        break;
                    case BloodBloomEffect blood:
                        blood.chance = 0.18f;
                        blood.healing = 1;
                        relic.upgradeDescription = "An eligible kill has an 18% chance to restore 1 health while injured.";
                        break;
                    case GravityStoneEffect gravity:
                        gravity.size.x *= 1.35f;
                        relic.upgradeDescription = "A downward hit sends a shockwave 35% wider. It hits nearby enemies and preserves normal pogo behavior.";
                        break;
                    case FrozenClockEffect clock:
                        clock.duration *= 1.4f;
                        relic.upgradeDescription = "Critical hits slow movement for 40% longer. The Warden still resists the slow.";
                        break;
                    case IronSoulEffect iron:
                        iron.maxHealth++;
                        relic.upgradeDescription = $"Adds {iron.maxHealth} maximum health total. Upgrading restores the additional health unit once.";
                        break;
                }
                relic.upgradedEffect = effect;
                relic.upgradePrice = 25 + (int)relic.rarity * 6;
                EditorUtility.SetDirty(relic);
            }
        }

        private static void ImportSprites()
        {
            foreach (var file in Directory.GetFiles(Art, "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(file.Replace('\\', '/'));
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32f;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        private static T Asset<T>(string path) where T : ScriptableObject
        {
            var item = AssetDatabase.LoadAssetAtPath<T>(path);
            if (item != null) return item;
            item = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(item, path);
            return item;
        }

        private static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing " + path);
        private static Sprite Sprite(string name) => Load<Sprite>(Art + name + ".png");
        private static AudioClip Clip(string name) => Load<AudioClip>(Root + "Audio/" + name + ".wav");
    }
}
