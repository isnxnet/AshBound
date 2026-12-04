using Ashbound.Combat;
using UnityEngine;

namespace Ashbound.Enemies
{
    internal sealed class WardenMoves
    {
        internal Transform Root { get; }
        private readonly WardenBoss boss;
        private readonly CombatHealth player;
        private readonly CombatFeedback effects;
        private readonly float minX, maxX;
        private WardenAttack move;
        private EnemyHazard chargeHit;
        private float facing, origin, destination, released;
        private bool running, finished;

        internal WardenMoves(WardenBoss boss, CombatHealth player, CombatFeedback effects, float minX, float maxX)
        {
            this.boss = boss;
            this.player = player;
            this.effects = effects;
            this.minX = minX;
            this.maxX = maxX;
            Root = new GameObject("Warden hostile effects").transform;
            Root.SetParent(effects.TransientRoot, false);
        }

        internal void Telegraph(WardenAttack attack, float direction)
        {
            move = attack;
            facing = direction;
            origin = boss.transform.position.x;
            finished = running = false;
            var data = attack.field;
            switch (attack.move)
            {
                case WardenMove.Hammer:
                case WardenMove.Chain:
                    Field(WeaponCenter(), data.anticipation);
                    break;
                case WardenMove.Rupture:
                    AshboundCombatVfx.BurstSparks(new Vector2(origin, boss.definition.spawn.y + .09f),
                        data.accent, 11, .8f, 3f, .65f, data.anticipation, Vector2.up, .34f, -2f);
                    break;
                case WardenMove.Charge:
                    destination = boss.ClampX(origin + facing * data.speed * attack.travel);
                    AshboundCombatVfx.BurstSparks(new Vector2(origin, boss.definition.spawn.y + .24f),
                        data.accent, 9, .8f, 3f, .65f, data.anticipation, Vector2.left * facing, .55f, -2f);
                    break;
                case WardenMove.Leap:
                    destination = boss.ClampX(Mathf.Clamp(player.transform.position.x, origin - data.range, origin + data.range));
                    Field(destination, data.anticipation + attack.travel);
                    break;
                case WardenMove.Collapse:
                    effects.tracker.Shake(0.14f);
                    Collapse();
                    break;
            }
            effects.Play(data.prepareCue, 1f, 0.71f);
        }

        internal float Release(float releaseTime)
        {
            released = releaseTime;
            running = true;
            var data = move.field;
            effects.Play(data.releaseCue, 1f, 0.73f);
            Vector2 fxCenter = (Vector2)boss.transform.position + Vector2.up * 0.6f;
            Ashbound.Visuals.CombatLightPool.SpawnBurst(fxCenter, new Color(1f, 0.45f, 0.22f), 2.1f, 0.5f, 5.2f, 0.24f);
            switch (move.move)
            {
                case WardenMove.Rupture:
                    Field(origin - 0.4f, 0f, Vector2.left * data.speed);
                    Field(origin + 0.4f, 0f, Vector2.right * data.speed);
                    AshboundCombatVfx.ExpandingRing(new Vector2(origin, boss.definition.spawn.y + 0.15f),
                        new Color(1f, 0.46f, 0.22f), 0.7f, 3.2f, 0.28f);
                    AshboundCombatVfx.BurstSparks(new Vector2(origin, boss.definition.spawn.y + 0.2f),
                        new Color(1f, 0.62f, 0.28f), 12, 2.5f, 6.8f, 1.2f, 0.34f, Vector2.up, 0.5f, -5f);
                    break;
                case WardenMove.Charge:
                    chargeHit = Field(origin, 0f, follow: true);
                    AshboundCombatVfx.BurstSparks(fxCenter, new Color(1f, 0.52f, 0.25f), 10, 2.2f, 5.5f, 1.1f, 0.28f,
                        Vector2.right * -facing, 0.6f, -3f);
                    break;
                case WardenMove.Hammer:
                case WardenMove.Chain:
                    Vector2 strikePt = new(origin + facing * (data.area.x * 0.5f + 0.18f), boss.definition.spawn.y + 0.2f);
                    AshboundCombatVfx.ExpandingRing(strikePt, new Color(1f, 0.52f, 0.24f), 0.55f, 2.4f, 0.24f);
                    AshboundCombatVfx.BurstSparks(strikePt, new Color(1f, 0.75f, 0.35f), 10, 2.4f, 6.2f, 1.15f, 0.28f, Vector2.up, 0.5f, -5.5f);
                    break;
            }
            return move.travel + (move.move == WardenMove.Charge ? 0f : data.active);
        }

