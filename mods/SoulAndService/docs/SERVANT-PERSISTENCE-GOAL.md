Servant Persistence Implementation Goal
=======================================

Status: 3.8.5 implemented, built, and staged. Deployment waits for the Grailwright profile to become active. Native validation remains pending.

Implement a narrow fix for transient servant-owned items leaking into native saves, re-enable Tibby, and prepare the resulting build for focused local testing. The user explicitly chose to allow Tibby again while testing. Do not describe the reported crash as fixed until a controlled load establishes that result.


Evidence and scope
------------------

The supplied AutoSave_23 has 15 active servant records and 85 saved items referring to their absent temporary copies. This includes eight items belonging to Tygor's copy and three belonging to Tibby's copy. Tibby's original source corpse and its separate inventory exist. The archive SHA-256 is `8e8dc9758a4c61094889ddab9c42647c4431eb781662056d4c2e989dae83e6b4`.

The mod excludes servant locations from native saving. Independently owned Item models do not inherit that exclusion. Native saving prepares models and writes their definitions before invoking GameplayMemory.OnBeforeSerialize, so the existing snapshot callback is too late to change model admission.

These facts explain the missing-model errors. Native item validation already rejects missing owners, so the fatal crash remains unproven. Tibby's hidden original corpse still has a separate native restoration path requiring testing. The save's Tibby transform and visual reference are plausible, and no direct saved attack-effect reference to its temporary copy was found.


Implementation contract
-----------------------

- Exclude transient servant-owned Item models before native save definitions are written. Their dependent elements must also be excluded consistently.
- Identify the actual servant instance and current item owner. Use existing reanimation and dependent-summon provenance; do not filter by Tibby/Tygor name, NPC template, or every unsaved NPC from other mods.
- Apply the same policy to initial reanimation, reconstruction, later-created equipment, and supported dependent summons.
- Preserve canonical source corpses, their loot, soul entitlements, and compact servant recovery records. Preserve items transferred into the player's inventory or another legitimate saved owner.
- Do not permanently mark every item that once belonged to a servant unsaved. Ownership changes must take effect on subsequent saves.
- Retain the current compact servant reconstruction design. Do not serialize full live servant copies to satisfy dangling references.
- Keep the implementation small and local to Soul and Service. Avoid a generic save-rewriting framework, broad reference suppression, unrelated patches, and a new player-facing configuration mode.
- Re-enable Tibby through the ordinary eligibility paths and align the roster tests and documentation. Mark native validation as pending; do not add an extra opt-in setting unless a concrete implementation constraint requires a new decision.


Work sequence
-------------

1. Review the current source and dirty work before editing. Confirm the installed native save API and the smallest compatible admission hook around model preparation. The rule must run before definitions and cover item children without relying on an untested preparation order.
2. Implement the owner-aware admission rule with bounded checks. Prefer existing provenance and lifecycle hooks over a second registry unless necessary for creation/reconstruction timing. Retain native behavior for unrelated objects.
3. Re-enable Tibby. Remove the 3.8.4 hard exclusion while preserving the original source recovery and single-source entitlement behavior. Update the owning support audit, validation notes, and focused test matrix.
4. Add meaningful regression coverage for save admission and ownership transitions. Keep source contracts only for their existing structural purpose; a text assertion is not proof of a safe serialized graph.
5. Run affected persistence, dependent-summon, corpse, portrait, and version checks and build. Finalize the next unused regular version only when the test package is ready; 3.8.5 is the expected next version if still unreserved. Update packaged notes and the repository version table together.
6. Stage the exact local test build through the documented Vortex finalization workflow and verify receipts. Preserve profile enabled/disabled states; record inactive-profile deployment as pending. No new Nexus publication is part of this planning request.
7. Carry out the manual cases below with the user. Record actual observations separately from automated checks. Keep a reproducible failure open rather than calling the reporter's crash resolved from clean build results.


Required verification
---------------------

