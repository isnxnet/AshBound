using System.Collections.Generic;
using Ashbound.Player;
using Ashbound.Visuals;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ashbound.Dungeon
{
    /// <summary>
    /// Animates the Wandering Trader shopkeeper behind the stall counter with idle breathing,
    /// ambient potion/coin inspection, player-approach greetings, and purchase celebrations.
    /// </summary>
    public sealed class MerchantNpcAnimator : MonoBehaviour
    {
        private enum State
        {
            Idle = 0,
            Inspect = 1,
            Greet = 2,
            Celebrate = 3,
        }

        private SpriteRenderer npcRenderer;
        private Light2D stallLight;
        private readonly List<Sprite> idleFrames = new(4);
        private readonly List<Sprite> inspectFrames = new(4);
        private readonly List<Sprite> greetFrames = new(3);
        private readonly List<Sprite> celebrateFrames = new(3);

        private PlayerMotor player;
        private DungeonRun run;
        private int lastPurchases;
        private bool wasNearby;
        private State state = State.Idle;
        private float stateUntil;
        private float nextInspectAt;
        private float stateStarted;
        private float idleOffset;
        private System.Random timings;
        private float baseLightIntensity;

        public void Configure(
            Sprite[] allMerchantFrames,
            Material material,
            SpriteRenderer stall,
            Light2D accentLight,
            int seed)
        {
            idleFrames.Clear();
            inspectFrames.Clear();
            greetFrames.Clear();
            celebrateFrames.Clear();

            if (allMerchantFrames != null)
            {
                foreach (var s in allMerchantFrames)
                {
                    if (s == null) continue;
                    if (s.name.Contains("_idle_")) idleFrames.Add(s);
                    else if (s.name.Contains("_inspect_")) inspectFrames.Add(s);
                    else if (s.name.Contains("_greet_")) greetFrames.Add(s);
                    else if (s.name.Contains("_celebrate_")) celebrateFrames.Add(s);
                }
            }

            if (idleFrames.Count == 0 || stall == null) return;
            timings = new System.Random(seed);
            idleOffset = (float)timings.NextDouble() * 5f;

            stallLight = accentLight;
            baseLightIntensity = stallLight != null ? stallLight.intensity : 1.5f;

            npcRenderer = gameObject.AddComponent<SpriteRenderer>();
            npcRenderer.sprite = idleFrames[0];
            npcRenderer.sharedMaterial = material;
            npcRenderer.sortingLayerID = stall.sortingLayerID;
            npcRenderer.sortingOrder = stall.sortingOrder + 1;

            // Align the common frame baseline 12 pixels below the counter lip.
            float y = stall.bounds.min.y + 18f / stall.sprite.pixelsPerUnit - idleFrames[0].bounds.min.y;
            transform.position = new Vector3(stall.bounds.center.x, y, stall.transform.position.z);

            run = Object.FindAnyObjectByType<DungeonRun>();
            player = Object.FindAnyObjectByType<PlayerMotor>();
            lastPurchases = run != null ? run.Purchases : 0;
            stateStarted = Time.time;
            nextInspectAt = stateStarted + NextInterval(3.5f, 6f);
        }

        private void Update()
        {
            if (npcRenderer == null || idleFrames.Count == 0)
                return;

            if (player == null) player = Object.FindAnyObjectByType<PlayerMotor>();
            if (run == null) run = Object.FindAnyObjectByType<DungeonRun>();

            float now = Time.time;

            if (run != null && run.Purchases > lastPurchases)
            {
                lastPurchases = run.Purchases;
                EnterState(State.Celebrate, 1.05f);
                CombatLightPool.SpawnBurst(transform.position + Vector3.up * 0.2f,
                    new Color(1f, 0.80f, 0.35f), 0.57f, 0.1f, 2.1f, 0.32f, 1.08f);
            }

            if (player != null)
            {
                float dist = Vector2.Distance(player.Position, (Vector2)transform.position);
                bool nearby = dist <= 3.8f;
                if (nearby && !wasNearby && state != State.Celebrate)
                    EnterState(State.Greet, 0.72f);
                wasNearby = nearby;
                float offset = player.Position.x - transform.position.x;
                if (nearby && Mathf.Abs(offset) > .42f) npcRenderer.flipX = offset < 0f;
            }

            if (state != State.Idle && now >= stateUntil)
                EnterState(State.Idle, 0f);

            if (state == State.Idle && now >= nextInspectAt && inspectFrames.Count > 0)
            {
                nextInspectAt = now + NextInterval(6f, 13.5f);
                EnterState(State.Inspect, 1.75f);
            }

            List<Sprite> active = state switch
            {
                State.Inspect when inspectFrames.Count > 0 => inspectFrames,
                State.Greet when greetFrames.Count > 0 => greetFrames,
                State.Celebrate when celebrateFrames.Count > 0 => celebrateFrames,
                _ => idleFrames,
            };

            float phase = state == State.Idle ? Mathf.Repeat((now - stateStarted + idleOffset) / 2.8f, 1f) :
                Mathf.Clamp01((now - stateStarted) / Mathf.Max(.01f, stateUntil - stateStarted));
            int frame = state == State.Idle
                ? phase < .48f ? 0 : phase < .63f ? 1 : phase < .78f ? 2 : 3
                : Mathf.FloorToInt(Mathf.Sqrt(phase) * active.Count);
            var pose = active[Mathf.Min(frame, active.Count - 1)];
            if (npcRenderer.sprite != pose) npcRenderer.sprite = pose;

            if (stallLight != null)
            {
                float boost = state == State.Celebrate ? .15f : state == State.Greet ? .07f : 0f;
                stallLight.intensity = Mathf.Lerp(stallLight.intensity, baseLightIntensity + boost, 1f - Mathf.Exp(-8f * Time.deltaTime));
            }
        }

        private float NextInterval(float min, float max) => Mathf.Lerp(min, max, (float)timings.NextDouble());

        private void EnterState(State next, float duration)
        {
            state = next;
            stateStarted = Time.time;
            stateUntil = stateStarted + duration;
        }
    }
}
