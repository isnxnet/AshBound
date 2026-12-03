using System.Collections.Generic;
using Ashbound.Enemies;
using Ashbound.Visuals;
using UnityEngine;

namespace Ashbound.Combat
{
    /// <summary>
    /// Pooled, visual-quality-capped pixel-art VFX emitter for weapon strikes, crits, projectile trails,
    /// material-specific hit sparks, relic procs, and synergy explosions.
    /// </summary>
    public sealed class AshboundCombatVfx : MonoBehaviour
    {
        private sealed class Mote
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector2 Vel;
            public float Born;
            public float Life;
            public float Drag;
            public float Gravity;
            public Color StartCol;
            public Vector3 StartScale;
            public Vector3 EndScale;
        }

        private static AshboundCombatVfx instance;
        private readonly List<Mote> pool = new(128);

        private Sprite pixelSprite;
        private Sprite shardSprite, lightningSprite;
        private Sprite ringSprite;
        private Sprite critSprite;
        private Sprite runeSprite;
        private Sprite shieldSprite;
        private Material additiveMat;

        private float lastFrameReset;
        private int activeThisFrame;

        public static AshboundCombatVfx Ensure(PrisonEnvironmentStyle style = null)
        {
            if (instance != null && instance.isActiveAndEnabled)
            {
                if (style != null) instance.BindStyle(style);
                return instance;
            }

            var go = new GameObject("Ashbound Combat VFX Pool");
            instance = go.AddComponent<AshboundCombatVfx>();
            if (style != null) instance.BindStyle(style);
            return instance;
        }

