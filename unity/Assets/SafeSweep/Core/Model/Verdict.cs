namespace SafeSweep.Core.Model
{
    /// <summary>
    /// The three-way classification that defines SafeSweep's safety model.
    /// Only <see cref="Unused"/> is ever offered for quarantine.
    /// </summary>
    public enum Verdict
    {
        /// <summary>Provably reachable from a root. A proof chain is always available.</summary>
        Used = 0,

        /// <summary>
        /// Not reachable from any root, and no rule raised a doubt.
        /// This is the only verdict SafeSweep will act on.
        /// </summary>
        Unused = 1,

        /// <summary>
        /// Not reachable, but something prevents SafeSweep from proving it is safe to
        /// remove (a matching string literal in code, an unreadable file, a dynamic
        /// load pattern, an asset type we refuse to reason about, ...).
        /// Reported for the human to judge; never quarantined automatically.
        /// </summary>
        Uncertain = 2
    }
}
