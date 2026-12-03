using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace Ashbound.Visuals
{
    /// <summary>
    /// Builds pixel-crisp Tilemap masonry over existing BoxCollider2D terrain and places
    /// deterministic, clearance-aware dark-fantasy props and flickering 2D lights.
    /// </summary>
    public static class ModularTerrainBuilder
    {
        public readonly struct BlockRect
        {
            public readonly Rect Bounds;
            public readonly bool WalkableTop;
            public readonly bool IsBoundaryWall;

            public BlockRect(Vector2 center, Vector2 size, bool walkableTop, bool isBoundaryWall = false)
            {
                Bounds = new Rect(center - size * 0.5f, size);
                WalkableTop = walkableTop;
                IsBoundaryWall = isBoundaryWall;
            }
        }

        public static Tilemap CreateRoomTilemap(Transform parent, PrisonEnvironmentStyle style, IReadOnlyList<BlockRect> blocks, int seed)
        {
            if (style == null || style.topTiles == null || style.topTiles.Length == 0)
                return null;

            var gridGo = new GameObject("Terrain Grid");
            gridGo.transform.SetParent(parent, false);
            var grid = gridGo.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            var mapGo = new GameObject("Stone Tilemap");
            mapGo.transform.SetParent(gridGo.transform, false);
            var tilemap = mapGo.AddComponent<Tilemap>();
            var renderer = mapGo.AddComponent<TilemapRenderer>();
            renderer.sharedMaterial = style.litTerrainMaterial != null ? style.litTerrainMaterial : style.litSpriteMaterial;
            renderer.sortingOrder = 0;

            var filled = new HashSet<Vector2Int>();
            var walkableCells = new HashSet<Vector2Int>();
            var wallBoundaryCells = new HashSet<Vector2Int>();

            foreach (var block in blocks)
            {
                int xMin = Mathf.RoundToInt(block.Bounds.xMin);
                int xMax = Mathf.RoundToInt(block.Bounds.xMax) - 1;
                int yMin = Mathf.RoundToInt(block.Bounds.yMin);
                int yMax = Mathf.RoundToInt(block.Bounds.yMax) - 1;

                // Handle thin platforms (< 1 unit tall, e.g., 0.75u ledges) with aligned slab sprites so collision height matches visually.
                if (block.WalkableTop && block.Bounds.height < 0.99f && style.slabSprite != null)
                {
                    var slabGo = new GameObject("Platform Slab");
                    slabGo.transform.SetParent(parent, false);
                    slabGo.transform.localPosition = new Vector3(
                        block.Bounds.center.x,
                        block.Bounds.yMax - style.slabSprite.bounds.extents.y,
                        0f);
                    var sr = slabGo.AddComponent<SpriteRenderer>();
                    sr.sprite = style.slabSprite;
                    sr.sharedMaterial = style.litSpriteMaterial;
                    sr.drawMode = SpriteDrawMode.Tiled;
                    sr.size = new Vector2(block.Bounds.width, style.slabSprite.bounds.size.y);
                    sr.sortingOrder = 0;
                    if (VisualQualitySettings.ActivePreset.enableShadowCasters)
                        AddShadowCaster(slabGo);
                    continue;
                }

                for (int y = yMin; y <= yMax; y++)
                {
                    for (int x = xMin; x <= xMax; x++)
                    {
                        var cell = new Vector2Int(x, y);
                        filled.Add(cell);
                        if (block.WalkableTop && y == yMax)
                            walkableCells.Add(cell);
                        if (block.IsBoundaryWall)
                            wallBoundaryCells.Add(cell);
                    }
                }
            }

            foreach (var cell in filled)
            {
                bool hasUp = filled.Contains(new Vector2Int(cell.x, cell.y + 1));
                bool hasDown = filled.Contains(new Vector2Int(cell.x, cell.y - 1));
                bool hasLeft = filled.Contains(new Vector2Int(cell.x - 1, cell.y));
                bool hasRight = filled.Contains(new Vector2Int(cell.x + 1, cell.y));
                int h = HashCell(seed, cell.x, cell.y);

                TileBase chosen;
                if (!hasUp && walkableCells.Contains(cell))
                {
                    if (!hasLeft && style.topLeftTile != null) chosen = style.topLeftTile;
                    else if (!hasRight && style.topRightTile != null) chosen = style.topRightTile;
                    else chosen = Pick(style.topTiles, h);
                }
                else if (!hasDown && cell.y >= 0 && style.underTiles != null && style.underTiles.Length > 0 && !wallBoundaryCells.Contains(cell))
                {
                    chosen = Pick(style.underTiles, h);
                }
                else if (!hasLeft && style.wallLeftTile != null)
                {
                    chosen = style.wallLeftTile;
                }
                else if (!hasRight && style.wallRightTile != null)
                {
                    chosen = style.wallRightTile;
                }
                else if (hasUp && hasDown && hasLeft && hasRight && style.coreTiles != null && style.coreTiles.Length > 0)
                {
                    // Check 1-tile ring depth so surface masonry wraps one full tile thick before transitioning to deep core.
                    bool nearAir = !filled.Contains(new Vector2Int(cell.x, cell.y + 2))
                                   || !filled.Contains(new Vector2Int(cell.x - 2, cell.y))
                                   || !filled.Contains(new Vector2Int(cell.x + 2, cell.y));
                    chosen = nearAir ? Pick(style.bodyTiles, h) : Pick(style.coreTiles, h);
                }
                else
                {
                    chosen = Pick(style.bodyTiles, h);
                }

                tilemap.SetTile(new Vector3Int(cell.x, cell.y, 0), chosen);
            }

            tilemap.RefreshAllTiles();
            return tilemap;
        }

        public static SpriteRenderer SpawnParallaxBackdrop(
            Transform parent,
            string name,
            Sprite sprite,
            Material material,
            Player.CourseCamera cameraRig,
            Vector2 factor,
            Vector2 anchor,
            float width,
            int sortingOrder,
            Color tint,
            float height = 0f)
        {
            if (sprite == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = material;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(Mathf.Max(width, sprite.bounds.size.x), Mathf.Max(height, sprite.bounds.size.y));
            sr.sortingOrder = sortingOrder;
            sr.color = tint;
            if (cameraRig != null)
            {
                var parallax = go.AddComponent<ParallaxLayer>();
                parallax.Configure(cameraRig, factor, anchor);
            }
            else
            {
                go.transform.localPosition = new Vector3(anchor.x, anchor.y, 0f);
            }
            return sr;
        }

        public static SpriteRenderer SpawnFogBand(
            Transform parent,
            string name,
            Sprite fogSprite,
            Material fogMaterial,
            Vector2 center,
            float width,
            float height,
            int sortingOrder,
            Color tint)
        {
            if (fogSprite == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(center.x, center.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = fogSprite;
            sr.sharedMaterial = fogMaterial;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(Mathf.Max(width, fogSprite.bounds.size.x), height);
            sr.sortingOrder = sortingOrder;
            sr.color = tint;
            return sr;
        }

        public static SpriteRenderer SpawnLightShaft(
            Transform parent,
            string name,
            Sprite shaftSprite,
            Material shaftMaterial,
            Vector2 topCenter,
            float width,
            float height,
            float angleDeg,
            int sortingOrder,
            Color tint)
        {
            if (shaftSprite == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(topCenter.x, topCenter.y - height * 0.48f, 0f);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            go.transform.localScale = new Vector3(
                width / Mathf.Max(0.25f, shaftSprite.bounds.size.x),
                height / Mathf.Max(0.25f, shaftSprite.bounds.size.y),
                1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = shaftSprite;
            sr.sharedMaterial = shaftMaterial;
            sr.sortingOrder = sortingOrder;
            sr.color = tint;
            return sr;
        }

        public static SpriteRenderer SpawnHangingProp(
            Transform parent,
            string name,
            Sprite sprite,
            Material material,
            Vector2 topAnchor,
            int sortingOrder,
            float swayAmplitudeDeg,
            float swayFreq,
            float swayPhase,
            Color? tint = null,
            Sprite[] animFrames = null,
            float animFps = 6f)
        {
            if (sprite == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(topAnchor.x, topAnchor.y - sprite.bounds.extents.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = material;
            sr.sortingOrder = sortingOrder;
            sr.color = tint ?? Color.white;
            var sway = go.AddComponent<HangingSway>();
            sway.Configure(swayAmplitudeDeg, swayFreq, swayPhase, animFrames, animFps);
            return sr;
        }

        public static void SpawnTorch(
            Transform parent,
            PrisonEnvironmentStyle style,
            Vector2 position,
            Color lightColor,
            float intensity,
            float outerRadius,
            int seedIndex,
            bool withEmbers = true,
            int sortingOrder = -4)
        {
            if (style == null) return;
            var root = new GameObject($"Wall Torch {seedIndex}");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(position.x, position.y, 0f);

            if (style.torchSconce != null)
            {
                var sconce = new GameObject("Sconce");
                sconce.transform.SetParent(root.transform, false);
                var sr = sconce.AddComponent<SpriteRenderer>();
                sr.sprite = style.torchSconce;
                sr.sharedMaterial = style.litSpriteMaterial;
                sr.sortingOrder = sortingOrder;
            }

            SpriteRenderer flameSr = null;
            if (style.torchFlames != null && style.torchFlames.Length > 0)
            {
                var flameGo = new GameObject("Flame");
                flameGo.transform.SetParent(root.transform, false);
                flameGo.transform.localPosition = new Vector3(0f, 0.34f, 0f);
                flameSr = flameGo.AddComponent<SpriteRenderer>();
                flameSr.sprite = style.torchFlames[seedIndex % style.torchFlames.Length];
                flameSr.sharedMaterial = style.emissiveSpriteMaterial != null ? style.emissiveSpriteMaterial : style.litSpriteMaterial;
                flameSr.sortingOrder = sortingOrder + 1;
            }

            bool castShadows = VisualQualitySettings.ActivePreset.enableShadowCasters && seedIndex % 2 == 0;
            var light2D = AshboundAtmosphere.CreatePointLight(
                root.transform,
                "Torch Light",
                new Vector2(0f, 0.34f),
                lightColor,
                intensity,
                0.16f,
                outerRadius,
                0.66f,
                castShadows,
                0.28f,
                VisualQualitySettings.CurrentTier is VisualQualityTier.High or VisualQualityTier.Ultra ? style.normalMappedTorch : null);

            var flicker = root.AddComponent<TorchFlickerLight>();
            flicker.Configure(light2D, intensity, outerRadius, 0.14f, flameSr, style.torchFlames, seedIndex * 1.73f);

            if (withEmbers && (style.moteMaterial != null || style.particleAdditiveMaterial != null))
            {
                var embers = AshboundAtmosphere.CreateEmberEmitter(
                    root.transform,
                    new Vector2(0f, 0.42f),
                    new Color(1f, 0.85f, 0.45f, 1f),
                    new Color(0.85f, 0.3f, 0.12f, 0f),
                    style.moteMaterial != null ? style.moteMaterial : style.particleAdditiveMaterial,
                    7,
                    2.8f,
                    sortingOrder + 2);
                if (style.moteMaterial != null) AshboundAtmosphere.ApplyMoteAtlas(embers);
            }
        }

        public static void SpawnBrazier(
            Transform parent,
            PrisonEnvironmentStyle style,
            Vector2 floorPos,
            Color lightColor,
            float intensity,
            float outerRadius,
            int seedIndex,
            int sortingOrder = -2)
        {
            if (style == null || style.brazier == null) return;
            var root = new GameObject($"Brazier {seedIndex}");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(floorPos.x, floorPos.y + style.brazier.bounds.extents.y - 0.02f, 0f);

            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = style.brazier;
            sr.sharedMaterial = style.litSpriteMaterial;
            sr.sortingOrder = sortingOrder;

            SpriteRenderer flameSr = null;
            if (style.torchFlames != null && style.torchFlames.Length > 0)
            {
                var flameGo = new GameObject("Brazier Flame");
                flameGo.transform.SetParent(root.transform, false);
                flameGo.transform.localPosition = new Vector3(0f, 0.36f, 0f);
                flameGo.transform.localScale = new Vector3(1.25f, 1.15f, 1f);
                flameSr = flameGo.AddComponent<SpriteRenderer>();
                flameSr.sprite = style.torchFlames[seedIndex % style.torchFlames.Length];
                flameSr.sharedMaterial = style.emissiveSpriteMaterial != null ? style.emissiveSpriteMaterial : style.litSpriteMaterial;
                flameSr.sortingOrder = sortingOrder + 1;
            }

            var light2D = AshboundAtmosphere.CreatePointLight(
                root.transform,
                "Brazier Light",
                new Vector2(0f, 0.42f),
                lightColor,
                intensity,
                0.45f,
                outerRadius,
                0.52f);

            var flicker = root.AddComponent<TorchFlickerLight>();
            flicker.Configure(light2D, intensity, outerRadius, 0.16f, flameSr, style.torchFlames, seedIndex * 2.11f);

            if (style.particleAdditiveMaterial != null)
            {
                AshboundAtmosphere.CreateEmberEmitter(
                    root.transform,
                    new Vector2(0f, 0.48f),
                    new Color(1f, 0.8f, 0.42f, 1f),
                    new Color(0.85f, 0.28f, 0.1f, 0f),
                    style.particleAdditiveMaterial,
                    14,
                    4.6f,
                    sortingOrder + 2);
            }
        }

        public static void AddShadowCaster(GameObject target)
        {
            if (target == null) return;
            var caster = target.GetComponent<ShadowCaster2D>();
            if (caster == null) caster = target.AddComponent<ShadowCaster2D>();
            caster.castingOption = ShadowCaster2D.ShadowCastingOptions.CastShadow;
            caster.selfShadows = false;
        }

        private static TileBase Pick(TileBase[] items, int hash) =>
            items[Mathf.Abs(hash) % items.Length];

        private static int HashCell(int seed, int x, int y)
        {
            unchecked
            {
                int h = seed * 374761393;
                h ^= x * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= y * 224682251;
                return h ^ (h >> 16);
            }
        }
    }
}
