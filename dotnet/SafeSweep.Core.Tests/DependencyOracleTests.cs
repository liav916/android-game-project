using System.Collections.Generic;
using System.Linq;
using SafeSweep.Core.Abstractions;
using SafeSweep.Core.Analysis;
using SafeSweep.Core.Model;
using Xunit;

namespace SafeSweep.Core.Tests
{
    /// <summary>
    /// The Unity Editor supplies references from AssetDatabase, which sees inside
    /// binary assets that text scanning cannot read. These tests pin the contract the
    /// Editor adapter relies on.
    /// </summary>
    public sealed class DependencyOracleTests
    {
        private sealed class FakeOracle : IDependencyOracle
        {
            private readonly Dictionary<string, string[]> _map;

            public FakeOracle(bool authoritative, Dictionary<string, string[]> map)
            {
                IsAuthoritative = authoritative;
                _map = map;
            }

            public bool IsAuthoritative { get; }

            public IEnumerable<string> GetReferencedGuids(string assetPath)
            {
                return _map.TryGetValue(assetPath, out string[] refs) ? refs : null;
            }
        }

        [Fact]
        public void Oracle_edges_keep_an_asset_alive_that_text_scanning_would_miss()
        {
            string hidden = FakeProject.Guid("hidden-texture");

            var p = new FakeProject()
                .AddBinarySerializedPrefab("Assets/Prefabs/Binary.prefab")
                .AddBinaryAsset("Assets/Art/HiddenlyUsed.png", hidden)
                .WithBuildScene("Assets/Scenes/Main.unity")
                .AddScene("Assets/Scenes/Main.unity", null, FakeProject.Guid("Assets/Prefabs/Binary.prefab"))
                .Build();

            var options = new AuditOptions
            {
                // AssetDatabase can read the binary prefab and reports its reference.
                DependencyOracle = new FakeOracle(true, new Dictionary<string, string[]>
                {
                    { "Assets/Prefabs/Binary.prefab", new[] { hidden } }
                })
            };

            AuditResult r = ProjectAuditor.Audit(p.Fs, options);
            AssetRecord hiddenRecord = r.Assets.Single(a => a.Path == "Assets/Art/HiddenlyUsed.png");

            Assert.Equal(Verdict.Used, hiddenRecord.Verdict);
            Assert.Equal(AuditConfidence.High, r.Confidence);
        }

        [Fact]
        public void Authoritative_oracle_removes_the_binary_serialization_penalty()
        {
            var p = new FakeProject()
                .AddScene("Assets/Scenes/Main.unity")
                .WithBuildScene("Assets/Scenes/Main.unity")
                .AddBinaryAsset("Assets/Art/Dead.png")
                .WithSerializationMode(1) // Force Binary
                .Build();

            var options = new AuditOptions
            {
                DependencyOracle = new FakeOracle(true, new Dictionary<string, string[]>())
            };

            AuditResult r = ProjectAuditor.Audit(p.Fs, options);

            Assert.Equal(AuditConfidence.High, r.Confidence);
            Assert.True(r.CanQuarantine);
            Assert.Contains(r.Unused, a => a.Path == "Assets/Art/Dead.png");
        }

        [Fact]
        public void Non_authoritative_oracle_does_not_remove_the_penalty()
        {
            var p = new FakeProject()
                .AddBinaryAsset("Assets/Art/Dead.png")
                .WithSerializationMode(1)
                .Build();

            var options = new AuditOptions
            {
                DependencyOracle = new FakeOracle(false, new Dictionary<string, string[]>())
            };

            AuditResult r = ProjectAuditor.Audit(p.Fs, options);

            Assert.Equal(AuditConfidence.Degraded, r.Confidence);
            Assert.False(r.CanQuarantine);
        }

        [Fact]
        public void Oracle_guids_are_normalised_so_casing_cannot_break_matching()
        {
            string target = FakeProject.Guid("target");

            var p = new FakeProject()
                .AddScene("Assets/Scenes/Main.unity")
                .WithBuildScene("Assets/Scenes/Main.unity")
                .AddBinaryAsset("Assets/Art/Target.png", target)
                .Build();

            var options = new AuditOptions
            {
                DependencyOracle = new FakeOracle(true, new Dictionary<string, string[]>
                {
                    { "Assets/Scenes/Main.unity", new[] { target.ToUpperInvariant() } }
                })
            };

            AuditResult r = ProjectAuditor.Audit(p.Fs, options);

            Assert.Equal(Verdict.Used, r.Assets.Single(a => a.Path == "Assets/Art/Target.png").Verdict);
        }
    }
}
