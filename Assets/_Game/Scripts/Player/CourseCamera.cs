using UnityEngine;

namespace Ashbound.Player
{
    [RequireComponent(typeof(Camera))]
    public sealed class CourseCamera : MonoBehaviour
    {
        [SerializeField] private PlayerMotor player;
        [SerializeField] private Vector2 minimumCenter = new(-1f, 3f);
        [SerializeField] private Vector2 maximumCenter = new(33f, 5.6f);
        [SerializeField] private Vector2 offset = new(0f, 2f);
        [SerializeField, Min(0.01f)] private float followTime = 0.085f;
        [SerializeField, Min(0.01f)] private float verticalFollowTime = 0.11f;
        [SerializeField, Min(0f)] private float lookAheadDistance = 0.65f;
        [SerializeField, Min(0.01f)] private float lookAheadSmoothTime = 0.18f;
        [SerializeField, Min(0)] private int pixelsPerUnit = 0;

        [SerializeField, Range(0f, 1f)] private float shakeIntensity = 1f;
        public Vector2 Center => center;
        public Vector2 MinCenter => minimumCenter;
        public Vector2 MaxCenter => maximumCenter;
        private float verticalLookAhead;
        public Vector2? Focus { get; set; }

        private Vector2 center;
        private float velocityX;
        private float velocityY;
        private float lookAheadX;
        private float lookAheadVelocity;
        private float shakeStrength;
        private Vector2 impulseOffset;
        private Vector2 impulseVelocity;

        public void Shake(float strength) => shakeStrength = Mathf.Max(shakeStrength, strength);

        public void SetRoomBounds(Rect room, bool trackClimbs = false)
        {
            // The pixel-perfect reference height is 360 pixels at 32 pixels per unit.
            const float halfHeight = 5.625f;
            float halfWidth = halfHeight * GetComponent<Camera>().aspect;
            verticalLookAhead = trackClimbs ? 0.055f : 0f;
            Vector2 extent = Vector2.Min(new Vector2(halfWidth, halfHeight), room.size * 0.5f);
            minimumCenter = room.min + extent;
            maximumCenter = room.max - extent;
        }

        public void Impulse(Vector2 direction, float kickStrength, float shake)
        {
            if (direction.sqrMagnitude > 0.001f && kickStrength > 0f)
                impulseOffset += direction.normalized * kickStrength;
            Shake(shake);
        }

        private void Start() => Snap();

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            float targetLookAhead = player.MoveInput * lookAheadDistance;
            lookAheadX = Mathf.SmoothDamp(lookAheadX, targetLookAhead, ref lookAheadVelocity, lookAheadSmoothTime, Mathf.Infinity, dt);

            float lookY = Mathf.Clamp(player.Velocity.y * verticalLookAhead, -0.85f, 0.65f);
            Vector2 target = TargetCenter(Focus ?? ((Vector2)player.transform.position + new Vector2(lookAheadX, lookY)));
            center.x = Mathf.SmoothDamp(center.x, target.x, ref velocityX, followTime, Mathf.Infinity, dt);
            center.y = Mathf.SmoothDamp(center.y, target.y, ref velocityY, verticalFollowTime, Mathf.Infinity, dt);
            ApplyCenter(dt);
        }

        public void Snap()
        {
            lookAheadX = 0f;
            lookAheadVelocity = 0f;
            center = TargetCenter(Focus ?? player.Position);
            velocityX = 0f;
            velocityY = 0f;
            impulseOffset = Vector2.zero;
            impulseVelocity = Vector2.zero;
            shakeStrength = 0f;
            ApplyCenter(0f);
        }

        private Vector2 TargetCenter(Vector2 position)
        {
            Vector2 target = position + offset;
            return new Vector2(
                Mathf.Clamp(target.x, minimumCenter.x, maximumCenter.x),
                Mathf.Clamp(target.y, minimumCenter.y, maximumCenter.y));
        }

        private void ApplyCenter(float dt)
        {
            Vector2 position = center;

            if (impulseOffset.sqrMagnitude > 0.00001f && dt > 0f)
            {
                impulseOffset = Vector2.SmoothDamp(impulseOffset, Vector2.zero, ref impulseVelocity, 0.045f, Mathf.Infinity, dt);
                position += impulseOffset;
            }

            if (shakeStrength > 0f)
            {
                float t = Time.unscaledTime * 85f;
                Vector2 jitter = new(
                    (Mathf.PerlinNoise(t, 1.7f) - 0.5f) * 2f,
                    (Mathf.PerlinNoise(3.1f, t) - 0.5f) * 2f);
                position += jitter * shakeStrength;
                shakeStrength = Mathf.MoveTowards(shakeStrength, 0f, dt * 0.9f);
            }

            position = Vector2.Lerp(center, position, shakeIntensity * UI.GameSession.Settings.shake);
            if (pixelsPerUnit > 0)
            {
                position = new Vector2(
                    Mathf.Round(position.x * pixelsPerUnit),
                    Mathf.Round(position.y * pixelsPerUnit)) / pixelsPerUnit;
            }

            transform.position = new Vector3(position.x, position.y, transform.position.z);
        }
    }
}
