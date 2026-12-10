using System.Collections.Generic;
using System.Linq;

namespace SafeSweep.Core.Model
{
    /// <summary>The outcome of a project audit.</summary>
    public sealed class AuditResult
    {
        public AuditResult()
        {
            Assets = new List<AssetRecord>();
            Warnings = new List<string>();
            MissingReferences = new List<MissingReference>();
            OrphanMetaFiles = new List<string>();
            Confidence = AuditConfidence.High;
        }

        public List<AssetRecord> Assets { get; private set; }

        /// <summary>Operator-facing warnings. Any warning that undermines the audit also sets <see cref="Confidence"/>.</summary>
        public List<string> Warnings { get; private set; }

        /// <summary>References to GUIDs that no asset in the project provides (broken links).</summary>
        public List<MissingReference> MissingReferences { get; private set; }

        /// <summary>.meta files whose asset no longer exists. Always safe to remove.</summary>
        public List<string> OrphanMetaFiles { get; private set; }

        public AuditConfidence Confidence { get; set; }

        public IEnumerable<AssetRecord> Used { get { return Assets.Where(a => a.Verdict == Verdict.Used); } }
        public IEnumerable<AssetRecord> Unused { get { return Assets.Where(a => a.Verdict == Verdict.Unused); } }
        public IEnumerable<AssetRecord> Uncertain { get { return Assets.Where(a => a.Verdict == Verdict.Uncertain); } }

        public long ReclaimableBytes { get { return Unused.Sum(a => a.SizeBytes); } }

        /// <summary>True when SafeSweep is willing to move files.</summary>
        public bool CanQuarantine { get { return Confidence == AuditConfidence.High; } }
    }

    /// <summary>A reference to a GUID that is not present anywhere in the project.</summary>
    public sealed class MissingReference
    {
        public MissingReference(string fromPath, string missingGuid)
        {
            FromPath = fromPath;
            MissingGuid = missingGuid;
        }

        /// <summary>The asset that holds the dangling reference.</summary>
        public string FromPath { get; private set; }

        /// <summary>The GUID it points at, which no asset provides.</summary>
        public string MissingGuid { get; private set; }

        public override string ToString() { return FromPath + " -> " + MissingGuid; }
    }
}
