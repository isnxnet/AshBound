using Ashbound.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashbound.Combat
{
    [DefaultExecutionOrder(10)]
    public sealed class PlayerSword : MonoBehaviour
    {
        public WeaponDefinition weapon;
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
        private bool comboEligible;
        private AttackToken attack;

        public Vector2 Aim { get; private set; }
        public bool Finisher => finisher;
        public bool IsSwinging => swinging;
        public float RecoveryRemaining => Mathf.Max(0f, nextSwing - Time.time);
        public event System.Action<WeaponDefinition, Vector2> AttackStarted;
        public event System.Action<WeaponProjectile> ProjectileSpawned;

        private void Awake()
        {
            health = GetComponent<CombatHealth>();
            motor = GetComponent<PlayerMotor>();
            hitbox = GetComponent<MeleeHitbox>();
            visual = GetComponent<MovementVisual>();

            health.Damaged += OnHit;
            health.Died += OnDeath;
            motor.DashStarted += OnDash;
            motor.Landed += OnLanding;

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
            {
                motor.DashStarted -= OnDash;
                motor.Landed -= OnLanding;
            }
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

        private void OnLanding(float speed)
        {
            if (effects != null)
                effects.Play(effects.landing, 1.08f - Mathf.Min(speed, 18f) * 0.01f,
                    Mathf.Lerp(0.12f, 0.38f, Mathf.InverseLerp(3f, 17f, speed)), 0.1f);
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
            finisher = false;
            comboEligible = false;
            EndSwing(true);
        }

        internal void Equip(WeaponDefinition definition)
        {
            CancelForRoomTransition();
            weapon = definition;
        }

        public void QueueAttack(int vertical)
        {
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
            if (motor.Flying) return;
#endif
            if (!health.Alive || motor.IsCrouched || motor.WantsCrouch)
                return;
            queuedAim = vertical;
            queuedUntil = Time.time + weapon.inputBuffer;
        }

        private void Update()
        {
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
            if (UI.DeveloperConsole.PointingAtLauncher && Mouse.current?.leftButton.wasPressedThisFrame == true) return;
#endif
            var pad = Gamepad.current;
            if (!UI.GamePause.BlockGameplay && (UI.GameBindings.Pressed(UI.GameAction.Attack) || pad?.buttonWest.wasPressedThisFrame == true))
            {
                float y = pad?.leftStick.y.ReadValue() ?? 0f;
                int aim = UI.GameBindings.Held(UI.GameAction.AimUp) || y > 0.55f ? 1
                    : (UI.GameBindings.Held(UI.GameAction.AimDown) || y < -0.55f ? -1 : 0);
                QueueAttack(aim);
            }
        }

        private void FixedUpdate()
        {
            float now = Time.time;

            if (motor.IsCrouched || motor.WantsCrouch || UI.GamePause.BlockGameplay) queuedUntil = -1f;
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
                opened = true;
                if (weapon.style == WeaponStyle.Projectile)
                    LaunchProjectile();
                else
                {
                    GetAttackDimensions(Aim, finisher, out float reach, out float width);
                    hitbox.Begin(Aim, reach, width, finisher, weapon.active + 0.045f, weaponFrames: weapon.slashFrames);
                }
            }
            if (weapon.style == WeaponStyle.Projectile) return;

            float knockbackForce = ResolveKnockback(Aim);
            var hitResult = hitbox.SampleHits(weapon.damage, knockbackForce, Aim == Vector2.down && weapon.allowPogo,
                weapon.style == WeaponStyle.HeavyMelee, weapon, attack);
            if (hitResult.HitCount > 0)
            {
                ApplyPlayerImpactReaction();
                TriggerSwingFeedback(hitResult);
            }
        }

        private void BeginSwing(float now)
        {
            finisher = comboEligible && !finisher && now <= nextSwing + weapon.comboWindow;
            comboEligible = weapon.style == WeaponStyle.FastMelee;
            Aim = queuedAim > 0 && weapon.allowUp ? Vector2.up
                : (queuedAim < 0 && weapon.allowDown && !motor.IsGrounded ? Vector2.down : Vector2.right * motor.Facing);

            attack = new AttackToken();
            started = now;
            nextSwing = now + weapon.Cycle;
            swinging = true;
            opened = false;
            bounced = false;
            recoilApplied = false;
            hitStopTriggeredThisSwing = false;
            queuedUntil = -1f;

            motor.SetFacingLocked(true);
            motor.SetAttackMovementScale(weapon.movementScale);

            if (visual != null)
                visual.PlayAttack(Aim, finisher, weapon.windup + weapon.active + weapon.recovery * 0.45f, weapon.style);

            if (effects != null)
            {
                if (weapon.style == WeaponStyle.FastMelee) effects.PlaySwing(finisher);
                else if (weapon.style == WeaponStyle.HeavyMelee) effects.Play(weapon.attackSound);
            }
            AttackStarted?.Invoke(weapon, Aim);
        }

        private void LaunchProjectile()
        {
            if (weapon.projectile == null || effects == null) return;
            effects.Play(weapon.attackSound);
            effects.WeaponEffect(weapon.impactSprite, hitbox.Origin, Aim, 0.12f, 0.44f);
            var projectile = Instantiate(weapon.projectile, hitbox.Origin, Quaternion.identity, effects.TransientRoot);
            projectile.Launch(health, effects, weapon, Aim, attack);
            ProjectileSpawned?.Invoke(projectile);
        }

        private void EndSwing(bool hideSlashImmediately = false)
        {
            hitbox.End(hideSlashImmediately);
            if (hideSlashImmediately && visual != null) visual.CancelAttackPose();
            swinging = false;
            if (motor != null)
            {
                motor.SetFacingLocked(false);
                motor.SetAttackMovementScale(1f);
            }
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
            if (Aim == Vector2.down && weapon.allowPogo)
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
            bool pogoHit = Aim == Vector2.down && weapon.allowPogo;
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
                impulse,
                weapon);
        }

        private void LateUpdate()
        {
            if (visual != null)
                visual.SetInvulnerableBlink(health != null && health.Alive && health.IsImmune && !motor.IsDashing);

            RenderHeldWeapon();

            if (motor.IsDashing && Time.time >= nextGhost)
            {
                if (effects != null && visual != null)
                    effects.Ghost(visual.View);
                nextGhost = Time.time + 0.045f;
            }
        }

        private void RenderHeldWeapon()
        {
            if (blade == null) return;
            blade.enabled = weapon.worldSprite != null;
            if (!blade.enabled) return;
            blade.sprite = weapon.worldSprite;
            blade.flipY = motor.Facing < 0;
            // Carry the equipped weapon low while the player passes beneath masonry.
            blade.transform.localPosition = new Vector3(motor.Facing * (motor.IsCrouched ? .16f : .24f),
                motor.IsCrouched ? .42f : .86f);
            float tilt = motor.IsCrouched ? 4f : 64f;
            float angle = motor.Facing > 0 ? tilt : 180f - tilt;
            if (swinging)
            {
                float aim = Vector2.SignedAngle(Vector2.right, Aim);
                float age = Time.time - started;
                angle = weapon.style == WeaponStyle.Projectile ? (opened ? aim : aim + 28f * motor.Facing) :
                    age < weapon.windup ? aim + 105f * motor.Facing :
                    aim + Mathf.Lerp(80f, -55f, (age - weapon.windup) / weapon.active) * motor.Facing;
            }
            blade.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
