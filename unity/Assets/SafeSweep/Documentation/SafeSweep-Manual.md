# SafeSweep — User Manual

Version 1.0.0 · Unity 2019.4 or newer · Editor-only

---

## What SafeSweep does

SafeSweep finds assets your project no longer uses, and **proves its reasoning before
anything moves**.

It is built around one idea: in a cleanup tool, a false positive is not an
inconvenience, it is data loss. So SafeSweep is deliberately cautious, and it shows
you its evidence.

### Three guarantees

1. **Nothing is ever deleted.** Unused assets are *moved* to a quarantine folder
   outside `Assets/`, together with their `.meta` files.
2. **Every restore is exact or it does not happen.** Restoring validates every file —
   including a SHA-256 content check — and moves nothing unless all checks pass.
   Because `.meta` files travel with their assets, GUIDs survive, so a restore
   re-establishes every existing reference rather than creating new assets.
3. **Doubt always wins.** If SafeSweep cannot *prove* an asset is unused, it reports
   it as **Uncertain** and leaves it alone.

---

## Quick start

1. `Window → SafeSweep → Project Audit`
2. Press **Scan project**. This is read-only; it never modifies anything.
3. Read the **Unused** tab. Click any asset to see the evidence on the right.
4. Tick what you want to remove and press **Move … to quarantine**.
5. Keep working. If anything is missing, open the **Restore** tab and press
   **Restore**.
6. Once you are confident, delete the quarantine folder yourself to reclaim the disk
   space. SafeSweep will not do that for you, by design.

---

## The three verdicts

| Verdict | Meaning | Can SafeSweep move it? |
|---|---|---|
| **Used** | Proven reachable from a root. The evidence panel shows the reference chain. | Never |
| **Unused** | Not reachable from any root, and no rule raised a doubt. | Yes, if you tick it |
| **Uncertain** | Not reachable, but something prevents proving it is safe to remove. | Never |

### What counts as a root

An asset is "used by definition" when it is:

- a scene **enabled** in Build Settings (a disabled entry is not in the build)
- inside a `Resources` folder — it ships and can be loaded by name
- inside `StreamingAssets` — copied into the build verbatim
- inside `Editor Default Resources` or `Gizmos` — Unity loads these by filename
- assigned to an **AssetBundle**
- referenced from **Project Settings** — this is what keeps a URP/HDRP pipeline
  asset, a quality tier, an input map or a splash image alive when nothing under
  `Assets/` points at it
- part of the **Addressables** configuration
- **C# source** — code references code with no serialized link, so reachability can
  never prove a script is dead. SafeSweep therefore never offers a `.cs` file.
- an assembly definition, `link.xml`, `csc.rsp`, a Gradle template or an
  `AndroidManifest.xml`
- anything under `Plugins`
- matched by one of your own protected paths (see Settings)

### What raises doubt

| Reason | Example |
|---|---|
| Name appears in a C# string literal | `Resources.Load("Enemies/Goblin")` |
| Shader's **declared** name appears in code | `Shader.Find("Custom/Water")` matches `Shader "Custom/Water"`, whatever the file is called |
| Scene name appears in code | `SceneManager.LoadScene("Level2")` |
| Unsupported asset type | an extension SafeSweep has no model for |
| Unreadable or binary-serialized file | see *Asset Serialization* below |
| No `.meta` file | the asset has no stable identity |

String-literal matching respects identifier boundaries, so an asset named `Hero` is
**not** held hostage by the literal `"Heroic deeds"`. Comments are stripped, so a
commented-out `Resources.Load("OldLogo")` does not protect `OldLogo.png`.

---

## Confidence

The summary bar reports **High** or **Degraded** confidence.

**Degraded** means SafeSweep cannot prove *anything* is unused, so it offers nothing
and refuses to move files. You will see this when running outside the Editor against
a project whose **Asset Serialization** is set to *Force Binary*: reference scanning
reads Unity's text format, and binary assets are opaque to it.

Inside the Editor this does not arise, because SafeSweep also consults Unity's
`AssetDatabase`, which resolves references inside binary assets, sub-assets and
importer settings.

If you hit degraded confidence in CI, either run the audit through Unity in batch
mode, or set *Edit → Project Settings → Editor → Asset Serialization* to **Force
Text** (which is also what you want for readable version-control diffs).

---

## Other findings

- **Broken references** — assets pointing at GUIDs no asset provides. Usually a file
  was deleted outside Unity, or a merge went wrong. References into packages and
  Unity's built-in resources are excluded.
- **Orphan `.meta` files** — `.meta` files whose asset is gone. Unity ignores them;
  they are safe to remove. Folder `.meta` files are correctly *not* treated as
  orphans.

---

## Settings

**Protected paths** — one glob per line; matching assets are always treated as used.
Supports `*` (within a path segment) and `**` (across segments).

```
Assets/ThirdParty/**
Assets/Art/Marketing/*.png
```

Use this for vendor SDKs, art you are about to wire up, or anything you simply do
not want the tool reasoning about.

**Quarantine folder** — created at the project root, *outside* `Assets/`, so
quarantined files genuinely leave the project. Default: `SafeSweep_Quarantine`.

Add it to your `.gitignore`:

```
SafeSweep_Quarantine/
```

---

## Continuous integration

SafeSweep can gate a pipeline. It writes a JSON or Markdown report and sets an exit
code.

```bash
Unity -batchmode -quit -projectPath . \
      -executeMethod SafeSweep.Editor.SafeSweepBatch.Audit \
      -safesweepJson audit.json \
      -safesweepMarkdown audit.md \
      -safesweepFailOn unused,missing-references
```

`-safesweepFailOn` accepts a comma-separated list of `unused`,
`missing-references`, `orphan-meta`, or `none` (the default — report only).

| Exit code | Meaning |
|---|---|
| 0 | clean, or nothing gated |
| 1 | gated findings present |
| 2 | degraded confidence |
| 3 | error |

A typical use is to fail a pull request on **broken references** only, and merely
report unused assets so the list stays visible without blocking anyone.

---

## Recovering by hand

You never need SafeSweep to get your files back. The quarantine folder mirrors your
project's structure, and `safesweep-manifest.json` lists every original path. Dragging
a folder back into place in your file manager works, because the `.meta` files are
right next to their assets.

---

## Does this shrink my build?

Usually **no**, and SafeSweep will not pretend otherwise.

Unity does not ship assets nothing references — with two exceptions: anything in
`Resources` or `StreamingAssets` is included whether referenced or not. So removing
unreferenced assets mainly buys you:

- a smaller repository and faster clones
- faster asset imports and shorter editor startup
- less clutter, so search and navigation actually work

If you want a **smaller build**, look at the assets that *do* ship: audit your
`Resources` folders (SafeSweep lists them as roots, which is a good prompt), and fix
texture compression and audio import settings.

---

## Limitations, stated plainly

- A script referenced only from other code cannot be proven dead, so SafeSweep never
  offers `.cs` files. It is not a dead-code tool.
- Assets addressed by a string assembled at runtime (`"Enemies/" + name`) cannot be
  resolved statically. SafeSweep sees the literal fragments and raises doubt on
  matches, but a fully dynamic key is unknowable. Treat `Resources` contents as
  roots, which it does.
- Reflection, `Type.GetType` and asset names built from data are outside static
  analysis. Use protected paths for these.
- SafeSweep reasons about `Assets/`. It never modifies anything in `Packages/`.

---

## Support

Questions, bug reports and false positives — especially false positives — are
welcome. A false positive is treated as a priority defect; please include the asset
path and what actually references it.
