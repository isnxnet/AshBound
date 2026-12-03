using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ashbound.Visuals
{
    /// <summary>
    /// Centralized helpers for URP 2D lighting, player rim visibility, dust motes, and pixel-art emitters.
    /// </summary>
    public static class AshboundAtmosphere
    {
        public static Light2D EnsureGlobalLight(Transform parent, Color color, float intensity)
        {
            var existing = Object.FindAnyObjectByType<Light2D>();
            foreach (var light in Object.FindObjectsByType<Light2D>())
            {
                if (light.lightType == Light2D.LightType.Global)
                {
                    light.color = color;
                    light.intensity = intensity;
                    return light;
                }
            }

            var go = new GameObject("Global Light 2D");
            if (parent != null) go.transform.SetParent(parent, false);
            var global = go.AddComponent<Light2D>();
            global.lightType = Light2D.LightType.Global;
            global.color = color;
            global.intensity = intensity;
            return global;
        }

        public static Light2D CreatePointLight(
            Transform parent,
            string name,
            Vector2 localPos,
            Color color,
            float intensity,
            float innerRadius,
            float outerRadius,
            float falloff = 0.55f,
            bool shadows = false,
            float shadowIntensity = 0.5f,
            Light2D authored = null)
        {
            var go = authored != null ? Object.Instantiate(authored.gameObject) : new GameObject();
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
            var light = authored != null ? go.GetComponent<Light2D>() : go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightInnerRadius = innerRadius;
            light.pointLightOuterRadius = outerRadius;
            light.falloffIntensity = falloff;
            light.shadowsEnabled = shadows;
            light.shadowIntensity = shadowIntensity;
            light.shadowSoftness = .32f;
            return light;
        }

        public static Light2D EnsurePlayerVisibilityLight(Transform playerRoot)
        {
            if (playerRoot == null) return null;
            var existing = playerRoot.Find("Player Visibility Light");
            if (existing != null && existing.TryGetComponent<Light2D>(out var light))
                return light;

            return CreatePointLight(
                playerRoot,
                "Player Visibility Light",
                new Vector2(0f, 0.95f),
                new Color(1f, 0.87f, 0.72f),
                0.42f,
                0.45f,
                3.8f,
                0.65f);
        }

        public static void ConfigureCameraPostProcessing(Camera camera, VolumeProfile profile = null)
        {
            if (camera == null) return;
            camera.allowHDR = true;
            camera.allowMSAA = false;
            camera.allowDynamicResolution = false;

            if (camera.TryGetComponent<UniversalAdditionalCameraData>(out var urpCam))
                urpCam.renderPostProcessing = true;

            if (profile != null && Object.FindAnyObjectByType<Volume>() == null)
            {
                var volGo = new GameObject("Atmosphere Volume");
                volGo.transform.SetParent(camera.transform, false);
                var vol = volGo.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.priority = 1f;
                vol.sharedProfile = profile;
            }
        }

        public static ParticleSystem CreateEmberEmitter(
            Transform parent,
            Vector2 localPos,
            Color startColor,
            Color endColor,
            Material particleMaterial,
            int maxParticles = 14,
            float rate = 4.5f,
            int sortingOrder = 9)
        {
            var go = new GameObject("Embers");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.duration = 2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.95f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03125f, 0.0625f);
            main.startColor = startColor;
            float density = VisualQualitySettings.ActivePreset.particleDensityMultiplier;
            main.maxParticles = Mathf.Max(4, Mathf.RoundToInt(maxParticles * density));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.18f;

            var emission = ps.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(rate * density * .24f, rate * density * .7f);

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.rotation = new Vector3(-90f, 0, 0);
            shape.angle = 19f;
            shape.radius = .10f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(startColor, 0f), new GradientColorKey(endColor, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.76f, .14f), new GradientAlphaKey(.45f, 0.5f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = grad;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = .18f;
            noise.frequency = .7f;
            noise.scrollSpeed = .11f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (particleMaterial != null) renderer.sharedMaterial = particleMaterial;
            renderer.sortingOrder = sortingOrder;
            ps.Play();
            return ps;
        }

        public static ParticleSystem CreateAmbientDustEmitter(
            Transform parent,
            Rect roomArea,
            Color tint,
            Material particleMaterial,
            int maxParticles = 28,
            int sortingOrder = 14)
        {
            var go = new GameObject("Atmospheric Dust");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(roomArea.center.x, roomArea.center.y, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.duration = 4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03125f, 0.0625f);
            main.startColor = tint;
            float density = VisualQualitySettings.ActivePreset.particleDensityMultiplier;
            main.maxParticles = Mathf.Max(6, Mathf.RoundToInt(maxParticles * density));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.02f;

            var emission = ps.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(1.35f * density, 3.7f * density);

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(Mathf.Max(4f, roomArea.width - 2f), Mathf.Max(4f, roomArea.height - 2f), 0.1f);

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(tint, 0f), new GradientColorKey(tint, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.42f, 0.35f), new GradientAlphaKey(0.35f, 0.7f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = grad;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = .14f;
            noise.frequency = .39f;
            noise.scrollSpeed = .08f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (particleMaterial != null) renderer.sharedMaterial = particleMaterial;
            renderer.sortingOrder = sortingOrder;
            ps.Play();
            return ps;
        }

        public static ParticleSystem CreateShaftDustEmitter(
            Transform parent,
            Vector2 topCenter,
            float width,
            float height,
            Color tint,
            Material particleMaterial,
            int sortingOrder = 11)
        {
            var go = new GameObject("Shaft Dust Motes");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(topCenter.x, topCenter.y - height * 0.45f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            float density = VisualQualitySettings.ActivePreset.particleDensityMultiplier;
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.duration = 4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 4.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.22f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03125f, 0.0625f);
            main.startColor = tint;
            main.maxParticles = Mathf.Max(4, Mathf.RoundToInt(14 * density));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.03f;

            var emission = ps.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(.65f * density, 2.1f * density);

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(Mathf.Max(0.8f, width * 0.7f), Mathf.Max(1.5f, height * 0.75f), 0.1f);

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(tint, 0f), new GradientColorKey(tint, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.62f, 0.35f), new GradientAlphaKey(0.55f, 0.7f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = grad;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.16f;
            noise.frequency = 0.65f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (particleMaterial != null) renderer.sharedMaterial = particleMaterial;
            renderer.sortingOrder = sortingOrder;
            ps.Play();
            return ps;
        }

        internal static void ApplyMoteAtlas(ParticleSystem particles)
        {
            var sheet = particles.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = 4;
            sheet.numTilesY = 1;
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, .999f);
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
        }

        public static ParticleSystem CreateWaterDripEmitter(
            Transform parent,
            Vector2 ceilingPos,
            Color tint,
            Material particleMaterial,
            int sortingOrder = 8)
        {
            var go = new GameObject("Water Drip");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(ceilingPos.x, ceilingPos.y, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            float density = VisualQualitySettings.ActivePreset.particleDensityMultiplier;
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.duration = 2.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03125f, 0.048f);
            main.startColor = tint;
            main.maxParticles = Mathf.Max(2, Mathf.RoundToInt(6 * density));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.75f;

            var emission = ps.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(.16f * density, .75f * density);

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.45f, 0.1f, 0.1f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (particleMaterial != null) renderer.sharedMaterial = particleMaterial;
            renderer.sortingOrder = sortingOrder;
            ps.Play();
            return ps;
        }
    }
}
