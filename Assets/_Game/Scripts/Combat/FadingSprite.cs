using UnityEngine;

namespace Ashbound.Combat
{
    public sealed class FadingSprite : MonoBehaviour
    {
        private SpriteRenderer view;
        private Color color;
        private Vector2 velocity;
        private float remaining, duration;
        public void Initialize(SpriteRenderer renderer, Vector2 motion, float lifetime)
        {
            view = renderer;
            color = view.color;
            velocity = motion;
            duration = remaining = lifetime;
        }
        private void Update()
        {
            remaining -= Time.deltaTime;
            if (remaining <= 0) { Destroy(gameObject); return; }
            transform.position += (Vector3)(velocity * Time.deltaTime);
            var tint = color;
            tint.a *= remaining / duration;
            view.color = tint;
        }
    }
}
