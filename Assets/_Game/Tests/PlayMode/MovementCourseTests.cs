using System.Collections;
using Ashbound.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Ashbound.Tests
{
    public sealed class MovementCourseTests
    {
        private static readonly WaitForFixedUpdate PhysicsTick = new();
        private PlayerMotor motor;
        private PlayerControls controls;
        private Text objective;

        [UnitySetUp]
        public IEnumerator OpenCourse()
        {
            yield return SceneManager.LoadSceneAsync("MovementCourse");
            motor = Object.FindAnyObjectByType<PlayerMotor>();
            controls = motor.GetComponent<PlayerControls>();
            controls.enabled = false;
            objective = GameObject.Find("Objective").GetComponent<Text>();
            yield return Ticks(6);
            Assert.That(motor.IsGrounded, Is.True, "The saved scene must spawn a grounded player.");
        }

        [UnityTest]
        public IEnumerator KeyboardBindingsMoveJumpDashAndRestart()
        {
            using var input = new SimulatedInputScope();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            controls.enabled = true;
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
                yield return Ticks(14);
                Assert.That(motor.Position.x, Is.GreaterThan(-6.3f));

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.Space));
                yield return Ticks(5);
                Assert.That(motor.Velocity.y, Is.GreaterThan(5f));

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.LeftShift));
                yield return Ticks(4);
                Assert.That(motor.IsDashing, Is.True);
                Assert.That(motor.Velocity.y, Is.Zero.Within(0.01f));

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
                yield return Ticks(6);
                Assert.That(motor.Position.x, Is.EqualTo(-7.5f).Within(0.05f));
                Assert.That(motor.IsGrounded, Is.True);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator ReleasingJumpGivesAShorterApex()
        {
            float shortApex = 0f;
            motor.SetInput(0f, true, true, false);
            yield return Ticks(3);
            motor.SetInput(0f, false, false, false);
            for (int i = 0; i < 30; i++)
            {
                yield return PhysicsTick;
                shortApex = Mathf.Max(shortApex, motor.Position.y);
            }

            Assert.That(motor.IsGrounded, Is.True);
            motor.SetInput(0f, true, true, false);
            yield return Ticks(19);
            Assert.That(motor.Position.y, Is.GreaterThan(shortApex + 0.6f));
        }

        [UnityTest]
        public IEnumerator CoyoteJumpPreservesTheAirJump()
        {
            motor.ResetAt(new Vector2(0.15f, 0.05f));
            yield return Ticks(5);
            motor.SetInput(1f, false, false, false);
            for (int i = 0; i < 15 && motor.IsGrounded; i++)
                yield return PhysicsTick;
            Assert.That(motor.IsGrounded, Is.False);

            motor.SetInput(1f, true, true, false);
            yield return Ticks(2);
            Assert.That(motor.Velocity.y, Is.GreaterThan(8f));
            Assert.That(motor.CanAirJump, Is.True);
        }

        [UnityTest]
        public IEnumerator JumpBuffersJustBeforeLandingWithBothJumpsSpent()
        {
            motor.SetInput(0f, true, true, false);
            yield return Ticks(13);
            motor.SetInput(0f, true, true, false);
            yield return Ticks(2);
            Assert.That(motor.CanAirJump, Is.False);
            Assert.That(motor.Velocity.y, Is.GreaterThan(8f));

            motor.SetInput(0f, true, true, false);
            yield return Ticks(5);
            Assert.That(motor.Velocity.y, Is.LessThan(8f), "A third airborne press must not jump.");
            for (int i = 0; i < 85 && (motor.Position.y > 0.45f || motor.Velocity.y >= 0f); i++)
                yield return PhysicsTick;
            Assert.That(motor.Position.y, Is.InRange(0.07f, 0.45f));
            Assert.That(motor.IsGrounded, Is.False);

            motor.SetInput(0f, true, true, false);
            yield return Ticks(5);
            Assert.That(motor.Velocity.y, Is.GreaterThan(6f));
            Assert.That(motor.CanAirJump, Is.True);
        }

        [UnityTest]
        public IEnumerator AirDashWaitsForLandingToRecharge()
        {
            motor.SetInput(0f, true, true, false);
            yield return Ticks(17);
            motor.SetInput(0f, true, true, false);
            yield return Ticks(20);
            motor.SetInput(1f, true, false, true);
            yield return Ticks(3);
            Assert.That(motor.IsDashing, Is.True);

            motor.SetInput(0f, true, false, false);
            yield return Ticks(21);
            Assert.That(motor.IsGrounded, Is.False);
            Assert.That(motor.CanDash, Is.False);
            yield return Ticks(20);
            Assert.That(motor.IsGrounded, Is.True);
            Assert.That(motor.CanDash, Is.True);
        }

        [UnityTest]
        public IEnumerator DashStopsAtTheWallAndCameraRecentersOnRestart()
        {
            motor.ResetAt(new Vector2(42.1f, 3.65f));
            yield return Ticks(5);
            motor.SetInput(1f, false, false, true);
            yield return Ticks(12);
            Assert.That(motor.Position.x, Is.LessThan(42.7f));
            Assert.That(motor.IsDashing, Is.False);
            Assert.That(Camera.main.transform.position.x, Is.GreaterThan(8f));

            Object.FindAnyObjectByType<MovementCourse>().Restart();
            yield return null;
            Assert.That(Camera.main.transform.position.x, Is.EqualTo(-1f).Within(0.05f));
        }

        [UnityTest]
        public IEnumerator CheckpointRespawnsPlayerAndBreachCanBeCrossed()
        {
            motor.ResetAt(new Vector2(16.8f, 4.72f));
            yield return Ticks(5);
            StringAssert.Contains("Cross the breach", objective.text);

            motor.ResetAt(new Vector2(21f, -5f));
            yield return Ticks(5);
            Assert.That(motor.Position.x, Is.EqualTo(16.8f).Within(0.05f));

            motor.SetInput(1f, false, false, false);
            yield return Ticks(11);
            motor.SetInput(1f, true, true, false);
            yield return Ticks(14);
            motor.SetInput(1f, true, true, false);
            yield return Ticks(22);
            motor.SetInput(1f, true, false, true);
            for (int i = 0; i < 37 && !motor.IsGrounded; i++)
                yield return PhysicsTick;
            Assert.That(motor.IsGrounded, Is.True, $"Expected a landing near {motor.Position}.");
            Assert.That(motor.Position.x, Is.InRange(29.35f, 34.15f));

            yield return RunTo(33.45f);
            yield return JumpTo(39.2f);
            Assert.That(objective.text, Is.EqualTo("Course complete"));
        }

        [UnityTest]
        public IEnumerator StartingLedgesLeadToTheCheckpoint()
        {
            yield return RunTo(-0.1f);
            yield return JumpTo(4f);
            Assert.That(motor.Position.y, Is.EqualTo(1.35f).Within(0.08f));

            yield return RunTo(5.65f);
            yield return JumpTo(9.25f);
            Assert.That(motor.Position.y, Is.EqualTo(2.85f).Within(0.08f));

            yield return RunTo(10.55f);
            yield return JumpTo(16.45f);
            StringAssert.Contains("Cross the breach", objective.text);
        }

        private IEnumerator RunTo(float x)
        {
            motor.SetInput(1f, false, false, false);
            yield return ReachX(x);
        }

        private IEnumerator JumpTo(float x)
        {
            motor.SetInput(1f, true, true, false);
            yield return ReachX(x);
            motor.SetInput(0f, true, false, false);
            for (int i = 0; i < 60 && !motor.IsGrounded; i++)
                yield return PhysicsTick;
            Assert.That(motor.IsGrounded, Is.True, $"Expected a landing near {motor.Position}.");
            yield return Ticks(3);
        }

        private IEnumerator ReachX(float x)
        {
            for (int i = 0; i < 95 && motor.Position.x < x; i++)
                yield return PhysicsTick;
            Assert.That(motor.Position.x, Is.GreaterThanOrEqualTo(x));
        }

        private static IEnumerator Ticks(int count)
        {
            for (int i = 0; i < count; i++)
                yield return PhysicsTick;
        }
    }
}
