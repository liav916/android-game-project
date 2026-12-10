using System.Collections.Generic;
using System.Linq;

namespace SafeSweep.Core.Quarantine
{
    /// <summary>
    /// A proposed set of moves. Produced and shown to the user before anything
    /// happens, which is the "preview" competing tools are criticised for lacking.
    /// </summary>
    public sealed class QuarantinePlan
    {
        public QuarantinePlan(string quarantineRoot)
        {
            QuarantineRoot = quarantineRoot;
            Moves = new List<PlannedMove>();
            Refusals = new List<string>();
        }

        /// <summary>Project-relative folder, outside Assets, that will receive the files.</summary>
        public string QuarantineRoot { get; private set; }

        public List<PlannedMove> Moves { get; private set; }

        /// <summary>Reasons the plan is empty or partial. Non-empty means do not proceed blindly.</summary>
        public List<string> Refusals { get; private set; }

        public bool IsExecutable { get { return Moves.Count > 0 && Refusals.Count == 0; } }

        public long TotalBytes { get { return Moves.Sum(m => m.SizeBytes); } }

        /// <summary>Distinct assets affected, ignoring the .meta companions.</summary>
        public int AssetCount { get { return Moves.Count(m => !m.IsMetaCompanion); } }
    }

    public sealed class PlannedMove
    {
        public PlannedMove(string from, string to, string guid, long sizeBytes, bool isMetaCompanion)
        {
            From = from;
            To = to;
            Guid = guid;
            SizeBytes = sizeBytes;
            IsMetaCompanion = isMetaCompanion;
        }

        public string From { get; private set; }
        public string To { get; private set; }
        public string Guid { get; private set; }
        public long SizeBytes { get; private set; }

        /// <summary>True for the asset's .meta file, which always travels with it.</summary>
        public bool IsMetaCompanion { get; private set; }

        public override string ToString() { return From + " -> " + To; }
    }
}
