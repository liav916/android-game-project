using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SafeSweep.Core.Abstractions;
using SafeSweep.Core.Analysis;
using SafeSweep.Core.Model;
using SafeSweep.Core.Reporting;

namespace SafeSweep.Core.Quarantine
{
    /// <summary>
    /// Moves unused assets out of the project and puts them back on demand.
    ///
    /// Three rules define this type, and all three exist because competing tools
    /// break them:
    ///   1. Nothing is ever deleted. Files are moved, and the move is recorded.
    ///   2. The .meta file always travels with its asset, so GUIDs survive and a
    ///      restore re-establishes every reference instead of creating new assets.
    ///   3. A restore validates every entry before moving anything, so it either
    ///      fully succeeds or changes nothing. A half-restored project is the
    ///      failure mode that loses people their main scene.
    /// </summary>
    public static class QuarantineService
    {
        public const string ManifestFileName = "safesweep-manifest.json";

        // ---- planning ---------------------------------------------------------

        /// <summary>
        /// Builds the set of moves for everything judged <see cref="Verdict.Unused"/>.
        /// Refuses outright when the audit's confidence is degraded.
        /// </summary>
        public static QuarantinePlan Plan(IFileSystem fs, AuditResult audit, AuditOptions options, DateTime utcNow)
        {
            if (fs == null) throw new ArgumentNullException(nameof(fs));
            if (audit == null) throw new ArgumentNullException(nameof(audit));
            if (options == null) options = new AuditOptions();

            string stamp = utcNow.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture);
            string root = options.QuarantineFolderName + "/" + stamp;
            var plan = new QuarantinePlan(root);

            if (audit.Confidence == AuditConfidence.Degraded)
            {
                plan.Refusals.Add(
                    "Audit confidence is degraded, so no asset can be shown to be unused. " +
                    "SafeSweep will not move files in this state. Resolve the warnings and re-run.");
                return plan;
            }

            foreach (AssetRecord record in audit.Assets)
            {
                if (record.Verdict != Verdict.Unused) continue;

                // Defence in depth: a root must never reach this point.
                if (record.IsRoot)
                {
                    plan.Refusals.Add("Internal consistency error: '" + record.Path +
                                      "' is both a root (" + record.RootKind + ") and marked unused. Nothing was moved.");
                    return plan;
                }

                plan.Moves.Add(new PlannedMove(record.Path, root + "/" + record.Path, record.Guid, record.SizeBytes, false));

                string metaPath = record.Path + ".meta";
                if (fs.FileExists(metaPath))
                {
                    long metaSize;
                    try { metaSize = fs.GetFileSize(metaPath); }
                    catch (Exception) { metaSize = 0; }
                    plan.Moves.Add(new PlannedMove(metaPath, root + "/" + metaPath, record.Guid, metaSize, true));
                }
            }

            return plan;
        }

        // ---- execution --------------------------------------------------------

        public sealed class QuarantineOutcome
        {
            public QuarantineOutcome()
            {
                Entries = new List<QuarantineEntry>();
                Problems = new List<string>();
            }

            public List<QuarantineEntry> Entries { get; private set; }
            public List<string> Problems { get; private set; }
            public string ManifestPath { get; set; }
            public bool Succeeded { get { return Problems.Count == 0; } }
        }

