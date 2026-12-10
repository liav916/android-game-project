using System.Collections.Generic;

namespace SafeSweep.Core.Abstractions
{
    /// <summary>
    /// An optional second opinion on an asset's outgoing references.
    ///
    /// The file-based scanner reads Unity's YAML directly, which works anywhere
    /// including CI with no Unity licence, but cannot see inside binary-serialized
    /// assets. Inside the Editor, AssetDatabase can, so the Editor supplies an
    /// authoritative oracle and the audit stops having to be cautious about
    /// serialization mode at all.
    /// </summary>
    public interface IDependencyOracle
    {
        /// <summary>
        /// GUIDs the asset at <paramref name="assetPath"/> references.
        /// Return null or empty when nothing is known.
        /// </summary>
        IEnumerable<string> GetReferencedGuids(string assetPath);

        /// <summary>
        /// True when this oracle sees every serialized reference, binary assets
        /// included. An authoritative oracle removes the need to degrade confidence
        /// when text scanning alone would be blind.
        /// </summary>
        bool IsAuthoritative { get; }
    }
}
