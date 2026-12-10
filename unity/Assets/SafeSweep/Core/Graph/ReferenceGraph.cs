using System;
using System.Collections.Generic;
using SafeSweep.Core.Model;

namespace SafeSweep.Core.Graph
{
    /// <summary>
    /// A directed graph of asset-to-asset references, keyed by GUID.
    ///
    /// Reachability is computed breadth-first from the root set, and every visited
    /// node keeps a pointer back to the node that reached it. That lets SafeSweep
    /// answer "why is this asset kept?" with an actual chain of evidence instead of
    /// asking the user to trust a yes/no.
    /// </summary>
    public sealed class ReferenceGraph
    {
        private readonly Dictionary<string, HashSet<string>> _edges =
            new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, RootKind> _roots =
            new Dictionary<string, RootKind>(StringComparer.OrdinalIgnoreCase);

        private readonly HashSet<string> _nodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public IEnumerable<string> Nodes { get { return _nodes; } }
        public int NodeCount { get { return _nodes.Count; } }
        public int RootCount { get { return _roots.Count; } }

        public void AddNode(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return;
            _nodes.Add(guid);
        }

        public void AddEdge(string fromGuid, string toGuid)
        {
            if (string.IsNullOrEmpty(fromGuid) || string.IsNullOrEmpty(toGuid)) return;
            if (string.Equals(fromGuid, toGuid, StringComparison.OrdinalIgnoreCase)) return; // self-reference

            _nodes.Add(fromGuid);
            _nodes.Add(toGuid);

            HashSet<string> set;
            if (!_edges.TryGetValue(fromGuid, out set))
            {
                set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                _edges[fromGuid] = set;
            }
            set.Add(toGuid);
        }

        /// <summary>Marks a node as used by definition. The strongest (first-registered) reason wins.</summary>
        public void AddRoot(string guid, RootKind kind)
        {
            if (string.IsNullOrEmpty(guid) || kind == RootKind.None) return;
            _nodes.Add(guid);
            if (!_roots.ContainsKey(guid)) _roots[guid] = kind;
        }

        public bool IsRoot(string guid)
        {
            return guid != null && _roots.ContainsKey(guid);
        }

        public RootKind GetRootKind(string guid)
        {
            RootKind k;
            return guid != null && _roots.TryGetValue(guid, out k) ? k : RootKind.None;
        }

        public IEnumerable<string> GetOutgoing(string guid)
        {
            HashSet<string> set;
            if (guid != null && _edges.TryGetValue(guid, out set)) return set;
            return new string[0];
        }

        /// <summary>The result of a reachability pass.</summary>
        public sealed class Reachability
        {
            internal Reachability(Dictionary<string, string> parents, Dictionary<string, RootKind> originRoots)
            {
                Parents = parents;
                OriginRoots = originRoots;
            }

            /// <summary>Reached node -> the node that reached it. Roots map to null.</summary>
            public Dictionary<string, string> Parents { get; private set; }

            /// <summary>Reached node -> the kind of root its proof chain starts from.</summary>
            public Dictionary<string, RootKind> OriginRoots { get; private set; }

            public bool IsReachable(string guid)
            {
                return guid != null && Parents.ContainsKey(guid);
            }

            public int ReachedCount { get { return Parents.Count; } }
        }

        /// <summary>Breadth-first sweep from every root, recording how each node was reached.</summary>
        public Reachability ComputeReachability()
        {
            var parents = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var origins = new Dictionary<string, RootKind>(StringComparer.OrdinalIgnoreCase);
            var queue = new Queue<string>();

            foreach (KeyValuePair<string, RootKind> root in _roots)
            {
                if (parents.ContainsKey(root.Key)) continue;
                parents[root.Key] = null;
                origins[root.Key] = root.Value;
                queue.Enqueue(root.Key);
            }

            while (queue.Count > 0)
            {
                string current = queue.Dequeue();
                RootKind origin = origins[current];

                foreach (string next in GetOutgoing(current))
                {
                    if (parents.ContainsKey(next)) continue;
                    parents[next] = current;
                    origins[next] = origin;
                    queue.Enqueue(next);
                }
            }

            return new Reachability(parents, origins);
        }

        /// <summary>
        /// Walks parent pointers back to the root and returns the chain root-first.
        /// Returns an empty list when the node was never reached.
        /// </summary>
        public static List<string> BuildProofChain(Reachability reach, string guid)
        {
            var chain = new List<string>();
            if (reach == null || guid == null || !reach.Parents.ContainsKey(guid)) return chain;

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string cursor = guid;

            while (cursor != null && seen.Add(cursor))
            {
                chain.Add(cursor);
                string parent;
                if (!reach.Parents.TryGetValue(cursor, out parent)) break;
                cursor = parent;
            }

            chain.Reverse();
            return chain;
        }
    }
}
