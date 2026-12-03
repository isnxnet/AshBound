using UnityEngine;

namespace Ashbound.Visuals
{
    /// <summary>
    /// Subtle sinusoidal sway anchored around the top attachment point of hanging chains, cages, lanterns, and banners.
    /// Zero physics interaction; purely visual depth.
    /// </summary>
    public sealed class HangingSway : MonoBehaviour
    {
        [SerializeField] private float amplitudeDegrees = 2.6f;
        [SerializeField] private float frequency = 1.05f;
        [SerializeField] private float phase;
        [SerializeField] private Sprite[] loopFrames;
        [SerializeField] private float frameRate = 6f;

        private Vector3 pivotOffsetFromCenter;
        private Vector3 topAnchorLocal;
        private Quaternion restRotation;
        private float swayWeight;
        private SpriteRenderer sr;
        private bool initialized;

        public void Configure(float amplitudeDeg, float swayFreq, float startPhase, Sprite[] frames = null, float fps = 6f)
        {
            amplitudeDegrees = amplitudeDeg;
            frequency = swayFreq;
            phase = startPhase;
            loopFrames = frames;
            frameRate = fps;
            Initialize();
        }

        private void Awake() => Initialize();

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            sr = GetComponent<SpriteRenderer>();
            float top = sr != null && sr.sprite != null ? sr.sprite.bounds.max.y : 0.5f;
            float scaledTop = top * transform.localScale.y;
            restRotation = transform.localRotation;
            swayWeight = Mathf.Lerp(1f, .58f, Mathf.InverseLerp(.45f, 2.6f, scaledTop));
            pivotOffsetFromCenter = Vector3.down * scaledTop;
            topAnchorLocal = transform.localPosition - restRotation * pivotOffsetFromCenter;
        }

        private void Update()
        {
            if (!initialized) Initialize();

            if (amplitudeDegrees > 0.01f)
            {
                float clock = Time.time * Mathf.Max(.15f, frequency) * .24f * swayWeight;
                float breeze = Mathf.PerlinNoise(clock + phase, .27f) - .5f;
                float settle = Mathf.Sin(clock * 3.8f + phase * 1.37f) * .15f;
                float angle = (breeze + settle) * Mathf.Min(2.25f, amplitudeDegrees) * swayWeight;
                Quaternion rot = restRotation * Quaternion.Euler(0f, 0f, angle);
                transform.localRotation = rot;
                transform.localPosition = topAnchorLocal + rot * pivotOffsetFromCenter;
            }

            if (loopFrames != null && loopFrames.Length > 1 && sr != null)
            {
                float cycle = Time.time * frameRate * .66f + phase;
                float variation = Mathf.PerlinNoise(cycle * .13f, phase * .07f);
                int idx = Mathf.FloorToInt(Mathf.Repeat(cycle + variation * 1.5f, loopFrames.Length));
                if (loopFrames[idx] != null && sr.sprite != loopFrames[idx]) sr.sprite = loopFrames[idx];
            }
        }
    }
}
