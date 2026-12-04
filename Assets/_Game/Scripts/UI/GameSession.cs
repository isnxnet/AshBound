using System;
using Ashbound.Dungeon;
using UnityEngine;

namespace Ashbound.UI
{
    public static class GameSession
    {
        [Serializable]
        private sealed class RunTicket
        {
            public string id;
            public bool closed;
        }

        [Serializable]
        public sealed class ProfileData
        {
            public int schema = 1;
            public string character, weapon;
            public int runs, victories, enemies, rooms;
            public float bestVictorySeconds;
        }

        private static LocalGameStore store;
        private static SuspendedRun pending;
        public static bool Enabled => store != null;
        internal const bool DeveloperToolsAvailable =
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
            true;
#else
            false;
#endif
        public static ApplicationCatalog Catalog { get; private set; }
        public static GamePreferences Settings { get; private set; } = new();
        public static ProfileData Profile { get; private set; } = new();
        public static string LoadIssue { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            store = null;
            pending = null;
            Catalog = null;
            Settings = new GamePreferences();
            Profile = new ProfileData();
            LoadIssue = null;
        }

        public static void Open(ApplicationCatalog catalog, string saveDirectory = null)
        {
            if (Enabled) return;
            Catalog = catalog;
            store = new LocalGameStore(saveDirectory ?? StorageDirectory());
            if (store.TryRead<GamePreferences>("settings", out var settings, item => item.schema == 1))
                Settings = settings.Sanitize();
            if (store.TryRead<ProfileData>("profile", out var profile, ValidProfile))
                Profile = profile;
            Settings.Apply();
        }

        private static string StorageDirectory()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 1; i < args.Length - 1; i++)
                if (args[i] == "--save-dir" && System.IO.Path.IsPathRooted(args[i + 1])) return args[i + 1];
#if UNITY_EDITOR
            return System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../ToolchainAudit/EditorSave"));
#else
            return System.IO.Path.Combine(Application.persistentDataPath, "Save");
#endif
        }

        public static bool SavePreferences(GamePreferences settings, out string failure)
        {
            var clean = settings.Copy().Sanitize();
            if (Enabled && !store.TryWrite("settings", clean, item => item.schema == 1, out failure)) return false;
            Settings = clean;
            Settings.Apply();
            failure = null;
            return true;
        }

        public static void SaveLoadout(string character, string weapon)
        {
            if (!Enabled) return;
            Profile.character = character;
            Profile.weapon = weapon;
            if (!store.TryWrite("profile", Profile, ValidProfile, out string failure)) Debug.LogWarning(failure);
        }

        public static SuspendedRun ReadCheckpoint()
        {
            LoadIssue = null;
            if (!Enabled) return null;
            if (!store.TryRead<RunTicket>("checkpoint-state", out var ticket, ValidTicket, recover: false))
            {
                if (store.Exists("checkpoint-state")) LoadIssue = "The run’s recovery record is unreadable.";
                return null;
            }
            if (ticket.closed) return null;
            if (store.TryRead<SuspendedRun>("checkpoint", out var save,
                    item => item.id == ticket.id && item.Validate(Catalog))) return save;
            LoadIssue = "The suspended run is damaged or incompatible with this version.";
            return null;
        }

        public static bool WriteCheckpoint(SuspendedRun save, out string failure)
        {
            failure = null;
            if (!Enabled) { failure = "Start from the title screen to enable local saving."; return false; }
            // A closed run may never reactivate its own checkpoint or recovery backup.
            bool hasTicket = store.TryRead<RunTicket>("checkpoint-state", out var ticket, ValidTicket, recover: false);
            if (hasTicket && ticket.closed && ticket.id == save.id)
            {
                failure = "This run has already ended.";
                return false;
            }
            if (!store.TryWrite("checkpoint", save, item => item.Validate(Catalog), out failure)) return false;
            if (hasTicket && ticket.id == save.id && !ticket.closed) return true;
            return store.TryWrite("checkpoint-state", new RunTicket { id = save.id }, ValidTicket, out failure);
        }

        public static bool CloseCheckpoint(string runId, out string failure)
        {
            failure = null;
            if (!Enabled) return true;
            return store.TryWrite("checkpoint-state", new RunTicket
                { id = runId ?? Guid.NewGuid().ToString("N"), closed = true }, ValidTicket, out failure);
        }

        public static bool QueueContinue()
        {
            pending = ReadCheckpoint();
            return pending != null;
        }

        internal static SuspendedRun ConsumeContinue()
        {
            var next = pending;
            pending = null;
            return next;
        }

        internal static void RecordResult(bool victory, int enemies, int rooms, float elapsed)
        {
            if (!Enabled) return;
            Profile.runs++;
            Profile.enemies += enemies;
            Profile.rooms += rooms;
            if (victory)
            {
                Profile.victories++;
                if (Profile.bestVictorySeconds <= 0 || elapsed < Profile.bestVictorySeconds)
                    Profile.bestVictorySeconds = elapsed;
            }
            if (!store.TryWrite("profile", Profile, ValidProfile, out string failure)) Debug.LogWarning(failure);
        }

        private static bool ValidTicket(RunTicket ticket) => ticket != null && Guid.TryParseExact(ticket.id, "N", out _);
        private static bool ValidProfile(ProfileData item) => item?.schema == 1 && item.runs >= item.victories &&
            item.victories >= 0 && item.enemies >= 0 && item.rooms >= 0 && item.bestVictorySeconds >= 0;
    }
}
