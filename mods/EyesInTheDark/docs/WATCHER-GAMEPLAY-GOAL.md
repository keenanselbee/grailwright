Watcher gameplay goal
=====================

Implement and publish the approved watcher redesign in Eyes in the Dark 1.5.5.

Status
--------

Complete: implemented, locally verified and published to Nexus as 1.5.5.
Normal all-profile Vortex deployment is queued for when Vortex opens.
Native gameplay acceptance remains Pending in [TEST-MATRIX.md](TEST-MATRIX.md), W1-W8.

Behavior and ownership
----------------------

- Passive watching multiplies only new normal positive threat by 2 by default.
- The first deliberate pursuit uses one cached intimidation decision, with a
  default 50% chance at zero threat falling linearly to zero at maximum threat.
  Success commits safe off-camera retreat; attack or crowding can still provoke.
- An early player kill grants 5-10 threat relief once, without full recovery,
  pressure reset or the generic Wyrd-kill surcharge.
- Crossing the existing hidden aggression threshold can promote the exact actor
  through normal official selection, budget and lifecycle gates. Companion
  initialization rechecks admission before transferring ownership. Failed
  promotion retains the source watcher and cleans up new companions.
- Official rewards apply only after native combat confirmation. Source actors,
  descendants, save exclusions, borrowed-Hero exclusions and dawn departures
  remain tracked. No duplicate primary or primary teleport is introduced.
- Four Watchers settings are independent of presets. Schema 30 is unchanged;
  these additive settings participate in compatible previous-setting recovery.

Verification
------------

The 1.5.5 game-reference build, version consistency, threat, ambient, first-hunt,
catalog, pacing, dawn, gameplay preset, runtime hardening, config preservation
and config recovery contracts pass. The watcher executable harness passes 47
checks against actual runtime and gameplay code with native doubles. Existing
encounter ownership (including saves, summons and borrowed Heroes), native wave
gating, guard-awareness and acceptance contracts also pass. Changed document
links, Nexus ASCII/length constraints and diff whitespace checks pass. Release
identity and remote verification are recorded below. These checks do not
certify game animation, geometry, native AI scheduling or save restoration.

Publication
-----------

Published and verified on 2026-09-24 UTC at [Nexus](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/254).
Version, file description, changelog, full description and short description all
verify current. The stable short and file pitches were retained.

- Immutable Nexus version/file ID: `25280177505995`; Vortex file ID: `1739`.
- Retained archive: `.vdb/release-archives/eyesinthedark/1.5.5/Eyes in the Dark - Wyrdnight Overhaul 1.5.5.zip` (repository root relative), 169254 bytes.
- SHA-256: `8470f22c943e9f285889c1b99731cda2169a7cdb8334f073fafb43b1f5588b66`.
- Build ID: `75e0d4ccb34a4e40c9f4f380`.
- All-profile finish request: `c0eac7bf-a73e-4153-9f6c-176115e84e9e`.
- Stage, activation and deployment are pending; exact-release metadata promotion
  is `pending-stage`. Durable stage and release receipts are retained. This is
  a queued handoff, not verified installation or deployment.

The archive contains only the mod DLL, README and changelog under one
`EyesInTheDark/` folder. This goal document is repository-only. No native gameplay
result is inferred from compilation, fixture checks or successful publication.
