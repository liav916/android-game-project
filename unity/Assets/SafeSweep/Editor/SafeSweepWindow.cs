using System;
using System.Collections.Generic;
using System.Linq;
using SafeSweep.Core;
using SafeSweep.Core.Abstractions;
using SafeSweep.Core.Analysis;
using SafeSweep.Core.Model;
using SafeSweep.Core.Quarantine;
using SafeSweep.Core.Reporting;
using UnityEditor;
using UnityEngine;

namespace SafeSweep.Editor
{
    /// <summary>
    /// The main window. Its layout follows the product's promise: you always see the
    /// evidence before anything moves, the dangerous action is never the default, and
    /// restoring is one click away rather than a manual file-shuffling exercise.
    /// </summary>
    public sealed class SafeSweepWindow : EditorWindow
    {
        private enum Tab { Unused, Uncertain, BrokenReferences, OrphanMeta, Restore, Settings }

        private AuditResult _result;
        private Tab _tab = Tab.Unused;
        private Vector2 _scroll;
        private Vector2 _evidenceScroll;
        private readonly HashSet<string> _selected = new HashSet<string>(StringComparer.Ordinal);
        private AssetRecord _inspected;
        private string _status = "Run a scan to begin. Scanning never modifies your project.";
        private string _protectedGlobsText = string.Empty;
        private string _quarantineFolder = string.Empty;
        private List<string> _manifests = new List<string>();

        [MenuItem("Window/SafeSweep/Project Audit", false, 2200)]
        public static void Open()
        {
            SafeSweepWindow window = GetWindow<SafeSweepWindow>(false, "SafeSweep", true);
            window.minSize = new Vector2(760f, 420f);
            window.Show();
        }

        private void OnEnable()
        {
            _protectedGlobsText = string.Join("\n", SafeSweepSettings.LoadProtectedGlobs().ToArray());
            _quarantineFolder = SafeSweepSettings.QuarantineFolder;
            RefreshManifests();
        }

        private void OnGUI()
        {
            DrawToolbar();

            if (_result == null)
            {
                DrawEmptyState();
                return;
            }

            DrawSummary();
            DrawTabs();

            EditorGUILayout.BeginHorizontal();
            DrawBody();
            DrawEvidencePanel();
            EditorGUILayout.EndHorizontal();

            DrawStatusBar();
        }

        // ---- chrome -----------------------------------------------------------

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            if (GUILayout.Button("Scan project", EditorStyles.toolbarButton, GUILayout.Width(110f)))
            {
                RunScan();
            }

