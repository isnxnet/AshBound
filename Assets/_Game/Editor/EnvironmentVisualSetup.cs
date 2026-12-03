using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Enemies;
using Ashbound.Player;
using Ashbound.Visuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace Ashbound.Editor
{
    public static class EnvironmentVisualSetup
    {
        private const string EnvArt = "Assets/_Game/Art/Environment/";
        private const string VfxArt = "Assets/_Game/Art/VFX/";
        private const string TilesDir = "Assets/_Game/Data/Tiles/";
        public const string StylePath = "Assets/_Game/Data/PrisonEnvironmentStyle.asset";

        [MenuItem("Ashbound/Visual Pipeline/Configure Environment & Lighting")]
        public static void ConfigureAll()
        {
            AssetDatabase.Refresh();
            VisualPipelineUtility.ConfigureMaterialsAndVolume();
            ImportAllArtFolders();

            var style = BuildEnvironmentStyle();
            UpdatePlayerAnimationClips();
            WireCombatAndBossPrefabs(style);
            WireDungeonRoomPrefab(style);
            ConfigureAllScenes(style);
            AssetDatabase.SaveAssets();
            Debug.Log("Ashbound Environment, Characters, VFX, and URP 2D Lighting configured.");
        }

        private static void ImportAllArtFolders()
        {
            VisualPipelineUtility.ImportPixelArtFolder(EnvArt.TrimEnd('/'), 32, SpriteAlignment.Center);
            VisualPipelineUtility.ImportPixelArtFolder(VfxArt.TrimEnd('/'), 32, SpriteAlignment.Center);
            VisualPipelineUtility.ImportPixelArtFolder("Assets/_Game/Art/Sanctuary", 32, SpriteAlignment.Center);
            VisualPipelineUtility.ImportPixelArtFolder("Assets/_Game/Art/Dungeon", 32, SpriteAlignment.Center);
            VisualPipelineUtility.ImportPixelArtFolder("Assets/_Game/Art/Progression", 32, SpriteAlignment.Center);
            VisualPipelineUtility.ImportPixelArtFolder("Assets/_Game/Art/Movement", 32, SpriteAlignment.Center);
            VisualPipelineUtility.ImportPixelArtFolder("Assets/_Game/Art/Combat", 32, SpriteAlignment.Center);
            VisualPipelineUtility.ImportPixelArtFolder("Assets/_Game/Art/Relics", 32, SpriteAlignment.Center);

            VisualPipelineUtility.ImportPixelArtFolder("Assets/_Game/Art/Weapons", 32, SpriteAlignment.Center, path =>
            {
                string name = Path.GetFileNameWithoutExtension(path);
                if (name == "training_target") return new Vector2(0.5f, 0f);
                if (name is "greatsword" or "staff") return new Vector2(0.18f, 0.5f);
                return null;
            });

            VisualPipelineUtility.ImportPixelArtFolder("Assets/_Game/Art/Enemies", 32, SpriteAlignment.Center, path =>
            {
                string name = Path.GetFileNameWithoutExtension(path);
                return name.Contains('_') ? new Vector2(0.5f, 4f / 80f) : null;
            });

            VisualPipelineUtility.ImportPixelArtFolder("Assets/_Game/Art/Warden", 32, SpriteAlignment.Center, path =>
            {
                string name = Path.GetFileNameWithoutExtension(path);
                if (!name.StartsWith("field_", StringComparison.Ordinal) &&
                    !name.StartsWith("cache_", StringComparison.Ordinal) &&
                    name != "chamber" && name != "debris" && name != "warden_gate")
                    return new Vector2(0.5f, 6f / 168f);
                return null;
            });
        }

        private static void UpdatePlayerAnimationClips()
        {
            SetClipSprites("Assets/_Game/Data/Clips/Player_Idle.anim", 4f,
                "idle", "idle_1", "idle_2", "idle_3");
            SetClipSprites("Assets/_Game/Data/Clips/Player_HeavyAttack.anim", 16f,
                "heavy_prep", "heavy_prep", "heavy_strike", "idle");
            SetClipSprites("Assets/_Game/Data/Clips/Player_Cast.anim", 16f,
                "cast_prep", "cast_release", "idle");
        }

        private static void SetClipSprites(string clipPath, float fps, params string[] frameNames)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null) return;
            var sprites = frameNames
                .Select(n => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Game/Art/Movement/{n}.png"))
                .Where(s => s != null)
                .ToArray();
            if (sprites.Length == 0) return;

            clip.frameRate = fps;
            var keys = new ObjectReferenceKeyframe[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = sprites[i] };

            AnimationUtility.SetObjectReferenceCurve(
                clip,
                EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite"),
                keys);
            EditorUtility.SetDirty(clip);
        }

        private static void WireCombatAndBossPrefabs(PrisonEnvironmentStyle style)
        {
            Material litFlash = Load<Material>("Assets/_Game/Data/SpriteHitFlash.mat");
            Material emissive = style.emissiveSpriteMaterial;

            // Player prefab: LitFlash body + Emissive slash renderer
            EditPrefab("Assets/_Game/Prefabs/AshboundPlayer.prefab", root =>
            {
                var visual = root.GetComponent<MovementVisual>();
                if (visual != null && visual.View != null) visual.View.sharedMaterial = litFlash;
                var hitbox = root.GetComponent<MeleeHitbox>();
                if (hitbox != null && hitbox.slash != null) hitbox.slash.sharedMaterial = emissive;
            });

            // Prison Guard prefab: LitFlash body + Emissive slash renderer
            EditPrefab("Assets/_Game/Prefabs/DungeonGuard.prefab", root =>
            {
                var guard = root.GetComponent<PrisonGuard>();
                if (guard != null && guard.model != null) guard.model.sharedMaterial = litFlash;
                var hitbox = root.GetComponent<MeleeHitbox>();
                if (hitbox != null && hitbox.slash != null) hitbox.slash.sharedMaterial = emissive;
            });

            // 5 Enemy prefabs: LitFlash body
            foreach (string enemy in new[] { "BoneArcher", "IronSentinel", "AshBomber", "HollowBat", "CursedAcolyte" })
            {
                EditPrefab($"Assets/_Game/Prefabs/{enemy}.prefab", root =>
                {
                    var actor = root.GetComponent<EnemyActor>();
                    if (actor != null && actor.model != null) actor.model.sharedMaterial = litFlash;
                });
            }

            // Warden prefab: LitFlash body + ember aura Light2D
            EditPrefab("Assets/_Game/Prefabs/Warden.prefab", root =>
            {
                var boss = root.GetComponent<WardenBoss>();
                if (boss != null && boss.art != null) boss.art.sharedMaterial = litFlash;
                var aura = root.transform.Find("Warden Aura Light");
                if (aura == null)
                {
                    AshboundAtmosphere.CreatePointLight(
                        root.transform,
                        "Warden Aura Light",
                        new Vector2(0f, 2.2f),
                        new Color(1f, 0.56f, 0.28f),
                        1.05f,
                        0.6f,
                        6.2f,
                        0.55f);
                }
            });

            // Emissive projectiles & hazards
            foreach (string proj in new[] { "StaffBolt", "EnemyProjectile", "EnemyHazard", "RelicPickup" })
            {
                EditPrefab($"Assets/_Game/Prefabs/{proj}.prefab", root =>
                {
                    foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                        sr.sharedMaterial = emissive;
                });
            }

            EditPrefab("Assets/_Game/Prefabs/TrainingDummy.prefab", root =>
            {
                var sr = root.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null) sr.sharedMaterial = litFlash;
            });
        }

        private static void EditPrefab(string path, Action<GameObject> edit)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                edit(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static PrisonEnvironmentStyle BuildEnvironmentStyle()
        {
            Directory.CreateDirectory(TilesDir);
            var style = AssetDatabase.LoadAssetAtPath<PrisonEnvironmentStyle>(StylePath);
            if (style == null)
            {
                style = ScriptableObject.CreateInstance<PrisonEnvironmentStyle>();
                AssetDatabase.CreateAsset(style, StylePath);
            }

            style.litTerrainMaterial = Load<Material>("Assets/_Game/Data/MovementSprites.mat");
            style.litSpriteMaterial = Load<Material>("Assets/_Game/Data/MovementSprites.mat");
            style.emissiveSpriteMaterial = Load<Material>(VisualPipelineUtility.EmissiveMatPath);
            style.particleAdditiveMaterial = Load<Material>(VisualPipelineUtility.ParticleAdditiveMatPath);
            style.particleAlphaMaterial = Load<Material>(VisualPipelineUtility.ParticleAlphaMatPath);
            style.volumeProfile = Load<VolumeProfile>(VisualPipelineUtility.VolumeProfilePath);

            style.topTiles = new[]
            {
                MakeTile("tile_top_0"), MakeTile("tile_top_1"), MakeTile("tile_top_2"), MakeTile("tile_top_3")
            };
            style.topLeftTile = MakeTile("tile_top_left");
            style.topRightTile = MakeTile("tile_top_right");
            style.bodyTiles = new[]
            {
                MakeTile("tile_body_0"), MakeTile("tile_body_1"), MakeTile("tile_body_2"),
                MakeTile("tile_body_3"), MakeTile("tile_cracked"), MakeTile("tile_iron")
            };
            style.coreTiles = new[] { MakeTile("tile_core_0"), MakeTile("tile_core_1") };
            style.underTiles = new[] { MakeTile("tile_under_0"), MakeTile("tile_under_1") };
            style.wallLeftTile = MakeTile("tile_wall_left");
            style.wallRightTile = MakeTile("tile_wall_right");
            style.slabSprite = Spr("tile_slab");

            style.parallaxFar = Spr("parallax_far");
            style.parallaxMid = Spr("parallax_mid");

            style.pillarColumn = Spr("pillar_column");
            style.cellDoorBg = Spr("cell_door_bg");
            style.chainLong = Spr("chain_long");
            style.chainShort = Spr("chain_short");
            style.fgChain = Spr("fg_chain");
            style.torchSconce = Spr("torch_sconce");
            style.torchFlames = Enumerable.Range(0, 4).Select(i => Spr($"torch_flame_{i}")).ToArray();
            style.brazier = Spr("brazier");
            style.bannerTattered = Spr("banner_tattered");
            style.bannerWarden = Spr("banner_warden");
            style.rubble = Enumerable.Range(0, 3).Select(i => Spr($"rubble_{i}")).ToArray();

            EditorUtility.SetDirty(style);
            return style;
        }

        private static Tile MakeTile(string spriteName)
        {
            string tilePath = $"{TilesDir}{spriteName}.asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, tilePath);
            }
            tile.sprite = Spr(spriteName);
            tile.color = Color.white;
            tile.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static void WireDungeonRoomPrefab(PrisonEnvironmentStyle style)
        {
            const string prefabPath = "Assets/_Game/Prefabs/DungeonRoom.prefab";
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var view = root.GetComponent<DungeonRoomView>();
                view.environmentStyle = style;
                view.material = style.litSpriteMaterial;
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ConfigureAllScenes(PrisonEnvironmentStyle style)
        {
            string[] scenes =
            {
                "Assets/_Game/Scenes/SanctuaryHall.unity",
                "Assets/_Game/Scenes/DungeonRun.unity",
                "Assets/_Game/Scenes/WardenLab.unity",
                "Assets/_Game/Scenes/EnemyLab.unity",
                "Assets/_Game/Scenes/CombatArena.unity",
                "Assets/_Game/Scenes/MovementCourse.unity"
            };

            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (string scenePath in scenes)
                {
                    if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null) continue;
                    var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    foreach (var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                    {
                        cam.allowHDR = true;
                        cam.allowMSAA = false;
                        cam.allowDynamicResolution = false;
                        var urp = cam.GetComponent<UniversalAdditionalCameraData>();
                        if (urp != null) urp.renderPostProcessing = true;
                    }

                    foreach (var fb in UnityEngine.Object.FindObjectsByType<CombatFeedback>(FindObjectsSortMode.None))
                    {
                        fb.spriteMaterial = style.emissiveSpriteMaterial;
                        EditorUtility.SetDirty(fb);
                    }

                    // Ensure a Global Volume exists in every scene for consistent selective Bloom & Vignette
                    var existingVol = UnityEngine.Object.FindAnyObjectByType<Volume>();
                    if (existingVol == null)
                    {
                        var volGo = new GameObject("Atmosphere Volume");
                        existingVol = volGo.AddComponent<Volume>();
                    }
                    existingVol.isGlobal = true;
                    existingVol.priority = 1f;
                    existingVol.sharedProfile = style.volumeProfile;

                    // Ensure non-Dungeon scenes always have at least a Global Light 2D so Lit sprites remain visible
                    if (!scenePath.EndsWith("DungeonRun.unity", StringComparison.OrdinalIgnoreCase) &&
                        !scenePath.EndsWith("WardenLab.unity", StringComparison.OrdinalIgnoreCase))
                    {
                        bool isSanctuary = scenePath.EndsWith("SanctuaryHall.unity", StringComparison.OrdinalIgnoreCase);
                        AshboundAtmosphere.EnsureGlobalLight(
                            null,
                            isSanctuary ? new Color(0.56f, 0.48f, 0.52f) : new Color(0.45f, 0.49f, 0.62f),
                            isSanctuary ? 0.72f : 0.72f);
                        if (isSanctuary)
                            UpgradeSanctuaryScene(style);
                    }

                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            finally
            {
                if (previous.Length > 0 && previous.All(s => !string.IsNullOrEmpty(s.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(previous);
            }
        }

        private static void UpgradeSanctuaryScene(PrisonEnvironmentStyle style)
        {
            var oldDecor = GameObject.Find("Sanctuary Atmosphere");
            if (oldDecor != null) UnityEngine.Object.DestroyImmediate(oldDecor);

            var decor = new GameObject("Sanctuary Atmosphere").transform;

            // Replace flat tiled floor/walls visually with modular stone Tilemap while keeping exact colliders
            var arch = GameObject.Find("Sanctuary architecture");
            if (arch != null)
            {
                var blocks = new List<ModularTerrainBuilder.BlockRect>
                {
                    new(new Vector2(0f, -1.25f), new Vector2(26f, 2.5f), true, false),
                    new(new Vector2(-13.5f, 5.25f), new Vector2(1f, 15.5f), false, true),
                    new(new Vector2(13.5f, 5.25f), new Vector2(1f, 15.5f), false, true),
                };
                ModularTerrainBuilder.CreateRoomTilemap(decor, style, blocks, 431);

                foreach (var sr in arch.GetComponentsInChildren<SpriteRenderer>())
                {
                    if (sr.gameObject.name == "Candlelit vaults")
                    {
                        sr.sharedMaterial = style.litSpriteMaterial;
                        sr.sortingOrder = -25;
                        continue;
                    }
                    // Hide flat floor/wall sprites now replaced by Tilemap (colliders remain intact!)
                    sr.enabled = false;
                }
            }

            // Warm flickering torches along the Sanctuary arches
            Color warmTorch = new(1f, 0.68f, 0.34f);
            float[] torchXs = { -10.0f, -3.3f, 3.3f, 10.0f };
            for (int i = 0; i < torchXs.Length; i++)
            {
                ModularTerrainBuilder.SpawnTorch(decor, style, new Vector2(torchXs[i], 3.7f), warmTorch, 1.65f, 6.4f, i + 1);
            }

            // Standing Sanctuary braziers flanking the preparation stations
            ModularTerrainBuilder.SpawnBrazier(decor, style, new Vector2(-6.3f, 0f), new Color(1f, 0.62f, 0.28f), 1.85f, 6.8f, 10);
            ModularTerrainBuilder.SpawnBrazier(decor, style, new Vector2(5.1f, 0f), new Color(1f, 0.62f, 0.28f), 1.85f, 6.8f, 11);

            // Subtle hero accent lights on stations (pedestal, rack, gate)
            AshboundAtmosphere.CreatePointLight(decor, "Pedestal Warm Light", new Vector2(-8.3f, 1.8f), new Color(1f, 0.80f, 0.52f), 1.15f, 0.5f, 4.5f, 0.55f);
            AshboundAtmosphere.CreatePointLight(decor, "Gate Amber Light", new Vector2(7.8f, 2.2f), new Color(1f, 0.72f, 0.40f), 1.35f, 0.5f, 5.2f, 0.52f);

            // Gentle Sanctuary banners & pillars
            if (style.bannerTattered != null)
            {
                foreach (float bx in new[] { -6.6f, 0f, 6.6f })
                {
                    var bGo = new GameObject("Sanctuary Banner");
                    bGo.transform.SetParent(decor, false);
                    bGo.transform.localPosition = new Vector3(bx, 4.85f, 0f);
                    var bsr = bGo.AddComponent<SpriteRenderer>();
                    bsr.sprite = style.bannerTattered;
                    bsr.sharedMaterial = style.litSpriteMaterial;
                    bsr.sortingOrder = -12;
                }
            }

            if (style.particleAlphaMaterial != null)
            {
                AshboundAtmosphere.CreateAmbientDustEmitter(
                    decor,
                    new Rect(-12f, 0f, 24f, 10f),
                    new Color(1f, 0.86f, 0.62f, 0.40f),
                    style.particleAlphaMaterial,
                    28);
            }
        }

        private static Sprite Spr(string name) =>
            Load<Sprite>($"{EnvArt}{name}.png");

        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException($"Missing asset at {path}");
    }
}
