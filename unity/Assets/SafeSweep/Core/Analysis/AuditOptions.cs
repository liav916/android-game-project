using System;
using System.Collections.Generic;
using SafeSweep.Core.Abstractions;

namespace SafeSweep.Core.Analysis
{
    /// <summary>Knobs for an audit. Defaults are the safe choices.</summary>
    public sealed class AuditOptions
    {
        public AuditOptions()
        {
            ProtectedGlobs = new List<string>();
            IndexPackageCache = true;
            QuarantineFolderName = "SafeSweep_Quarantine";
        }

        /// <summary>
        /// Paths matching any of these are pinned as used and never offered for
        /// quarantine, whatever the graph says.
        /// </summary>
        public List<string> ProtectedGlobs { get; private set; }

        /// <summary>
        /// Index Library/PackageCache (when present) so references into packages
        /// resolve instead of looking broken.
        /// </summary>
        public bool IndexPackageCache { get; set; }

        /// <summary>Folder, at the project root and therefore outside Assets, that receives quarantined files.</summary>
        public string QuarantineFolderName { get; set; }

        /// <summary>
        /// Optional progress sink: (phase description, 0..1). The Editor uses this to
        /// drive a cancellable progress bar, since a large project takes real time and
        /// a frozen window is itself a reported complaint about competing tools.
        /// </summary>
        public Action<string, float> Progress { get; set; }

        /// <summary>
        /// Optional authoritative reference source. The Unity Editor supplies one
        /// backed by AssetDatabase; CI runs leave it null and use text scanning.
        /// </summary>
        public IDependencyOracle DependencyOracle { get; set; }
    }
}
