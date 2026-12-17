Non-Grailwright Mod Update Plan
===============================

Updated November 7, 2026. The user subsequently enabled the newer third-party
packages and ran the game. The 18:10 UTC log confirms the expected updates,
successful Wyrd Sight Addon 1.2.9 and Steel and Bone 4.8.4 initialization, and
the removal of the old Combat Mod. Glorious UI 1.7.8 remains absent from that
run. BetterLOD is now loaded, contrary to the earlier baseline exclusion.
See [current repair status](halloween-compatibility-repair-status.md) for the
lighting/audio candidates, refined third-party findings, and remaining tests.
Earlier disabled-state snapshots below are historical; they do not describe
the user's current enabled profile. Three optional candidates remain held.

The objective is to bring every identified, applicable third-party package to its
verified current Mono release, retain packages already current, explicitly hold
unavailable or ambiguous packages, and prepare a controlled first updated-game
test. Updating a package does not mean enabling it or certifying compatibility.


Three-mod implementation result, 7 November 2026
------------------------------------------------

| Mod | Disabled candidate | Completed repair | Verification |
| --- | --- | --- | --- |
| KS Wyrd Sight Addon | 1.2.9 | Validated inspected old/new parent controls; raw/effective state distinction; native side effects and auxiliary keys; bounded ownership cleanup and diagnostics. | 57 executable assertions, actual 1.2.0/1.3.0 parent metadata checks, canonical build, version consistency, and exact staged/archive payload comparison passed. |
| Steel and Bone | 4.8.4 | Shared icon/text collector integration, guarded legacy fallback, typed stamina/count handling, and nested temporary-value restoration preserving original list identity. | Executable production callbacks with real Harmony, actual Better UI 1.1.0/1.0.2 reflection, difficulty contracts, canonical build, version consistency, and exact staged/archive payload comparison passed. |
| Glorious UI | 1.7.8 | Ownership guards on both shared Better UI wheel writers, including independent refreshes; optional discovery/installation failure isolation and owned cleanup. | 20 real Harmony executable checks, actual updated-parent metadata, Sensible Rest Menu contracts, independent source review, canonical build, version consistency, and exact staged/archive payload comparison passed. |

Final VDB readback reports three additional installed packages and preserves all
712 pre-existing mod records. All three registered profiles' selections are
unchanged. The Grailwright profile has zero enabled mods. All 7,203 config files,
deployment ownership, and existing live documentation links are unchanged; no
DLLs are present in live plugins or patchers. No activation, deployment, game
launch, Nexus publication, commit, or push was performed. No config schema or
default-setting reset was introduced by these repairs.

The exact immutable packages and receipts are retained under `.vdb`, with
local-only verification in `.codex-temp/three-mod-compatibility-20261107-01/`.
The latter includes before/after state, package hashes, stage logs, and the
pre-task main-owned file snapshots. See its `RETENTION.txt` for reproduction
and retention boundaries. Approximately 4.1 MiB of failed test-host scratch
remains because automatic approval review blocked cleanup; the causes were
classified and subsequent supported tests passed. This retained scratch is not
part of any mod package.

Gameplay acceptance remains separate: all added manual matrix rows are marked
Not run. Optional Better UI extra-page/tool-wheel coexistence, actual visual
refresh timing, and the separately planned lighting repairs are not certified
by these automated results. Grail Floating Text's existing three-setting warning
remains valid; no extra GFT code change or package was needed for this repair.


Installed-package integration review, 7 November 2026
-----------------------------------------------------

The preceding static audit identified the following repair requirements; its
findings are retained below, with implementation outcomes above.

Fresh VDB 1.2.9 readback confirms the nine exact Nexus page/file identities in
state `installed`, with no enabled selections in the Grailwright profile. Every
staged file matches its accepted install-plan manifest, and the retained archives
match their recorded hashes. The live plugin and patcher directories contain no
DLLs. This pass reused the completed installations instead of importing duplicate
copies; it did not enable, deploy, launch, or change configs. Earlier versions
remain available for rollback.

Better UI 1.1.0 is included: its old dangling README link was quarantined during
the preceding readiness repair. The stray live Versatile Weapons link was also
quarantined then; its retained target was 0.7.6, not the local 0.9.7 candidate.

