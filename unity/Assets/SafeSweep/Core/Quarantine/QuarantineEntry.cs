namespace SafeSweep.Core.Quarantine
{
    /// <summary>One file moved out of the project, with everything needed to put it back exactly.</summary>
    public sealed class QuarantineEntry
    {
        public QuarantineEntry(string originalPath, string quarantinePath, string guid, long sizeBytes, string sha256)
        {
            OriginalPath = originalPath;
            QuarantinePath = quarantinePath;
            Guid = guid;
            SizeBytes = sizeBytes;
            Sha256 = sha256;
        }

        public string OriginalPath { get; private set; }
        public string QuarantinePath { get; private set; }

        /// <summary>
        /// The asset's GUID. Preserved because the .meta file travels with the asset,
        /// so a restore re-establishes every existing reference rather than creating a
        /// new asset identity.
        /// </summary>
        public string Guid { get; private set; }

        public long SizeBytes { get; private set; }
        public string Sha256 { get; private set; }

        public override string ToString() { return OriginalPath; }
    }
}
