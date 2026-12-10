using System;
using System.Collections.Generic;

namespace SafeSweep.Core.Scanning
{
    /// <summary>
    /// Extracts Unity 32-character hexadecimal GUIDs from serialized text.
    /// Hand-written rather than regex-based: this runs over every file in a large
    /// project, and it must not allocate or backtrack more than necessary.
    /// </summary>
    public static class GuidScanner
    {
        public const int GuidLength = 32;

        /// <summary>True when <paramref name="s"/> is exactly 32 lowercase hex characters.</summary>
        public static bool IsGuid(string s)
        {
            if (s == null || s.Length != GuidLength) return false;
            for (int i = 0; i < GuidLength; i++)
            {
                if (!IsHex(s[i])) return false;
            }
            return true;
        }

        private static bool IsHex(char c)
        {
            return (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
        }

        private static bool IsWordChar(char c)
        {
            return IsHex(c) || char.IsLetterOrDigit(c) || c == '_';
        }

        /// <summary>
        /// Finds every distinct GUID that appears after a "guid:" key in the text.
        /// Scoping to the key avoids matching unrelated 32-hex blobs (hashes, certificates).
        /// </summary>
        public static HashSet<string> FindReferencedGuids(string text)
        {
            var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(text)) return found;

            int i = 0;
            while (i < text.Length)
            {
                int k = text.IndexOf("guid", i, StringComparison.Ordinal);
                if (k < 0) break;

                int after = k + 4;
                // Require the key to be followed by optional space then ':'.
                while (after < text.Length && (text[after] == ' ' || text[after] == '\t')) after++;
                if (after < text.Length && text[after] == ':')
                {
                    after++;
                    while (after < text.Length && (text[after] == ' ' || text[after] == '\t' || text[after] == '"')) after++;

                    if (after + GuidLength <= text.Length)
                    {
                        string candidate = text.Substring(after, GuidLength);
                        if (IsGuid(candidate))
                        {
                            // Reject when the blob runs on past 32 chars (not a real GUID field).
                            int endIdx = after + GuidLength;
                            bool bounded = endIdx >= text.Length || !IsWordChar(text[endIdx]);
                            if (bounded) found.Add(candidate.ToLowerInvariant());
                        }
                    }
                }
                i = k + 4;
            }
            return found;
        }

        /// <summary>
        /// Reads the asset's own identity GUID: the first line of a .meta file of the
        /// form "guid: &lt;32 hex&gt;" at column zero.
        /// </summary>
        public static string FindOwnGuid(string metaText)
        {
            if (string.IsNullOrEmpty(metaText)) return null;

            int pos = 0;
            while (pos < metaText.Length)
            {
                int lineEnd = metaText.IndexOf('\n', pos);
                if (lineEnd < 0) lineEnd = metaText.Length;
                int len = lineEnd - pos;

                // Must start at column zero with "guid:".
                if (len >= 5 + GuidLength && string.CompareOrdinal(metaText, pos, "guid:", 0, 5) == 0)
                {
                    int v = pos + 5;
                    while (v < lineEnd && (metaText[v] == ' ' || metaText[v] == '\t')) v++;
                    if (v + GuidLength <= lineEnd)
                    {
                        string candidate = metaText.Substring(v, GuidLength);
                        if (IsGuid(candidate)) return candidate.ToLowerInvariant();
                    }
                }
                pos = lineEnd + 1;
            }
            return null;
        }
    }
}
