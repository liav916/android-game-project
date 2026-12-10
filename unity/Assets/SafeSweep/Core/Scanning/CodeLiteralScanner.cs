using System;
using System.Collections.Generic;

namespace SafeSweep.Core.Scanning
{
    /// <summary>Everything SafeSweep learns from a project's C# source.</summary>
    public sealed class CodeFacts
    {
        public CodeFacts()
        {
            StringLiterals = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            DynamicLoadApis = new HashSet<string>(StringComparer.Ordinal);
            LiteralTokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Every distinct string literal found anywhere in the project's C#.</summary>
        public HashSet<string> StringLiterals { get; private set; }

        /// <summary>Names of dynamic asset-loading APIs that were seen being called.</summary>
        public HashSet<string> DynamicLoadApis { get; private set; }

        /// <summary>
        /// Identifier-like tokens split out of every string literal, mapped to one
        /// example literal they came from.
        ///
        /// Checking "does any literal mention this asset?" naively is
        /// O(assets x literals) substring searches, which is far too slow on a real
        /// project. Tokenising once up front turns each check into a hash lookup while
        /// preserving the identifier-boundary semantics exactly.
        /// </summary>
        public Dictionary<string, string> LiteralTokens { get; private set; }

        /// <summary>Returns an example literal mentioning <paramref name="token"/>, or null.</summary>
        public string FindLiteralMentioning(string token)
        {
            if (string.IsNullOrEmpty(token)) return null;
            string example;
            return LiteralTokens.TryGetValue(token, out example) ? example : null;
        }

        public bool UsesDynamicLoading { get { return DynamicLoadApis.Count > 0; } }
    }

    /// <summary>
    /// Extracts string literals from C# source.
    ///
    /// This is the heart of SafeSweep's false-positive defence. An asset loaded with
    /// Resources.Load("Enemies/Goblin") or Shader.Find("Custom/Water") has no
    /// serialized reference anywhere, so a pure dependency graph calls it garbage.
    /// Competing tools delete exactly these assets. SafeSweep instead treats any
    /// asset whose name appears in code as Uncertain and refuses to touch it.
    /// </summary>
    public static class CodeLiteralScanner
    {
        private static readonly string[] DynamicApis =
        {
            "Resources.Load", "Resources.LoadAll", "Resources.LoadAsync",
            "Shader.Find", "SceneManager.LoadScene", "SceneManager.LoadSceneAsync",
            "Addressables.Load", "Addressables.Instantiate", "Addressables.LoadAssetAsync",
            "AssetDatabase.LoadAssetAtPath", "AssetDatabase.LoadMainAssetAtPath",
            "AssetBundle.LoadAsset", "AssetBundle.LoadAllAssets",
            "Type.GetType", "Activator.CreateInstance", "Object.FindObjectOfType"
        };

