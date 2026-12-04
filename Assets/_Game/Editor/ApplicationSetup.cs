using System;
using System.Linq;
using Ashbound.Dungeon;
using Ashbound.Sanctuary;
using Ashbound.UI;
using Ashbound.Visuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Ashbound.Editor
{
    public static class ApplicationSetup
    {
        public const string TitlePath = "Assets/_Game/Scenes/MainMenu.unity";
        private const string Art = "Assets/_Game/Art/";
        private const string CatalogPath = "Assets/_Game/Data/ApplicationCatalog.asset";

        [MenuItem("Ashbound/Application/Configure Title and Visual Refinement")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var style = AssetDatabase.LoadAssetAtPath<PrisonEnvironmentStyle>(EnvironmentVisualSetup.StylePath);
                if (style == null) throw new InvalidOperationException("Forgotten Prison environment style is missing.");
                ConfigureArt(style);
                var hallScene = EditorSceneManager.OpenScene(SanctuarySetup.ScenePath);
                var hall = Object.FindAnyObjectByType<SanctuaryHall>();
                var catalog = Asset<ApplicationCatalog>(CatalogPath);
                catalog.characters = hall.characters;
                catalog.starters = hall.weapons;
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);

                var oldFog = GameObject.Find("Sanctuary Vault Mist");
                if (oldFog != null) oldFog.SetActive(false);
                var existing = GameObject.Find("Sanctuary recess haze");
                if (existing == null)
                {
                    var atmosphere = new GameObject("Sanctuary recess haze").transform;
                    MistVeil.Place(atmosphere, style, new Vector2(-5, 2.1f), new Vector2(16, 3.3f),
                        new Color(.56f, .63f, .78f, .30f), 237);
                    MistVeil.Place(atmosphere, style, new Vector2(6.3f, 4.1f), new Vector2(13, 3.2f),
                        new Color(.57f, .65f, .82f, .24f), 441);
                    EditorSceneManager.MarkSceneDirty(hallScene);
                }
                if (hallScene.isDirty) EditorSceneManager.SaveScene(hallScene);

                EditorSceneManager.OpenScene(DungeonSetup.ScenePath);
                var run = Object.FindAnyObjectByType<DungeonRun>();
                catalog = Asset<ApplicationCatalog>(CatalogPath);
                catalog.world = run.initialWorld;
                catalog.relics = run.relicCatalog;
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();

                var menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var camera = new GameObject("Title Camera").AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.021f, .021f, .044f);
                camera.orthographic = true;
                camera.gameObject.AddComponent<AudioListener>();
                var screen = new GameObject("Ashbound title").AddComponent<TitleScreen>();
                catalog = Asset<ApplicationCatalog>(CatalogPath);
                style = AssetDatabase.LoadAssetAtPath<PrisonEnvironmentStyle>(EnvironmentVisualSetup.StylePath);
                screen.catalog = catalog;
                screen.cavern = style.parallaxFar;
                screen.arches = style.parallaxLayers.Length > 1 ? style.parallaxLayers[1] : style.parallaxMid;
                screen.masonry = style.parallaxMid;
                screen.hero = catalog.characters[0].portrait;
                screen.chain = style.chainLong;
                screen.ledge = style.slabSprite;
                screen.sconce = style.torchSconce;
                screen.flames = style.torchFlames;
                if (!EditorSceneManager.SaveScene(menuScene, TitlePath))
                    throw new InvalidOperationException("MainMenu could not be saved.");
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(TitlePath, true) }.Concat(
                    EditorBuildSettings.scenes.Where(scene => scene.path != TitlePath)).ToArray();
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (previous.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(previous);
            }
        }

        [MenuItem("Ashbound/Application/Build Milestone 10 for Windows")]
        public static void BuildWindows() => MovementPrototypeSetup.BuildScenes(
            new[] { TitlePath, SanctuarySetup.ScenePath, DungeonSetup.ScenePath }, "Builds/Milestone10/Ashbound.exe");

        [MenuItem("Ashbound/Application/Build Milestone 11 Windows Developer")]
        public static void BuildDeveloperWindows() => MovementPrototypeSetup.BuildScenes(
            new[] { TitlePath, SanctuarySetup.ScenePath, DungeonSetup.ScenePath }, "Builds/Milestone11/Developer/Ashbound.exe",
            BuildOptions.None, new[] { "ASHBOUND_DEVELOPER" });

        [MenuItem("Ashbound/Application/Build Milestone 11 Windows Release")]
        public static void BuildReleaseWindows() => MovementPrototypeSetup.BuildScenes(
            new[] { TitlePath, SanctuarySetup.ScenePath, DungeonSetup.ScenePath }, "Builds/Milestone11/Release/Ashbound.exe");

        private static void ConfigureArt(PrisonEnvironmentStyle style)
        {
            style.merchantCounter = ImportSprite("Progression/trader_counter");
            style.mistVeil = ImportSprite("Environment/mist_veil", FilterMode.Bilinear);
            style.impactShard = ImportSprite("Environment/impact_shard");
            style.normalMappedTorch = ConfigureTorchPrefab();
            var texture = ImportSprite("Environment/atmospheric_motes").texture;

            style.mistMaterial = GetMaterial("Recess Haze", Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
            style.moteMaterial = GetMaterial("Atmospheric Motes", style.particleAlphaMaterial.shader);
            style.moteMaterial.CopyPropertiesFromMaterial(style.particleAlphaMaterial);
            style.moteMaterial.SetTexture("_MainTex", texture);
            if (style.moteMaterial.HasProperty("_BaseMap")) style.moteMaterial.SetTexture("_BaseMap", texture);
            EditorUtility.SetDirty(style.moteMaterial);
            if (style.volumeProfile != null && style.volumeProfile.TryGet<Bloom>(out var bloom))
            {
                bloom.threshold.Override(1.2f);
                bloom.intensity.Override(.24f);
                bloom.scatter.Override(.42f);
                EditorUtility.SetDirty(style.volumeProfile);
            }
            EditorUtility.SetDirty(style);
        }

        private static Light2D ConfigureTorchPrefab()
        {
            const string path = "Assets/_Game/Prefabs/Normal Mapped Torch Light.prefab";
            var node = new GameObject("Normal Mapped Torch Light");
            var light = node.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            var settings = new SerializedObject(light);
            settings.FindProperty("m_NormalMapQuality").enumValueIndex = (int)Light2D.NormalMapQuality.Fast;
            settings.FindProperty("m_NormalMapDistance").floatValue = 1.4f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            var saved = PrefabUtility.SaveAsPrefabAsset(node, path);
            Object.DestroyImmediate(node);
            return saved.GetComponent<Light2D>();
        }

        private static Sprite ImportSprite(string path, FilterMode filter = FilterMode.Point)
        {
            string file = Art + path + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(file);
            if (importer == null) throw new InvalidOperationException($"Run Tools/refine_visual_art.py to create {file}.");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = filter;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            string normalPath = Art + path + "_n.png";
            if (AssetImporter.GetAtPath(normalPath) is TextureImporter normal)
            {
                normal.textureType = TextureImporterType.NormalMap;
                normal.mipmapEnabled = false;
                normal.filterMode = FilterMode.Point;
                normal.SaveAndReimport();
                importer.secondarySpriteTextures = new[]
                {
                    new SecondarySpriteTexture { name = "_NormalMap", texture = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath) }
                };
            }
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(file);
        }

        private static Material GetMaterial(string name, Shader shader)
        {
            string path = $"Assets/_Game/Art/Environment/{name}.mat";
            var asset = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (asset != null) return asset;
            asset = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static T Asset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