| Updated package | Grailwright integration finding | Required action before acceptance |
| --- | --- | --- |
| Better Movement 1.3.2 | KS Better Movement Addon 0.2.7 retains matching parent config, mobility patch types, speed/dash getters, stamina wrappers, FOV behavior, and encumbrance refresh. Current game slide-hook signatures also match. | No parent-driven code change demonstrated. Test combat tiers, stamina/FOV, dash state after load, sliding, and surface audio. |
| Wyrd Sight 1.3.0 | KS Wyrd Sight Addon 1.2.8 requires removed toggle/state members and exits before pulse or quest-giver initialization. | Update the parent adapter and test ownership, state-change side effects, native auxiliary keys, fading, and quest highlighting. |
| Better UI 1.1.0 | Its new default icon overlays bypass Steel and Bone's patched text helper. Its loadout-wheel postfix can overwrite Glorious UI virtual-slot presentation using native loadout indices. | Update Steel and Bone's effect-collection integration and protect Glorious-owned wheel proxies from the competing writer. Test both icon/text overlays and virtual loadouts. |
| Glowing Ores 1.0.3 | No direct Grailwright dependency found. Mining-location hooks and separately named ore lights do not target No Player Light's exact HeroLight object. | No required code change demonstrated. Test ore brightness, harvesting, and shadow/fog interaction with the lighting group. |
| Visible Sheathed Gear package 1.0.1a | Inspected Versatile Weapons reflected socket, field, offset, and refresh contracts remain present. The new parent uses `CharacterHandBase.HideWeapon(Hero.HideWeaponData)`, matching the current game, instead of the old failing `OnHideWeapons` hook. | No adapter change demonstrated. Test draw/sheath, grip transitions, outfit/equipment swaps, and save/load. Matching hooks do not certify visuals. |
| FoA Mod Manager package 19, plugin 0.6.66 | The public static parameterless `FoAModManagerApi.Refresh` and reflected display/order/visibility metadata remain compatible with shared recovery and five preset-refresh owners. | No required code change demonstrated. Test preset value refresh, previous-settings import, setting visibility/order, and controller/menu input. |
| Immersive Footsteps package 4, plugin 0.4.2 | It replaces a specific FMOD audio call for native hero footsteps. Ambush Integrity and Steel and Bone change AI noise separately; KS Better Movement uses separate slide-audio channels. No competing Grailwright patch of that FMOD overload was found. | No required code change demonstrated. Test surface changes, crouching/armor, audible footsteps versus AI hearing, sliding, and native fallback. |
| Avalon Optimized bundle 2.4 | No direct Grailwright parent API dependency found. Tooltip deferral, crafting/loot batching, fog rate limits, and vegetation shadows overlap observable behavior. | No definite repair established. Test descriptions after load, inventory/stash/hold input, and lighting transitions. Resolve component selection before activation; BetterLOD remains excluded. |
| Block with Spell in Offhand package 1, plugin 2.0.0 | Its six inspected game-hook signatures match. No authored dependency uses either old/new plugin identity. Its block-stats postfix and Versatile Weapons converge for supported melee-grip cases regardless of their order. | No required code change demonstrated. Keep the old Combat Mod DLL disabled; test both input modes, stamina/parry, block stats, and grip-mode coexistence. Preserve the separate config rather than copying obsolete keys. |

### Required Grailwright changes

1. **KS Wyrd Sight Addon:** replace the assumption that every parent exposes
   `ToggleWyrdSight`, `IsToggledOn`, and `IsToggleTargetOn`. Version 1.3.0 instead
   has raw `_toggledOn` and effective `IsOn`, which also depends on the retained
   master `Enabled` setting. A validated adapter must reproduce native
   Wyrdnight, evaluator invalidation, and optional notification side effects;
   simply renaming the property would corrupt toggle ownership. Preserve
   supported older-parent behavior, external toggles, pulse extension, scene
   cleanup, and the parent's other hotkeys. See
   [parent resolution](../mods/KSAddons/KSWyrdSightAddon/src/WyrdSightAddon.cs).
2. **Steel and Bone:** the old `GetConsumableEffect(Item, bool)` wrapper still
   exists, but Better UI's new inventory and wheel icon paths call
   `GetEffects(Item, bool)` directly. They therefore miss the temporary adjusted
   health/duration values and appended stamina display provided by Steel and
   Bone. Integrate at the new shared effect collector, with transactional
   restoration and one stamina addition, while retaining a guarded legacy
   wrapper path. Test text and icon modes to prevent double application. See
   [food overlay integration](../mods/SteelAndBone/src/DifficultyOverhaul.cs).
3. **Glorious UI:** Better UI's `VCQuickLoadout.Refresh` postfix still runs when
   Glorious skips the original method after painting a virtual slot. It can
   replace those icons from native `LoadoutIndex`; cloned Glorious proxies
   retain their source index. The existing three Better UI setting exclusions
   do not guard this new write. Add narrowly owned coexistence handling for
   Glorious proxies while preserving ordinary native loadouts. Visible timing
   and refresh persistence still require gameplay confirmation. Review the
   existing compatibility advice and Grail Floating Text warnings alongside the
   chosen ownership fix. See
   [wheel proxy integration](../mods/GloriousUI/src/GloriousUI.cs).

These are update-integration findings, separate from the already recorded
[lighting repair work](lighting-addon-update-compatibility-plan.md). The
All Lights scene-getter failure remains outstanding; Contact Shadows and Better
Volumetric Fog still require reproduction. No newer native lighting package was
installed by this pass. Unavailable upstream identities and the optional
summon/bonfire packages retain their held status.

