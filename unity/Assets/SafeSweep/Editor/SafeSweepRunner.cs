using System;
using SafeSweep.Core.Abstractions;
using SafeSweep.Core.Analysis;
using SafeSweep.Core.Model;
using UnityEditor;

namespace SafeSweep.Editor
{
    /// <summary>
    /// Wires the engine to Unity: builds options from settings, supplies the
    /// authoritative AssetDatabase oracle, and drives a progress bar.
    /// Shared by the window and the batch-mode entry point.
    /// </summary>
    public static class SafeSweepRunner
    {
        public static AuditOptions BuildOptions(bool withProgressBar)
        {
            var options = new AuditOptions();
            options.QuarantineFolderName = SafeSweepSettings.QuarantineFolder;
            options.DependencyOracle = new UnityDependencyOracle();

            foreach (string glob in SafeSweepSettings.LoadProtectedGlobs())
            {
                options.ProtectedGlobs.Add(glob);
            }

            if (withProgressBar)
            {
                options.Progress = delegate(string phase, float progress)
                {
                    EditorUtility.DisplayProgressBar("SafeSweep", phase, progress);
                };
            }

            return options;
        }

        /// <summary>Runs an audit. Never modifies the project.</summary>
        public static AuditResult Audit(bool withProgressBar)
        {
            AuditOptions options = BuildOptions(withProgressBar);
            try
            {
                IWritableFileSystem fs = UnityProjectPaths.CreateFileSystem();
                return ProjectAuditor.Audit(fs, options);
            }
            finally
            {
                if (withProgressBar) EditorUtility.ClearProgressBar();
            }
        }
    }
}
