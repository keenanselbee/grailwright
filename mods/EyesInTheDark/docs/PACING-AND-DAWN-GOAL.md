Encounter pacing and dawn goal
==============================

Status: implemented and locally verified as 1.4.8 / schema 27 on 2026-09-17.
Native acceptance remains Pending in [TEST-MATRIX.md](TEST-MATRIX.md), J1-J10
and S25. No staging, deployment, publication or commits were performed.

Accepted changes
----------------

- Watchful baseline pressure 0.14, passive exposure 25 per night, kill relief 25.
- Credit actual sprint/fast-swim time including short bursts, without charging
  idle time or replaying time across loading and scene transitions.
- Kill/escape recovery: Uneasy 90/90, Watchful 60/90, Cursed 45/60 seconds.
- Request passive watcher handoff at 75 percent of ready hunt pressure.
- Resolve escaped hostile stalkers only when disengaged, distant and safely
  off-camera, including their owned descendants.
- Stop new encounter admission in the final 90 estimated real seconds of night;
  recheck before placement, including interrupted-rest placement.
- Dawn resets night pressure/threat but lets existing fights finish. Retain
  ownership and save exclusions until surviving actors can depart safely.
- Preserve regional/level safety, native automatic-wave suppression, source
  ownership, normal corpse/loot behavior and bounded sequential encounters.

Verification
------------

Exercise short movement bursts, real default full-night pacing, near-dawn
admission, engaged/visible/missing-camera cleanup, companions and descendants,
pause/load/scene/disable transitions, and compatible config recovery. Run the
affected executable/source contracts and a compile-only game-reference build.
Native navigation, combat and save round trips remain Pending until observed.

Local results
-------------

- Game-reference compile and mod-version consistency passed.
- Threat, first-hunt, encounter-pacing, applied-preset, curated-director,
  ambient, guard, beta-acceptance, runtime-hardening, rest-risk, night-state,
  world-timescale, visual, atmosphere and native automatic-spawn contracts passed.
- Shared configuration recovery and preservation contracts passed. Compatible
  customizations remain eligible; untouched defaults adopt schema 27 values.
- The real-Harmony encounter executable now tests actual departure source with
  native doubles: native/unowned rejection, combat and target retention,
  camera/view/bounds failure, continuous timing, pauses, living descendants of
  corpse roots, child-first cleanup, failed-discard backoff and lifecycle reset.
- Dawn orchestration contracts protect transfer rather than immediate discard,
  continued daytime ticking, occupied encounter lanes, interrupted-rest cutoff
  checks and forced lifecycle cleanup.
- The updated 512-night model (32 seeds/four regions/four scenarios) measured
  quiet/active-combat/frequent-combat/high-activity hunt means of
  0.88/0.84/0.66/2.00. Mean first placements among nights with hunts were
  285.9/314.4/376.9/168.8 seconds. Every modeled placement had more than 90
  estimated seconds remaining. High-activity placements averaged 167.5 seconds
  apart. Quiet nights without an official hunt fell from the prior model's
  roughly 30 percent to 12.5 percent; frequent-combat nights remain quieter
  because combat/grace still suspends pressure and late admission now stops.
- These simulations assume accepted scripted activity, successful terrain,
  25-second fights and no ambient occupancy. Native behavior is not inferred
  from these numbers. Additional pressure during unrelated combat was not added.
- Documentation links, 226 unique native matrix IDs and scoped whitespace
  validation passed. Existing unrelated repository edits were preserved.

Randomized outcomes extension (1.4.9)
-----------------------------------

- Official hunter kills roll 20-30 threat relief by default. Watchful recovery
  rolls 45-75 active seconds after a kill and 60-90 after escape. Uneasy uses
  75-90 for both; Cursed uses 45-60 and 60-75 respectively.
- Each outcome rolls once. Pauses and setting changes do not reroll it. Equal
  bounds give fixed outcomes; a maximum below its minimum uses the minimum.
- Schema 28 replaces the three fixed-outcome settings with explicit bounds.
  Their old customized values are skipped; unrelated compatible settings
  remain eligible for typed recovery.
- First-hunt randomized-outcome, gameplay-preset, pacing, shared configuration
  recovery/preservation, beta-acceptance, dawn orchestration and real-Harmony
  executable contracts passed, as did the game-reference build.
- The 512-night model retains quiet/active/frequent hunt means of 0.88/0.84/0.66;
  high activity now averages 1.99 hunts and 167.1 seconds between placements.
  These remain simulated results under the assumptions above.
- Native acceptance, including randomized-outcome check J11, remains Pending.

Release result (2026-09-17)
---------------------------

- Nexus page 254 now serves 1.4.9 as its active primary release (version ID
  25280177505960, game-scoped file 1704). File metadata, consolidated changelog,
  short description and full description are current; description save was
  read-verified.
- Exact archive SHA-256:
  8eabe8f8bd5b7d8edcb399a3ebb38754e8a2a354d27ba90959ae0968e1044028.
- Local Vortex finalization and promotion remain Pending: Vortex did not stay
  running and the bridge status is stale. Preserve finish request
  3fcb82ee-b21c-4fcf-9849-ed623de52de0 and stage receipt
  `.vdb/stage-receipts/eyesinthedark/1.4.9-b8ca5bccc45e322217731160.json`.
  Once the bridge is available, finish that exact request and retry
  `tools/Promote-VortexRelease.ps1 -Mod EyesInTheDark -Version 1.4.9`.
  Do not rebuild or upload another copy of this reserved release.

Admission cutoff adjustment (1.5.0)
----------------------------------

The new-encounter cutoff is now 60 estimated real seconds before dawn, reduced
from the 90 seconds recorded for the releases above. The same shared threshold
governs official hunts, ambient encounters and interrupted-rest placement.
Recovery ranges and safe departure of existing encounters are unchanged.
First-hunt boundary, encounter-pacing and dawn-lifecycle contracts passed, as
did the compile-only game-reference build. Native acceptance remains Pending.
Published to Nexus on 2026-09-17 as active primary 1.5.0 (version ID
25280177505961, game-scoped file 1705). The changelog and full description
reflect the 60-second cutoff; all Nexus surfaces verified current.
Local finalization is queued for when Vortex opens: request
60f605f6-4cd8-4aea-9f8b-208a3ad61af6, build ac30a53f4ee5914688c5474a.
Promotion remains pending-stage; after exact staging completes, use
`tools/Promote-VortexRelease.ps1 -Mod EyesInTheDark -Version 1.5.0`.
The retained archive SHA-256 is
3e0ff2a26134c543b8de5c891059c33261b2ac5066cb5eca95bc5f78aae60931.
