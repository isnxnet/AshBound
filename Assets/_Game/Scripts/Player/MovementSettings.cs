using UnityEngine;

namespace Ashbound.Player
{
    [CreateAssetMenu(menuName = "Ashbound/Movement Settings")]
    public sealed class MovementSettings : ScriptableObject
    {
        [Min(0.01f)] public float runSpeed = 8f;
        [Min(0.01f)] public float groundAcceleration = 75f;
        [Min(0.01f)] public float groundDeceleration = 90f;
        [Min(0.01f)] public float airAcceleration = 54f;
        [Min(0.01f)] public float airDeceleration = 36f;

        [Min(0.01f)] public float jumpSpeed = 12f;
        [Min(0.01f)] public float airJumpSpeed = 11f;
        [Range(0.05f, 1f)] public float jumpReleaseMultiplier = 0.48f;
        [Min(0.01f)] public float riseGravity = 30f;
        [Min(0.01f)] public float fallGravity = 42f;
        [Min(0.01f)] public float maximumFallSpeed = 20f;
        [Min(0f)] public float coyoteTime = 0.10f;
        [Min(0f)] public float jumpBufferTime = 0.12f;

        [Min(0.01f)] public float dashSpeed = 19f;
        [Min(0.01f)] public float dashDuration = 0.16f;
        [Min(0f)] public float dashCooldown = 0.26f;
        [Range(0.01f, 1f)] public float groundNormalMinimum = 0.64f;
    }
}
