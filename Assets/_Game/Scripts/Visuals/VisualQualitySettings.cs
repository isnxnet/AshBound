using UnityEngine;

namespace Ashbound.Visuals
{
    public enum VisualQualityTier
    {
        Standard = 0,
        High = 1,
        Ultra = 2,
        Medium = 3,
    }

    [CreateAssetMenu(menuName = "Ashbound/Visual Quality Settings", fileName = "VisualQualitySettings")]
    public sealed class VisualQualitySettings : ScriptableObject
    {
        [System.Serializable]
        public struct QualityPreset
        {
            [Range(2, 6)] public int parallaxLayers;
            public bool enableFog;
            [Range(0, 2)] public int fogLayers;
            public bool enableLightShafts;
            public bool enableShadowCasters;
            public bool enableContactShadows;
            [Range(0.25f, 1.5f)] public float particleDensityMultiplier;
            [Range(0.35f, 1f)] public float propDensityScale;
            [Range(2, 20)] public int maxCombatLights;
            [Range(16, 160)] public int maxTransientVfx;
        }

        [SerializeField] private VisualQualityTier activeTier = VisualQualityTier.Ultra;

        [SerializeField] private QualityPreset standard = new()
        {
            parallaxLayers = 2,
            enableFog = false,
            fogLayers = 0,
            enableLightShafts = false,
            enableShadowCasters = false,
            enableContactShadows = true,
            particleDensityMultiplier = 0.45f,
            propDensityScale = 0.55f,
            maxCombatLights = 4,
            maxTransientVfx = 28,
        };

        [SerializeField] private QualityPreset high = new()
        {
            parallaxLayers = 4,
            enableFog = true,
            fogLayers = 1,
            enableLightShafts = true,
            enableShadowCasters = true,
            enableContactShadows = true,
            particleDensityMultiplier = 0.80f,
            propDensityScale = 0.85f,
            maxCombatLights = 8,
            maxTransientVfx = 64,
        };

        [SerializeField] private QualityPreset ultra = new()
        {
            parallaxLayers = 5,
            enableFog = true,
            fogLayers = 2,
            enableLightShafts = true,
            enableShadowCasters = true,
            enableContactShadows = true,
            particleDensityMultiplier = 1.0f,
            propDensityScale = 1.0f,
            maxCombatLights = 14,
            maxTransientVfx = 120,
        };

        private static VisualQualitySettings activeOverride;

        public VisualQualityTier ActiveTier
        {
            get => activeTier;
            set => activeTier = value;
        }

        public static VisualQualityTier CurrentTier => UI.GameSession.Enabled ? UI.GameSession.Settings.graphics :
            activeOverride != null ? activeOverride.activeTier : VisualQualityTier.Ultra;

        public static void RegisterActive(VisualQualitySettings settings)
        {
            if (settings != null)
                activeOverride = settings;
        }

        public QualityPreset Current => GetPreset(activeTier);

        public static QualityPreset ActivePreset => activeOverride != null
            ? activeOverride.GetPreset(CurrentTier)
            : new QualityPreset
            {
                parallaxLayers = 5,
                enableFog = true,
                fogLayers = 2,
                enableLightShafts = true,
                enableShadowCasters = true,
                enableContactShadows = true,
                particleDensityMultiplier = 1.0f,
                propDensityScale = 1.0f,
                maxCombatLights = 14,
                maxTransientVfx = 120,
            };

        public QualityPreset GetPreset(VisualQualityTier tier) => tier switch
        {
            VisualQualityTier.Standard => standard,
            VisualQualityTier.High => high,
            VisualQualityTier.Medium => new QualityPreset
            {
                parallaxLayers = 3, enableFog = true, fogLayers = 1, enableLightShafts = false,
                enableShadowCasters = true, enableContactShadows = true, particleDensityMultiplier = .63f,
                propDensityScale = .68f, maxCombatLights = 6, maxTransientVfx = 44
            },
            _ => ultra,
        };
    }
}
