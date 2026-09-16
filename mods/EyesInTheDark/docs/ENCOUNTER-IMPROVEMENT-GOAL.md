Encounter variety and pacing goal
=================================

Status: complete. Version 1.4.7 is published and its VDB release promotion is
verified. Native play acceptance remains explicitly Pending in TEST-MATRIX.md.
The user authorized implementation,
incremental audits, release finalization, and the Nexus file and description
update. Existing uncommitted compatibility work is the starting baseline.

Problem and boundaries
----------------------

Native automatic Wyrdspawn can dominate a night while unrelated combat and
Eyes' passive stalkers prevent official pressure from advancing. Regional
level/cost filters, residual budgets and placement failures can further reduce
the variety actually encountered. This is a supported explanation of the
reported experience, not a confirmed diagnosis of the reporter's session.

Keep normal world/quest spawners, the soul-progression HeroWyrdStalker, native
protection, exact actor ownership, atomic placement, save exclusions, borrowed
character suspension and zero-cost failures. Do not change live saves, add a
second roaming simulation, remove level safety, or delete native actors.

Implementation sequence
-----------------------

1. Preserve pressure across temporary combat interruptions with fresh warnings
   and post-combat breathing room. Accumulate behind a passive watcher; request
   retreat once ready, and place only after camera-safe handoff. Hostile actors
   retain the lane until their normal resolution.
2. Give recoverable placement failures bounded pressure-preserving retries and
   backoff. Only genuine template failures count toward session rejection.
3. Gate only BaseLocationSpawner.CanSpawnWyrdSpawns while the enabled director
   owns a supported, ordinary outdoor session. Preserve the getter's native
   false result and fall back to native admission when ownership is unavailable.
   Do not replace WyrdSpawnTemplate or skip OnNightChange wholesale.
4. Prefer affordable regional profiles and alternate recent primary profiles
   where possible. Avoid spending residual budgets on repeated fallback-only
   hunts. Tune group affordability and default pressure together, retaining
   safe solo starts and elite opt-in.
5. Add seeded full-night simulations, recovery/handoff/native-gate coverage,
   and review changes against the preserved starting snapshot. Update owning
   design, configuration schema, presets, version, player docs and matrix.
6. Run affected and dependent contracts and build. Audit the final payload,
   stage once through VDB, publish those exact bytes and approved Nexus copy,
   and verify remote file/version/descriptions and VDB promotion.

Acceptance and evidence
-----------------------

- Quiet, active and high-threat simulated nights have measured encounter
  counts, variety, budget use and intervals; finite tests cover several seeds,
  regions and player levels. These are model evidence, not native play results.
- Combat/protection/pause, watcher handoff, terrain failure, invalid template,
  dawn/load, insufficient budget and empty regional pools remain bounded.
- Native automatic-spawn control admits original behavior when disabled,
  unsupported, borrowed or unavailable; unrelated native systems stay intact.
- Existing save/summon/guard compatibility contracts and actual-game linkage
  remain required. Manual game checks stay Pending until genuinely observed.
- No commits, pushes, unrelated changes, historical package cleanup or direct
  edits to live game files are authorized by this goal. Normal VDB profile
  finalization is included in the authorized release workflow.

Audit log
---------

- Initial review: ordinary combat already preserves roaming pressure; warning
  cancellation halves it and placement failure erases it. Passive watcher
  lifetime does not guarantee release. The installed native assembly confirms
  a specific automatic Wyrdspawn admission getter separate from the
  soul-progression stalker. Idealized passive-only default pressure is about
  0.44 against a minimum target of 0.85 before interruption or watcher blocking.
- First implementation audit: pressure now accumulates behind passive watchers,
  combat retains earned readiness, two retries use increasing delays, and only
  resolution/missing-NPC failures can blacklist templates. Interrupted-rest
  handoff was corrected to stop deleting the current watcher. Paused runtime
  progression is explicitly gated after lifecycle validity checks.
- Handoff safety decision: a ready hunt requests continuous native retreat and
  can clear at 25 metres off-camera. There is deliberately no unconditional
  discard timeout for a visible/trapped watcher and no overlapping hostile
  fallback. Readiness is retained while waiting; this conditional liveness
  limit must remain visible in documentation and native tests.
