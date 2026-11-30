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
        [Min(0)] public float dashImmunity = 0.13f;
        private CombatHealth health;
        private PlayerMotor motor;
        private MeleeHitbox hitbox;
        private float started, nextSwing, queuedUntil = -1, flashUntil, nextGhost;
        private int queuedAim;
        private bool swinging, opened, finisher, bounced;
        public Vector2 Aim { get; private set; }
        public bool Finisher => finisher;
        private SpriteRenderer model;

        private void Awake()
        {
            health = GetComponent<CombatHealth>();
            motor = GetComponent<PlayerMotor>();
            hitbox = GetComponent<MeleeHitbox>();
            model = GetComponent<MovementVisual>().View;
            health.Damaged += OnHit;
            health.Died += OnDeath;
            motor.DashStarted += OnDash;
        }

        private void OnHit(Strike strike)
        {
            flashUntil = Time.time + 0.19f;
            motor.ApplyImpulse(strike.Impulse);
            effects.Impact(hitbox.Origin, health.Alive);
        }

        private void OnDash()
        {
            health.Protect(Mathf.Min(dashImmunity, motor.DashTimeLeft));
            effects.Play(effects.dash);
            nextGhost = 0;
        }

        private void OnDeath()
        {
            hitbox.End();
            blade.enabled = false;
            GetComponent<PlayerControls>().enabled = false;
            motor.ClearInput();
            motor.enabled = false;
            GetComponent<Rigidbody2D>().simulated = false;
            model.enabled = false;
            effects.Burst(hitbox.Origin, true);
            enabled = false;
        }

        public void QueueAttack(int vertical)
        {
            if (!health.Alive) return;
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
                QueueAttack(keys?.wKey.isPressed == true || y > 0.55f ? 1 :
                    keys?.sKey.isPressed == true || y < -0.55f ? -1 : 0);
            }
        }

        private void FixedUpdate()
        {
            float now = Time.time;
            if (queuedUntil >= now && now >= nextSwing)
            {
                finisher = !finisher && nextSwing > 0 && now <= nextSwing + weapon.comboWindow;
                Aim = queuedAim > 0 ? Vector2.up : queuedAim < 0 && !motor.IsGrounded
                    ? Vector2.down : Vector2.right * motor.Facing;
                started = now;
                nextSwing = now + weapon.windup + weapon.active + weapon.recovery;
                swinging = true;
                opened = bounced = false;
                queuedUntil = -1;
                effects.Play(effects.swing, finisher ? 0.85f : 1.05f);
            }
            if (!swinging) return;
            float age = now - started;
            if (age >= weapon.windup + weapon.active)
            {
                hitbox.End();
                swinging = false;
                return;
            }
            if (age < weapon.windup) return;
            if (!opened)
            {
                hitbox.Begin(Aim, weapon.reach + (finisher ? weapon.finisherReachBonus : 0), weapon.width, finisher);
                opened = true;
            }
            if (hitbox.Sample(weapon.damage, weapon.knockback) && Aim == Vector2.down && !bounced)
            {
                motor.Bounce(weapon.pogoSpeed);
                effects.Play(effects.pogo);
                bounced = true;
            }
        }

        private void LateUpdate()
        {
            int facing = motor.Facing;
            blade.transform.localPosition = new Vector3(0.24f * facing, 0.78f, 0);
            float angle = facing > 0 ? 58 : 122;
            if (swinging)
            {
                float progress = Mathf.Clamp01((Time.time - started) / (weapon.windup + weapon.active));
                angle = Vector2.SignedAngle(Vector2.right, Aim) + Mathf.Lerp(62, -54, progress) * facing * (finisher ? -1 : 1);
            }
            blade.transform.rotation = Quaternion.Euler(0, 0, angle);
            model.color = Time.time < flashUntil ? new Color(1f, 0.52f, 0.45f) : Color.white;
            if (motor.IsDashing && Time.time >= nextGhost)
            {
                effects.Ghost(model);
                nextGhost = Time.time + 0.045f;
            }
        }
    }
}
