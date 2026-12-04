using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Enemies;
using Ashbound.Sanctuary;
using Ashbound.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Ashbound.Tests
{
    public sealed class DungeonRunTests
    {
        private DungeonRun run;
        private PlayerMotor motor;
        private readonly WaitForFixedUpdate step = new();

        [UnitySetUp]
        public IEnumerator OpenScene()
        {
            yield return SceneManager.LoadSceneAsync("DungeonRun");
            yield return Bind();
        }

        private IEnumerator Bind()
        {
            yield return WaitUntil(() =>
            {
                var active = Object.FindAnyObjectByType<DungeonRun>();
                return active != null && active.View != null;
            });
            run = Object.FindAnyObjectByType<DungeonRun>();
            Assert.That(run.Graph, Is.Not.Null);
            motor = run.player.GetComponent<PlayerMotor>();
        }

        private IEnumerator LoadSeed(Func<DungeonGraph, bool> choose)
        {
            int seed = Enumerable.Range(0, 1000).First(candidate => choose(run.Preview(candidate)));
            run.Restart(seed);
            yield return WaitUntil(() => run == null);
            yield return null;
            yield return Bind();
            Assert.That(run.RunSeed, Is.EqualTo(seed));
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator AdvancedRoomPreviewActivatesEnemiesAndWalkwayCollisionPairs()
        {
            var tower = run.World.rooms.Single(room => room.title == "Vertical Prison Tower");
            Assert.That(run.PreviewRoom(tower, -1923, 4, DoorSide.Up, true), Is.True);
            yield return WaitUntil(() => run.Current.Template == tower && !run.Transitioning && run.State.PendingSpawns == 0 && motor.IsGrounded);
            Assert.That(motor.Position.y, Is.EqualTo(tower.Entrance(DoorSide.Up).position.y).Within(0.14f));
            Assert.That(run.View.GuardRoot.gameObject.activeInHierarchy, Is.True);
            Assert.That(run.State.Locked, Is.True);
            var bats = run.View.GuardRoot.GetComponentsInChildren<EnemyActor>().Where(actor => actor.definition.Flying).ToArray();
            Assert.That(bats, Is.Not.Empty);
            foreach (var bat in bats)
                foreach (var deck in run.View.GetComponentsInChildren<PlatformEffector2D>())
                    Assert.That(Physics2D.GetIgnoreCollision(bat.GetComponent<Collider2D>(), deck.GetComponent<Collider2D>()), Is.True);
            ClearRoom();
            yield return WaitUntil(() => run.State.Cleared && Time.timeScale > 0);
            Assert.That(run.View.Doors.Where(door => door.Destination != null).All(door => door.Available), Is.True);
            PositionAt(tower.reward + Vector2.up * 0.05f);
            Assert.That(run.Interact(), Is.True);
        }
#endif

        [UnityTest]
        public IEnumerator KeyboardDoorLocksThenRewardAndHealthPersistWhenBacktracking()
        {
            yield return LoadSeed(graph => graph.Start.Neighbors.ContainsKey(DoorSide.Right) && RunRewards.Prepare(graph, run.EquippedWeapon, run.relicCatalog, run.World)[1].Bonus.Kind == LootKind.Healing);
            var hero = run.player;
            var first = run.Current;
            Assert.That(run.Graph.Rooms.Count(run.Discovered), Is.EqualTo(2));
            Assert.That(run.State.Visited, Is.True);
            Assert.That(Object.FindObjectsByType<Camera>(), Has.Length.EqualTo(1));

            using (var input = new SimulatedInputScope())
            {
                var keyboard = InputSystem.AddDevice<Keyboard>();
                try
                {
                    float doorX = first.Template.Entrance(DoorSide.Right).position.x;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
                    yield return WaitUntil(() => motor.Position.x >= doorX - 0.55f);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                    yield return WaitUntil(() => run.Current != first && !run.Transitioning);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                }
                finally { InputSystem.RemoveDevice(keyboard); }
            }

            var combat = run.Current;
            Assert.That(hero, Is.SameAs(run.player));
            Assert.That(run.State.Locked, Is.True);
            var returnGate = run.View.Doors.Single(door => door.Destination == first);
            Assert.That(returnGate.Discovered && returnGate.Locked && !returnGate.Available, Is.True);
            Assert.That(Vector2.Distance(motor.Position, returnGate.Socket.arrival), Is.LessThan(0.45f));
            PositionAt(returnGate.Socket.position);
            Assert.That(run.Interact(), Is.False);
            Assert.That(run.State.Phase, Is.EqualTo(EncounterPhase.SpawnWarning));
            Assert.That(Guards().Any(enemy => enemy.isActiveAndEnabled), Is.False);
            float warningStarted = Time.time;
            Ashbound.UI.GamePause.Open();
            try
            {
                yield return new WaitForSecondsRealtime(.25f);
                Assert.That(run.State.PendingSpawns, Is.Positive);
                Assert.That(Guards().Any(enemy => enemy.isActiveAndEnabled), Is.False);
            }
            finally { Ashbound.UI.GamePause.Close(); }
            yield return WaitUntil(() => run.State.Phase == EncounterPhase.ActiveCombat);
            Assert.That(Time.time - warningStarted, Is.InRange(.63f, 1.02f));
            var enemy = Guards()[0];
            Assert.That(hero.Receive(new Strike(enemy, 3, Vector2.zero)), Is.True);
            ClearRoom();
            yield return WaitUntil(() => Time.timeScale > 0);
            Assert.That(returnGate.Available, Is.True);
            Assert.That(run.State.Cleared, Is.True);

            PositionAt(combat.Template.reward);
            Assert.That(run.Interact(), Is.True);
            int health = hero.Current;
            int marks = run.Marks;
            Assert.That(health, Is.GreaterThan(2));
            Assert.That(marks, Is.Positive);

            yield return GoTo(first);
            Assert.That(hero.Current, Is.EqualTo(health));
            yield return GoTo(combat);
            Assert.That(hero, Is.SameAs(run.player));
            Assert.That(hero.Current, Is.EqualTo(health));
            Assert.That(Guards(), Is.Empty);
            Assert.That(run.State.Cleared && run.State.RewardCollected, Is.True);
            PositionAt(combat.Template.reward);
            Assert.That(run.Interact(), Is.False);
            Assert.That(run.Marks, Is.EqualTo(marks));
            Assert.That(run.Graph.Rooms.Count(run.Discovered), Is.GreaterThan(2));
        }

        [UnityTest]
        public IEnumerator JumpUpToTheHatchThenReturnThroughItsReciprocalEntrance()
        {
            yield return LoadSeed(graph => graph.Start.Neighbors.ContainsKey(DoorSide.Up));
            var start = run.Current;
            var upper = start.Neighbors[DoorSide.Up];
            float left = -start.Template.size.x / 2f;
            motor.GetComponent<PlayerControls>().enabled = false;
            PositionAt(new Vector2(left + 10.4f, 0.06f));
            for (int i = 0; i < 6; i++) yield return step;

            yield return JumpTo(left + 7.6f, 1.6f);
            yield return JumpTo(left + 3.9f, 3.25f);

            Assert.That(run.Interact(), Is.True);
            yield return WaitUntil(() => run.Current == upper && !run.Transitioning);
            Assert.That(Vector2.Distance(motor.Position, upper.Template.Entrance(DoorSide.Down).arrival), Is.LessThan(0.45f));
            Assert.That(Camera.main.transform.position.y, Is.GreaterThan(3));
            yield return WaitUntil(() => run.State.PendingSpawns == 0);
            ClearRoom();
            yield return WaitUntil(() => Time.timeScale > 0);
            yield return GoTo(start);
            Assert.That(motor.Position.y, Is.GreaterThan(3));
            Assert.That(Object.FindObjectsByType<Camera>(), Has.Length.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ChainwellUpperGateCanBeReachedByClimbingFourSteps()
        {
            yield return LoadSeed(graph =>
            {
                var first = graph.Start.Neighbors.Values.First();
                return first.Template.title == "Chainwell" && first.Neighbors.ContainsKey(DoorSide.Up);
            });
            yield return GoTo(run.Current.Neighbors.Values.First());
            var chainwell = run.Current;
            ClearRoom();
            yield return WaitUntil(() => Time.timeScale > 0);
            motor.GetComponent<PlayerControls>().enabled = false;
            float left = -chainwell.Template.size.x * 0.5f;
            PositionAt(new Vector2(left + 10.4f, 0.055f));
            for (int i = 0; i < 6; i++) yield return step;
            yield return JumpTo(left + 7.6f, 1.55f);
            yield return JumpTo(left + 3.9f, 3.32f);
            yield return JumpTo(left + 7.6f, 5.16f);
            yield return JumpTo(left + 3.9f, 7f);
            Assert.That(run.Interact(), Is.True);
            yield return WaitUntil(() => run.Current == chainwell.Neighbors[DoorSide.Up] && !run.Transitioning);
        }

        private IEnumerator JumpTo(float x, float height)
        {
            float direction = Mathf.Sign(x - motor.Position.x);
            motor.SetInput(direction, true, true, false);
            for (int i = 0; i < 36 && (x - motor.Position.x) * direction > 0.3f; i++)
                yield return step;
            motor.SetInput(0, true, false, false);
            for (int i = 0; i < 54 && !motor.IsGrounded; i++)
                yield return step;
            Assert.That(motor.IsGrounded, Is.True);
            Assert.That(motor.Position.y, Is.EqualTo(height).Within(0.13f), $"Landed at {motor.Position}.");
        }

        [UnityTest]
        public IEnumerator ElevatedGuardTakesDamageFromThePolishedDirectionalSword()
        {
            yield return LoadSeed(graph => graph.Start.Neighbors.Values.First().Template.title.Contains("Overlook"));
            yield return GoTo(run.Current.Neighbors.Values.First());
            var guard = run.View.GuardRoot.GetComponentsInChildren<PrisonGuard>()[0];
            Assert.That(guard.enabled, Is.True);
            var hp = guard.GetComponent<CombatHealth>();
            PositionAt(new Vector2(guard.transform.position.x, 0.055f));
            var sword = run.player.GetComponent<PlayerSword>();
            sword.QueueAttack(1);
            for (int i = 0; i < 10; i++) yield return step;
            Assert.That(sword.Aim, Is.EqualTo(Vector2.up));
            Assert.That(hp.Current, Is.LessThan(hp.maximum));
        }

        [UnityTest]
        public IEnumerator OptionalTreasureAndWardenCacheThenReplayAndNewRun()
        {
            yield return LoadSeed(graph => graph.Rooms.Any(room => room.Kind == RoomKind.Treasure));
            var graph = run.Graph;
            int seed = run.RunSeed;
            var treasure = graph.Rooms.Single(room => room.Kind == RoomKind.Treasure);
            yield return Follow(PathTo(treasure));
            int marks = run.Marks;
            PositionAt(treasure.Template.reward);
            Assert.That(run.Interact(), Is.True);
            Assert.That(run.Marks, Is.EqualTo(marks));
            Assert.That(run.State.AvailableRelic != null ^ run.State.DroppedWeapon != null, Is.True);
            Assert.That(run.Interact(), Is.False);
            while (run.Graph.Destination.Kind == RoomKind.Exit)
            {
                yield return Follow(PathTo(run.Graph.Destination));
                yield return LevelRunFlow.Descend(run);
            }
            yield return Follow(PathTo(run.Graph.Destination));
            yield return WardenRunFlow.ClaimVictory(run);
            Assert.That(run.Completed, Is.True);
            Assert.That(motor.enabled, Is.False);
            Assert.That(run.EncountersCleared, Is.GreaterThanOrEqualTo(3));

            run.Restart(seed);
            yield return WaitUntil(() => run == null);
            yield return null;
            yield return Bind();
            Assert.That(run.RunSeed, Is.EqualTo(seed));
            Assert.That(run.Graph.Rooms.Select(room => (room.Cell, room.Template)),
                Is.EqualTo(graph.Rooms.Select(room => (room.Cell, room.Template))));
            Assert.That(run.Marks, Is.Zero);
            Assert.That(run.Warden, Is.Null);
            Assert.That(run.Graph.Rooms.Count(run.Discovered), Is.EqualTo(2));

            run.Restart();
            yield return WaitUntil(() => run == null);
            yield return null;
            yield return Bind();
            Assert.That(run.RunSeed, Is.Not.EqualTo(seed));
            Assert.That(run.player.Current, Is.EqualTo(run.player.maximum));
        }

        [UnityTest]
        public IEnumerator LethalDamageStopsInputAndNewRunRestoresIt()
        {
            yield return GoTo(run.Current.Neighbors.Values.First());
            int previous = run.Graph.Seed;
            Assert.That(run.player.Receive(new Strike(Guards()[0], 100, Vector2.zero)), Is.True);
            Assert.That(run.Ended, Is.True);
            Assert.That(motor.enabled, Is.False);
            Assert.That(run.Interact(), Is.False);
            Assert.That(run.player.GetComponent<MovementVisual>().CurrentState, Is.EqualTo(MovementVisual.VisualState.Death));
            run.Restart();
            yield return WaitUntil(() => run == null);
            yield return null;
            yield return Bind();
            Assert.That(run.Graph.Seed, Is.Not.EqualTo(previous));
            Assert.That(run.player.Alive && motor.enabled, Is.True);
            Assert.That(run.Current.Kind, Is.EqualTo(RoomKind.Start));
        }

        [UnityTest]
        public IEnumerator DeathInWardenChamberCannotAwardVictoryAndReturnsToHall()
        {
            var previous = run;
            Assert.That(run.DebugStartAt(run.RunSeed, 4), Is.True);
            yield return WaitUntil(() => previous == null);
            yield return Bind();
            yield return Follow(PathTo(run.Graph.Destination));
            var boss = run.Warden;
            int marks = run.Marks;
            Assert.That(boss.ForceMove(WardenMove.Collapse), Is.True);
            Assert.That(run.player.Receive(new Strike(boss.Health, 100, Vector2.zero)), Is.True);
            Assert.That(run.Ended && !run.Completed && !run.State.BossRewardReady, Is.True);
            Assert.That(boss.State, Is.EqualTo(WardenState.Stopped));
            Assert.That(boss.HostileEffects.GetComponentsInChildren<EnemyHazard>(), Is.Empty);
            Assert.That(run.Marks, Is.EqualTo(marks));
            Assert.That(run.ReturnToHall(), Is.True);
            yield return WaitUntil(() => Object.FindAnyObjectByType<SanctuaryHall>() != null);
        }

        private IEnumerator Follow(IEnumerable<DungeonNode> path)
        {
            foreach (var node in path)
            {
                yield return GoTo(node);
                ClearRoom();
                yield return WaitUntil(() => Time.timeScale > 0);
            }
        }

        private List<DungeonNode> PathTo(DungeonNode destination)
        {
            var from = new Dictionary<DungeonNode, DungeonNode> { [run.Current] = null };
            var pending = new Queue<DungeonNode>();
            pending.Enqueue(run.Current);
            while (pending.TryDequeue(out var node))
                foreach (var next in node.Neighbors.Values)
                    if (from.TryAdd(next, node)) pending.Enqueue(next);
            var path = new List<DungeonNode>();
            for (var node = destination; from[node] != null; node = from[node]) path.Add(node);
            path.Reverse();
            return path;
        }

        private IEnumerator GoTo(DungeonNode destination)
        {
            var door = run.View.Doors.Single(item => item.Destination == destination);
            PositionAt(door.Socket.position);
            run.fadeSeconds = 0.045f;
            Assert.That(run.Interact(), Is.True);
            yield return WaitUntil(() => run.Current == destination && !run.Transitioning && run.State.PendingSpawns == 0);
        }

        private CombatHealth[] Guards() => run.View.GuardRoot.GetComponentsInChildren<CombatHealth>();
        private void ClearRoom()
        {
            foreach (var guard in Guards())
                if (guard.Alive) Assert.That(guard.Receive(new Strike(run.player, 100, Vector2.zero)), Is.True);
        }

        private void PositionAt(Vector2 point) => motor.ResetAt(point);
        private static IEnumerator WaitUntil(Func<bool> condition)
        {
            float end = Time.realtimeSinceStartup + 8f;
            while (!condition() && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.That(condition(), Is.True);
        }
    }
}
