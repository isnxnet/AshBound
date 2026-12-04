using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ashbound.Editor
{
    /// <summary>
    /// Shared Editor automation for point-filtered pixel art, normal/emission secondary textures,
    /// lit URP 2D materials, and selective HDR Bloom post-processing.
    /// </summary>
    public static class VisualPipelineUtility
    {
        public const string DataRoot = "Assets/_Game/Data/";
        public const string ArtRoot = "Assets/_Game/Art/";
        public const string LitShaderName = "Ashbound/URP/SpriteLitFlash";
        public const string EmissiveUnlitShaderName = "Ashbound/URP/SpriteEmissiveUnlit";
        public const string ScrollingFogShaderName = "Ashbound/URP/ScrollingFog2D";
        public const string LightShaftShaderName = "Ashbound/URP/LightShaft2D";
        public const string VolumeProfilePath = DataRoot + "AshboundVolumeProfile.asset";
        public const string EmissiveMatPath = DataRoot + "SpriteEmissiveUnlit.mat";
        public const string ParticleAdditiveMatPath = DataRoot + "PixelParticleAdditive.mat";
        public const string ParticleAlphaMatPath = DataRoot + "PixelParticleAlpha.mat";
        public const string FogMatPath = DataRoot + "ScrollingFog2D.mat";
        public const string LightShaftMatPath = DataRoot + "LightShaft2D.mat";

        [MenuItem("Ashbound/Visual Pipeline/Open Visual Benchmark")]
        private static void OpenVisualBenchmark()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene("Assets/_Game/Scenes/VisualBenchmark.unity");
        }

        [MenuItem("Ashbound/Visual Pipeline/Configure Materials and Volume")]
        public static void ConfigureMaterialsAndVolume()
        {
            Shader litShader = Shader.Find(LitShaderName)
                ?? throw new InvalidOperationException($"Missing shader {LitShaderName}");
            Shader emissiveShader = Shader.Find(EmissiveUnlitShaderName)
                ?? throw new InvalidOperationException($"Missing shader {EmissiveUnlitShaderName}");
            Shader fogShader = Shader.Find(ScrollingFogShaderName)
                ?? throw new InvalidOperationException($"Missing shader {ScrollingFogShaderName}");
            Shader shaftShader = Shader.Find(LightShaftShaderName)
                ?? throw new InvalidOperationException($"Missing shader {LightShaftShaderName}");

            EnsureMaterial(DataRoot + "MovementSprites.mat", litShader, mat =>
            {
                mat.SetColor("_EmissionColor", new Color(1.75f, 1.45f, 1.15f, 1f));
                mat.SetFloat("_EmissionStrength", 1.25f);
                mat.SetFloat("_FlashAmount", 0f);
            });

            EnsureMaterial(DataRoot + "SpriteHitFlash.mat", litShader, mat =>
            {
                mat.SetColor("_EmissionColor", new Color(1.85f, 1.45f, 1.1f, 1f));
                mat.SetFloat("_EmissionStrength", 1.3f);
                mat.SetColor("_FlashColor", new Color(1f, 0.97f, 0.9f, 1f));
                mat.SetFloat("_FlashAmount", 0f);
            });

            EnsureMaterial(EmissiveMatPath, emissiveShader, mat =>
            {
                mat.SetColor("_Color", Color.white);
                mat.SetFloat("_EmissionBoost", 1.55f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            });

            EnsureMaterial(ParticleAdditiveMatPath, emissiveShader, mat =>
            {
                mat.SetColor("_Color", Color.white);
                mat.SetFloat("_EmissionBoost", 1.85f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.One);
                Texture2D px = LoadOrNull<Texture2D>(ArtRoot + "VFX/pixel_particle.png");
                if (px != null) mat.SetTexture("_MainTex", px);
            });

            EnsureMaterial(ParticleAlphaMatPath, emissiveShader, mat =>
            {
                mat.SetColor("_Color", Color.white);
                mat.SetFloat("_EmissionBoost", 1.1f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                Texture2D px = LoadOrNull<Texture2D>(ArtRoot + "VFX/pixel_particle.png");
                if (px != null) mat.SetTexture("_MainTex", px);
            });

            EnsureMaterial(FogMatPath, fogShader, mat =>
            {
                mat.SetColor("_Color", Color.white);
                mat.SetVector("_ScrollSpeed", new Vector4(0.042f, 0f, 0f, 0f));
                mat.SetFloat("_WaveSpeed", 0.85f);
                mat.SetFloat("_WaveAmp", 0.025f);
            });

            EnsureMaterial(LightShaftMatPath, shaftShader, mat =>
            {
                mat.SetColor("_Color", Color.white);
                mat.SetFloat("_StreakSpeed", 0.24f);
                mat.SetFloat("_PulseSpeed", 0.72f);
            });

            EnsureVolumeProfile();
            AssetDatabase.SaveAssets();
        }

        public static VolumeProfile EnsureVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.TryGet<Bloom>(out var bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(1.02f);
            bloom.intensity.Override(0.42f);
            bloom.scatter.Override(0.55f);
            bloom.highQualityFiltering.Override(false);
            bloom.clamp.Override(6.0f);

            if (!profile.TryGet<Vignette>(out var vignette))
                vignette = profile.Add<Vignette>(true);
            vignette.active = true;
            vignette.color.Override(new Color(0.045f, 0.04f, 0.075f, 1f));
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.45f);

            if (!profile.TryGet<Tonemapping>(out var tonemapping))
                tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.active = true;
            tonemapping.mode.Override(TonemappingMode.Neutral);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        public static void ImportPixelArtFolder(
            string folder,
            int ppu = 32,
            SpriteAlignment pivotAlignment = SpriteAlignment.Center,
            Func<string, Vector2?> customPivotResolver = null)
        {
            if (!Directory.Exists(folder)) return;
            string[] files = Directory.GetFiles(folder, "*.png", SearchOption.AllDirectories);

            // Pass 1: import normal maps and emission maps first so secondary texture references resolve cleanly.
            foreach (string raw in files)
            {
                string path = raw.Replace('\\', '/');
                if (path.EndsWith("_n.png", StringComparison.OrdinalIgnoreCase))
                    ConfigureNormalMap(path);
                else if (path.EndsWith("_e.png", StringComparison.OrdinalIgnoreCase))
                    ConfigureAuxTexture(path);
            }

            // Pass 2: import diffuse sprites and bind matching _n.png / _e.png secondary textures.
            foreach (string raw in files)
            {
                string path = raw.Replace('\\', '/');
                if (path.EndsWith("_n.png", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith("_e.png", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith("_sheet.png", StringComparison.OrdinalIgnoreCase))
                    continue;

                Vector2? customPivot = customPivotResolver?.Invoke(path);
                ConfigureSprite(path, ppu, pivotAlignment, customPivot);
            }
        }

        public static void ConfigureNormalMap(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.NormalMap;
            importer.convertToNormalmap = false;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        public static void ConfigureAuxTexture(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        public static void ConfigureSprite(string assetPath, int ppu = 32, SpriteAlignment alignment = SpriteAlignment.Center, Vector2? customPivot = null)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            string lowerPath = assetPath.ToLowerInvariant();
            importer.wrapMode = lowerPath.Contains("fog_") || lowerPath.Contains("parallax_") || lowerPath.Contains("beam_horizontal") || lowerPath.Contains("tile_slab")
                ? TextureWrapMode.Repeat
                : TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)alignment;
            if (customPivot.HasValue)
            {
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = customPivot.Value;
            }
            importer.SetTextureSettings(settings);

            string baseNoExt = assetPath.Substring(0, assetPath.Length - 4);
            var secondary = new List<SecondarySpriteTexture>();
            Texture2D norm = AssetDatabase.LoadAssetAtPath<Texture2D>(baseNoExt + "_n.png");
            if (norm != null)
                secondary.Add(new SecondarySpriteTexture { name = "_NormalMap", texture = norm });
            Texture2D emis = AssetDatabase.LoadAssetAtPath<Texture2D>(baseNoExt + "_e.png");
            if (emis != null)
                secondary.Add(new SecondarySpriteTexture { name = "_EmissionMap", texture = emis });
            importer.secondarySpriteTextures = secondary.ToArray();

            importer.SaveAndReimport();
        }

        private static Material EnsureMaterial(string path, Shader shader, Action<Material> configure)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            configure?.Invoke(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static T LoadOrNull<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path);
    }
}
