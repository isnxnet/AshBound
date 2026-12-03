using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ashbound.Visuals
{
    /// <summary>Pools short-lived dynamic 2D point lights for combat, projectiles, relics, and boss impacts.</summary>
    public sealed class CombatLightPool : MonoBehaviour
    {
        private sealed class LightEntry
        {
            public GameObject Host;
            public Light2D Light;
            public float StartTime;
            public float Duration;
            public float PeakIntensity;
            public float BaseOuterRadius;
            public float ExpandScale;
            public bool Active;
        }

        private static readonly List<CombatLightPool> Pools = new(4);
        private readonly List<LightEntry> entries = new(16);

        private void OnEnable()
        {
            if (!Pools.Contains(this))
                Pools.Add(this);
        }

        private void OnDisable() => Pools.Remove(this);

        public static CombatLightPool Ensure(Transform parent = null)
        {
            for (int i = Pools.Count - 1; i >= 0; i--)
            {
                if (Pools[i] != null && Pools[i].isActiveAndEnabled)
                    return Pools[i];
                if (Pools[i] == null)
                    Pools.RemoveAt(i);
            }

            var host = new GameObject("Combat Light Pool");
            if (parent != null)
                host.transform.SetParent(parent, false);
            return host.AddComponent<CombatLightPool>();
        }

        public static void SpawnBurst(
            Vector2 position,
            Color color,
            float intensity,
            float innerRadius,
            float outerRadius,
            float duration,
            float expandScale = 1.25f,
            Transform fallbackParent = null)
        {
            if (intensity <= 0.01f || duration <= 0.01f)
                return;
            Ensure(fallbackParent).Burst(position, color, intensity, innerRadius, outerRadius, duration, expandScale);
        }

        public void Burst(
            Vector2 position,
            Color color,
            float intensity,
            float innerRadius,
            float outerRadius,
            float duration,
            float expandScale = 1.25f)
        {
            int cap = Mathf.Max(2, VisualQualitySettings.ActivePreset.maxCombatLights);
            var slot = AcquireSlot(cap);
            if (slot == null)
                return;

            slot.Host.transform.position = new Vector3(position.x, position.y, 0f);
            slot.Light.color = color;
            intensity *= UI.GameSession.Settings.reducedFlash ? .25f : .64f;
            outerRadius *= .86f;
            slot.Light.intensity = intensity;
            slot.Light.pointLightInnerRadius = Mathf.Max(0.05f, innerRadius);
            slot.Light.pointLightOuterRadius = Mathf.Max(innerRadius + 0.25f, outerRadius);
            slot.StartTime = UI.GamePause.CosmeticTime;
            slot.Duration = Mathf.Max(0.04f, duration);
            slot.PeakIntensity = intensity;
            slot.BaseOuterRadius = slot.Light.pointLightOuterRadius;
            slot.ExpandScale = Mathf.Max(0.8f, expandScale);
            slot.Active = true;
            slot.Host.SetActive(true);
        }

        private LightEntry AcquireSlot(int cap)
        {
            LightEntry oldest = null;
            float oldestTime = float.MaxValue;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (!e.Active)
                    return e;
                if (e.StartTime < oldestTime)
                {
                    oldestTime = e.StartTime;
                    oldest = e;
                }
            }

            if (entries.Count < cap)
            {
                var go = new GameObject($"CombatLight_{entries.Count}");
                go.transform.SetParent(transform, false);
                var light = go.AddComponent<Light2D>();
                light.lightType = Light2D.LightType.Point;
                light.falloffIntensity = 0.55f;
                light.overlapOperation = Light2D.OverlapOperation.Additive;
                var created = new LightEntry { Host = go, Light = light };
                entries.Add(created);
                return created;
            }

            return oldest;
        }

        private void LateUpdate()
        {
            float now = UI.GamePause.CosmeticTime;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (!e.Active)
                    continue;
                float t = (now - e.StartTime) / e.Duration;
                if (t >= 1f)
                {
                    e.Active = false;
                    e.Host.SetActive(false);
                    continue;
                }

                float fade = 1f - t;
                e.Light.intensity = e.PeakIntensity * fade * fade;
                e.Light.pointLightOuterRadius = e.BaseOuterRadius * Mathf.Lerp(1f, e.ExpandScale, t);
            }
        }
    }
}