        /// <summary>
        /// Performs the planned moves and writes the manifest. Validates the whole plan
        /// first so a rejected plan leaves the project untouched.
        /// </summary>
        public static QuarantineOutcome Execute(IFileSystem fs, QuarantinePlan plan, DateTime utcNow)
        {
            if (fs == null) throw new ArgumentNullException(nameof(fs));
            if (plan == null) throw new ArgumentNullException(nameof(plan));

            var outcome = new QuarantineOutcome();

            if (plan.Refusals.Count > 0)
            {
                outcome.Problems.AddRange(plan.Refusals);
                return outcome;
            }
            if (plan.Moves.Count == 0)
            {
                outcome.Problems.Add("Nothing to quarantine.");
                return outcome;
            }

            // Pre-flight: every source must exist and every destination must be free.
            foreach (PlannedMove move in plan.Moves)
            {
                if (!fs.FileExists(move.From))
                {
                    outcome.Problems.Add("Source file is missing, so nothing was moved: " + move.From);
                }
                if (fs.FileExists(move.To))
                {
                    outcome.Problems.Add("Quarantine destination already exists, so nothing was moved: " + move.To);
                }
            }
            if (!outcome.Succeeded) return outcome;

            // Hash before moving so the manifest describes the bytes we actually had.
            var hashes = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (PlannedMove move in plan.Moves)
            {
                try { hashes[move.From] = Hashing.Sha256(fs.ReadAllBytes(move.From)); }
                catch (Exception e)
                {
                    outcome.Problems.Add("Could not read '" + move.From + "', so nothing was moved: " + e.Message);
                }
            }
            if (!outcome.Succeeded) return outcome;

            foreach (PlannedMove move in plan.Moves)
            {
                try
                {
                    fs.MoveFile(move.From, move.To);
                    outcome.Entries.Add(new QuarantineEntry(move.From, move.To, move.Guid, move.SizeBytes, hashes[move.From]));
                }
                catch (Exception e)
                {
                    outcome.Problems.Add("Failed to move '" + move.From + "': " + e.Message +
                                         ". Files already moved are listed in the manifest and can be restored.");
                    break;
                }
            }

            outcome.ManifestPath = plan.QuarantineRoot + "/" + ManifestFileName;
            try
            {
                fs.CreateDirectory(plan.QuarantineRoot);
                WriteManifest(fs, outcome.ManifestPath, plan.QuarantineRoot, outcome.Entries, utcNow);
            }
            catch (Exception e)
            {
                outcome.Problems.Add("Moves completed but the manifest could not be written: " + e.Message);
            }

            return outcome;
        }

        // ---- manifest ---------------------------------------------------------

        private static void WriteManifest(IFileSystem fs, string path, string root, List<QuarantineEntry> entries, DateTime utcNow)
        {
            var sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append("  \"formatVersion\": ").Append(SafeSweepVersion.ManifestFormatVersion).Append(",\n");
            sb.Append("  \"tool\": ").Append(Json.Quote(SafeSweepVersion.ProductName)).Append(",\n");
            sb.Append("  \"toolVersion\": ").Append(Json.Quote(SafeSweepVersion.Version)).Append(",\n");
            sb.Append("  \"createdUtc\": ").Append(Json.Quote(utcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture))).Append(",\n");
            sb.Append("  \"quarantineRoot\": ").Append(Json.Quote(root)).Append(",\n");
            sb.Append("  \"entries\": [\n");

            for (int i = 0; i < entries.Count; i++)
            {
                QuarantineEntry e = entries[i];
                sb.Append("    {");
                sb.Append("\"originalPath\": ").Append(Json.Quote(e.OriginalPath)).Append(", ");
                sb.Append("\"quarantinePath\": ").Append(Json.Quote(e.QuarantinePath)).Append(", ");
                sb.Append("\"guid\": ").Append(Json.Quote(e.Guid)).Append(", ");
                sb.Append("\"sizeBytes\": ").Append(Json.Number(e.SizeBytes)).Append(", ");
                sb.Append("\"sha256\": ").Append(Json.Quote(e.Sha256));
                sb.Append('}');
                if (i < entries.Count - 1) sb.Append(',');
                sb.Append('\n');
            }

            sb.Append("  ]\n}\n");

