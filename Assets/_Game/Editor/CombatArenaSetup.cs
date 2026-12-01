using System;
using System.IO;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ashbound.Editor
{
    public static class CombatArenaSetup
    {
        public const string ScenePath = "Assets/_Game/Scenes/CombatArena.unity";
        private const string Art = "Assets/_Game/Art/Combat/";
        private const string Data = "Assets/_Game/Data/";

        [MenuItem("Ashbound/Build Windows Combat Prototype")]
        public static void BuildWindows() => MovementPrototypeSetup.BuildScene(ScenePath, "Builds/Combat/Ashbound.exe");

        [MenuItem("Ashbound/Regenerate Combat Arena")]
        public static void Generate()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            ImportCombatSprites();
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/MovementCourse.unity");
            if (!EditorSceneManager.SaveScene(scene, ScenePath, true))
                throw new Exception("Could not copy movement scene.");

            scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (var name in new[] { "Terrain", "Course markers", "Movement course", "Course HUD" })
            {
                var go = GameObject.Find(name);
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
            }

            var terrain = new GameObject("Guard gallery").transform;
            var material = Load<Material>(Data + "MovementSprites.mat");
            var hitFlashMaterial = MovementPrototypeSetup.EnsureHitFlashMaterial(material);
            var physics = Load<PhysicsMaterial2D>(Data + "PlayerMovement.physicsMaterial2D");

            void Platform(string name, float left, float right, float y, float depth) =>
                MovementPrototypeSetup.AddPlatform(name, terrain, physics, material, left, right, y, depth);

            Platform("Gallery floor", -12, 20, 0, 2.5f);
            Platform("West wall", -13, -12, 13, 15);
            Platform("East wall", 20, 21, 13, 15);
            Platform("Chain loft", -5, -2, 2.55f, 0.36f);
            Platform("Observation ledge", 2.8f, 5.5f, 3.65f, 0.4f);
            Platform("Watch platform", 9, 16.6f, 2.35f, 0.4f);

            var camera = UnityEngine.Object.FindAnyObjectByType<CourseCamera>();
            var rawCam = camera.GetComponent<Camera>();
            rawCam.allowHDR = false;
            rawCam.allowMSAA = false;
            rawCam.allowDynamicResolution = false;
            if (camera.TryGetComponent<PixelPerfectCamera>(out var pp))
            {
                pp.assetsPPU = 32;
                pp.refResolutionX = 640;
                pp.refResolutionY = 360;
                pp.cropFrame = PixelPerfectCamera.CropFrame.StretchFill;
                pp.gridSnapping = PixelPerfectCamera.GridSnapping.PixelSnapping;
            }
            var serializedCamera = new SerializedObject(camera);
            serializedCamera.FindProperty("maximumCenter").vector2Value = new Vector2(11f, 5.6f);
            serializedCamera.FindProperty("pixelsPerUnit").intValue = 0;
            serializedCamera.ApplyModifiedPropertiesWithoutUndo();

            var room = new GameObject("Gallery encounter").AddComponent<CombatRoom>();
            var feedback = room.gameObject.AddComponent<CombatFeedback>();
            feedback.tracker = camera;
            feedback.spark = Load<Sprite>(Art + "spark.png");
            feedback.hitCross = Load<Sprite>(Art + "hit_cross.png");
            feedback.spriteMaterial = material;
            feedback.swing = Clip("swing");
            feedback.swingAlt = Clip("swing_alt");
            feedback.impact = Clip("impact");
            feedback.impactAlt = Clip("impact_alt");
            feedback.killImpact = Clip("kill_impact");
            feedback.dash = Clip("dash");
            feedback.pogo = Clip("pogo");
            feedback.guardTelegraph = Clip("guard_telegraph");
            feedback.guardSwing = Clip("guard_swing");
            feedback.guardDeath = Clip("guard_death");
            feedback.playerHurt = Clip("player_hurt");
            feedback.GetComponent<AudioSource>().playOnAwake = false;

            var player = UnityEngine.Object.FindAnyObjectByType<PlayerMotor>().gameObject;
            player.transform.position = new Vector3(-9f, 0.05f, 0f);
            var playerVisual = player.GetComponent<MovementVisual>();
            if (playerVisual != null && playerVisual.View != null)
                playerVisual.View.sharedMaterial = hitFlashMaterial;

            var health = AddFighter(player, Allegiance.Player, material);
            var playerHitbox = player.GetComponent<MeleeHitbox>();
            playerHitbox.horizontalSlashFrames = Enumerable.Range(0, 4).Select(i => Load<Sprite>($"{Art}slash_horiz_{i}.png")).ToArray();
            playerHitbox.domeSlashFrames = Enumerable.Range(0, 4).Select(i => Load<Sprite>($"{Art}slash_dome_{i}.png")).ToArray();

            var sword = player.AddComponent<PlayerSword>();
            sword.effects = feedback;
            sword.blade = SpriteChild(player, "Straight Sword", "sword", material, 6);
            sword.blade.enabled = false;
            sword.weapon = AssetDatabase.LoadAssetAtPath<SwordDefinition>(Data + "StraightSword.asset");
            if (sword.weapon == null)
            {
                sword.weapon = ScriptableObject.CreateInstance<SwordDefinition>();
                AssetDatabase.CreateAsset(sword.weapon, Data + "StraightSword.asset");
            }

            room.player = health;
            var guardSpawns = new[]
            {
                (pos: new Vector2(-0.2f, 0.06f), speedScale: 1.00f, antOffset: 0.00f, prefOffset: -0.05f, patrolDir: -1),
                (pos: new Vector2(7.1f, 0.06f), speedScale: 1.08f, antOffset: -0.03f, prefOffset: -0.10f, patrolDir: 1),
                (pos: new Vector2(12.5f, 2.41f), speedScale: 0.94f, antOffset: 0.03f, prefOffset: -0.15f, patrolDir: -1),
            };
            room.guards = guardSpawns
                .Select((g, i) => CreateGuard($"Prison Guard {i + 1}", g.pos, health, feedback, material, hitFlashMaterial, physics,
                    g.speedScale, g.antOffset, g.prefOffset, g.patrolDir))
                .ToArray();

            room.gameObject.AddComponent<CombatHud>().room = room;

            QualitySettings.antiAliasing = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;

            if (!EditorSceneManager.SaveScene(scene))
                throw new Exception("Could not save arena.");

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
                .Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)).ToArray();
            AssetDatabase.SaveAssets();
        }

        private static void ImportCombatSprites()
        {
            foreach (string path in Directory.GetFiles(Art, "*.png"))
            {
                string assetPath = path.Replace('\\', '/');
                var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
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
                if (Path.GetFileNameWithoutExtension(assetPath) == "sword")
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = new Vector2(0.12f, 0.5f);
                }
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        private static PrisonGuard CreateGuard(
            string name,
            Vector2 position,
            CombatHealth target,
            CombatFeedback feedback,
            Material material,
            Material hitFlashMaterial,
            PhysicsMaterial2D physics,
            float speedScale,
            float antOffset,
            float prefOffset,
            int patrolDir)
        {
            var node = new GameObject(name);
            node.transform.position = position;
            var body = node.AddComponent<Rigidbody2D>();
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.gravityScale = 3f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var shape = node.AddComponent<CapsuleCollider2D>();
            shape.size = new Vector2(0.9f, 1.8f);
            shape.offset = new Vector2(0f, 0.9f);
            shape.sharedMaterial = physics;

            var health = AddFighter(node, Allegiance.Prison, material);
            health.maximum = 6;
            health.immunityAfterHit = 0.06f;
            node.GetComponent<MeleeHitbox>().originHeight = 0.95f;

            var guard = node.AddComponent<PrisonGuard>();
            guard.model = SpriteChild(node, "Jailer", "guard", hitFlashMaterial, 3);
            guard.model.transform.localPosition = Vector3.up;
            guard.weapon = SpriteChild(node, "Guard blade", "sword", material, 4);
            guard.weapon.enabled = false;
            guard.target = target;
            guard.effects = feedback;

            guard.idleSprite = Load<Sprite>(Art + "guard.png");
            guard.walkSprites = Enumerable.Range(0, 4).Select(i => Load<Sprite>($"{Art}guard_walk_{i}.png")).ToArray();
            guard.telegraphSprite = Load<Sprite>(Art + "guard_telegraph.png");
            guard.attackSprite = Load<Sprite>(Art + "guard_attack.png");
            guard.recoverSprite = Load<Sprite>(Art + "guard_recover.png");
            guard.hurtSprite = Load<Sprite>(Art + "guard_hurt.png");
            guard.deathSprites = Enumerable.Range(0, 2).Select(i => Load<Sprite>($"{Art}guard_death_{i}.png")).ToArray();
            guard.guardSlashSprites = Enumerable.Range(0, 3).Select(i => Load<Sprite>($"{Art}guard_slash_{i}.png")).ToArray();
            guard.ConfigureVariation(speedScale, antOffset, prefOffset, patrolDir);

            return guard;
        }

        private static CombatHealth AddFighter(GameObject node, Allegiance side, Material material)
        {
            var health = node.AddComponent<CombatHealth>();
            health.faction = side;
            node.AddComponent<Hurtbox>();
            var hitbox = node.AddComponent<MeleeHitbox>();
            hitbox.slash = SpriteChild(node, "Slash", "slash", material, 8);
            hitbox.slash.enabled = false;
            return health;
        }

        private static SpriteRenderer SpriteChild(GameObject parent, string name, string image, Material material, int order)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = Load<Sprite>(Art + image + ".png");
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return renderer;
        }

        private static AudioClip Clip(string name) => Load<AudioClip>("Assets/_Game/Audio/Combat/" + name + ".wav");

        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing " + path);
    }
}
