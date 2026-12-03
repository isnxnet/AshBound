using System;
using System.IO;
using Ashbound.UI;
using NUnit.Framework;

namespace Ashbound.Tests
{
    public sealed class LocalGameStoreTests
    {
        [Serializable]
        private sealed class Document
        {
            public int schema = 1;
            public int value;
        }

        private string scratch;
        private LocalGameStore store;

        [SetUp]
        public void Open()
        {
            scratch = Path.Combine(Path.GetTempPath(), "Ashbound-tests", Guid.NewGuid().ToString("N"));
            store = new LocalGameStore(scratch);
        }

        [TearDown]
        public void Close()
        {
            if (Directory.Exists(scratch)) Directory.Delete(scratch, true);
        }

        [Test]
        public void CorruptLatestCheckpointRecoversLastValidBackupAndIgnoresInterruptedWrites()
        {
            Assert.That(store.TryRead<Document>("run", out _, Valid), Is.False);
            Assert.That(store.TryWrite("run", new Document { value = 4 }, Valid, out var failure), Is.True, failure);
            Assert.That(store.TryWrite("run", new Document { value = 8 }, Valid, out failure), Is.True, failure);
            File.WriteAllText(Path.Combine(scratch, "run.json"), "{ partial");
            File.WriteAllText(Path.Combine(scratch, "run.json.tmp"), "staged but incomplete");
            Assert.That(store.TryRead<Document>("run", out var found, Valid), Is.True);
            Assert.That(found.value, Is.EqualTo(4));

            Assert.That(store.TryWrite("run", new Document { schema = 99, value = 17 }, Valid, out _), Is.False);
            Assert.That(store.TryRead<Document>("run", out found, Valid), Is.True);
            Assert.That(found.value, Is.EqualTo(4));

            Assert.That(store.TryWrite("run", new Document { value = 9 }, Valid, out failure), Is.True, failure);
            Assert.That(store.TryRead<Document>("run", out found, Valid), Is.True);
            Assert.That(found.value, Is.EqualTo(9));
        }

        [Test]
        public void CorruptRecoveryTicketFailsClosedInsteadOfRestoringAnOlderActiveTicket()
        {
            Assert.That(store.TryWrite("state", new Document { value = 1 }, Valid, out _), Is.True);
            Assert.That(store.TryWrite("state", new Document { value = 0 }, Valid, out _), Is.True);
            File.WriteAllText(Path.Combine(scratch, "state.json"), "invalid");
            Assert.That(store.TryRead<Document>("state", out _, Valid, recover: false), Is.False);
            Assert.That(store.TryRead<Document>("state", out var backup, Valid), Is.True);
            Assert.That(backup.value, Is.EqualTo(1));
        }

        [Test]
        public void PreferencesClampInvalidSettingsWithoutMutatingTheSource()
        {
            var invalid = new GamePreferences { width = 3, height = 20, frameLimit = 7, master = float.PositiveInfinity, uiScale = 8 };
            var safe = invalid.Copy().Sanitize();
            Assert.That(safe.width, Is.Zero);
            Assert.That(safe.frameLimit, Is.EqualTo(60));
            Assert.That(safe.master, Is.EqualTo(1f));
            Assert.That(safe.uiScale, Is.EqualTo(1.25f));
            Assert.That(invalid.uiScale, Is.EqualTo(8f));
        }

        private static bool Valid(Document item) => item?.schema == 1 && item.value >= 0;
    }
}
