using UnityEngine;

namespace Ashbound.UI
{
    public static class SpritePreview
    {
        public static void Draw(Sprite sprite, Rect available)
        {
            if (sprite == null) return;
            Rect source = sprite.textureRect;
            float factor = Mathf.Min(available.width / source.width, available.height / source.height);
            var target = new Rect(available.center.x - source.width * factor * 0.5f,
                available.center.y - source.height * factor * 0.5f, source.width * factor, source.height * factor);
            var uv = new Rect(source.x / sprite.texture.width, source.y / sprite.texture.height,
                source.width / sprite.texture.width, source.height / sprite.texture.height);
            GUI.DrawTextureWithTexCoords(target, sprite.texture, uv);
        }
    }
}
