using Ashbound.Combat;
using UnityEngine;

namespace Ashbound.Player
{
    public sealed class MovementVisual : MonoBehaviour
    {
        public enum VisualState
        {
            Idle = 0,
            Run = 1,
            Rise = 2,
            Fall = 3,
            Land = 4,
            Dash = 5,
            AttackHoriz1 = 6,
            AttackHoriz2 = 7,
            AttackUp = 8,
            AttackDown = 9,
            Hurt = 10,
            Death = 11,
            HeavyAttack = 12,
            Cast = 13,
            Lower = 14,
            CrouchIdle = 15,
            Sneak = 16,
            Stand = 17
        }

        private static readonly int StateParam = Animator.StringToHash("State");
        private static readonly int RunSpeedParam = Animator.StringToHash("RunSpeed");
        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        [SerializeField] private PlayerMotor player;
        [SerializeField] private SpriteRenderer view;
        [SerializeField] private Animator animator;
        [SerializeField] private Sprite idle;
        [SerializeField] private Sprite[] run;
        [SerializeField] private Sprite rise;
        [SerializeField] private Sprite fall;
        [SerializeField] private Sprite land;
        [SerializeField] private Sprite dash;
        [SerializeField] private Sprite attackHoriz1;
        [SerializeField] private Sprite attackHoriz2;
        [SerializeField] private Sprite attackUp;
        [SerializeField] private Sprite attackDown;
        [SerializeField] private Sprite hurt;
        [SerializeField] private Sprite death;

        private float runTime;
        private float landTimer;
        private float attackTimer;
        private float hurtTimer;
        private float flashTimer;
        private bool invulnerableBlink;
        private bool dead, wasCrouched;
        private float stanceTimer;
        private VisualState attackState = VisualState.AttackHoriz1;
        private VisualState currentState = VisualState.Idle;
        private MaterialPropertyBlock propertyBlock;

        public SpriteRenderer View => view;
        public VisualState CurrentState => currentState;

        private void Awake()
        {
            propertyBlock = new MaterialPropertyBlock();
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
            if (player != null)
                player.Landed += OnLanded;
        }

        private void OnDestroy()
        {
            if (player != null)
                player.Landed -= OnLanded;
        }

        private void OnLanded(float fallSpeed)
        {
            if (dead || attackTimer > 0f)
                return;
            landTimer = fallSpeed > 9f ? 0.085f : 0.055f;
        }

        public void PlayAttack(Vector2 aim, bool finisher, float duration, WeaponStyle style = WeaponStyle.FastMelee)
        {
            if (dead)
                return;

            attackTimer = Mathf.Max(0.08f, duration);
            landTimer = 0f;
            if (style == WeaponStyle.HeavyMelee)
                attackState = VisualState.HeavyAttack;
            else if (style == WeaponStyle.Projectile)
                attackState = VisualState.Cast;
            else if (aim.y > 0.5f)
                attackState = VisualState.AttackUp;
            else if (aim.y < -0.5f)
                attackState = VisualState.AttackDown;
            else
                attackState = finisher ? VisualState.AttackHoriz2 : VisualState.AttackHoriz1;
        }

        public void PlayHurt(float duration, float flashDuration = 0.09f)
        {
            if (dead)
                return;
            hurtTimer = Mathf.Max(hurtTimer, duration);
            TriggerFlash(flashDuration, new Color(1f, 0.94f, 0.88f, 1f));
        }

        public void CancelAttackPose() => attackTimer = 0f;

        public void TriggerFlash(float duration, Color color)
        {
            flashTimer = Mathf.Max(flashTimer, duration);
            if (propertyBlock == null)
                propertyBlock = new MaterialPropertyBlock();
            view.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(FlashColorId, color);
            view.SetPropertyBlock(propertyBlock);
        }

        public void SetInvulnerableBlink(bool active) => invulnerableBlink = active;

        public void PlayDeath()
        {
            dead = true;
            attackTimer = 0f;
            hurtTimer = 0f;
            landTimer = 0f;
            flashTimer = 0f;
            invulnerableBlink = false;
            ApplyFlash(0f);
            SetVisualState(VisualState.Death);
        }

