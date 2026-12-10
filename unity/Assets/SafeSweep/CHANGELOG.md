# Changelog

## 1.0.0

First release.

- Three-way verdicts: Used, Unused, Uncertain. Only Unused is ever actionable.
- Evidence for every verdict: a reference chain for used assets, a specific stated
  reason for uncertain ones.
- Roots cover Build Settings scenes (enabled only), Resources, StreamingAssets,
  Editor Default Resources, Gizmos, AssetBundle assignments, Project Settings
  references (URP/HDRP pipelines, quality tiers, input, icons), Addressables,
  scripts, assembly definitions, build configuration files and Plugins.
- Dynamic-load protection by scanning C# string literals, with identifier-boundary
  matching and comment stripping. Shaders are matched on their declared name, as
  `Shader.Find` uses.
- Quarantine instead of deletion, with a manifest and an all-or-nothing restore
  verified by SHA-256.
- Broken-reference and orphaned-`.meta` detection.
- Confidence reporting; the tool refuses to act when it cannot prove non-reachability.
- Batch-mode entry point with report output and exit codes for CI.
- Protected-path globs.
