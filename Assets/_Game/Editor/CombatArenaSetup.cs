using System;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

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
            foreach (var name in new[] {"guard", "sword", "slash", "spark"})
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(Art + name + ".png");
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                if (name == "sword")
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = new Vector2(0.12f, 0.5f);
                }
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/MovementCourse.unity");
            if (!EditorSceneManager.SaveScene(scene, ScenePath, true)) throw new Exception("Could not copy movement scene.");
            scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (var name in new[] {"Terrain","Course markers","Movement course","Course HUD"})
                UnityEngine.Object.DestroyImmediate(GameObject.Find(name));
            var terrain = new GameObject("Guard gallery").transform;
            var material = Load<Material>(Data + "MovementSprites.mat");
            var physics = Load<PhysicsMaterial2D>(Data + "PlayerMovement.physicsMaterial2D");
            void Platform(string name,float left,float right,float y,float depth) =>
                MovementPrototypeSetup.AddPlatform(name,terrain,physics,material,left,right,y,depth);
            Platform("Gallery floor",-12,20,0,2.5f);
            Platform("West wall",-13,-12,13,15);
            Platform("East wall",20,21,13,15);
            Platform("Chain loft",-5,-2,2.55f,0.36f);
            Platform("Observation ledge",2.8f,5.5f,3.65f,0.4f);
            Platform("Watch platform",9,16.6f,2.35f,0.4f);

            var camera = UnityEngine.Object.FindAnyObjectByType<CourseCamera>();
            var serializedCamera = new SerializedObject(camera);
            serializedCamera.FindProperty("maximumCenter").vector2Value = new Vector2(11,5.6f);
            serializedCamera.ApplyModifiedPropertiesWithoutUndo();
            var room = new GameObject("Gallery encounter").AddComponent<CombatRoom>();
            var feedback = room.gameObject.AddComponent<CombatFeedback>();
            feedback.tracker = camera;
            feedback.spark = Load<Sprite>(Art+"spark.png");
            feedback.spriteMaterial = material;
            feedback.swing = Clip("swing");
            feedback.impact = Clip("impact");
            feedback.dash = Clip("dash");
            feedback.pogo = Clip("pogo");
            feedback.GetComponent<AudioSource>().playOnAwake = false;
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerMotor>().gameObject;
            player.transform.position = new Vector3(-9f, 0.05f, 0f);
            var health = AddFighter(player, Allegiance.Player, material);
            var sword = player.AddComponent<PlayerSword>();
            sword.effects = feedback;
            sword.blade = SpriteChild(player,"Straight Sword","sword",material,6);
            sword.weapon = AssetDatabase.LoadAssetAtPath<SwordDefinition>(Data+"StraightSword.asset");
            if (sword.weapon == null)
            {
                sword.weapon = ScriptableObject.CreateInstance<SwordDefinition>();
                AssetDatabase.CreateAsset(sword.weapon, Data+"StraightSword.asset");
            }
            room.player = health;
            room.guards = new[] { new Vector2(-0.2f,0.06f), new Vector2(7.1f,0.06f), new Vector2(12.5f,2.41f) }
                .Select(pos => CreateGuard(pos, health, feedback, material, physics)).ToArray();
            room.gameObject.AddComponent<CombatHud>().room = room;
            if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Could not save arena.");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath,true) }
                .Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)).ToArray();
            AssetDatabase.SaveAssets();
        }

        private static PrisonGuard CreateGuard(Vector2 position, CombatHealth target, CombatFeedback feedback,
            Material material, PhysicsMaterial2D physics)
        {
            var node = new GameObject("Prison Guard");
            node.transform.position = position;
            var body = node.AddComponent<Rigidbody2D>();
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.gravityScale = 3;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var shape = node.AddComponent<CapsuleCollider2D>();
            shape.size = new Vector2(0.9f,1.8f);
            shape.offset = new Vector2(0,0.9f);
            shape.sharedMaterial = physics;
            var health = AddFighter(node,Allegiance.Prison,material);
            health.maximum = 6;
            health.immunityAfterHit = 0.07f;
            var guard = node.AddComponent<PrisonGuard>();
            guard.model = SpriteChild(node,"Jailer","guard",material,3);
            guard.model.transform.localPosition = Vector3.up;
            guard.weapon = SpriteChild(node,"Guard blade","sword",material,4);
            guard.target = target;
            guard.effects = feedback;
            return guard;
        }

        private static CombatHealth AddFighter(GameObject node, Allegiance side, Material material)
        {
            var health = node.AddComponent<CombatHealth>();
            health.faction = side;
            node.AddComponent<Hurtbox>();
            var hitbox = node.AddComponent<MeleeHitbox>();
            hitbox.slash = SpriteChild(node,"Slash","slash",material,8);
            hitbox.slash.enabled = false;
            return health;
        }
        private static SpriteRenderer SpriteChild(GameObject parent,string name,string image,Material material,int order)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent.transform,false);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = Load<Sprite>(Art+image+".png");
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return renderer;
        }
        private static AudioClip Clip(string name) => Load<AudioClip>("Assets/_Game/Audio/Combat/"+name+".wav");
        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing " + path);
    }
}
