using System.Collections.Generic;
using Ashbound.Visuals;
using UnityEngine;

namespace Ashbound.Player
{
    /// <summary>
    /// Adds expressive Dead-Cells-style secondary motion to The Exile without touching gameplay physics:
    /// squash-and-stretch on jump/land/dash/turn, footstep dust puffs, and crisp dash silhouette afterimages.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerMotionVfx : MonoBehaviour
    {
        private sealed class Afterimage
        {
            public GameObject Go;
            public SpriteRenderer Renderer;
            public float SpawnedAt;
            public float Duration;
        }

        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private Sprite dustPixelSprite;
        [SerializeField] private Material afterimageMaterial;

        private readonly List<Afterimage> afterimages = new(12);
        private readonly List<GameObject> dustPool = new(16);
        private PlayerMotor motor;
        private Transform viewTransform;
        private Vector3 baseViewScale = Vector3.one;
        private Vector3 scaleCurrent = Vector3.one;

        private bool wasGrounded = true;
        private int prevFacing = 1;
        private float stepTimer;
        private float nextAfterimageAt;

        public void Configure(Sprite pixelSprite, Material emissiveMat)
        {
            if (pixelSprite != null) dustPixelSprite = pixelSprite;
            if (emissiveMat != null) afterimageMaterial = emissiveMat;
        }

        private void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            var visual = GetComponent<MovementVisual>();
            bodyRenderer = visual != null && visual.View != null ? visual.View : GetComponentInChildren<SpriteRenderer>();
            if (bodyRenderer != null)
            {
                viewTransform = bodyRenderer.transform;
                baseViewScale = viewTransform.localScale;
                scaleCurrent = Vector3.one;
            }

            if (motor != null)
            {
                wasGrounded = motor.IsGrounded;
                prevFacing = motor.Facing;
                motor.DashStarted += OnDashStarted;
                motor.Landed += OnLanded;
            }
        }

        private void OnDestroy()
        {
            if (motor != null)
            {
                motor.DashStarted -= OnDashStarted;
                motor.Landed -= OnLanded;
            }

            foreach (var a in afterimages)
                if (a.Go != null) Destroy(a.Go);
            foreach (var d in dustPool)
                if (d != null) Destroy(d);
        }

        private void LateUpdate()
        {
            if (motor == null) return;
            float dt = Time.deltaTime;

            // Takeoff burst & stretch when leaving ground with upward velocity
            if (wasGrounded && !motor.IsGrounded && motor.Velocity.y > 2.5f)
            {
                ApplySquashStretch(0.84f, 1.18f);
                SpawnDustBurst(motor.Position + new Vector2(0f, 0.06f), 5, new Vector2(0.8f, 0.6f));
            }
            wasGrounded = motor.IsGrounded;

            // Direction snap squash & skid dust when turning sharply at run speed
            if (motor.Facing != prevFacing)
            {
                prevFacing = motor.Facing;
                if (motor.IsGrounded && Mathf.Abs(motor.Velocity.x) > 3.2f)
                {
                    ApplySquashStretch(0.90f, 1.09f);
                    SpawnDustBurst(motor.Position + new Vector2(motor.Facing * -0.18f, 0.05f), 4, new Vector2(0.9f, 0.35f));
                }
            }

            // Footstep dust rhythm synced to horizontal run velocity
            if (motor.IsGrounded && !motor.IsDashing && Mathf.Abs(motor.Velocity.x) > 3.6f)
            {
                float rate = Mathf.Lerp(0.24f, 0.145f, Mathf.Clamp01(Mathf.Abs(motor.Velocity.x) / 9f));
                stepTimer -= dt;
                if (stepTimer <= 0f)
                {
                    stepTimer = rate;
                    SpawnDustBurst(motor.Position + new Vector2(-motor.Facing * 0.22f, 0.05f), 2, new Vector2(0.45f, 0.28f));
                }
            }
            else
            {
                stepTimer = 0.06f;
            }

            // Dash ghost afterimages + embers
            if (motor.IsDashing && Time.time >= nextAfterimageAt)
            {
                nextAfterimageAt = Time.time + 0.032f;
                SpawnAfterimage();
            }

            // Spring scale back smoothly toward (1,1,1) without mutating flipX or world bounds
            if (viewTransform != null)
            {
                scaleCurrent = Vector3.Lerp(scaleCurrent, Vector3.one, 1f - Mathf.Exp(-18f * dt));
                viewTransform.localScale = new Vector3(
                    baseViewScale.x * scaleCurrent.x,
                    baseViewScale.y * scaleCurrent.y,
                    baseViewScale.z);
            }

            UpdateAfterimages();
        }

        private void OnDashStarted()
        {
            ApplySquashStretch(1.20f, 0.84f);
            SpawnDustBurst(motor.Position + new Vector2(-motor.Facing * 0.28f, 0.14f), 6, new Vector2(1.4f, 0.5f));
            SpawnAfterimage();
            CombatLightPool.SpawnBurst(motor.Position + Vector2.up * 0.85f,
                new Color(1f, 0.62f, 0.30f), 0.95f, 0.25f, 2.4f, 0.14f, 1.2f);
        }

