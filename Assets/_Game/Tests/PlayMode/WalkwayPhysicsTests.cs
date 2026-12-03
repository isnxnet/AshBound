using System.Collections;
using Ashbound.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Ashbound.Tests
{
    public sealed class WalkwayPhysicsTests
    {
        private const float X = -7.5f;
        private const float Low = 1.85f;
        private const float High = 3.7f;
        private static readonly WaitForFixedUpdate Tick = new();
        private PlayerMotor motor;
        private PlayerControls controls;

        [UnitySetUp]
        public IEnumerator LoadPlayer()
        {
            yield return SceneManager.LoadSceneAsync("MovementCourse");
            motor = Object.FindAnyObjectByType<PlayerMotor>();
            controls = motor.GetComponent<PlayerControls>();
            controls.enabled = false;
            yield return Ticks(6);
            Assert.That(motor.IsGrounded, Is.True);
        }

        [UnityTest]
        public IEnumerator RiseLandWalkAndDropOnlyThroughTheSupportingDeck()
        {
            var lower = Deck(-9.5f, -5.5f, Low, true);
            var upper = Deck(-9.5f, -5.5f, High, true);
            yield return JumpTo(Low);
            yield return JumpTo(High);

            motor.SetInput(1f, false, false, false);
            yield return Ticks(8);
            Assert.That(motor.Position.x, Is.GreaterThan(X + 0.3f));
            Assert.That(motor.IsGrounded, Is.True);

            using var input = new SimulatedInputScope();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            controls.enabled = true;
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.S));
                yield return Ticks(5);
                Assert.That(motor.Position.y, Is.EqualTo(High).Within(0.06f), "Aiming alone keeps the deck solid.");

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.S, Key.Space));
                yield return Ticks(25);
                Assert.That(motor.IsGrounded, Is.True);
                Assert.That(motor.Position.y, Is.EqualTo(Low).Within(0.06f));
                var player = motor.GetComponent<Collider2D>();
                Assert.That(Physics2D.GetIgnoreCollision(player, upper), Is.False);
                Assert.That(Physics2D.GetIgnoreCollision(player, lower), Is.False);
            }
            finally { InputSystem.RemoveDevice(keyboard); }

            controls.enabled = false;
            yield return JumpTo(High);
        }

        [UnityTest]
        public IEnumerator DoubleJumpDashBounceAndFastKnockbackUseCorrectContactSide()
        {
            Deck(-9.5f, -5.5f, Low, true);
            Deck(-9.5f, -5.5f, High, true);
            motor.SetInput(0f, true, true, false);
            yield return Ticks(15);
            motor.SetInput(0f, true, true, false);
            yield return Ticks(6);
            Assert.That(motor.CanAirJump, Is.False);
            motor.SetInput(0f, true, false, false);
            yield return Ticks(40);
            Assert.That(motor.Position.y, Is.EqualTo(High).Within(0.06f));

            motor.ResetAt(new Vector2(X, 0.55f));
            motor.SetInput(1f, false, false, true);
            yield return Ticks(9);
            Assert.That(motor.Position.x, Is.GreaterThan(X + 2.5f), "The deck underside must not stop a dash.");
            motor.ResetAt(new Vector2(X, Low + 0.04f));
            yield return Ticks(6);
            motor.Bounce(14f);
            yield return Ticks(8);
            Assert.That(motor.Position.y, Is.GreaterThan(Low + 1.3f));
            Assert.That(motor.IsGrounded, Is.False);

            motor.ResetAt(new Vector2(X, High + 5f));
            motor.ApplyDamageKnockback(Vector2.down * 20f, 0.22f);
            yield return Ticks(32);
            Assert.That(motor.Position.y, Is.EqualTo(High).Within(0.06f));
            Assert.That(motor.IsGrounded, Is.True);
        }

        [UnityTest]
        public IEnumerator SolidLedgeBlocksJumpFromBelowAndDownJumpCannotDropThroughIt()
        {
            var solid = Deck(-9.5f, -5.5f, Low, false);
            motor.SetInput(0f, true, true, false);
            yield return Ticks(8);
            Assert.That(motor.Position.y, Is.LessThan(0.5f));
            motor.ResetAt(new Vector2(X, Low + 0.055f));
            yield return Ticks(8);
            motor.SetInput(0f, true, true, false, true);
            yield return Ticks(7);
            Assert.That(motor.Position.y, Is.GreaterThan(Low));
            Assert.That(Physics2D.GetIgnoreCollision(motor.GetComponent<Collider2D>(), solid), Is.False);
        }

        private IEnumerator JumpTo(float height)
        {
            motor.SetInput(0f, true, true, false);
            yield return Ticks(8);
            Assert.That(motor.IsGrounded, Is.False);
            motor.SetInput(0f, true, false, false);
            yield return Ticks(30);
            Assert.That(motor.IsGrounded, Is.True);
            Assert.That(motor.Position.y, Is.EqualTo(height).Within(0.06f));
        }

        private static BoxCollider2D Deck(float left, float right, float top, bool oneWay)
        {
            var root = new GameObject(oneWay ? "One-way deck" : "Solid ledge");
            root.layer = LayerMask.NameToLayer("AshboundTerrain");
            root.transform.position = new Vector2((left + right) * 0.5f, top - 0.09f);
            var collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(right - left, 0.18f);
            if (oneWay) OneWaySurface.Enable(collider);
            Physics2D.SyncTransforms();
            return collider;
        }

        private static IEnumerator Ticks(int ticks)
        {
            for (int i = 0; i < ticks; i++) yield return Tick;
        }
    }
}
