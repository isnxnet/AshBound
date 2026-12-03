using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Ashbound.UI
{
    public sealed class LocalGameStore
    {
        [Serializable]
        private sealed class Envelope
        {
            public int version;
            public string gameVersion;
            public string writtenUtc;
            public string data;
            public string digest;
        }

        private readonly string directory;
        public LocalGameStore(string directory) => this.directory = directory;

        public bool Exists(string name) => File.Exists(PathFor(name)) || File.Exists(PathFor(name) + ".bak");

        public bool TryRead<T>(string name, out T data, Func<T, bool> validate, bool recover = true) where T : class
        {
            string path = PathFor(name);
            return TryPath(path, validate, out data) || (recover && TryPath(path + ".bak", validate, out data));
        }

        public bool TryWrite<T>(string name, T data, Func<T, bool> validate, out string failure) where T : class
        {
            string path = PathFor(name);
            string staging = path + ".tmp";
            try
            {
                if (!validate(data)) throw new InvalidDataException("The checkpoint has invalid state.");
                Directory.CreateDirectory(directory);
                string json = JsonUtility.ToJson(data);
                var envelope = new Envelope
                {
                    version = 1, writtenUtc = DateTime.UtcNow.ToString("O"), gameVersion = "0.1",
                    data = json, digest = Fingerprint(json)
                };
                using (var stream = new FileStream(staging, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(envelope));
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                if (!TryPath(staging, validate, out _)) throw new InvalidDataException("The staged write could not be verified.");
                if (File.Exists(path))
                {
                    // Keep a known-good backup when the primary was already invalid.
                    string backup = TryPath(path, validate, out _) ? path + ".bak" : null;
                    File.Replace(staging, path, backup);
                }
                else File.Move(staging, path);
                failure = null;
                return true;
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                failure = ex.Message;
                return false;
            }
        }

        private static bool TryPath<T>(string path, Func<T, bool> validate, out T data) where T : class
        {
            data = null;
            try
            {
                if (!File.Exists(path) || new FileInfo(path).Length > 2_000_000) return false;
                var envelope = JsonUtility.FromJson<Envelope>(File.ReadAllText(path));
                if (envelope?.version != 1 || string.IsNullOrEmpty(envelope.data) ||
                    Fingerprint(envelope.data) != envelope.digest) return false;
                var parsed = JsonUtility.FromJson<T>(envelope.data);
                if (parsed == null || !validate(parsed)) return false;
                data = parsed;
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
            {
                return false;
            }
        }

        private string PathFor(string name) => Path.Combine(directory, name + ".json");

        internal static string Fingerprint(string value)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "");
        }
    }
}
