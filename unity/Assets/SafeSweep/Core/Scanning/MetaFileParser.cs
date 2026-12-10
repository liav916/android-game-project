using System;
using System.Collections.Generic;

namespace SafeSweep.Core.Scanning
{
    /// <summary>What SafeSweep needs out of a .meta file.</summary>
    public sealed class MetaInfo
    {
        public MetaInfo()
        {
            ReferencedGuids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>The asset's identity GUID, or null when the file was malformed.</summary>
        public string Guid { get; set; }

        /// <summary>Non-empty when the asset is assigned to an AssetBundle.</summary>
        public string AssetBundleName { get; set; }

        /// <summary>
        /// GUIDs the importer settings point at (model material remaps, sprite atlas
        /// membership, scripted importer parameters). Excludes the asset's own GUID.
        /// </summary>
        public HashSet<string> ReferencedGuids { get; private set; }
    }

    public static class MetaFileParser
    {
        public static MetaInfo Parse(string metaText)
        {
            var info = new MetaInfo();
            if (string.IsNullOrEmpty(metaText)) return info;

            info.Guid = GuidScanner.FindOwnGuid(metaText);
            info.AssetBundleName = ReadScalar(metaText, "assetBundleName:");

            foreach (string g in GuidScanner.FindReferencedGuids(metaText))
            {
                if (info.Guid == null || !string.Equals(g, info.Guid, StringComparison.OrdinalIgnoreCase))
                {
                    info.ReferencedGuids.Add(g);
                }
            }
            return info;
        }

        /// <summary>Reads a simple "key: value" scalar, trimmed. Returns null when absent or empty.</summary>
        private static string ReadScalar(string text, string key)
        {
            int k = text.IndexOf(key, StringComparison.Ordinal);
            if (k < 0) return null;
            int start = k + key.Length;
            int end = text.IndexOf('\n', start);
            if (end < 0) end = text.Length;
            string value = text.Substring(start, end - start).Trim().Trim('\r');
            return value.Length == 0 ? null : value;
        }
    }
}
