using System.Collections.Generic;
using UnityEngine;

namespace Ashbound.Dungeon
{
    public static class RoomGeometry
    {
        public static bool Clear(RoomTemplate template, Rect area, bool ignoreOneWay = false)
        {
            Rect interior = template.Interior;
            if (area.xMin < interior.xMin || area.xMax > interior.xMax ||
                area.yMin < interior.yMin || area.yMax > interior.yMax) return false;
            return ClearOf(template.masonry) && ClearOf(template.platforms) && ClearOf(template.upperRoute);

            bool ClearOf(RoomTemplate.Platform[] pieces)
            {
                foreach (var piece in pieces)
                    if ((!ignoreOneWay || !piece.OneWay) && piece.Bounds.Overlaps(area)) return false;
                return true;
            }
        }

        public static Rect Body(Vector2 feet, Vector2 size) =>
            new(feet.x - size.x * 0.5f, feet.y + 0.017f, size.x, size.y);

        public static bool Support(RoomTemplate template, Vector2 feet, float width, out RoomTemplate.Platform surface)
        {
            if (Find(template.platforms, out surface) || Find(template.masonry, out surface) ||
                Find(template.upperRoute, out surface)) return true;
            surface = new RoomTemplate.Platform { center = Vector2.down, size = new(template.size.x, 2f) };
            return feet.y >= -0.01f && feet.y < 0.13f && FitsWidth(surface.Bounds);

            bool Find(RoomTemplate.Platform[] pieces, out RoomTemplate.Platform match)
            {
                foreach (var piece in pieces)
                {
                    if (Mathf.Abs(feet.y - piece.Bounds.yMax) > 0.13f || !FitsWidth(piece.Bounds)) continue;
                    match = piece;
                    return true;
                }
                match = default;
                return false;
            }

            bool FitsWidth(Rect deck) => feet.x >= deck.xMin + width * 0.5f && feet.x <= deck.xMax - width * 0.5f;
        }

        public static bool OpenLine(RoomTemplate template, Vector2 from, Vector2 to)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to) * 3));
            for (int i = 0; i <= steps; i++)
            {
                var point = Vector2.Lerp(from, to, (float)i / steps);
                if (!Clear(template, new Rect(point - Vector2.one * 0.04f, Vector2.one * 0.08f), true)) return false;
            }
            return true;
        }

        public static List<Vector2> StandingSamples(RoomTemplate template, Vector2 bodySize, float spacing)
        {
            var result = new List<Vector2>();
            float margin = bodySize.x * 0.5f + 0.1f;
            Add(template.Interior.xMin, template.Interior.xMax, 0f);
            AddPieces(template.platforms);
            AddPieces(template.masonry);
            AddPieces(template.upperRoute);
            return result;

            void AddPieces(RoomTemplate.Platform[] pieces)
            {
                foreach (var piece in pieces)
                    Add(piece.Bounds.xMin, piece.Bounds.xMax, piece.Bounds.yMax);
            }

            void Add(float left, float right, float top)
            {
                int count = Mathf.CeilToInt((right - left - margin * 2) / spacing);
                if (count < 0 || right - left < margin * 2) return;
                for (int i = 0; i <= count; i++)
                {
                    var feet = new Vector2(Mathf.Lerp(left + margin, right - margin, count == 0 ? 0.5f : (float)i / count), top);
                    if (Clear(template, Body(feet, bodySize))) result.Add(feet);
                }
            }
        }
    }
}
