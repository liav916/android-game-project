using System;
using System.Collections.Generic;
using System.IO;
using SafeSweep.Core.Abstractions;
using UnityEngine;

namespace SafeSweep.Editor
{
    /// <summary>
    /// A file system rooted at the Unity project folder, i.e. the parent of Assets.
    /// Quarantined files therefore land outside Assets and genuinely leave the project.
    /// </summary>
    public static class UnityProjectPaths
    {
        /// <summary>Absolute path to the project root (the folder containing Assets).</summary>
        public static string ProjectRoot
        {
            get
            {
                string dataPath = Application.dataPath.Replace('\\', '/');
                int lastSlash = dataPath.LastIndexOf('/');
                return lastSlash > 0 ? dataPath.Substring(0, lastSlash) : dataPath;
            }
        }

        public static IWritableFileSystem CreateFileSystem()
        {
            return new PhysicalFileSystem(ProjectRoot);
        }

        /// <summary>Absolute path for a project-relative path.</summary>
        public static string ToAbsolute(string projectRelative)
        {
            return Path.Combine(ProjectRoot, projectRelative.Replace('/', Path.DirectorySeparatorChar));
        }

        /// <summary>Finds every quarantine manifest currently on disk, newest first.</summary>
        public static List<string> FindManifests(string quarantineFolderName)
        {
            var found = new List<string>();
            string root = Path.Combine(ProjectRoot, quarantineFolderName);
            if (!Directory.Exists(root)) return found;

            string[] files = Directory.GetFiles(root, "safesweep-manifest.json", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.Ordinal);
            Array.Reverse(files);

            string prefix = ProjectRoot.Replace('\\', '/') + "/";
            foreach (string f in files)
            {
                string rel = f.Replace('\\', '/');
                if (rel.StartsWith(prefix, StringComparison.Ordinal)) rel = rel.Substring(prefix.Length);
                found.Add(rel);
            }
            return found;
        }
    }
}
