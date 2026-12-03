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
            float halfHeight = sr != null && sr.sprite != null ? sr.sprite.bounds.extents.y : 0.5f;
            pivotOffsetFromCenter = new Vector3(0f, -halfHeight, 0f);
            topAnchorLocal = transform.localPosition - pivotOffsetFromCenter;
        }

        private void Update()
        {
            if (!initialized) Initialize();

            if (amplitudeDegrees > 0.01f)
            {
                float angle = Mathf.Sin(Time.time * frequency + phase) * amplitudeDegrees;
                Quaternion rot = Quaternion.Euler(0f, 0f, angle);
                transform.localRotation = rot;
                transform.localPosition = topAnchorLocal + rot * pivotOffsetFromCenter;
            }

            if (loopFrames != null && loopFrames.Length > 1 && sr != null)
            {
                int idx = Mathf.FloorToInt((Time.time + phase) * frameRate) % loopFrames.Length;
                if (idx < 0) idx += loopFrames.Length;
                sr.sprite = loopFrames[idx];
            }
        }
    }
}
