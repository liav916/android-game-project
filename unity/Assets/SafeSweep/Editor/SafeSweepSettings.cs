using System;
using System.Collections.Generic;
using UnityEditor;

namespace SafeSweep.Editor
{
    /// <summary>Per-project preferences, persisted in EditorPrefs.</summary>
    public static class SafeSweepSettings
    {
        private const string ProtectedGlobsKey = "SafeSweep.ProtectedGlobs";
        private const string QuarantineFolderKey = "SafeSweep.QuarantineFolder";
        private const string DefaultQuarantineFolder = "SafeSweep_Quarantine";

        private static string Key(string suffix)
        {
            // Scope to the project so two projects on one machine do not share rules.
            return suffix + "." + PlayerSettings.productName;
        }

        public static List<string> LoadProtectedGlobs()
        {
            string raw = EditorPrefs.GetString(Key(ProtectedGlobsKey), string.Empty);
            var globs = new List<string>();
            if (string.IsNullOrEmpty(raw)) return globs;

            foreach (string line in raw.Split('\n'))
            {
                string trimmed = line.Trim();
                if (trimmed.Length > 0) globs.Add(trimmed);
            }
            return globs;
        }

        public static void SaveProtectedGlobs(IEnumerable<string> globs)
        {
            EditorPrefs.SetString(Key(ProtectedGlobsKey), string.Join("\n", ToArray(globs)));
        }

        public static string QuarantineFolder
        {
            get { return EditorPrefs.GetString(Key(QuarantineFolderKey), DefaultQuarantineFolder); }
            set
            {
                string folder = string.IsNullOrEmpty(value) ? DefaultQuarantineFolder : value.Trim();
                EditorPrefs.SetString(Key(QuarantineFolderKey), folder);
            }
        }

        private static string[] ToArray(IEnumerable<string> values)
        {
            var list = new List<string>();
            foreach (string v in values)
            {
                if (!string.IsNullOrEmpty(v)) list.Add(v.Trim());
            }
            return list.ToArray();
        }
    }
}