        private void OnLanded(float impactSpeed)
        {
            float intensity = Mathf.Clamp01(impactSpeed / 18f);
            ApplySquashStretch(Mathf.Lerp(1.08f, 1.24f, intensity), Mathf.Lerp(0.92f, 0.80f, intensity));
            int count = impactSpeed > 10f ? 7 : 4;
            SpawnDustBurst(motor.Position + new Vector2(0f, 0.05f), count, new Vector2(1.45f, 0.45f));
        }

        private void ApplySquashStretch(float sx, float sy) => scaleCurrent = new Vector3(sx, sy, 1f);

        private void SpawnAfterimage()
        {
            if (bodyRenderer == null || bodyRenderer.sprite == null) return;
            Afterimage slot = null;
            for (int i = 0; i < afterimages.Count; i++)
            {
                if (!afterimages[i].Go.activeSelf)
                {
                    slot = afterimages[i];
                    break;
                }
            }

            if (slot == null)
            {
                if (afterimages.Count >= 10) return;
                var go = new GameObject("Exile Afterimage");
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = bodyRenderer.sortingOrder - 1;
                if (afterimageMaterial != null) sr.sharedMaterial = afterimageMaterial;
                slot = new Afterimage { Go = go, Renderer = sr };
                afterimages.Add(slot);
            }

            slot.Renderer.sprite = bodyRenderer.sprite;
            slot.Renderer.flipX = bodyRenderer.flipX;
            slot.Renderer.color = new Color(0.95f, 0.42f, 0.26f, 0.62f);
            slot.Go.transform.position = bodyRenderer.transform.position;
            slot.Go.transform.localScale = bodyRenderer.transform.lossyScale;
            slot.SpawnedAt = Time.time;
            slot.Duration = 0.16f;
            slot.Go.SetActive(true);
        }

        private void UpdateAfterimages()
        {
            float now = Time.time;
            for (int i = 0; i < afterimages.Count; i++)
            {
                var a = afterimages[i];
                if (!a.Go.activeSelf) continue;
                float t = (now - a.SpawnedAt) / a.Duration;
                if (t >= 1f)
                {
                    a.Go.SetActive(false);
                    continue;
                }
                Color c = a.Renderer.color;
                c.a = (1f - t) * 0.56f;
                a.Renderer.color = c;
            }
        }

        private void SpawnDustBurst(Vector2 origin, int count, Vector2 spread)
        {
            if (dustPixelSprite == null) return;
            float density = VisualQualitySettings.ActivePreset.particleDensityMultiplier;
            int actual = Mathf.Clamp(Mathf.RoundToInt(count * density), 1, 8);
            for (int i = 0; i < actual; i++)
            {
                var go = GetDustMote();
                if (go == null) break;
                var mote = go.GetComponent<SimpleDustMote>();
                float vx = Random.Range(-spread.x, spread.x) - (motor.Facing * 0.35f);
                float vy = Random.Range(0.25f, spread.y + 0.55f);
                float size = Random.Range(0.75f, 1.35f);
                mote.Launch(origin + new Vector2(Random.Range(-0.18f, 0.18f), 0.02f),
                    new Vector2(vx, vy), size, Random.Range(0.18f, 0.34f),
                    new Color(0.68f, 0.72f, 0.80f, 0.68f));
            }
        }

        private GameObject GetDustMote()
        {
            for (int i = 0; i < dustPool.Count; i++)
                if (dustPool[i] != null && !dustPool[i].activeSelf)
                    return dustPool[i];
            if (dustPool.Count >= 18) return null;
            var go = new GameObject("Footstep Dust");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = dustPixelSprite;
            sr.sortingOrder = 11;
            go.AddComponent<SimpleDustMote>();
            dustPool.Add(go);
            return go;
        }

        private sealed class SimpleDustMote : MonoBehaviour
        {
            private SpriteRenderer sr;
            private Vector2 velocity;
            private float spawnedAt, duration;
            private Color startCol;

            public void Launch(Vector2 pos, Vector2 vel, float scale, float life, Color color)
            {
                if (sr == null) sr = GetComponent<SpriteRenderer>();
                transform.position = pos;
                transform.localScale = Vector3.one * scale;
                velocity = vel;
                spawnedAt = Time.time;
                duration = life;
                startCol = color;
                sr.color = color;
                gameObject.SetActive(true);
            }

            private void Update()
            {
                float t = (Time.time - spawnedAt) / duration;
                if (t >= 1f)
                {
                    gameObject.SetActive(false);
                    return;
                }
                transform.position += (Vector3)(velocity * Time.deltaTime);
                velocity *= (1f - 4.5f * Time.deltaTime);
                velocity.y -= 1.2f * Time.deltaTime;
                Color c = startCol;
                c.a = startCol.a * (1f - t);
                sr.color = c;
            }
        }
    }
}
