#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Player;
using Ashbound.Sanctuary;
using Ashbound.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Ashbound.Tests
{
    public sealed class ApplicationFlowTests
    {
        private string scratch;
        private ApplicationCatalog catalog;
        private float volume;
        private int frameLimit, vSync;

        [UnitySetUp]
        public IEnumerator OpenTemporarySession()
        {
            volume = AudioListener.volume;
            frameLimit = Application.targetFrameRate;
            vSync = QualitySettings.vSyncCount;
            scratch = Path.Combine(Path.GetTempPath(), "Ashbound-tests", Guid.NewGuid().ToString("N"));
            catalog = AssetDatabase.LoadAssetAtPath<ApplicationCatalog>("Assets/_Game/Data/ApplicationCatalog.asset");
            Assert.That(catalog, Is.Not.Null);
            GameSession.Open(catalog, scratch);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator ReleaseSession()
        {
            if (Object.FindAnyObjectByType<GameOverlay>() is { } overlay) Object.Destroy(overlay.gameObject);
            GamePause.Close();
            typeof(GameSession).GetMethod("Reset", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
                ?.Invoke(null, null);
            GameBindings.Apply(Array.Empty<BindingEdit>());
            AudioListener.volume = volume;
            Application.targetFrameRate = frameLimit;
            QualitySettings.vSyncCount = vSync;
            if (Directory.Exists(scratch)) Directory.Delete(scratch, true);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TitleSaveAndResumeRestoreARealRunAndDeathClosesTheRecoveryTicket()
        {
            Assert.That(Object.FindAnyObjectByType<TitleScreen>(), Is.Not.Null);
            Assert.That(GameSession.ReadCheckpoint(), Is.Null);
            yield return SceneManager.LoadSceneAsync("SanctuaryHall");
            var hall = Object.FindAnyObjectByType<SanctuaryHall>();
            yield return Until(() => hall.Ready);
            hall.EnterDungeon();
            yield return Until(() => Object.FindAnyObjectByType<DungeonRun>() is { View: not null, Transitioning: false });
            var run = Object.FindAnyObjectByType<DungeonRun>();
            var staff = catalog.starters.Single(item => item.id.Contains("staff"));
            Assert.That(run.Equipment.TryCollect(staff, out _), Is.True);
            Assert.That(run.Equipment.Switch(1), Is.True);
            var relic = catalog.relics.entries.First(item => item.upgradedEffect != null);
            Assert.That(run.Relics.Acquire(relic), Is.True);
            Assert.That(run.Relics.TryUpgrade(relic), Is.True);
            var attacker = MakeAttacker();
            run.player.Receive(new Strike(attacker, 1, Vector2.zero));
            int health = run.player.Current, maxHealth = run.player.maximum, seed = run.RunSeed;

            Assert.That(run.SaveCheckpoint(out var failure), Is.True, failure);
            Assert.That(run.GoToTitle(false, out failure), Is.True, failure);
            yield return Until(() => SceneManager.GetActiveScene().name == "MainMenu");
            Assert.That(GameSession.QueueContinue(), Is.True, GameSession.LoadIssue);
            yield return SceneManager.LoadSceneAsync("DungeonRun");
            yield return Until(() => Object.FindAnyObjectByType<DungeonRun>() is { View: not null, Transitioning: false });

            run = Object.FindAnyObjectByType<DungeonRun>();
            Assert.That(run.RunSeed, Is.EqualTo(seed));
            Assert.That(run.player.Current, Is.EqualTo(health));
            Assert.That(run.player.maximum, Is.EqualTo(maxHealth));
            Assert.That(run.EquippedWeapon, Is.SameAs(staff));
            Assert.That(run.Equipment.ActiveSlot, Is.EqualTo(1));
            Assert.That(run.Relics.Items.Single().IsUpgraded, Is.True);
            Assert.That(run.SaveCheckpoint(out failure), Is.True, failure);
            Assert.That(run.player.Receive(new Strike(MakeAttacker(), 999, Vector2.zero)), Is.True);
            Assert.That(GameSession.ReadCheckpoint(), Is.Null);
            Assert.That(GameSession.Profile.runs, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator KeyboardActivatesNewGameWithoutDependingOnHudRepaint()
        {
            using var input = new SimulatedInputScope();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
                yield return Until(() => Object.FindAnyObjectByType<SanctuaryHall>() is { Ready: true });
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }

        [UnityTest]
        public IEnumerator ModalPauseDoesNotLoseAnInFlightHitStopRestore()
        {
            GamePause.Open();
            Assert.That(Time.timeScale, Is.Zero);
            GamePause.SetRunningScale(.75f);
            Assert.That(Time.timeScale, Is.Zero);
            GamePause.Close();
            Assert.That(Time.timeScale, Is.EqualTo(.75f));
            Time.timeScale = 1f;
            yield return null;
        }

        private static CombatHealth MakeAttacker()
        {
            var attacker = new GameObject("Test attacker").AddComponent<CombatHealth>();
            attacker.faction = Allegiance.Prison;
            return attacker;
        }

        private static IEnumerator Until(Func<bool> predicate)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(predicate(), Is.True);
        }
    }
}
#endif
