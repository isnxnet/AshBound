using UnityEngine;

namespace Ashbound.Dungeon
{
    internal static class WalkwayArt
    {
        internal static void Build(DungeonRoomView room, RoomTemplate.Platform platform)
        {
            var style = room.environmentStyle;
            if (style == null) return;
            var template = room.Node.Template;
            Rect bounds = platform.Bounds;
            Sprite deck = platform.kind == PlatformKind.Iron ? style.ironWalkway : style.timberWalkway;
            float depth = platform.kind == PlatformKind.Iron ? 0.48f : 0.38f;
            Paint(room, "Walkway decking", deck, new(bounds.center.x, bounds.yMax - depth * 0.5f),
                new(bounds.width, depth), 1);

            int supports = Mathf.Clamp(Mathf.CeilToInt(bounds.width / 5f), 2, 5);
            for (int i = 0; i < supports; i++)
            {
                float x = Mathf.Lerp(bounds.xMin + 0.4f, bounds.xMax - 0.4f, (float)i / (supports - 1));
                bool suspended = platform.kind == PlatformKind.Suspended;
                float anchor = suspended ? template.size.y : 0f;
                FindAnchor(template.masonry);
                FindAnchor(template.platforms);
                float length = Mathf.Abs(bounds.yMin - anchor);
                if (length < 0.45f) continue;
                Sprite support = suspended ? style.chainLong :
                    platform.kind == PlatformKind.Iron ? style.walkwayPost : style.pillarColumn;
                Paint(room, suspended ? "Suspension chain" : "Walkway support", support,
                    new(x, (bounds.yMin + anchor) * 0.5f),
                    new(suspended ? 0.32f : platform.kind == PlatformKind.Iron ? 0.28f : 0.56f, length), -6);

                void FindAnchor(RoomTemplate.Platform[] pieces)
                {
                    foreach (var piece in pieces)
                    {
                        if (piece.OneWay || x <= piece.Bounds.xMin || x >= piece.Bounds.xMax) continue;
                        if (suspended && piece.Bounds.yMin >= bounds.yMax)
                            anchor = Mathf.Min(anchor, piece.Bounds.yMin);
                        else if (!suspended && piece.Bounds.yMax < bounds.yMin)
                            anchor = Mathf.Max(anchor, piece.Bounds.yMax);
                    }
                }
            }
        }

        private static void Paint(DungeonRoomView room, string name, Sprite sprite, Vector2 point, Vector2 size, int order)
        {
            if (sprite == null) return;
            var prop = new GameObject(name);
            prop.transform.SetParent(room.transform, false);
            prop.transform.localPosition = point;
            var renderer = prop.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = room.environmentStyle.litSpriteMaterial;
            renderer.sortingOrder = order;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = size;
        }
    }
}
