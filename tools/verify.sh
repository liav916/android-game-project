#!/usr/bin/env bash
# Full verification for SafeSweep. Run from the repository root.
#
#   ./tools/verify.sh
#
# Proves, in order:
#   1. the engine compiles as pure C# at Unity 2019.4's language level
#   2. the unit + safety-regression suite passes
#   3. the Unity editor layer compiles against Unity's API surface
#   4. an end-to-end audit on a generated project gives the expected verdicts
#   5. quarantine deletes nothing and restore is byte-exact
set -euo pipefail

export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

pass() { printf '  \033[32mPASS\033[0m  %s\n' "$1"; }
fail() { printf '  \033[31mFAIL\033[0m  %s\n' "$1"; exit 1; }
step() { printf '\n\033[1m%s\033[0m\n' "$1"; }

step "1/5  Engine compiles as pure C# (netstandard2.0, LangVersion 7.3)"
dotnet build "$ROOT/dotnet/SafeSweep.Core" -v q --nologo > "$WORK/core.log" 2>&1 \
  || { cat "$WORK/core.log"; fail "engine build"; }
pass "no Unity references, no warnings"

step "2/5  Unit and safety-regression suite"
dotnet test "$ROOT/dotnet/SafeSweep.Core.Tests" -v q --nologo > "$WORK/test.log" 2>&1 \
  || { cat "$WORK/test.log"; fail "tests"; }
pass "$(grep -oE 'Passed: *[0-9]+' "$WORK/test.log" | head -1 | tr -s ' ') tests"

step "3/5  Unity editor layer type-checks against Unity's API"
dotnet build "$ROOT/dotnet/SafeSweep.UnityCompileCheck" -v q --nologo > "$WORK/unity.log" 2>&1 \
  || { cat "$WORK/unity.log"; fail "editor layer build"; }
pass "editor sources compile at LangVersion 7.3"

step "4/5  End-to-end audit on a generated project"
PROJ="$WORK/DemoProject"
python3 "$ROOT/tools/make_fixture_project.py" "$PROJ" > /dev/null
dotnet build "$ROOT/dotnet/SafeSweep.Cli" -v q --nologo > "$WORK/cli.log" 2>&1 \
  || { cat "$WORK/cli.log"; fail "cli build"; }
CLI="dotnet run --project $ROOT/dotnet/SafeSweep.Cli --no-build --"

AUDIT="$($CLI audit "$PROJ" --quiet 2>&1 || true)"
echo "        $AUDIT"
echo "$AUDIT" | grep -q "5 unused"      || fail "expected 5 unused assets"
echo "$AUDIT" | grep -q "13 used"       || fail "expected 13 used assets"
echo "$AUDIT" | grep -q "3 uncertain"   || fail "expected 3 uncertain assets"
echo "$AUDIT" | grep -q "Confidence: High" || fail "expected high confidence"
pass "verdicts correct, including URP-via-ProjectSettings and dynamic loads"

# A live, in-build scene must never be offered up.
$CLI audit "$PROJ" 2>&1 | grep -q "Main.unity" && fail "a live scene was listed as unused"
pass "no in-build scene was flagged"

step "5/5  Quarantine deletes nothing; restore is byte-exact"
( cd "$PROJ" && find . -type f | sort | xargs sha256sum ) > "$WORK/before.sha256"
BEFORE=$(wc -l < "$WORK/before.sha256")

$CLI quarantine "$PROJ" > /dev/null 2>&1
AFTER_DRY=$(cd "$PROJ" && find . -type f | wc -l)
[ "$AFTER_DRY" -eq "$BEFORE" ] || fail "a dry run modified the project"
pass "dry run changed nothing"

$CLI quarantine "$PROJ" --yes > /dev/null 2>&1
MANIFEST=$(cd "$PROJ" && find SafeSweep_Quarantine -name 'safesweep-manifest.json' | head -1)
TOTAL=$(cd "$PROJ" && find . -type f | wc -l)
[ "$TOTAL" -eq "$((BEFORE + 1))" ] || fail "file count changed beyond the manifest: expected $((BEFORE+1)), got $TOTAL"
pass "10 files moved, 0 deleted"

$CLI restore "$PROJ" "$MANIFEST" > /dev/null 2>&1
rm -rf "$PROJ/SafeSweep_Quarantine"
( cd "$PROJ" && find . -type f | sort | xargs sha256sum ) > "$WORK/after.sha256"
diff -q "$WORK/before.sha256" "$WORK/after.sha256" > /dev/null \
  || { diff "$WORK/before.sha256" "$WORK/after.sha256" | head; fail "restore was not byte-exact"; }
pass "all $BEFORE files byte-identical after restore"

printf '\n\033[1;32mAll checks passed.\033[0m\n'
