SafeSweep 1.0.0
Safe unused-asset auditing for Unity. Editor-only; nothing is added to your build.

QUICK START
  Window > SafeSweep > Project Audit  ->  Scan project

WHAT MAKES IT SAFE
  * Nothing is ever deleted. Unused assets move to a quarantine folder outside
    Assets/, with their .meta files, so GUIDs survive and a restore re-establishes
    every reference.
  * Restore validates every file, content hash included, and moves nothing unless
    all checks pass. There is no half-restored state.
  * Anything SafeSweep cannot prove is unused is reported as Uncertain and left
    alone. Doubt always wins.

ADD TO .gitignore
  SafeSweep_Quarantine/

FULL MANUAL
  Documentation/SafeSweep-Manual.md

REQUIREMENTS
  Unity 2019.4 or newer. No third-party dependencies.
