using System.Collections.Generic;

namespace SafeSweep.Core.Model
{
    /// <summary>One asset in the project, with SafeSweep's verdict and the evidence for it.</summary>
    public sealed class AssetRecord
    {
        public AssetRecord(string path, string guid)
        {
            Path = path;
            Guid = guid;
            Doubts = new List<DoubtKind>();
            DoubtDetails = new List<string>();
            ProofChain = new List<string>();
        }

        /// <summary>Project-relative path, e.g. "Assets/Art/Hero.png".</summary>
        public string Path { get; private set; }

        /// <summary>32-char GUID from the .meta file, or null when absent.</summary>
        public string Guid { get; private set; }

        public long SizeBytes { get; set; }

        public Verdict Verdict { get; set; }

        /// <summary>Set when this asset is a graph root.</summary>
        public RootKind RootKind { get; set; }

        /// <summary>
        /// For a <see cref="Verdict.Used"/> asset: the chain of assets proving reachability,
        /// starting at a root and ending at this asset. This is the "explain why" evidence.
        /// </summary>
        public List<string> ProofChain { get; private set; }

        /// <summary>For an <see cref="Verdict.Uncertain"/> asset: every reason doubt was raised.</summary>
        public List<DoubtKind> Doubts { get; private set; }

        /// <summary>Human-readable specifics matching <see cref="Doubts"/> positionally where available.</summary>
        public List<string> DoubtDetails { get; private set; }

        public bool IsRoot { get { return RootKind != RootKind.None; } }

        public override string ToString()
        {
            return Path + " => " + Verdict;
        }
    }
}