| Case | Required result |
|---|---|
| Equipped ordinary servant, including Tygor | Temporary body, generated items, and item elements are absent from native definitions; no admitted reference points to that known excluded copy |
| Original source corpse | Same source identity, original loot, and soul entitlement remain saved |
| Item transferred to hero or a legitimate saved owner | Item remains in the save and survives reload |
| Equipment generated after initial spawn | New temporary items receive the same save policy |
| Reconstructed servant and dependent summons | Same exclusion as initial creation; no item accumulation across repeated cycles |
| Unrelated NPCs, ordinary native summons, and player inventory | Existing native saving is preserved outside the targeted ownership policy |
| Save failure or interrupted preparation | No stale temporary flag causes later item loss |
| Tibby Claim, corpse reanimation, and Raise All | Allowed again under normal costs, capacity, and entitlement rules |
| Tibby killed but never claimed | Cold reload validates the original corpse path independently |
| Tibby active, dismissed, killed, and moved between scenes | Source recovery, inventory, rank/health, and service state remain consistent without duplicate bodies or loot |
| Another managed miniboss | Control for the shared corpse-retention design |
| Reporter save on an untouched backup/copy | Capture the actual failure stage; prevention alone is not assumed to repair old records |

For native acceptance, test both same-process quickload and full process exit/restart. A successful first load must be followed by saving and another cold reload. Include saves immediately after spawn and combat, and after effects expire. Use disposable test saves or copies; never overwrite the reporter's original or the user's only recoverable saves.

If reporter-save repair becomes necessary, treat it as a separate controlled experiment. The original eight-item Tygor finding was incomplete: any proposed cleanup must consider the full verified servant cluster and preserve canonical inventories. Do not delete every unresolved owner found by a ZIP scan.


Completion and reporting
------------------------

- [x] Scoped admission fix implemented and reviewed.
- [x] Tibby re-enabled; support documentation and focused cases agree.
- [x] Relevant automated checks and build pass, including behavioral save-admission coverage.
- [x] Exact local test package staged; eligible deployment verified or concrete profile/game waiting reason recorded.
- [ ] Required manual cases recorded in [TEST-MATRIX.md](TEST-MATRIX.md), with failures and unavailable evidence retained accurately.
- [ ] Final report distinguishes the implemented prevention, local deployment, native validation, and any unresolved reporter crash.

The implementation goal remains active until its required work is complete. A missing manual result is pending evidence, not a pass. Commits, Nexus publication, blanket save repair, and unrelated Vortex changes are outside this goal.


Implementation evidence (2026-09-13 UTC)
--------------------------------------

`TransientServantSaveRuntime` filters native model admission after preparation and before definitions. Weak instance markers cover initial copies, reconstructed copies, and dependent summons; current ownership determines item and nested-element admission. Items receive no permanent exclusion flag. The creation path marks the copy before native world registration. Tibby uses the ordinary eligibility paths again.

Passed: the real-Harmony CLR4 save-admission executable, Restoring Order and Summoner executable checks, Soulforged and Soul Salvage contracts, miniboss corpse and portrait contracts, version consistency, the canonical 3.8.5 build, and whitespace validation. The save fixture links production admission code and exercises the native-shaped private setter, parent-element admission, definitions and ownership references, reverse preparation order, late equipment, reconstruction markers, child/grandchild provenance, legitimate transfers, native rejection, and interrupted preparation. It is not a native game serializer or a gameplay reload test.

The exact package is retained at `.vdb/release-archives/soulandservice/3.8.5/Soul and Service - Summon Overhaul 3.8.5.zip`, SHA-256 `4f7f082c9736d855f707efe15cf66a0da85f837b88a9bd8de3b9a9ce1fce2954`. VDB request `7f9727c8-b2fb-4655-a2cf-b357327046e8`, build `e1cdea1e7f7e898a71f4d8bf`, confirms staging completed. The active Test profile has no Soul and Service selection and was skipped. Grailwright retains enabled intent and waits because it is inactive; no profile was switched. Deployment is not yet verified.

Next: activate Grailwright in Vortex and let its pending finalization deploy before launching. On disposable saves, carry out SAS-SMOKE-80 (Tibby eligibility and lifecycle, including an unclaimed-corpse control) and SAS-SMOKE-81 (shared equipment and dependent-summon persistence). Record startup version 3.8.5, same-session and cold reload outcomes, then inspect the resulting native save and logs. Both cases remain Not run. The reporter's fatal crash and repair of existing saves remain unverified.
