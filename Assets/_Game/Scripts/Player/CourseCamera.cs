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
        [SerializeField, Min(0.01f)] private float followTime = 0.2f;
        [SerializeField, Min(0)] private int pixelsPerUnit = 32;
        private Vector2 center;
        private Vector2 smoothingVelocity;
        private float shakeStrength;
        public void Shake(float strength) => shakeStrength = Mathf.Max(shakeStrength, strength);

        private void Start() => Snap();

        private void LateUpdate()
        {
            center = Vector2.SmoothDamp(center, TargetCenter(player.transform.position), ref smoothingVelocity, followTime);
            ApplyCenter();
        }

        public void Snap()
        {
            center = TargetCenter(player.Position);
            smoothingVelocity = Vector2.zero;
            ApplyCenter();
        }

        private Vector2 TargetCenter(Vector2 position)
        {
            Vector2 target = position + offset;
            return new Vector2(Mathf.Clamp(target.x, minimumCenter.x, maximumCenter.x),
                Mathf.Clamp(target.y, minimumCenter.y, maximumCenter.y));
        }

        private void ApplyCenter()
        {
            Vector2 position = center;
            if (shakeStrength > 0f)
            {
                position += new Vector2(Mathf.Sin(Time.unscaledTime * 130f), Mathf.Cos(Time.unscaledTime * 99f)) * shakeStrength;
                shakeStrength = Mathf.MoveTowards(shakeStrength, 0f, Time.unscaledDeltaTime * 0.8f);
            }
            if (pixelsPerUnit > 0)
                position = new Vector2(Mathf.Round(position.x * pixelsPerUnit),
                    Mathf.Round(position.y * pixelsPerUnit)) / pixelsPerUnit;

            transform.position = new Vector3(position.x, position.y, transform.position.z);
        }
    }
}
