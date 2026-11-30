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
            for (int i=0; i<n; i++) yield return tick;
        }

        private void StandNear(float separation, float height = 0.04f)
        {
            motor.ResetAt((Vector2)guard.transform.position + new Vector2(-separation, height));
        }

        [Test]
        public void HealthRejectsAlliesAndRepeatedDamageDuringImmunity()
        {
            var friendly = new Strike(room.player,1,Vector2.zero);
            Assert.That(room.player.Receive(friendly), Is.False);
            var attack = new Strike(enemy,2,Vector2.zero);
            Assert.That(room.player.Receive(attack), Is.True);
            Assert.That(room.player.Current,Is.EqualTo(3));
            Assert.That(room.player.Receive(attack), Is.False);
            room.player.Heal(1);
            Assert.That(room.player.Current,Is.EqualTo(4));
            room.player.Heal(500);
            Assert.That(room.player.Current,Is.EqualTo(5));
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
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));
                InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));
                yield return Steps(8);
                Assert.That(sword.Aim,Is.EqualTo(Vector2.right));
                Assert.That(motor.Velocity.x,Is.GreaterThan(1));
                Assert.That(enemy.Current,Is.EqualTo(enemy.maximum-sword.weapon.damage));
                InputSystem.QueueStateEvent(mouse,new MouseState());
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return Steps(9);
                sword.QueueAttack(0);
                yield return Steps(2);
                Assert.That(sword.Finisher,Is.True);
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
            StandNear(1);
            yield return Steps(3);
            var hitbox = sword.GetComponent<MeleeHitbox>();
            hitbox.Begin(Vector2.right, 1.9f, 1.05f);
            Assert.That(hitbox.Sample(1,0), Is.True);
            Assert.That(hitbox.Sample(1,0), Is.False);
            hitbox.End();
            Assert.That(hitbox.Sample(1,0), Is.False);
            Assert.That(enemy.Current,Is.EqualTo(5));
            Assert.That(room.player.Current,Is.EqualTo(5));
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
            yield return Steps(9);
            Assert.That(sword.Aim, Is.EqualTo(Vector2.up));
            Assert.That(enemy.Current,Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator DownwardHitBouncesButAMissKeepsFalling()
        {
            guard.enabled = false;
            motor.ResetAt(new Vector2(-8,3));
            sword.QueueAttack(-1);
            yield return Steps(9);
            Assert.That(sword.Aim,Is.EqualTo(Vector2.down));
            Assert.That(motor.Velocity.y, Is.LessThan(0));
            yield return Steps(13);
            StandNear(0,2.45f);
            sword.QueueAttack(-1);
            yield return Steps(7);
            Assert.That(motor.Velocity.y, Is.GreaterThan(5));
            Assert.That(enemy.Current, Is.EqualTo(4));
            Assert.That(motor.CanAirJump,Is.True);
        }

        [UnityTest]
        public IEnumerator TelegraphPrecedesDamageAndRecovery()
        {
            StandNear(1.1f);
            yield return Steps(5);
            Assert.That(guard.Phase,Is.EqualTo(PrisonGuard.State.Telegraph));
            Assert.That(room.player.Current, Is.EqualTo(5));
            yield return Steps(36);
            Assert.That(guard.Phase,Is.EqualTo(PrisonGuard.State.Recovery));
            Assert.That(room.player.Current, Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator TimedDashDodgesGuardAndImmunityExpires()
        {
            StandNear(1.1f);
            motor.GetComponent<PlayerControls>().enabled = false;
            yield return Steps(26);
            Assert.That(guard.Phase,Is.EqualTo(PrisonGuard.State.Telegraph));
            motor.SetInput(1,false,false,true);
            yield return Steps(2);
            var hit = new Strike(enemy,1,Vector2.zero);
            Assert.That(room.player.Receive(hit), Is.False);
            yield return Steps(12);
            Assert.That(room.player.Current, Is.EqualTo(5));
            Assert.That(room.player.Receive(hit), Is.True);
        }

        [UnityTest]
        public IEnumerator SwordDefeatsGuardsAndRestartResetsClearedRoom()
        {
            foreach (var opponent in room.guards)
            {
                opponent.enabled = false;
                opponent.speed = 0;
            }
            foreach (var opponent in room.guards)
            {
                guard = opponent;
                var victim = guard.GetComponent<CombatHealth>();
                int deaths = 0;
                victim.Died += () => deaths++;
                for (int i=0; i<3; i++)
                {
                    StandNear(1.0f);
                    sword.QueueAttack(0);
                    yield return Steps(18);
                }
                Assert.That(deaths,Is.EqualTo(1));
            }
            Assert.That(room.Cleared,Is.True);
            yield return VerifyRestart();
        }

        [UnityTest]
        public IEnumerator DeathDisablesMovementAndCombatUntilRestart()
        {
            Assert.That(room.player.Receive(new Strike(enemy,5,Vector2.zero)),Is.True);
            Assert.That(motor.enabled,Is.False);
            Assert.That(motor.GetComponent<PlayerControls>().enabled,Is.False);
            Assert.That(sword.enabled,Is.False);
            Assert.That(room.Cleared,Is.False);
            yield return VerifyRestart();
        }

        private IEnumerator VerifyRestart()
        {
            var old = room;
            room.Restart();
            for (int i=0; i<120 && old != null; i++) yield return null;
            var fresh = Object.FindAnyObjectByType<CombatRoom>();
            Assert.That(fresh,Is.Not.EqualTo(old));
            Assert.That(fresh.Remaining,Is.EqualTo(3));
            Assert.That(fresh.player.Current,Is.EqualTo(5));
            Assert.That(fresh.player.GetComponent<PlayerSword>().enabled,Is.True);
            Assert.That(fresh.Cleared,Is.False);
        }
    }
}
