using UnityEngine;

namespace Ashbound.Combat
{
    public sealed class SlashEffect : MonoBehaviour
    {
        private SpriteRenderer rendererComponent;
        private Sprite[] frames;
        private float duration;
        private float elapsed;
        private Color baseColor;
        private bool active;

        public void Setup(SpriteRenderer targetRenderer)
        {
            rendererComponent = targetRenderer;
            if (rendererComponent != null)
                rendererComponent.enabled = false;
        }

        public void Play(
            Sprite[] sequence,
            Vector2 position,
            float angleDegrees,
            Vector2 targetWorldSize,
            bool flipY,
            float playDuration,
            Color tint)
        {
            if (rendererComponent == null || sequence == null || sequence.Length == 0 || sequence[0] == null)
                return;

            frames = sequence;
            duration = Mathf.Max(0.04f, playDuration);
            elapsed = 0f;
            baseColor = tint;
            active = true;

            Transform t = rendererComponent.transform;
            t.position = position;
            t.rotation = Quaternion.Euler(0f, 0f, angleDegrees);
            Sprite first = sequence[0];
            Vector2 spriteSize = first.bounds.size;
            t.localScale = new Vector3(
                targetWorldSize.x / Mathf.Max(0.01f, spriteSize.x),
                targetWorldSize.y / Mathf.Max(0.01f, spriteSize.y),
                1f);

            rendererComponent.sprite = first;
            rendererComponent.flipY = flipY;
            rendererComponent.color = baseColor;
            rendererComponent.enabled = true;
        }

        public void Stop()
        {
            active = false;
            if (rendererComponent != null)
                rendererComponent.enabled = false;
        }

        private void Update()
        {
            if (!active || rendererComponent == null || frames == null || frames.Length == 0)
                return;

            elapsed += Time.deltaTime;
            float progress = elapsed / duration;
            if (progress >= 1f)
            {
                Stop();
                return;
            }

            int index = Mathf.Clamp(Mathf.FloorToInt(progress * frames.Length), 0, frames.Length - 1);
            if (frames[index] != null)
                rendererComponent.sprite = frames[index];

            Color c = baseColor;
            if (progress > 0.65f)
                c.a *= Mathf.Clamp01((1f - progress) / 0.35f);
            rendererComponent.color = c;
        }
    }
}
