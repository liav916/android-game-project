# Handing this work to a local terminal session

The cloud session that built SafeSweep had no Unity Editor and no outbound network.
A session running on your own machine has both. That changes what is worth doing:
**the local session's job is to close the verification gap, not to write more code.**

## Before you start

```bash
git clone https://github.com/liav916/android-game-project.git
cd android-game-project
git checkout claude/wizardly-carson-2dvxkd
claude
```

Prerequisites on your machine:
- **Unity 2019.4 or newer** — the whole point of running locally.
- **.NET 8 SDK** — only needed for `tools/verify.sh`. Skip if you do not have it;
  the Unity check matters more.

---

## The prompt

Paste everything between the lines as your first message.

---

You are continuing work on a commercial Unity Editor tool called **SafeSweep**, in
this repository, on branch `claude/wizardly-carson-2dvxkd`. A previous session did
the market research, built it, and documented it. Read `README.md` and
`docs/02-LAUNCH-CHECKLIST.md` first, then this brief wins where they disagree.

**What SafeSweep is.** It finds unused assets in a Unity project and reports broken
references. Its entire commercial premise is *correctness and safety*: the niche has
10+ paid competitors at $15–37 whose reviews describe them deleting assets that were
in use. The product promise is three guarantees — nothing is ever deleted, restore is
all-or-nothing and byte-exact, and anything that cannot be *proven* unused is marked
Uncertain and left alone.

**The architecture, so you do not break it.** The engine in
`unity/Assets/SafeSweep/Core/` is pure C# with **zero Unity references**, pinned to
`netstandard2.0` / `LangVersion 7.3`. That is deliberate: it makes Unity 2019.4
compatibility a compile error instead of a review surprise, it lets the engine be
unit tested on plain .NET, and it lets the tool run in CI without a Unity licence.
`Core/SafeSweep.Core.asmdef` sets `noEngineReferences: true` to enforce it. Unity-only
code goes in `Editor/`, never in `Core/`.

**Your mission, in priority order.**

1. **Verify it inside Unity.** This is the one thing the previous session could not
   do, and nothing else matters until it is done. Create or open a Unity project
   (2019.4+), copy `unity/Assets/SafeSweep/` into its `Assets/`, and confirm the
   Console is **completely clean — zero errors and zero warnings**. A single warning
   is the most commonly reported Asset Store rejection cause. The editor layer was
   compiled against a hand-transcribed copy of Unity's API, so signature mistakes are
   possible and expected; fix them in `unity/Assets/SafeSweep/Editor/`.

2. **Drive the UI.** `Window → SafeSweep → Project Audit` → Scan project. Confirm
   every tab renders, selecting an asset shows its evidence, and the Restore tab lists
   quarantines. Report anything that looks wrong, cramped or confusing — you can see
   it and I cannot.

3. **Hunt false positives on a real project.** Work on a **copy** of one of my real
   Unity projects, never the original. Anything in the Unused list that is actually
   used is a **critical defect**, not an edge case: it is the exact failure that
   destroyed the competitors' reputations. For each one, find what really references
   it, add a failing test in `dotnet/SafeSweep.Core.Tests/SafetyRegressionTests.cs`
   that reproduces it, then fix the rule in `Core/`.

4. **Test the round trip for real.** Quarantine something, confirm it left `Assets/`
   and that Unity still compiles and plays, then restore it and confirm references
   re-established.

5. Only after 1–4 pass: run `./tools/verify.sh` and keep all 93 tests green.

**Rules.**
- Never spend money, buy anything, or create accounts. Ask me instead.
- Never publish, submit to the Asset Store, or post anything publicly without asking.
- Never work directly on a real project of mine — always a copy.
- Commit to branch `claude/wizardly-carson-2dvxkd`. Do not open a PR unless I ask.
- Do not tell me something is verified unless you actually ran it and saw it work.
  Say plainly what you did not check.
- Prefer fixing correctness over adding features. The tool's value is being right.

**Do not** rewrite the architecture, add third-party dependencies (zero dependencies
is a selling point and avoids Asset Store licence requirements), add Unity references
to `Core/`, or raise the C# language version.

Start by reading the repo, then tell me exactly what you need from me to get the
package open in Unity. Then work through the list above and report what passed, what
failed, and what you changed.

---

## Shorter variant

If you just want the Unity check done:

> This repo contains SafeSweep, a Unity Editor tool, on branch
> `claude/wizardly-carson-2dvxkd`. Read `README.md` and `docs/02-LAUNCH-CHECKLIST.md`.
> It has never been opened in Unity — the environment that built it had none. Your
> only job right now: get `unity/Assets/SafeSweep/` compiling in a Unity 2019.4+
> project with a completely clean Console (zero errors, zero warnings), then run
> `Window → SafeSweep → Project Audit` and tell me what works and what does not.
> Unity-only code belongs in `Editor/`; `Core/` must stay free of Unity references.
> Do not spend money, publish anything, or run the tool on a real project of mine
> except on a copy.

## Useful commands once you are there

```bash
./tools/verify.sh                       # full suite: build, 93 tests, end-to-end
dotnet test dotnet/SafeSweep.Core.Tests # tests only

# exercise the engine without Unity
python3 tools/make_fixture_project.py /tmp/DemoProject
dotnet run --project dotnet/SafeSweep.Cli -- audit /tmp/DemoProject
dotnet run --project dotnet/SafeSweep.Cli -- explain /tmp/DemoProject Assets/Art/Hero_Albedo.png

# audit one of your own projects, read-only, nothing is modified
dotnet run --project dotnet/SafeSweep.Cli -- audit /path/to/YourProject --markdown report.md
```

`audit` and `explain` never modify anything. Only `quarantine --yes` moves files, and
only ever into the quarantine folder.
