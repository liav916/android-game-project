using System;
using System.Collections.Generic;
using SafeSweep.Core.Abstractions;

namespace SafeSweep.Core.Scanning
{
    /// <summary>How the project serializes assets, read from EditorSettings.</summary>
    public enum SerializationMode
    {
        Mixed = 0,
        ForceBinary = 1,
        ForceText = 2,
        Unknown = 99
    }

    /// <summary>Facts gathered from the ProjectSettings folder.</summary>
    public sealed class ProjectSettingsFacts
    {
        public ProjectSettingsFacts()
        {
            BuildSceneGuids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            BuildScenePaths = new List<string>();
            ReferencedGuids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            SerializationMode = SerializationMode.Unknown;
        }

        /// <summary>GUIDs of scenes that are enabled in the build.</summary>
        public HashSet<string> BuildSceneGuids { get; private set; }

        /// <summary>Paths of scenes that are enabled in the build, in build order.</summary>
        public List<string> BuildScenePaths { get; private set; }

        /// <summary>
        /// Every GUID referenced from any ProjectSettings file. This is what keeps a
        /// URP/HDRP pipeline asset, a quality-tier renderer, a splash image or an input
        /// asset alive: they are referenced only from here, nowhere in Assets.
        /// </summary>
        public HashSet<string> ReferencedGuids { get; private set; }

        public SerializationMode SerializationMode { get; set; }
    }

    public static class ProjectSettingsReader
    {
        public const string SettingsFolder = "ProjectSettings";
        public const string BuildSettingsFile = "ProjectSettings/EditorBuildSettings.asset";
        public const string EditorSettingsFile = "ProjectSettings/EditorSettings.asset";

        public static ProjectSettingsFacts Read(IFileSystem fs)
        {
            if (fs == null) throw new ArgumentNullException(nameof(fs));
            var facts = new ProjectSettingsFacts();

            foreach (string path in fs.EnumerateFiles(SettingsFolder))
            {
                string text;
                try { text = fs.ReadAllText(path); }
                catch (Exception) { continue; }

                bool isBuildSettings = path.EndsWith("EditorBuildSettings.asset", StringComparison.OrdinalIgnoreCase);

                if (isBuildSettings)
                {
                    // Parsed precisely, never generically. The scene list carries an
                    // explicit per-entry "enabled" flag, so sweeping up every GUID in
                    // this file would silently resurrect scenes the user removed from
                    // the build and make the audit useless for finding dead scenes.
                    ParseBuildSettings(text, facts);
                }
                else
                {
                    // Every other settings file is an opaque bag of references. A GUID
                    // mentioned here is live by definition: this is what keeps a URP/HDRP
                    // pipeline asset, a quality tier, a splash image or an input map
                    // alive when nothing under Assets references it.
                    foreach (string g in GuidScanner.FindReferencedGuids(text))
                    {
                        facts.ReferencedGuids.Add(g);
                    }

                    if (path.EndsWith("EditorSettings.asset", StringComparison.OrdinalIgnoreCase))
                    {
                        facts.SerializationMode = ParseSerializationMode(text);
                    }
                }
            }

            return facts;
        }

        /// <summary>
        /// Extracts only the scenes whose "enabled" flag is 1. A disabled scene entry
        /// is not in the build, so it must not become a root on that basis alone.
        /// </summary>
        public static void ParseBuildSettings(string text, ProjectSettingsFacts facts)
        {
            if (string.IsNullOrEmpty(text)) return;

            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            bool? enabled = null;
            string path = null;
            string guid = null;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                string t = line.Trim();

                if (t.StartsWith("- enabled:", StringComparison.Ordinal))
                {
                    // Start of a new scene entry: flush whatever we had.
                    Flush(facts, enabled, path, guid);
                    enabled = ReadFlag(t.Substring("- enabled:".Length));
                    path = null;
                    guid = null;
                    continue;
                }

                if (enabled == null) continue;

                if (t.StartsWith("path:", StringComparison.Ordinal))
                {
                    path = t.Substring("path:".Length).Trim();
                }
                else if (t.StartsWith("guid:", StringComparison.Ordinal))
                {
                    string v = t.Substring("guid:".Length).Trim();
                    if (GuidScanner.IsGuid(v)) guid = v.ToLowerInvariant();
                }
            }

            Flush(facts, enabled, path, guid);
        }

        private static void Flush(ProjectSettingsFacts facts, bool? enabled, string path, string guid)
        {
            if (enabled != true) return;
            if (!string.IsNullOrEmpty(path)) facts.BuildScenePaths.Add(path);
            if (!string.IsNullOrEmpty(guid)) facts.BuildSceneGuids.Add(guid);
        }

        private static bool? ReadFlag(string raw)
        {
            string v = raw.Trim();
            if (v.StartsWith("1", StringComparison.Ordinal)) return true;
            if (v.StartsWith("0", StringComparison.Ordinal)) return false;
            return null;
        }

        public static SerializationMode ParseSerializationMode(string text)
        {
            if (string.IsNullOrEmpty(text)) return SerializationMode.Unknown;
            int k = text.IndexOf("m_SerializationMode:", StringComparison.Ordinal);
            if (k < 0) return SerializationMode.Unknown;

            int start = k + "m_SerializationMode:".Length;
            int end = text.IndexOf('\n', start);
            if (end < 0) end = text.Length;
            string v = text.Substring(start, end - start).Trim();

            int parsed;
            if (!int.TryParse(v, out parsed)) return SerializationMode.Unknown;
            if (parsed == 0) return SerializationMode.Mixed;
            if (parsed == 1) return SerializationMode.ForceBinary;
            if (parsed == 2) return SerializationMode.ForceText;
            return SerializationMode.Unknown;
        }
    }
}
