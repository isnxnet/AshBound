using UnityEngine;

namespace Ashbound.Combat
{
    [CreateAssetMenu(menuName = "Ashbound/Straight Sword")]
    public sealed class SwordDefinition : ScriptableObject
    {
        [Min(1)] public int damage = 2;
        [Min(0.1f)] public float reach = 1.85f, width = 1.02f, knockback = 3.8f;
        [Min(0.01f)] public float windup = 0.045f, active = 0.11f, recovery = 0.15f;
        [Min(0.01f)] public float inputBuffer = 0.15f, comboWindow = 0.38f, pogoSpeed = 11.5f;
        [Min(0)] public float finisherReachBonus = 0.2f;
    }
}
