using Ashbound.Combat;
using UnityEngine;

namespace Ashbound.Visuals
{
    [CreateAssetMenu(menuName = "Ashbound/Visual Effect Cue")]
    public sealed class VisualEffectCue : ScriptableObject
    {
        [ColorUsage(true, true)] public Color tint = new(1f, .72f, .42f, 1f);
        public Sprite particleSprite;
        [Range(0, 16)] public int sparks = 8;
        [Min(0f)] public float speed = 5f;
        [Min(.04f)] public float duration = .22f;
        [Min(0f)] public float sparkScale = .85f;
        [Min(0f)] public float ringScale = 1.5f;
        [Min(0f)] public float lightIntensity = 1.6f;
        [Min(.25f)] public float lightRadius = 3.6f;

        public void Play(Vector2 position, Vector2 direction, float strength = 1f)
        {
            if (strength <= 0f) return;

            if (sparks > 0 && sparkScale > 0f)
                AshboundCombatVfx.BurstSparks(position, tint, sparks, speed * .35f, speed,
                    sparkScale * strength, duration, direction, 1.2f, particleShape: particleSprite);
            if (ringScale > 0f)
                AshboundCombatVfx.ExpandingRing(position, tint, .34f, ringScale * strength, duration);
            CombatLightPool.SpawnBurst(position, tint, lightIntensity * strength, .15f, lightRadius, duration);
        }
    }
}