            using (new EditorGUI.DisabledScope(_result == null))
            {
                if (GUILayout.Button("Export report", EditorStyles.toolbarButton, GUILayout.Width(100f)))
                {
                    ExportReport();
                }
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label(SafeSweepVersion.ProductName + " " + SafeSweepVersion.Version, EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawEmptyState()
        {
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "SafeSweep finds assets your project no longer uses, and proves its reasoning before anything moves.\n\n" +
                "• Scanning is read-only.\n" +
                "• Nothing is ever deleted. Unused assets are moved out of Assets, with their .meta files, and can be restored exactly.\n" +
                "• Anything SafeSweep cannot prove is unused is listed as Uncertain and left alone.",
                MessageType.Info);

            EditorGUILayout.Space();
            if (GUILayout.Button("Scan project", GUILayout.Height(28f)))
            {
                RunScan();
            }

            EditorGUILayout.Space();
            DrawTabs();
            if (_tab == Tab.Settings) DrawSettings();
            else if (_tab == Tab.Restore) DrawRestore();
        }

        private void DrawSummary()
        {
            GUILayout.Space(2f);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            if (_result.Confidence == AuditConfidence.Degraded)
            {
                EditorGUILayout.HelpBox(
                    "Confidence: DEGRADED. SafeSweep cannot prove any asset is unused in this project, " +
                    "so nothing is offered for removal. See the warnings below.",
                    MessageType.Warning);
            }

            EditorGUILayout.BeginHorizontal();
            Stat("Assets", _result.Assets.Count.ToString());
            Stat("Used", _result.Used.Count().ToString());
            Stat("Unused", _result.Unused.Count().ToString());
            Stat("Uncertain", _result.Uncertain.Count().ToString());
            Stat("Broken refs", _result.MissingReferences.Count.ToString());
            Stat("Reclaimable", AuditReportWriter.HumanSize(_result.ReclaimableBytes));
            EditorGUILayout.EndHorizontal();

            foreach (string warning in _result.Warnings)
            {
                EditorGUILayout.LabelField("• " + warning, EditorStyles.wordWrappedMiniLabel);
            }

            EditorGUILayout.EndVertical();
        }

        private static void Stat(string label, string value)
        {
            EditorGUILayout.BeginVertical(GUILayout.MinWidth(90f));
            GUILayout.Label(label, EditorStyles.miniLabel);
            GUILayout.Label(value, EditorStyles.boldLabel);
            EditorGUILayout.EndVertical();
        }

        private void DrawTabs()
        {
            string[] labels =
            {
                _result == null ? "Unused" : "Unused (" + _result.Unused.Count() + ")",
                _result == null ? "Uncertain" : "Uncertain (" + _result.Uncertain.Count() + ")",
                _result == null ? "Broken refs" : "Broken refs (" + _result.MissingReferences.Count + ")",
                _result == null ? "Orphan .meta" : "Orphan .meta (" + _result.OrphanMetaFiles.Count + ")",
                "Restore",
                "Settings"
            };

            int current = (int)_tab;
            int next = GUILayout.Toolbar(current, labels);
            if (next != current)
            {
                _tab = (Tab)next;
                _inspected = null;
            }
        }

        private void DrawStatusBar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            GUILayout.Label(_status, EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.EndHorizontal();
        }

        // ---- body -------------------------------------------------------------

        private void DrawBody()
        {
            EditorGUILayout.BeginVertical();
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            switch (_tab)
            {
                case Tab.Unused: DrawUnused(); break;
                case Tab.Uncertain: DrawUncertain(); break;
                case Tab.BrokenReferences: DrawBrokenReferences(); break;
                case Tab.OrphanMeta: DrawOrphanMeta(); break;
                case Tab.Restore: DrawRestore(); break;
                case Tab.Settings: DrawSettings(); break;
            }

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawUnused()
        {
            List<AssetRecord> unused = _result.Unused.OrderByDescending(a => a.SizeBytes).ToList();

            if (unused.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    _result.Confidence == AuditConfidence.Degraded
                        ? "Nothing is offered while confidence is degraded."
                        : "No unused assets found. Nothing to do.",
                    MessageType.Info);
                return;
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Select all", EditorStyles.miniButtonLeft, GUILayout.Width(80f)))
            {
                foreach (AssetRecord r in unused) _selected.Add(r.Path);
            }
            if (GUILayout.Button("Select none", EditorStyles.miniButtonRight, GUILayout.Width(85f)))
            {
                _selected.Clear();
            }
            GUILayout.FlexibleSpace();
            GUILayout.Label(_selected.Count + " selected", EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(2f);

            foreach (AssetRecord record in unused)
            {
                EditorGUILayout.BeginHorizontal();

                bool wasSelected = _selected.Contains(record.Path);
                bool nowSelected = EditorGUILayout.Toggle(wasSelected, GUILayout.Width(18f));
                if (nowSelected != wasSelected)
                {
                    if (nowSelected) _selected.Add(record.Path);
                    else _selected.Remove(record.Path);
                }

                if (GUILayout.Button(record.Path, EditorStyles.label))
                {
                    _inspected = record;
                    PingAsset(record.Path);
                }

                GUILayout.Label(AuditReportWriter.HumanSize(record.SizeBytes), EditorStyles.miniLabel, GUILayout.Width(70f));
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space();
            DrawQuarantineAction();
        }

        private void DrawQuarantineAction()
        {
            long selectedBytes = _result.Unused
                .Where(a => _selected.Contains(a.Path))
                .Sum(a => a.SizeBytes);

            using (new EditorGUI.DisabledScope(_selected.Count == 0 || !_result.CanQuarantine))
            {
                if (GUILayout.Button(
                        "Move " + _selected.Count + " selected asset(s) to quarantine (" +
                        AuditReportWriter.HumanSize(selectedBytes) + ")",
                        GUILayout.Height(26f)))
                {
                    QuarantineSelected();
                }
            }

            EditorGUILayout.LabelField(
                "Quarantine moves files out of Assets into '" + SafeSweepSettings.QuarantineFolder +
                "' together with their .meta files. Nothing is deleted, and the Restore tab puts everything back exactly.",
                EditorStyles.wordWrappedMiniLabel);
        }

        private void DrawUncertain()
        {
            List<AssetRecord> uncertain = _result.Uncertain.OrderBy(a => a.Path).ToList();

            if (uncertain.Count == 0)
            {
                EditorGUILayout.HelpBox("Nothing uncertain. Every asset was either proven used or proven unreferenced.", MessageType.Info);
                return;
            }

            EditorGUILayout.HelpBox(
                "SafeSweep could not prove these are unused, so it will not touch them. " +
                "Each entry says exactly what raised the doubt.",
                MessageType.Info);

            foreach (AssetRecord record in uncertain)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                if (GUILayout.Button(record.Path, EditorStyles.boldLabel))
                {
                    _inspected = record;
                    PingAsset(record.Path);
                }
                foreach (string detail in record.DoubtDetails)
                {
                    EditorGUILayout.LabelField("• " + detail, EditorStyles.wordWrappedMiniLabel);
                }

                EditorGUILayout.EndVertical();
            }
        }

        private void DrawBrokenReferences()
        {
            if (_result.MissingReferences.Count == 0)
            {
                EditorGUILayout.HelpBox("No broken references found.", MessageType.Info);
                return;
            }

            EditorGUILayout.HelpBox(
                "These assets point at GUIDs that no asset in the project provides. " +
                "Usually the target was deleted outside Unity, or a merge went wrong.",
                MessageType.Warning);

            foreach (MissingReference missing in _result.MissingReferences)
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button(missing.FromPath, EditorStyles.label))
                {
                    PingAsset(missing.FromPath);
                }
                GUILayout.Label(missing.MissingGuid, EditorStyles.miniLabel, GUILayout.Width(260f));
                EditorGUILayout.EndHorizontal();
            }
        }

        private void DrawOrphanMeta()
        {
            if (_result.OrphanMetaFiles.Count == 0)
            {
                EditorGUILayout.HelpBox("No orphaned .meta files found.", MessageType.Info);
                return;
            }

            EditorGUILayout.HelpBox(
                ".meta files whose asset no longer exists. Unity ignores them, and they are safe to delete, " +
                "but SafeSweep still only moves them to quarantine.",
                MessageType.Info);

            foreach (string path in _result.OrphanMetaFiles)
            {
                EditorGUILayout.LabelField(path, EditorStyles.miniLabel);
            }
        }

        private void DrawRestore()
        {
            EditorGUILayout.LabelField("Previous quarantines", EditorStyles.boldLabel);

            if (GUILayout.Button("Refresh list", EditorStyles.miniButton, GUILayout.Width(90f)))
            {
                RefreshManifests();
            }

            if (_manifests.Count == 0)
            {
                EditorGUILayout.HelpBox("No quarantine folders found in this project.", MessageType.Info);
                return;
            }

            foreach (string manifest in _manifests)
            {
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                EditorGUILayout.LabelField(manifest, EditorStyles.miniLabel);

                if (GUILayout.Button("Restore", GUILayout.Width(70f)))
                {
                    RestoreManifest(manifest);
                }
                if (GUILayout.Button("Reveal", GUILayout.Width(60f)))
                {
                    EditorUtility.RevealInFinder(UnityProjectPaths.ToAbsolute(manifest));
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField(
                "A restore checks every file first, including its content hash, and moves nothing unless all checks pass. " +
                "Once you are confident, delete the quarantine folder yourself to reclaim the space.",
                EditorStyles.wordWrappedMiniLabel);
        }

        private void DrawSettings()
        {
            EditorGUILayout.LabelField("Protected paths", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(
                "One glob per line. Matching assets are always treated as used. Supports * and **.\n" +
                "Example: Assets/ThirdParty/**",
                EditorStyles.wordWrappedMiniLabel);

            _protectedGlobsText = EditorGUILayout.TextArea(_protectedGlobsText, GUILayout.MinHeight(80f));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Quarantine folder", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(
                "Created at the project root, outside Assets, so quarantined files truly leave the project.",
                EditorStyles.wordWrappedMiniLabel);
            _quarantineFolder = EditorGUILayout.TextField(_quarantineFolder);

            EditorGUILayout.Space();
            if (GUILayout.Button("Save settings", GUILayout.Width(120f)))
            {
                SafeSweepSettings.SaveProtectedGlobs(_protectedGlobsText.Split('\n'));
                SafeSweepSettings.QuarantineFolder = _quarantineFolder;
                _quarantineFolder = SafeSweepSettings.QuarantineFolder;
                _status = "Settings saved. Re-scan to apply them.";
            }
        }

        private void DrawEvidencePanel()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.Width(300f));
            EditorGUILayout.LabelField("Evidence", EditorStyles.boldLabel);

            if (_inspected == null)
            {
                EditorGUILayout.LabelField(
                    "Select an asset to see exactly why SafeSweep reached its verdict.",
                    EditorStyles.wordWrappedMiniLabel);
            }
            else
            {
                _evidenceScroll = EditorGUILayout.BeginScrollView(_evidenceScroll);
                EditorGUILayout.LabelField(_inspected.Path, EditorStyles.wordWrappedMiniLabel);
                EditorGUILayout.LabelField("Verdict: " + _inspected.Verdict, EditorStyles.miniBoldLabel);

                if (_inspected.IsRoot)
                {
                    EditorGUILayout.LabelField("Kept because " + AuditReportWriter.Describe(_inspected.RootKind),
                                               EditorStyles.wordWrappedMiniLabel);
                }

                if (_inspected.ProofChain.Count > 0)
                {
                    GUILayout.Space(4f);
                    EditorGUILayout.LabelField("Reference chain:", EditorStyles.miniBoldLabel);
                    for (int i = 0; i < _inspected.ProofChain.Count; i++)
                    {
                        EditorGUILayout.LabelField(new string(' ', i * 2) + (i == 0 ? "" : "↳ ") + _inspected.ProofChain[i],
                                                   EditorStyles.wordWrappedMiniLabel);
                    }
                }

                if (_inspected.DoubtDetails.Count > 0)
                {
                    GUILayout.Space(4f);
                    EditorGUILayout.LabelField("Why it is not removable:", EditorStyles.miniBoldLabel);
                    foreach (string detail in _inspected.DoubtDetails)
                    {
                        EditorGUILayout.LabelField("• " + detail, EditorStyles.wordWrappedMiniLabel);
                    }
                }

                EditorGUILayout.EndScrollView();
            }

            EditorGUILayout.EndVertical();
        }

        // ---- actions ----------------------------------------------------------

        private void RunScan()
        {
            try
            {
                _result = SafeSweepRunner.Audit(true);
                _selected.Clear();
                _inspected = null;
                _status = string.Format(
                    "Scanned {0} assets: {1} unused, {2} uncertain, {3} broken references. Nothing has been modified.",
                    _result.Assets.Count, _result.Unused.Count(), _result.Uncertain.Count(), _result.MissingReferences.Count);
            }
            catch (Exception e)
            {
                _result = null;
                _status = "Scan failed: " + e.Message;
                Debug.LogError("[SafeSweep] " + e);
            }
        }

        private void QuarantineSelected()
        {
            IWritableFileSystem fs = UnityProjectPaths.CreateFileSystem();
            AuditOptions options = SafeSweepRunner.BuildOptions(false);

            // Re-plan against only what the user ticked.
            var narrowed = new AuditResult();
            narrowed.Confidence = _result.Confidence;
            foreach (AssetRecord record in _result.Assets)
            {
                if (record.Verdict == Verdict.Unused && !_selected.Contains(record.Path)) continue;
                narrowed.Assets.Add(record);
            }

            QuarantinePlan plan = QuarantineService.Plan(fs, narrowed, options, DateTime.UtcNow);

            if (plan.Refusals.Count > 0)
            {
                EditorUtility.DisplayDialog("SafeSweep", string.Join("\n\n", plan.Refusals.ToArray()), "OK");
                return;
            }
            if (!plan.IsExecutable)
            {
                EditorUtility.DisplayDialog("SafeSweep", "Nothing to move.", "OK");
                return;
            }

            bool confirmed = EditorUtility.DisplayDialog(
                "Move " + plan.AssetCount + " asset(s) out of the project?",
                "SafeSweep will move " + plan.AssetCount + " asset(s) (" +
                AuditReportWriter.HumanSize(plan.TotalBytes) + ") and their .meta files to:\n\n" +
                plan.QuarantineRoot + "\n\n" +
                "Nothing is deleted. You can restore everything exactly from the Restore tab.",
                "Move to quarantine", "Cancel");

            if (!confirmed) return;

            QuarantineService.QuarantineOutcome outcome = QuarantineService.Execute(fs, plan, DateTime.UtcNow);

            if (!outcome.Succeeded)
            {
                EditorUtility.DisplayDialog("SafeSweep", string.Join("\n\n", outcome.Problems.ToArray()), "OK");
            }
            else
            {
                _status = "Moved " + outcome.Entries.Count + " file(s) to " + plan.QuarantineRoot +
                          ". Restore is available in the Restore tab.";
            }

            AssetDatabase.Refresh();
            RefreshManifests();
            RunScan();
        }

        private void RestoreManifest(string manifestPath)
        {
            bool confirmed = EditorUtility.DisplayDialog(
                "Restore quarantined assets?",
                "Every file in this quarantine will be returned to its original path, with its original GUID.\n\n" +
                "SafeSweep validates all files first and restores nothing unless every check passes.",
                "Restore", "Cancel");

            if (!confirmed) return;

            IWritableFileSystem fs = UnityProjectPaths.CreateFileSystem();
            QuarantineService.RestoreOutcome outcome = QuarantineService.Restore(fs, manifestPath);

            if (!outcome.Succeeded)
            {
                EditorUtility.DisplayDialog("SafeSweep - nothing was restored",
                                            string.Join("\n\n", outcome.Problems.ToArray()), "OK");
            }
            else
            {
                _status = "Restored " + outcome.Restored.Count + " file(s).";
            }

            AssetDatabase.Refresh();
            RefreshManifests();
        }

        private void ExportReport()
        {
            string path = EditorUtility.SaveFilePanel("Export SafeSweep report", UnityProjectPaths.ProjectRoot,
                                                      "safesweep-report", "md");
            if (string.IsNullOrEmpty(path)) return;

            bool asJson = path.EndsWith(".json", StringComparison.OrdinalIgnoreCase);
            string content = asJson ? AuditReportWriter.ToJson(_result) : AuditReportWriter.ToMarkdown(_result);
            System.IO.File.WriteAllText(path, content);
            _status = "Report written to " + path;
        }

        private void RefreshManifests()
        {
            _manifests = UnityProjectPaths.FindManifests(SafeSweepSettings.QuarantineFolder);
        }

        private static void PingAsset(string assetPath)
        {
            UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
            if (asset != null) EditorGUIUtility.PingObject(asset);
        }
    }
}
