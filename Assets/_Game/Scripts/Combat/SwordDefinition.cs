using UnityEngine;

namespace Ashbound.Combat
{
    [CreateAssetMenu(menuName = "Ashbound/Straight Sword")]
    public sealed class SwordDefinition : ScriptableObject
    {
        [Header("Presentation")]
        public string displayName = "Straight Sword";
        [TextArea] public string description;
        public Sprite icon;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;

        [Header("Damage & Timing")]
        [Min(1)] public int damage = 2;
        [Min(0f)] public float windup = 0f;
        [Min(0.02f)] public float active = 0.10f;
        [Min(0.02f)] public float recovery = 0.13f;
        [Min(0.01f)] public float inputBuffer = 0.25f;
        [Min(0.01f)] public float comboWindow = 0.40f;

        [Header("Hitbox Geometry")]
        [Min(0.1f)] public float reach = 2.05f;
        [Min(0.1f)] public float width = 1.15f;
        [Min(0f)] public float finisherReachBonus = 0.15f;
        [Min(0.1f)] public float upReach = 1.95f;
        [Min(0.1f)] public float upWidth = 1.28f;
        [Min(0.1f)] public float downReach = 1.95f;
        [Min(0.1f)] public float downWidth = 1.28f;

        [Header("Enemy Knockback")]
        [Min(0f)] public float knockback = 7.6f;
        [Min(0f)] public float upwardKnockback = 3.8f;
        [Min(0f)] public float downwardKnockback = 3.0f;

        [Header("Player Recoil & Pogo")]
        [Min(0f)] public float horizontalRecoil = 4.6f;
        [Min(0f)] public float recoilLockTime = 0.065f;
        [Min(0f)] public float upwardRecoil = 0f;
        [Min(0.1f)] public float pogoSpeed = 12.2f;

        [Header("Impact Feel")]
        [Range(0f, 0.12f)] public float hitStop = 0.038f;
        [Range(0f, 0.12f)] public float pogoHitStop = 0.048f;
        [Range(0f, 0.15f)] public float killHitStop = 0.075f;
        [Range(0f, 0.25f)] public float cameraImpulse = 0.065f;
        [Range(0f, 0.25f)] public float cameraShake = 0.042f;
        [Range(0f, 0.25f)] public float killCameraShake = 0.085f;
    }
}
