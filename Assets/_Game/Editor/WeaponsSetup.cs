using System;
using System.IO;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Player;
using Ashbound.Sanctuary;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashbound.Editor
{
    public static class WeaponsSetup
    {
        private const string Art = "Assets/_Game/Art/Weapons/";
        private const string Audio = "Assets/_Game/Audio/Weapons/";
        private const string Data = "Assets/_Game/Data/";
        private const string Prefabs = "Assets/_Game/Prefabs/";

        [MenuItem("Ashbound/Configure Weapons and Loot")]
        public static void Generate()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            AssetDatabase.Refresh();
            ImportSprites();
            BuildWeaponAssets();
            BuildAttackAnimations();
            ConfigureLoot();

            var dungeonScene = EditorSceneManager.OpenScene(DungeonSetup.ScenePath);
            var dungeon = UnityEngine.Object.FindAnyObjectByType<DungeonRun>();
            EnsureEquipment(dungeon.player);
            Save(dungeonScene);

            var hallScene = EditorSceneManager.OpenScene(SanctuarySetup.ScenePath);
            ConfigureHall(UnityEngine.Object.FindAnyObjectByType<SanctuaryHall>());
            Save(hallScene);
            AssetDatabase.SaveAssets();
        }

        private static void Save(UnityEngine.SceneManagement.Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException($"Could not save {scene.path}.");
        }

        internal static void EnsureEquipment(CombatHealth player)
        {
            if (!player.TryGetComponent<PlayerEquipment>(out _))
                player.gameObject.AddComponent<PlayerEquipment>();
        }

        internal static void ConfigureHall(SanctuaryHall hall)
        {
            EnsureEquipment(hall.player);
            hall.weapons = AssetDatabase.FindAssets("t:WeaponDefinition", new[] { Data.TrimEnd('/') })
                .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<WeaponDefinition>)
                .Where(weapon => weapon != null && weapon.startingAvailable)
                .OrderBy(weapon => weapon.style).ThenBy(weapon => weapon.DisplayName, StringComparer.Ordinal).ToArray();
            var target = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "TrainingDummy.prefab");
            if (target != null && hall.dummy == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(target, hall.gameObject.scene);
                instance.transform.position = new Vector3(3.1f, 0.05f);
                hall.dummy = instance.GetComponent<TrainingDummy>();
            }
        }

        private static void BuildWeaponAssets()
        {
            Create<WeaponDefinition>("Greatsword.asset", weapon =>
            {
                weapon.id = "greatsword";
                weapon.style = WeaponStyle.HeavyMelee;
                weapon.rarity = WeaponRarity.Uncommon;
                weapon.displayName = "Greatsword";
                weapon.description = "A wide, heavy sweep with a short wind-up. Slow recovery rewards deliberate spacing.";
                weapon.icon = weapon.worldSprite = Sprite("greatsword");
                weapon.slashFrames = Enumerable.Range(0, 4).Select(i => Sprite($"heavy_slash_{i}")).ToArray();
                weapon.impactSprite = Sprite("heavy_impact");
                weapon.attackSound = Clip("greatsword_windup");
                weapon.impactSound = Clip("greatsword_impact");
                weapon.damage = 4;
                weapon.windup = 0.10f;
                weapon.active = 0.12f;
                weapon.recovery = 0.28f;
                weapon.reach = 2.95f;
                weapon.width = 1.6f;
                weapon.upReach = weapon.downReach = 2.45f;
                weapon.upWidth = weapon.downWidth = 1.58f;
                weapon.knockback = 12f;
                weapon.upwardKnockback = 6.1f;
                weapon.downwardKnockback = 4.8f;
                weapon.horizontalRecoil = 2.8f;
                weapon.movementScale = 0.68f;
                weapon.staggerScale = 1.4f;
                weapon.allowPogo = false;
                weapon.hitStop = 0.058f;
                weapon.killHitStop = 0.092f;
                weapon.cameraImpulse = 0.085f;
                weapon.cameraShake = 0.057f;
            });
            var projectile = Prefab<WeaponProjectile>("StaffBolt.prefab", node =>
            {
                var view = node.AddComponent<SpriteRenderer>();
                view.sprite = Sprite("bolt");
                view.sharedMaterial = Material();
                view.sortingOrder = 9;
                node.AddComponent<WeaponProjectile>();
            });
            Create<WeaponDefinition>("MagicStaff.asset", weapon =>
            {
                weapon.id = "magic-staff";
                weapon.style = WeaponStyle.Projectile;
                weapon.rarity = WeaponRarity.Rare;
                weapon.displayName = "Magic Staff";
                weapon.description = "Cast a directional bolt. It stops at the first enemy or wall in its path.";
                weapon.icon = weapon.worldSprite = Sprite("staff");
                weapon.impactSprite = Sprite("magic_impact");
                weapon.attackSound = Clip("staff_cast");
                weapon.impactSound = Clip("staff_impact");
                weapon.damage = 2;
                weapon.windup = 0.06f;
                weapon.active = 0.08f;
                weapon.recovery = 0.26f;
                weapon.allowPogo = false;
                weapon.knockback = 3.3f;
                weapon.projectile = projectile;
                weapon.projectileSpeed = 19f;
                weapon.projectileRange = 7.5f;
                weapon.hitStop = 0.024f;
                weapon.killHitStop = 0.055f;
                weapon.cameraImpulse = 0.03f;
                weapon.cameraShake = 0.025f;
            });

            Prefab<TrainingDummy>("TrainingDummy.prefab", node =>
            {
                var art = node.AddComponent<SpriteRenderer>();
                art.sprite = Sprite("training_target");
                art.sharedMaterial = Material();
                art.sortingOrder = 0;
                // The collider and sprite both use the base of the target as their origin.
                Vector2 size = new(1.35f, 2.25f);
                var collider = node.AddComponent<BoxCollider2D>();
                collider.offset = Vector2.up * size.y * 0.5f;
                collider.size = size;
                collider.isTrigger = true;
                var health = node.AddComponent<CombatHealth>();
                health.faction = Allegiance.Prison;
                health.maximum = 24;
                health.immunityAfterHit = 0.06f;
                node.AddComponent<Hurtbox>();
                node.AddComponent<TrainingDummy>().art = art;
            });
        }

        private static void ConfigureLoot()
        {
            var sword = Load<WeaponDefinition>(Data + "StraightSword.asset");
            var heavy = Load<WeaponDefinition>(Data + "Greatsword.asset");
            var staff = Load<WeaponDefinition>(Data + "MagicStaff.asset");
            var weapons = new[] { Drop(sword, 30), Drop(heavy, 60), Drop(staff, 90) };
            var combat = Create<LootTable>("CombatChestLoot.asset", table => table.entries = weapons.Concat(new[]
            {
                new LootTable.Entry { kind = LootKind.Marks, weight = 25, units = 1 },
                new LootTable.Entry { kind = LootKind.None, weight = 20 },
                new LootTable.Entry { kind = LootKind.Healing, weight = 95, units = 1 }
            }).ToArray());
            var treasure = Create<LootTable>("VaultChestLoot.asset", table => table.entries = weapons);

            foreach (string guid in AssetDatabase.FindAssets("t:RoomTemplate", new[] { Data + "Rooms" }))
            {
                var room = Load<RoomTemplate>(AssetDatabase.GUIDToAssetPath(guid));
                if (room.bonusLoot != null) continue;
                room.bonusLoot = room.kind switch { RoomKind.Combat => combat, RoomKind.Treasure => treasure, _ => null };
                if (room.bonusLoot != null) EditorUtility.SetDirty(room);
            }

            var pickup = Prefab<WeaponPickup>("WeaponPickup.prefab", node =>
            {
                var item = new GameObject("Weapon sprite");
                item.transform.SetParent(node.transform, false);
                item.transform.localPosition = new Vector3(0, 0.78f);
                item.transform.rotation = Quaternion.Euler(0, 0, 24f);
                var view = item.AddComponent<SpriteRenderer>();
                view.sharedMaterial = Material();
                view.sortingOrder = 3;
                node.AddComponent<WeaponPickup>().view = view;
            });
            string path = Prefabs + "DungeonRoom.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.GetComponent<DungeonRoomView>().pickupPrefab = pickup;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static LootTable.Entry Drop(WeaponDefinition weapon, int weight) =>
            new() { kind = LootKind.Weapon, weapon = weapon, weight = weight };

        private static void BuildAttackAnimations()
        {
            var controller = Load<AnimatorController>(Data + "AshboundPlayer.controller");
            var machine = controller.layers[0].stateMachine;
            var idle = Load<Sprite>("Assets/_Game/Art/Movement/idle_1.png");
            var brace = Load<Sprite>("Assets/_Game/Art/Movement/land.png");
            var reach = Load<Sprite>("Assets/_Game/Art/Movement/rise.png");
            Add("HeavyAttack", MovementVisual.VisualState.HeavyAttack, brace, brace, reach, idle);
            Add("Cast", MovementVisual.VisualState.Cast, brace, idle, idle);

            void Add(string name, MovementVisual.VisualState state, params Sprite[] frames)
            {
                string path = Data + "Clips/Player_" + name + ".anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip == null)
                {
                    clip = new AnimationClip { frameRate = 20f };
                    AssetDatabase.CreateAsset(clip, path);
                }
                var keys = frames.Select((frame, index) => new ObjectReferenceKeyframe
                {
                    time = index / 20f,
                    value = frame
                }).ToArray();
                AnimationUtility.SetObjectReferenceCurve(clip,
                    EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
                EditorUtility.SetDirty(clip);
                if (machine.states.Any(entry => entry.state.name == name)) return;
                var animatorState = machine.AddState(name);
                animatorState.motion = clip;
                var transition = machine.AddAnyStateTransition(animatorState);
                transition.hasExitTime = false;
                transition.duration = 0;
                transition.canTransitionToSelf = false;
                transition.AddCondition(AnimatorConditionMode.Equals, (int)state, "State");
            }
            EditorUtility.SetDirty(controller);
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
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                string name = Path.GetFileNameWithoutExtension(file);
                if (name is "greatsword" or "staff" or "training_target")
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = name == "training_target" ? new Vector2(0.5f, 0f) : new Vector2(0.18f, 0.5f);
                }
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        private static T Create<T>(string name, Action<T> configure) where T : ScriptableObject
        {
            string path = Data + name;
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<T>();
            configure(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static T Prefab<T>(string name, Action<GameObject> configure) where T : Component
        {
            string path = Prefabs + name;
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing.GetComponent<T>();
            var node = new GameObject(Path.GetFileNameWithoutExtension(name));
            configure(node);
            var saved = PrefabUtility.SaveAsPrefabAsset(node, path);
            UnityEngine.Object.DestroyImmediate(node);
            return saved.GetComponent<T>();
        }

        private static Sprite Sprite(string name) => Load<Sprite>(Art + name + ".png");
        private static AudioClip Clip(string name) => Load<AudioClip>(Audio + name + ".wav");
        private static Material Material() => Load<Material>(Data + "MovementSprites.mat");
        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException($"Missing {path}");
    }
}
