using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ashbound.Visuals
{
    /// <summary>
    /// Subtle, restrained organic flicker and animated flame frames for physical light sources.
    /// </summary>
    public sealed class TorchFlickerLight : MonoBehaviour
    {
        [SerializeField] private Light2D targetLight;
        [SerializeField] private SpriteRenderer flameRenderer;
        [SerializeField] private Sprite[] flameFrames;
        [SerializeField, Min(0f)] private float baseIntensity = 1.45f;
        [SerializeField, Min(0f)] private float intensityAmplitude = 0.14f;
        [SerializeField, Min(0f)] private float baseOuterRadius = 5.2f;
        [SerializeField, Min(0f)] private float radiusAmplitude = 0.18f;
        [SerializeField, Min(0.1f)] private float flickerSpeed = 5.4f;
        [SerializeField, Min(1f)] private float flameFps = 9f;
        [SerializeField] private float phaseOffset;

        public void Configure(
            Light2D light2D,
            float intensity,
            float outerRadius,
            float amplitude = 0.14f,
            SpriteRenderer flame = null,
            Sprite[] frames = null,
            float seedOffset = 0f)
        {
            targetLight = light2D;
            baseIntensity = intensity;
            baseOuterRadius = outerRadius;
            intensityAmplitude = amplitude;
            radiusAmplitude = Mathf.Min(0.24f, outerRadius * 0.04f);
            flameRenderer = flame;
            flameFrames = frames;
            phaseOffset = seedOffset;
        }

        private void LateUpdate()
        {
            float t = Time.time + phaseOffset;
            if (targetLight != null)
            {
                float wave = Mathf.Sin(t * flickerSpeed) * 0.55f + Mathf.Sin(t * (flickerSpeed * 1.73f) + 1.3f) * 0.45f;
                targetLight.intensity = Mathf.Max(0.05f, baseIntensity + wave * intensityAmplitude);
                targetLight.pointLightOuterRadius = Mathf.Max(0.5f, baseOuterRadius + wave * radiusAmplitude);
            }

            if (flameRenderer != null && flameFrames != null && flameFrames.Length > 0)
            {
                int idx = Mathf.FloorToInt((Time.time + phaseOffset * 0.37f) * flameFps) % flameFrames.Length;
                if (idx < 0) idx += flameFrames.Length;
                if (flameFrames[idx] != null)
                    flameRenderer.sprite = flameFrames[idx];
            }
        }
    }
}
