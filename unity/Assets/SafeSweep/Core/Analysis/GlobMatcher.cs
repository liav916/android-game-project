using System;

namespace SafeSweep.Core.Analysis
{
    /// <summary>
    /// Minimal glob matching for user ignore rules. Supports '*' (within a segment),
    /// '**' (across segments) and '?'. Kept dependency-free so it compiles unchanged
    /// inside Unity.
    /// </summary>
    public static class GlobMatcher
    {
        public static bool IsMatch(string path, string pattern)
        {
            if (string.IsNullOrEmpty(pattern)) return false;
            if (path == null) return false;
            return Match(path, 0, pattern, 0);
        }

        private static bool Match(string s, int si, string p, int pi)
        {
            while (pi < p.Length)
            {
                char pc = p[pi];

                if (pc == '*')
                {
                    bool doubleStar = pi + 1 < p.Length && p[pi + 1] == '*';
                    if (doubleStar)
                    {
                        int next = pi + 2;
                        // "**/" should also match zero directories.
                        if (next < p.Length && p[next] == '/')
                        {
                            if (Match(s, si, p, next + 1)) return true;
                            next++;
                        }
                        for (int k = si; k <= s.Length; k++)
                        {
                            if (Match(s, k, p, pi + 2)) return true;
                        }
                        return false;
                    }

                    for (int k = si; k <= s.Length; k++)
                    {
                        if (Match(s, k, p, pi + 1)) return true;
                        if (k < s.Length && s[k] == '/') break; // single '*' never crosses a separator
                    }
                    return false;
                }

                if (si >= s.Length) return false;

                if (pc == '?')
                {
                    if (s[si] == '/') return false;
                    si++; pi++;
                    continue;
                }

                if (char.ToLowerInvariant(pc) != char.ToLowerInvariant(s[si])) return false;
                si++; pi++;
            }

            return si == s.Length;
        }
    }
}
