using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ashbound.Visuals
{
    [DisallowMultipleComponent, RequireComponent(typeof(Light2D))]
    public sealed class VisualLightPulse : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float period = 3.6f;
        [SerializeField, Range(0f, .5f)] private float intensityVariation = .12f;
        [SerializeField, Range(0f, .2f)] private float radiusVariation = .035f;
        [SerializeField, Range(0f, 1f)] private float phase;

        private Light2D lightSource;
        private float intensity, radius;

        private void OnEnable()
        {
            lightSource = GetComponent<Light2D>();
            intensity = lightSource.intensity;
            radius = lightSource.pointLightOuterRadius;
        }

        private void LateUpdate()
        {
            float wave = Mathf.Sin((UI.GamePause.CosmeticTime / period + phase) * (2f * Mathf.PI));
            float motion = UI.GameSession.Settings.reducedFlash ? .25f : 1f;
            lightSource.intensity = intensity * (1f + intensityVariation * wave * motion);
            if (lightSource.lightType == Light2D.LightType.Point)
                lightSource.pointLightOuterRadius = radius * (1f + radiusVariation * wave * motion);
        }

        private void OnDisable()
        {
            lightSource.intensity = intensity;
            if (lightSource.lightType == Light2D.LightType.Point)
                lightSource.pointLightOuterRadius = radius;
        }
    }
}