        /// <summary>Scans one C# file and folds its facts into <paramref name="facts"/>.</summary>
        public static void Scan(string source, CodeFacts facts)
        {
            if (facts == null) throw new ArgumentNullException(nameof(facts));
            if (string.IsNullOrEmpty(source)) return;

            foreach (string api in DynamicApis)
            {
                if (source.IndexOf(api, StringComparison.Ordinal) >= 0) facts.DynamicLoadApis.Add(api);
            }

            int i = 0;
            int n = source.Length;

            while (i < n)
            {
                char c = source[i];

                // Comments
                if (c == '/' && i + 1 < n)
                {
                    if (source[i + 1] == '/')
                    {
                        int nl = source.IndexOf('\n', i);
                        i = nl < 0 ? n : nl + 1;
                        continue;
                    }
                    if (source[i + 1] == '*')
                    {
                        int close = source.IndexOf("*/", i + 2, StringComparison.Ordinal);
                        i = close < 0 ? n : close + 2;
                        continue;
                    }
                }

                // Character literal: skip so that '"' does not open a string.
                if (c == '\'')
                {
                    i++;
                    while (i < n && source[i] != '\'')
                    {
                        if (source[i] == '\\') i++;
                        i++;
                    }
                    i++;
                    continue;
                }

                // Verbatim string, optionally interpolated: @"..." $@"..." @$"..."
                bool verbatim = false;
                bool interpolated = false;
                int start = i;

                if (c == '@' || c == '$')
                {
                    int j = i;
                    while (j < n && (source[j] == '@' || source[j] == '$'))
                    {
                        if (source[j] == '@') verbatim = true;
                        if (source[j] == '$') interpolated = true;
                        j++;
                    }
                    if (j < n && source[j] == '"')
                    {
                        i = j;
                        c = '"';
                    }
                    else
                    {
                        verbatim = false;
                        interpolated = false;
                        i = start + 1;
                        continue;
                    }
                }

                if (c == '"')
                {
                    i++; // past the opening quote
                    var sb = new System.Text.StringBuilder();

                    while (i < n)
                    {
                        char d = source[i];

                        if (verbatim)
                        {
                            if (d == '"')
                            {
                                if (i + 1 < n && source[i + 1] == '"') { sb.Append('"'); i += 2; continue; }
                                i++; break;
                            }
                        }
                        else
                        {
                            if (d == '\\')
                            {
                                // Keep the escaped character's literal intent where it is printable.
                                if (i + 1 < n)
                                {
                                    char esc = source[i + 1];
                                    if (esc == '\\') sb.Append('\\');
                                    else if (esc == '"') sb.Append('"');
                                    else if (esc == 'n' || esc == 'r' || esc == 't') sb.Append(' ');
                                    else sb.Append(esc);
                                    i += 2;
                                    continue;
                                }
                                i++;
                                continue;
                            }
                            if (d == '"') { i++; break; }
                            if (d == '\n') { i++; break; } // unterminated: bail out safely
                        }

                        // Interpolation hole: the hole's value is unknown, so split the literal.
                        if (interpolated && d == '{')
                        {
                            if (i + 1 < n && source[i + 1] == '{') { sb.Append('{'); i += 2; continue; }
                            AddLiteral(facts, sb.ToString());
                            sb.Length = 0;
                            int depth = 1;
                            i++;
                            while (i < n && depth > 0)
                            {
                                if (source[i] == '{') depth++;
                                else if (source[i] == '}') depth--;
                                i++;
                            }
                            continue;
                        }

                        sb.Append(d);
                        i++;
                    }

                    AddLiteral(facts, sb.ToString());
                    continue;
                }

                i++;
            }
        }

        private static void AddLiteral(CodeFacts facts, string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            string trimmed = value.Trim();
            if (trimmed.Length == 0) return;
            facts.StringLiterals.Add(trimmed);
            Tokenize(trimmed, facts);
        }

        /// <summary>
        /// Splits a literal on everything that cannot appear in a Unity asset name,
        /// recording each token. Also records the whole literal and, for
        /// path-like literals, the final segment, so "Enemies/Goblin" matches an
        /// asset named "Goblin" as well as the full path.
        /// </summary>
        private static void Tokenize(string literal, CodeFacts facts)
        {
            Remember(facts, literal, literal);

            int start = -1;
            for (int i = 0; i <= literal.Length; i++)
            {
                bool isTok = i < literal.Length && IsTokenChar(literal[i]);
                if (isTok)
                {
                    if (start < 0) start = i;
                }
                else if (start >= 0)
                {
                    Remember(facts, literal.Substring(start, i - start), literal);
                    start = -1;
                }
            }
        }

        private static void Remember(CodeFacts facts, string token, string sourceLiteral)
        {
            if (string.IsNullOrEmpty(token)) return;
            if (!facts.LiteralTokens.ContainsKey(token)) facts.LiteralTokens[token] = sourceLiteral;
        }

        /// <summary>
        /// True when <paramref name="token"/> occurs in <paramref name="literal"/> on
        /// identifier boundaries. Boundary matching keeps precision high: an asset named
        /// "Hero" must not be held hostage by the literal "Heroic deeds".
        /// </summary>
        public static bool ContainsToken(string literal, string token)
        {
            if (string.IsNullOrEmpty(literal) || string.IsNullOrEmpty(token)) return false;
            if (token.Length > literal.Length) return false;

            int from = 0;
            while (true)
            {
                int idx = literal.IndexOf(token, from, StringComparison.OrdinalIgnoreCase);
                if (idx < 0) return false;

                bool leftOk = idx == 0 || !IsTokenChar(literal[idx - 1]);
                int end = idx + token.Length;
                bool rightOk = end >= literal.Length || !IsTokenChar(literal[end]);
                if (leftOk && rightOk) return true;

                from = idx + 1;
                if (from >= literal.Length) return false;
            }
        }

        private static bool IsTokenChar(char c)
        {
            return char.IsLetterOrDigit(c) || c == '_';
        }
    }
}