- Regional costs retain their reviewed safety values. Preset budgets become
  36/52/72 and Watchful pressure becomes 0.07/0.60/0.14; companion chance rises
  to 0.75. Genuine below-floor fallback and solo starts remain. Minimum regional
  affordability now gates pressure, avoiding repeated empty-pool retries.
- Initial game-reference compilation passed. Shared configuration recovery
  and preservation contracts passed, as did the existing real-Harmony encounter
  compatibility executable. No native play result is inferred from these.
- Final source audit compared this change with the preserved pre-task snapshot,
  keeping the earlier compatibility work intact. The 1.4.7 game-reference build
  passed. Documentation links and all 212 unique matrix IDs were checked;
  handoff acceptance uses F21 without renumbering existing rows.
- The real-Harmony automatic-spawn fixture verifies native true/false results,
  ownership, release/unpatch, callback failure and bounded logging. Native Flee
  inspection confirms continuous path refresh after successful paths; terrain
  failure remains within the documented conditional handoff limitation.
- The first pacing harness was rejected as release evidence because its fixed
  night length, instantaneous kills and shortened recovery did not represent
  defaults. The replacement uses live threat, dynamic night progression and
  default recovery, with explicit environmental assumptions.
- The final model passed 32 seeds across Horns level 4, Cuanacht level 20,
  Forlorn level 30 and Sarras level 30 for each of four Watchful scenarios
  (512 modeled nights). Quiet/active-combat/frequent-combat scenarios averaged
  0.70/0.84/0.83 official hunts. The high-activity scenario reached 100 threat
  and averaged 2.00 hunts (range 1-3), 640.5 seconds, 45.02 budget spent and
  207.1 seconds between placements where multiple hunts occurred. Of its
  256 hunts, 247 had regional leads and 92 had companions, across 28 primary
  profiles. Activity streams, 25-second kills and unrestricted terrain are
  explicit model assumptions; watcher handoff is tested separately. These
  figures do not predict an individual player's session or native navigation.
- Affected director, ambient, catalog, preset, beta, visual, guard, rest,
  runtime-hardening, threat and timescale contracts passed, as did shared
  configuration recovery/preservation and the encounter/native-gate executables.
  Nexus metadata validation passed. Schema-25-to-26 in-game recovery remains
  Pending; generic executable recovery and source capture contracts cover the
  preservation mechanism, not an observed native configuration upgrade.
- Release preflight refreshed the live Nexus group to 1.4.5 and accepted the
  reviewed consolidation through 1.4.7. The final three-file archive was
  reserved with SHA-256
  `8767966b5004e16eabc869c1b95c3b7b311a354ef604b9ecfce0506a79f05bc8`
  (143,455 bytes), VDB build `7a6d4b41cac6d92af94d33bf`, finish request
  `170f5e26-400f-4c8f-9e4f-8a31bd1d0787`. These packaged bytes are immutable.
  Final documentation validation covers 213 unique matrix IDs, including
  loading/travel/borrowed ownership acceptance E36.
- Release completed on 2026-09-16. Nexus page 254, group 7744134 now serves
  primary file 1686 at immutable version ID 25280177505942. A fresh V3 read
  confirmed 1.4.7. Short/full descriptions were saved and read back through the
  repository's browser workflow. The approved file pitch and consolidated
  changelog have successful protocol-write evidence; a separate fresh UI read
  was unavailable (no computer-use browser provider; public web access failed).
  All five local Nexus comparison surfaces report current, preserving their
  distinct verified-read or verified-write evidence types.
- VDB finish request 170f5e26-400f-4c8f-9e4f-8a31bd1d0787 completed for the
  exact reserved build. Both registered profiles had Eyes absent/disabled, so
  activation stayed unchanged and no deployment was requested. Promotion
  5f36b996-9dce-419e-ac4e-6c478c53c6d5 completed with archive ID XQknfen0H
  and verified publication. The authoritative bridge receipt is completed;
  its earlier local stage snapshot still contains the original pending summary.
  Vortex startup required clearing inherited ELECTRON_RUN_AS_NODE only for
  its child launch; the parent environment was restored. No package rebuild
  or duplicate release was needed. Release-receipt contracts passed.
