using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Editor
{
    /// <summary>
    /// Opt-in, source-verified sci-fi rifle art candidate.
    /// This stages an authentic GLB with 2K KTX2 PBR textures for review.
    /// IMPORTANT: Unity does not necessarily import GLB/KTX2 natively;
    /// no gameplay weapon is replaced here and no package is installed.
    /// </summary>
    public static class LicensedLaserRifleSourceStage
    {
        public const string ProviderPage = "https://sotudios.com/Assets/FPS-WeaponsPack/";
        public const string LicenseUrl = "https://creativecommons.org/licenses/by/4.0/";
        public const string ProviderZip =
            "https://sotudios.com/Assets/FPS-WeaponsPack/downloads/fps-weapons-pack-v1.0.0.zip";
        public const string OriginalPackSha256 =
            "2b3aa78b6d67b4179d910a5b058917d3e4438988102c17b41ca34108205b75af";
        public const string LaserGlbSha256 =
            "7ff08e21a0af7c59b1b9c917d281a28bb88a57727336dd1a92fd014e8398d5d5";
        public const string GeneratedFolder =
            "Assets/EnglishStrike/Generated/HighFidelityLaser/";
        public const string GeneratedGlb =
            GeneratedFolder + "Sotudios_Laser_Rifle_CC_BY_4.glb";
        const string OriginalEntry = "fps-weapons-pack-v1.0.0/models/glb/laser.glb";
        const long ZipExpectedBytes = 14711550;
        const long ModelExpectedBytes = 1169052;

        [MenuItem("English Strike/Art/Experimental/Stage Laser PBR GLB (CC BY 4.0, 14 MB download)")]
        public static void StageMenu()
        {
            if (!EditorUtility.DisplayDialog("Stage a licensed PBR rifle",
                "Download Sotudios' 14MB free CC BY 4.0 pack, verify hashes and " +
                "extract only the Laser GLB with 2K PBR/KTX2 textures. No game " +
                "object is replaced. GLB import may require a compatible importer.",
                "Stage source only", "Cancel")) return;
            try { Debug.Log("ES_LASER: " + StageSource()); }
            catch (Exception e) { Debug.LogError("ES_LASER: stage aborted: " + e.Message); }
        }

        public static string StageSource()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string cacheDir = Path.Combine(root, "Library", "EnglishStrikeArtCache");
            Directory.CreateDirectory(cacheDir);
            string pack = Path.Combine(cacheDir, "fps-weapons-pack-v1.0.0.zip");
            if (!File.Exists(pack) || new FileInfo(pack).Length != ZipExpectedBytes ||
                HashFile(pack) != OriginalPackSha256)
            {
                string temp = pack + ".partial";
                try
                {
                    var request = (HttpWebRequest)WebRequest.Create(ProviderZip);
                    request.Timeout = 180000;
                    request.ReadWriteTimeout = 180000;
                    using (var response = request.GetResponse())
                    using (var input = response.GetResponseStream())
                    using (var output = File.Create(temp))
                        input.CopyTo(output);
                    if (new FileInfo(temp).Length != ZipExpectedBytes ||
                        HashFile(temp) != OriginalPackSha256)
                        throw new InvalidDataException("Official pack SHA256 mismatch.");
                    if (File.Exists(pack)) File.Delete(pack);
                    File.Move(temp, pack);
                }
                finally { if (File.Exists(temp)) File.Delete(temp); }
            }

            byte[] model;
            using (var zip = ZipFile.OpenRead(pack))
            {
                var entry = zip.GetEntry(OriginalEntry);
                if (entry == null || entry.Length != ModelExpectedBytes)
                    throw new InvalidDataException("Missing or incorrect laser GLB entry.");
                using (var input = entry.Open())
                using (var output = new MemoryStream((int)ModelExpectedBytes))
                {
                    input.CopyTo(output);
                    model = output.ToArray();
                }
            }
            if (model.LongLength != ModelExpectedBytes || Hash(model) != LaserGlbSha256)
                throw new InvalidDataException("Laser GLB checksum failed.");

            string absolute = Path.Combine(root,
                GeneratedGlb.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(absolute));
            File.WriteAllBytes(absolute, model);
            AssetDatabase.ImportAsset(GeneratedGlb, ImportAssetOptions.ForceSynchronousImport);
            var imported = AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedGlb);
            if (!imported)
                Debug.LogWarning("ES_LASER: original PBR GLB safely staged, but Unity " +
                    "has no confirmed importer for KHR_texture_basisu (2K KTX2). " +
                    "Install/test a compatible glTF importer separately. Do NOT " +
                    "replace the XR24 weapon or claim its materials work in Unity.");
            else
                Debug.Log("ES_LASER: optional imported candidate found; still requires " +
                    "actual texture, alignment, first-person view and performance tests.");
            return GeneratedGlb;
        }

        static string HashFile(string path)
        {
            using (var input = File.OpenRead(path))
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(input))
                    .Replace("-", "").ToLowerInvariant();
        }
        static string Hash(byte[] data)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(data))
                    .Replace("-", "").ToLowerInvariant();
        }
    }
}
