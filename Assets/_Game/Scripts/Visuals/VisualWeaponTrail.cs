using Ashbound.Combat;
using UnityEngine;

namespace Ashbound.Visuals
{
    [DisallowMultipleComponent, RequireComponent(typeof(LineRenderer))]
    public sealed class VisualWeaponTrail : MonoBehaviour
    {
        [SerializeField] private PlayerSword sword;
        [SerializeField, Min(.02f)] private float duration = .18f;
        [SerializeField, Min(.1f)] private float radius = 1.13f;
        [SerializeField, Range(15f, 140f)] private float sweep = 98f;
        [SerializeField] private Vector2 pivotOffset = new(.33f, .92f);
        [SerializeField, ColorUsage(true, true)] private Color tint = new(1.4f, .89f, .43f, .72f);

        private const int Segments = 20;
        private LineRenderer line;
        private float began, aimAngle, facing;
        private bool playing;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.positionCount = Segments + 1;
            line.enabled = false;
        }

        private void OnEnable()
        {
            if (sword != null) sword.AttackStarted += OnAttack;
        }

        private void OnDisable()
        {
            if (sword != null) sword.AttackStarted -= OnAttack;
            playing = false;
            if (line != null) line.enabled = false;
        }

        private void OnAttack(WeaponDefinition weapon, Vector2 direction)
        {
            if (weapon.style == WeaponStyle.Projectile || direction == Vector2.zero) return;
            began = UI.GamePause.CosmeticTime;
            aimAngle = Vector2.SignedAngle(Vector2.right, direction);
            facing = direction.x < -.01f ? -1f : 1f;
            playing = true;
        }

        private void LateUpdate()
        {
            if (!playing) return;
            float progress = (UI.GamePause.CosmeticTime - began) / duration;
            if (progress >= 1f)
            {
                line.enabled = false;
                playing = false;
                return;
            }

            float head = Mathf.Clamp01(progress * 1.75f);
            float tail = Mathf.Clamp01(head - .54f + Mathf.Max(0f, progress - .57f));
            var origin = sword.transform.position + new Vector3(pivotOffset.x * facing, pivotOffset.y);
            for (int i = 0; i <= Segments; i++)
            {
                float arc = Mathf.Lerp(tail, head, i / (float)Segments);
                float angle = (aimAngle + (.5f - arc) * sweep * facing) * Mathf.Deg2Rad;
                line.SetPosition(i, origin + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }

            Color color = tint;
            color.a *= (1f - progress) * (UI.GameSession.Settings.reducedFlash ? .35f : 1f);
            line.startColor = new Color(color.r, color.g, color.b, 0);
            line.endColor = color;
            line.enabled = true;
        }
    }
}
