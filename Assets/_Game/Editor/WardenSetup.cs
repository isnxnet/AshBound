using System;
using System.IO;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ashbound.Editor
{
    public static class WardenSetup
    {
        public const string LabPath = "Assets/_Game/Scenes/WardenLab.unity";
        public const string ChamberPath = "Assets/_Game/Data/Rooms/10 Seal.asset";
        private const string Data = "Assets/_Game/Data/Warden";
        private const string Art = "Assets/_Game/Art/Warden/";
        private const string Audio = "Assets/_Game/Audio/Warden/";
        private const string PrefabPath = "Assets/_Game/Prefabs/Warden.prefab";

        [MenuItem("Ashbound/Open Warden Lab")]
        public static void OpenLab()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(LabPath);
        }

        [MenuItem("Ashbound/Configure Warden Assets")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                AssetDatabase.Refresh();
                if (!AssetDatabase.IsValidFolder(Data)) AssetDatabase.CreateFolder("Assets/_Game/Data", "Warden");
                ImportSprites();
                var boss = Asset<WardenDefinition>("Warden");
                boss.spawn = new Vector2(0f, 0.055f);
                boss.chamber = Sprite("chamber");
                boss.gate = Sprite("warden_gate");
                boss.cache = Sprite("cache_closed");
                boss.openCache = Sprite("cache_open");
                boss.idle = Sprite("idle");
                boss.stride = Sprite("stride");
                boss.brace = Sprite("brace");
                boss.awaken = Sprite("awakening");
                boss.landing = Sprite("leap_landing");
                boss.defeated = Sprite("defeated");
                boss.arrival = Clip("arrival");
                boss.phaseCue = Clip("phase");
                boss.defeatCue = Clip("defeat");
                boss.music = Clip("warden_score");
                boss.attacks = new[]
                {
                    Move(WardenMove.Hammer, "Hammer Sweep", "hammer", 1, 2.2f, 0f, 4.65f, 2.0f,
                        0.46f, 0.16f, 0.62f, 0.55f, 2, new Vector2(4.32f, 1.80f), 7f,
                        "sweep", "iron_draw", "iron_swing", "crack", new Color(1f, 0.58f, 0.32f)),
                    Move(WardenMove.Rupture, "Ground Rupture", "rupture", 1, 1.15f, 0f, 12f, 5.6f,
                        0.70f, 0.92f, 0.75f, 2.2f, 1, new Vector2(1.55f, 0.83f), 10f,
                        "wave", "crack", "crack", "crack", new Color(1f, 0.52f, 0.28f)),
                    Move(WardenMove.Charge, "Executioner’s Charge", "charge", 1, 1.15f, 4.8f, 17f, 3.1f,
                        0.53f, 0.81f, 0.8f, 2.7f, 2, new Vector2(2.90f, 2.40f), 17f,
                        "strike", "iron_draw", "iron_swing", "crack", new Color(1f, 0.34f, 0.26f), 0.80f),
                    Move(WardenMove.Leap, "Leaping Execution", "leap", 2, 1.2f, 0f, 17f, 9f,
                        0.53f, 0.20f, 0.86f, 2.7f, 2, new Vector2(4.25f, 1.95f), 9f,
                        "strike", "leap", "iron_swing", "crack", new Color(0.92f, 0.36f, 0.57f), 0.68f, 4.35f),
                    Move(WardenMove.Chain, "Chain Lash", "chain", 2, 1.25f, 2.2f, 7.1f, 2.6f,
                        0.45f, 0.18f, 0.61f, 1.6f, 1, new Vector2(6.65f, 0.95f), 6.1f,
                        "chain", "chain", "chain", "iron_swing", new Color(1f, 0.76f, 0.37f)),
                    Move(WardenMove.Collapse, "Prison Collapse", "collapse", 3, 1.60f, 0f, 40f, 12f,
                        1.04f, 0.22f, 0.90f, 4.6f, 2, new Vector2(3.10f, 4.15f), 7f,
                        "strike", "stones", "crack", "stones", new Color(1f, 0.43f, 0.34f))
                };

                boss.prefab = SaveBoss(boss);
                EditorUtility.SetDirty(boss);
                var chamber = Load<RoomTemplate>(ChamberPath);
                ConfigureChamber(chamber, boss);
                DungeonValidation.ValidateTemplate(chamber);
                AssetDatabase.SaveAssets();
                MakeLab(chamber);
            }
            finally
            {
                if (previous.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(previous);
            }
        }

        private static WardenAttack Move(WardenMove move, string title, string art, int phase, float weight,
            float min, float max, float height, float windup, float active, float recovery, float cooldown, int damage,
            Vector2 area, float speed, string impact, string prepareCue, string releaseCue, string impactCue, Color color,
            float travel = 0f, float arc = 0f)
        {
            var field = Asset<EnemyAttack>(move.ToString());
            field.kind = move switch
            {
                WardenMove.Rupture => EnemyAttackKind.Shockwave,
                WardenMove.Leap => EnemyAttackKind.Dive,
                WardenMove.Collapse => EnemyAttackKind.Rune,
                _ => EnemyAttackKind.Sweep
            };
            field.damage = damage;
            field.knockback = damage == 2 ? 7.75f : 5.5f;
            field.range = max;
            field.anticipation = windup;
            field.active = active;
            field.recovery = recovery;
            field.cooldown = cooldown;
            field.area = area;
            field.speed = speed;
            field.accent = color;
            field.warningSprite = Sprite("field_warning");
            field.impactSprite = Sprite("field_" + impact);
            field.preparationPose = Sprite(art + "_prepare");
            field.executionPose = Sprite(art + "_strike");
            field.projectileSprite = move == WardenMove.Collapse ? Sprite("debris") : null;
            field.prepareCue = Clip(prepareCue);
            field.releaseCue = Clip(releaseCue);
            field.impactCue = Clip(impactCue);
            field.hazard = Load<EnemyHazard>("Assets/_Game/Prefabs/EnemyHazard.prefab");
            EditorUtility.SetDirty(field);
            return new WardenAttack
            {
                move = move, title = title, field = field, phase = phase,
                minDistance = min, maxDistance = max, maxHeight = height, weight = weight, travel = travel, arcHeight = arc
            };
        }

        private static WardenBoss SaveBoss(WardenDefinition boss)
        {
            var node = new GameObject("The Warden");
            try
            {
                var body = node.AddComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Kinematic;
                var collider = node.AddComponent<BoxCollider2D>();
                collider.isTrigger = true;
                collider.size = new Vector2(2.12f, 3.67f);
                collider.offset = new Vector2(0f, 1.89f);
                var health = node.AddComponent<CombatHealth>();
                health.faction = Allegiance.Prison;
                health.maximum = 150;
                health.immunityAfterHit = 0.08f;
                node.AddComponent<Hurtbox>();
                var warden = node.AddComponent<WardenBoss>();
                warden.definition = boss;
                var visual = new GameObject("Armored silhouette");
                visual.transform.SetParent(node.transform, false);
                warden.art = visual.AddComponent<SpriteRenderer>();
                warden.art.sprite = boss.idle;
                warden.art.sharedMaterial = Load<Material>("Assets/_Game/Data/MovementSprites.mat");
                warden.art.sortingOrder = 7;
                warden.music = node.AddComponent<AudioSource>();
                warden.music.playOnAwake = false;
                warden.music.volume = 0.63f;
                warden.music.loop = true;
                return PrefabUtility.SaveAsPrefabAsset(node, PrefabPath).GetComponent<WardenBoss>();
            }
            finally { Object.DestroyImmediate(node); }
        }

        private static void ConfigureChamber(RoomTemplate room, WardenDefinition boss)
        {
            room.title = "The Warden’s Chamber";
            room.size = new Vector2(38f, 13f);
            room.startingPosition = Floor(-7.5f);
            room.sockets = new[]
            {
                Socket(DoorSide.Left, -17.4f, -15.8f), Socket(DoorSide.Right, 17.4f, 15.8f),
                Socket(DoorSide.Up, -12.8f, -11.7f), Socket(DoorSide.Down, 12.8f, 11.7f)
            };
            room.platforms = room.upperRoute = Array.Empty<RoomTemplate.Platform>();
            room.lanterns = new[] { new Vector2(-14.6f, 2.8f), new Vector2(-7.4f, 3.4f), new Vector2(7.4f, 3.4f), new Vector2(14.6f, 2.8f) };
            room.reward = Floor(1.5f);
            room.completionSeal = Floor(10f);
            room.marks = 6;
            room.warden = boss;
            EditorUtility.SetDirty(room);
        }

        private static RoomTemplate.Socket Socket(DoorSide side, float marker, float spawn) =>
            new() { side = side, position = Floor(marker), arrival = Floor(spawn) };
        private static Vector2 Floor(float x) => new(x, 0.055f);

        private static void MakeLab(RoomTemplate chamber)
        {
            var source = EditorSceneManager.OpenScene(DungeonSetup.ScenePath);
            if (!EditorSceneManager.SaveScene(source, LabPath, true)) throw new InvalidOperationException("Could not copy the dungeon scene.");
            var scene = EditorSceneManager.OpenScene(LabPath);
            var run = Object.FindAnyObjectByType<DungeonRun>();
            var lab = run.gameObject.AddComponent<WardenLab>();
            lab.chamber = chamber;
            lab.roomPrefab = run.roomPrefab;
            lab.effects = run.effects;
            lab.player = run.player;
            lab.weapons = new[] { "StraightSword", "Greatsword", "MagicStaff" }
                .Select(item => Load<WeaponDefinition>("Assets/_Game/Data/" + item + ".asset")).ToArray();
            Object.DestroyImmediate(run.GetComponent<DungeonHud>());
            Object.DestroyImmediate(run);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Warden Lab.");
        }

        private static void ImportSprites()
        {
            foreach (string file in Directory.GetFiles(Art, "*.png"))
            {
                string path = file.Replace('\\', '/');
                string name = Path.GetFileNameWithoutExtension(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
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
                if (!name.StartsWith("field_", StringComparison.Ordinal) && !name.StartsWith("cache_", StringComparison.Ordinal) &&
                    name != "chamber" && name != "debris" && name != "warden_gate")
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = new Vector2(0.5f, 6f / 168f);
                }
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        private static T Asset<T>(string title) where T : ScriptableObject
        {
            string path = $"{Data}/{title}.asset";
            var item = AssetDatabase.LoadAssetAtPath<T>(path);
            if (item != null) return item;
            item = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(item, path);
            return item;
        }

        private static Sprite Sprite(string name) => Load<Sprite>(Art + name + ".png");
        private static AudioClip Clip(string name) => Load<AudioClip>(Audio + name + ".wav");
        private static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing " + path);
    }
}
