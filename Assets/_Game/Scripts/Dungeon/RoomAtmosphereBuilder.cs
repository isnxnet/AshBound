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
            var rng = new System.Random(seed);

            if (cameraRig != null && style.volumeProfile != null)
                AshboundAtmosphere.ConfigureCameraPostProcessing(cameraRig.GetComponent<Camera>(), style.volumeProfile);

            // 1. Global 2D lighting tailored to level depth and special room mood
            (Color globalCol, float globalInt) = ResolveGlobalLight(node.Kind, levelIdx);
            AshboundAtmosphere.EnsureGlobalLight(view.transform, globalCol, globalInt);

            // 2. Multi-layer parallax backdrops (far cavernous vaults + mid Gothic prison bays)
            float spanWidth = Mathf.Max(46f, template.size.x * 1.45f);
            Color levelTint = node.Level != null ? node.Level.atmosphere : Color.white;
            Color farTint = ResolveBackdropTint(node.Kind, levelTint, true);
            Color midTint = ResolveBackdropTint(node.Kind, levelTint, false);

            var parallaxRoot = new GameObject("Parallax Layers").transform;
            parallaxRoot.SetParent(view.transform, false);

            ModularTerrainBuilder.SpawnParallaxBackdrop(
                parallaxRoot,
                "Far Cavern Parallax",
                style.parallaxFar,
                style.litSpriteMaterial,
                cameraRig,
                new Vector2(0.055f, 0.025f),
                new Vector2(0f, 5.8f),
                spanWidth,
                -55,
                farTint);

            ModularTerrainBuilder.SpawnParallaxBackdrop(
                parallaxRoot,
                "Mid Prison Parallax",
                style.parallaxMid,
                style.litSpriteMaterial,
                cameraRig,
                new Vector2(0.135f, 0.055f),
                new Vector2(0f, 5.5f),
                spanWidth,
                -35,
                midTint);

            // 3. Modular 32x32 normal-mapped Tilemap terrain
            ModularTerrainBuilder.CreateRoomTilemap(view.transform, style, terrainBlocks, seed);

            // 4. Deterministic room decorations respecting doors, stations, platforms, and floor clearance
            var decorRoot = new GameObject("Room Decorations").transform;
            decorRoot.SetParent(view.transform, false);

            var reservedX = CollectReservedZones(template);
            float halfW = template.size.x * 0.5f;

            // Back-wall pillars & recessed cell doors along clean spans
            float step = node.Kind == RoomKind.Final ? 6.2f : 5.2f;
            int slotIndex = 0;
            for (float x = -halfW + 3.2f; x <= halfW - 3.2f; x += step)
            {
                slotIndex++;
                if (IsNearReserved(x, reservedX, 2.0f)) continue;

                float roll = (float)rng.NextDouble();
                if (node.Kind == RoomKind.Final)
                {
                    if (style.pillarColumn != null && slotIndex % 2 == 1)
                        PlaceSprite(decorRoot, "Chamber Pillar", style.pillarColumn, style.litSpriteMaterial,
                            new Vector2(x, style.pillarColumn.bounds.extents.y), -12);
                    if (style.bannerWarden != null && slotIndex % 2 == 0)
                        PlaceSprite(decorRoot, "Warden Banner", style.bannerWarden, style.litSpriteMaterial,
                            new Vector2(x, 4.35f), -10);
                }
                else if (node.Kind == RoomKind.Combat || node.Kind == RoomKind.Start)
                {
                    bool cellBias = levelIdx == 1 || levelIdx == 2;
                    bool bannerBias = levelIdx >= 3;
                    if (roll < 0.38f && style.pillarColumn != null)
                    {
                        PlaceSprite(decorRoot, "Stone Pillar", style.pillarColumn, style.litSpriteMaterial,
                            new Vector2(x, style.pillarColumn.bounds.extents.y), -12);
                    }
                    else if ((roll < 0.72f || (cellBias && roll < 0.85f)) && style.cellDoorBg != null)
                    {
                        PlaceSprite(decorRoot, "Cell Grate", style.cellDoorBg, style.litSpriteMaterial,
                            new Vector2(x, style.cellDoorBg.bounds.extents.y), -11);
                    }
                    else if (bannerBias && style.bannerTattered != null)
                    {
                        PlaceSprite(decorRoot, "Tattered Banner", style.bannerTattered, style.litSpriteMaterial,
                            new Vector2(x, 4.1f), -10);
                    }
                }
            }

            // Hanging chains from ceiling and underneath platforms
            if (style.chainLong != null && style.chainShort != null)
            {
                for (float x = -halfW + 2.4f; x <= halfW - 2.4f; x += 4.6f)
                {
                    if (rng.NextDouble() > (levelIdx >= 3 ? 0.65 : 0.42)) continue;
                    Sprite chain = rng.NextDouble() < 0.5 ? style.chainLong : style.chainShort;
                    PlaceSprite(decorRoot, "Ceiling Chain", chain, style.litSpriteMaterial,
                        new Vector2(x, template.size.y - chain.bounds.extents.y), -8);
                }

                foreach (var plat in template.platforms)
                {
                    if (plat.size.x < 2.2f || style.chainShort == null) continue;
                    float cx = plat.center.x + ((float)rng.NextDouble() - 0.5f) * (plat.size.x * 0.4f);
                    float bottomY = plat.center.y - plat.size.y * 0.5f;
                    if (bottomY < 1.8f) continue;
                    PlaceSprite(decorRoot, "Platform Chain", style.chainShort, style.litSpriteMaterial,
                        new Vector2(cx, bottomY - style.chainShort.bounds.extents.y + 0.05f), -8);
                }

                // Restrained foreground chains near side margins (never obscuring center combat!)
                if (style.fgChain != null)
                {
                    PlaceSprite(decorRoot, "Foreground Chain L", style.fgChain, style.litSpriteMaterial,
                        new Vector2(-halfW + 1.35f, template.size.y - style.fgChain.bounds.extents.y), 16,
                        new Color(0.55f, 0.56f, 0.68f, 0.85f));
                    if (template.size.x >= 26f)
                        PlaceSprite(decorRoot, "Foreground Chain R", style.fgChain, style.litSpriteMaterial,
                            new Vector2(halfW - 1.35f, template.size.y - style.fgChain.bounds.extents.y), 16,
                            new Color(0.55f, 0.56f, 0.68f, 0.85f));
                }
            }

            // Floor rubble accents away from doors and stations
            if (style.rubble != null && style.rubble.Length > 0)
            {
                for (float x = -halfW + 2.5f; x <= halfW - 2.5f; x += 3.8f)
                {
                    if (IsNearReserved(x, reservedX, 1.8f) || rng.NextDouble() > 0.45) continue;
                    Sprite r = style.rubble[rng.Next(style.rubble.Length)];
                    PlaceSprite(decorRoot, "Stone Rubble", r, style.litSpriteMaterial,
                        new Vector2(x, r.bounds.extents.y - 0.02f), -2);
                }
            }

            // 5. Physical light sources (wall torches & braziers + special room accent lights)
            Color torchCol = ResolveTorchColor(node.Kind, levelIdx);
            float torchInt = node.Kind == RoomKind.Merchant ? 1.75f :
                node.Kind == RoomKind.Final ? 1.85f : 1.55f;
            float torchRadius = node.Kind == RoomKind.Final ? 7.2f : 5.8f;

            for (int i = 0; i < template.lanterns.Length; i++)
            {
                Vector2 pt = template.lanterns[i];
                if (OverlapsPlatform(template, pt, 0.35f)) pt.y += 1.45f;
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

            // Special room hero lighting over stations & chests
            AddSpecialRoomAccentLights(decorRoot, template, node.Kind);

            // 6. Atmospheric dust motes
            if (style.particleAlphaMaterial != null)
            {
                Color dustColor = node.Kind switch
                {
                    RoomKind.Rest => new Color(0.55f, 0.92f, 0.84f, 0.45f),
                    RoomKind.Forge => new Color(0.76f, 0.58f, 0.98f, 0.45f),
                    RoomKind.Merchant => new Color(1f, 0.84f, 0.62f, 0.45f),
                    _ => new Color(0.75f, 0.78f, 0.92f, 0.35f)
                };
                AshboundAtmosphere.CreateAmbientDustEmitter(
                    decorRoot,
                    new Rect(-halfW, 0f, template.size.x, template.size.y),
                    dustColor,
                    style.particleAlphaMaterial,
                    node.Kind == RoomKind.Final ? 36 : 24);
            }
        }

        private static void AddSpecialRoomAccentLights(Transform parent, RoomTemplate template, RoomKind kind)
        {
            Vector2 pos = template.reward + Vector2.up * 1.15f;
            switch (kind)
            {
                case RoomKind.Merchant:
                    AshboundAtmosphere.CreatePointLight(parent, "Merchant Canopy Light", pos + Vector2.up * 0.4f,
                        new Color(1f, 0.76f, 0.45f), 1.85f, 0.7f, 6.4f, 0.48f);
                    break;
                case RoomKind.Treasure:
                    AshboundAtmosphere.CreatePointLight(parent, "Vault Gold Light", pos,
                        new Color(1f, 0.82f, 0.42f), 1.75f, 0.5f, 5.4f, 0.52f);
                    break;
                case RoomKind.Forge:
                    var forgeLight = AshboundAtmosphere.CreatePointLight(parent, "Forge Arcane Light", pos,
                        new Color(0.72f, 0.46f, 1f), 1.95f, 0.55f, 6.2f, 0.5f);
                    parent.gameObject.AddComponent<TorchFlickerLight>().Configure(forgeLight, 1.95f, 6.2f, 0.18f, null, null, 3.1f);
                    break;
                case RoomKind.Rest:
                    AshboundAtmosphere.CreatePointLight(parent, "Refuge Shrine Light", pos,
                        new Color(0.45f, 0.95f, 0.82f), 1.85f, 0.6f, 6.5f, 0.48f);
                    break;
                case RoomKind.Exit:
                    AshboundAtmosphere.CreatePointLight(parent, "Descent Seal Light", pos,
                        new Color(0.42f, 0.85f, 0.88f), 1.65f, 0.5f, 5.5f, 0.52f);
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
