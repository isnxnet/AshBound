using UnityEngine;

namespace Ashbound.Combat
{
    public enum WeaponStyle { FastMelee, HeavyMelee, Projectile }
    public enum WeaponRarity { Common, Uncommon, Rare, Epic, Legendary }

    [CreateAssetMenu(menuName = "Ashbound/Weapon")]
    public class WeaponDefinition : ScriptableObject
    {
        [Header("Presentation")]
        public string displayName = "Straight Sword";
        [TextArea] public string description;
        public Sprite icon;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;

        public string id = "straight-sword";
        public WeaponStyle style;
        public WeaponRarity rarity;
        public bool startingAvailable = true;
        public bool lootAvailable = true;
        public Sprite worldSprite;
        public AudioClip attackSound, impactSound;
        public Sprite[] slashFrames;
        public Sprite impactSprite;
        public string Category => style switch
        {
            WeaponStyle.HeavyMelee => "Heavy melee",
            WeaponStyle.Projectile => "Ranged",
            _ => "Light melee"
        };
        public float Cycle => windup + active + recovery;
        public float EffectiveRange => style == WeaponStyle.Projectile
            ? Mathf.Min(projectileRange, projectileSpeed * projectileLifetime) : reach;

        [Header("Attack Rules")]
        public bool allowUp = true;
        public bool allowDown = true;
        public bool allowPogo = true;
        [Range(0.1f, 1f)] public float movementScale = 1f;

        [Header("Projectile")]
        public WeaponProjectile projectile;
        [Min(0.1f)] public float projectileSpeed = 19f;
        [Min(0.1f)] public float projectileRange = 9f;
        [Min(0.01f)] public float projectileLifetime = 0.55f;
        [Min(0.01f)] public float projectileRadius = 0.15f;

        [Header("Damage & Timing")]
        [Min(1)] public int damage = 2;
        [Min(0f)] public float windup = 0f;
        [Min(0.02f)] public float active = 0.10f;
        [Min(0.02f)] public float recovery = 0.13f;
        [Min(0.01f)] public float inputBuffer = 0.25f;
        [Min(0.01f)] public float comboWindow = 0.40f;

        [Header("Critical Hits")]
        [Range(0f, 1f)] public float criticalChance = 0.10f;
        [Min(1f)] public float criticalMultiplier = 1.5f;

        [Header("Hitbox Geometry")]
        [Min(0.1f)] public float reach = 2.05f;
        [Min(0.1f)] public float width = 1.15f;
        [Min(0f)] public float finisherReachBonus = 0.15f;
        [Min(0.1f)] public float upReach = 1.95f;
        [Min(0.1f)] public float upWidth = 1.28f;
        [Min(0.1f)] public float downReach = 1.95f;
        [Min(0.1f)] public float downWidth = 1.28f;

        [Header("Enemy Knockback & Stagger")]
        [Min(0f)] public float staggerScale = 1f;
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
