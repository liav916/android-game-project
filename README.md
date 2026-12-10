# SafeSweep

**Safe unused-asset auditing for Unity.** Finds assets your project no longer uses,
proves its reasoning, and never deletes anything.

> Status: built and verified, **not yet published**. See
> [`docs/02-LAUNCH-CHECKLIST.md`](docs/02-LAUNCH-CHECKLIST.md) for what remains.

---

## Why this product

Picked by market research, not preference. The Unity "project cleanup" niche has
**10+ paid competitors at $15–37** with substantial review counts — proof that
developers already pay for this. But their reviews describe the same failure, over
and over: the tools delete assets that are in use, offer no preview, and ship restore
paths that do not work.

The binding constraint in this market is **trust**, not features. That makes it a
correctness-engineering problem. Full analysis, scoring of 20 opportunities, and the
payment-rail constraints that shaped the decision:
[`docs/00-OPPORTUNITY-RESEARCH.md`](docs/00-OPPORTUNITY-RESEARCH.md).

## The safety model

Every asset gets one of three verdicts, and **only `Unused` is ever actionable**:

| Verdict | Meaning | Actionable |
|---|---|---|
| `Used` | Proven reachable from a root, with the reference chain shown | Never |
| `Unused` | Not reachable, and no rule raised a doubt | Only if you tick it |
| `Uncertain` | Not reachable, but removal cannot be proven safe | Never |

Three guarantees hold by construction:

1. **Nothing is ever deleted.** There is no delete path. Assets move out of `Assets/`
   with their `.meta` files, so GUIDs survive.
2. **Restore is all-or-nothing.** Every file is validated, content hash included,
   before anything moves. There is no half-restored state.
3. **Doubt wins.** Assets loaded via `Resources.Load`, `Shader.Find` or
   `SceneManager.LoadScene` are protected by scanning C# string literals, with
   identifier-boundary matching and comment stripping.

## Repository layout

```
unity/Assets/SafeSweep/     the shippable Unity package
  Core/                     the engine: pure C#, zero Unity references
  Editor/                   thin Unity adapter (window, AssetDatabase oracle, batch mode)
  Documentation/            user manual
dotnet/
  SafeSweep.Core/           compiles the Core sources above - no second copy
  SafeSweep.Core.Tests/     93 unit and safety-regression tests
  SafeSweep.Cli/            runs an audit with no Unity at all
  SafeSweep.UnityCompileCheck/  type-checks the editor layer against Unity API stubs
docs/                       research, listing copy, launch checklist
landing/                    landing page (GitHub Pages)
marketing/keyart/           Asset Store images at exact pixel sizes
tools/verify.sh             runs everything
```

### The architectural decision that makes this verifiable

A normal Unity asset cannot be tested without Unity. So the engine is **pure C# with
no Unity dependency**, pinned to `netstandard2.0` / `LangVersion 7.3`. That turns
"is this compatible with Unity 2019.4?" into a compile error rather than a surprise
during review — and it lets the whole engine be unit tested on plain .NET.

Unity enforces the same boundary from its side: `SafeSweep.Core.asmdef` sets
`noEngineReferences: true`.

A useful by-product: because the engine does not need Unity, it also runs in CI
without a Unity licence.

## Verify it yourself

```bash
./tools/verify.sh
```

```
1/5  Engine compiles as pure C# (netstandard2.0, LangVersion 7.3)   PASS
2/5  Unit and safety-regression suite                               PASS  93 tests
3/5  Unity editor layer type-checks against Unity's API             PASS
4/5  End-to-end audit on a generated project                        PASS
5/5  Quarantine deletes nothing; restore is byte-exact              PASS  49 files identical
```

Stage 4 generates a Unity project containing every trap documented in competitor
reviews — a URP pipeline asset reachable only through Project Settings, a disabled
build scene, assets loaded by string, a shader used via `Shader.Find`, a broken
reference, an orphaned `.meta` — and asserts the verdicts.

**What this does not prove:** the editor UI has never been run inside Unity, because
the build environment had none. Stage 3 compiles the editor sources against a
transcribed copy of Unity's API, which catches signature and syntax errors but cannot
catch a mis-transcription. Step 0 of the launch checklist covers that.

## Try the CLI

```bash
python3 tools/make_fixture_project.py /tmp/DemoProject
dotnet run --project dotnet/SafeSweep.Cli -- audit /tmp/DemoProject
dotnet run --project dotnet/SafeSweep.Cli -- explain /tmp/DemoProject Assets/Art/Hero_Albedo.png
```

```
Assets/Art/Hero_Albedo.png is kept because:
  Assets/Scenes/Main.unity
    -> Assets/Prefabs/Hero.prefab
      -> Assets/Art/Hero.mat
        -> Assets/Art/Hero_Albedo.png
```

## Documentation

- [Opportunity research & scoring](docs/00-OPPORTUNITY-RESEARCH.md)
- [Asset Store listing copy](docs/01-ASSET-STORE-LISTING.md)
- [Launch checklist](docs/02-LAUNCH-CHECKLIST.md)
- [User manual](unity/Assets/SafeSweep/Documentation/SafeSweep-Manual.md)
