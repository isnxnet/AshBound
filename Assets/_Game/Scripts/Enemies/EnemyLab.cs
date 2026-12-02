using System.Collections.Generic;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Player;
using Ashbound.Relics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashbound.Enemies
{
    public sealed class EnemyLab : MonoBehaviour
    {
        public CombatHealth player;
        public CombatFeedback feedback;
        public EnemyDefinition[] roster;
        public WeaponDefinition[] weapons;
        public Rect bounds = new(-12f, 0f, 32f, 12f);
        private readonly List<CombatHealth> actors = new();
        private readonly System.Random variation = new(101);
        private EncounterPressure pressure = new();
        private int selected, placement;
        private bool open = true;
        public IReadOnlyList<CombatHealth> Actors => actors;

        private void Start()
        {
            if (Debug.isDebugBuild) player.GetComponent<RelicInventory>().BeginRun(101);
        }

        private void Update()
        {
            if (Debug.isDebugBuild && Keyboard.current?.f4Key.wasPressedThisFrame == true) open = !open;
        }

        public CombatHealth Spawn(EnemyKind kind, Vector2 point)
        {
            if (!Debug.isDebugBuild || actors.Count >= 16) return null;
            var definition = System.Array.Find(roster, item => item.kind == kind);
            if (definition == null) return null;
            var actor = RoomEncounter.Spawn(definition.prefab, point, transform, player, feedback, pressure, bounds, variation);
            actors.Add(actor);
            return actor;
        }

        public void Clear()
        {
            feedback.ClearRoomEffects();
            player.GetComponent<RelicInventory>().LeaveRoom();
            foreach (var actor in actors)
            {
                if (actor == null) continue;
                actor.gameObject.SetActive(false);
                Destroy(actor.gameObject);
            }
            actors.Clear();
            pressure = new EncounterPressure();
        }

        public void RestorePlayer()
        {
            var motor = player.GetComponent<PlayerMotor>();
            var sword = player.GetComponent<PlayerSword>();
            var relics = player.GetComponent<RelicInventory>();
            relics.ActivateLab();
            player.InitializeStartingHealth(5 + relics.MaxHealthBonus);
            player.GetComponent<Rigidbody2D>().simulated = true;
            motor.ResetAt(new Vector2(-7.3f, 0.055f));
            motor.enabled = true;
            sword.enabled = true;
            sword.CancelForRoomTransition();
            player.GetComponent<PlayerControls>().enabled = true;
            player.GetComponent<MovementVisual>().ResetVisual();
            feedback.tracker.Snap();
        }

        private Vector2 SpawnPoint(EnemyDefinition definition)
        {
            float delta = (actors.Count % 3) * 1.65f;
            if (definition.Flying) return new Vector2(-1.4f + delta, placement == 0 ? 2.3f : 3.2f);
            if (placement == 1 && !definition.Heavy) return new Vector2(10.3f + delta, 2.41f);
            return new Vector2(-0.8f + delta, 0.055f);
        }

        private void OnGUI()
        {
            if (!Debug.isDebugBuild || !open) return;
            GUI.Box(new Rect(18, 18, 266, 418), "");
            GUILayout.BeginArea(new Rect(29, 25, 244, 405));
            GUILayout.Label("Enemy testing arena   ·   F4");
            for (int i = 0; i < roster.Length; i++)
            {
                string label = i == selected ? "›  " + roster[i].title : roster[i].title;
                if (GUILayout.Button(label)) selected = i;
            }
            placement = GUILayout.SelectionGrid(placement, new[] { "Open floor", "Watch ledge" }, 2);
            var definition = roster[selected];
            if (GUILayout.Button("Spawn " + definition.title)) Spawn(definition.kind, SpawnPoint(definition));
            if (GUILayout.Button("Clear enemies and heal")) { Clear(); RestorePlayer(); }
            foreach (var weapon in weapons)
                if (GUILayout.Button(weapon.DisplayName)) player.GetComponent<PlayerEquipment>().Initialize(weapon);
            GUILayout.Label("F3   Relic presets");
            var latest = actors.Count > 0 ? actors[actors.Count - 1] : null;
            if (latest != null && latest.TryGetComponent<EnemyActor>(out var actor))
                GUILayout.Label(actor.State + "   ·   " + (actor.CurrentAttack != null ? actor.CurrentAttack.name : "positioning"));
            GUILayout.EndArea();
        }
    }
}
