using System.Collections.Generic;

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
    }
}
