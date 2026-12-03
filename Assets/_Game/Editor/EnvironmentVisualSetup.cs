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
            SetClipSprites("Assets/_Game/Data/Clips/Player_Idle.anim", 6f, true,
                "idle", "idle_1", "idle_2", "idle_3", "idle_4", "idle_5");
            SetClipSprites("Assets/_Game/Data/Clips/Player_Run.anim", 15f, true,
                "run_0", "run_1", "run_2", "run_3", "run_4", "run_5", "run_6", "run_7");
            SetClipSprites("Assets/_Game/Data/Clips/Player_Rise.anim", 10f, true,
                "rise", "rise_1");
            SetClipSprites("Assets/_Game/Data/Clips/Player_Fall.anim", 10f, true,
                "fall", "fall_1");
            SetClipSprites("Assets/_Game/Data/Clips/Player_Land.anim", 18f, false,
                "land", "land_1");
            SetClipSprites("Assets/_Game/Data/Clips/Player_Dash.anim", 24f, false,
                "dash", "dash_1", "dash_2");
            SetClipSprites("Assets/_Game/Data/Clips/Player_AttackHoriz1.anim", 22f, false,
                "attack_horiz_0", "attack_horiz_0_1", "attack_horiz_0_2");
            SetClipSprites("Assets/_Game/Data/Clips/Player_AttackHoriz2.anim", 22f, false,
                "attack_horiz_1", "attack_horiz_1_1", "attack_horiz_1_2");
            SetClipSprites("Assets/_Game/Data/Clips/Player_AttackUp.anim", 22f, false,
                "attack_up", "attack_up_1", "attack_up_2");
            SetClipSprites("Assets/_Game/Data/Clips/Player_AttackDown.anim", 22f, false,
                "attack_down", "attack_down_1", "attack_down_2");
            SetClipSprites("Assets/_Game/Data/Clips/Player_HeavyAttack.anim", 18f, false,
                "heavy_prep", "heavy_prep_1", "heavy_strike", "heavy_strike_1", "heavy_recover");
            SetClipSprites("Assets/_Game/Data/Clips/Player_Cast.anim", 18f, false,
                "cast_prep", "cast_prep_1", "cast_release", "cast_recover");
            SetClipSprites("Assets/_Game/Data/Clips/Player_Hurt.anim", 12f, false,
                "hurt");
            SetClipSprites("Assets/_Game/Data/Clips/Player_Death.anim", 8f, false,
                "death_0", "death_1");
        }

        private static void SetClipSprites(string clipPath, float fps, bool loop, params string[] frameNames)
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
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
        }

        private static void WireCombatAndBossPrefabs(PrisonEnvironmentStyle style)
        {
            Material litFlash = Load<Material>("Assets/_Game/Data/SpriteHitFlash.mat");
            Material emissive = style.emissiveSpriteMaterial;
            Sprite pxSprite = Load<Sprite>("Assets/_Game/Art/VFX/pixel_particle.png");

            // Player prefab: LitFlash body + Emissive slash + Contact Shadow + Motion VFX + Combat VFX hooks
            EditPrefab("Assets/_Game/Prefabs/AshboundPlayer.prefab", root =>
            {
                var visual = root.GetComponent<MovementVisual>();
                if (visual != null && visual.View != null) visual.View.sharedMaterial = litFlash;
                var hitbox = root.GetComponent<MeleeHitbox>();
                if (hitbox != null && hitbox.slash != null) hitbox.slash.sharedMaterial = emissive;

                var shadow = root.GetComponent<ContactShadow>() ?? root.AddComponent<ContactShadow>();
                shadow.Configure(style.contactShadow, null, 0.96f, 0.62f, -1);

                var motion = root.GetComponent<PlayerMotionVfx>() ?? root.AddComponent<PlayerMotionVfx>();
                motion.Configure(pxSprite, emissive);

                var hooks = root.GetComponent<CombatVfxHooks>() ?? root.AddComponent<CombatVfxHooks>();
                hooks.Configure(style);
            });

            // Prison Guard prefab: LitFlash body + Emissive slash renderer + Contact Shadow
            EditPrefab("Assets/_Game/Prefabs/DungeonGuard.prefab", root =>
            {
                var guard = root.GetComponent<PrisonGuard>();
                if (guard != null && guard.model != null) guard.model.sharedMaterial = litFlash;
                var hitbox = root.GetComponent<MeleeHitbox>();
                if (hitbox != null && hitbox.slash != null) hitbox.slash.sharedMaterial = emissive;
                var shadow = root.GetComponent<ContactShadow>() ?? root.AddComponent<ContactShadow>();
                shadow.Configure(style.contactShadow, null, 1.05f, 0.58f, -1);
            });

            // 5 Enemy prefabs: LitFlash body + Contact Shadow
            foreach ((string enemy, float width, float alpha) in new[]
            {
                ("BoneArcher", 0.92f, 0.55f),
                ("IronSentinel", 1.38f, 0.64f),
                ("AshBomber", 0.95f, 0.55f),
                ("HollowBat", 0.72f, 0.34f),
                ("CursedAcolyte", 0.98f, 0.55f),
            })
            {
                EditPrefab($"Assets/_Game/Prefabs/{enemy}.prefab", root =>
                {
                    var actor = root.GetComponent<EnemyActor>();
                    if (actor != null && actor.model != null) actor.model.sharedMaterial = litFlash;
                    var shadow = root.GetComponent<ContactShadow>() ?? root.AddComponent<ContactShadow>();
                    shadow.Configure(style.contactShadow, null, width, alpha, -1);
                });
            }

            // Warden prefab: LitFlash body + ember aura Light2D + Contact Shadow + WardenVfxDriver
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
                var shadow = root.GetComponent<ContactShadow>() ?? root.AddComponent<ContactShadow>();
                shadow.Configure(style.contactShadow, null, 2.6f, 0.64f, -1);
                if (root.GetComponent<WardenVfxDriver>() == null) root.AddComponent<WardenVfxDriver>();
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
            style.fogMaterial = Load<Material>(VisualPipelineUtility.FogMatPath);
            style.lightShaftMaterial = Load<Material>(VisualPipelineUtility.LightShaftMatPath);
            style.volumeProfile = Load<VolumeProfile>(VisualPipelineUtility.VolumeProfilePath);

            const string QualityPath = "Assets/_Game/Data/VisualQualitySettings.asset";
            var quality = AssetDatabase.LoadAssetAtPath<VisualQualitySettings>(QualityPath);
            if (quality == null)
            {
                quality = ScriptableObject.CreateInstance<VisualQualitySettings>();
                AssetDatabase.CreateAsset(quality, QualityPath);
            }
            style.qualitySettings = quality;
            VisualQualitySettings.RegisterActive(quality);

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
            style.parallaxLayers = new[]
            {
                Spr("parallax_far_cavern"),
                Spr("parallax_distant_arches"),
                Spr("parallax_near_beams"),
                Spr("fg_pillar_edge"),
            };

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

            style.contactShadow = OptSpr("Assets/_Game/Art/VFX/contact_shadow.png");
            style.lightShaftSprite = OptSpr("Assets/_Game/Art/VFX/light_shaft.png");
            style.fogStripSprite = OptSpr("Assets/_Game/Art/VFX/fog_strip.png");
            style.fogWispSprite = OptSpr("Assets/_Game/Art/VFX/fog_wisp.png");
            style.heavyChains = new[]
            {
                OptSpr($"{EnvArt}chain_thick_0.png"), OptSpr($"{EnvArt}chain_thick_1.png"),
                OptSpr($"{EnvArt}chain_broken_0.png"), OptSpr($"{EnvArt}chain_broken_1.png"),
                OptSpr($"{EnvArt}chain_diag_l.png"), OptSpr($"{EnvArt}chain_diag_r.png"),
            };
            style.hangingProps = new[]
            {
                OptSpr($"{EnvArt}hanging_cage_0.png"), OptSpr($"{EnvArt}hanging_cage_1.png"),
                OptSpr($"{EnvArt}hanging_lantern_0.png"), OptSpr($"{EnvArt}hanging_lantern_1.png"),
            };
            style.wallStructures = new[]
            {
                OptSpr($"{EnvArt}pillar_thick.png"), OptSpr($"{EnvArt}pillar_broken.png"),
                OptSpr($"{EnvArt}iron_pole.png"), OptSpr($"{EnvArt}beam_horizontal.png"),
                OptSpr($"{EnvArt}beam_brace.png"), OptSpr($"{EnvArt}arch_broken.png"),
                OptSpr($"{EnvArt}arch_vault_rib.png"), OptSpr($"{EnvArt}catwalk_bg.png"),
                OptSpr($"{EnvArt}fg_pillar_edge.png"),
            };
            style.wallDecals = new[]
            {
                OptSpr($"{EnvArt}cell_bars_dense.png"),
                OptSpr($"{EnvArt}wall_relief_0.png"), OptSpr($"{EnvArt}wall_relief_1.png"),
                OptSpr($"{EnvArt}wall_shackle_0.png"), OptSpr($"{EnvArt}wall_shackle_1.png"),
                OptSpr($"{EnvArt}wall_crack_0.png"), OptSpr($"{EnvArt}wall_crack_1.png"), OptSpr($"{EnvArt}wall_crack_2.png"),
                OptSpr($"{EnvArt}water_stain_0.png"), OptSpr($"{EnvArt}water_stain_1.png"),
                OptSpr($"{EnvArt}moss_cluster_0.png"), OptSpr($"{EnvArt}moss_cluster_1.png"),
            };
            style.clutterProps = new[]
            {
                OptSpr($"{EnvArt}crate_0.png"), OptSpr($"{EnvArt}crate_1.png"),
                OptSpr($"{EnvArt}barrel_0.png"), OptSpr($"{EnvArt}barrel_1.png"),
                OptSpr($"{EnvArt}debris_wood.png"), OptSpr($"{EnvArt}bones_skull.png"),
                OptSpr($"{EnvArt}weapon_rack_broken.png"),
                OptSpr($"{EnvArt}candle_cluster_0.png"), OptSpr($"{EnvArt}candle_cluster_1.png"), OptSpr($"{EnvArt}candle_cluster_2.png"),
            };
            style.merchantNpcFrames = Directory.GetFiles("Assets/_Game/Art/Progression", "merchant_npc_*.png")
                .Where(p => !p.EndsWith("_n.png", StringComparison.OrdinalIgnoreCase) &&
                            !p.EndsWith("_e.png", StringComparison.OrdinalIgnoreCase) &&
                            !p.EndsWith("_sheet.png", StringComparison.OrdinalIgnoreCase))
                .Select(p => AssetDatabase.LoadAssetAtPath<Sprite>(p.Replace('\\', '/')))
                .Where(s => s != null)
                .OrderBy(s => s.name, StringComparer.Ordinal)
                .ToArray();
            style.vfxCombatExtra = new[]
            {
                OptSpr("Assets/_Game/Art/VFX/glow_ring.png"),
                OptSpr("Assets/_Game/Art/VFX/crit_star.png"),
                OptSpr("Assets/_Game/Art/VFX/cast_rune.png"),
                OptSpr("Assets/_Game/Art/VFX/iron_shield_fx.png"),
                OptSpr("Assets/_Game/Art/VFX/pixel_particle.png"),
            };
            style.relicVfxSprites = new[]
            {
                OptSpr("Assets/_Game/Art/VFX/relic_flame_0.png"),
                OptSpr("Assets/_Game/Art/VFX/relic_flame_1.png"),
                OptSpr("Assets/_Game/Art/VFX/relic_flame_2.png"),
                OptSpr("Assets/_Game/Art/VFX/relic_frost_0.png"),
                OptSpr("Assets/_Game/Art/VFX/relic_frost_1.png"),
            };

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
                    foreach (var cam in UnityEngine.Object.FindObjectsByType<Camera>())
                    {
                        cam.allowHDR = true;
                        cam.allowMSAA = false;
                        cam.allowDynamicResolution = false;
                        var urp = cam.GetComponent<UniversalAdditionalCameraData>();
                        if (urp != null) urp.renderPostProcessing = true;
                    }

                    foreach (var fb in UnityEngine.Object.FindObjectsByType<CombatFeedback>())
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

            // Gentle swaying Sanctuary banners, dense pillars, hanging lanterns, volumetric mist & light shafts
            if (style.bannerTattered != null)
            {
                foreach (float bx in new[] { -6.6f, 0f, 6.6f })
                {
                    ModularTerrainBuilder.SpawnHangingProp(decor, "Sanctuary Banner", style.bannerTattered, style.litSpriteMaterial,
                        new Vector2(bx, 5.95f), -12, 1.3f, 0.85f, bx * 0.4f);
                }
            }

            Sprite pillarThick = OptSpr($"{EnvArt}pillar_thick.png");
            Sprite beamH = OptSpr($"{EnvArt}beam_horizontal.png");
            Sprite lantern0 = OptSpr($"{EnvArt}hanging_lantern_0.png");
            Sprite lantern1 = OptSpr($"{EnvArt}hanging_lantern_1.png");
            Sprite[] lFrames = lantern0 != null && lantern1 != null ? new[] { lantern0, lantern1 } : null;
            if (pillarThick != null)
            {
                foreach (float px in new[] { -11.4f, 11.4f })
                {
                    var p = new GameObject("Sanctuary Pillar").AddComponent<SpriteRenderer>();
                    p.transform.SetParent(decor, false);
                    p.transform.localPosition = new Vector3(px, pillarThick.bounds.extents.y, 0f);
                    p.sprite = pillarThick;
                    p.sharedMaterial = style.litSpriteMaterial;
                    p.sortingOrder = -14;
                }
            }
            if (beamH != null)
            {
                for (float x = -10f; x <= 10f; x += beamH.bounds.size.x)
                {
                    var b = new GameObject("Sanctuary Beam").AddComponent<SpriteRenderer>();
                    b.transform.SetParent(decor, false);
                    b.transform.localPosition = new Vector3(x, 8.6f, 0f);
                    b.sprite = beamH;
                    b.sharedMaterial = style.litSpriteMaterial;
                    b.sortingOrder = -11;
                }
            }
            if (lantern0 != null)
            {
                foreach (float lx in new[] { -5.0f, 3.8f })
                    ModularTerrainBuilder.SpawnHangingProp(decor, "Sanctuary Lantern", lantern0, style.litSpriteMaterial,
                        new Vector2(lx, 8.4f), -7, 1.8f, 1.0f, lx, null, lFrames, 5.5f);
            }
            if (style.fogStripSprite != null && style.fogMaterial != null)
            {
                ModularTerrainBuilder.SpawnFogBand(decor, "Sanctuary Vault Mist", style.fogStripSprite, style.fogMaterial,
                    new Vector2(0f, 2.8f), 32f, 4.0f, -20, new Color(0.55f, 0.58f, 0.72f, 0.22f));
            }
            if (style.lightShaftSprite != null && style.lightShaftMaterial != null)
            {
                foreach (float sx in new[] { -5.4f, 3.2f })
                {
                    ModularTerrainBuilder.SpawnLightShaft(decor, "Sanctuary Shaft", style.lightShaftSprite, style.lightShaftMaterial,
                        new Vector2(sx, 8.6f), 2.8f, 7.6f, -10f, -8, new Color(1f, 0.85f, 0.62f, 0.20f));
                    if (style.particleAdditiveMaterial != null)
                        AshboundAtmosphere.CreateShaftDustEmitter(decor, new Vector2(sx, 8.2f), 2.2f, 6.2f,
                            new Color(1f, 0.88f, 0.65f, 0.55f), style.particleAdditiveMaterial, 11);
                }
            }
            if (style.contactShadow != null)
            {
                foreach (float cx in new[] { -8.3f, -2.1f, 7.8f })
                {
                    var sh = new GameObject("Sanctuary Ground Shadow").AddComponent<SpriteRenderer>();
                    sh.transform.SetParent(decor, false);
                    sh.transform.localPosition = new Vector3(cx, 0.03f, 0f);
                    sh.transform.localScale = new Vector3(cx > 5f ? 3.2f : 2.1f, 1.15f, 1f);
                    sh.sprite = style.contactShadow;
                    sh.sharedMaterial = style.litSpriteMaterial;
                    sh.sortingOrder = -4;
                    sh.color = new Color(1f, 1f, 1f, 0.48f);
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

        private static Sprite OptSpr(string path) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(path);

        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException($"Missing asset at {path}");
    }
}
