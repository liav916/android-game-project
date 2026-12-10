# Unity Asset Store listing — ready to paste

Everything below is draft copy for the Publisher Portal. **Verify current field limits
and image specs in the portal itself** — Unity changes them, and I could not reach
`assetstore.unity.com` from the build environment to confirm.

---

## Package name / title

> **SafeSweep — Safe Project Cleaner: Unused Assets, Broken References, Reversible**

Asset Store titles are a major search surface, so it carries the terms buyers type
("project cleaner", "unused assets", "broken references") while leading with the
differentiator. Shorter fallback if the field is tight:

> **SafeSweep — Safe Unused Asset Finder & Project Cleaner**

## Category

`Tools → Utilities` (where every direct competitor sits).

## Price

**Recommended: $24.99.**

Reasoning from the competitor set surveyed on 2026-12-10: Asset Usage Finder $25
(59 reviews), Asset Cleaner PRO $30 (46 reviews, 5★), Fixify PRO $34.99 (8),
Asset Hunter PRO €36.80 (74). The $4.99–$9.99 entrants have ~0–1 reviews.

- Pricing at **$24.99** sits at parity with the most-reviewed tool and below the
  category leader, which supports a quality positioning. In developer tools, pricing
  far below the field signals low quality rather than value.
- Consider a **launch discount to $19.99 for the first 60 days**. As a new publisher
  with no reviews, the scarce resource is social proof, not margin. Discounts also
  get surface area in Asset Store promotions.
- At $24.99 you receive 70% = **$17.49 per sale**. First $10 milestone = one sale.
  $100/month ≈ 6 sales. $500/month ≈ 29 sales.

Do not launch free. A free tool in this category attracts support load with no
revenue and makes a later paid launch harder.

## Short description (summary field)

> Find the assets your project no longer uses — with proof. SafeSweep never deletes
> anything, shows you the reference chain behind every verdict, and refuses to act on
> anything it cannot prove is unused.

## Long description

```
Clean up your Unity project without the fear.

SafeSweep finds assets your project no longer uses, shows you exactly why it reached
every conclusion, and never deletes a single file.

It is built around one idea: in a cleanup tool, a false positive is not an
inconvenience — it is data loss.


THREE GUARANTEES

• Nothing is ever deleted.
  Unused assets are MOVED out of Assets/ into a quarantine folder, together with
  their .meta files. SafeSweep has no delete path at all. You empty the folder
  yourself, when you are ready.

• Restore is exact, or it does not run.
  Restoring validates every file first — content hash included — and moves nothing
  unless all checks pass. There is no half-restored state. Because .meta files travel
  with their assets, GUIDs survive, so a restore re-establishes every existing
  reference instead of creating new assets.

• Doubt always wins.
  Anything SafeSweep cannot prove is unused is reported as Uncertain, with the
  specific reason, and left alone.


EVERY ASSET GETS A VERDICT AND A REASON

  Used        Proven reachable from a root. The window shows the full reference
              chain keeping it alive.
  Unused      Not reachable from any root, and no rule raised a doubt.
  Uncertain   Not reachable, but something prevents proving removal is safe.

Only Unused is ever actionable, and only for the items you tick.


THE CASES THAT CATCH OTHER TOOLS OUT

• Build Settings scenes — enabled entries are roots; disabled ones are not, so a
  scene you removed from the build can still be found.
• Project Settings references — URP/HDRP pipeline and renderer assets, quality tiers,
  input maps, icons and splash images are referenced from nowhere inside Assets/.
  They stay alive, and so does everything beneath them.
• Dynamic loads — your C# string literals are scanned, so Resources.Load("Enemies/Goblin")
  protects that asset. Matching respects identifier boundaries, so "Heroic deeds" does
  not protect Hero.png, and a commented-out load protects nothing.
• Shader.Find — shaders are matched on their DECLARED name, not their filename.
• Resources and StreamingAssets — always roots; Unity ships them regardless.
• AssetBundles and Addressables — bundle assignments and Addressables groups honoured.
• Scripts — code references code with no serialized link, so a .cs file can never be
  proven dead. SafeSweep never offers one.
• Importer-level references — a model's material remapping lives in the .meta file.
  Those count.
• Plugins, assembly definitions, link.xml, Gradle templates and manifests — left alone.
• Binary serialization — if references genuinely cannot be read, SafeSweep reports
  DEGRADED CONFIDENCE and offers nothing, rather than declaring your project unused.

It also finds broken references pointing at GUIDs nothing provides, and orphaned
.meta files.


RUNS IN CI

Batch mode writes a JSON or Markdown report and sets an exit code, so an audit can
gate a pull request:

  Unity -batchmode -quit -projectPath . \
        -executeMethod SafeSweep.Editor.SafeSweepBatch.Audit \
        -safesweepJson audit.json \
        -safesweepFailOn missing-references

Exit 0 clean, 1 gated findings, 2 degraded confidence, 3 error.


WHAT SAFESWEEP WILL NOT DO

You are deciding whether to trust this with your project, so here are its limits
before you buy.

• It probably will not shrink your build. Unity does not ship assets nothing
  references — except Resources and StreamingAssets, which ship regardless. What you
  actually gain is a smaller repository, faster imports and editor startup, and a
  project you can navigate. For a smaller build, fix texture compression and audio
  import settings on the assets that DO ship.
• It is not a dead-code tool. Scripts are never offered for removal.
• Asset keys assembled at runtime, reflection and Type.GetType are outside static
  analysis. Protected-path globs exist for exactly those cases.
• It reasons about Assets/ and never modifies anything in Packages/.


TECHNICAL

• Unity 2019.4 or newer.
• Editor-only. Nothing compiles into your player build.
• No third-party dependencies, no network access, no analytics. Nothing phones home.
• Full C# source included.
• Reference lookups are cached; scanning is read-only and reports progress.


SUPPORT

False positives are treated as priority defects, not edge cases. If SafeSweep ever
flags something your project uses, report it with the asset path and what references
it, and it will be fixed.
```

## Key images

Generated at exact pixel sizes in `marketing/keyart/`:

| File | Size | Typical use |
|---|---|---|
| `key-art-860x389.png` | 860 × 389 | key art |
| `card-420x280.png` | 420 × 280 | card / search result |
| `cover-1950x1300.png` | 1950 × 1300 | cover |
| `social-1200x630.png` | 1200 × 630 | social preview |
| `icon-160x160.png` | 160 × 160 | icon |

Re-render any size after editing `marketing/keyart-template.html`:

```bash
cd marketing && node render-keyart.js
```

## Tags / keywords

`unused assets`, `project cleaner`, `cleanup`, `optimization`, `asset management`,
`missing references`, `broken references`, `dependencies`, `editor tool`,
`utility`, `workflow`, `CI`, `project size`, `refactoring`, `audit`

## Fields the portal will also ask for

- **Publisher name** — your choice; it appears on the listing.
- **Publisher website** — required in practice; new publishers have been rejected for
  lacking a professional web presence. Use the GitHub Pages URL from the launch
  checklist.
- **Support email** — a real address you read.
- **Supported Unity versions** — claim **2019.4 and up**. The engine is pinned to
  `netstandard2.0` / C# 7.3 to make that true by construction, but only claim versions
  you have actually opened the package in.
