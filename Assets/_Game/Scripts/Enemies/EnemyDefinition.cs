using Ashbound.Combat;
using UnityEngine;

namespace Ashbound.Enemies
{
    public enum EnemyKind { Guard, Archer, Sentinel, Bomber, Bat, Acolyte }

    [CreateAssetMenu(menuName = "Ashbound/Enemy")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        public EnemyKind kind;
        public string title, weapon;
        public CombatHealth prefab;
        [Min(1)] public int health = 5, difficulty = 2;
        [Min(0.1f)] public float speed = 2.8f, acceleration = 12f, sight = 11f, preferredDistance = 5f;
        [Min(0.1f)] public float knockbackResistance = 1f, stagger = 0.2f;
        [Range(0f, 0.6f)] public float slowResistance;
        public Vector2 bodySize = new(0.85f, 1.72f);
        public bool Flying => kind == EnemyKind.Bat;
        public bool Heavy => kind == EnemyKind.Sentinel;

        public EnemyAttack[] attacks;
        public Sprite idle, stride, prepare, strike, defend, hurt, death;
        public AudioClip deathCue;
    }

    public static class EnemyIdentity
    {
        public static bool IsEnemy(CombatHealth health) => health != null &&
            (health.TryGetComponent<EnemyActor>(out _) || health.TryGetComponent<PrisonGuard>(out _) ||
             health.TryGetComponent<WardenBoss>(out _));
    }
}
