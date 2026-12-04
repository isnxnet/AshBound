using System;
using System.Collections;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Player;
using Ashbound.Sanctuary;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Ashbound.Tests
{
    public sealed class SanctuaryHallTests
    {
        private SanctuaryHall hall;
        private DungeonRun run;
        private readonly WaitForFixedUpdate tick = new();

        [UnitySetUp]
        public IEnumerator StartInHall()
        {
            yield return SceneManager.LoadSceneAsync(SanctuaryHall.SceneName);
            yield return BindHall();
        }

        [UnityTest]
        public IEnumerator WalkJumpDashAndAttackWithExistingPlayerInTheHall()
        {
            AssertFreshHall();
            using var input = new SimulatedInputScope();
            var keys = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                var motor = hall.Motor;
                var visual = hall.player.GetComponent<MovementVisual>();
                var sword = hall.player.GetComponent<PlayerSword>();
                float x = motor.Position.x;
                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.D));
                yield return Until(() => motor.Position.x > x + 0.6f);
                Assert.That(visual.CurrentState, Is.EqualTo(MovementVisual.VisualState.Run));

                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Space));
                yield return Until(() => motor.Position.y > 0.4f);
                Assert.That(visual.CurrentState, Is.EqualTo(MovementVisual.VisualState.Rise));
                InputSystem.QueueStateEvent(keys, new KeyboardState());
                yield return tick;
                yield return tick;
                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Space));
                yield return Until(() => !motor.CanAirJump);
                Assert.That(motor.Velocity.y, Is.Positive);

                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.LeftShift));
                yield return Until(() => motor.IsDashing);
                yield return Until(() => !motor.IsDashing);
                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.W));
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return Until(() => sword.IsSwinging && sword.Aim == Vector2.up);
                Assert.That(hall.player.Current, Is.EqualTo(hall.player.maximum));
            }
            finally
            {
                InputSystem.RemoveDevice(keys);
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        public IEnumerator StationPromptsAreLocalAndSelectionBlocksGameplayUntilClosed()
        {
            Assert.That(hall.Nearby(), Is.Null);
            var sword = hall.player.GetComponent<PlayerSword>();
            using var input = new SimulatedInputScope();
            var keys = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                PositionAtStation("Character pedestal");
                Assert.That(hall.Nearby().prompt, Is.EqualTo("Select character"));
                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.E, Key.D));
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return Until(() => hall.Panel == SanctuaryHall.StationPanel.Character);
                Assert.That(hall.characters[hall.Option], Is.SameAs(hall.Loadout.Character));
                Assert.That(hall.Nearby(), Is.Null);
                Assert.That(sword.IsSwinging || sword.enabled || hall.Motor.enabled, Is.False);
                Vector2 paused = hall.Motor.Position;
                for (int i = 0; i < 6; i++) yield return tick;
                Assert.That(hall.Motor.Position, Is.EqualTo(paused));

                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Escape));
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return Until(() => hall.Panel == SanctuaryHall.StationPanel.None && hall.Motor.enabled);
                Assert.That(sword.IsSwinging, Is.False);
                Assert.That(hall.Loadout.Character, Is.SameAs(hall.characters[0]));

                PositionAtStation("Weapon rack");
                Assert.That(hall.Nearby().prompt, Is.EqualTo("Choose weapon"));
                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.E));
                yield return Until(() => hall.Panel == SanctuaryHall.StationPanel.Weapon);
                Assert.That(hall.weapons[hall.Option], Is.SameAs(hall.Loadout.Weapon));
                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Enter));
                yield return Until(() => hall.Panel == SanctuaryHall.StationPanel.None && hall.Motor.enabled);
                Assert.That(sword.weapon, Is.SameAs(hall.weapons[0]));

                hall.Motor.ResetAt(hall.spawn.position);
                Assert.That(hall.Nearby(), Is.Null);
            }
            finally
            {
                InputSystem.RemoveDevice(keys);
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        public IEnumerator DataDrivenCharacterAndWeaponAreAppliedOnDungeonEntry()
        {
            var character = Object.Instantiate(hall.characters[0]);
            var sword = Object.Instantiate(hall.weapons[0]);
            character.startingHealth = 7;
            hall.characters = new[] { hall.characters[0], character };
            hall.weapons = new[] { hall.weapons[0], sword };
            try
            {
                PositionAtStation("Character pedestal");
                Assert.That(hall.TryInteract(), Is.True);
                hall.Browse(1);
                hall.ConfirmOption();
                yield return Until(() => hall.Motor.enabled);
                PositionAtStation("Weapon rack");
                Assert.That(hall.TryInteract(), Is.True);
                hall.Browse(1);
                hall.ConfirmOption();
                yield return Until(() => hall.Motor.enabled);
                Assert.That(hall.player.Current, Is.EqualTo(7));

                yield return EnterDungeon();
                Assert.That(StartingLoadout.Selected.Character, Is.SameAs(character));
                Assert.That(run.player.Current, Is.EqualTo(7));
                Assert.That(run.player.maximum, Is.EqualTo(7));
                Assert.That(run.EquippedWeapon, Is.SameAs(sword));
                Assert.That(run.player.GetComponent<PlayerMotor>().Settings, Is.SameAs(character.movement));
            }
            finally
            {
                Object.Destroy(character);
                Object.Destroy(sword);
            }
        }

        [UnityTest]
        public IEnumerator DeathAndCompletionReturnToTheSameLoadoutAcrossTwoRuns()
        {
            var selection = hall.Loadout;
            yield return EnterDungeon();
            int firstSeed = run.RunSeed;
            Assert.That(run.EquippedWeapon, Is.SameAs(selection.Weapon));
            Assert.That(run.ReturnToHall(), Is.False);
            yield return Advance();
            Assert.That(run.State.Locked, Is.True);
            ClearEncounter();
            Assert.That(run.State.Cleared, Is.True);
            run.player.GetComponent<PlayerMotor>().ResetAt(run.Current.Template.reward);
            Assert.That(run.Interact(), Is.True);
            Assert.That(run.Marks, Is.Positive);

            yield return Advance();
            var guard = run.View.GuardRoot.GetComponentInChildren<CombatHealth>();
            Assert.That(run.player.Receive(new Strike(guard, 100, Vector2.zero)), Is.True);
            Assert.That(run.Ended, Is.True);
            Assert.That(run.ReturnToHall(), Is.True);
            Assert.That(run.ReturnToHall(), Is.False);
            yield return BindHall();
            AssertFreshHall();
            Assert.That(hall.Loadout.Character, Is.SameAs(selection.Character));
            Assert.That(hall.Loadout.Weapon, Is.SameAs(selection.Weapon));

            yield return EnterDungeon();
            Assert.That(run.RunSeed, Is.Not.EqualTo(firstSeed));
            Assert.That(run.Marks, Is.Zero);
            Assert.That(run.EncountersCleared, Is.Zero);
            Assert.That(run.player.Current, Is.EqualTo(selection.Character.startingHealth));
            while (run.Current.Kind != RoomKind.Final)
            {
                if (run.Current.Kind == RoomKind.Exit) yield return LevelRunFlow.Descend(run);
                else
                {
                    yield return Advance();
                    ClearEncounter();
                }
            }
            foreach (var relic in run.relicCatalog.entries) Assert.That(run.Relics.Acquire(relic), Is.True);
            yield return WardenRunFlow.ClaimVictory(run);
            Assert.That(run.Completed, Is.True);
            Assert.That(run.ReturnToHall(), Is.True);
            yield return BindHall();
            AssertFreshHall();
            Assert.That(hall.Loadout.Character, Is.SameAs(selection.Character));
            Assert.That(hall.Loadout.Weapon, Is.SameAs(selection.Weapon));
        }

        private void AssertFreshHall()
        {
            Assert.That(Vector2.Distance(hall.Motor.Position, hall.spawn.position), Is.LessThan(0.2f));
            Assert.That(hall.player.Current, Is.EqualTo(hall.Loadout.Character.startingHealth));
            Assert.That(hall.player.GetComponent<PlayerControls>().enabled, Is.True);
            Assert.That(Object.FindObjectsByType<PlayerMotor>(), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsByType<Camera>(), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsByType<DungeonRun>(), Is.Empty);
            Assert.That(Object.FindObjectsByType<PrisonGuard>(), Is.Empty);
        }

        private IEnumerator BindHall()
        {
            yield return Until(() =>
            {
                hall = Object.FindAnyObjectByType<SanctuaryHall>();
                return hall != null && hall.Ready && hall.Motor.enabled;
            });
        }

        private IEnumerator EnterDungeon()
        {
            PositionAtStation("Dungeon gate");
            Assert.That(hall.Nearby().prompt, Is.EqualTo("Enter dungeon"));
            Assert.That(hall.TryInteract(), Is.True);
            Assert.That(hall.TryInteract(), Is.False);
            yield return Until(() =>
            {
                run = Object.FindAnyObjectByType<DungeonRun>();
                return run != null && run.View != null && !run.Transitioning;
            });
            Assert.That(Object.FindObjectsByType<PlayerMotor>(), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsByType<Camera>(), Has.Length.EqualTo(1));
            Assert.That(run.player.GetComponent<PlayerControls>().enabled, Is.True);
        }

        private IEnumerator Advance()
        {
            var from = run.Current;
            var door = run.View.Doors.Single(gate => gate.Destination != null && gate.Destination.Id == from.Id + 1);
            run.player.GetComponent<PlayerMotor>().ResetAt(door.Socket.position);
            run.fadeSeconds = 0.055f;
            Assert.That(run.Interact(), Is.True);
            yield return Until(() => run.Current != from && !run.Transitioning && run.State.PendingSpawns == 0);
        }

        private void ClearEncounter()
        {
            foreach (var guard in run.View.GuardRoot.GetComponentsInChildren<CombatHealth>())
                Assert.That(guard.Receive(new Strike(run.player, 100, Vector2.zero)), Is.True);
        }

        private void PositionAtStation(string name) => hall.Motor.ResetAt(hall.stations.Find(name).position);

        private static IEnumerator Until(Func<bool> condition)
        {
            float end = Time.realtimeSinceStartup + 7f;
            while (!condition() && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.That(condition(), Is.True, "Expected the gameplay state to become ready.");
        }
    }
}
