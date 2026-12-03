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
                float swell = (Mathf.PerlinNoise(t * flickerSpeed * .18f, phaseOffset + .7f) - .5f) * 2f;
                float flutter = (Mathf.PerlinNoise(phaseOffset * .41f, t * .91f + 1f) - .5f) * .45f;
                float quiet = UI.GameSession.Settings.reducedFlash ? .38f : 1f;
                targetLight.intensity = Mathf.Max(.05f, baseIntensity * .91f + (swell + flutter) * intensityAmplitude * quiet * .7f);
                targetLight.pointLightOuterRadius = Mathf.Max(.5f, baseOuterRadius + swell * radiusAmplitude * .45f);
            }

            if (flameRenderer != null && flameFrames != null && flameFrames.Length > 0)
            {
                float stepping = Time.time * flameFps * .73f + phaseOffset * 1.93f;
                float drift = Mathf.PerlinNoise(stepping * .18f, phaseOffset + 2.8f);
                int idx = Mathf.FloorToInt(Mathf.Repeat(stepping + drift * 1.7f, flameFrames.Length));
                if (flameFrames[idx] != null && flameRenderer.sprite != flameFrames[idx]) flameRenderer.sprite = flameFrames[idx];
            }
        }
    }
}