        internal void Delay(float seconds) => released += seconds;

        internal void Step()
        {
            if (!running || finished) return;
            float elapsed = Time.time - released;
            float floor = boss.definition.spawn.y;
            if (move.move == WardenMove.Charge)
            {
                float x = Mathf.MoveTowards(origin, destination, elapsed * move.field.speed);
                boss.SetPosition(x, floor);
                if (Mathf.Approximately(x, destination) && chargeHit != null)
                {
                    chargeHit.gameObject.SetActive(false);
                    Object.Destroy(chargeHit.gameObject);
                }
            }
            else if (move.move == WardenMove.Leap)
            {
                float t = Mathf.Clamp01(elapsed / move.travel);
                boss.SetPosition(Mathf.Lerp(origin, destination, t), floor + Mathf.Sin(t * Mathf.PI) * move.arcHeight);
            }

            if (elapsed + 0.001f < move.travel + (move.move == WardenMove.Charge ? 0f : move.field.active)) return;
            finished = true;
            if (move.move == WardenMove.Leap)
            {
                Vector2 slam = new(destination, floor + 0.15f);
                AshboundCombatVfx.ExpandingRing(slam, new Color(1f, 0.52f, 0.24f), 0.7f, 3.4f, 0.30f);
                AshboundCombatVfx.BurstSparks(slam, new Color(1f, 0.78f, 0.42f), 14, 2.8f, 7.2f, 1.25f, 0.36f, Vector2.up, 0.45f, -6f);
                Ashbound.Visuals.CombatLightPool.SpawnBurst(slam, new Color(1f, 0.54f, 0.24f), 2.4f, 0.5f, 5.8f, 0.26f);
            }
            boss.FinishMove();
        }

        private void Collapse()
        {
            var data = move.field;
            float radius = data.area.x * 0.5f;
            float innerLeft = minX + radius + 0.25f;
            float innerRight = maxX - radius - 0.25f;
            float aim = Mathf.Clamp(player.transform.position.x, innerLeft, innerRight);
            float gap = data.area.x + 3.5f;
            Field(aim, data.anticipation, debris: data.projectileSprite);
            // Two distant lanes, spaced apart even when the player is on the outer wall.
            float left = Mathf.Clamp(aim - gap, innerLeft, innerRight);
            float right = Mathf.Clamp(aim + gap, innerLeft, innerRight);
            if (aim - left < gap - 0.01f) left = Mathf.Min(right + gap, innerRight);
            if (right - aim < gap - 0.01f) right = Mathf.Max(left - gap, innerLeft);
            Field(left, data.anticipation, debris: data.projectileSprite);
            Field(right, data.anticipation, debris: data.projectileSprite);
        }

        private Vector2 DamageArea => Vector2.Scale(move.field.area, move.move switch
        {
            WardenMove.Hammer => new Vector2(.88f, .91f),
            WardenMove.Chain => new Vector2(.89f, 1f),
            WardenMove.Charge => new Vector2(.90f, .89f),
            WardenMove.Leap => new Vector2(.9f, .88f),
            _ => Vector2.one
        });

        private float WeaponCenter() => origin + facing * (DamageArea.x * .5f + .18f);

        private EnemyHazard Field(float x, float warning, Vector2 velocity = default, bool follow = false, Sprite debris = null)
        {
            Vector2 size = DamageArea;
            var field = EnemyHazard.Place(move.field, boss.Health, player, effects,
                new Vector2(x, size.y * .5f + .04f), velocity, false, Root, warning, follow, debris,
                size, stylized: move.move != WardenMove.Rupture, groundWarning: move.move is WardenMove.Leap or WardenMove.Collapse);
            field.DebugBounds = boss.DebugGeometry;
            return field;
        }

        internal void Clear()
        {
            if (Root == null) return;
            running = false;
            foreach (Transform child in Root)
            {
                child.gameObject.SetActive(false);
                Object.Destroy(child.gameObject);
            }
        }

        internal void Dispose()
        {
            if (Root != null) Object.Destroy(Root.gameObject);
        }
    }
}
