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
        private readonly SpriteRenderer path;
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
            path = new GameObject("Charge lane").AddComponent<SpriteRenderer>();
            path.transform.SetParent(Root, false);
            path.sharedMaterial = boss.art.sharedMaterial;
            path.sortingOrder = 3;
            path.enabled = false;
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
                    Field(origin + facing * (data.area.x * 0.5f + 0.18f), data.anticipation);
                    break;
                case WardenMove.Rupture:
                    MarkLane(origin - 2.25f, origin + 2.25f, 0.20f, data);
                    break;
                case WardenMove.Charge:
                    destination = boss.ClampX(origin + facing * data.speed * attack.travel);
                    MarkLane(origin - facing * data.area.x * 0.5f, destination + data.area.x * 0.5f * facing, data.area.y, data);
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
            path.enabled = false;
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

        private EnemyHazard Field(float x, float warning, Vector2 velocity = default, bool follow = false, Sprite debris = null)
        {
            var data = move.field;
            var field = EnemyHazard.Place(data, boss.Health, player, effects,
                new Vector2(x, data.area.y * 0.5f + 0.04f), velocity, false, Root, warning, follow, debris);
            field.DebugBounds = boss.DebugGeometry;
            return field;
        }

        private void MarkLane(float start, float end, float height, EnemyAttack data)
        {
            path.sprite = data.warningSprite;
            path.transform.position = new Vector2((start + end) * 0.5f, height * 0.5f + 0.035f);
            path.transform.localScale = new Vector3(Mathf.Max(0.2f, Mathf.Abs(end - start)) / path.sprite.bounds.size.x,
                height / path.sprite.bounds.size.y, 1f);
            path.flipX = facing < 0f;
            path.color = data.accent;
            path.enabled = true;
        }

        internal void Clear()
        {
            if (Root == null) return;
            path.enabled = false;
            running = false;
            foreach (Transform child in Root)
            {
                if (child == path.transform) continue;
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