### Verification limits and retained evidence

This review compared actual installed vendor DLLs, authored source, and selected
current-game signatures without loading the plugins. Archive identity,
installation payload checks, the movement metadata assertions, and the focused
slide-audio source-routing contract passed. No authored mod was rebuilt and no
gameplay result is claimed. Static contract matches are candidates for testing,
not blanket 1.31 compatibility approval.

Avalon Optimized's installed bundle contains all four DLLs, including BetterLOD;
the entire bundle is disabled. Excluding BetterLOD from a future test requires an
explicit component-selection step, not simply enabling the bundle. The current
render config keeps world/local fog removal off and rate-limits fog updates to
0.5 seconds. Treat visual changes as configuration/interaction questions until
a concrete code defect is established. Preserve the existing Mono x64 loader.

Local-only evidence is retained under
`.codex-temp/updated-parent-audit-20261107-01/`,
`.codex-temp/updated-parent-audit-movement-20261107/`, and
`.codex-temp/updated-parent-audit-equipment-20261107/`. It includes exact DLL
hashes, read-only VDB inventories, accepted-plan comparisons, focused source
references, and decompilations needed for the follow-up repairs. These files are
research evidence, not production inputs or published third-party source.


Three-mod implementation plan, 7 November 2026
------------------------------------------------

Original approved plan, retained for traceability. Implementation, focused
automated verification, builds, and disabled staging are now complete as recorded
above. Gameplay acceptance remains pending. Keep every mod disabled until the
user requests activation/testing; the original planned sequence follows.

### 1. Establish the exact starting state

Reuse the installed-package audit and its retained DLL hashes. Before editing,
capture the current source and build identities of the three authored mods,
including existing uncommitted work. Recheck only changed inputs. Preserve
original parent DLLs, prior authored packages, configs, and Vortex selections.
Use current Mono game references and the documented per-mod build locks.

Keep these as optional parent integrations using validated reflection where
appropriate; do not copy vendor implementations or introduce vendor binaries
into production packages. Prefer ordinary defaults and the existing diagnostic
controls. No config schema reset is expected because these repairs do not
require changing setting names, types, meanings, or defaults.

### 2. Repair KS Wyrd Sight Addon first

Create a small parent adapter in the addon's own source. Resolve and validate one
complete supported contract before patching input or creating dependent runtime
objects. Retain the old method/property adapter for verified older parents, and
add the inspected 1.3.0 contract: raw `_toggledOn`, effective `IsOn`,
`UpdateWyrdnight`, evaluator `NotifyChanged`, and the native notification path.
Check static/instance shape, parameter and return types, and required config
entries, not just member names or the displayed parent version.

Route existing pulse start, extension, expiry, external-toggle detection, and
quest-giver gating through that adapter. Preserve the distinction between raw
toggle ownership and effective activity while the parent's master switch is off.
An owned transition must respect the current Hero guard and reproduce the
parent's Wyrdnight, glow invalidation, and configured notification side effects.
Preserve illegal-item and diagnostic hotkeys when intercepting the highlight
key. Do not turn off a state the addon did not acquire or take ownership merely
because an external parent toggle is already on.

Keep logical pulse expiry separate from the parent's four-second visual fade.
Clean up owned pulses, callbacks, and quest highlights on disable, scene changes,
and unload. Unknown or partially matching contracts must leave the parent's own
controls functional, keep unsupported addon behavior inactive, and produce one
actionable diagnostic without repeated per-frame failures.

Add a focused executable adapter/lifecycle harness and a new authored test
matrix; this addon currently has neither a tools directory nor its own matrix.
Cover both supported API shapes, missing/wrong signatures, no Hero, parent
disabled with raw toggle on, start-enabled state, external ownership, repeated
pulses, expiry retry, exception cleanup, and preservation of auxiliary keys.
Validate the selected bindings against the actual retained parent DLLs as well.

### 3. Update Steel and Bone's Better UI food integration

Move the new-parent integration to
`ConsumableEffectHelper.GetEffects(Item, bool)`, which feeds both icons and text.
Validate the collection element, constructor, fields, `EffectKind.Stamina`, and
effect-count property before installing the adapter. Keep the existing legacy
wrapper adapter only when the supported old parent lacks the new collector;
do not install both routes over the same new-parent call chain.

Reuse the current food calculations. Apply temporary health/duration overrides
around collection generation, restore original values on success or exception,
and add exactly one typed stamina effect when the current rules require it.
Keep the count consistent with the final collection. Account for nested or
reentrant calls so cleanup never restores another invocation's state. Preserve
native potion and nonfood results and return the original behavior when Steel
and Bone's relevant features are disabled.

