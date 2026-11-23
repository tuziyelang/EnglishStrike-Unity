using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace EnglishStrike
{
    // Same-directory temp write, flush, atomic rename where supported, previous-good backup.
    public sealed class SaveRepository
    {
        [Serializable] sealed class Envelope { public string payload; public string sha256; }
        public string Path { get; }
        public string LastError { get; private set; }
        public SaveRepository(string directory)
        {
            Directory.CreateDirectory(directory);
            Path = System.IO.Path.Combine(directory, "english-strike-v1.json");
        }
        public SaveData Load()
        {
            LastError = null;
            foreach (string candidate in new[] { Path, Path + ".bak" })
            {
                if (!File.Exists(candidate)) continue;
                try
                {
                    var envelope = JsonUtility.FromJson<Envelope>(File.ReadAllText(candidate));
                    if (envelope == null || string.IsNullOrEmpty(envelope.payload) || Hash(envelope.payload) != envelope.sha256)
                        throw new InvalidDataException("Save checksum mismatch");
                    var data = JsonUtility.FromJson<SaveData>(envelope.payload);
                    if (data == null) throw new InvalidDataException("Empty save");
                    data.Validate();
                    return data;
                }
                catch (Exception e) when (e is IOException || e is ArgumentException || e is InvalidOperationException)
                { LastError = e.Message; }
            }
            return new SaveData();
        }
        public bool Write(SaveData data)
        {
            LastError = null;
            try
            {
                data.Validate();
                string payload = JsonUtility.ToJson(data);
                var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Envelope { payload = payload, sha256 = Hash(payload) }, true));
                using (var stream = new FileStream(Path + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
                { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
                // Never overwrite a valid backup with a corrupt primary.
                if (ValidFile(Path)) File.Copy(Path, Path + ".bak", true);
                if (!File.Exists(Path)) File.Move(Path + ".tmp", Path);
                else
                {
                    try { File.Replace(Path + ".tmp", Path, null); }
                    catch (Exception e) when (e is PlatformNotSupportedException || e is IOException)
                    { File.Delete(Path); File.Move(Path + ".tmp", Path); }
                }
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidOperationException)
            { LastError = e.Message; return false; }
        }
        bool ValidFile(string path)
        {
            if (!File.Exists(path)) return false;
            try
            {
                var envelope = JsonUtility.FromJson<Envelope>(File.ReadAllText(path));
                return envelope != null && !string.IsNullOrEmpty(envelope.payload) && Hash(envelope.payload) == envelope.sha256;
            }
            catch (Exception e) when (e is IOException || e is ArgumentException) { return false; }
        }
        static string Hash(string value)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant();
        }
    }
}
