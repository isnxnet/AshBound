using UnityEngine;
using UnityEngine.Events;

namespace Ashbound.Player
{
    public sealed class ProximityInteractable : MonoBehaviour
    {
        public string prompt;
        [Min(0.1f)] public float radius = 1.45f;
        public UnityEvent onInteract = new();

        public bool CanReach(Vector2 player) => isActiveAndEnabled &&
            (player - (Vector2)transform.position).sqrMagnitude <= radius * radius;

        public void Interact() => onInteract.Invoke();

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.85f, 0.65f, 0.36f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
