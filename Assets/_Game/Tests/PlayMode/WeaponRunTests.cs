using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Enemies;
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
    public sealed class WeaponRunTests
    {
        private SanctuaryHall hall;
        private DungeonRun run;

        private IEnumerator OpenHall()
        {
            yield return SceneManager.LoadSceneAsync(SanctuaryHall.SceneName);
            yield return Until(() => (hall = Object.FindAnyObjectByType<SanctuaryHall>()) != null &&
                hall.Ready && hall.Motor.enabled);
        }

        private IEnumerator Choose(WeaponStyle style)
        {
            hall.Motor.ResetAt(hall.stations.Find("Weapon rack").position);
            Assert.That(hall.TryInteract(), Is.True);
            for (int i = 0; i < hall.weapons.Length && hall.weapons[hall.Option].style != style; i++) hall.Browse(1);
            hall.ConfirmOption();
            yield return Until(() => hall.Motor.enabled);
            Assert.That(hall.Loadout.Weapon.style, Is.EqualTo(style));
        }

        [UnityTest]
        public IEnumerator AllThreeWeaponsHitThePracticeTargetAndItRecovers()
        {
            yield return OpenHall();
            Assert.That(hall.weapons.Length, Is.EqualTo(3));
            var attacks = hall.player.GetComponent<PlayerSword>();
            var target = hall.dummy.GetComponent<CombatHealth>();
            foreach (var style in Enum.GetValues(typeof(WeaponStyle)).Cast<WeaponStyle>())
            {
                yield return Choose(style);
                var weapon = hall.Loadout.Weapon;
                float distance = style == WeaponStyle.Projectile ? 4f : style == WeaponStyle.HeavyMelee ? 2.7f : 1.45f;
                hall.Motor.ResetAt((Vector2)target.transform.position - Vector2.right * distance);
                int before = target.Current;
                int hits = 0;
                void Hit(Strike strike)
                {
                    hits++;
                    Assert.That(strike.Weapon, Is.SameAs(weapon));
                    if (style == WeaponStyle.HeavyMelee)
                    {
                        Assert.That(strike.IsHeavy, Is.True);
                        Assert.That(strike.Knockback, Is.GreaterThan(10f));
                    }
                }
                target.Damaged += Hit;
                yield return Until(() => attacks.RecoveryRemaining <= 0f);
                attacks.QueueAttack(0);
                yield return Until(() => target.Current < before);
                Assert.That(target.Current, Is.EqualTo(before - weapon.damage));
                Assert.That(hall.dummy.LastDamage, Is.EqualTo(weapon.damage));
                yield return Until(() => attacks.RecoveryRemaining <= 0f);
                Assert.That(hits, Is.EqualTo(1));
                target.Damaged -= Hit;
            }
            yield return Until(() => target.Current == target.maximum);
            Assert.That(hall.player.Alive, Is.True);
        }

        [UnityTest]
        public IEnumerator SweptProjectileStopsAtATerrainWallBeforeTheTarget()
        {
            yield return OpenHall();
            yield return Choose(WeaponStyle.Projectile);
            var attacks = hall.player.GetComponent<PlayerSword>();
            var target = hall.dummy.GetComponent<CombatHealth>();
            hall.Motor.ResetAt(new Vector2(-2.1f, 0.055f));
            var wall = new GameObject("Test terrain barrier");
            wall.layer = LayerMask.NameToLayer("AshboundTerrain");
            wall.transform.position = new Vector3(0.5f, 1f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(0.12f, 3f);
            int hp = target.Current;
            attacks.QueueAttack(0);
            yield return Until(() => Object.FindAnyObjectByType<WeaponProjectile>() != null);
            var bolt = Object.FindAnyObjectByType<WeaponProjectile>();
            float initial = bolt.transform.position.x;
            yield return Until(() => bolt != null && bolt.transform.position.x > initial + 0.5f);
            float spawnedAt = Time.time;
            yield return Until(() => bolt == null);
            Assert.That(Time.time - spawnedAt, Is.LessThan(0.28f));
            Assert.That(target.Current, Is.EqualTo(hp));
        }

        [UnityTest]
        public IEnumerator StraightSwordAndFinisherShareTheOnePointNineFiveFootprint()
        {
            yield return OpenHall();
            yield return Choose(WeaponStyle.FastMelee);
            var attacks = hall.player.GetComponent<PlayerSword>();
            var hitbox = hall.player.GetComponent<MeleeHitbox>();
            var target = hall.dummy.GetComponent<CombatHealth>();
            float edge = target.GetComponent<Collider2D>().bounds.min.x;
            int health = target.Current;
            hall.Motor.ResetAt(new Vector2(edge - 2.00f, 0.055f));
            attacks.QueueAttack(0);
            yield return Until(() => hitbox.Active);
            Assert.That(hitbox.slash.bounds.size.x, Is.EqualTo(1.95f).Within(0.02f));
            Assert.That(hitbox.slash.bounds.max.x - hitbox.Origin.x, Is.EqualTo(1.95f).Within(0.02f));
            yield return Until(() => !attacks.IsSwinging && attacks.RecoveryRemaining <= 0f);
            Assert.That(target.Current, Is.EqualTo(health));

            hall.Motor.ResetAt(new Vector2(edge - 1.90f, 0.055f));
            attacks.QueueAttack(0);
            yield return Until(() => target.Current < health);
            Assert.That(attacks.Finisher, Is.True);
            Assert.That(hitbox.slash.bounds.size.x, Is.EqualTo(1.95f).Within(0.02f));
        }

        [UnityTest]
        public IEnumerator HorizontalSwordDamageStopsAtSolidTerrain()
        {
            yield return OpenHall();
            yield return Choose(WeaponStyle.FastMelee);
            var target = hall.dummy.GetComponent<CombatHealth>();
            hall.Motor.ResetAt((Vector2)target.transform.position - Vector2.right * 1.8f);
            var wall = new GameObject("Melee test wall");
            wall.layer = LayerMask.NameToLayer("AshboundTerrain");
            wall.transform.position = (Vector2)target.transform.position - Vector2.right * 0.9f + Vector2.up;
            wall.AddComponent<BoxCollider2D>().size = new Vector2(0.14f, 2.4f);
            var attacks = hall.player.GetComponent<PlayerSword>();
            int hp = target.Current;
            attacks.QueueAttack(0);
            yield return Until(() => attacks.IsSwinging);
            yield return Until(() => !attacks.IsSwinging);
            Assert.That(target.Current, Is.EqualTo(hp));
            Object.Destroy(wall);
            yield return Until(() => attacks.RecoveryRemaining <= 0f);
            attacks.QueueAttack(0);
            yield return Until(() => target.Current < hp);
        }

        [UnityTest]
        public IEnumerator LootSwapKeepsRecoveryAndDroppedWeaponSurvivesBacktracking()
        {
            yield return OpenHall();
            yield return Choose(WeaponStyle.FastMelee);
            yield return Enter();
            int seed = Enumerable.Range(0, 500).First(candidate =>
            {
                var graph = run.Preview(candidate);
                return RunRewards.Prepare(graph, run.EquippedWeapon, run.relicCatalog, run.World).Take(3)
                    .Select(state => state.Bonus.Weapon).Where(item => item != null).Distinct().Count() == 2;
            });
            run.Restart(seed);
            yield return BindRun(seed);

            var rewardRooms = run.Graph.Rooms.Where(room => room.Id <= 2 && run.StateFor(room).Bonus.Weapon != null)
                .GroupBy(room => run.StateFor(room).Bonus.Weapon).Select(group => group.First()).ToArray();
            var first = rewardRooms[0];
            var second = rewardRooms[1];
            Assert.That(run.Equipment.GetSlot(1), Is.Null);

            yield return WalkTo(first);
            TakeChest();
            var secondary = run.State.DroppedWeapon;
            Assert.That(secondary, Is.Not.Null);
            var motor = run.player.GetComponent<PlayerMotor>();
            motor.ResetAt(run.View.PickupPosition);
            Assert.That(run.Interact(), Is.True);
            Assert.That(run.Equipment.GetSlot(1), Is.SameAs(secondary));
            Assert.That(run.Equipment.ActiveSlot, Is.Zero);
            Assert.That(run.State.DroppedWeapon, Is.Null);

            var attacks = run.player.GetComponent<PlayerSword>();
            attacks.QueueAttack(0);
            yield return Until(() => attacks.IsSwinging);
            Assert.That(run.Equipment.Switch(1), Is.False);
            using (var input = new SimulatedInputScope())
            {
                var keyboard = InputSystem.AddDevice<Keyboard>();
                try
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
                    yield return null;
                    Assert.That(run.Equipment.ActiveSlot, Is.Zero);
                    yield return null;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    yield return Until(() => run.Equipment.ActiveSlot == 1);
                }
                finally { InputSystem.RemoveDevice(keyboard); }
            }
            Assert.That(attacks.RecoveryRemaining, Is.Positive);
            Assert.That(run.EquippedWeapon, Is.SameAs(secondary));

            yield return WalkTo(second);
            Assert.That(run.Equipment.ActiveSlot, Is.EqualTo(1));
            Assert.That(run.EquippedWeapon, Is.SameAs(secondary));
            TakeChest();
            var offered = run.State.DroppedWeapon;
            motor.ResetAt(run.View.PickupPosition);
            Assert.That(run.InteractionPrompt(), Does.Contain("Replace"));
            Assert.That(run.Interact(), Is.True);
            Assert.That(run.EquippedWeapon, Is.SameAs(offered));
            Assert.That(run.State.DroppedWeapon, Is.SameAs(secondary));

            var neighbor = second.Neighbors.Values.First();
            yield return Move(neighbor);
            ClearEncounter();
            yield return Move(second);
            Assert.That(run.State.DroppedWeapon, Is.SameAs(secondary));
            Assert.That(run.State.RewardCollected, Is.True);
            motor.ResetAt(run.View.PickupPosition);
            Assert.That(run.Interact(), Is.True);
            Assert.That(run.State.DroppedWeapon, Is.SameAs(offered));
            Assert.That(run.EquippedWeapon, Is.SameAs(secondary));

            var fight = run.Graph.Rooms.First(room => room.Kind == RoomKind.Combat && !run.StateFor(room).Cleared);
            yield return WalkTo(fight, clearDestination: false);
            var enemy = run.View.GuardRoot.GetComponentInChildren<CombatHealth>();
            Assert.That(run.player.Receive(new Strike(enemy, 100, Vector2.zero)), Is.True);
            Assert.That(run.ReturnToHall(), Is.True);
            yield return Until(() => (hall = Object.FindAnyObjectByType<SanctuaryHall>()) != null && hall.Ready && hall.Motor.enabled);
            Assert.That(hall.Loadout.Weapon.style, Is.EqualTo(WeaponStyle.FastMelee));
            yield return Enter();
            Assert.That(run.Equipment.GetSlot(1), Is.Null);
            Assert.That(run.Marks, Is.Zero);
        }

        [UnityTest]
        public IEnumerator LiveStaffProjectileIsRemovedAtTheDoor()
        {
            yield return OpenHall();
            yield return Choose(WeaponStyle.Projectile);
            yield return Enter();
            var door = run.View.Doors.First(item => item.Available);
            var motor = run.player.GetComponent<PlayerMotor>();
            var attacks = run.player.GetComponent<PlayerSword>();
            motor.ResetAt(door.Socket.position);
            attacks.QueueAttack(1);
            yield return Until(() => Object.FindAnyObjectByType<WeaponProjectile>() != null);
            var staff = run.EquippedWeapon;
            var fragment = Object.Instantiate(staff.projectile, (Vector2)run.player.transform.position + Vector2.up,
                Quaternion.identity, Object.FindAnyObjectByType<WeaponProjectile>().transform.parent);
            fragment.LaunchFragment(new Strike(run.player, staff.damage, Vector2.zero, Vector2.right, 0f,
                fragment.transform.position, weapon: staff), run.effects, Vector2.up, 1, null, staff.impactSprite);
            Assert.That(fragment.Kind, Is.EqualTo(DamageKind.Split));
            Assert.That(run.Interact(), Is.True);
            yield return Until(() => !run.Transitioning);
            Assert.That(Object.FindObjectsByType<WeaponProjectile>(), Is.Empty);
            Assert.That(run.EquippedWeapon.style, Is.EqualTo(WeaponStyle.Projectile));
        }

        [UnityTest]
        public IEnumerator NormalVaultRelicPersistsBacktracksAndResetsOnDeath()
        {
            yield return OpenHall();
            yield return Choose(WeaponStyle.FastMelee);
            yield return Enter();
            int seed = Enumerable.Range(0, 100).First(candidate =>
            {
                var graph = run.Preview(candidate);
                var room = graph.Rooms.FirstOrDefault(node => node.Kind == RoomKind.Treasure);
                return room != null && room.Neighbors.Values.Single().EncounterDepth < 4 &&
                    RunRewards.Prepare(graph, run.EquippedWeapon, run.relicCatalog, run.World)[room.Id]
                    .Bonus.Kind == LootKind.Relic;
            });
            var previous = run;
            run.Restart(seed);
            yield return Until(() => previous == null);
            yield return BindRun(seed);
            var vault = run.Graph.Rooms.Single(room => room.Kind == RoomKind.Treasure);
            yield return WalkTo(vault);
            TakeChest();
            var item = run.State.AvailableRelic;
            Assert.That(item, Is.Not.Null);
            Assert.That(run.State.DroppedWeapon, Is.Null);
            Assert.That(run.Relics.Items, Is.Empty);
            var junction = vault.Neighbors.Values.Single();
            yield return Move(junction);
            yield return Move(vault);
            Assert.That(run.State.AvailableRelic, Is.SameAs(item));

            var motor = run.player.GetComponent<PlayerMotor>();
            motor.ResetAt(run.View.RelicPosition);
            Assert.That(run.NearbyRelic, Is.SameAs(item));
            Assert.That(run.InteractionPrompt(), Does.Contain("Bind relic"));
            Assert.That(run.Interact(), Is.True);
            Assert.That(run.AcquiredRelic, Is.SameAs(item));
            Assert.That(run.Relics.Contains(item), Is.True);
            Assert.That(run.Relics.Acquire(item), Is.False);
            Assert.That(run.Equipment.GetSlot(1), Is.Null);
            Assert.That(run.State.RelicClaimed, Is.True);

            Assert.That(run.Equipment.GetSlot(1), Is.Null);
            yield return Move(junction);
            yield return Move(vault);
            Assert.That(run.State.AvailableRelic, Is.Null);
            Assert.That(run.Relics.Contains(item), Is.True);

            var iron = run.relicCatalog.entries.Single(relic => relic.id == "iron-soul");
            if (!run.Relics.Contains(iron)) Assert.That(run.Relics.Acquire(iron), Is.True);
            Assert.That(run.player.maximum, Is.EqualTo(6));
            yield return Move(junction);
            Assert.That(run.player.maximum, Is.EqualTo(6));
            var fight = run.Graph.Rooms.First(room => room.Kind == RoomKind.Combat && !run.StateFor(room).Cleared);
            yield return WalkTo(fight, clearDestination: false);
            var guard = run.View.GuardRoot.GetComponentInChildren<CombatHealth>();
            Assert.That(run.player.Receive(new Strike(guard, 25, Vector2.zero)), Is.True);
            Assert.That(run.Relics.Items, Is.Empty);
            Assert.That(run.ReturnToHall(), Is.True);
            yield return Until(() => (hall = Object.FindAnyObjectByType<SanctuaryHall>()) != null && hall.Ready && hall.Motor.enabled);
            Assert.That(hall.player.maximum, Is.EqualTo(5));
            yield return Enter();
            Assert.That(run.Relics.Items, Is.Empty);
            Assert.That(run.player.maximum, Is.EqualTo(5));
        }

        [UnityTest]
        public IEnumerator EveryAuthoredFormationSpawnsClearsAndLeavesAChest()
        {
            yield return OpenHall();
            yield return Enter();
            var formations = run.templates.SelectMany(room => room.encounters).Distinct().ToArray();
            var cases = new Dictionary<EncounterDefinition, (int seed, int id)>();
            const int deepLevel = 3;
            for (int seed = 0; seed < 350 && cases.Count < formations.Length; seed++)
            {
                var graph = run.Preview(seed, deepLevel);
                foreach (var room in graph.Rooms.Where(item => item.Kind == RoomKind.Combat))
                {
                    var plan = EncounterPlanner.Plan(room, graph.Seed, run.World.enemies);
                    foreach (var formation in room.Template.encounters)
                        if (formation.spawns.SequenceEqual(plan.Take(formation.spawns.Length)))
                            cases.TryAdd(formation, (seed, room.Id));
                }
            }
            Assert.That(cases.Count, Is.EqualTo(formations.Length));

            foreach (var formation in formations)
            {
                var previous = run;
                var (seed, id) = cases[formation];
                Assert.That(run.DebugStartAt(seed, deepLevel), Is.True);
                yield return Until(() => previous == null);
                yield return BindRun(seed);
                run.player.Protect(15f);
                yield return WalkTo(run.Graph.Rooms[id], clearDestination: false);
                Assert.That(run.State.PlannedSpawns.Take(formation.spawns.Length), Is.EqualTo(formation.spawns));
                Assert.That(run.State.Locked, Is.True);
                var actual = run.View.GuardRoot.GetComponentsInChildren<CombatHealth>()
                    .Select(entity => entity.TryGetComponent<EnemyActor>(out var actor) ? actor.definition.kind : EnemyKind.Guard);
                Assert.That(actual, Is.EquivalentTo(run.State.PlannedSpawns.Select(spawn => spawn.enemy.kind)));
                Assert.That(run.State.EnemiesRemaining, Is.EqualTo(run.State.PlannedSpawns.Length));
                ClearEncounter();
                Assert.That(run.State.Cleared, Is.True);
                TakeChest();
                Assert.That(run.State.RewardCollected, Is.True);
            }
        }

        [UnityTest]
        public IEnumerator StraightSwordClearsASeededFloor() => ClearFloor(WeaponStyle.FastMelee);

        [UnityTest]
        public IEnumerator GreatswordClearsASeededFloor() => ClearFloor(WeaponStyle.HeavyMelee);

        [UnityTest]
        public IEnumerator MagicStaffClearsASeededFloor() => ClearFloor(WeaponStyle.Projectile);

        private IEnumerator ClearFloor(WeaponStyle style)
        {
            yield return OpenHall();
            yield return Choose(style);
            yield return Enter();
            int seed = Enumerable.Range(0, 120).OrderBy(value => run.Preview(value).Rooms.Where(room => room.OnMainRoute)
                .Sum(room => room.Template.guards.Length)).Skip((int)style).First();
            run.Restart(seed);
            yield return BindRun(seed);
            Assert.That(run.EquippedWeapon.style, Is.EqualTo(style));
            Assert.That(run.Equipment.GetSlot(1), Is.Null);

            run.player.Protect(600f);
            var attacks = run.player.GetComponent<PlayerSword>();
            var motor = run.player.GetComponent<PlayerMotor>();
            while (run.Current.Kind != RoomKind.Exit)
            {
                yield return Move(run.Current.Neighbors.Values.Single(node => node.Id == run.Current.Id + 1));
                if (run.Current.Kind == RoomKind.Exit) break;
                run.player.GetComponent<PlayerControls>().enabled = false;
                foreach (var guard in run.View.GuardRoot.GetComponentsInChildren<CombatHealth>())
                {
                    int attempts = 0;
                    while (guard.Alive && attempts++ < 8)
                    {
                        yield return Until(() => attacks.RecoveryRemaining <= 0f);
                        float distance = style == WeaponStyle.Projectile ? 2.75f : 1.35f;
                        Vector2 target = guard.transform.position;
                        float facing = target.x - distance > -run.Current.Template.size.x * 0.5f + 0.8f ? 1f : -1f;
                        motor.ResetAt(target - new Vector2(facing * distance, 0f));
                        motor.SetInput(facing, false, false, false);
                        yield return new WaitForFixedUpdate();
                        motor.SetInput(0f, false, false, false);
                        attacks.QueueAttack(0);
                        yield return new WaitForSeconds(0.3f);
                    }
                    Assert.That(guard.Alive, Is.False, $"{style} did not defeat a guard in {run.Current.Template.title}.");
                }
                if (run.Current.Kind == RoomKind.Combat)
                {
                    TakeChest();
                    if (run.State.AvailableRelic != null)
                    {
                        motor.ResetAt(run.View.RelicPosition);
                        Assert.That(run.Interact(), Is.True);
                    }
                }
            }
            TestContext.Progress.WriteLine($"{style} on seed {seed}, relics {run.Relics.Items.Count}, encounters {run.EncountersCleared}.");
            yield return LevelRunFlow.Descend(run);
            Assert.That(run.Completed, Is.False);
            Assert.That(run.EncountersCleared, Is.EqualTo(4));
        }

        private IEnumerator Enter()
        {
            hall.Motor.ResetAt(hall.stations.Find("Dungeon gate").position);
            Assert.That(hall.TryInteract(), Is.True);
            yield return BindRun();
        }

        private IEnumerator BindRun(int? seed = null)
        {
            yield return Until(() => (run = Object.FindAnyObjectByType<DungeonRun>()) != null &&
                run.View != null && !run.Transitioning && (!seed.HasValue || run.RunSeed == seed));
        }

        private IEnumerator WalkTo(DungeonNode destination, bool clearDestination = true)
        {
            var from = new Dictionary<DungeonNode, DungeonNode> { [run.Current] = null };
            var pending = new Queue<DungeonNode>();
            pending.Enqueue(run.Current);
            while (pending.TryDequeue(out var node))
                foreach (var next in node.Neighbors.Values)
                    if (from.TryAdd(next, node)) pending.Enqueue(next);
            var path = new Stack<DungeonNode>();
            for (var node = destination; from[node] != null; node = from[node]) path.Push(node);
            foreach (var step in path)
            {
                yield return Move(step);
                if (step != destination || clearDestination) ClearEncounter();
            }
        }

        private IEnumerator Move(DungeonNode node)
        {
            var door = run.View.Doors.Single(item => item.Destination == node);
            run.player.GetComponent<PlayerMotor>().ResetAt(door.Socket.position);
            run.fadeSeconds = 0.045f;
            Assert.That(run.Interact(), Is.True);
            yield return Until(() => run.Current == node && !run.Transitioning && run.State.PendingSpawns == 0);
        }

        private void ClearEncounter()
        {
            foreach (var opponent in run.View.GuardRoot.GetComponentsInChildren<CombatHealth>())
                if (opponent.Alive) Assert.That(opponent.Receive(new Strike(run.player, 100, Vector2.zero)), Is.True);
        }

        private void TakeChest()
        {
            run.player.GetComponent<PlayerMotor>().ResetAt(run.Current.Template.reward);
            Assert.That(run.Interact(), Is.True);
        }

        private static IEnumerator Until(Func<bool> condition)
        {
            float deadline = Time.realtimeSinceStartup + 7f;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(condition(), Is.True, "Timed out waiting for the requested gameplay state.");
        }
    }
}
