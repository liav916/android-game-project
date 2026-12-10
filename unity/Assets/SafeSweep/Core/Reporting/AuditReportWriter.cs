using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using SafeSweep.Core.Model;

namespace SafeSweep.Core.Reporting
{
    /// <summary>Renders an audit as JSON (for CI) or Markdown (for humans).</summary>
    public static class AuditReportWriter
    {
        public static string HumanSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            string[] units = { "KB", "MB", "GB", "TB" };
            double value = bytes / 1024.0;
            int unit = 0;
            while (value >= 1024 && unit < units.Length - 1) { value /= 1024.0; unit++; }
            return value.ToString(value < 10 ? "0.0" : "0", CultureInfo.InvariantCulture) + " " + units[unit];
        }

        // ---- JSON -------------------------------------------------------------

        public static string ToJson(AuditResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            var sb = new StringBuilder();

            sb.Append("{\n");
            sb.Append("  \"tool\": ").Append(Json.Quote(SafeSweepVersion.ProductName)).Append(",\n");
            sb.Append("  \"toolVersion\": ").Append(Json.Quote(SafeSweepVersion.Version)).Append(",\n");
            sb.Append("  \"confidence\": ").Append(Json.Quote(result.Confidence.ToString())).Append(",\n");
            sb.Append("  \"canQuarantine\": ").Append(result.CanQuarantine ? "true" : "false").Append(",\n");

            sb.Append("  \"summary\": {\n");
            sb.Append("    \"totalAssets\": ").Append(Json.Number(result.Assets.Count)).Append(",\n");
            sb.Append("    \"used\": ").Append(Json.Number(result.Used.Count())).Append(",\n");
            sb.Append("    \"unused\": ").Append(Json.Number(result.Unused.Count())).Append(",\n");
            sb.Append("    \"uncertain\": ").Append(Json.Number(result.Uncertain.Count())).Append(",\n");
            sb.Append("    \"missingReferences\": ").Append(Json.Number(result.MissingReferences.Count)).Append(",\n");
            sb.Append("    \"orphanMetaFiles\": ").Append(Json.Number(result.OrphanMetaFiles.Count)).Append(",\n");
            sb.Append("    \"reclaimableBytes\": ").Append(Json.Number(result.ReclaimableBytes)).Append("\n");
            sb.Append("  },\n");

            AppendStringArray(sb, "warnings", result.Warnings, 1);
            sb.Append(",\n");

            sb.Append("  \"unused\": [\n");
            AppendRecords(sb, result.Unused.OrderByDescending(a => a.SizeBytes).ToList(), false);
            sb.Append("  ],\n");

            sb.Append("  \"uncertain\": [\n");
            AppendRecords(sb, result.Uncertain.OrderBy(a => a.Path).ToList(), true);
            sb.Append("  ],\n");

            sb.Append("  \"missingReferences\": [\n");
            for (int i = 0; i < result.MissingReferences.Count; i++)
            {
                MissingReference m = result.MissingReferences[i];
                sb.Append("    {\"from\": ").Append(Json.Quote(m.FromPath));
                sb.Append(", \"missingGuid\": ").Append(Json.Quote(m.MissingGuid)).Append('}');
                if (i < result.MissingReferences.Count - 1) sb.Append(',');
                sb.Append('\n');
            }
            sb.Append("  ],\n");

            AppendStringArray(sb, "orphanMetaFiles", result.OrphanMetaFiles, 1);
            sb.Append("\n}\n");

            return sb.ToString();
        }

        private static void AppendRecords(StringBuilder sb, List<AssetRecord> records, bool includeDoubts)
        {
            for (int i = 0; i < records.Count; i++)
            {
                AssetRecord r = records[i];
                sb.Append("    {\"path\": ").Append(Json.Quote(r.Path));
                sb.Append(", \"guid\": ").Append(Json.Quote(r.Guid));
                sb.Append(", \"sizeBytes\": ").Append(Json.Number(r.SizeBytes));
                if (includeDoubts)
                {
                    sb.Append(", \"reasons\": [");
                    for (int d = 0; d < r.DoubtDetails.Count; d++)
                    {
                        if (d > 0) sb.Append(", ");
                        sb.Append(Json.Quote(r.DoubtDetails[d]));
                    }
                    sb.Append(']');
                }
                sb.Append('}');
                if (i < records.Count - 1) sb.Append(',');
                sb.Append('\n');
            }
        }

        private static void AppendStringArray(StringBuilder sb, string name, List<string> values, int indentLevel)
        {
            string indent = new string(' ', indentLevel * 2);
            sb.Append(indent).Append(Json.Quote(name)).Append(": [");
            for (int i = 0; i < values.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(Json.Quote(values[i]));
            }
            sb.Append(']');
        }

        // ---- Markdown ---------------------------------------------------------

