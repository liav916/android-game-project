using System;
using System.Collections.Generic;
using SafeSweep.Core.Abstractions;
using UnityEditor;

namespace SafeSweep.Editor
{
    /// <summary>
    /// Supplies references from Unity's own AssetDatabase.
    ///
    /// This is what makes the in-Editor audit authoritative: AssetDatabase resolves
    /// references inside binary-serialized assets, sub-assets and importer settings,
    /// none of which raw text scanning can see. Results are cached per asset because
    /// GetDependencies is the expensive call, and "unusably slow on large projects"
    /// is a recurring complaint about competing tools.
    /// </summary>
    public sealed class UnityDependencyOracle : IDependencyOracle
    {
        private readonly Dictionary<string, string[]> _cache =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        public bool IsAuthoritative { get { return true; } }

        public IEnumerable<string> GetReferencedGuids(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return null;

            string[] cached;
            if (_cache.TryGetValue(assetPath, out cached)) return cached;

            string[] result;
            try
            {
                // recursive: false — the engine computes transitive reachability itself,
                // and shallow edges keep the proof chains meaningful.
                string[] dependencies = AssetDatabase.GetDependencies(assetPath, false);
                var guids = new List<string>(dependencies.Length);

                for (int i = 0; i < dependencies.Length; i++)
                {
                    string dependency = dependencies[i];
                    if (string.IsNullOrEmpty(dependency)) continue;
                    if (string.Equals(dependency, assetPath, StringComparison.OrdinalIgnoreCase)) continue;

                    string guid = AssetDatabase.AssetPathToGUID(dependency);
                    if (!string.IsNullOrEmpty(guid)) guids.Add(guid);
                }
                result = guids.ToArray();
            }
            catch (Exception)
            {
                // A single unreadable asset must never abort the audit. Returning null
                // simply means "no extra information", and text scanning still applies.
                result = new string[0];
            }

            _cache[assetPath] = result;
            return result;
        }

        public void Clear()
        {
            _cache.Clear();
        }
    }
}
