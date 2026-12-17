# Rest and refuge implementation goal

Status: implemented and published as 1.5.4 on 2026-09-23. The release file,
changelog and descriptions are verified current on Nexus. Normal all-profile
Vortex finalization and release promotion are queued; native in-game acceptance
remains Pending.

## Accepted outcome

Rest offers a way to avoid the dangerous Wyrdnight: take shelter indoors or
clear a dungeon, then camp and sleep through the dangerous hours. Existing
reachable inhabitants can interrupt rest. Clearing them removes Eyes' added
local danger while the place remains clear. Native respawns and quest changes
remain authoritative. Ordinary reviewed combat-door escapes preserve locks
and story restrictions.

The major description section will combine the existing rest discussion with
these additions under Rest and refuge. Vanilla protective barriers receive
only brief context. Add Interior Bonfire under Compatibility / Other mods,
describing indoor-camping overlap without claiming full functional replacement.

## Implementation boundaries

- Exact asset-reviewed scene catalog; reject unknown identities or changed flags.
- Preserve native placement geometry, inventory, upgrades and save lifecycle.
- Existing live actors only: correct scene domain, current hostility, native
  combat eligibility, physical visibility and connected nearby walkable nodes.
- No quest-presence activation, enemy spawning, teleportation, faction changes,
  actor cleanup ownership, or custom persistent save format.
- Separate local danger from outdoor Wyrd Threat and existing exposed-rest risk.
- Deterministic game-time risk windows; no fresh roll for opening the rest UI.
- Cap the native interruption-check horizon before its side effects; native
  earlier interruptions win. Revalidate after fade/UI/teleport protection ends.
- Preserve native travel requirements; no general combat reset or same-scene
  fast-travel exemption.
- Confined-room companion spawning/recall must not place actors through walls.
- Independent, explicitly ordered settings; additive settings retain schema 30.

## Evidence and verification

The static investigation is retained in
`.codex-temp/eitd-interior-research/RESEARCH.md`, including 296 scene addresses,
416 scene configurations, 877 portal components, and current camp templates.
Catalog entries are statically reviewed; native acceptance remains Pending
until observed. Tests must distinguish this boundary from executable policy,
patch, build, configuration, packaging and publishing checks.

## Implemented candidate

Version 1.5.4 adds five independent Rest and Refuge settings without changing
config schema 30. Indoor camping, local rest danger and ordinary combat-door
escape default to enabled. Chance defaults to 20% per eligible enemy per game
hour, with up to four contributors within 35 metres. All settings participate
in durable configuration preservation.

The supported catalog has 211 exact entries: 121 settlement interiors, 86
adventure interiors and four outdoor regions used for door pairing. Sarras
retains its authored no-Wyrdnight flag. See [SHELTER-LOCATIONS.csv](SHELTER-LOCATIONS.csv).
Classification identifies supported scene boundaries; both indoor kinds still
require current hostility and eligibility, rather than treating a house as
automatically safe or a dungeon as automatically dangerous.

The first screening excluded 16 boss/special scenes. Further conservative review
also excluded Afterimages (all three), BirthdayWishes, ChangeHeart,
GreatBeastSouvenir, KamelotSlave, KamelotSoldier, KingNoOne, OneAgainstTheTide,
Resistance, SarrasChapel, TheLongSwimHome, TricksterAndSympathy, VidarsRealm,
VoiceFromTheRift, WhatTheWaterGaveMe and WyrdOighreata. Their scene names and
scripted inhabitants warrant specific native quest testing before opting them
in. Absence from the catalog preserves native behavior, not a claim that those
scenes are inherently unsafe.

Live eligibility excludes unique/dialogue/story-on-death actors. Ordinary
actors without a quest presence are supported; any existing presence must be
attached and available. No dormant presence is activated. Direct reachability
requires physical visibility, nearby connected walkable nodes, a clear navigation
line, and no large height change. It intentionally does not recruit inhabitants
around corners or across long routes. At most 32 nearby candidates receive
navigation checks per rest request. Missing navigation does not prove clearance
and is not reported to the player as a safe-location certification.

The fixed 15-minute risk schedule is deterministic for an unchanged scene,
clock, eligible count and chance setting. A native interruption inside the
capped horizon wins. The same existing actor is revalidated after the clock
advance, fade, fireplace UI and teleport protection finish; invalidation cancels
the pending combat action without spawning a replacement or rewinding time.

Only the ordinary portable bonfire item and runtime camp template are opted in.
Indoor camp conversation and pet recall are suppressed to avoid native fixed
offsets placing companions through walls. Fast travel retains the native
open-world requirement. TravelAction's combat restriction is relaxed only for
ordinary outgoing doors between exact supported indoor and outdoor scenes,
without changing locks or portal overrides.

Policy/catalog (3,107 checks), runtime doubles (41 checks, including real Harmony
hook installation), existing cumulative outdoor rest, night state, runtime
hardening, applied presets and typed config recovery/preservation checks pass.
The 1.5.4 compile, version and package contracts pass. All new in-game acceptance rows in
[TEST-MATRIX.md](TEST-MATRIX.md) remain Pending; executable doubles cannot prove
Unity geometry, animation or save restoration. Preserve unrelated existing work
and immutable receipts.

## Released identity

- Nexus page: https://www.nexusmods.com/taintedgrailthefallofavalon/mods/254
- Immutable Nexus version ID: `25280177505994`; numeric file ID: `1738`.
- Exact retained archive: `.vdb/release-archives/eyesinthedark/1.5.4/Eyes in the Dark - Wyrdnight Overhaul 1.5.4.zip`.
- SHA-256: `558c0dbb3a0767fb3d8988a3c0efdd2d0fbd332d63597a9937e0f0b17c41c70b`.
- Build identity: `58a81536934b1eeec08049ac`.
- VDB all-profile finalization request: `069de00d-5504-4eaa-81df-05257b45f377`.
- At release verification, staging/activation/deployment were pending and
  promotion was `pending-stage`. No launch or polling was used to force Vortex.
- The archive contains only the DLL, README and changelog under EyesInTheDark;
  this status document and the native test matrix are repository-only.
