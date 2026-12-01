using System.Collections;
using Ashbound.Combat;
using Ashbound.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Ashbound.Tests
{
    public sealed class CombatArenaTests
    {
        private CombatRoom room;
        private PlayerMotor motor;
        private PlayerSword sword;
        private CombatHealth enemy;
        private PrisonGuard guard;
        private readonly WaitForFixedUpdate tick = new();

        [UnitySetUp]
        public IEnumerator Open()
        {
            yield return SceneManager.LoadSceneAsync("CombatArena");
            room = Object.FindAnyObjectByType<CombatRoom>();
            motor = room.player.GetComponent<PlayerMotor>();
            sword = room.player.GetComponent<PlayerSword>();
            guard = room.guards[0];
            enemy = guard.GetComponent<CombatHealth>();
            yield return Steps(6);
        }

        private IEnumerator Steps(int n)
        {
            for (int i = 0; i < n; i++)
                yield return tick;
        }

        private void StandNear(float separation, float height = 0.04f)
        {
            motor.ResetAt((Vector2)guard.transform.position + new Vector2(-separation, height));
        }

        [Test]
        public void HealthRejectsAlliesAndRepeatedDamageDuringImmunity()
        {
            var friendly = new Strike(room.player, 1, Vector2.zero);
            Assert.That(room.player.Receive(friendly), Is.False);
            var attack = new Strike(enemy, 2, Vector2.zero);
            Assert.That(room.player.Receive(attack), Is.True);
            Assert.That(room.player.Current, Is.EqualTo(3));
            Assert.That(room.player.Receive(attack), Is.False);
            room.player.Heal(1);
            Assert.That(room.player.Current, Is.EqualTo(4));
            room.player.Heal(500);
            Assert.That(room.player.Current, Is.EqualTo(5));
        }

        [UnityTest]
        public IEnumerator MouseAttackAllowsRunningAndHitsOncePerSwing()
        {
            using var input = new SimulatedInputScope();
            guard.enabled = false;
            StandNear(1.2f);
            yield return Steps(4);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return Steps(6);
                Assert.That(sword.Aim, Is.EqualTo(Vector2.right));
                Assert.That(enemy.Current, Is.EqualTo(enemy.maximum - sword.weapon.damage));
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return Steps(8);
                Assert.That(motor.Velocity.x, Is.GreaterThan(1f));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                sword.QueueAttack(0);
                yield return Steps(2);
                Assert.That(sword.Finisher, Is.True);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator AStrikeRemembersEachHurtboxWithNoImmunity()
        {
            guard.enabled = false;
            enemy.immunityAfterHit = 0f;
            StandNear(1f);
            yield return Steps(3);
            var hitbox = sword.GetComponent<MeleeHitbox>();
            hitbox.Begin(Vector2.right, 1.9f, 1.05f);
            Assert.That(hitbox.Sample(1, 0), Is.True);
            Assert.That(hitbox.Sample(1, 0), Is.False);
            hitbox.End(true);
            Assert.That(hitbox.Sample(1, 0), Is.False);
            Assert.That(enemy.Current, Is.EqualTo(5));
            Assert.That(room.player.Current, Is.EqualTo(5));
        }

        [UnityTest]
        public IEnumerator HorizontalHitAppliesPlayerRecoilAndGuardKnockbackWithDeceleration()
        {
            var feedback = Object.FindAnyObjectByType<CombatFeedback>();
            feedback.hitStop = 0f;
            float startGuardX = guard.transform.position.x;
            StandNear(1.25f);
            yield return Steps(2);

            sword.QueueAttack(0);
            yield return Steps(2);

            Assert.That(enemy.Current, Is.EqualTo(enemy.maximum - sword.weapon.damage));
            Assert.That(guard.Phase, Is.EqualTo(PrisonGuard.State.Stagger));
            Assert.That(motor.Velocity.x, Is.LessThan(-1.5f), "Player should receive crisp backward recoil on hit.");

            yield return Steps(10);
            Assert.That(guard.transform.position.x, Is.GreaterThan(startGuardX + 0.35f), "Guard should be knocked away.");
        }

        [UnityTest]
        public IEnumerator MissingSwingDoesNotApplyPlayerRecoil()
        {
            motor.ResetAt(new Vector2(-9f, 0.05f));
            yield return Steps(4);
            sword.QueueAttack(0);
            yield return Steps(3);
            Assert.That(Mathf.Abs(motor.Velocity.x), Is.LessThan(0.1f));
        }

        [UnityTest]
        public IEnumerator UpwardSwingCanHitAnElevatedGuard()
        {
            guard.enabled = false;
            var body = guard.GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.linearVelocity = Vector2.zero;
            body.position = motor.Position + Vector2.up * 1.85f;
            sword.QueueAttack(1);
            yield return Steps(4);
            Assert.That(sword.Aim, Is.EqualTo(Vector2.up));
            Assert.That(enemy.Current, Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator DownwardHitBouncesAcrossMidBodyAndMissKeepsFalling()
        {
            guard.enabled = false;
            motor.ResetAt(new Vector2(-8f, 3f));
            sword.QueueAttack(-1);
            yield return Steps(5);
            Assert.That(sword.Aim, Is.EqualTo(Vector2.down));
            Assert.That(motor.Velocity.y, Is.LessThan(0f));

            yield return Steps(10);
            // Position just above guard's waist (Origin.y ~ 1.75, guard center ~ 0.96, head ~ 1.86)
            StandNear(0f, 1.55f);
            sword.QueueAttack(-1);
            yield return Steps(4);
            Assert.That(motor.Velocity.y, Is.GreaterThan(6f));
            Assert.That(enemy.Current, Is.EqualTo(4));
            Assert.That(motor.CanAirJump, Is.True);
            Assert.That(motor.CanDash, Is.True);
        }

        [UnityTest]
        public IEnumerator TelegraphPrecedesDamageAndRecovery()
        {
            StandNear(1.1f);
            yield return Steps(8);
            Assert.That(guard.Phase, Is.EqualTo(PrisonGuard.State.Telegraph));
            Assert.That(room.player.Current, Is.EqualTo(5));

            for (int i = 0; i < 30 && guard.Phase != PrisonGuard.State.Recovery; i++)
                yield return tick;

            Assert.That(guard.Phase, Is.EqualTo(PrisonGuard.State.Recovery));
            Assert.That(room.player.Current, Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator TimedDashDodgesGuardAndImmunityExpires()
        {
            StandNear(1.1f);
            motor.GetComponent<PlayerControls>().enabled = false;
            for (int i = 0; i < 20 && guard.Phase != PrisonGuard.State.Telegraph; i++)
                yield return tick;
            Assert.That(guard.Phase, Is.EqualTo(PrisonGuard.State.Telegraph));

            motor.SetInput(1f, false, false, true);
            yield return Steps(2);
            var hit = new Strike(enemy, 1, Vector2.zero);
            Assert.That(room.player.Receive(hit), Is.False);
            yield return Steps(12);
            Assert.That(room.player.Current, Is.EqualTo(5));
            Assert.That(room.player.Receive(hit), Is.True);
        }

        [UnityTest]
        public IEnumerator AttackInputBufferedDuringHitStopFiresWhenTimeResumes()
        {
            guard.enabled = false;
            var guardBody = guard.GetComponent<Rigidbody2D>();
            guardBody.bodyType = RigidbodyType2D.Kinematic;
            guardBody.linearVelocity = Vector2.zero;
            StandNear(1.2f);
            yield return Steps(3);

            sword.QueueAttack(0);
            yield return tick;
            // Hit-stop should now be active immediately after the physics step that hit the guard.
            Assert.That(Time.timeScale, Is.EqualTo(0f));

            // Buffer next swing while hit-stop is active, then wait for time to resume.
            sword.QueueAttack(0);
            yield return new WaitForSecondsRealtime(0.08f);
            Assert.That(Time.timeScale, Is.EqualTo(1f));

            // Advance through recovery so buffered finisher fires.
            yield return Steps(15);
            Assert.That(sword.Finisher, Is.True);
            Assert.That(enemy.Current, Is.EqualTo(enemy.maximum - sword.weapon.damage * 2));
        }

        [UnityTest]
        public IEnumerator ElevatedGuardDropsDownToPursuePlayerOnFloor()
        {
            PrisonGuard elevated = room.guards[2];
            room.guards[0].enabled = false;
            room.guards[1].enabled = false;
            float startY = elevated.transform.position.y;
            Assert.That(startY, Is.GreaterThan(2.0f));

            // Stand on the floor slightly left of Watch platform within sight.
            motor.ResetAt(new Vector2(6.5f, 0.05f));
            for (int i = 0; i < 90 && elevated.transform.position.y > 0.5f; i++)
                yield return tick;

            Assert.That(elevated.transform.position.y, Is.LessThan(1.0f), "Elevated guard should drop off platform to pursue player.");
        }

        [UnityTest]
        public IEnumerator MultipleGuardsStaggerTelegraphsAndSeparate()
        {
            room.guards[2].enabled = false;
            room.guards[0].transform.position = new Vector2(0f, 0.06f);
            room.guards[1].transform.position = new Vector2(0.4f, 0.06f);
            motor.ResetAt(new Vector2(-1.1f, 0.05f));

            bool sawSameFrameTelegraphStart = false;
            bool prev0 = false, prev1 = false;
            for (int i = 0; i < 35; i++)
            {
                yield return tick;
                bool t0 = room.guards[0].Phase == PrisonGuard.State.Telegraph;
                bool t1 = room.guards[1].Phase == PrisonGuard.State.Telegraph;
                if (t0 && !prev0 && t1 && !prev1)
                    sawSameFrameTelegraphStart = true;
                prev0 = t0;
                prev1 = t1;
            }

            Assert.That(sawSameFrameTelegraphStart, Is.False, "Guards should stagger telegraph starts rather than winding up on the exact same frame.");
            float separation = Mathf.Abs(room.guards[0].transform.position.x - room.guards[1].transform.position.x);
            Assert.That(separation, Is.GreaterThan(0.35f), "Guards should separate rather than stacking on the same x coordinate.");
        }

        [UnityTest]
        public IEnumerator GuardJustOutsideAttackRangeClosesInAndAttacksStationaryPlayer()
        {
            room.guards[0].enabled = false;
            room.guards[2].enabled = false;
            PrisonGuard secondGuard = room.guards[1];
            motor.ResetAt((Vector2)secondGuard.transform.position + new Vector2(-1.75f, 0.04f));

            bool attacked = false;
            for (int i = 0; i < 45; i++)
            {
                yield return tick;
                if (secondGuard.Phase == PrisonGuard.State.Telegraph || secondGuard.Phase == PrisonGuard.State.Attack)
                {
                    attacked = true;
                    break;
                }
            }

            Assert.That(attacked, Is.True, "Guard standing just outside attack range must close the gap and attack a stationary player.");
        }

        [UnityTest]
        public IEnumerator GuardAttacksStationaryPlayerEvenAfterStaleGlobalTelegraphClock()
        {
            // Simulate a stale static telegraph timestamp (e.g., from a previous run before Time.time reset).
            var field = typeof(PrisonGuard).GetField("lastGlobalTelegraphTime",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            field.SetValue(null, Time.time + 120f);

            room.guards[1].enabled = false;
            room.guards[2].enabled = false;
            StandNear(3.0f);

            for (int i = 0; i < 95 && room.player.Current == 5; i++)
                yield return tick;

            Assert.That(room.player.Current, Is.LessThan(5), "Guard must aggressively close in and damage a stationary player without waiting for the player to attack first.");
        }

        [UnityTest]
        public IEnumerator SwordDefeatsGuardsAndRestartResetsClearedRoom()
        {
            foreach (var opponent in room.guards)
            {
                opponent.enabled = false;
                opponent.speed = 0f;
            }
            foreach (var opponent in room.guards)
            {
                guard = opponent;
                var victim = guard.GetComponent<CombatHealth>();
                int deaths = 0;
                victim.Died += () => deaths++;
                for (int i = 0; i < 3; i++)
                {
                    StandNear(1.0f);
                    sword.QueueAttack(0);
                    yield return Steps(15);
                }
                Assert.That(deaths, Is.EqualTo(1));
            }
            Assert.That(room.Cleared, Is.True);
            yield return VerifyRestart();
        }

        [UnityTest]
        public IEnumerator DeathDisablesMovementAndCombatUntilRestart()
        {
            Assert.That(room.player.Receive(new Strike(enemy, 5, Vector2.zero)), Is.True);
            Assert.That(motor.enabled, Is.False);
            Assert.That(motor.GetComponent<PlayerControls>().enabled, Is.False);
            Assert.That(sword.enabled, Is.False);
            Assert.That(room.Cleared, Is.False);
            yield return VerifyRestart();
        }

        private IEnumerator VerifyRestart()
        {
            var old = room;
            room.Restart();
            for (int i = 0; i < 120 && old != null; i++)
                yield return null;
            var fresh = Object.FindAnyObjectByType<CombatRoom>();
            Assert.That(fresh, Is.Not.EqualTo(old));
            Assert.That(fresh.Remaining, Is.EqualTo(3));
            Assert.That(fresh.player.Current, Is.EqualTo(5));
            Assert.That(fresh.player.GetComponent<PlayerSword>().enabled, Is.True);
            Assert.That(fresh.Cleared, Is.False);
        }
    }
}
