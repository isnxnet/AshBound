using Ashbound.Player;
using UnityEngine;

namespace Ashbound.Combat
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class CombatFeedback : MonoBehaviour
    {
        public AudioClip swing, impact, dash, pogo;
        public Sprite spark;
        public Material spriteMaterial;
        public CourseCamera tracker;
        [Range(0, 0.1f)] public float hitStop = 0.036f;
        [Range(0, 0.2f)] public float shake = 0.06f;
        [Range(0, 16)] public int sparks = 6;
        private AudioSource audioSource;
        private float resume, previousScale;
        private bool freezing;
        private void Awake() => audioSource = GetComponent<AudioSource>();
        public void Play(AudioClip clip, float pitch = 1)
        {
            audioSource.pitch = pitch;
            audioSource.PlayOneShot(clip);
        }

        public void Impact(Vector2 point, bool survived)
        {
            Play(impact);
            if (survived) Burst(point, false);
            tracker.Shake(shake);
            if (hitStop <= 0) return;
            if (!freezing) previousScale = Time.timeScale;
            freezing = true;
            resume = Time.unscaledTime + hitStop;
            Time.timeScale = 0;
        }

        private void Update()
        {
            if (freezing && Time.unscaledTime >= resume) RestoreTime();
        }

        private void OnDisable() => RestoreTime();
        private void RestoreTime()
        {
            if (freezing) Time.timeScale = previousScale;
            freezing = false;
        }

        public void Burst(Vector2 point, bool death)
        {
            for (int i = 0; i < sparks * (death ? 2 : 1); i++)
            {
                var velocity = Random.insideUnitCircle * (death ? 5 : 3);
                MakeEffect(spark, point, death ? new Color(0.9f, 0.47f, 0.31f) : new Color(1, 0.85f, 0.5f),
                    velocity, death ? 0.36f : 0.21f);
            }
        }
        public void Ghost(SpriteRenderer view)
        {
            var echo = MakeEffect(view.sprite, view.transform.position, new Color(0.39f, 0.83f, 0.84f, 0.48f),
                Vector2.zero, 0.14f);
            echo.flipX = view.flipX;
            echo.sortingOrder = view.sortingOrder - 1;
        }
        private SpriteRenderer MakeEffect(Sprite sprite, Vector2 point, Color color, Vector2 velocity, float life)
        {
            var node = new GameObject("Combat effect");
            node.transform.position = point;
            var renderer = node.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = spriteMaterial;
            renderer.sortingOrder = 9;
            renderer.color = color;
            node.AddComponent<FadingSprite>().Initialize(renderer, velocity, life);
            return renderer;
        }
    }
}