        public void BindStyle(PrisonEnvironmentStyle style)
        {
            if (style == null) return;
            shardSprite = style.impactShard;
            if (style.relicVfxSprites != null)
                foreach (var sprite in style.relicVfxSprites)
                    if (sprite != null && sprite.name.Contains("lightning")) lightningSprite = sprite;
            if (style.emissiveSpriteMaterial != null) additiveMat = style.particleAdditiveMaterial != null ? style.particleAdditiveMaterial : style.emissiveSpriteMaterial;
            if (style.vfxCombatExtra != null)
            {
                foreach (var s in style.vfxCombatExtra)
                {
                    if (s == null) continue;
                    if (s.name == "glow_ring") ringSprite = s;
                    else if (s.name == "crit_star") critSprite = s;
                    else if (s.name == "cast_rune") runeSprite = s;
                    else if (s.name == "iron_shield_fx") shieldSprite = s;
                    else if (s.name == "pixel_particle") pixelSprite = s;
                }
            }

            if (pixelSprite == null && style.torchFlames != null && style.torchFlames.Length > 0)
            {
                var tex = Texture2D.whiteTexture;
                pixelSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width * 4f);
            }
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            if (pixelSprite == null)
            {
                var tex = Texture2D.whiteTexture;
                pixelSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width * 4f);
            }
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private bool AllowSpawn()
        {
            if (!Mathf.Approximately(lastFrameReset, Time.unscaledTime))
            {
                lastFrameReset = Time.unscaledTime;
                activeThisFrame = 0;
            }
            // Prevent excessive VFX spam in multi-relic AoE hits while staying crisp at 60+ FPS
            if (activeThisFrame >= 28) return false;
            activeThisFrame++;
            return true;
        }

        private Mote Acquire()
        {
            int cap = Mathf.Max(20, VisualQualitySettings.ActivePreset.maxTransientVfx);
            Mote oldest = null;
            float oldestAt = float.MaxValue;
            for (int i = 0; i < pool.Count; i++)
            {
                var m = pool[i];
                if (!m.Go.activeSelf) return m;
                if (m.Born < oldestAt)
                {
                    oldestAt = m.Born;
                    oldest = m;
                }
            }

            if (pool.Count < cap)
            {
                var go = new GameObject($"VfxMote_{pool.Count}");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 15;
                if (additiveMat != null) sr.sharedMaterial = additiveMat;
                var created = new Mote { Go = go, Sr = sr };
                pool.Add(created);
                return created;
            }

            return oldest;
        }

        private void SpawnSprite(
            Sprite sprite,
            Vector2 pos,
            Vector2 vel,
            Color color,
            float startScale,
            float endScale,
            float life,
            float drag = 4f,
            float gravity = 0f,
            float angleDeg = 0f,
            int order = 15)
        {
            if (sprite == null || !AllowSpawn()) return;
            var m = Acquire();
            if (m == null) return;
            m.Sr.sprite = sprite;
            m.Sr.color = color;
            m.Sr.sortingOrder = order;
            if (additiveMat != null) m.Sr.sharedMaterial = additiveMat;
            m.Go.transform.position = new Vector3(pos.x, pos.y, 0f);
            m.Go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            m.StartScale = Vector3.one * startScale;
            m.EndScale = Vector3.one * endScale;
            m.Go.transform.localScale = m.StartScale;
            m.Vel = vel;
            m.Born = UI.GamePause.CosmeticTime;
            m.Life = Mathf.Max(0.05f, life);
            m.Drag = drag;
            m.Gravity = gravity;
            m.StartCol = color;
            m.Go.SetActive(true);
        }

        public static void BurstSparks(
            Vector2 pos,
            Color color,
            int count,
            float minSpeed,
            float maxSpeed,
            float scale = 1f,
            float life = 0.24f,
            Vector2 biasDir = default,
            float biasStrength = 0f,
            float gravity = -3.2f,
            Sprite particleShape = null)
        {
            var mgr = Ensure();
            float density = VisualQualitySettings.ActivePreset.particleDensityMultiplier * (UI.GameSession.Settings.reducedParticles ? .36f : .82f);
            int total = Mathf.Clamp(Mathf.RoundToInt(count * density), 2, 16);
            for (int i = 0; i < total; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                if (biasStrength > 0.01f && biasDir.sqrMagnitude > 0.001f)
                    dir = (dir + biasDir.normalized * biasStrength).normalized;
                float speed = Random.Range(minSpeed, maxSpeed);
                Color tint = Color.Lerp(color, Color.white, Random.Range(0f, 0.35f));
                mgr.SpawnSprite(particleShape != null ? particleShape : mgr.pixelSprite, pos, dir * speed, tint,
                    scale * Random.Range(0.75f, 1.3f), scale * 0.15f,
                    life * Random.Range(0.75f, 1.25f), 4.5f, gravity, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, 16);
            }
        }

        public static void ExpandingRing(Vector2 pos, Color color, float startScale, float endScale, float duration)
        {
            var mgr = Ensure();
            Sprite spr = mgr.ringSprite != null ? mgr.ringSprite : mgr.pixelSprite;
            mgr.SpawnSprite(spr, pos, Vector2.zero, color, startScale, endScale, duration, 0f, 0f, 0f, 15);
        }

        public static void SpawnStaffLaunch(Vector2 pos, Vector2 dir)
        {
            var mgr = Ensure();
            Color cyan = new(0.45f, 0.94f, 1f, 0.95f);
            if (mgr.runeSprite != null)
                mgr.SpawnSprite(mgr.runeSprite, pos, dir * 0.6f, cyan, 0.65f, 1.15f, 0.16f, 2f, 0f, Vector2.SignedAngle(Vector2.right, dir), 15);
            BurstSparks(pos, cyan, 6, 1.6f, 4.2f, 0.95f, 0.22f, dir, 0.7f, -0.5f);
            CombatLightPool.SpawnBurst(pos, new Color(0.40f, 0.92f, 1f), 1.35f, 0.3f, 3.2f, 0.16f, 1.25f);
        }

        public static void SpawnStaffTrail(Vector2 pos, bool isSplit)
        {
            var mgr = Ensure();
            Color c = isSplit ? new Color(0.75f, 0.96f, 1f, 0.85f) : new Color(0.35f, 0.90f, 1f, 0.85f);
            mgr.SpawnSprite(mgr.pixelSprite, pos + Random.insideUnitCircle * 0.08f, Random.insideUnitCircle * 0.45f,
                c, isSplit ? 0.6f : 0.85f, 0.1f, 0.18f, 3f, 0.25f, 0f, 14);
        }

        public static void SpawnCombatImpact(DamageReceipt receipt)
        {
            var strike = receipt.Strike;
            if (!strike.Primary) return;

            var mgr = Ensure();
            Vector2 pt = strike.HitPoint;
            Vector2 dir = strike.Direction;
            bool armored = receipt.Target != null &&
                (receipt.Target.TryGetComponent<PrisonGuard>(out _) ||
                 receipt.Target.TryGetComponent<WardenBoss>(out _) ||
                 (receipt.Target.TryGetComponent<EnemyActor>(out var ea) && ea.definition.kind == EnemyKind.Sentinel));

            if (strike.Kind == DamageKind.Projectile)
            {
                Color c = new(0.42f, 0.94f, 1f, 0.95f);
                ExpandingRing(pt, c, 0.45f, 1.45f, 0.18f);
                BurstSparks(pt, c, 9, 2.2f, 5.5f, 1.05f, 0.24f, -dir, 0.55f, -1.5f);
                CombatLightPool.SpawnBurst(pt, c, 1.55f, 0.35f, 3.8f, 0.18f, 1.3f);
            }
            else if (strike.IsHeavy)
            {
                Color ember = new(1f, 0.72f, 0.32f, 1f);
                ExpandingRing(pt, ember, 0.55f, 1.95f, 0.22f);
                BurstSparks(pt, armored ? new Color(1f, .90f, .55f) : ember, 8, 3.6f, 7.4f, .86f, .17f, dir, 1.6f, -5f);
                BurstSparks(pt, new Color(.64f, .58f, .51f, .72f), 6, 1.25f, 3.8f, .44f, .39f,
                    Vector2.up, .7f, -8f, mgr.shardSprite);
                CombatLightPool.SpawnBurst(pt, ember, 1.85f, 0.45f, 4.4f, 0.20f, 1.35f);
            }
            else
            {
                Color hitCol = armored ? new Color(1f, 0.88f, 0.52f) : new Color(1f, 0.58f, 0.28f);
                BurstSparks(pt, hitCol, receipt.Killed ? 9 : 6, 2.2f, 6.1f, armored ? .6f : .82f,
                    armored ? .14f : .2f, dir, armored ? 1.75f : .85f, -4.0f, armored ? mgr.shardSprite : null);
                if (strike.IsPogo)
                    ExpandingRing(pt, new Color(1f, 0.82f, 0.42f, 0.85f), 0.35f, 1.15f, 0.15f);
                CombatLightPool.SpawnBurst(pt, hitCol, receipt.Killed ? 1.5f : 1.05f, 0.25f, 2.8f, 0.14f, 1.2f);
            }

            if (strike.Critical)
            {
                Color crit = new(0.65f, 0.96f, 1f, 1f);
                if (mgr.critSprite != null)
                    mgr.SpawnSprite(mgr.critSprite, pt, Vector2.up * 0.4f, crit, 0.7f, 1.45f, 0.20f, 1f, 0f, Random.Range(-15f, 15f), 17);
                BurstSparks(pt, crit, 8, 3.0f, 6.4f, 1.1f, 0.24f);
            }
        }

        public static void SpawnRelicVfx(string relicId, Vector2 pos, Vector2 dir, bool upgraded)
        {
            var mgr = Ensure();
            float scaleMul = upgraded ? 1.32f : 1f;
            switch (relicId)
            {
                case "ember-heart":
                    BurstSparks(pos, new Color(1f, 0.55f, 0.18f), upgraded ? 10 : 7, 1.4f, 4.0f, 1.05f * scaleMul, 0.28f, Vector2.up, 0.8f, 1.6f);
                    CombatLightPool.SpawnBurst(pos, new Color(1f, 0.52f, 0.16f), 1.4f * scaleMul, 0.3f, 3.2f, 0.18f);
                    break;
                case "fractured-mirror":
                    ExpandingRing(pos, new Color(0.55f, 0.95f, 1f, 0.92f), 0.4f, 1.35f * scaleMul, 0.18f);
                    BurstSparks(pos, new Color(0.70f, 0.98f, 1f), upgraded ? 12 : 8, 2.6f, 6.2f, 1.0f * scaleMul, 0.22f, dir, 0.5f, -1.0f);
                    CombatLightPool.SpawnBurst(pos, new Color(0.55f, 0.95f, 1f), 1.45f * scaleMul, 0.3f, 3.5f, 0.16f);
                    break;
                case "thunderstep":
                    if (mgr.lightningSprite != null)
                        mgr.SpawnSprite(mgr.lightningSprite, pos, Vector2.zero, new Color(.61f, .92f, 1f, .85f),
                            .83f, 1.22f * scaleMul, .14f, angleDeg: Vector2.SignedAngle(Vector2.right, dir));
                    BurstSparks(pos, new Color(0.55f, 0.96f, 1f), upgraded ? 14 : 10, 3.2f, 7.6f, 1.1f * scaleMul, 0.20f, dir, 0.7f, 0f);
                    CombatLightPool.SpawnBurst(pos, new Color(0.45f, 0.92f, 1f), 1.9f * scaleMul, 0.4f, 4.6f, 0.18f, 1.35f);
                    break;
                case "phantom-blade":
                    ExpandingRing(pos, new Color(0.75f, 0.45f, 1f, 0.92f), 0.45f, 1.45f * scaleMul, 0.20f);
                    BurstSparks(pos, new Color(0.80f, 0.52f, 1f), upgraded ? 11 : 8, 2.0f, 5.2f, 1.0f * scaleMul, 0.26f, Vector2.down, 0.5f, -0.8f);
                    CombatLightPool.SpawnBurst(pos, new Color(0.75f, 0.45f, 1f), 1.55f * scaleMul, 0.35f, 3.8f, 0.20f);
                    break;
                case "blood-bloom":
                    ExpandingRing(pos, new Color(.91f, .81f, .59f, .72f), .35f, 1.55f * scaleMul, .32f);
                    BurstSparks(pos, new Color(1f, 0.52f, 0.68f), 10, 1.2f, 3.4f, 1.0f * scaleMul, 0.35f, Vector2.up, 0.8f, 2.0f);
                    CombatLightPool.SpawnBurst(pos, new Color(1f, 0.45f, 0.62f), 1.65f, 0.4f, 4.0f, 0.25f);
                    break;
                case "gravity-stone":
                    ExpandingRing(pos, new Color(0.68f, 0.52f, 1f, 0.95f), 0.65f, 2.65f * scaleMul, 0.24f);
                    BurstSparks(pos, new Color(0.88f, 0.76f, 0.55f), upgraded ? 15 : 11, 2.8f, 7.2f, 1.25f * scaleMul, 0.28f, Vector2.up, 0.45f, -6.5f);
                    CombatLightPool.SpawnBurst(pos, new Color(0.72f, 0.54f, 1f), 2.0f * scaleMul, 0.45f, 5.0f, 0.22f, 1.4f);
                    break;
                case "frozen-clock":
                    if (mgr.critSprite != null)
                        mgr.SpawnSprite(mgr.critSprite, pos, Vector2.up * 0.5f, new Color(0.60f, 0.94f, 1f, 0.95f), 0.6f, 1.35f * scaleMul, 0.22f);
                    BurstSparks(pos, new Color(0.64f, 0.95f, 1f), 8, 1.6f, 4.2f, 1.0f * scaleMul, 0.26f);
                    CombatLightPool.SpawnBurst(pos, new Color(0.58f, 0.92f, 1f), 1.35f * scaleMul, 0.3f, 3.4f, 0.18f);
                    break;
                case "iron-soul":
                    if (mgr.shieldSprite != null)
                        mgr.SpawnSprite(mgr.shieldSprite, pos + Vector2.up * 0.9f, Vector2.up * 0.25f,
                            new Color(1f, 0.84f, 0.48f, 0.95f), 0.75f, 1.45f * scaleMul, 0.42f, 1f, 0f, 0f, 16);
                    BurstSparks(pos + Vector2.up * 0.9f, new Color(1f, 0.85f, 0.45f), 10, 1.8f, 4.4f, 1.05f, 0.32f, Vector2.up, 0.4f, 0f);
                    CombatLightPool.SpawnBurst(pos + Vector2.up * 0.9f, new Color(1f, 0.82f, 0.42f), 1.65f, 0.4f, 4.0f, 0.28f);
                    break;
            }
        }

        private void LateUpdate()
        {
            if (UI.GamePause.Active) return;
            float now = UI.GamePause.CosmeticTime;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < pool.Count; i++)
            {
                var m = pool[i];
                if (!m.Go.activeSelf) continue;
                float t = (now - m.Born) / m.Life;
                if (t >= 1f)
                {
                    m.Go.SetActive(false);
                    continue;
                }
                m.Vel *= Mathf.Max(0f, 1f - m.Drag * dt);
                m.Vel.y += m.Gravity * dt;
                m.Go.transform.position += (Vector3)(m.Vel * dt);
                m.Go.transform.localScale = Vector3.Lerp(m.StartScale, m.EndScale, t);
                Color c = m.StartCol;
                c.a = m.StartCol.a * (1f - t);
                m.Sr.color = c;
            }
        }
    }
}
