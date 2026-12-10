namespace SafeSweep.Core.Model
{
    /// <summary>
    /// Whether the audit's negative results ("this is unused") can be trusted.
    /// SafeSweep refuses to quarantine anything while confidence is Degraded.
    /// </summary>
    public enum AuditConfidence
    {
        /// <summary>Every relevant file was readable and parsed. Unused verdicts are actionable.</summary>
        High = 0,

        /// <summary>
        /// Something prevents proving non-reachability project-wide (binary serialization,
        /// unreadable files). All would-be Unused verdicts are downgraded to Uncertain.
        /// </summary>
        Degraded = 1
    }
}
