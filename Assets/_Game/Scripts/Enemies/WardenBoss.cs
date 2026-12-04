using System;
using Ashbound.Combat;
using Ashbound.Relics;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ashbound.Enemies
{
    [RequireComponent(typeof(CombatHealth), typeof(Hurtbox), typeof(Rigidbody2D))]
    public sealed class WardenBoss : MonoBehaviour
    {
        public WardenDefinition definition;
        public SpriteRenderer art;
        public AudioSource music;
        public CombatHealth Health { get; private set; }
        public WardenState State { get; private set; }
        public WardenAttack CurrentAttack { get; private set; }
        public int Phase { get; private set; } = 1;
        public float FightDuration { get; private set; }
        public event Action Defeated;
        public EnemyStatus Status { get; set; }
        public Transform HostileEffects => moves?.Root;
        public bool RewardReady => State == WardenState.Defeated && Time.time >= deadline;
        public bool Manual { get; set; }
        public bool DebugGeometry { get; set; }
        public float Cooldown(int index) => Mathf.Max(0f, cooldowns[index] - Time.time);

        private WardenMoves moves;
        private CombatHealth player;
        private CombatFeedback effects;
        private Collider2D hurtbox;
        private Light2D auraLight;
        private System.Random random;
        private float[] cooldowns;
        private float deadline, fightStarted, flashUntil, minX, maxX, facing = -1f;
        private int previous = -1, repeated, sinceCollapse, attackIndex;
        private float transitionHeight, transitionStarted;
        private Vector2 flinch;

        public static WardenBoss Spawn(WardenDefinition definition, CombatHealth player, CombatFeedback effects,
            float width, int seed, Transform parent)
        {
            var boss = Instantiate(definition.prefab, definition.spawn, Quaternion.identity, parent);
            boss.player = player;
            boss.effects = effects;
            boss.minX = -width * 0.5f + definition.edgeMargin;
            boss.maxX = width * 0.5f - definition.edgeMargin;
            boss.random = new System.Random(unchecked(seed ^ 0x42AD37));
            boss.cooldowns = new float[definition.attacks.Length];
            boss.moves = new WardenMoves(boss, player, effects, boss.minX, boss.maxX);
            boss.FacePlayer();
            player.Died += boss.Stop;
            return boss;
        }

        private void Awake()
        {
            Health = GetComponent<CombatHealth>();
            hurtbox = GetComponent<Collider2D>();
            auraLight = GetComponentInChildren<Light2D>();
            hurtbox.enabled = false;
            Health.Damaged += OnDamaged;
            Health.Died += OnDeath;
        }

        private void OnDestroy()
        {
            if (player != null) player.Died -= Stop;
            Health.Damaged -= OnDamaged;
            Health.Died -= OnDeath;
            moves?.Dispose();
        }

        public void Introduce()
        {
            State = WardenState.Introduction;
            FacePlayer();
            Pose(definition.awaken);
            effects.tracker.Shake(0.24f);
            effects.Play(definition.arrival, 1f, 0.9f);
        }

        public void StartFight()
        {
            if (State is not (WardenState.Dormant or WardenState.Introduction) || !player.Alive) return;
            fightStarted = Time.time;
            hurtbox.enabled = true;
            if (definition.music != null)
            {
                music.clip = definition.music;
                music.Play();
            }
            Position();
        }

        public void Stop()
        {
            moves?.Clear();
            Status?.Clear();
            if (music != null) music.Stop();
            hurtbox.enabled = false;
            if (State != WardenState.Defeated) State = WardenState.Stopped;
        }

        private void FixedUpdate()
        {
            if (State is WardenState.Dormant or WardenState.Introduction or WardenState.Defeated or WardenState.Stopped)
                return;
            if (!player.Alive) { Stop(); return; }
            UpdateTint();
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
            if (UI.DeveloperConsole.FreezeEnemies)
            {
                deadline += Time.fixedDeltaTime;
                transitionStarted += Time.fixedDeltaTime;
                moves.Delay(Time.fixedDeltaTime);
                return;
            }
#endif
            switch (State)
            {
                case WardenState.Positioning:
                    if (Manual) break;
                    FacePlayer();
                    if (Time.time >= deadline && SelectAttack()) break;
                    Walk();
                    break;
                case WardenState.Telegraph when Time.time >= deadline:
                    State = WardenState.Executing;
                    float releaseAt = deadline;
                    deadline = releaseAt + moves.Release(releaseAt);
                    moves.Step();
                    Pose(CurrentAttack.field.executionPose);
                    break;
                case WardenState.Executing:
                    moves.Step();
                    if (CurrentAttack.move == WardenMove.Leap && transform.position.y <= definition.spawn.y + 0.05f)
                        Pose(definition.landing);
                    if (Time.time < deadline) break;
                    State = WardenState.Recovery;
                    deadline = Time.time + CurrentAttack.field.recovery * (Phase == 3 ? 0.90f : 1f);
                    Pose(definition.brace);
                    break;
                case WardenState.Transition:
                    float descent = Mathf.Clamp01((Time.time - transitionStarted) / 0.37f);
                    SetPosition(transform.position.x, Mathf.Lerp(transitionHeight, definition.spawn.y, descent * descent));
                    if (Time.time >= deadline) Position();
                    break;
                case WardenState.Recovery when Time.time >= deadline:
                    Position();
                    break;
            }
        }

        private void Position()
        {
            State = WardenState.Positioning;
            CurrentAttack = null;
            deadline = Time.time + definition.minPositioning * (Phase == 3 ? 0.68f : 1f);
            Pose(definition.idle);
        }

        private void Walk()
        {
            float distance = Mathf.Abs(player.transform.position.x - transform.position.x);
            if (distance < 2.5f)
            {
                Pose(definition.idle);
                return;
            }
            float frost = Mathf.Lerp(Status != null ? Status.MovementScale : 1f, 1f, definition.frostResistance);
            float speed = definition.speed * (1f + (Phase - 1) * 0.14f) * frost;
            SetPosition(transform.position.x + facing * speed * Time.fixedDeltaTime, definition.spawn.y);
            Pose(Mathf.FloorToInt(Time.time * (5f + Phase)) % 2 == 0 ? definition.stride : definition.idle);
        }

        private bool SelectAttack()
        {
            Vector2 delta = player.transform.position - transform.position;
            if (Phase == 3 && sinceCollapse >= 3)
            {
                for (int i = 0; i < definition.attacks.Length; i++)
                    if (definition.attacks[i].move == WardenMove.Collapse && Weight(i, delta) > 0f)
                    { Begin(i); return true; }
            }

            float total = 0f;
            for (int i = 0; i < definition.attacks.Length; i++) total += Weight(i, delta);
            if (total <= 0f) return false;
            float roll = (float)random.NextDouble() * total;
            for (int i = 0; i < definition.attacks.Length; i++)
            {
                roll -= Weight(i, delta);
                if (roll >= 0f) continue;
                Begin(i);
                return true;
            }
            return false;
        }

        private float Weight(int index, Vector2 delta)
        {
            var option = definition.attacks[index];
            float distance = Mathf.Abs(delta.x);
            if (option.phase > Phase || Time.time < cooldowns[index] || distance < option.minDistance ||
                distance > option.maxDistance || delta.y > option.maxHeight || (index == previous && repeated >= 2))
                return 0f;
            if (option.move == WardenMove.Charge && Mathf.Abs(ClampX(transform.position.x + facing * option.field.speed * option.travel)
                - transform.position.x) < 4f) return 0f;
            if (option.move == WardenMove.Collapse && sinceCollapse < 2 && sinceCollapse >= 0) return 0f;
            float context = option.move switch
            {
                WardenMove.Hammer when distance < 4f => 2f,
                WardenMove.Leap when distance > 7f || delta.y > 1.8f => 2f,
                WardenMove.Charge when distance > 8f => 1.6f,
                WardenMove.Chain when distance > 4.5f => 1.5f,
                _ => 1f
            };
            return option.weight * context * (index == previous ? 0.24f : 1f);
        }

        private void Begin(int index)
        {
            attackIndex = index;
            CurrentAttack = definition.attacks[index];
            repeated = index == previous ? repeated + 1 : 1;
            previous = index;
            sinceCollapse = CurrentAttack.move == WardenMove.Collapse ? 0 : sinceCollapse + 1;
            FacePlayer();
            State = WardenState.Telegraph;
            deadline = Time.time + CurrentAttack.field.anticipation;
            moves.Telegraph(CurrentAttack, facing);
            Pose(CurrentAttack.field.preparationPose);
        }

        private void OnDamaged(Strike strike)
        {
            if (!Health.Alive || State == WardenState.Stopped) return;
            flashUntil = Time.time + 0.085f;
            flinch = strike.Direction * 0.085f;
            float remaining = (float)Health.Current / Health.maximum;
            int next = remaining <= definition.thirdPhase ? 3 : remaining <= definition.secondPhase ? 2 : 1;
            if (next > Phase) ChangePhase(next);
        }

        private void ChangePhase(int next)
        {
            bool final = next == 3 && Phase != 3;
            Phase = next;
            moves.Clear();
            if (CurrentAttack != null) cooldowns[attackIndex] = Time.time + CurrentAttack.field.cooldown;
            CurrentAttack = null;
            if (final) sinceCollapse = -1;
            transitionHeight = transform.position.y;
            transitionStarted = Time.time;
            State = WardenState.Transition;
            deadline = Time.time + definition.phasePause;
            Pose(definition.brace);
            effects.RewardBurst((Vector2)transform.position + Vector2.up * 2.5f, new Color(1f, 0.46f, 0.3f));
            music.pitch = next == 3 ? 1.1f : next == 2 ? 1.05f : 1f;
            effects.Play(definition.phaseCue, next == 3 ? 0.85f : 1f, 0.87f);
        }

        private void OnDeath()
        {
            if (State == WardenState.Stopped || !player.Alive) return;
            FightDuration = Mathf.Max(0f, Time.time - fightStarted);
            State = WardenState.Defeated;
            CurrentAttack = null;
            Stop();
            SetPosition(transform.position.x, definition.spawn.y);
            Pose(definition.defeated);
            art.color = Color.white;
            art.transform.localPosition = Vector3.zero;
            if (auraLight != null) auraLight.enabled = false;
            effects.Play(definition.defeatCue, 1f, 0.9f);
            effects.RewardBurst((Vector2)transform.position + Vector2.up * 1.5f, new Color(1f, 0.68f, 0.36f));
            deadline = Time.time + definition.defeatPause;
            Defeated?.Invoke();
        }

        internal float ClampX(float x) => Mathf.Clamp(x, minX, maxX);
        internal void SetPosition(float x, float y) => transform.position = new Vector2(ClampX(x), y);
        internal void FinishMove() => cooldowns[attackIndex] = Time.time + CurrentAttack.field.cooldown;

        private void FacePlayer()
        {
            float distance = player.transform.position.x - transform.position.x;
            if (Mathf.Abs(distance) < 0.08f) return;
            facing = Mathf.Sign(distance);
            art.flipX = facing < 0f;
        }

        private void Pose(Sprite sprite) => art.sprite = sprite != null ? sprite : definition.idle;

        private void UpdateTint()
        {
            art.transform.localPosition = flinch * Mathf.Clamp01((flashUntil - Time.time) / 0.085f);
            art.color = Time.time < flashUntil ? new Color(1f, 0.70f, 0.58f) : Phase switch
            {
                2 => new Color(1f, 0.94f, 0.88f),
                3 => new Color(1f, 0.77f, 0.63f),
                _ => Color.white
            };
            if (auraLight != null && auraLight.enabled)
            {
                auraLight.intensity = Phase == 3 ? 1.75f + Mathf.Sin(Time.time * 7f) * 0.25f : Phase == 2 ? 1.35f : 1.0f;
                auraLight.color = Phase == 3 ? new Color(1f, 0.38f, 0.22f) : new Color(1f, 0.58f, 0.30f);
            }
        }

#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
        internal void SetTestHealth(int value)
        {
            if (!Health.Alive) return;
            Health.RestoreHealth(value, Health.maximum);
            int phase = (float)value / Health.maximum <= definition.thirdPhase ? 3 :
                (float)value / Health.maximum <= definition.secondPhase ? 2 : 1;
            if (phase != Phase && State is not (WardenState.Dormant or WardenState.Introduction or WardenState.Stopped))
                ChangePhase(phase);
        }
#endif

        public bool ForceMove(WardenMove move)
        {
            if (!UI.GameSession.DeveloperToolsAvailable || State is WardenState.Defeated or WardenState.Stopped or WardenState.Dormant or WardenState.Introduction) return false;
            int index = Array.FindIndex(definition.attacks, attack => attack.move == move);
            if (index < 0) return false;
            moves.Clear();
            SetPosition(transform.position.x, definition.spawn.y);
            Begin(index);
            return true;
        }

        public bool ForcePhase(int phase)
        {
            if (!UI.GameSession.DeveloperToolsAvailable || !player.Alive || State is WardenState.Dormant or WardenState.Introduction or WardenState.Defeated or WardenState.Stopped ||
                phase is < 1 or > 3) return false;
            Health.InitializeStartingHealth(Health.maximum);
            int cap = phase == 3 ? Mathf.FloorToInt(definition.thirdPhase * Health.maximum) :
                phase == 2 ? Mathf.FloorToInt(definition.secondPhase * Health.maximum) : Health.maximum;
            if (cap < Health.maximum) Health.Receive(new Strike(player, Health.maximum - cap, Vector2.zero));
            if (Phase != phase || State != WardenState.Transition) ChangePhase(phase);
            return true;
        }

        private void OnDrawGizmos()
        {
            if (!DebugGeometry || hurtbox == null) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(hurtbox.bounds.center, hurtbox.bounds.size);
        }
    }
}
