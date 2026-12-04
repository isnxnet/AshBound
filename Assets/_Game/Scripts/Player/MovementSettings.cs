using UnityEngine;

namespace Ashbound.Player
{
    [CreateAssetMenu(menuName = "Ashbound/Movement Settings")]
    public sealed class MovementSettings : ScriptableObject
    {
        [Header("Horizontal")]
        [Min(0.01f)] public float runSpeed = 8f;
        [Range(0.3f, 0.8f)] public float crouchSpeed = 0.5f;
        [Range(0.5f, 0.8f)] public float crouchHeight = 0.62f;
        [Min(0.01f)] public float groundAcceleration = 98f;
        [Min(0.01f)] public float groundDeceleration = 125f;
        [Min(0.01f)] public float airAcceleration = 70f;
        [Min(0.01f)] public float airDeceleration = 58f;

        [Header("Jump & Gravity")]
        [Min(0.01f)] public float jumpSpeed = 12f;
        [Min(0.01f)] public float airJumpSpeed = 11f;
        [Range(0.05f, 1f)] public float jumpReleaseMultiplier = 0.48f;
        [Min(0.01f)] public float riseGravity = 30f;
        [Min(0.01f)] public float fallGravity = 44f;
        [Min(0.01f)] public float maximumFallSpeed = 20f;
        [Min(0f)] public float coyoteTime = 0.11f;
        [Min(0f)] public float jumpBufferTime = 0.12f;

        [Header("Dash")]
        [Min(0.01f)] public float dashSpeed = 19f;
        [Min(0.01f)] public float dashDuration = 0.16f;
        [Min(0f)] public float dashCooldown = 0.26f;

        [Header("Combat Reactions & Grounding")]
        [Min(0f)] public float hurtControlLock = 0.16f;
        [Min(0f)] public float hurtHorizontalDrag = 24f;
        [Range(0.01f, 1f)] public float groundNormalMinimum = 0.64f;
    }
}
