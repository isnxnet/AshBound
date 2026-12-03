using System.Collections.Generic;
using Ashbound.Visuals;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ashbound.Dungeon
{
    /// <summary>
    /// Builds multi-layer parallax, modular masonry Tilemaps, deterministic room props,
    /// and per-level / per-room-kind URP 2D lighting for generated Forgotten Prison rooms.
    /// </summary>
    public static class RoomAtmosphereBuilder
    {
        public static void BuildRoomVisuals(
            DungeonRoomView view,
            DungeonNode node,
            Player.CourseCamera cameraRig,
            PrisonEnvironmentStyle style,
            List<ModularTerrainBuilder.BlockRect> terrainBlocks)
        {
            var template = node.Template;
            int levelIdx = node.Level != null ? Mathf.Clamp(node.Level.combatCount - 4, 0, 4) : 0;
            int seed = unchecked(node.Id * 4999 ^ ((int)node.Kind + 1) * 977 ^ (levelIdx + 1) * 31337);
            if (template.advanced) seed = node.CosmeticSeed;
            var rng = new System.Random(seed);

            if (cameraRig != null && style.volumeProfile != null)
                AshboundAtmosphere.ConfigureCameraPostProcessing(cameraRig.GetComponent<Camera>(), style.volumeProfile);

            // 1. Global 2D lighting tailored to level depth and special room mood
            (Color globalCol, float globalInt) = ResolveGlobalLight(node.Kind, levelIdx);
            AshboundAtmosphere.EnsureGlobalLight(view.transform, globalCol, globalInt);
            VisualQualitySettings.RegisterActive(style.qualitySettings);
            var quality = VisualQualitySettings.ActivePreset;

            // 2. Multi-layer parallax backdrops (up to 5 depth bands with atmospheric perspective)
            float spanWidth = Mathf.Max(52f, template.size.x * 1.55f);
            float backdropHeight = template.advanced ? template.size.y + 7f : 0f;
            float backdropLift = template.advanced ? template.size.y * 0.5f - 5.5f : 0f;
            Color levelTint = node.Level != null ? node.Level.atmosphere : Color.white;
            Color farTint = Color.Lerp(ResolveBackdropTint(node.Kind, levelTint, true), new Color(.29f, .31f, .41f), .24f);
            Color midTint = Color.Lerp(ResolveBackdropTint(node.Kind, levelTint, false), new Color(.47f, .47f, .55f), .12f);

            var parallaxRoot = new GameObject("Parallax Layers").transform;
            parallaxRoot.SetParent(view.transform, false);

            Sprite layerCavern = style.parallaxLayers != null && style.parallaxLayers.Length > 0 ? style.parallaxLayers[0] : null;
            Sprite layerArches = style.parallaxLayers != null && style.parallaxLayers.Length > 1 ? style.parallaxLayers[1] : null;
            Sprite layerNear = style.parallaxLayers != null && style.parallaxLayers.Length > 2 ? style.parallaxLayers[2] : null;

            if (quality.parallaxLayers >= 3 && layerCavern != null)
            {
                ModularTerrainBuilder.SpawnParallaxBackdrop(
                    parallaxRoot,
                    "Deep Cavern Monoliths",
                    layerCavern,
                    style.litSpriteMaterial,
                    cameraRig,
                    new Vector2(0.024f, 0.012f),
                    new Vector2(0f, 6.1f + backdropLift),
                    spanWidth,
                    -68,
                    farTint * 0.85f, backdropHeight);
            }

            ModularTerrainBuilder.SpawnParallaxBackdrop(
                parallaxRoot,
                "Far Cavern Parallax",
                style.parallaxFar,
                style.litSpriteMaterial,
                cameraRig,
                new Vector2(0.055f, 0.025f),
                new Vector2(0f, 5.8f + backdropLift),
                spanWidth,
                -55,
                farTint, backdropHeight);

            if (quality.parallaxLayers >= 4 && layerArches != null)
            {
                ModularTerrainBuilder.SpawnParallaxBackdrop(
                    parallaxRoot,
                    "Distant Sunken Arches",
                    layerArches,
                    style.litSpriteMaterial,
                    cameraRig,
                    new Vector2(0.095f, 0.040f),
                    new Vector2(0f, 5.6f + backdropLift),
                    spanWidth,
                    -45,
                    Color.Lerp(farTint, midTint, 0.55f), backdropHeight);
            }

            ModularTerrainBuilder.SpawnParallaxBackdrop(
                parallaxRoot,
                "Mid Prison Parallax",
                style.parallaxMid,
                style.litSpriteMaterial,
                cameraRig,
                new Vector2(0.135f, 0.055f),
                new Vector2(0f, 5.5f + backdropLift),
                spanWidth,
                -35,
                midTint, backdropHeight);

            if (quality.parallaxLayers >= 5 && layerNear != null)
            {
                ModularTerrainBuilder.SpawnParallaxBackdrop(
                    parallaxRoot,
                    "Near Trusses Parallax",
                    layerNear,
                    style.litSpriteMaterial,
                    cameraRig,
                    new Vector2(0.215f, 0.085f),
                    new Vector2(0f, 5.4f + backdropLift),
                    spanWidth,
                    -24,
                    midTint * 0.94f, backdropHeight);
            }

            // Local haze lives behind usable terrain and silhouettes.
            if (quality.enableFog && style.mistVeil != null && style.mistMaterial != null)
            {
                Color fog = ResolveFogTint(node.Kind, levelIdx, foreground: false);
                fog.a = node.Kind == RoomKind.Final ? .22f : .32f;
                float width = Mathf.Min(24, template.size.x * .74f);
                MistVeil.Place(parallaxRoot, style, new(-template.size.x * .12f, 1.5f + backdropLift * .45f),
                    new(width, 3.35f), fog, seed);
                if (quality.fogLayers >= 2 && template.size.x > 24)
                {
                    fog.a *= .77f;
                    MistVeil.Place(parallaxRoot, style, new(template.size.x * .24f, 5f + backdropLift * .8f),
                        new(width * .68f, 3.6f), fog, seed ^ 171);
                }
            }

            // 3. Modular 32x32 normal-mapped Tilemap terrain
            ModularTerrainBuilder.CreateRoomTilemap(view.transform, style, terrainBlocks, seed);

            // 4. Deterministic architectural clusters, dense wall props, chains, cages, and weathering decals
            var decorRoot = new GameObject("Room Decorations").transform;
            decorRoot.SetParent(view.transform, false);

            var reservedX = CollectReservedZones(template);
            float halfW = template.size.x * 0.5f;
            float roomTopY = template.size.y;

            BuildCeilingStructureAndShafts(decorRoot, template, node.Kind, levelIdx, style, quality, reservedX, halfW, roomTopY, rng);
            BuildArchitecturalBays(decorRoot, template, node.Kind, levelIdx, style, quality, reservedX, halfW, roomTopY, rng);
            BuildHangingChainsAndCages(decorRoot, template, node.Kind, levelIdx, style, quality, halfW, roomTopY, rng);
            BuildGroundedClutter(decorRoot, template, node.Kind, levelIdx, style, quality, reservedX, halfW, rng);

            // 5. Physical light sources (wall torches & braziers + special room accent lights)
            Color torchCol = ResolveTorchColor(node.Kind, levelIdx);
            float torchInt = node.Kind == RoomKind.Merchant ? 1.28f :
                node.Kind == RoomKind.Final ? 1.48f : 1.18f;
            float torchRadius = node.Kind == RoomKind.Final ? 6.0f : 5.0f;

            for (int i = 0; i < template.lanterns.Length; i++)
            {
                Vector2 pt = template.lanterns[i];
                if (!template.advanced && OverlapsPlatform(template, pt, 0.35f)) pt.y += 1.45f;
                ModularTerrainBuilder.SpawnTorch(
                    decorRoot, style, pt, torchCol, torchInt, torchRadius, i + node.Id * 3);
            }

            // Add subtle extra flanking torches on wide rooms or special rooms if few lanterns exist
            if (template.lanterns.Length <= 2 && template.size.x >= 26f)
            {
                float txL = -halfW + 4.5f;
                float txR = halfW - 4.5f;
                if (!OverlapsPlatform(template, new Vector2(txL, 3.2f), 1.0f))
                    ModularTerrainBuilder.SpawnTorch(
                        decorRoot, style, new Vector2(txL, 3.2f), torchCol, torchInt * 0.9f, torchRadius * 0.9f, 91 + node.Id);
                if (!OverlapsPlatform(template, new Vector2(txR, 3.2f), 1.0f))
                    ModularTerrainBuilder.SpawnTorch(
                        decorRoot, style, new Vector2(txR, 3.2f), torchCol, torchInt * 0.9f, torchRadius * 0.9f, 92 + node.Id);
            }

            // Standing braziers on 1-4 Execution Chambers, 1-5 Warden's Domain, and Warden Boss Chamber
            if (node.Kind == RoomKind.Final)
            {
                ModularTerrainBuilder.SpawnBrazier(decorRoot, style, new Vector2(-11.2f, 0f), new Color(1f, 0.56f, 0.24f), 2.1f, 8.2f, 1);
                ModularTerrainBuilder.SpawnBrazier(decorRoot, style, new Vector2(11.2f, 0f), new Color(1f, 0.56f, 0.24f), 2.1f, 8.2f, 2);
            }
            else if (levelIdx >= 3 && node.Kind == RoomKind.Combat && !IsNearReserved(-halfW + 3.2f, reservedX, 1.5f))
            {
                ModularTerrainBuilder.SpawnBrazier(decorRoot, style, new Vector2(-halfW + 3.2f, 0f), torchCol, 1.65f, 6.0f, node.Id + 5);
            }

            // Special room hero lighting over stations, animated Merchant NPC, & chests
            AddSpecialRoomAccentLights(decorRoot, view, template, node.Kind, style);

            // 6. Atmospheric dust motes (plus falling ash in deeper levels / Warden chamber)
            if (style.moteMaterial != null || style.particleAlphaMaterial != null)
            {
                Color dustColor = node.Kind switch
                {
                    RoomKind.Rest => new Color(0.55f, 0.92f, 0.84f, 0.45f),
                    RoomKind.Forge => new Color(0.76f, 0.58f, 0.98f, 0.45f),
                    RoomKind.Merchant => new Color(1f, 0.84f, 0.62f, 0.45f),
                    RoomKind.Final => new Color(1f, 0.64f, 0.36f, 0.42f),
                    _ => levelIdx >= 3 ? new Color(0.88f, 0.62f, 0.52f, 0.40f) : new Color(0.75f, 0.78f, 0.92f, 0.35f)
                };
                var dust = AshboundAtmosphere.CreateAmbientDustEmitter(
                    decorRoot,
                    new Rect(-halfW, 0f, template.size.x, template.size.y),
                    dustColor,
                    style.moteMaterial != null ? style.moteMaterial : style.particleAlphaMaterial,
                    node.Kind == RoomKind.Final ? 26 : template.advanced ?
                        Mathf.Clamp(Mathf.RoundToInt(template.size.x * template.size.y / 22f), 18, 34) : 19);
                if (style.moteMaterial != null) AshboundAtmosphere.ApplyMoteAtlas(dust);
            }
        }

        private static void AddSpecialRoomAccentLights(
            Transform parent,
            DungeonRoomView room,
            RoomTemplate template,
            RoomKind kind,
            PrisonEnvironmentStyle style)
        {
            Vector2 pos = template.reward + Vector2.up * 1.15f;
            if (style != null && style.contactShadow != null &&
                kind is (RoomKind.Merchant or RoomKind.Treasure or RoomKind.Forge or RoomKind.Rest))
            {
                var sh = PlaceSprite(parent, "Station Shadow", style.contactShadow, style.litSpriteMaterial,
                    new Vector2(template.reward.x, template.reward.y + 0.03f), -6, new Color(1f, 1f, 1f, 0.52f));
                if (sh != null)
                {
                    float w = kind == RoomKind.Merchant ? 4.2f : (kind == RoomKind.Treasure ? 1.5f : 3.0f);
                    sh.transform.localScale = new Vector3(w, 1.15f, 1f);
                }
            }

            switch (kind)
            {
                case RoomKind.Merchant:
                {
                    var stallLight = AshboundAtmosphere.CreatePointLight(parent, "Merchant Canopy Light", pos + Vector2.up * 0.4f,
                        new Color(1f, 0.82f, 0.58f), 1.36f, 0.18f, 5.2f, 0.66f);
                    if (style?.merchantCounter != null && room.StationArt != null && style.merchantNpcFrames?.Length > 0)
                    {
                        var npcGo = new GameObject("Wandering Trader NPC");
                        npcGo.transform.SetParent(parent, false);
                        var animator = npcGo.AddComponent<MerchantNpcAnimator>();
                        var stall = room.StationArt;
                        animator.Configure(style.merchantNpcFrames, style.litSpriteMaterial, stall, stallLight, room.Node.CosmeticSeed);
                        var counter = PlaceSprite(room.transform, "Counter and merchandise", style.merchantCounter,
                            stall.sharedMaterial, stall.transform.localPosition, stall.sortingOrder + 2);
                        counter.sortingLayerID = stall.sortingLayerID;
                    }
                    break;
                }
                case RoomKind.Treasure:
                    AshboundAtmosphere.CreatePointLight(parent, "Vault Gold Light", pos,
                        new Color(1f, 0.82f, 0.42f), 1.75f, 0.5f, 5.4f, 0.52f);
                    if (style != null && style.particleAdditiveMaterial != null)
                        AshboundAtmosphere.CreateEmberEmitter(parent, template.reward + Vector2.up * 0.5f,
                            new Color(1f, 0.88f, 0.42f, 0.9f), new Color(0.95f, 0.55f, 0.15f, 0f),
                            style.particleAdditiveMaterial, 12, 3.8f, 10);
                    break;
                case RoomKind.Forge:
                    var forgeLight = AshboundAtmosphere.CreatePointLight(parent, "Forge Arcane Light", pos,
                        new Color(0.72f, 0.46f, 1f), 1.95f, 0.55f, 6.2f, 0.5f);
                    parent.gameObject.AddComponent<TorchFlickerLight>().Configure(forgeLight, 1.95f, 6.2f, 0.18f, null, null, 3.1f);
                    if (style != null && style.particleAdditiveMaterial != null)
                        AshboundAtmosphere.CreateEmberEmitter(parent, template.reward + Vector2.up * 1.1f,
                            new Color(0.78f, 0.52f, 1f, 0.95f), new Color(0.45f, 0.2f, 0.9f, 0f),
                            style.particleAdditiveMaterial, 16, 4.8f, 10);
                    break;
                case RoomKind.Rest:
                    AshboundAtmosphere.CreatePointLight(parent, "Refuge Shrine Light", pos,
                        new Color(0.45f, 0.95f, 0.82f), 1.85f, 0.6f, 6.5f, 0.48f);
                    if (style != null && style.particleAdditiveMaterial != null)
                        AshboundAtmosphere.CreateEmberEmitter(parent, template.reward + Vector2.up * 0.7f,
                            new Color(0.55f, 1f, 0.88f, 0.85f), new Color(0.25f, 0.75f, 0.7f, 0f),
                            style.particleAdditiveMaterial, 14, 3.4f, 10);
                    break;
                case RoomKind.Exit:
                    AshboundAtmosphere.CreatePointLight(parent, "Descent Seal Light", pos,
                        new Color(0.42f, 0.85f, 0.88f), 1.65f, 0.5f, 5.5f, 0.52f);
                    if (style != null && style.particleAdditiveMaterial != null)
                        AshboundAtmosphere.CreateEmberEmitter(parent, template.reward + Vector2.up * 1.2f,
                            new Color(0.48f, 0.92f, 0.95f, 0.8f), new Color(0.2f, 0.55f, 0.75f, 0f),
                            style.particleAdditiveMaterial, 12, 3.2f, 10);
                    break;
            }
        }

        private static (Color color, float intensity) ResolveGlobalLight(RoomKind kind, int levelIdx)
        {
            return kind switch
            {
                RoomKind.Merchant => (new Color(0.52f, 0.43f, 0.40f), 0.70f),
                RoomKind.Treasure => (new Color(0.36f, 0.38f, 0.52f), 0.54f),
                RoomKind.Forge => (new Color(0.34f, 0.29f, 0.48f), 0.50f),
                RoomKind.Rest => (new Color(0.33f, 0.46f, 0.48f), 0.64f),
                RoomKind.Exit => (new Color(0.34f, 0.42f, 0.52f), 0.56f),
                RoomKind.Final => (new Color(0.28f, 0.23f, 0.36f), 0.46f),
                _ => levelIdx switch
                {
                    0 => (new Color(0.41f, 0.46f, 0.60f), 0.64f),
                    1 => (new Color(0.35f, 0.40f, 0.54f), 0.58f),
                    2 => (new Color(0.30f, 0.36f, 0.50f), 0.52f),
                    3 => (new Color(0.36f, 0.30f, 0.45f), 0.49f),
                    _ => (new Color(0.32f, 0.26f, 0.42f), 0.46f)
                }
            };
        }

        private static Color ResolveTorchColor(RoomKind kind, int levelIdx)
        {
            if (kind == RoomKind.Rest) return new Color(0.58f, 0.95f, 0.82f);
            if (kind == RoomKind.Forge) return new Color(0.86f, 0.58f, 1f);
            if (kind == RoomKind.Final) return new Color(1f, 0.58f, 0.28f);
            return levelIdx >= 3 ? new Color(1f, 0.56f, 0.26f) : new Color(1f, 0.67f, 0.34f);
        }

        private static Color ResolveBackdropTint(RoomKind kind, Color levelTint, bool isFar)
        {
            Color roomBias = kind switch
            {
                RoomKind.Treasure => new Color(1f, 0.92f, 0.80f),
                RoomKind.Rest => new Color(0.82f, 1f, 0.95f),
                RoomKind.Merchant => new Color(1f, 0.88f, 0.76f),
                RoomKind.Forge => new Color(0.86f, 0.80f, 1f),
                RoomKind.Exit => new Color(0.80f, 0.92f, 1f),
                RoomKind.Final => new Color(0.85f, 0.75f, 0.90f),
                _ => Color.white
            };
            Color baseTint = roomBias * levelTint;
            return isFar ? baseTint * 0.88f : baseTint;
        }

        private static Color ResolveFogTint(RoomKind kind, int levelIdx, bool foreground)
        {
            Color baseCol = kind switch
            {
                RoomKind.Rest => new Color(0.45f, 0.82f, 0.78f),
                RoomKind.Forge => new Color(0.58f, 0.42f, 0.78f),
                RoomKind.Treasure => new Color(0.75f, 0.65f, 0.46f),
                RoomKind.Merchant => new Color(0.68f, 0.56f, 0.48f),
                RoomKind.Final => new Color(0.48f, 0.34f, 0.56f),
                _ => levelIdx switch
                {
                    1 or 2 => new Color(0.44f, 0.58f, 0.72f),
                    3 or 4 => new Color(0.54f, 0.40f, 0.52f),
                    _ => new Color(0.46f, 0.54f, 0.68f)
                }
            };
            baseCol.a = foreground ? (levelIdx == 2 ? 0.21f : 0.16f) : 0.28f;
            return baseCol;
        }

        private static Sprite FindByPrefix(Sprite[] array, string prefix)
        {
            if (array == null) return null;
            for (int i = 0; i < array.Length; i++)
                if (array[i] != null && array[i].name.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
                    return array[i];
            return null;
        }

        private static void BuildCeilingStructureAndShafts(
            Transform root,
            RoomTemplate template,
            RoomKind kind,
            int levelIdx,
            PrisonEnvironmentStyle style,
            VisualQualitySettings.QualityPreset quality,
            List<float> reservedX,
            float halfW,
            float roomTopY,
            System.Random rng)
        {
            Sprite beamH = FindByPrefix(style.wallStructures, "beam_horizontal");
            Sprite beamBrace = FindByPrefix(style.wallStructures, "beam_brace");
            Sprite archRib = FindByPrefix(style.wallStructures, "arch_vault_rib");
            Sprite archBroken = FindByPrefix(style.wallStructures, "arch_broken");

            float beamCeilY = Mathf.Min(roomTopY - 0.35f, 7.65f);
            if (beamH != null)
            {
                float step = beamH.bounds.size.x;
                for (float x = -halfW + step * 0.5f; x < halfW - 0.5f; x += step)
                    PlaceSprite(root, "Ceiling Beam", beamH, style.litSpriteMaterial,
                        new Vector2(x, template.advanced ? CeilingAt(template, x) - 0.28f : beamCeilY), -9,
                        new Color(0.84f, 0.85f, 0.92f));
            }

            if (beamBrace != null)
            {
                float y = beamCeilY - 0.65f;
                var l = PlaceSprite(root, "Brace L", beamBrace, style.litSpriteMaterial,
                    new Vector2(-halfW + 1.15f, template.advanced ? CeilingAt(template, -halfW + 1.15f) - 0.9f : y), -9);
                if (l != null) l.flipX = true;
                PlaceSprite(root, "Brace R", beamBrace, style.litSpriteMaterial,
                    new Vector2(halfW - 1.15f, template.advanced ? CeilingAt(template, halfW - 1.15f) - 0.9f : y), -9);
            }

            Sprite archSprite = kind == RoomKind.Final || levelIdx >= 3 ? (archRib ?? archBroken) : (archBroken ?? archRib);
            if (archSprite != null)
            {
                for (float x = -halfW + 4.8f; x <= halfW - 4.8f; x += 9.6f)
                {
                    if (rng.NextDouble() > 0.72 * quality.propDensityScale) continue;
                    PlaceSprite(root, "Ceiling Vault Arch", archSprite, style.litSpriteMaterial,
                        new Vector2(x, (template.advanced ? CeilingAt(template, x) - 0.28f : beamCeilY) - archSprite.bounds.extents.y + 0.15f), -13,
                        new Color(0.76f, 0.78f, 0.88f));
                }
            }

            // Volumetric ceiling light shafts & localized floating dust motes
            if (quality.enableLightShafts && style.lightShaftSprite != null && style.lightShaftMaterial != null)
            {
                Color shaftCol = kind switch
                {
                    RoomKind.Rest => new Color(0.45f, 0.95f, 0.88f, 0.24f),
                    RoomKind.Treasure => new Color(1f, 0.86f, 0.48f, 0.22f),
                    RoomKind.Forge => new Color(0.78f, 0.52f, 1f, 0.22f),
                    RoomKind.Final => new Color(0.74f, 0.62f, 0.95f, 0.18f),
                    _ => levelIdx >= 3 ? new Color(0.95f, 0.66f, 0.46f, 0.18f) : new Color(0.68f, 0.82f, 1f, 0.22f)
                };

                int shaftCount = template.size.x >= 30f ? 3 : 2;
                float span = Mathf.Max(8f, template.size.x - 8f);
                for (int i = 0; i < shaftCount; i++)
                {
                    float frac = shaftCount == 1 ? 0.5f : (i + 0.5f) / shaftCount;
                    float sx = Mathf.Lerp(-span * 0.5f, span * 0.5f, frac) + ((float)rng.NextDouble() - 0.5f) * 2.2f;
                    float ceiling = template.advanced ? CeilingAt(template, sx) : roomTopY;
                    float height = Mathf.Min(ceiling - FloorAt(template, sx) - 0.5f, template.advanced ? 10.5f : 7.6f);
                    ModularTerrainBuilder.SpawnLightShaft(
                        root,
                        $"Light Shaft {i}",
                        style.lightShaftSprite,
                        style.lightShaftMaterial,
                        new Vector2(sx, ceiling - 0.2f),
                        2.5f + (float)rng.NextDouble() * 0.9f,
                        height,
                        -11f,
                        -7,
                        shaftCol);

                    if (style.particleAdditiveMaterial != null)
                        AshboundAtmosphere.CreateShaftDustEmitter(
                            root,
                            new Vector2(sx, ceiling - 0.4f),
                            2.2f,
                            height * 0.85f,
                            shaftCol,
                            style.particleAdditiveMaterial,
                            11);
                }
            }
        }

        private static void BuildArchitecturalBays(
            Transform root,
            RoomTemplate template,
            RoomKind kind,
            int levelIdx,
            PrisonEnvironmentStyle style,
            VisualQualitySettings.QualityPreset quality,
            List<float> reservedX,
            float halfW,
            float roomTopY,
            System.Random rng)
        {
            Sprite pillarThick = FindByPrefix(style.wallStructures, "pillar_thick");
            Sprite pillarBroken = FindByPrefix(style.wallStructures, "pillar_broken");
            Sprite ironPole = FindByPrefix(style.wallStructures, "iron_pole");
            Sprite catwalk = FindByPrefix(style.wallStructures, "catwalk_bg");
            Sprite denseBars = FindByPrefix(style.wallDecals, "cell_bars_dense");
            Sprite relief0 = FindByPrefix(style.wallDecals, "wall_relief_0");
            Sprite relief1 = FindByPrefix(style.wallDecals, "wall_relief_1");
            Sprite shackle0 = FindByPrefix(style.wallDecals, "wall_shackle_0");
            Sprite shackle1 = FindByPrefix(style.wallDecals, "wall_shackle_1");

            // Background catwalk spans on tall combat rooms (strictly non-walkable depth silhouettes)
            if (catwalk != null && roomTopY >= 9.5f && kind is (RoomKind.Combat or RoomKind.Exit))
            {
                float cwY = Mathf.Clamp(roomTopY * 0.56f, 4.6f, 6.4f);
                for (float x = -halfW + 6.5f; x <= halfW - 6.5f; x += 9.5f)
                {
                    if (rng.NextDouble() > 0.58 * quality.propDensityScale) continue;
                    PlaceSprite(root, "Background Catwalk", catwalk, style.litSpriteMaterial, new Vector2(x, cwY), -15,
                        new Color(0.68f, 0.72f, 0.84f));
                }
            }

            float step = kind == RoomKind.Final ? 5.2f : 3.9f;
            int bayIndex = 0;
            for (float x = -halfW + 2.6f; x <= halfW - 2.6f; x += step)
            {
                bayIndex++;
                if (IsNearReserved(x, reservedX, 1.75f)) continue;
                if (rng.NextDouble() > 0.92 * quality.propDensityScale) continue;

                float roll = (float)rng.NextDouble();
                if (kind == RoomKind.Final)
                {
                    Sprite p = bayIndex % 3 == 0 && pillarThick != null ? pillarThick : style.pillarColumn;
                    if (p != null && bayIndex % 2 == 1)
                        PlaceSprite(root, "Chamber Pillar", p, style.litSpriteMaterial, new Vector2(x, p.bounds.extents.y), -12);
                    else if (style.bannerWarden != null && bayIndex % 2 == 0)
                        ModularTerrainBuilder.SpawnHangingProp(root, "Warden Banner", style.bannerWarden, style.litSpriteMaterial,
                            new Vector2(x, 6.2f), -10, 1.4f, 0.9f, bayIndex * 0.8f);
                    if (relief1 != null && bayIndex % 4 == 2)
                        PlaceSprite(root, "Warden Crest", relief1, style.litSpriteMaterial, new Vector2(x, 3.3f), -11);
                    continue;
                }

                // Deterministic architectural cluster per bay (respecting floating platform silhouettes!):
                // 0: Structural Support | 1: Abandoned Cell | 2: Collapsed Ruin | 3: Shrine / Guard Station
                int cluster = (bayIndex + levelIdx) % 4;
                if (cluster == 0)
                {
                    Sprite pillar = (roll < 0.45f && pillarThick != null) ? pillarThick : style.pillarColumn;
                    if (pillar != null)
                        PlaceSprite(root, "Structural Pillar", pillar, style.litSpriteMaterial,
                            new Vector2(x, pillar.bounds.extents.y), -12);
                    if (ironPole != null && roll > 0.35f)
                        PlaceSprite(root, "Iron Stanchion", ironPole, style.litSpriteMaterial,
                            new Vector2(x + 1.15f, ironPole.bounds.extents.y), -11);
                }
                else if (cluster == 1)
                {
                    Sprite bars = (roll < 0.55f && denseBars != null) ? denseBars : style.cellDoorBg;
                    Vector2 cellPos = bars != null ? new Vector2(x, bars.bounds.extents.y) : Vector2.zero;
                    if (bars != null && !OverlapsPlatform(template, cellPos + Vector2.up * 0.6f, 0.45f))
                        PlaceSprite(root, "Prison Cell Bay", bars, style.litSpriteMaterial, cellPos, -12);
                    Sprite shackle = roll < 0.5f ? shackle0 : shackle1;
                    Vector2 shPos = new(x + (roll < 0.5f ? -1.1f : 1.1f), 2.55f);
                    if (shackle != null && !OverlapsPlatform(template, shPos, 0.65f))
                        PlaceSprite(root, "Wall Shackles", shackle, style.litSpriteMaterial, shPos, -10);
                }
                else if (cluster == 2)
                {
                    if (pillarBroken != null && !OverlapsPlatform(template, new Vector2(x, 1.5f), 0.45f))
                        PlaceSprite(root, "Collapsed Pillar", pillarBroken, style.litSpriteMaterial,
                            new Vector2(x, pillarBroken.bounds.extents.y), -12);
                    else if (ironPole != null)
                        PlaceSprite(root, "Iron Pole", ironPole, style.litSpriteMaterial,
                            new Vector2(x, ironPole.bounds.extents.y), -11);
                    Sprite relief = roll < 0.5f ? relief0 : relief1;
                    Vector2 rPos = new(x, 3.85f);
                    if (relief != null && roll > 0.3f && !OverlapsPlatform(template, rPos, 0.7f))
                        PlaceSprite(root, "Wall Relief", relief, style.litSpriteMaterial, rPos, -11);
                }
                else
                {
                    Vector2 bPos = new(x, 5.2f);
                    if (style.bannerTattered != null && (levelIdx >= 2 || roll < 0.65f) && !OverlapsPlatform(template, bPos, 0.7f))
                        ModularTerrainBuilder.SpawnHangingProp(root, "Tattered Banner", style.bannerTattered, style.litSpriteMaterial,
                            bPos, -10, 1.8f, 1.1f, bayIndex * 1.1f);
                    else if (relief0 != null && !OverlapsPlatform(template, new Vector2(x, 2.95f), 0.7f))
                        PlaceSprite(root, "Prison Crest", relief0, style.litSpriteMaterial, new Vector2(x, 2.95f), -11);
                    if (ironPole != null && roll > 0.55f)
                        PlaceSprite(root, "Iron Pole", ironPole, style.litSpriteMaterial,
                            new Vector2(x - 0.95f, ironPole.bounds.extents.y), -11);
                }

                // Weathering overlays (cracks, water stains, damp moss)
                PlaceWeatheringDecal(root, template, style, levelIdx, x, roomTopY, rng);
            }
        }

        private static void PlaceWeatheringDecal(
            Transform root,
            RoomTemplate template,
            PrisonEnvironmentStyle style,
            int levelIdx,
            float x,
            float roomTopY,
            System.Random rng)
        {
            if (style.wallDecals == null || style.wallDecals.Length == 0) return;

            if (rng.NextDouble() < 0.55)
            {
                Sprite crack = FindByPrefix(style.wallDecals, $"wall_crack_{rng.Next(3)}");
                Vector2 cPos = new(x + ((float)rng.NextDouble() - 0.5f) * 1.4f, 1.4f + (float)rng.NextDouble() * 2.8f);
                if (crack != null && !OverlapsPlatform(template, cPos, 0.65f))
                    PlaceSprite(root, "Wall Crack", crack, style.litSpriteMaterial, cPos, -9);
            }

            if (levelIdx <= 2 && rng.NextDouble() < 0.62)
            {
                Sprite stain = FindByPrefix(style.wallDecals, $"water_stain_{rng.Next(2)}");
                Vector2 sPos = new(x + 0.5f, Mathf.Min(roomTopY - 1.2f, 5.4f));
                if (stain != null && !OverlapsPlatform(template, sPos, 0.55f))
                    PlaceSprite(root, "Water Stain", stain, style.litSpriteMaterial,
                        sPos, -9, new Color(0.85f, 0.92f, 1f, 0.72f));
            }

            if (levelIdx <= 2 && rng.NextDouble() < 0.48)
            {
                Sprite moss = FindByPrefix(style.wallDecals, $"moss_cluster_{rng.Next(2)}");
                if (moss != null)
                    PlaceSprite(root, "Damp Moss", moss, style.litSpriteMaterial,
                        new Vector2(x - 0.45f, moss.bounds.extents.y + 0.02f), -8);
            }
        }

        private static void BuildHangingChainsAndCages(
            Transform root,
            RoomTemplate template,
            RoomKind kind,
            int levelIdx,
            PrisonEnvironmentStyle style,
            VisualQualitySettings.QualityPreset quality,
            float halfW,
            float roomTopY,
            System.Random rng)
        {
            var chainPool = new List<Sprite>();
            if (style.chainLong != null) chainPool.Add(style.chainLong);
            if (style.chainShort != null) chainPool.Add(style.chainShort);
            if (style.heavyChains != null)
            {
                foreach (var c in style.heavyChains)
                    if (c != null) chainPool.Add(c);
            }

            float anchorY = Mathf.Min(roomTopY, 7.65f);
            if (chainPool.Count > 0)
            {
                float step = 2.6f;
                int chainIdx = 0;
                for (float x = -halfW + 1.8f; x <= halfW - 1.8f; x += step)
                {
                    chainIdx++;
                    if (rng.NextDouble() > (levelIdx >= 3 ? 0.78 : 0.62) * quality.propDensityScale) continue;
                    Sprite chain = chainPool[rng.Next(chainPool.Count)];
                    float yShift = (float)rng.NextDouble() * 0.25f;
                    float ceiling = template.advanced ? CeilingAt(template, x) : anchorY;
                    ModularTerrainBuilder.SpawnHangingProp(
                        root,
                        "Ceiling Chain",
                        chain,
                        style.litSpriteMaterial,
                        new Vector2(x, ceiling - yShift),
                        -8,
                        1.6f + (float)rng.NextDouble() * 1.4f,
                        0.85f + (float)rng.NextDouble() * 0.45f,
                        chainIdx * 0.93f);
                }

                // Hanging cages & hanging flickering lanterns along tall clearances
                Sprite cage0 = FindByPrefix(style.hangingProps, "hanging_cage_0");
                Sprite cage1 = FindByPrefix(style.hangingProps, "hanging_cage_1");
                Sprite lantern0 = FindByPrefix(style.hangingProps, "hanging_lantern_0");
                Sprite lantern1 = FindByPrefix(style.hangingProps, "hanging_lantern_1");
                Sprite[] lanternFrames = lantern0 != null && lantern1 != null ? new[] { lantern0, lantern1 } : null;

                for (float x = -halfW + 4.2f; x <= halfW - 4.2f; x += 6.2f)
                {
                    float ceiling = template.advanced ? CeilingAt(template, x) : anchorY;
                    Vector2 checkPos = new(x, ceiling - 1.7f);
                    if (OverlapsPlatform(template, checkPos, 1.0f) || (template.advanced &&
                        !RoomGeometry.Clear(template, new Rect(x - 0.5f, ceiling - 2.8f, 1f, 2.35f)))) continue;
                    double r = rng.NextDouble();
                    if (r < 0.40 && (cage0 != null || cage1 != null))
                    {
                        Sprite cage = (rng.NextDouble() < 0.55 && cage0 != null) ? cage0 : (cage1 ?? cage0);
                        ModularTerrainBuilder.SpawnHangingProp(
                            root,
                            "Hanging Cage",
                            cage,
                            style.litSpriteMaterial,
                            new Vector2(x, ceiling - 0.1f),
                            -6,
                            1.35f,
                            0.72f,
                            x * 0.41f);
                    }
                    else if (r < 0.68 && lantern0 != null)
                    {
                        var lsr = ModularTerrainBuilder.SpawnHangingProp(
                            root,
                            "Hanging Lantern",
                            lantern0,
                            style.litSpriteMaterial,
                            new Vector2(x, ceiling - 0.15f),
                            -6,
                            2.1f,
                            1.15f,
                            x * 0.67f,
                            null,
                            lanternFrames,
                            5.5f);
                        if (lsr != null)
                        {
                            Color lcol = kind == RoomKind.Rest ? new Color(0.55f, 0.96f, 0.85f) : new Color(1f, 0.68f, 0.34f);
                            var light = AshboundAtmosphere.CreatePointLight(lsr.transform, "Lantern Glow",
                                new Vector2(0f, -0.45f), lcol, 0.95f, 0.25f, 3.6f, 0.58f);
                            lsr.gameObject.AddComponent<TorchFlickerLight>().Configure(light, 0.95f, 3.6f, 0.12f, null, null, x * 0.9f);
                        }
                    }
                }

                // Under-platform hanging chains
                foreach (var plat in template.platforms)
                {
                    if (plat.size.x < 2.0f) continue;
                    float bottomY = plat.center.y - plat.size.y * 0.5f;
                    if (bottomY < 1.8f) continue;
                    int count = plat.size.x >= 5.5f ? 2 : 1;
                    for (int k = 0; k < count; k++)
                    {
                        float cx = plat.center.x + (k == 0 ? -0.35f : 0.35f) * (plat.size.x * 0.4f);
                        Sprite shortChain = style.chainShort != null ? style.chainShort : chainPool[0];
                        ModularTerrainBuilder.SpawnHangingProp(
                            root,
                            "Platform Chain",
                            shortChain,
                            style.litSpriteMaterial,
                            new Vector2(cx, bottomY + 0.04f),
                            -8,
                            2.2f,
                            1.1f,
                            cx * 0.8f);
                    }
                }

                // Foreground framing silhouettes tucked safely near outer walls
                if (style.fgChain != null)
                {
                    ModularTerrainBuilder.SpawnHangingProp(
                        root, "Foreground Chain L", style.fgChain, style.litSpriteMaterial,
                        new Vector2(-halfW + 1.15f, roomTopY), 16, 1.1f, 0.7f, 0.4f,
                        new Color(0.45f, 0.47f, 0.60f, 0.86f));
                    if (template.size.x >= 24f)
                        ModularTerrainBuilder.SpawnHangingProp(
                            root, "Foreground Chain R", style.fgChain, style.litSpriteMaterial,
                            new Vector2(halfW - 1.15f, roomTopY), 16, 1.1f, 0.7f, 2.1f,
                            new Color(0.45f, 0.47f, 0.60f, 0.86f));
                }
            }

            Sprite fgPillar = FindByPrefix(style.wallStructures, "fg_pillar_edge");
            if (fgPillar == null) fgPillar = FindByPrefix(style.parallaxLayers, "fg_pillar_edge");
            if (fgPillar != null && template.size.x >= 22f)
            {
                PlaceSprite(root, "FG Edge Pillar L", fgPillar, style.litSpriteMaterial,
                    new Vector2(-halfW + 0.55f, fgPillar.bounds.extents.y), 17,
                    new Color(0.75f, 0.78f, 0.88f, 0.90f));
                var rPillar = PlaceSprite(root, "FG Edge Pillar R", fgPillar, style.litSpriteMaterial,
                    new Vector2(halfW - 0.55f, fgPillar.bounds.extents.y), 17,
                    new Color(0.75f, 0.78f, 0.88f, 0.90f));
                if (rPillar != null) rPillar.flipX = true;
            }

            // Damp lower cell water drips (1-2 & 1-3)
            if (levelIdx is 1 or 2 && style.particleAlphaMaterial != null)
            {
                for (float x = -halfW + 4.5f; x <= halfW - 4.5f; x += 8.5f)
                    AshboundAtmosphere.CreateWaterDripEmitter(root, new Vector2(x, roomTopY - 0.35f),
                        new Color(0.55f, 0.74f, 0.86f, 0.65f), style.particleAlphaMaterial, 8);
            }
        }

        private static void BuildGroundedClutter(
            Transform root,
            RoomTemplate template,
            RoomKind kind,
            int levelIdx,
            PrisonEnvironmentStyle style,
            VisualQualitySettings.QualityPreset quality,
            List<float> reservedX,
            float halfW,
            System.Random rng)
        {
            if (style.rubble != null && style.rubble.Length > 0)
            {
                for (float x = -halfW + 2.2f; x <= halfW - 2.2f; x += 3.4f)
                {
                    if (IsNearReserved(x, reservedX, 1.7f) || rng.NextDouble() > 0.58 * quality.propDensityScale) continue;
                    Sprite r = style.rubble[rng.Next(style.rubble.Length)];
                    PlaceSprite(root, "Stone Rubble", r, style.litSpriteMaterial,
                        new Vector2(x, FloorAt(template, x) + r.bounds.extents.y - 0.02f), -3);
                }
            }

            if (kind == RoomKind.Final || style.clutterProps == null || style.clutterProps.Length == 0)
                return;

            Sprite crate0 = FindByPrefix(style.clutterProps, "crate_0");
            Sprite crate1 = FindByPrefix(style.clutterProps, "crate_1");
            Sprite barrel0 = FindByPrefix(style.clutterProps, "barrel_0");
            Sprite barrel1 = FindByPrefix(style.clutterProps, "barrel_1");
            Sprite wood = FindByPrefix(style.clutterProps, "debris_wood");
            Sprite bones = FindByPrefix(style.clutterProps, "bones_skull");
            Sprite rack = FindByPrefix(style.clutterProps, "weapon_rack_broken");
            Sprite c0 = FindByPrefix(style.clutterProps, "candle_cluster_0");
            Sprite c1 = FindByPrefix(style.clutterProps, "candle_cluster_1");
            Sprite c2 = FindByPrefix(style.clutterProps, "candle_cluster_2");
            Sprite[] candleFrames = c0 != null && c1 != null && c2 != null ? new[] { c0, c1, c2 } : null;

            for (float x = -halfW + 3.1f; x <= halfW - 3.1f; x += 4.3f)
            {
                if (IsNearReserved(x, reservedX, 2.1f) || rng.NextDouble() > 0.62 * quality.propDensityScale) continue;
                double r = rng.NextDouble();
                Sprite prop = null;
                if (r < 0.24) prop = rng.NextDouble() < 0.5 ? crate0 : crate1;
                else if (r < 0.48) prop = rng.NextDouble() < 0.55 ? barrel0 : barrel1;
                else if (r < 0.64) prop = wood;
                else if (r < 0.80) prop = bones;
                else if (r < 0.90) prop = rack;
                else prop = c0;

                if (prop == null) continue;
                var sr = PlaceSprite(root, prop.name, prop, style.litSpriteMaterial,
                    new Vector2(x, FloorAt(template, x) + prop.bounds.extents.y - 0.02f), -4);
                if (sr == null) continue;

                if (style.contactShadow != null && prop != wood && prop != bones)
                    PlaceSprite(root, "Prop Shadow", style.contactShadow, style.litSpriteMaterial,
                        new Vector2(x, FloorAt(template, x) + 0.03f), -5, new Color(1f, 1f, 1f, 0.45f));

                if (prop == c0 && candleFrames != null)
                {
                    var sway = sr.gameObject.AddComponent<HangingSway>();
                    sway.Configure(0f, 1f, x, candleFrames, 6.5f);
                    var light = AshboundAtmosphere.CreatePointLight(sr.transform, "Candle Glow",
                        new Vector2(0f, 0.22f), new Color(1f, 0.72f, 0.36f), 0.75f, 0.15f, 2.4f, 0.6f);
                    sr.gameObject.AddComponent<TorchFlickerLight>().Configure(light, 0.75f, 2.4f, 0.14f, null, null, x);
                }
            }
        }

        private static List<float> CollectReservedZones(RoomTemplate template)
        {
            var xs = new List<float> { template.startingPosition.x, template.reward.x };
            if (template.warden != null) xs.Add(template.completionSeal.x);
            if (template.sockets != null)
            {
                foreach (var s in template.sockets)
                {
                    xs.Add(s.position.x);
                    xs.Add(s.arrival.x);
                }
            }
            return xs;
        }

        private static bool IsNearReserved(float x, List<float> reserved, float minDistance)
        {
            foreach (float rx in reserved)
                if (Mathf.Abs(x - rx) < minDistance) return true;
            return false;
        }

        private static float FloorAt(RoomTemplate template, float x)
        {
            float height = 0f;
            foreach (var mass in template.masonry)
                if (x > mass.Bounds.xMin && x < mass.Bounds.xMax && mass.Bounds.yMin <= 0f)
                    height = Mathf.Max(height, mass.Bounds.yMax);
            return height;
        }

        private static float CeilingAt(RoomTemplate template, float x)
        {
            float height = template.size.y;
            foreach (var mass in template.masonry)
                if (x > mass.Bounds.xMin && x < mass.Bounds.xMax && mass.Bounds.yMin > 0.01f)
                    height = Mathf.Min(height, mass.Bounds.yMin);
            return height;
        }

        private static bool OverlapsPlatform(RoomTemplate template, Vector2 pos, float margin)
        {
            foreach (var p in template.platforms)
            {
                var r = p.Bounds;
                if (pos.x >= r.xMin - margin && pos.x <= r.xMax + margin && pos.y >= r.yMin - margin && pos.y <= r.yMax + margin)
                    return true;
            }
            foreach (var p in template.upperRoute)
            {
                var r = p.Bounds;
                if (pos.x >= r.xMin - margin && pos.x <= r.xMax + margin && pos.y >= r.yMin - margin && pos.y <= r.yMax + margin)
                    return true;
            }
            return false;
        }

        private static SpriteRenderer PlaceSprite(
            Transform parent,
            string name,
            Sprite sprite,
            Material material,
            Vector2 pos,
            int order,
            Color? tint = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = material;
            sr.sortingOrder = order;
            sr.color = tint ?? Color.white;
            return sr;
        }
    }
}
