using System.Collections.Generic;
using Ashbound.Player;
using UnityEngine;

namespace Ashbound.Combat
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class CombatFeedback : MonoBehaviour
    {
        [Header("Audio Cues")]
        public AudioClip swing;
        public AudioClip swingAlt;
        public AudioClip impact;
        public AudioClip impactAlt;
        public AudioClip killImpact;
        public AudioClip dash;
        public AudioClip pogo;
        public AudioClip guardTelegraph;
        public AudioClip guardSwing;
        public AudioClip guardDeath;
        public AudioClip playerHurt;
        public AudioClip weaponEquip, lootPickup, landing;

        [Header("Visuals")]
        public Sprite spark;
        public Sprite hitCross;
        public Material spriteMaterial;
        public CourseCamera tracker;

        [Header("Hit-Stop & Camera")]
        [Range(0f, 0.15f)] public float hitStop = 0.038f;
        [Range(0f, 0.15f)] public float killHitStop = 0.075f;
        [Range(0f, 0.15f)] public float playerHurtHitStop = 0.06f;
        [Range(0f, 0.25f)] public float shake = 0.045f;
        [Range(0f, 0.25f)] public float cameraImpulse = 0.065f;
        [Range(0, 20)] public int sparks = 8;

        private readonly Dictionary<AudioClip, float> lastPlayedAt = new();
        private AudioSource[] voicePool;
        private int nextVoice;
        private float resume;
        private float activeHitStopDuration;
        private float previousScale = 1f;
        private bool freezing;

        private void Awake()
        {
            AudioSource primary = GetComponent<AudioSource>();
            primary.playOnAwake = false;
            const int poolSize = 6;
            voicePool = new AudioSource[poolSize];
            voicePool[0] = primary;
            for (int i = 1; i < poolSize; i++)
            {
                var child = new GameObject($"AudioVoice_{i}");
                child.transform.SetParent(transform, false);
                var src = child.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = primary.spatialBlend;
                src.volume = primary.volume;
                voicePool[i] = src;
            }
        }

        public void Play(AudioClip clip, float pitch = 1f, float volume = 1f, float minRepeatInterval = 0.025f)
        {
            volume *= UI.GameSession.Settings.effects;
            if (volume <= 0f || clip == null || voicePool == null || voicePool.Length == 0)
                return;

            float now = Time.unscaledTime;
            if (minRepeatInterval > 0f && lastPlayedAt.TryGetValue(clip, out float last) && now - last < minRepeatInterval)
                return;
            lastPlayedAt[clip] = now;

            int selected = nextVoice;
            for (int i = 0; i < voicePool.Length; i++)
            {
                int candidate = (nextVoice + i) % voicePool.Length;
                if (voicePool[candidate].isPlaying) continue;
                selected = candidate;
                break;
            }
            AudioSource voice = voicePool[selected];
            nextVoice = (selected + 1) % voicePool.Length;
            voice.Stop();
            voice.pitch = Mathf.Clamp(pitch, 0.5f, 1.8f);
            voice.PlayOneShot(clip, Mathf.Clamp01(volume) * 0.85f);
        }

        public void PlaySwing(bool finisher)
        {
            AudioClip clip = finisher && swingAlt != null ? swingAlt : swing;
            float pitch = (finisher ? 0.94f : 1.04f) + Random.Range(-0.04f, 0.04f);
            Play(clip, pitch, 0.72f, 0.02f);
        }

        public void PlayGuardTelegraph()
        {
            Play(guardTelegraph, 1f + Random.Range(-0.05f, 0.05f), 0.65f, 0.05f);
        }

        public void PlayGuardSwing()
        {
            AudioClip clip = guardSwing != null ? guardSwing : swing;
            Play(clip, (guardSwing != null ? 1f : 0.7f) + Random.Range(-0.04f, 0.04f), 0.75f, 0.04f);
        }

        public void PlayPogoImpact()
        {
            Play(pogo, 1f + Random.Range(-0.03f, 0.03f), 0.85f, 0.025f);
        }

        public void Impact(Vector2 point, bool survived)
        {
            ImpactStrike(point, Vector2.right, !survived, false, false,
                survived ? hitStop : killHitStop, shake, cameraImpulse);
        }

        public void ImpactStrike(
            Vector2 point,
            Vector2 direction,
            bool killed,
            bool isPogo,
            bool hitPlayer,
            float freezeDuration,
            float shakeAmount,
            float impulseAmount,
            WeaponDefinition weapon = null)
        {
            if (!hitPlayer && weapon != null && weapon.impactSound != null)
            {
                Play(weapon.impactSound, 1f + Random.Range(-0.025f, 0.025f), 0.88f);
            }
            else if (hitPlayer)
            {
                Play(playerHurt != null ? playerHurt : impact, 0.96f + Random.Range(-0.03f, 0.03f), 0.9f, 0.04f);
            }
            else if (killed)
            {
                Play(killImpact != null ? killImpact : impact, 0.98f + Random.Range(-0.04f, 0.04f), 0.92f, 0.03f);
            }
            else if (!isPogo)
            {
                AudioClip clip = impactAlt != null && Random.value > 0.5f ? impactAlt : impact;
                Play(clip, 1f + Random.Range(-0.06f, 0.06f), 0.85f, 0.025f);
            }

            if (weapon != null && weapon.impactSprite != null)
                WeaponEffect(weapon.impactSprite, point, direction, 0.14f);
            else
                SpawnImpactCross(point, direction, hitPlayer);
            DirectionalBurst(point, direction, killed, hitPlayer);

            if (tracker != null)
                tracker.Impulse(direction, impulseAmount, killed ? shakeAmount * 1.4f : shakeAmount);

            TriggerHitStop(freezeDuration);
        }

        public void TriggerHitStop(float duration)
        {
            if (duration <= 0f)
                return;

            float now = Time.unscaledTime;
            if (!freezing)
            {
                // Do not clobber an external pause (timeScale == 0 before hit-stop).
                if (Time.timeScale <= 0.001f)
                    return;
                previousScale = Time.timeScale;
                freezing = true;
                activeHitStopDuration = duration;
                resume = now + duration;
                Time.timeScale = 0f;
            }
            else if (duration > activeHitStopDuration)
            {
                activeHitStopDuration = duration;
                resume = Mathf.Max(resume, now + duration);
            }
        }

        private void Update()
        {
            if (freezing && Time.unscaledTime >= resume)
                RestoreTime();
        }

        private void OnDisable() => RestoreTime();

        private void RestoreTime()
        {
            if (freezing)
            {
                Ashbound.UI.GamePause.SetRunningScale(previousScale > 0.001f ? previousScale : 1f);
                freezing = false;
                activeHitStopDuration = 0f;
            }
        }

        public void Burst(Vector2 point, bool death)
        {
            DirectionalBurst(point, Vector2.up, death, false);
            if (death)
                Play(guardDeath, 1f + Random.Range(-0.05f, 0.05f), 0.8f, 0.04f);
        }

        private void SpawnImpactCross(Vector2 point, Vector2 direction, bool hitPlayer)
        {
            if (hitCross == null)
                return;

            Color tint = hitPlayer ? new Color(1f, 0.45f, 0.35f, 0.95f) : new Color(1f, 0.95f, 0.78f, 0.95f);
            float angle = Vector2.SignedAngle(Vector2.right, direction) + Random.Range(-18f, 18f);
            var renderer = MakeEffect(hitCross, point, tint, Vector2.zero, 0.08f, 11);
            renderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            renderer.transform.localScale = Vector3.one * (hitPlayer ? 1.15f : 1f);
        }

        private void DirectionalBurst(Vector2 point, Vector2 direction, bool death, bool hitPlayer)
        {
            if (spark == null)
                return;

            Vector2 dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
            int count = Mathf.RoundToInt(sparks * (death ? 1.4f : .75f) *
                (UI.GameSession.Settings.reducedParticles ? .35f : 1f));
            Color hot = hitPlayer ? new Color(1f, 0.42f, 0.32f) : new Color(1f, 0.92f, 0.68f);
            Color ember = death ? new Color(0.9f, 0.46f, 0.28f) : new Color(0.92f, 0.68f, 0.42f);

            for (int i = 0; i < count; i++)
            {
                float spread = death ? 180f : 58f;
                float ang = (Vector2.SignedAngle(Vector2.right, dir) + Random.Range(-spread, spread)) * Mathf.Deg2Rad;
                float speed = death ? Random.Range(2.5f, 7.2f) : Random.Range(3.5f, 7.8f);
                Vector2 velocity = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * speed;
                if (!death)
                    velocity += Vector2.up * Random.Range(0.4f, 2.0f);

                Color c = (i % 2 == 0) ? hot : ember;
                float life = death ? Random.Range(0.24f, 0.42f) : Random.Range(0.14f, 0.24f);
                var sr = MakeEffect(spark, point, c, velocity, life, 10);
                sr.transform.localScale = Vector3.one * (death ? Random.Range(0.9f, 1.45f) : Random.Range(0.8f, 1.25f));
            }
        }

        public void RewardBurst(Vector2 point, Color color)
        {
            if (spark == null) return;
            for (int i = 0; i < 8; i++)
            {
                Vector2 velocity = new(Random.Range(-2.4f, 2.4f), Random.Range(0.8f, 4f));
                var particle = MakeEffect(spark, point, color, velocity, Random.Range(0.18f, 0.37f), 10);
                particle.transform.localScale = Vector3.one * Random.Range(0.65f, 1f);
            }
        }

        public void Ghost(SpriteRenderer view)
        {
            if (view == null || view.sprite == null)
                return;
            var echo = MakeEffect(view.sprite, view.transform.position, new Color(0.39f, 0.83f, 0.84f, 0.48f),
                Vector2.zero, 0.14f, view.sortingOrder - 1);
            echo.flipX = view.flipX;
        }

        private Transform roomEffects;

        internal Transform TransientRoot
        {
            get
            {
                if (roomEffects == null)
                {
                    roomEffects = new GameObject("Combat effects").transform;
                    roomEffects.SetParent(transform, false);
                }
                return roomEffects;
            }
        }

        public SpriteRenderer WeaponEffect(Sprite sprite, Vector2 point, Vector2 direction, float lifespan, float scale = 1f,
            Vector2? footprint = null)
        {
            if (sprite == null) return null;
            var renderer = MakeEffect(sprite, point, Color.white, Vector2.zero, lifespan, 11);
            renderer.transform.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.right, direction));
            renderer.transform.localScale = footprint is Vector2 size
                ? new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1f)
                : Vector3.one * scale;
            return renderer;
        }

        public void ClearRoomEffects()
        {
            RestoreTime();
            if (roomEffects == null) return;
            roomEffects.gameObject.SetActive(false);
            Destroy(roomEffects.gameObject);
            roomEffects = null;
        }

        private SpriteRenderer MakeEffect(Sprite sprite, Vector2 point, Color color, Vector2 velocity, float life, int order)
        {
            var node = new GameObject("Combat effect");
            node.transform.SetParent(TransientRoot, false);
            node.transform.position = point;
            var renderer = node.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = spriteMaterial;
            renderer.sortingOrder = order;
            renderer.color = color;
            node.AddComponent<FadingSprite>().Initialize(renderer, velocity, life);
            return renderer;
        }
    }
}
