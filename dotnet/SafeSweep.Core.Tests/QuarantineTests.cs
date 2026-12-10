using System;
using System.Collections.Generic;
using System.Linq;
using SafeSweep.Core.Analysis;
using SafeSweep.Core.Model;
using SafeSweep.Core.Quarantine;
using Xunit;

namespace SafeSweep.Core.Tests
{
    /// <summary>
    /// The safety contract around moving files. A reviewer of a competing tool wrote:
    /// "they opened the backup, their main scene was gone". These tests exist so that
    /// cannot happen here.
    /// </summary>
    public sealed class QuarantineTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 10, 15, 30, 0, DateTimeKind.Utc);

        /// <summary>A project with one real scene and one genuinely dead texture.</summary>
        private static FakeProject ProjectWithOneDeadAsset()
        {
            return new FakeProject()
                .AddScene("Assets/Scenes/Main.unity")
                .WithBuildScene("Assets/Scenes/Main.unity")
                .AddBinaryAsset("Assets/Art/Dead.png")
                .Build();
        }

        [Fact]
        public void Plan_targets_only_unused_assets_and_brings_the_meta_along()
        {
            FakeProject p = ProjectWithOneDeadAsset();
            AuditResult audit = ProjectAuditor.Audit(p.Fs, new AuditOptions());

            QuarantinePlan plan = QuarantineService.Plan(p.Fs, audit, new AuditOptions(), Now);

            Assert.True(plan.IsExecutable);
            Assert.Equal(1, plan.AssetCount);
            Assert.Equal(2, plan.Moves.Count); // asset + .meta
            Assert.Contains(plan.Moves, m => m.From == "Assets/Art/Dead.png" && !m.IsMetaCompanion);
            Assert.Contains(plan.Moves, m => m.From == "Assets/Art/Dead.png.meta" && m.IsMetaCompanion);
            Assert.DoesNotContain(plan.Moves, m => m.From.Contains("Main.unity"));
        }

        [Fact]
        public void Quarantine_root_is_outside_the_assets_folder()
        {
            FakeProject p = ProjectWithOneDeadAsset();
            AuditResult audit = ProjectAuditor.Audit(p.Fs, new AuditOptions());

            QuarantinePlan plan = QuarantineService.Plan(p.Fs, audit, new AuditOptions(), Now);

            // Moving within Assets would leave the asset in the project and change nothing.
            Assert.StartsWith("SafeSweep_Quarantine/", plan.QuarantineRoot);
            Assert.All(plan.Moves, m => Assert.False(m.To.StartsWith("Assets/", StringComparison.Ordinal)));
        }

        [Fact]
        public void Plan_refuses_entirely_when_confidence_is_degraded()
        {
            var p = new FakeProject()
                .AddBinaryAsset("Assets/Art/Dead.png")
                .WithSerializationMode(1) // Force Binary
                .Build();

            AuditResult audit = ProjectAuditor.Audit(p.Fs, new AuditOptions());
            QuarantinePlan plan = QuarantineService.Plan(p.Fs, audit, new AuditOptions(), Now);

            Assert.False(plan.IsExecutable);
            Assert.Empty(plan.Moves);
            Assert.NotEmpty(plan.Refusals);
        }

        [Fact]
        public void Execute_moves_files_and_deletes_nothing()
        {
            FakeProject p = ProjectWithOneDeadAsset();
            int before = p.Fs.FileCount;

            AuditResult audit = ProjectAuditor.Audit(p.Fs, new AuditOptions());
            QuarantinePlan plan = QuarantineService.Plan(p.Fs, audit, new AuditOptions(), Now);
            QuarantineService.QuarantineOutcome outcome = QuarantineService.Execute(p.Fs, plan, Now);

            Assert.True(outcome.Succeeded, string.Join("; ", outcome.Problems));

            // The asset left Assets...
            Assert.False(p.Fs.FileExists("Assets/Art/Dead.png"));
            Assert.False(p.Fs.FileExists("Assets/Art/Dead.png.meta"));

            // ...but still exists on disk, plus a manifest. Nothing was destroyed.
            Assert.True(p.Fs.FileExists(plan.QuarantineRoot + "/Assets/Art/Dead.png"));
            Assert.True(p.Fs.FileExists(plan.QuarantineRoot + "/Assets/Art/Dead.png.meta"));
            Assert.True(p.Fs.FileExists(outcome.ManifestPath));
            Assert.Equal(before + 1, p.Fs.FileCount); // +1 manifest, zero deletions
        }

        [Fact]
        public void Manifest_round_trips_and_records_hashes()
        {
            FakeProject p = ProjectWithOneDeadAsset();
            AuditResult audit = ProjectAuditor.Audit(p.Fs, new AuditOptions());
            QuarantinePlan plan = QuarantineService.Plan(p.Fs, audit, new AuditOptions(), Now);
            QuarantineService.QuarantineOutcome outcome = QuarantineService.Execute(p.Fs, plan, Now);

            List<QuarantineEntry> entries = QuarantineService.ReadManifest(p.Fs.ReadAllText(outcome.ManifestPath));

            Assert.Equal(2, entries.Count);
            QuarantineEntry asset = entries.Single(e => e.OriginalPath == "Assets/Art/Dead.png");
            Assert.Equal(64, asset.Sha256.Length);
            Assert.False(string.IsNullOrEmpty(asset.Guid));
        }

        // The central promise: a full round trip must leave the project exactly as it was.
        [Fact]
        public void Quarantine_then_restore_returns_the_project_to_its_original_state()
        {
            FakeProject p = ProjectWithOneDeadAsset();

            byte[] originalBytes = p.Fs.ReadAllBytes("Assets/Art/Dead.png");
            string originalMeta = p.Fs.ReadAllText("Assets/Art/Dead.png.meta");
            AuditResult before = ProjectAuditor.Audit(p.Fs, new AuditOptions());

            QuarantinePlan plan = QuarantineService.Plan(p.Fs, before, new AuditOptions(), Now);
            QuarantineService.QuarantineOutcome quarantined = QuarantineService.Execute(p.Fs, plan, Now);
            Assert.True(quarantined.Succeeded);

            QuarantineService.RestoreOutcome restored = QuarantineService.Restore(p.Fs, quarantined.ManifestPath);

            Assert.True(restored.Succeeded, string.Join("; ", restored.Problems));
            Assert.Equal(2, restored.Restored.Count);

            // Byte-identical, and the .meta is back, so the GUID is unchanged.
            Assert.Equal(originalBytes, p.Fs.ReadAllBytes("Assets/Art/Dead.png"));
            Assert.Equal(originalMeta, p.Fs.ReadAllText("Assets/Art/Dead.png.meta"));

            // And a fresh audit agrees with the original, verdict for verdict.
            AuditResult after = ProjectAuditor.Audit(p.Fs, new AuditOptions());
            Assert.Equal(
                before.Assets.OrderBy(a => a.Path).Select(a => a.Path + "=" + a.Verdict).ToArray(),
                after.Assets.OrderBy(a => a.Path).Select(a => a.Path + "=" + a.Verdict).ToArray());
        }

        [Fact]
        public void Restore_moves_nothing_when_a_destination_is_occupied()
        {
            FakeProject p = ProjectWithOneDeadAsset();
            AuditResult audit = ProjectAuditor.Audit(p.Fs, new AuditOptions());
            QuarantinePlan plan = QuarantineService.Plan(p.Fs, audit, new AuditOptions(), Now);
            QuarantineService.QuarantineOutcome q = QuarantineService.Execute(p.Fs, plan, Now);

            // The user recreated an asset at the old path.
            p.Fs.AddFile("Assets/Art/Dead.png", "a different file the user made");

            QuarantineService.RestoreOutcome restored = QuarantineService.Restore(p.Fs, q.ManifestPath);

            Assert.False(restored.Succeeded);
            Assert.Empty(restored.Restored);
            Assert.Contains(restored.Problems, msg => msg.Contains("already exists"));
            // Their file is untouched and the quarantined copy is still safe.
            Assert.Equal("a different file the user made", p.Fs.ReadAllText("Assets/Art/Dead.png"));
            Assert.True(p.Fs.FileExists(plan.QuarantineRoot + "/Assets/Art/Dead.png"));
        }

        [Fact]
        public void Restore_moves_nothing_when_content_changed_under_us()
        {
            FakeProject p = ProjectWithOneDeadAsset();
            AuditResult audit = ProjectAuditor.Audit(p.Fs, new AuditOptions());
            QuarantinePlan plan = QuarantineService.Plan(p.Fs, audit, new AuditOptions(), Now);
            QuarantineService.QuarantineOutcome q = QuarantineService.Execute(p.Fs, plan, Now);

            p.Fs.Corrupt(plan.QuarantineRoot + "/Assets/Art/Dead.png");

            QuarantineService.RestoreOutcome restored = QuarantineService.Restore(p.Fs, q.ManifestPath);

            Assert.False(restored.Succeeded);
            Assert.Empty(restored.Restored);
            Assert.Contains(restored.Problems, msg => msg.Contains("changed since it was quarantined"));
            // Critically, the untouched sibling was NOT half-restored.
            Assert.False(p.Fs.FileExists("Assets/Art/Dead.png.meta"));
        }

        [Fact]
        public void Restore_reports_clearly_when_a_quarantined_file_went_missing()
        {
            FakeProject p = ProjectWithOneDeadAsset();
            AuditResult audit = ProjectAuditor.Audit(p.Fs, new AuditOptions());
            QuarantinePlan plan = QuarantineService.Plan(p.Fs, audit, new AuditOptions(), Now);
            QuarantineService.QuarantineOutcome q = QuarantineService.Execute(p.Fs, plan, Now);

            // Simulate the user having emptied part of the quarantine folder by hand.
            var fresh = new InMemoryFileSystem();
            foreach (KeyValuePair<string, byte[]> kv in p.Fs.Files)
            {
                if (kv.Key.EndsWith("/Assets/Art/Dead.png", StringComparison.Ordinal)) continue;
                fresh.AddFile(kv.Key, kv.Value);
            }

            QuarantineService.RestoreOutcome restored = QuarantineService.Restore(fresh, q.ManifestPath);

            Assert.False(restored.Succeeded);
            Assert.Empty(restored.Restored);
            Assert.Contains(restored.Problems, msg => msg.Contains("missing"));
        }

        [Fact]
        public void Execute_refuses_when_the_destination_already_exists()
        {
            FakeProject p = ProjectWithOneDeadAsset();
            AuditResult audit = ProjectAuditor.Audit(p.Fs, new AuditOptions());
            QuarantinePlan plan = QuarantineService.Plan(p.Fs, audit, new AuditOptions(), Now);

            p.Fs.AddFile(plan.QuarantineRoot + "/Assets/Art/Dead.png", "pre-existing");

            QuarantineService.QuarantineOutcome outcome = QuarantineService.Execute(p.Fs, plan, Now);

            Assert.False(outcome.Succeeded);
            Assert.True(p.Fs.FileExists("Assets/Art/Dead.png")); // untouched
        }

        [Fact]
        public void Reading_a_manifest_from_a_newer_format_is_refused()
        {
            string json = "{ \"formatVersion\": 999, \"entries\": [] }";
            Assert.Throws<FormatException>(() => QuarantineService.ReadManifest(json));
        }
    }

    public sealed class JsonTests
    {
        [Fact]
        public void Round_trips_strings_needing_escapes()
        {
            string awkward = "Assets/Art/\"quoted\"\\back\\slash\n\ttab/éclair.png";
            string json = "{\"p\": " + SafeSweep.Core.Reporting.Json.Quote(awkward) + "}";

            var parsed = (Dictionary<string, object>)SafeSweep.Core.Reporting.Json.Parse(json);

            Assert.Equal(awkward, SafeSweep.Core.Reporting.Json.GetString(parsed, "p"));
        }

        [Fact]
        public void Parses_nested_structures()
        {
            var parsed = (Dictionary<string, object>)SafeSweep.Core.Reporting.Json.Parse(
                "{\"a\": [1, 2, {\"b\": true, \"c\": null}], \"d\": -3.5e2}");

            List<object> a = SafeSweep.Core.Reporting.Json.GetArray(parsed, "a");
            Assert.Equal(3, a.Count);
            var inner = (Dictionary<string, object>)a[2];
            Assert.True((bool)inner["b"]);
            Assert.Null(inner["c"]);
            Assert.Equal(-350d, (double)parsed["d"]);
        }

        [Theory]
        [InlineData("{")]
        [InlineData("{\"a\" 1}")]
        [InlineData("{\"a\": }")]
        [InlineData("[1,]")]
        [InlineData("\"unterminated")]
        [InlineData("{} trailing")]
        public void Rejects_malformed_json(string bad)
        {
            Assert.ThrowsAny<Exception>(() => SafeSweep.Core.Reporting.Json.Parse(bad));
        }
    }
}
