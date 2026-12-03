using System;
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
    public static class EnemySetup
    {
        public const string LabPath = "Assets/_Game/Scenes/EnemyLab.unity";
        private const string Data = "Assets/_Game/Data/Enemies/";
        private const string Art = "Assets/_Game/Art/Enemies/";
        private const string Audio = "Assets/_Game/Audio/Enemies/";
        private const string Prefabs = "Assets/_Game/Prefabs/";

        [MenuItem("Ashbound/Configure Enemies and Encounters")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            AssetDatabase.Refresh();
            if (!AssetDatabase.IsValidFolder(Data.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/_Game/Data", "Enemies");
            ImportSprites();

            var projectile = Prefab<EnemyProjectile>("EnemyProjectile", node =>
            {
                var shot = node.AddComponent<EnemyProjectile>();
                shot.art = Renderer(node.transform, "Projectile art", 10);
            });
            var hazard = Prefab<EnemyHazard>("EnemyHazard", node =>
            {
                var field = node.AddComponent<EnemyHazard>();
                field.art = Renderer(node.transform, "Attack field", 5);
            });

            var arrow = Attack("Bone Arrow", EnemyAttackKind.Arrow, "bow", 8.5f, 0.42f, 0.15f, 0.42f, 0.72f, data =>
            {
                data.speed = 15.5f; data.minRange = 1.2f; data.lifetime = 0.82f; data.radius = 0.11f;
                data.projectileSprite = Sprite("arrow");
            });
            var sweep = Attack("Hammer Sweep", EnemyAttackKind.Sweep, "hammer", 2.85f, 0.53f, 0.18f, 0.62f, 0.62f, data =>
            {
                data.damage = 2; data.knockback = 7f; data.area = new Vector2(2.75f, 1.50f);
                data.warningSprite = data.impactSprite = Sprite("sweep");
            });
            var shock = Attack("Ground Slam", EnemyAttackKind.Shockwave, "hammer", 4.2f, 0.63f, 0.44f, 0.66f, 0.70f, data =>
            {
                data.damage = 2; data.knockback = 5.9f; data.speed = 8.2f; data.warning = 0.10f;
                data.area = new Vector2(1.12f, 0.72f); data.armoredWindup = true;
                data.warningSprite = data.impactSprite = Sprite("wave");
            });
            var bomb = Attack("Ash Flask", EnemyAttackKind.Bomb, "bomb", 7.8f, 0.49f, 0.18f, 0.48f, 1.48f, data =>
            {
                data.speed = 8.1f; data.minRange = 1.5f; data.radius = 0.17f; data.gravity = 15.5f;
                data.lifetime = 1.25f; data.warning = 0.74f; data.linger = 1.53f; data.tick = 0.65f;
                data.area = new Vector2(3.05f, 3.05f); data.projectileSprite = Sprite("bomb");
                data.warningSprite = Sprite("rune"); data.impactSprite = Sprite("blast");
            });
            var dive = Attack("Claw Dive", EnemyAttackKind.Dive, "dive", 4.7f, 0.36f, 0.31f, 0.46f, 0.71f, data =>
            {
                data.speed = 13f; data.minRange = 0.6f; data.knockback = 4f;
            });
            var bolt = Attack("Arcane Shard", EnemyAttackKind.Bolt, "cast", 8f, 0.49f, 0.19f, 0.45f, 0.83f, data =>
            {
                data.speed = 10.3f; data.radius = 0.22f; data.minRange = 1.3f; data.lifetime = 1.1f;
                data.projectileSprite = Sprite("arcane"); data.accent = new Color(0.96f, 0.48f, 0.78f);
            });
            var rune = Attack("Cursed Rune", EnemyAttackKind.Rune, "cast", 7f, 0.44f, 0.19f, 0.5f, 1.08f, data =>
            {
                data.warning = 0.78f; data.area = new Vector2(2.75f, 2.75f); data.minRange = 1.1f;
                data.warningSprite = Sprite("rune"); data.impactSprite = Sprite("blast");
                data.accent = new Color(0.93f, 0.43f, 0.74f);
            });

            shock.preparationPose = Sprite("sentinel_slam_prepare");
            shock.executionPose = Sprite("sentinel_slam_strike");
            bomb.warningSprite = Sprite("fuse");
            bomb.lingerSprite = Sprite("embers");
            rune.preparationPose = Sprite("acolyte_rune_prepare");
            rune.executionPose = Sprite("acolyte_rune_strike");
            rune.impactSprite = Sprite("runeBurst");
            foreach (var attack in new[] { shock, bomb, rune }) EditorUtility.SetDirty(attack);

            var guard = Definition(EnemyKind.Guard, "Prison Guard", "Straight sword", "", 6, 2, 3.6f, 1.3f,
                new Vector2(0.90f, 1.80f), 1f, 0f);
            var archer = Definition(EnemyKind.Archer, "Bone Archer", "Bow", "archer", 4, 2, 2.55f, 5.4f,
                new Vector2(0.79f, 1.70f), 0.84f, 0f, arrow);
            var sentinel = Definition(EnemyKind.Sentinel, "Iron Sentinel", "Warhammer", "sentinel", 12, 4, 1.95f, 2.08f,
                new Vector2(1.16f, 2.07f), 2.0f, 0.26f, sweep, shock);
            var bomber = Definition(EnemyKind.Bomber, "Ash Bomber", "Alchemical flask", "bomber", 5, 3, 2.53f, 4.2f,
                new Vector2(0.83f, 1.71f), 0.94f, 0f, bomb);
            var bat = Definition(EnemyKind.Bat, "Hollow Bat", "Claws", "bat", 3, 2, 4.25f, 1.5f,
                new Vector2(1.08f, 0.82f), 0.71f, 0f, dive);
            var acolyte = Definition(EnemyKind.Acolyte, "Cursed Acolyte", "Cursed staff", "acolyte", 5, 3, 2.35f, 5.2f,
                new Vector2(0.83f, 1.74f), 0.9f, 0f, bolt, rune);

            Encounter("02 Cells", "Cellblock Patrol", 2, Floor(guard, 4.0f));
            Encounter("02 Cells", "Cellblock Firing Lane", 2, Floor(archer, 5.3f), Floor(guard, 3.05f));
            Encounter("02 Cells", "Cellblock Heavy Guard", 3, Floor(sentinel, 5.55f), Floor(guard, 3.05f));
            Encounter("03 Overlook", "Overlook Crossfire", 2, Perch(archer, 4f, 2.255f), Floor(guard, 8.6f));
            Encounter("03 Overlook", "Overlook Elevated Defenders", 3,
                Perch(archer, 4f, 2.255f), Air(bat, 7.48f, 2.59f), Floor(guard, 8.6f));
            Encounter("04 Chainwell", "Chainwell Aerial Ambush", 2, Floor(guard, 0.85f), Air(bat, 1.82f, 2.47f));
            Encounter("04 Chainwell", "Chainwell Crossfire", 3, Floor(guard, 0.85f), Perch(archer, 6.35f, 3.505f),
                Air(bat, 8.06f, 1.42f));
            Encounter("05 Sluice", "Sluice Narrow Crossfire", 2, Floor(guard, 2.77f), Floor(archer, 5.7f));
            Encounter("05 Sluice", "Sluice Aerial Ambush", 2, Floor(guard, 4.2f), Air(bat, 1.76f, 3.1f));
            Encounter("06 Court", "Court Heavy Guard", 3, Floor(sentinel, 5.8f), Floor(guard, 0.1f));
            Encounter("06 Court", "Court Heavy Crossfire", 3, Floor(sentinel, 5.8f), Perch(archer, 10.65f, 2.355f));
            Encounter("06 Court", "Court Ground Control", 4, Floor(sentinel, 2.55f), Floor(bomber, 7.75f));
            Encounter("06 Court", "Court Bombardment", 3, Floor(guard, 0.1f), Floor(bomber, 6f));
            Encounter("06 Court", "Court Protected Caster", 4, Floor(guard, 0.1f), Floor(guard, 6f),
                Perch(acolyte, 10.65f, 2.355f));
            Encounter("07 Gallery", "Gallery Split Defenders", 3,
                Perch(archer, 5f, 2.405f), Air(bat, 7.8f, 2.74f), Floor(guard, 8f));
            Encounter("07 Gallery", "Gallery Rune Keeper", 3, Perch(acolyte, 9.35f, 4.055f), Floor(guard, 8f));

            var openScenes = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                MakeLab(new[] { guard, archer, sentinel, bomber, bat, acolyte });
            }
            finally
            {
                if (openScenes.Length > 0 && openScenes.All(scene => !string.IsNullOrEmpty(scene.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(openScenes);
                else
                    EditorSceneManager.OpenScene(SanctuarySetup.ScenePath);
            }
            AssetDatabase.SaveAssets();
            DungeonSetup.ValidateTemplates();

            EnemyAttack Attack(string name, EnemyAttackKind kind, string cue, float range, float anticipation,
                float active, float recovery, float cooldown, Action<EnemyAttack> tune)
            {
                return Asset<EnemyAttack>(name, data =>
                {
                    data.kind = kind;
                    data.range = range; data.anticipation = anticipation; data.active = active;
                    data.recovery = recovery; data.cooldown = cooldown;
                    data.projectile = projectile; data.hazard = hazard;
                    data.warningSprite = Sprite("aim"); data.impactSprite = Sprite("spark");
                    data.prepareCue = Clip(cue + "_warn"); data.releaseCue = Clip(cue + "_release");
                    data.impactCue = Clip(cue + "_impact");
                    tune(data);
                });
            }
        }

        private static EnemyDefinition Definition(EnemyKind kind, string title, string weapon, string art,
            int health, int cost, float speed, float preferred, Vector2 body, float resistance, float slowResistance,
            params EnemyAttack[] attacks)
        {
            var definition = Asset<EnemyDefinition>(title, item =>
            {
                item.kind = kind; item.title = title; item.weapon = weapon;
                item.health = health; item.difficulty = cost; item.speed = speed; item.preferredDistance = preferred;
                item.bodySize = body; item.knockbackResistance = resistance; item.slowResistance = slowResistance;
                item.acceleration = kind == EnemyKind.Bat ? 19f : 12f;
                item.sight = kind == EnemyKind.Bat ? 9.2f : 11.5f;
                item.attacks = attacks;
                item.deathCue = Clip("enemy_fall");
                if (art.Length == 0) return;
                item.idle = Sprite(art + "_idle"); item.stride = Sprite(art + "_stride");
                item.prepare = Sprite(art + "_prepare"); item.strike = Sprite(art + "_strike");
                item.defend = Sprite(art + "_defend"); item.hurt = Sprite(art + "_hurt");
                item.death = Sprite(art + "_death");
            });

            definition.prefab = kind == EnemyKind.Guard
                ? Load<CombatHealth>(Prefabs + "DungeonGuard.prefab")
                : Prefab<CombatHealth>(title.Replace(" ", ""), node =>
                {
                    var rb = node.AddComponent<Rigidbody2D>();
                    rb.gravityScale = definition.Flying ? 0f : 3f;
                    rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                    rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                    rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                    var collider = node.AddComponent<BoxCollider2D>();
                    collider.size = definition.bodySize;
                    collider.offset = Vector2.up * (definition.bodySize.y * 0.5f);
                    collider.sharedMaterial = Load<PhysicsMaterial2D>("Assets/_Game/Data/PlayerMovement.physicsMaterial2D");
                    var stats = node.AddComponent<CombatHealth>();
                    stats.faction = Allegiance.Prison; stats.maximum = health; stats.immunityAfterHit = 0.085f;
                    node.AddComponent<Hurtbox>();
                    var actor = node.AddComponent<EnemyActor>();
                    actor.definition = definition;
                    if (kind is EnemyKind.Sentinel or EnemyKind.Bat) node.AddComponent<EnemyContactDamage>();
                    actor.model = Renderer(node.transform, "Enemy", 4);
                    actor.model.sprite = definition.idle;
                });
            EditorUtility.SetDirty(definition);
            return definition;
        }

        private static EnemySpawn Floor(EnemyDefinition enemy, float x) =>
            new() { enemy = enemy, position = new Vector2(x, 0.055f), role = SpawnRole.Floor };
        private static EnemySpawn Perch(EnemyDefinition enemy, float x, float y) =>
            new() { enemy = enemy, position = new Vector2(x, y), role = SpawnRole.Perch };
        private static EnemySpawn Air(EnemyDefinition enemy, float x, float y) =>
            new() { enemy = enemy, position = new Vector2(x, y), role = SpawnRole.Air };

        private static void Encounter(string template, string title, int depth, params EnemySpawn[] spawns)
        {
            var asset = Asset<EncounterDefinition>(title, entry =>
            {
                entry.title = title;
                entry.firstFight = depth;
                entry.spawns = spawns;
            });
            var room = Load<RoomTemplate>("Assets/_Game/Data/Rooms/" + template + ".asset");
            if (!room.encounters.Contains(asset)) room.encounters = room.encounters.Append(asset).ToArray();
            EditorUtility.SetDirty(room);
        }

        private static void MakeLab(EnemyDefinition[] roster)
        {
            var source = EditorSceneManager.OpenScene(CombatArenaSetup.ScenePath);
            if (!EditorSceneManager.SaveScene(source, LabPath, true)) throw new InvalidOperationException("Could not copy the arena.");
            var scene = EditorSceneManager.OpenScene(LabPath);
            var room = Object.FindAnyObjectByType<CombatRoom>();
            var lab = room.gameObject.AddComponent<EnemyLab>();
            lab.player = room.player;
            lab.feedback = room.GetComponent<CombatFeedback>();
            lab.roster = roster;
            lab.weapons = new[] { "StraightSword", "Greatsword", "MagicStaff" }
                .Select(name => Load<WeaponDefinition>("Assets/_Game/Data/" + name + ".asset")).ToArray();
            WeaponsSetup.EnsureEquipment(lab.player);
            RelicSetup.ConfigurePlayer(lab.player, Load<RelicCatalog>(RelicSetup.CatalogPath), null);
            foreach (var guard in room.guards) Object.DestroyImmediate(guard.gameObject);
            Object.DestroyImmediate(room.GetComponent<CombatHud>());
            Object.DestroyImmediate(room);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save enemy arena.");
        }

        private static T Asset<T>(string title, Action<T> create) where T : ScriptableObject
        {
            string path = Data + title.Replace(" ", "") + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            create(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static T Prefab<T>(string title, Action<GameObject> create) where T : Component
        {
            string path = Prefabs + title + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var node = new GameObject(title);
            create(node);
            var saved = PrefabUtility.SaveAsPrefabAsset(node, path).GetComponent<T>();
            Object.DestroyImmediate(node);
            return saved;
        }

        private static SpriteRenderer Renderer(Transform parent, string title, int order)
        {
            var child = new GameObject(title);
            child.transform.SetParent(parent, false);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = Load<Material>("Assets/_Game/Data/MovementSprites.mat");
            renderer.sortingOrder = order;
            return renderer;
        }

        private static void ImportSprites()
        {
            foreach (var file in Directory.GetFiles(Art, "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(file.Replace('\\', '/'));
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                if (Path.GetFileNameWithoutExtension(file).Contains('_'))
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = new Vector2(0.5f, 4f / 80f);
                }
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        private static Sprite Sprite(string title) => Load<Sprite>(Art + title + ".png");
        private static AudioClip Clip(string title) => Load<AudioClip>(Audio + title + ".wav");

        private static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing " + path);
    }
}
