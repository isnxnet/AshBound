using UnityEngine;

namespace Ashbound.Combat
{
    [RequireComponent(typeof(CombatHealth), typeof(Collider2D))]
    public sealed class Hurtbox : MonoBehaviour
    {
        public CombatHealth Health { get; private set; }
        private void Awake() => Health = GetComponent<CombatHealth>();
        private void OnDrawGizmosSelected()
        {
            var bounds = GetComponent<Collider2D>().bounds;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(bounds.center, bounds.size);
        }
    }
}
