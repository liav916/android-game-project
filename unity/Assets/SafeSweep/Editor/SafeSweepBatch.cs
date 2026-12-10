using System;
using System.IO;
using System.Linq;
using SafeSweep.Core.Analysis;
using SafeSweep.Core.Model;
using SafeSweep.Core.Reporting;
using UnityEditor;
using UnityEngine;

namespace SafeSweep.Editor
{
    /// <summary>
    /// Batch-mode entry points, so an audit can gate a build pipeline.
    ///
    /// Example:
    ///   Unity -batchmode -quit -projectPath . \
    ///         -executeMethod SafeSweep.Editor.SafeSweepBatch.Audit \
    ///         -safesweepJson audit.json -safesweepFailOn unused
    /// </summary>
    public static class SafeSweepBatch
    {
        private const int ExitOk = 0;
        private const int ExitFindings = 1;
        private const int ExitDegraded = 2;

        public static void Audit()
        {
            try
            {
                AuditResult result = SafeSweepRunner.Audit(false);

                string jsonPath = ReadArgument("-safesweepJson");
                if (!string.IsNullOrEmpty(jsonPath))
                {
                    File.WriteAllText(jsonPath, AuditReportWriter.ToJson(result));
                }

                string markdownPath = ReadArgument("-safesweepMarkdown");
                if (!string.IsNullOrEmpty(markdownPath))
                {
                    File.WriteAllText(markdownPath, AuditReportWriter.ToMarkdown(result));
                }

                foreach (string warning in result.Warnings)
                {
                    Debug.LogWarning("[SafeSweep] " + warning);
                }

                Debug.Log(string.Format(
                    "[SafeSweep] {0} assets: {1} used, {2} unused, {3} uncertain, {4} broken references, {5} orphan .meta. Confidence: {6}.",
                    result.Assets.Count,
                    result.Used.Count(),
                    result.Unused.Count(),
                    result.Uncertain.Count(),
                    result.MissingReferences.Count,
                    result.OrphanMetaFiles.Count,
                    result.Confidence));

                if (result.Confidence == AuditConfidence.Degraded)
                {
                    EditorApplication.Exit(ExitDegraded);
                    return;
                }

                string failOn = ReadArgument("-safesweepFailOn") ?? "none";
                bool failed = false;
                string[] gates = failOn.Split(',').Select(g => g.Trim().ToLowerInvariant()).ToArray();

                if (gates.Contains("unused") && result.Unused.Any()) failed = true;
                if (gates.Contains("missing-references") && result.MissingReferences.Count > 0) failed = true;
                if (gates.Contains("orphan-meta") && result.OrphanMetaFiles.Count > 0) failed = true;

                EditorApplication.Exit(failed ? ExitFindings : ExitOk);
            }
            catch (Exception e)
            {
                Debug.LogError("[SafeSweep] Audit failed: " + e);
                EditorApplication.Exit(3);
            }
        }

        /// <summary>Reads "-name value" from the Unity command line.</summary>
        private static string ReadArgument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            }
            return null;
        }
    }
}