        public static string ToMarkdown(AuditResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            var sb = new StringBuilder();

            sb.AppendLine("# " + SafeSweepVersion.ProductName + " audit");
            sb.AppendLine();

            if (result.Confidence == AuditConfidence.Degraded)
            {
                sb.AppendLine("> **Confidence: DEGRADED.** Nothing can be shown to be unused, so no asset is");
                sb.AppendLine("> offered for quarantine. See the warnings below.");
                sb.AppendLine();
            }

            sb.AppendLine("| | Count |");
            sb.AppendLine("|---|---|");
            sb.AppendLine("| Total assets | " + result.Assets.Count + " |");
            sb.AppendLine("| Used (proven reachable) | " + result.Used.Count() + " |");
            sb.AppendLine("| Unused (safe to quarantine) | " + result.Unused.Count() + " |");
            sb.AppendLine("| Uncertain (needs a human) | " + result.Uncertain.Count() + " |");
            sb.AppendLine("| Broken references | " + result.MissingReferences.Count + " |");
            sb.AppendLine("| Orphaned .meta files | " + result.OrphanMetaFiles.Count + " |");
            sb.AppendLine("| Reclaimable | " + HumanSize(result.ReclaimableBytes) + " |");
            sb.AppendLine();

            if (result.Warnings.Count > 0)
            {
                sb.AppendLine("## Warnings");
                sb.AppendLine();
                foreach (string w in result.Warnings) sb.AppendLine("- " + w);
                sb.AppendLine();
            }

            if (result.Unused.Any())
            {
                sb.AppendLine("## Unused");
                sb.AppendLine();
                sb.AppendLine("Not reachable from any root, and no rule raised a doubt.");
                sb.AppendLine();
                sb.AppendLine("| Asset | Size |");
                sb.AppendLine("|---|---|");
                foreach (AssetRecord r in result.Unused.OrderByDescending(a => a.SizeBytes))
                {
                    sb.AppendLine("| `" + r.Path + "` | " + HumanSize(r.SizeBytes) + " |");
                }
                sb.AppendLine();
            }

            if (result.Uncertain.Any())
            {
                sb.AppendLine("## Uncertain — never removed automatically");
                sb.AppendLine();
                foreach (AssetRecord r in result.Uncertain.OrderBy(a => a.Path))
                {
                    sb.AppendLine("- `" + r.Path + "`");
                    foreach (string detail in r.DoubtDetails) sb.AppendLine("  - " + detail);
                }
                sb.AppendLine();
            }

            if (result.MissingReferences.Count > 0)
            {
                sb.AppendLine("## Broken references");
                sb.AppendLine();
                foreach (MissingReference m in result.MissingReferences)
                {
                    sb.AppendLine("- `" + m.FromPath + "` points at missing GUID `" + m.MissingGuid + "`");
                }
                sb.AppendLine();
            }

            if (result.OrphanMetaFiles.Count > 0)
            {
                sb.AppendLine("## Orphaned .meta files");
                sb.AppendLine();
                foreach (string m in result.OrphanMetaFiles) sb.AppendLine("- `" + m + "`");
                sb.AppendLine();
            }

            return sb.ToString();
        }

        /// <summary>Renders the proof that one asset is kept. The "explain why" view.</summary>
        public static string ExplainUsage(AssetRecord record)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));

            if (record.Verdict != Verdict.Used)
            {
                var sb = new StringBuilder();
                sb.AppendLine(record.Path + ": " + record.Verdict);
                foreach (string d in record.DoubtDetails) sb.AppendLine("  - " + d);
                return sb.ToString();
            }

            var text = new StringBuilder();
            text.AppendLine(record.Path + " is kept because:");
            if (record.IsRoot)
            {
                text.AppendLine("  It is a root: " + Describe(record.RootKind));
            }
            for (int i = 0; i < record.ProofChain.Count; i++)
            {
                text.AppendLine(new string(' ', (i + 1) * 2) + (i == 0 ? "" : "-> ") + record.ProofChain[i]);
            }
            return text.ToString();
        }

        public static string Describe(RootKind kind)
        {
            switch (kind)
            {
                case RootKind.BuildSettingsScene: return "it is a scene enabled in Build Settings";
                case RootKind.ResourcesFolder: return "it is in a Resources folder, so it ships and can be loaded by name";
                case RootKind.StreamingAssets: return "it is in StreamingAssets, so it is copied into the build verbatim";
                case RootKind.EditorDefaultResources: return "it is in a folder Unity loads by name";
                case RootKind.AssetBundleLabelled: return "it is assigned to an AssetBundle";
                case RootKind.ProjectSettings: return "it is referenced from Project Settings (render pipeline, quality, input, icons)";
                case RootKind.Addressables: return "it is part of the Addressables configuration";
                case RootKind.SourceCode: return "it is C# source, which code can reference without any serialized link";
                case RootKind.BuildConfiguration: return "it configures compilation or the build";
                case RootKind.NativePlugin: return "it is a plug-in bound implicitly by the player";
                case RootKind.Unparseable: return "it could not be parsed, so it is assumed used";
                case RootKind.UserProtected: return "your ignore rules protect it";
                default: return "it is referenced by something that is used";
            }
        }
    }
}
