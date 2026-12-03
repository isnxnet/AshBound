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
        private SpriteRenderer stallRenderer;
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
        private float frameTimer;
        private int frameIdx;
        private float baseLightIntensity;

        public void Configure(
            Sprite[] allMerchantFrames,
            Material material,
            Transform roomRoot,
            Vector2 fallbackRewardPos,
            Light2D accentLight)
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

            if (idleFrames.Count == 0)
                return;

            stallLight = accentLight;
            baseLightIntensity = stallLight != null ? stallLight.intensity : 1.5f;

            // Locate the trader stall SpriteRenderer in the room so we align right behind the counter
            if (roomRoot != null)
            {
                foreach (var sr in roomRoot.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr != null && sr.sprite != null && sr.sprite.name == "trader")
                    {
                        stallRenderer = sr;
                        break;
                    }
                }
            }

            npcRenderer = gameObject.AddComponent<SpriteRenderer>();
            npcRenderer.sprite = idleFrames[0];
            npcRenderer.sharedMaterial = material;

            if (stallRenderer != null)
            {
                float bottomY = stallRenderer.bounds.min.y;
                float counterTopY = bottomY + (144f - 114f) / 32f;
                float npcHalfH = idleFrames[0].bounds.extents.y;
                transform.position = new Vector3(stallRenderer.bounds.center.x, counterTopY + npcHalfH - 0.04f, 0f);
                npcRenderer.sortingOrder = stallRenderer.sortingOrder + 1;
            }
            else
            {
                transform.localPosition = new Vector3(fallbackRewardPos.x, fallbackRewardPos.y + 1.6f, 0f);
                npcRenderer.sortingOrder = -1;
            }

            run = Object.FindAnyObjectByType<DungeonRun>();
            player = Object.FindAnyObjectByType<PlayerMotor>();
            lastPurchases = run != null ? run.Purchases : 0;
            nextInspectAt = Time.time + Random.Range(2.5f, 4.5f);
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
                    new Color(1f, 0.80f, 0.35f), 1.45f, 0.45f, 3.8f, 0.36f, 1.3f);
            }

            if (player != null)
            {
                float dist = Vector2.Distance(player.Position, (Vector2)transform.position);
                bool nearby = dist <= 3.8f;
                if (nearby && !wasNearby && state != State.Celebrate)
                    EnterState(State.Greet, 0.72f);
                wasNearby = nearby;
                if (nearby)
                    npcRenderer.flipX = player.Position.x < transform.position.x - 0.35f;
            }

            if (state != State.Idle && now >= stateUntil)
                EnterState(State.Idle, 0f);

            if (state == State.Idle && now >= nextInspectAt && inspectFrames.Count > 0)
            {
                nextInspectAt = now + Random.Range(5.2f, 8.8f);
                EnterState(State.Inspect, 1.75f);
            }

            List<Sprite> active = state switch
            {
                State.Inspect when inspectFrames.Count > 0 => inspectFrames,
                State.Greet when greetFrames.Count > 0 => greetFrames,
                State.Celebrate when celebrateFrames.Count > 0 => celebrateFrames,
                _ => idleFrames,
            };

            float fps = state switch
            {
                State.Celebrate => 8.5f,
                State.Greet => 7.0f,
                State.Inspect => 5.0f,
                _ => 4.2f,
            };

            frameTimer += Time.deltaTime * fps;
            if (frameTimer >= 1f)
            {
                frameTimer -= Mathf.Floor(frameTimer);
                frameIdx = (frameIdx + 1) % active.Count;
                npcRenderer.sprite = active[Mathf.Clamp(frameIdx, 0, active.Count - 1)];
            }

            if (stallLight != null)
            {
                float boost = state == State.Celebrate ? 0.48f : (state == State.Greet || (run != null && run.StationOpen) ? 0.22f : 0f);
                stallLight.intensity = Mathf.Lerp(stallLight.intensity, baseLightIntensity + boost, 1f - Mathf.Exp(-8f * Time.deltaTime));
            }
        }

        private void EnterState(State next, float duration)
        {
            state = next;
            stateUntil = Time.time + duration;
            frameIdx = 0;
            frameTimer = 0f;
            List<Sprite> list = next switch
            {
                State.Inspect when inspectFrames.Count > 0 => inspectFrames,
                State.Greet when greetFrames.Count > 0 => greetFrames,
                State.Celebrate when celebrateFrames.Count > 0 => celebrateFrames,
                _ => idleFrames,
            };
            if (list.Count > 0) npcRenderer.sprite = list[0];
        }
    }
}