        public void ResetVisual()
        {
            dead = wasCrouched = false;
            stanceTimer = 0f;
            attackTimer = 0f;
            hurtTimer = 0f;
            landTimer = 0f;
            flashTimer = 0f;
            invulnerableBlink = false;
            view.enabled = true;
            view.color = Color.white;
            ApplyFlash(0f);
            SetVisualState(VisualState.Idle);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (landTimer > 0f) landTimer = Mathf.Max(0f, landTimer - dt);
            if (attackTimer > 0f) attackTimer = Mathf.Max(0f, attackTimer - dt);
            if (hurtTimer > 0f) hurtTimer = Mathf.Max(0f, hurtTimer - dt);

            if (flashTimer > 0f)
            {
                flashTimer = Mathf.Max(0f, flashTimer - dt);
                ApplyFlash(flashTimer > 0f ? 1f : 0f);
            }

            if (dead)
            {
                SetVisualState(VisualState.Death);
                UpdateFallbackSprite(VisualState.Death);
                return;
            }

            view.flipX = player.Facing < 0;

            if (invulnerableBlink && flashTimer <= 0f)
            {
                float alpha = Mathf.Repeat(Time.unscaledTime * 22f, 1f) < 0.5f ? 0.42f : 1f;
                view.color = new Color(1f, 1f, 1f, alpha);
            }
            else
            {
                view.color = Color.white;
            }

            if (wasCrouched != player.IsCrouched)
            {
                wasCrouched = player.IsCrouched;
                stanceTimer = .10f;
            }
            VisualState next = ResolveState();
            stanceTimer = Mathf.Max(0f, stanceTimer - dt);
            SetVisualState(next);
            UpdateFallbackSprite(next);
        }

        private VisualState ResolveState()
        {
            if (hurtTimer > 0f)
                return VisualState.Hurt;

            if (player.IsDashing)
                return VisualState.Dash;

            if (attackTimer > 0f)
                return attackState;

            if (player.IsCrouched)
                return stanceTimer > 0f ? VisualState.Lower :
                    Mathf.Abs(player.Velocity.x) > .2f ? VisualState.Sneak : VisualState.CrouchIdle;

            if (!player.IsGrounded)
                return player.Velocity.y > 0.2f ? VisualState.Rise : VisualState.Fall;

            if (stanceTimer > 0f) return VisualState.Stand;

            bool moving = Mathf.Abs(player.MoveInput) > 0.05f || Mathf.Abs(player.Velocity.x) > 3.2f;
            if (moving)
                return VisualState.Run;

            if (landTimer > 0f)
                return VisualState.Land;

            return VisualState.Idle;
        }

        private void SetVisualState(VisualState next)
        {
            currentState = next;
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetInteger(StateParam, (int)next);
                float speedRatio = player != null && player.Settings != null
                    ? Mathf.Clamp(Mathf.Abs(player.Velocity.x) / player.Settings.runSpeed, 0.85f, 1.15f)
                    : 1f;
                animator.SetFloat(RunSpeedParam, speedRatio);
            }
        }

        private void UpdateFallbackSprite(VisualState state)
        {
            // Only drive SpriteRenderer directly if Animator has no controller assigned.
            if (animator != null && animator.runtimeAnimatorController != null && animator.enabled)
                return;

            switch (state)
            {
                case VisualState.Dash:
                    view.sprite = dash != null ? dash : idle;
                    break;
                case VisualState.Rise:
                    view.sprite = rise != null ? rise : idle;
                    break;
                case VisualState.Fall:
                    view.sprite = fall != null ? fall : idle;
                    break;
                case VisualState.Land:
                    view.sprite = land != null ? land : idle;
                    break;
                case VisualState.AttackHoriz1:
                    view.sprite = attackHoriz1 != null ? attackHoriz1 : idle;
                    break;
                case VisualState.AttackHoriz2:
                    view.sprite = attackHoriz2 != null ? attackHoriz2 : (attackHoriz1 != null ? attackHoriz1 : idle);
                    break;
                case VisualState.AttackUp:
                    view.sprite = attackUp != null ? attackUp : idle;
                    break;
                case VisualState.AttackDown:
                    view.sprite = attackDown != null ? attackDown : idle;
                    break;
                case VisualState.Hurt:
                    view.sprite = hurt != null ? hurt : idle;
                    break;
                case VisualState.Death:
                    view.sprite = death != null ? death : idle;
                    break;
                case VisualState.Run:
                    if (run != null && run.Length > 0)
                    {
                        runTime = Mathf.Repeat(runTime + Time.deltaTime * 15f, run.Length);
                        view.sprite = run[(int)runTime];
                        return;
                    }
                    view.sprite = idle;
                    break;
                default:
                    view.sprite = idle;
                    break;
            }
            runTime = 0f;
        }

        private void ApplyFlash(float amount)
        {
            if (propertyBlock == null)
                propertyBlock = new MaterialPropertyBlock();
            view.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat(FlashAmountId, amount);
            view.SetPropertyBlock(propertyBlock);
        }
    }
}
