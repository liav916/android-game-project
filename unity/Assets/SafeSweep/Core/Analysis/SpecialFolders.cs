using System;
using SafeSweep.Core.Model;
using SafeSweep.Core.Scanning;

namespace SafeSweep.Core.Analysis
{
    /// <summary>
    /// Unity's implicit "this is used" rules, encoded in one auditable place.
    ///
    /// Every entry here exists because getting it wrong is how competing tools
    /// delete live assets. Each rule is covered by a unit test.
    /// </summary>
    public static class SpecialFolders
    {
        /// <summary>
        /// Returns why <paramref name="assetPath"/> is used by definition, or
        /// <see cref="RootKind.None"/> when normal reachability rules apply.
        /// </summary>
        public static RootKind Classify(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return RootKind.None;

            string p = assetPath.Replace('\\', '/');
            string lower = p.ToLowerInvariant();

            // Loadable by name at runtime, and shipped whether referenced or not.
            if (HasSegment(lower, "resources")) return RootKind.ResourcesFolder;
            if (HasSegment(lower, "streamingassets")) return RootKind.StreamingAssets;
            if (HasSegment(lower, "editor default resources")) return RootKind.EditorDefaultResources;

            // Unity loads gizmo icons by filename.
            if (HasSegment(lower, "gizmos")) return RootKind.EditorDefaultResources;

            // Addressables configuration: the groups are the entry points.
            if (HasSegment(lower, "addressableassetsdata")) return RootKind.Addressables;

            // Native and managed plug-ins are bound implicitly by the player.
            if (HasSegment(lower, "plugins")) return RootKind.NativePlugin;

            // Compilation and build plumbing. Removing these breaks the build.
            if (IsBuildConfigFile(p)) return RootKind.BuildConfiguration;

            // Source code: reachability cannot prove a script is dead, because code
            // references code without any serialized GUID edge.
            if (AssetFileTypes.IsScript(p)) return RootKind.SourceCode;

            return RootKind.None;
        }

        private static bool IsBuildConfigFile(string path)
        {
            string name = FileName(path).ToLowerInvariant();
            string ext = AssetFileTypes.Extension(path).ToLowerInvariant();

            if (ext == ".asmdef" || ext == ".asmref") return true;
            if (name == "link.xml" || name == "csc.rsp" || name == "mcs.rsp" || name == "smcs.rsp" || name == "gmcs.rsp") return true;
            if (name == "androidmanifest.xml" || name == "proguard.txt" || name == "proguard-user.txt") return true;
            if (name.EndsWith(".gradle", StringComparison.Ordinal) || name.EndsWith(".gradle.template", StringComparison.Ordinal)) return true;
            if (name == "info.plist" || name == "podfile") return true;
            return false;
        }

        internal static string FileName(string path)
        {
            if (string.IsNullOrEmpty(path)) return string.Empty;
            int slash = path.LastIndexOf('/');
            return slash < 0 ? path : path.Substring(slash + 1);
        }

        public static string FileNameWithoutExtension(string path)
        {
            string name = FileName(path);
            int dot = name.LastIndexOf('.');
            return dot <= 0 ? name : name.Substring(0, dot);
        }

        /// <summary>True when <paramref name="segment"/> appears as a whole path segment.</summary>
        internal static bool HasSegment(string lowerPath, string segment)
        {
            if (string.IsNullOrEmpty(lowerPath)) return false;

            int from = 0;
            while (true)
            {
                int idx = lowerPath.IndexOf(segment, from, StringComparison.Ordinal);
                if (idx < 0) return false;

                bool leftOk = idx == 0 || lowerPath[idx - 1] == '/';
                int end = idx + segment.Length;
                bool rightOk = end == lowerPath.Length || lowerPath[end] == '/';

                // Only treat it as a folder when something follows it, or it is the
                // final segment of a directory path.
                if (leftOk && rightOk) return true;

                from = idx + 1;
                if (from >= lowerPath.Length) return false;
            }
        }

        /// <summary>
        /// For an asset inside a Resources folder, the path Resources.Load() would use
        /// (folder-relative, without extension). Returns null when not under Resources.
        /// </summary>
        public static string ResourcesRelativePath(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return null;
            string p = assetPath.Replace('\\', '/');

            int idx = p.ToLowerInvariant().IndexOf("/resources/", StringComparison.Ordinal);
            int skip = "/resources/".Length;
            if (idx < 0)
            {
                if (p.ToLowerInvariant().StartsWith("resources/", StringComparison.Ordinal))
                {
                    idx = -1;
                    skip = "resources/".Length;
                }
                else
                {
                    return null;
                }
            }

            string rest = p.Substring(idx + skip);
            int dot = rest.LastIndexOf('.');
            int lastSlash = rest.LastIndexOf('/');
            if (dot > lastSlash && dot > 0) rest = rest.Substring(0, dot);
            return rest;
        }
    }
}
