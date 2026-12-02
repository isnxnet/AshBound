using UnityEngine;

namespace Ashbound.Enemies
{
    public enum EnemyAttackKind { Arrow, Sweep, Shockwave, Bomb, Dive, Bolt, Rune }

    [CreateAssetMenu(menuName = "Ashbound/Enemy Attack")]
    public sealed class EnemyAttack : ScriptableObject
    {
        public EnemyAttackKind kind;
        [Min(1)] public int damage = 1;
        [Min(0)] public float knockback = 4.5f, minRange, range = 8f;
        [Min(0.15f)] public float anticipation = 0.4f;
        [Min(0.02f)] public float active = 0.16f;
        [Min(0.05f)] public float recovery = 0.45f;
        [Min(0)] public float cooldown = 0.65f;
        public bool armoredWindup;
        [Min(0.1f)] public float speed = 12f, radius = 0.12f, lifetime = 1.1f;
        [Min(0)] public float gravity, warning, linger;
        [Min(0.1f)] public float tick = 0.7f;
        public Vector2 area = new(2f, 1.3f);
        public Color accent = new(1f, 0.55f, 0.35f);
        public Sprite projectileSprite, warningSprite, impactSprite, lingerSprite;
        public Sprite preparationPose, executionPose;
        public EnemyProjectile projectile;
        public EnemyHazard hazard;
        public AudioClip prepareCue, releaseCue, impactCue;

        public bool IsMajor => kind is EnemyAttackKind.Bomb or EnemyAttackKind.Rune or EnemyAttackKind.Shockwave;
        public float Reservation => anticipation + (kind == EnemyAttackKind.Bomb ? lifetime : 0f) +
            warning + Mathf.Max(active, linger) + 0.15f;
    }
}
