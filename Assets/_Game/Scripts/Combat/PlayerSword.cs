using Ashbound.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashbound.Combat
{
    [DefaultExecutionOrder(10)]
    public sealed class PlayerSword : MonoBehaviour
    {
        public SwordDefinition weapon;
        public SpriteRenderer blade;
        public CombatFeedback effects;
        [Min(0f)] public float dashImmunity = 0.15f;

        private CombatHealth health;
        private PlayerMotor motor;
        private MeleeHitbox hitbox;
        private MovementVisual visual;

        private float started;
        private float nextSwing;
        private float queuedUntil = -1f;
        private float nextGhost;
        private int queuedAim;
        private bool swinging;
        private bool opened;
        private bool finisher;
        private bool bounced;
        private bool recoilApplied;
        private bool hitStopTriggeredThisSwing;

        public Vector2 Aim { get; private set; }
        public bool Finisher => finisher;
        public bool IsSwinging => swinging;

        private void Awake()
        {
            health = GetComponent<CombatHealth>();
            motor = GetComponent<PlayerMotor>();
            hitbox = GetComponent<MeleeHitbox>();
            visual = GetComponent<MovementVisual>();

            health.Damaged += OnHit;
            health.Died += OnDeath;
            motor.DashStarted += OnDash;

            if (blade != null)
                blade.enabled = false;
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Damaged -= OnHit;
                health.Died -= OnDeath;
            }
            if (motor != null)
                motor.DashStarted -= OnDash;
        }

        private void OnHit(Strike strike)
        {
            if (visual != null)
                visual.PlayHurt(0.16f, 0.10f);

            float dir = strike.Direction.x;
            if (Mathf.Abs(dir) < 0.1f)
                dir = -motor.Facing;
            Vector2 knock = new Vector2(Mathf.Sign(dir) * 5.6f, 4.2f);
            if (strike.Impulse.sqrMagnitude > 0.1f)
                knock = new Vector2(Mathf.Sign(strike.Impulse.x) * Mathf.Max(5.2f, Mathf.Abs(strike.Impulse.x)), Mathf.Max(3.6f, strike.Impulse.y));

            motor.ApplyDamageKnockback(knock, motor.Settings != null ? motor.Settings.hurtControlLock : 0.16f);

            Vector2 hitPoint = strike.HitPoint.sqrMagnitude > 0.001f ? strike.HitPoint : hitbox.Origin;
            if (effects != null)
            {
                effects.ImpactStrike(
                    hitPoint,
                    strike.Direction,
                    !health.Alive,
                    false,
                    true,
                    effects.playerHurtHitStop,
                    effects.shake * 1.35f,
                    effects.cameraImpulse * 1.1f);
            }
        }

        private void OnDash()
        {
            health.Protect(Mathf.Min(dashImmunity, motor.DashTimeLeft));
            if (effects != null)
                effects.Play(effects.dash, 1f + Random.Range(-0.04f, 0.04f), 0.72f, 0.03f);
            nextGhost = 0f;
            if (swinging)
                EndSwing();
        }

        private void OnDeath()
        {
            EndSwing();
            if (blade != null)
                blade.enabled = false;
            GetComponent<PlayerControls>().enabled = false;
            motor.ClearInput();
            motor.enabled = false;
            GetComponent<Rigidbody2D>().simulated = false;
            if (visual != null)
                visual.PlayDeath();
            if (effects != null)
                effects.Burst(hitbox.Origin, true);
            enabled = false;
        }

        public void CancelForRoomTransition()
        {
            queuedUntil = -1f;
            nextSwing = 0f;
            finisher = false;
            EndSwing(true);
        }

        public void QueueAttack(int vertical)
        {
            if (!health.Alive)
                return;
            queuedAim = vertical;
            queuedUntil = Time.time + weapon.inputBuffer;
        }

        private void Update()
        {
            var keys = Keyboard.current;
            var pad = Gamepad.current;
            if (Mouse.current?.leftButton.wasPressedThisFrame == true || pad?.buttonWest.wasPressedThisFrame == true)
            {
                float y = pad?.leftStick.y.ReadValue() ?? 0f;
                int aim = keys?.wKey.isPressed == true || y > 0.55f ? 1
                    : (keys?.sKey.isPressed == true || y < -0.55f ? -1 : 0);
                QueueAttack(aim);
            }
        }

        private void FixedUpdate()
        {
            float now = Time.time;

            if (queuedUntil >= now && now >= nextSwing && !motor.IsDashing && !motor.IsHurt)
                BeginSwing(now);

            if (!swinging)
                return;

            float age = now - started;
            if (age >= weapon.windup + weapon.active)
            {
                EndSwing();
                return;
            }

            if (age < weapon.windup)
                return;

            if (!opened)
            {
                GetAttackDimensions(Aim, finisher, out float reach, out float width);
                hitbox.Begin(Aim, reach, width, finisher, weapon.active + 0.045f);
                opened = true;
            }

            float knockbackForce = ResolveKnockback(Aim);
            var hitResult = hitbox.SampleHits(weapon.damage, knockbackForce, Aim == Vector2.down, false);
            if (hitResult.HitCount > 0)
            {
                ApplyPlayerImpactReaction();
                TriggerSwingFeedback(hitResult);
            }
        }

        private void BeginSwing(float now)
        {
            finisher = !finisher && nextSwing > 0f && now <= nextSwing + weapon.comboWindow;
            Aim = queuedAim > 0 ? Vector2.up
                : (queuedAim < 0 && !motor.IsGrounded ? Vector2.down : Vector2.right * motor.Facing);

            started = now;
            nextSwing = now + weapon.windup + weapon.active + weapon.recovery;
            swinging = true;
            opened = false;
            bounced = false;
            recoilApplied = false;
            hitStopTriggeredThisSwing = false;
            queuedUntil = -1f;

            motor.SetFacingLocked(true);

            if (visual != null)
                visual.PlayAttack(Aim, finisher, weapon.windup + weapon.active + weapon.recovery * 0.45f);

            if (effects != null)
                effects.PlaySwing(finisher);
        }

        private void EndSwing(bool hideSlashImmediately = false)
        {
            hitbox.End(hideSlashImmediately);
            swinging = false;
            if (motor != null)
                motor.SetFacingLocked(false);
        }

        private void GetAttackDimensions(Vector2 aim, bool isFinisher, out float reach, out float width)
        {
            if (aim.y > 0.5f)
            {
                reach = weapon.upReach;
                width = weapon.upWidth;
            }
            else if (aim.y < -0.5f)
            {
                reach = weapon.downReach;
                width = weapon.downWidth;
            }
            else
            {
                reach = weapon.reach + (isFinisher ? weapon.finisherReachBonus : 0f);
                width = weapon.width;
            }
        }

        private float ResolveKnockback(Vector2 aim)
        {
            if (aim.y > 0.5f)
                return weapon.upwardKnockback;
            if (aim.y < -0.5f)
                return weapon.downwardKnockback;
            return weapon.knockback;
        }

        private void ApplyPlayerImpactReaction()
        {
            if (Aim == Vector2.down)
            {
                if (!bounced)
                {
                    motor.Bounce(weapon.pogoSpeed);
                    if (effects != null)
                        effects.PlayPogoImpact();
                    bounced = true;
                }
                return;
            }

            if (recoilApplied)
                return;
            recoilApplied = true;

            if (Mathf.Abs(Aim.x) > 0.5f && weapon.horizontalRecoil > 0f)
            {
                motor.ApplyAttackRecoil(new Vector2(-Mathf.Sign(Aim.x) * weapon.horizontalRecoil, 0f), weapon.recoilLockTime);
            }
            else if (Aim.y > 0.5f && !motor.IsGrounded && weapon.upwardRecoil > 0f)
            {
                motor.ApplyAttackRecoil(new Vector2(0f, -weapon.upwardRecoil), weapon.recoilLockTime * 0.6f);
            }
        }

        private void TriggerSwingFeedback(MeleeHitbox.HitResult hitResult)
        {
            if (effects == null || hitStopTriggeredThisSwing)
                return;

            hitStopTriggeredThisSwing = true;
            bool killed = hitResult.KilledAny;
            bool pogoHit = Aim == Vector2.down;
            float freeze = killed ? weapon.killHitStop : (pogoHit ? weapon.pogoHitStop : weapon.hitStop);
            float shake = killed ? weapon.killCameraShake : weapon.cameraShake;
            float impulse = killed ? weapon.cameraImpulse * 1.35f : weapon.cameraImpulse;

            effects.ImpactStrike(
                hitResult.LastHitPoint,
                Aim,
                killed,
                pogoHit,
                false,
                freeze,
                shake,
                impulse);
        }

        private void LateUpdate()
        {
            if (visual != null)
                visual.SetInvulnerableBlink(health != null && health.Alive && health.IsImmune && !motor.IsDashing);

            if (blade != null)
                blade.enabled = false;

            if (motor.IsDashing && Time.time >= nextGhost)
            {
                if (effects != null && visual != null)
                    effects.Ghost(visual.View);
                nextGhost = Time.time + 0.045f;
            }
        }
    }
}
