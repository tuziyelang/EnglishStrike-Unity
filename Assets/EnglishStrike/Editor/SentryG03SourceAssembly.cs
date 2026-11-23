using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Editor
{
    /// <summary>
    /// Lossless reconstruction of a Git-tracked detailed Sentry source mesh.
    /// The 8 parts are byte-exact slices of one gzip-compressed OBJ, split only
    /// to store the binary safely in the private GitHub repository.
    ///
    /// This is an EXPERIMENTAL source asset. It is not installed into gameplay,
    /// does not replace existing enemy visuals, and does not touch main.
    /// </summary>
    public static class SentryG03SourceAssembly
    {
        public const string SourceFolder =
            "Assets/EnglishStrike/ArtSource/Combat/HighDetailG03/";
        public const string GeneratedFolder =
            "Assets/EnglishStrike/Generated/HighDetailG03/";
        public const string GeneratedObjPath = GeneratedFolder + "ES_Sentry_G03_Batched.obj";
        public const string SourceMtlPath = SourceFolder + "ES_Sentry_G03.mtl";
        public const string CompressedSha256 =
            "758ad9727c301c9086a6ebc06362e3fce85a9293813b9936230fc04156d40174";
        public const string SourceSha256 =
            "aaa15dd9ceb3955cb818c4bb9954772e95a0f3e733e4870cdbba07be1c9ee40f";
        public const int CompressedBytes = 715679;
        public const int RawBytes = 3156914;
        public const int PartCount = 8;
        public const int RawFaces = 50304;

        [MenuItem("English Strike/Art/Experimental/Prepare Detailed Sentry G03 OBJ (No Scene Changes)")]
        public static void PrepareFromMenu()
        {
            try
            {
                var prefab = PrepareSource();
                Debug.Log("ES_G03: detailed mesh staged for review at " +
                    GeneratedObjPath + ", imported=" + (prefab != null) +
                    ". Existing enemy and weapon scenes are UNCHANGED.");
            }
            catch (Exception error)
            {
                Debug.LogError("ES_G03: safe import rejected; kept existing model. " +
                    error.Message);
            }
        }

        /// <summary>
        /// Checks and reconstructs original source, then merges identical
        /// material groups to reduce draw-call pressure. It deliberately does
        /// not place the high-poly asset into a scene.
        /// </summary>
        public static GameObject PrepareSource()
        {
            byte[] compressed = ReadVerifiedParts();
            byte[] raw;
            using (var input = new MemoryStream(compressed))
            using (var gzip = new GZipStream(input, CompressionMode.Decompress))
            using (var decoded = new MemoryStream(RawBytes))
            {
                gzip.CopyTo(decoded);
                raw = decoded.ToArray();
            }
            if (raw.Length != RawBytes || Sha256(raw) != SourceSha256)
                throw new InvalidDataException("Decoded G03 source SHA256 or byte length mismatch.");

            string batched = BatchByMaterial(Encoding.UTF8.GetString(raw),
                out int triangles, out int materialGroups);
            if (triangles != RawFaces || materialGroups < 8 || materialGroups > 24)
                throw new InvalidDataException("Unexpected G03 face/material counts: " +
                    triangles + " / " + materialGroups);

            string objPath = Absolute(GeneratedObjPath);
            string mtlPath = Absolute(GeneratedFolder + "ES_Sentry_G03.mtl");
            Directory.CreateDirectory(Path.GetDirectoryName(objPath));

            // Only modify generated artifacts after ALL source bytes, hashes,
            // geometry groups and material references have been validated.
            string sourceMtl = File.ReadAllText(Absolute(SourceMtlPath));
            if (!sourceMtl.Contains("newmtl 01_G03_SoftIvoryPaint") ||
                !sourceMtl.Contains("newmtl 04_G03_CarbonJoint"))
                throw new InvalidDataException("G03 source material list incomplete.");
            File.WriteAllText(mtlPath, sourceMtl, new UTF8Encoding(false));
            File.WriteAllText(objPath, batched, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(GeneratedFolder + "ES_Sentry_G03.mtl",
                ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(GeneratedObjPath,
                ImportAssetOptions.ForceSynchronousImport);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedObjPath);
            if (!prefab || prefab.GetComponentsInChildren<MeshRenderer>(true).Length == 0)
                throw new InvalidDataException(
                    "Unity imported no renderable mesh; experimental staging failed.");
            return prefab;
        }

        public static byte[] ReadVerifiedParts()
        {
            var compressed = new byte[CompressedBytes];
            int offset = 0;
            for (int index = 1; index <= PartCount; index++)
            {
                string filename = SourceFolder + "ES_Sentry_G03.obj.gz.part" +
                                  index.ToString("00");
                byte[] part = File.ReadAllBytes(Absolute(filename));
                int expected = index == PartCount ? 87779 : 89700;
                if (part.Length != expected || part.Length > compressed.Length - offset)
                    throw new InvalidDataException("G03 part " + index +
                        " missing or invalid size.");
                Buffer.BlockCopy(part, 0, compressed, offset, part.Length);
                offset += part.Length;
            }
            if (offset != CompressedBytes || Sha256(compressed) != CompressedSha256)
                throw new InvalidDataException("G03 compressed SHA256 checksum failed.");
            return compressed;
        }

        /// <summary>
        /// Losslessly re-groups faces by source MTL without changing their
        /// vertex/normal indices. This keeps 50,304 triangles but reduces
        /// potential per-part renderers from 274 toward ~11.
        /// </summary>
        public static string BatchByMaterial(string source,
            out int triangleFaces, out int groupCount)
        {
            var header = new StringBuilder(source.Length);
            var groups = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            string current = null;
            triangleFaces = 0;
            foreach (string line in source.Split('\n'))
            {
                string trimmed = line.TrimEnd('\r');
                if (trimmed.StartsWith("v ", StringComparison.Ordinal) ||
                    trimmed.StartsWith("vn ", StringComparison.Ordinal) ||
                    trimmed.StartsWith("vt ", StringComparison.Ordinal))
                {
                    header.Append(trimmed).Append('\n');
                }
                else if (trimmed.StartsWith("usemtl ", StringComparison.Ordinal))
                {
                    current = trimmed.Substring("usemtl ".Length).Trim();
                    if (!groups.ContainsKey(current))
                        groups.Add(current, new List<string>());
                }
                else if (trimmed.StartsWith("f ", StringComparison.Ordinal))
                {
                    if (current == null || trimmed.Split(' ').Length != 4)
                        throw new InvalidDataException("Unexpected source face or missing material.");
                    groups[current].Add(trimmed);
                    triangleFaces++;
                }
            }
            var result = new StringBuilder(header.Length + 2200000);
            result.Append("# English Strike detailed Sentry G03 · material-batched visual review asset\n");
            result.Append("mtllib ES_Sentry_G03.mtl\n");
            result.Append(header);
            foreach (var group in groups)
            {
                result.Append("o G03_MAT_").Append(SafeObjectName(group.Key)).Append('\n');
                result.Append("usemtl ").Append(group.Key).Append('\n');
                foreach (string triangle in group.Value)
                    result.Append(triangle).Append('\n');
            }
            groupCount = groups.Count;
            return result.ToString();
        }

        static string SafeObjectName(string name)
        {
            var builder = new StringBuilder();
            foreach (char c in name)
                builder.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '_');
            return builder.ToString();
        }

        static string Absolute(string assetPath)
        {
            return Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")),
                assetPath.Replace('/', Path.DirectorySeparatorChar));
        }

        public static string Sha256(byte[] bytes)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes))
                    .Replace("-", "").ToLowerInvariant();
        }
    }
}