Add executable coverage for icons and text sharing one collector, legacy text
fallback, temporary-value restoration, exception and nested-call paths, zero
stamina rate, live multiplier changes, nonfood/potions, and no duplicate effect
or count drift. Extend the existing food display smoke checks in
[Steel and Bone's matrix](../mods/SteelAndBone/docs/TEST-MATRIX.md).

### 4. Protect Glorious UI's virtual wheel ownership

Use Glorious's actual active proxy registry to decide which options it owns;
do not rely on names, copied native indices, or a global Better UI disable.
The preferred repair is a validated optional guard on Better UI's
`ApplyWheelIcons(VCQuickLoadout)` and `RestoreSlotLocals(VCQuickLoadout)` helpers.
Skip these writes only while Glorious owns that exact option, and let the
existing Glorious proxy renderer supply its virtual items and placement.

Guard both entry points: Better UI calls the helpers from its
`VCQuickLoadout.Refresh` patches and another wheel-refresh loop. A last postfix
on `VCQuickLoadout.Refresh` alone therefore cannot cover all competing writes.
Inspect the remaining hide/show paths while implementing this narrow boundary;
do not suppress ordinary native options or rewrite other Better UI features.

When Glorious relinquishes ownership, Better UI's normal path must resume.
Install and remove only the compatibility patches owned by this integration.
Validate exact helper signatures before patching; if a future parent changes the
contract, report that wheel coexistence is unsupported rather than silently
claiming it is fixed. Do not disable the third-party plugin globally.

Add executable tests with native and registered virtual options, copied native
indices, both refresh entry points, both patch orders, ownership toggles,
destroyed/rebuilt proxies, and missing/changed helper contracts. Add matrix rows
for all six distinct loadouts, empty hands, bow/ammo, dual wield, spell offhand,
hover/selection, repeated refresh, save/load, and keyboard/controller input.
Test Better UI's optional extra pages and tool wheel separately; their broader
coexistence is not established by fixing the icon writer. Update the existing
three-setting advice and review Grail Floating Text's related messages against
the implemented behavior, without expanding into an unrelated UI redesign.

### 5. Validate, version, and prepare disabled packages

Run the new behavior harnesses and directly affected existing contracts, then
build each mod with `tools/Build-Mod.ps1` against current game references. Inspect
the compiled parent bindings; a successful build alone cannot prove reflected
API compatibility. Verify old supported parent, inspected updated parent,
parent absent, and unsupported parent cases. Run expanded config recovery checks
only if the implementation actually changes that shared behavior or schema.

Before packaging, resolve current reservations and assign new immutable versions.
The next candidates from the inspected manifests are Wyrd Sight Addon 1.2.9,
Steel and Bone 4.8.4, and Glorious UI 1.7.8; these are proposals, not reserved or
published releases. Advance further if any candidate already identifies different
staged bytes. Update each version's manifest/assembly metadata, README,
changelog, relevant compatibility copy, and root README row together. Run the
documented version consistency and package checks.

During the later authorized implementation, stage only the final verified
packages through VDB using `-StageToVortex -StageOnly`, preserving all prior
versions and every profile's selections. Verify disabled state, exact staged
payloads, and unchanged live plugin/patcher directories. Record build and stage
receipts separately from gameplay acceptance. Nexus publication remains a
separate step after the final candidate and its verification scope are reviewed.

### 6. Keep gameplay acceptance explicit

After the user requests activation/testing, use a controlled profile and test
each repaired integration independently before combining all three. Wyrd tests
must distinguish logical state, visual fade, and quest highlighting. Food tests
must compare numbers and icons with actual consumption and active effects.
Wheel tests must compare displayed items, selected slot, and equipped items
after every refresh route. Preserve normal settings and bounded diagnostics;
record startup and gameplay outcomes independently.

Completion of implementation means all three repairs have focused passing
checks, successful builds, coherent versions/docs, and verified disabled VDB
packages. Completion of compatibility acceptance additionally requires those
gameplay checks. Supporting later upstream versions means admitting validated
compatible contracts and adapting when they change; it is not a promise that
arbitrary future parent updates will work automatically. The separate lighting
plan is unchanged.


Historical preparation results, 7 November 2026
----------------------------------------------

The user authorized execution, requested VDB, and then asked to prepare the
downloads before adding third-party installation support to VDB. Preparation
does not mean these packages are installed. The installed VDB 1.2.4 reports no
archive-import capability; its prepared-build path remains unsuitable for
adopting third-party packages. No Vortex selections, staging payloads, game
files, or configs were changed during this acquisition pass.

The completed official archives below have passed archive SHA-256/size verification
and comparison of every contained file against the Nexus manifest. DLL
metadata was read statically, without loading plugins. Package labels and
embedded plugin versions are recorded separately.

| Package | Nexus file | Embedded plugin version | Preparation |
| --- | --- | --- | --- |
| Better Movement | 1921 | 1.3.2 | Verified; not installed. |
| Wyrd Sight | 1918 | 1.3.0 | Verified; not installed. |
| Better UI | 1928 | 1.1.0 | Verified; supersedes the now-archived planned file 1925. |
| Glowing Ores | 1913 | 1.0.3 | Verified; not installed. |
| Visible Sheathed Gear | 1789 | VSG 1.0.0; bundled PICT 1.0.0 | Verified package label 1.0.1a; retain the complete asset tree. |
| FoA Mod Manager | 1723 | 0.6.66 | Verified package label 19; not installed. |
| Block with Spell in Offhand | 1474 | 2.0.0 | Verified package label 1; replacement migration remains required. |
| Avalon Optimized | 1786 | Load 0.4.28; Optimizer 1.8.7; Render 0.9.9; BetterLOD 2.6.17 | Verified bundle 2.4; keep BetterLOD disabled. |
| Avalon Summons | 1402 | 0.1.0 | Verified package label 5; optional candidate, not installed. |
| Better Summons 3 | 1848 | 3.1.20 | Verified package label 1.3; optional candidate, not installed. |
| Interior Bonfire | 1923 | 1.0.1 | Verified optional candidate; not installed. |
| Immersive Footsteps | 1446 | 0.4.2 | Verified package label 4; audio is embedded in the 851 MB DLL. |

The three optional candidates above were acquired for review. Their absence
from the inspected staging folders prevents claiming a staged-version upgrade;
their installation and activation remain separate choices. Already-current
packages and the twelve unavailable identities retain their earlier dispositions.

Avalon Optimized's API dependency points to a BepInEx **x86** file, whereas the
author description explicitly requires BepInEx 5 **x64** and Mono. Do not follow
that dependency automatically. Its DLLs and FoA Mod Manager reference BepInEx
5.4.23.5, while the earlier loader baseline was 5.4.23.3; an assembly reference
alone does not establish a minimum working loader version. Resolve actual
requirements and startup results before activation; preserve the existing loader.
No downloaded archive contains a replacement loader or game
config.ini. VSG's required PICT is bundled; PICT's Avalon Mod Manager dependency
is soft. Keep all original vendor bytes and optional-component decisions.

The last fresh VDB readback reported the Grailwright profile and zero active mods.
Closeout readback is stale, with its last observation at 04:10:58 UTC; it does not
verify current live selections. This pass issued no VDB mutation requests.
The lone live Versatile Weapons DLL has SHA-256
`60cbf0a36ab64ff167282a1de8a211365bfbc023a661216517efd9663a4f11eb`.
It matches two older retained staging payloads, including the folder labelled
0.7.6, and none of the five inspected VDB-owned builds. The previously observed
deployment manifests are now absent at the plugins root. Matching bytes alone
do not establish current deployment ownership; leave the file intact pending a
supported ownership/removal workflow. A clean baseline is not yet verified.

Execution evidence and original vendor archives are retained locally under
`.codex-temp/non-grailwright-update-execution-20261107-01/`. Its
`archive-inspection.json` records complete file hashes, plugin GUIDs, references,
and file-specific dependency declarations; individual download receipts record
archive identities and explicitly distinguish acquisition from installation.
`prepared-imports.json` lists the twelve exact archives, versions, hashes, and
installation constraints; it is an inventory, not an executable VDB request.
The complete archives total 652,813,062 bytes (about 623 MiB), mostly Footsteps.
Three superseded partial transfers totaling 735,533,752 bytes were removed after
complete verification; their classifications and original receipts were retained.
All thirteen previously prepared config files still matched their recorded hashes
when checked during this pass. No game session or compatibility test was run.


Current state and evidence
---------------------------

Steam has completed Mono build `26298687`; the prior installed build was
`25629220`. During this planning pass, the fresh VDB snapshot reports Tainted
Grail active with profile `Grailwright` (`k8cKjFZe0`) and zero active mods.
The live plugins directory contains one remaining DLL:
`VersatileWeapons/VersatileWeapons.dll`. BepInEx core is still present. Do not
assume that an empty enabled list is equivalent to an empty deployed directory.
Investigate the remaining file's deployment ownership before baseline testing;
its existence does not authorize deleting an authored build.

The [preflight audit](halloween-1-31-first-launch-preflight.md) captured the
previously deployed set and compared current Nexus file manifests against DLL
hashes. Reuse those same-day observations rather than repeating successful
queries unnecessarily. This pass also inspected ten previously retained,
disabled third-party page identities. Across the two passes, 52 unique Nexus
pages were inspected: 40 returned listings and 12 returned HTTP 403. These are
page counts, not plugin counts; one package can contain many plugins.

The targeted diagnostic setup has already been applied and backed up separately:
normal gameplay test overrides are off, targeted logs are on, and diagnostic
screen messages are off. This plan preserves that preparation. The old preflight
document describes the earlier snapshot, including its then-incomplete Steam
update; it is not a statement of the current deployment state.


1. Freeze identities and decide the intended enabled set
--------------------------------------------------------

Capture the current profile's complete installed-package inventory, disabled
states, conflict rules, selected variants, deployment types, and retained archive
identities through supported Vortex tools. Record the earlier enabled set from
the preserved deployment manifest as a reference, not permission to restore it
automatically. Do not change the separate Test profile or another game's profile.

For each third-party package, record Nexus page, file group, exact file-version
ID, game-scoped file ID, archive hash, installed file hashes, plugin GUID/version,
assembly identity, loader/runtime, and dependency declarations. Retained folder
names and embedded plugin versions may not equal Nexus package version labels.
Match identity before comparing versions, especially for renamed packages.

Classify every inventory row as Update, Current, Verify, Wrong runtime, Optional
retained, or Unidentified. Keep older disabled versions as rollback history,
not additional independent mods to activate. The retained local Hide HUD Hotkey
Prompts Test package has no established upstream identity in this audit; leave
it disabled pending provenance review rather than finding a similarly named mod.

Reconcile the remaining live Versatile Weapons DLL against both deployment
manifests, the retained build, and its recorded hash. Use the supported Vortex
deployment/reconciliation workflow when ownership is established. Do not delete
files directly, purge every game, reset all profiles, or overwrite Vortex state.
An unowned leftover requires an exact reviewed disposition before removal.

Exit gate: each current package and leftover file has an owner and intended
status. No unintended plugin remains active for the selected baseline.


2. Update the previously used packages
--------------------------------------

The following eight candidates had changed installed DLLs against the current
official Mono manifests in the preflight. Revalidate the selected file immediately
before download/install; these are observed targets, not permanent pins.

| Mod | Previous plugin version | Observed target | Nexus page / file ID | Notes |
| --- | --- | --- | --- | --- |
| Better Movement | 1.3.0 | 1.3.2 | [102](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/102?tab=files) / 1921 | Retest KS slide/combat hooks. |
| Wyrd Sight | 1.2.0 | 1.3.0 | [94](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/94?tab=files) / 1918 | Retest KS quest/pulse/outline integration. |
| Better UI | 1.0.2 | 1.0.6 | [111](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/111?tab=files) / 1925 | Test inventory, resource HUD, and other UI mods together. |
| Glowing Ores | 1.0.2 | 1.0.3 | [227](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/227?tab=files) / 1913 | Verify ordinary and Sarras node glow. |
| Visible Sheathed Gear | 1.0.0 | 1.0.1a | [255](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/255?tab=files) / 1789 | Verify the existing hide-weapon error and Versatile Weapons integration. |
| FoA Mod Manager | 0.6.62 | Package 19 | [167](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/167?tab=files) / 1723 | Mono file; preserve profiles and input bindings. |
| Immersive Footsteps | 0.4.1 | Package 4 | [257](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/257?tab=files) / 1446 | Verify playback and optional manager controls. |
| Avalon Optimized | Load 0.4.8; Optimizer 1.7.3; Render 0.9.0 | Bundle 2.4 | [286](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/286?tab=files) / 1786 | Keep BetterLOD disabled; do not blindly replace the game's updated config.ini with an old optional optimization file. |

A ninth package needs an explicit replacement migration:
[Block with Spell in Offhand](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/204?tab=files),
page 204 / file 1474, package label 1. The author explicitly replaces the old
`TaintedGrailCombatMod.dll` with `BlockwSpellinOffhand.dll` and renames its config
to `ludachris.blockwspellinoffhand.cfg`. Retain the old package disabled for
rollback. Do not deploy both DLLs, mechanically copy obsolete config keys, or
interpret package label 1 as a downgrade from plugin version 1.1.0.

The eight targets are confirmed different downloads, not confirmed cures for
every old error. Capture the new embedded plugin versions from the verified
archives; do not infer them from numeric file labels such as 19 or 4.


3. Review the previously dormant library
----------------------------------------

These packages were retained in Vortex before the broad disable operation but
were not in the prior deployed DLL baseline. Compare their staged bytes with the
chosen current file before deciding whether installation is necessary. They stay
disabled even if updated successfully.

| Retained package | Observed current offering | Disposition |
| --- | --- | --- |
| [Avalon Summons](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/249?tab=files) | Package 5, file 1402 | Update candidate; confirm Mono dependencies and consider overlap with Soul and Service before activation. |
| [Better Summons 3](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/288?tab=files) | 1.3, file 1848 | Update candidate; verify current summon hooks and choose deliberately whether it belongs with the intended summon setup. |
| [Interior Bonfire](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/314?tab=files) | 1.0.1, file 1923 | Update candidate; verify rest/level-up behavior and Eyes shelter/rest interaction separately. |
| [Main Menu Music Mod](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/304?tab=files) | 1.1.0, file 1463 | Check retained hash; do not activate alongside King's Elegy without a deliberate overlap decision. |
| [Tainted Framework](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/312?tab=files) | Package 1, file 1519 | The description covers both runtimes. Inspect actual contents and exact dependent requirements; do not infer that the retained file belongs in this Mono setup from the page title. |
| [Wyrd Hunt](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/201?tab=files) | Original WyrdHunt package 6/file 1133; custom-creatures Mono file 1655; WyrdWhispers submod file 1668; separate IL2CPP file | Preserve the intended variant. A newer custom-creature file or submod is not automatically the successor to the old package. Review dependencies and overlap with Eyes before activation. |

Avalon Companions (177), Avalon Human Companions (199), Better Summon (125), and
Magic Tweaks (180) returned HTTP 403 during this supplemental inspection. Keep
their retained versions disabled and mark their upstream update status Verify.
Multiple retained Magic Tweaks versions are rollback history, not separate
activation targets. Do not assume Better Summons 3 is a verified migration path
for Better Summon solely from the similar name.


4. Retain current files and hold unresolved packages
---------------------------------------------------

Do not reinstall identical DLLs just to make the update list shorter. The earlier
manifest comparison found current enabled components in Control and Menu Tweaks
(all 19 used DLLs), Avalon Core, Avalon Cheat Panel, Tainted Interface, Tainted
Music, Avalon Stash, Hold to Steal, Skills Uncapped, The Missing Pebbles, Tainted
Texture Budget, Calm Deaths, Improved Inventory, Less Hold Time, Light Control,
Persistent Corpses, Fishing Multiplier, Mining Multiplier, Woodcutting Multiplier,
and Visible First Person Body. Check complete package assets when revalidating;
the earlier comparison specifically established DLL identity.

The same applies to the existing Mono releases of All Lights Cast Shadows,
Contact Shadows, Better Volumetric Fog, Global Illumination, and Animation
Framerate Unlock. There is no newer native lighting fix in the inspected file
listings. Keep known-risk lighting groups out of the ordinary baseline until
their focused startup test; continue the
[lighting compatibility plan](lighting-addon-update-compatibility-plan.md) for
demonstrated failures. Do not equate Current with Compatible.

The loader listing remains BepInEx 5.4.23.3. Verify its deployed core identity
and successful startup; do not replace it with BepInEx 6/IL2CPP, or install a
second bundled loader from a mod archive. Check top-level native/config payloads
before allowing any archive to replace game-wide files.

The following previously used pages remain unavailable to the current API
inspection: Tainted Economy (197), Avalon AI FoA Host (220), Crime and Consequences
(185), True Third Person (188), Avalon Exceptions (216), Merchant Stock Tweaks
(179), Tainted Diagnostic Tool (182), and QuickAuto Save Slots (122). Together
with the four dormant pages above, these are 12 unresolved identities.

Use a normal authorized Nexus read to resolve availability during execution.
If it remains unavailable, retain the last-known package disabled, record the
reason, and continue independent work. Cached search results, mirrors, and HTTP
403 responses do not establish a current release or a replacement. Historical
rename hints for Avalon Exceptions require identity verification before use.

Avalon AI previously failed for missing dependencies. Do not activate six large
gameplay systems simply to satisfy its loader message. Resolve whether the user
actually wants that ecosystem. Likewise, a bundled
`AvalonProgressionCore.Abstractions.dll` under Crime and Consequences is not a
reason to install or overwrite it with the standalone Progression Core package.


5. Acquire and install through supported Vortex workflows
---------------------------------------------------------

For each applicable target, read the author requirements and file-specific
dependency declarations, select the exact Mono file, and record the page/file
identity and version. Use the existing Nexus Automation inspector/downloader or
normal Nexus/Vortex download integration. Keep credentials in the environment;
do not record signed download URLs or bypass access restrictions.

Verify archive hash and manifest, inspect the complete package layout, and reject
wrong-runtime payloads or unexpected game-root replacements. Retain the original
archive and its Nexus metadata. Do not repack vendor files, rename vendor versions,
combine unrelated mods, publish mirrors, or reuse an old filename for new bytes.

Import archives through Vortex's supported installer and retain the chosen game
and Nexus source metadata. Check the resulting deployment type and root so
`BepInEx/plugins` is not accidentally nested twice. The existing Grailwright VDB
prepared-directory release path is for authored packages, not a general archive
installer; do not register third-party packages as Grailwright builds to bypass
installation. Never write Vortex state or staging directly.

After every import/update, verify that the target remains disabled in the
Grailwright profile and other profiles remain unchanged. Some installers may
offer activation; decline it during this phase. Keep old versions disabled for
rollback. Preserve optional component choices, especially disabled BetterLOD and
unused Control and Menu Tweaks components. Do not enable new submods merely
because they are present in the archive.

For normal gameplay defaults, use the new mod's documented default settings or
preset after backing up its previous config, and keep the targeted diagnostic
exceptions already prepared for Grailwright. Do not delete the entire config
directory. Preserve key bindings, accessibility choices, assets, profiles, and
save data unless an explicit per-mod migration requires a reviewed change.
Check that config schema recovery does not re-enable old gameplay test overrides.

Exit gate for each package: exact target acquired, archive and contents verified,
correctly installed but disabled, old version retained, configuration migration
classified, dependencies resolved or explicitly held, and no live deployment
claimed merely from successful installation.

Recommended later VDB work: add a distinct third-party archive-import operation
that calls Vortex's normal installer, rather than treating upstream packages as
authored builds. Preview the exact game, archive hash, Nexus page/file identity,
installed sibling, installer options, and target profile. Install disabled without
deployment by default, preserve other profiles and retained versions, and verify
identity, type, layout, and disabled state afterward. Installer prompts, ambiguous
metadata, unsupported options, and partial results must remain visible rather
than being guessed or reported as success. Do not auto-install dependencies.
Keep downloading, installing, selecting a version, and activating/deploying as
separate receipt stages. Test failure recovery and profile isolation before using
this path for the prepared library. This is a recommendation, not an implemented
capability or authorization to publish a new VDB release.


6. Build the intended test set and enable it in controlled groups
----------------------------------------------------------------

The immediate objective remains one informative first diagnostic run, not a
claim of full acceptance. Prepare the applicable updates while disabled, then
choose the first-run set explicitly. Use later focused runs only where failures
or untested interactions require them; do not label unrun groups passed.

Start with the verified Mono loader, FoA Mod Manager if desired, and the required
dependencies of the Grailwright mods actually selected for testing. Better
Movement, Wyrd Sight, and Persistent Corpses can run independently. When a
corresponding KS Addon is selected, include its required parent. A hard-dependent
KS Addon must stay off when its parent is held back; missing-parent rejection is
not a new code defect. The same one-way dependency applies to each lighting
integration: a parent can be tested alone, but its KS Addon needs that parent.

Choose the Grailwright DLL versions separately: the prior deployed Eyes, Soul,
and Steel builds lag local source. Updating third-party packages does not build
or deploy those newer authored candidates. Vortex currently reports no active
mods, so do not assume the earlier Grailwright selection is still enabled.

Use these groups for deliberate expansion or failure isolation:

| Group | Tests and stop conditions |
| --- | --- |
| Loader and settings | Reach menu, confirm loader/runtime and plugin versions, open/close settings, verify input returns and profiles remain intact. Stop on loader or hard-dependency failure. |
| Movement and utility | Move, jump, slide, use Wyrd Sight, gather ore, and check footsteps. Confirm parent and KS hooks initialize without errors. |
| UI and inventory | Test inventory sorting, crafting, interaction labels, dialogs, subtitles, and HUD. Track old Loot Colors warning separately; identical bytes are not a repair. |
| Combat and equipment | Test VSG drawing/sheathing and grip changes with Versatile Weapons, then the spell-block replacement with Steel and Bone. Confirm only the intended combat DLL is deployed. |
| Lighting and performance | Test each parent alone when diagnosing a failure, then its KS Addon; check interiors, exteriors, travel, restoration, and representative frametimes. Add optimizer effects deliberately so they do not hide or confound lighting regressions. |
| Summons, AI, economy, and rest | Add only the chosen ecosystem with verified dependencies. Use disposable/backed-up saves for persistence-sensitive tests. Keep unresolved providers off. |

Log first failures and their dependents. Preserve the new BepInEx log and the
game's own newly created log before a second launch overwrites them. Record
game build, runtime, profile, exact package versions/hashes, enabled set, save
used, and reproduction steps with every result. Retest the affected group after
a repair; startup announcements alone do not establish successful initialization.


7. Completion and rollback
---------------------------

Maintain a result row per identified package with Target, Downloaded, Installed,
Enabled, Startup, Gameplay, and Blocker fields. Use Not run or Verify explicitly.
Completion of the update pass means every applicable package is either updated,
verified current, intentionally retained disabled, or held with a concrete reason.
It does not mean all third-party mods were turned on or all 1.31 behavior passed.

If an updated package fails, disable that package and its dependent add-ons in
the intended test profile, preserve the failing log, and restore the retained
previous version only when it is suitable for the updated game. Roll back config
changes only against the recorded backup and current ownership; never overwrite
newer unrelated settings blindly. An older incompatible version is not a working
rollback simply because it used to run on the old game.

Do not delete older Vortex entries, archives, disabled variants, unrelated task
evidence, or Grailwright release receipts. No commits, pushes, publication, or
changes to other profiles are included. Update this plan with actual outcomes
when execution is separately requested.


Local evidence retained
-------------------------

The existing local-only `.codex-temp/halloween-preflight-20261107-01/` contains
the pre-disable inventory, release-manifest comparisons, and old log. The applied
settings receipt/backups are in `.codex-temp/halloween-settings-20261107-01/`.
This plan's supplemental API observations, fresh Vortex snapshot, and remaining
live-DLL hash are in `.codex-temp/non-grailwright-update-plan-20261107-01/`.
These ignored paths are evidence references, not required public-checkout files.
Retain them until the disabled-library update and first-run classification finish.
