using Ashbound.Combat;
using Ashbound.Visuals;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ashbound.Enemies
{
    /// <summary>
    /// Enhances The Warden with phase-reactive armor furnace lighting, Phase II/III transition bursts,
    /// heavy movement dust, and a cinematic defeat collapse effect.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WardenVfxDriver : MonoBehaviour
    {
        private CombatHealth health;
        private Light2D auraLight;
        private int lastStage = 1;
        private float nextAmbientAt;
        private bool defeated;
        private float prevX;

        private void Awake()
        {
            health = GetComponent<CombatHealth>();
            Transform aura = transform.Find("Warden Aura Light");
            if (aura != null) auraLight = aura.GetComponent<Light2D>();
            if (health != null) health.Died += OnDefeated;
            prevX = transform.position.x;
        }

        private void OnDestroy()
        {
            if (health != null) health.Died -= OnDefeated;
        }

        private void Update()
        {
            if (defeated || health == null || !health.Alive)
                return;

            float ratio = health.maximum > 0 ? health.Current / (float)health.maximum : 1f;
            int stage = ratio <= 0.34f ? 3 : (ratio <= 0.67f ? 2 : 1);

            if (stage > lastStage)
            {
                lastStage = stage;
                TriggerPhaseTransitionBurst(stage);
            }

            if (auraLight != null)
            {
                (Color targetCol, float targetInt, float targetRad) = stage switch
                {
                    3 => (new Color(1f, 0.28f, 0.42f), 2.10f + Mathf.Sin(Time.time * 9f) * 0.16f, 8.2f),
                    2 => (new Color(1f, 0.42f, 0.20f), 1.55f + Mathf.Sin(Time.time * 6f) * 0.12f, 7.2f),
                    _ => (new Color(1f, 0.56f, 0.28f), 1.15f + Mathf.Sin(Time.time * 4f) * 0.08f, 6.2f),
                };
                float lerp = 1f - Mathf.Exp(-4f * Time.deltaTime);
                auraLight.color = Color.Lerp(auraLight.color, targetCol, lerp);
                auraLight.intensity = Mathf.Lerp(auraLight.intensity, targetInt, lerp);
                auraLight.pointLightOuterRadius = Mathf.Lerp(auraLight.pointLightOuterRadius, targetRad, lerp);
            }

            float dx = Mathf.Abs(transform.position.x - prevX);
            prevX = transform.position.x;

            if (Time.time >= nextAmbientAt)
            {
                nextAmbientAt = Time.time + (stage == 3 ? 0.12f : 0.24f);
                Vector2 core = (Vector2)transform.position + Vector2.up * 1.9f;
                if (stage >= 2)
                    AshboundCombatVfx.BurstSparks(core + Random.insideUnitCircle * 0.9f,
                        stage == 3 ? new Color(1f, 0.32f, 0.48f) : new Color(1f, 0.56f, 0.22f),
                        3, 0.6f, 1.8f, 0.85f, 0.36f, Vector2.up, 0.6f, 0.8f);

                if (dx > 0.04f && transform.position.y < 1.5f)
                    AshboundCombatVfx.BurstSparks((Vector2)transform.position + Vector2.up * 0.12f,
                        new Color(0.62f, 0.58f, 0.66f, 0.7f), 2, 0.8f, 2.2f, 1.0f, 0.26f, Vector2.up, 0.4f, -4f);
            }
        }

        private void TriggerPhaseTransitionBurst(int stage)
        {
            Vector2 center = (Vector2)transform.position + Vector2.up * 1.8f;
            Color col = stage == 3 ? new Color(1f, 0.28f, 0.45f) : new Color(1f, 0.56f, 0.22f);
            AshboundCombatVfx.ExpandingRing(center, col, 0.6f, 3.8f, 0.34f);
            AshboundCombatVfx.BurstSparks(center, new Color(1f, 0.86f, 0.48f), 16, 3.0f, 8.2f, 1.3f, 0.42f, Vector2.up, 0.2f, -5.0f);
            CombatLightPool.SpawnBurst(center, col, 2.6f, 0.6f, 6.8f, 0.36f, 1.45f);
        }

        private void OnDefeated()
        {
            defeated = true;
            Vector2 center = (Vector2)transform.position + Vector2.up * 1.7f;
            AshboundCombatVfx.ExpandingRing(center, new Color(1f, 0.72f, 0.38f), 0.7f, 4.8f, 0.45f);
            AshboundCombatVfx.ExpandingRing(center, new Color(1f, 0.35f, 0.45f), 0.5f, 3.4f, 0.35f);
            AshboundCombatVfx.BurstSparks(center, new Color(1f, 0.84f, 0.42f), 16, 2.8f, 8.5f, 1.35f, 0.52f, Vector2.up, 0.35f, -4.5f);
            CombatLightPool.SpawnBurst(center, new Color(1f, 0.70f, 0.34f), 3.2f, 0.8f, 8.5f, 0.55f, 1.5f);
            if (auraLight != null) auraLight.intensity = 0.2f;
        }
    }
}
