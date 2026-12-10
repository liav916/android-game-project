using System;
using System.Collections.Generic;
using SafeSweep.Core.Abstractions;
using SafeSweep.Core.Graph;
using SafeSweep.Core.Model;
using SafeSweep.Core.Scanning;

namespace SafeSweep.Core.Analysis
{
    /// <summary>
    /// Runs a full project audit: builds the reference graph, resolves roots,
    /// computes reachability, and classifies every asset with evidence.
    ///
    /// Deliberately free of any Unity dependency so the whole engine is unit
    /// testable and can also run in CI without a Unity licence.
    /// </summary>
    public static class ProjectAuditor
    {
        public const string AssetsFolder = "Assets";
        public const string PackagesFolder = "Packages";
        public const string PackageCacheFolder = "Library/PackageCache";

        public static AuditResult Audit(IFileSystem fs, AuditOptions options)
        {
            if (fs == null) throw new ArgumentNullException(nameof(fs));
            if (options == null) options = new AuditOptions();

            var result = new AuditResult();
            Report(options, "Reading project settings", 0.02f);
            ProjectSettingsFacts settings = ProjectSettingsReader.Read(fs);

            bool authoritative = options.DependencyOracle != null && options.DependencyOracle.IsAuthoritative;

            // An authoritative oracle reads binary assets too, so serialization mode
            // stops being a threat to correctness.
            bool binarySerialization = !authoritative && settings.SerializationMode == SerializationMode.ForceBinary;
            if (binarySerialization)
            {
                result.Confidence = AuditConfidence.Degraded;
                result.Warnings.Add(
                    "Asset Serialization is set to Force Binary in Editor Settings. Text reference scanning " +
                    "cannot see inside binary assets, so nothing can be proven unused. Switch to Force Text " +
                    "(Edit > Project Settings > Editor > Asset Serialization) and re-run, or run the audit from " +
                    "inside the Unity Editor where the AssetDatabase is authoritative.");
            }

            // ---- Pass 1: enumerate assets and read identities -------------------
            var records = new List<AssetRecord>();
            var metaByPath = new Dictionary<string, MetaInfo>(StringComparer.OrdinalIgnoreCase);
            var guidToPath = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var metaFilesSeen = new List<string>();
            var code = new CodeFacts();
            var shaderNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var unparseable = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            Report(options, "Indexing assets", 0.08f);

            foreach (string path in fs.EnumerateFiles(AssetsFolder))
            {
                if (AssetFileTypes.IsMeta(path)) { metaFilesSeen.Add(path); continue; }
                if (AssetFileTypes.IsIgnored(path)) continue;

                MetaInfo meta = null;
                string metaPath = path + ".meta";
                if (fs.FileExists(metaPath))
                {
                    try { meta = MetaFileParser.Parse(fs.ReadAllText(metaPath)); }
                    catch (Exception) { /* treated as missing below */ }
                }

                var record = new AssetRecord(path, meta != null ? meta.Guid : null);
                try { record.SizeBytes = fs.GetFileSize(path); }
                catch (Exception) { record.SizeBytes = 0; }

                records.Add(record);
                if (meta != null) metaByPath[path] = meta;

                if (record.Guid != null && !guidToPath.ContainsKey(record.Guid))
                {
                    guidToPath[record.Guid] = path;
                }

                if (AssetFileTypes.IsScript(path))
                {
                    try { CodeLiteralScanner.Scan(fs.ReadAllText(path), code); }
                    catch (Exception) { unparseable.Add(path); }
                }
                else if (AssetFileTypes.IsShader(path))
                {
                    try
                    {
                        string declared = ShaderNameReader.ReadDeclaredName(fs.ReadAllText(path));
                        if (declared != null) shaderNames[path] = declared;
                    }
                    catch (Exception) { unparseable.Add(path); }
                }
            }

            // ---- Pass 2: index GUIDs that live outside Assets -------------------
            Report(options, "Indexing packages", 0.30f);
            var externalGuids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            IndexExternalGuids(fs, PackagesFolder, externalGuids);

            bool packageCacheIndexed = false;
            if (options.IndexPackageCache && fs.DirectoryExists(PackageCacheFolder))
            {
                IndexExternalGuids(fs, PackageCacheFolder, externalGuids);
                packageCacheIndexed = true;
            }

            // ---- Pass 3: collect outgoing references ----------------------------
            var graph = new ReferenceGraph();
            var outgoing = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

            int scanned = 0;
            foreach (AssetRecord record in records)
            {
                if ((++scanned & 0x3F) == 0 || scanned == records.Count)
                {
                    Report(options, "Resolving references (" + scanned + "/" + records.Count + ")",
                           0.40f + 0.40f * (records.Count == 0 ? 1f : (float)scanned / records.Count));
                }

                if (record.Guid == null) continue;
                graph.AddNode(record.Guid);

                var refs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                MetaInfo meta;
                if (metaByPath.TryGetValue(record.Path, out meta))
                {
                    foreach (string g in meta.ReferencedGuids) refs.Add(g);
                }

                if (options.DependencyOracle != null)
                {
                    IEnumerable<string> oracleRefs = options.DependencyOracle.GetReferencedGuids(record.Path);
                    if (oracleRefs != null)
                    {
                        foreach (string g in oracleRefs)
                        {
                            if (!string.IsNullOrEmpty(g)) refs.Add(g.ToLowerInvariant());
                        }
                    }
                }

                if (AssetFileTypes.CanContainReferences(record.Path))
                {
                    string text = null;
                    try { text = fs.ReadAllText(record.Path); }
                    catch (Exception) { unparseable.Add(record.Path); }

                    if (text != null)
                    {
                        if (AssetFileTypes.IsYamlSerialized(record.Path) && !AssetFileTypes.LooksLikeUnityYaml(text))
                        {
                            if (!authoritative)
                            {
                                unparseable.Add(record.Path);
                                if (AssetFileTypes.IsScene(record.Path) || record.Path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                                {
                                    result.Confidence = AuditConfidence.Degraded;
                                }
                            }
                        }
                        else
                        {
                            foreach (string g in GuidScanner.FindReferencedGuids(text)) refs.Add(g);
                        }
                    }
                }

                refs.Remove(record.Guid);
                outgoing[record.Path] = refs;

                foreach (string target in refs) graph.AddEdge(record.Guid, target);
            }

            if (unparseable.Count > 0)
            {
                result.Warnings.Add(unparseable.Count + " file(s) could not be parsed as text and are reported as used, " +
                                    "never as unused. First: " + FirstOf(unparseable));
            }

            // ---- Pass 4: resolve roots ------------------------------------------
            foreach (AssetRecord record in records)
            {
                if (record.Guid == null) continue;

                RootKind kind = ResolveRoot(record, metaByPath, settings, options, unparseable);
                if (kind != RootKind.None)
                {
                    record.RootKind = kind;
                    graph.AddRoot(record.Guid, kind);
                }
            }

            // ---- Pass 5: reachability and classification ------------------------
            Report(options, "Computing reachability", 0.85f);
            ReferenceGraph.Reachability reach = graph.ComputeReachability();

            foreach (AssetRecord record in records)
            {
                if (record.Guid == null)
                {
                    record.Verdict = Verdict.Uncertain;
                    UncertaintyRules.Evaluate(record, code, null, binarySerialization);
                    continue;
                }

                if (reach.IsReachable(record.Guid))
                {
                    record.Verdict = Verdict.Used;
                    foreach (string g in ReferenceGraph.BuildProofChain(reach, record.Guid))
                    {
                        string p;
                        record.ProofChain.Add(guidToPath.TryGetValue(g, out p) ? p : "(guid " + g + ")");
                    }
                    continue;
                }

                string declaredShader;
                shaderNames.TryGetValue(record.Path, out declaredShader);

                bool doubted = UncertaintyRules.Evaluate(record, code, declaredShader, binarySerialization);
                record.Verdict = doubted ? Verdict.Uncertain : Verdict.Unused;
            }

            // ---- Pass 6: broken references and orphaned .meta files -------------
            foreach (KeyValuePair<string, HashSet<string>> pair in outgoing)
            {
                foreach (string target in pair.Value)
                {
                    if (IsBuiltInGuid(target)) continue;
                    if (guidToPath.ContainsKey(target)) continue;
                    if (externalGuids.Contains(target)) continue;
                    result.MissingReferences.Add(new MissingReference(pair.Key, target));
                }
            }

            if (result.MissingReferences.Count > 0 && !packageCacheIndexed)
            {
                result.Warnings.Add("Library/PackageCache was not available, so some entries under broken references " +
                                    "may in fact point at package assets. Re-run after opening the project in Unity for an exact list.");
            }

            foreach (string metaPath in metaFilesSeen)
            {
                string target = metaPath.Substring(0, metaPath.Length - ".meta".Length);
                if (!fs.FileExists(target) && !fs.DirectoryExists(target))
                {
                    result.OrphanMetaFiles.Add(metaPath);
                }
            }

            // Degraded confidence must never present an actionable "unused" list.
            if (result.Confidence == AuditConfidence.Degraded)
            {
                foreach (AssetRecord record in records)
                {
                    if (record.Verdict == Verdict.Unused) record.Verdict = Verdict.Uncertain;
                }
            }

            Report(options, "Done", 1f);
            result.Assets.AddRange(records);
            return result;
        }

        private static void Report(AuditOptions options, string phase, float progress)
        {
            if (options == null || options.Progress == null) return;
            options.Progress(phase, progress);
        }

        private static RootKind ResolveRoot(
            AssetRecord record,
            Dictionary<string, MetaInfo> metaByPath,
            ProjectSettingsFacts settings,
            AuditOptions options,
            HashSet<string> unparseable)
        {
            // Most explanatory reason first.
            if (settings.BuildSceneGuids.Contains(record.Guid)) return RootKind.BuildSettingsScene;
            if (settings.BuildScenePaths.Contains(record.Path)) return RootKind.BuildSettingsScene;
            if (settings.ReferencedGuids.Contains(record.Guid)) return RootKind.ProjectSettings;

            MetaInfo meta;
            if (metaByPath.TryGetValue(record.Path, out meta) && !string.IsNullOrEmpty(meta.AssetBundleName))
            {
                return RootKind.AssetBundleLabelled;
            }

            foreach (string glob in options.ProtectedGlobs)
            {
                if (GlobMatcher.IsMatch(record.Path, glob)) return RootKind.UserProtected;
            }

            RootKind special = SpecialFolders.Classify(record.Path);
            if (special != RootKind.None) return special;

            if (unparseable.Contains(record.Path)) return RootKind.Unparseable;

            return RootKind.None;
        }

        private static void IndexExternalGuids(IFileSystem fs, string folder, HashSet<string> into)
        {
            if (!fs.DirectoryExists(folder)) return;
            foreach (string path in fs.EnumerateFiles(folder))
            {
                if (!AssetFileTypes.IsMeta(path)) continue;
                try
                {
                    string guid = GuidScanner.FindOwnGuid(fs.ReadAllText(path));
                    if (guid != null) into.Add(guid);
                }
                catch (Exception) { /* a package we cannot read simply stays unindexed */ }
            }
        }

        /// <summary>
        /// Unity's built-in resources and the null reference use GUIDs whose first
        /// 16 characters are zeros. They are never project assets.
        /// </summary>
        internal static bool IsBuiltInGuid(string guid)
        {
            if (string.IsNullOrEmpty(guid) || guid.Length < 16) return true;
            for (int i = 0; i < 16; i++)
            {
                if (guid[i] != '0') return false;
            }
            return true;
        }

        private static string FirstOf(HashSet<string> set)
        {
            foreach (string s in set) return s;
            return string.Empty;
        }
    }
}
