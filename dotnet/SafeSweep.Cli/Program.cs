using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SafeSweep.Core;
using SafeSweep.Core.Abstractions;
using SafeSweep.Core.Analysis;
using SafeSweep.Core.Model;
using SafeSweep.Core.Quarantine;
using SafeSweep.Core.Reporting;

namespace SafeSweep.Cli
{
    /// <summary>
    /// Command line front end. Runs the same engine the Unity window runs, but
    /// without Unity, so an audit can gate a pull request on a build agent that has
    /// no Unity licence installed.
    /// </summary>
    public static class Program
    {
        private const int ExitOk = 0;
        private const int ExitFindings = 1;
        private const int ExitDegraded = 2;
        private const int ExitUsage = 3;

        public static int Main(string[] args)
        {
            try
            {
                return Run(args);
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("safesweep: " + e.Message);
                return ExitUsage;
            }
        }

        private static int Run(string[] args)
        {
            if (args.Length == 0 || args[0] == "-h" || args[0] == "--help" || args[0] == "help")
            {
                PrintUsage();
                return args.Length == 0 ? ExitUsage : ExitOk;
            }

            string command = args[0];
            var rest = args.Skip(1).ToArray();

            switch (command)
            {
                case "audit": return Audit(rest);
                case "explain": return Explain(rest);
                case "quarantine": return Quarantine(rest);
                case "restore": return Restore(rest);
                case "version":
                    Console.WriteLine(SafeSweepVersion.ProductName + " " + SafeSweepVersion.Version);
                    return ExitOk;
                default:
                    Console.Error.WriteLine("Unknown command '" + command + "'.");
                    PrintUsage();
                    return ExitUsage;
            }
        }

        private static void PrintUsage()
        {
            Console.WriteLine(SafeSweepVersion.ProductName + " " + SafeSweepVersion.Version +
                              " - safe unused-asset auditing for Unity projects");
            Console.WriteLine();
            Console.WriteLine("Usage:");
            Console.WriteLine("  safesweep audit <project> [options]      Audit and report. Never modifies the project.");
            Console.WriteLine("  safesweep explain <project> <asset>      Show why one asset is kept or flagged.");
            Console.WriteLine("  safesweep quarantine <project> [--yes]   Move unused assets out of the project.");
            Console.WriteLine("  safesweep restore <project> <manifest>   Put a quarantine back, all or nothing.");
            Console.WriteLine("  safesweep version");
            Console.WriteLine();
            Console.WriteLine("Audit options:");
            Console.WriteLine("  --json <file>        Write the machine-readable report.");
            Console.WriteLine("  --markdown <file>    Write the human-readable report.");
            Console.WriteLine("  --protect <glob>     Pin paths as used. Repeatable.");
            Console.WriteLine("  --fail-on <list>     Comma-separated gate: unused, missing-references, orphan-meta, none.");
            Console.WriteLine("                       Default: none (report only).");
            Console.WriteLine("  --quiet              Only print the summary line.");
            Console.WriteLine();
            Console.WriteLine("Exit codes: 0 clean, 1 gated findings, 2 degraded confidence, 3 usage error.");
        }

        private static string RequireProject(string[] args, out int consumed)
        {
            if (args.Length == 0) throw new ArgumentException("A project path is required.");
            string path = args[0];
            if (!Directory.Exists(path)) throw new ArgumentException("No such directory: " + path);
            if (!Directory.Exists(Path.Combine(path, "Assets")))
            {
                throw new ArgumentException("'" + path + "' does not look like a Unity project (no Assets folder).");
            }
            consumed = 1;
            return path;
        }

        private static int Audit(string[] args)
        {
            int consumed;
            string project = RequireProject(args, out consumed);

            string jsonOut = null, markdownOut = null, failOn = "none";
            bool quiet = false;
            var options = new AuditOptions();

            for (int i = consumed; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--json": jsonOut = Next(args, ref i); break;
                    case "--markdown": markdownOut = Next(args, ref i); break;
                    case "--protect": options.ProtectedGlobs.Add(Next(args, ref i)); break;
                    case "--fail-on": failOn = Next(args, ref i); break;
                    case "--quiet": quiet = true; break;
                    default: throw new ArgumentException("Unknown option '" + args[i] + "'.");
                }
            }

            var fs = new PhysicalFileSystem(project);
            AuditResult result = ProjectAuditor.Audit(fs, options);

            if (jsonOut != null) File.WriteAllText(jsonOut, AuditReportWriter.ToJson(result));
            if (markdownOut != null) File.WriteAllText(markdownOut, AuditReportWriter.ToMarkdown(result));

            if (!quiet)
            {
                foreach (string w in result.Warnings) Console.WriteLine("warning: " + w);
                if (result.Warnings.Count > 0) Console.WriteLine();
            }