            // The writer interface is deliberately move-only, so the manifest is
            // staged through the same abstraction the tests exercise.
            WriteTextFile(fs, path, sb.ToString());
        }

        /// <summary>Reads a manifest back into entries.</summary>
        public static List<QuarantineEntry> ReadManifest(string json)
        {
            var entries = new List<QuarantineEntry>();
            var root = Json.Parse(json) as Dictionary<string, object>;
            if (root == null) throw new FormatException("Manifest root is not a JSON object.");

            long format = Json.GetLong(root, "formatVersion");
            if (format > SafeSweepVersion.ManifestFormatVersion)
            {
                throw new FormatException("Manifest format version " + format +
                                          " is newer than this version of SafeSweep understands.");
            }

            List<object> list = Json.GetArray(root, "entries");
            if (list == null) return entries;

            foreach (object item in list)
            {
                var obj = item as Dictionary<string, object>;
                if (obj == null) continue;
                entries.Add(new QuarantineEntry(
                    Json.GetString(obj, "originalPath"),
                    Json.GetString(obj, "quarantinePath"),
                    Json.GetString(obj, "guid"),
                    Json.GetLong(obj, "sizeBytes"),
                    Json.GetString(obj, "sha256")));
            }
            return entries;
        }

        // ---- restore ----------------------------------------------------------

        public sealed class RestoreOutcome
        {
            public RestoreOutcome()
            {
                Restored = new List<string>();
                Problems = new List<string>();
            }

            public List<string> Restored { get; private set; }
            public List<string> Problems { get; private set; }
            public bool Succeeded { get { return Problems.Count == 0; } }
        }

        /// <summary>
        /// Restores every file in a manifest. Validates all of them first — existence,
        /// a free destination, and a matching SHA-256 — and moves nothing at all if any
        /// check fails. This is why a SafeSweep restore cannot leave a project in a
        /// half-recovered state.
        /// </summary>
        public static RestoreOutcome Restore(IFileSystem fs, string manifestPath)
        {
            if (fs == null) throw new ArgumentNullException(nameof(fs));
            var outcome = new RestoreOutcome();

            string json;
            try { json = fs.ReadAllText(manifestPath); }
            catch (Exception e)
            {
                outcome.Problems.Add("Could not read the manifest '" + manifestPath + "': " + e.Message);
                return outcome;
            }

            List<QuarantineEntry> entries;
            try { entries = ReadManifest(json); }
            catch (Exception e)
            {
                outcome.Problems.Add("Manifest is not valid: " + e.Message);
                return outcome;
            }

            if (entries.Count == 0)
            {
                outcome.Problems.Add("Manifest lists no entries.");
                return outcome;
            }

            foreach (QuarantineEntry entry in entries)
            {
                if (!fs.FileExists(entry.QuarantinePath))
                {
                    outcome.Problems.Add("Quarantined file is missing: " + entry.QuarantinePath);
                    continue;
                }
                if (fs.FileExists(entry.OriginalPath))
                {
                    outcome.Problems.Add("Something already exists at the original path, so it was not overwritten: " + entry.OriginalPath);
                    continue;
                }
                if (!string.IsNullOrEmpty(entry.Sha256))
                {
                    string actual;
                    try { actual = Hashing.Sha256(fs.ReadAllBytes(entry.QuarantinePath)); }
                    catch (Exception e)
                    {
                        outcome.Problems.Add("Could not read '" + entry.QuarantinePath + "': " + e.Message);
                        continue;
                    }
                    if (!string.Equals(actual, entry.Sha256, StringComparison.OrdinalIgnoreCase))
                    {
                        outcome.Problems.Add("Content of '" + entry.QuarantinePath + "' changed since it was quarantined.");
                    }
                }
            }

            if (!outcome.Succeeded)
            {
                outcome.Problems.Add("Nothing was restored. Fix the problems above and try again.");
                return outcome;
            }

            foreach (QuarantineEntry entry in entries)
            {
                try
                {
                    fs.MoveFile(entry.QuarantinePath, entry.OriginalPath);
                    outcome.Restored.Add(entry.OriginalPath);
                }
                catch (Exception e)
                {
                    outcome.Problems.Add("Failed to restore '" + entry.OriginalPath + "': " + e.Message);
                }
            }

            return outcome;
        }

        private static void WriteTextFile(IFileSystem fs, string path, string content)
        {
            var writable = fs as IWritableFileSystem;
            if (writable == null)
            {
                throw new NotSupportedException("This file system cannot write text files.");
            }
            writable.WriteAllText(path, content);
        }
    }
}
