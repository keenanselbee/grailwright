# Compatibility hardening audit — completed

This is the historical record of the local EITD 1.4.6 / SAS 3.8.8 hardening
work, based on EITD 1.4.5 (including the user's visual tuning) and SAS 3.8.7.
Implementation, automated verification and audit completed on 2026-09-16.
No deployment, publication, commit or live-save change was performed.

Current compatibility rules belong to [COMPATIBILITY.md](COMPATIBILITY.md).
Current candidate versions, release gates and in-game results belong to
[TEST-MATRIX.md](TEST-MATRIX.md). Update those documents as behaviour or
acceptance changes; this record does not duplicate their ongoing status.

## Work completed

The change added exact transient-save ownership, native descendant cleanup,
optional SAS passive-stalker targeting, player-owned summon attribution, exact
unsaved guard relationships and borrowed-character suspension. It removed
Barnaclator from the pursuing roster and preserved the hostile-stalker distance
policy. Existing visual tuning and the short/file description pitches were kept.

Installed Mono 1.25 inspection resolved all 49 selected actor templates, 33
fighting styles and 92 referenced combat-behaviour assets. The Tidewraith's
Floatling configuration and native limitations are recorded in the owning
compatibility document.

## Verification recorded at completion

Passed: all 15 EITD source/model contracts; the real-Harmony encounter fixture;
SAS summoner executable and command contracts; Steel and Bone ownership
executable; config recovery/preservation; both version/DLL consistency and Nexus
metadata checks; both compile-only builds; whitespace and local-link checks.

Three unrelated failures reproduced on isolated, unmodified HEAD files:

- `Test-SpiritualitySummoningContracts.ps1` required stale version 3.6.5.
- `Test-NecromanticProgressionContracts.ps1` failed its high-soul-pool source check.
- `Test-ConfigOrderingContracts.ps1` failed ReferenceCreatureSpawner's
  `TrackedUsesDiagnosticBridge` ordering metadata.

The shared config scripts needed an explicit `-RepositoryRoot` under the local
Windows PowerShell host. Native release acceptance was pending at completion;
fixtures did not establish actual save/load, quests, navigation, rendering or
balance results.

## Audit corrections

Forced cleanup was corrected to visit descendants after native parent discard
and to attempt siblings and parents despite an individual failure. The visual
contract's literal CRLF escape was replaced with a line-ending-independent
argument check. No shared helper, balance multiplier or live game file changed.