            Console.WriteLine(string.Format(
                "{0} assets: {1} used, {2} unused ({3} reclaimable), {4} uncertain, {5} broken references, {6} orphan .meta. Confidence: {7}.",
                result.Assets.Count,
                result.Used.Count(),
                result.Unused.Count(),
                AuditReportWriter.HumanSize(result.ReclaimableBytes),
                result.Uncertain.Count(),
                result.MissingReferences.Count,
                result.OrphanMetaFiles.Count,
                result.Confidence));

            if (!quiet && result.Unused.Any())
            {
                Console.WriteLine();
                Console.WriteLine("Unused:");
                foreach (AssetRecord r in result.Unused.OrderByDescending(a => a.SizeBytes).Take(50))
                {
                    Console.WriteLine("  " + r.Path + "  (" + AuditReportWriter.HumanSize(r.SizeBytes) + ")");
                }
                int extra = result.Unused.Count() - 50;
                if (extra > 0) Console.WriteLine("  ... and " + extra + " more");
            }

            if (result.Confidence == AuditConfidence.Degraded) return ExitDegraded;

            var gates = new HashSet<string>((failOn ?? "none").Split(',').Select(s => s.Trim().ToLowerInvariant()));
            bool failed = false;
            if (gates.Contains("unused") && result.Unused.Any()) failed = true;
            if (gates.Contains("missing-references") && result.MissingReferences.Count > 0) failed = true;
            if (gates.Contains("orphan-meta") && result.OrphanMetaFiles.Count > 0) failed = true;

            return failed ? ExitFindings : ExitOk;
        }

        private static int Explain(string[] args)
        {
            int consumed;
            string project = RequireProject(args, out consumed);
            if (args.Length <= consumed) throw new ArgumentException("An asset path is required.");
            string assetPath = args[consumed].Replace('\\', '/');

            var fs = new PhysicalFileSystem(project);
            AuditResult result = ProjectAuditor.Audit(fs, new AuditOptions());

            AssetRecord record = result.Assets.FirstOrDefault(a =>
                string.Equals(a.Path, assetPath, StringComparison.OrdinalIgnoreCase));

            if (record == null)
            {
                Console.Error.WriteLine("No such asset in the project: " + assetPath);
                return ExitUsage;
            }

            Console.Write(AuditReportWriter.ExplainUsage(record));
            return ExitOk;
        }

        private static int Quarantine(string[] args)
        {
            int consumed;
            string project = RequireProject(args, out consumed);
            bool confirmed = args.Skip(consumed).Any(a => a == "--yes");

            var fs = new PhysicalFileSystem(project);
            var options = new AuditOptions();
            AuditResult result = ProjectAuditor.Audit(fs, options);
            QuarantinePlan plan = QuarantineService.Plan(fs, result, options, DateTime.UtcNow);

            if (plan.Refusals.Count > 0)
            {
                foreach (string r in plan.Refusals) Console.Error.WriteLine("refused: " + r);
                return ExitDegraded;
            }
            if (plan.Moves.Count == 0)
            {
                Console.WriteLine("Nothing to quarantine.");
                return ExitOk;
            }

            Console.WriteLine("Plan: move " + plan.AssetCount + " asset(s) (" +
                              AuditReportWriter.HumanSize(plan.TotalBytes) + ") to " + plan.QuarantineRoot);
            foreach (PlannedMove m in plan.Moves.Where(m => !m.IsMetaCompanion))
            {
                Console.WriteLine("  " + m.From);
            }

            if (!confirmed)
            {
                Console.WriteLine();
                Console.WriteLine("Nothing was moved. Re-run with --yes to apply.");
                return ExitOk;
            }

            QuarantineService.QuarantineOutcome outcome = QuarantineService.Execute(fs, plan, DateTime.UtcNow);
            foreach (string p in outcome.Problems) Console.Error.WriteLine("problem: " + p);
            if (!outcome.Succeeded) return ExitUsage;

            Console.WriteLine("Moved " + outcome.Entries.Count + " file(s). Manifest: " + outcome.ManifestPath);
            Console.WriteLine("Restore at any time with: safesweep restore " + project + " " + outcome.ManifestPath);
            return ExitOk;
        }

        private static int Restore(string[] args)
        {
            int consumed;
            string project = RequireProject(args, out consumed);
            if (args.Length <= consumed) throw new ArgumentException("A manifest path is required.");
            string manifest = args[consumed].Replace('\\', '/');

            var fs = new PhysicalFileSystem(project);
            QuarantineService.RestoreOutcome outcome = QuarantineService.Restore(fs, manifest);

            foreach (string p in outcome.Problems) Console.Error.WriteLine("problem: " + p);
            if (!outcome.Succeeded) return ExitUsage;

            Console.WriteLine("Restored " + outcome.Restored.Count + " file(s).");
            return ExitOk;
        }

        private static string Next(string[] args, ref int i)
        {
            if (i + 1 >= args.Length) throw new ArgumentException("Option '" + args[i] + "' needs a value.");
            i++;
            return args[i];
        }
    }
}
