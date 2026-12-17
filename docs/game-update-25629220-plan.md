Grailwright Mod Update Plan for Steam Build 25629220
===================================================

This plan covers all 28 authored Grailwright mods against the installed Tainted
Grail update on October 1, 2026. Six mods have confirmed incompatibilities:
Blood Magic Expansion, Deeds of Avalon, Soul and Service, Eyes in the Dark,
Glorious UI, and Versatile Weapons. Repair these first, then run focused
regression checks on the remaining mods and their integrations.

Status: local implementation and verification are complete for six repaired
candidates, following the completed investigation below. Gameplay verification
has not started. A plugin loading announcement does not establish successful
initialization or compatibility. The captured local session reached startup
and the main menu; it provides no affirmative combat, saving, loading, travel,
or world gameplay coverage. The additional reports confirm Eyes type-loading
failure and Versatile Weapons sheathing failure during gameplay.


Implementation record — October 1, 2026
---------------------------------------

The following candidates target Steam build `25629220`. Following the user's
deployment request, all six have been staged and five deployed as recorded
below. None has been published or tested in a new game session. Existing user
changes and the old baseline remain retained.

| Mod | Reviewed version | New candidate | Implemented repair |
| --- | --- | --- | --- |
| [Eyes in the Dark](../mods/EyesInTheDark) | 1.5.6 | 1.5.7 | Removed deleted individual resource-bar controller references. Owns meter graphics beside `VCHeroBars`, uses live bounds for placement and neutral artwork with an owned fallback. Optional animated material copies are private and cleaned up. |
| [Versatile Weapons](../mods/VersatileWeapons) | 0.9.6 | 0.9.7 | Ordinary sheath requests use `Hero.HideWeaponData.Default`; five internal instant transitions use `.Instant`. Show requests retain their native Boolean payload. |
| [Glorious UI](../mods/GloriousUI) | 1.7.6 | 1.7.7 | Uses the new native `ShowItemTooltips` layout and explicit current show/hide event payloads for virtual-slot reselection. |
| [Blood Magic Expansion](../mods/BloodMagicExpansion) | 3.3.0 | 3.3.1 | `MagicFSM.OnHideWeapons` postfix reads `Hero.HideWeaponData.instantHide` instead of the removed Boolean parameter. |
| [Soul and Service](../mods/SoulAndService) | 3.9.6 | 3.9.7 | Patches `NpcController.ToggleWalkThroughColliders`, maps back to eligible summons, preserves pet exclusion and cleans up partial startup. A further compile-discovered change made `AlivePrefab` private: 20 native accesses now use one cached, validated getter delegate; owned collision-state fields remain untouched. |
| [Deeds of Avalon](../mods/DeedsOfAvalon) | 1.9.5 | 1.9.6 | Awaits native `LoadSave.SaveAsync` completion, observes `FailSaving`, freezes per-slot snapshots and publishes through main-thread `Update`. Removes obsolete save-handle patches, migrates suppression to `VCQuickTooltipsLayout`, and cleans up partial startup. |

All 22 other authored mods compiled successfully in an isolated checkout
against the installed game; their original repository DLL hashes remained
unchanged. First Person Arms Adjuster retained three existing `CS0649` warnings
for reflection-populated fields. Those compile results do not establish native
behavior or successful runtime patch installation.

The seven transpiler target methods were checked using actual old/current IL:
instructions, operands and locals matched, and each intended insertion pattern
matched exactly once. No speculative transpiler rewrite was needed. Native
asset GUID mappings also remain unchanged for the 861 previously resolved
source literal sites; prefab payload behavior still requires gameplay checks.

Focused automated checks cover weapon pairing/ownership/sheathed presentation,
the VSG adapter, blood held-cast lifecycle, Glorious equipment reads, summon
runtime/pet exclusion/quest tracking, statistics/panel presentation/display,
and Eyes acceptance/HUD/visual/threat contracts. The new executable Deeds
save-completion harness exercises worker-thread completion, delayed publication,
exactly-once delivery, native failure returning normally, exception identity,
cancellation, separate slots, supersession, and shutdown. All six final builds,
both migrated contracts, and the global version contract for all 28 mods passed.
Evidence is recorded under `verification/final` below.

The post-repair compiled-reference audit found zero removed API references among
10,282 references resolvable against the old API across all 28 binaries. Four
new references were not resolvable on the old API and are outside that comparison;
the affected candidates compiled against the current assemblies. This audit
does not establish private-member accessibility, reflection-selected Harmony
bindings, or gameplay behavior. The scratch audit initially included retained
HEAD test sources; narrowing its compile items fixed that tooling failure before
the successful rerun. Initial evidence remains retained.

One unrelated Soul test remains stale: `Test-SpiritualitySummoningContracts.ps1`
hardcodes version `3.6.5`. Its same failure was reproduced on isolated unmodified
HEAD sources and is reported separately. It was not silently counted as a pass.
The changed collision hook's `Test-SummonCommandContracts.ps1` expectations and
matrix version have been migrated to the current candidate.

Next is a fresh-process startup/ECS gate, then the all-28 per-mod gameplay checks
in this plan. Glorious UI's integration cases require its deliberate addition
to a profile because it was absent from both existing profiles. Each repaired mod's matrix
now includes update-specific cases, all marked **Not run**:
[Eyes](../mods/EyesInTheDark/docs/TEST-MATRIX.md),
[Versatile Weapons](../mods/VersatileWeapons/docs/TEST-MATRIX.md),
[Glorious UI](../mods/GloriousUI/docs/TEST-MATRIX.md),
[Blood Magic Expansion](../mods/BloodMagicExpansion/docs/TEST-MATRIX.md),
[Soul and Service](../mods/SoulAndService/docs/TEST-MATRIX.md), and
[Deeds of Avalon](../mods/DeedsOfAvalon/docs/TEST-MATRIX.md).
Repeat failed cases and adjacent transitions before accepting a release.
Third-party VSG/loot-color hook failures remain separate prerequisites for their
integration cases. No repaired candidate is declared gameplay-compatible yet.

The remainder of this document preserves the investigated pre-repair versions,
evidence, and required runtime acceptance criteria.


Deployment record — October 1, 2026
------------------------------------

Vortex Development Bridge protocol 3 completed batch request
`97a42d11-f652-4bcf-a4c7-cd1a5618cc68` with activation and deployment completed.
The six already-verified DLLs were packaged using `-SkipCompile` and submitted
together through `Stage-VortexBatch.ps1`; exact archives and stage receipts are
retained under `.vdb`.

The active **Grailwright** profile (`k8cKjFZe0`) deployed Eyes `1.5.7`, Versatile
Weapons `0.9.7`, Blood Magic Expansion `3.3.1`, Soul and Service `3.9.7`, and
Deeds of Avalon `1.9.6`. Bridge payload verification completed, and an additional
live DLL check confirmed each expected assembly version and SHA256 match.
Glorious UI `1.7.7` is staged but was skipped because that package is absent
from the profile. The **Test** profile (`1-P9L0nXQ`) skipped all six packages
because they are absent there. Normal finalization preserved those selections.

No Nexus publication occurred. Deployment does not establish gameplay results;
all new-build manual smoke rows remain **Not run**. See the retained
[deployment result](../.codex-temp/update-audit-25629220/deployment/deployment-result.json),
[live verification summary](../.codex-temp/update-audit-25629220/deployment/deployment-summary.json),
and [package hashes](../.codex-temp/update-audit-25629220/deployment/package-results.json).


Evidence and boundaries
-----------------------

| Evidence | Baseline or observation |
| --- | --- |
| Old installation | Steam build `24270691`, branch `mono`; copied before the update with file hash verification. |
| Current installation | Steam build `25629220`, branch `mono`; Steam reports installation complete. |
| Reported game version | A supplied player screenshot identifies the update as `1.30` / `1.30.012`. This is report-level evidence; the installed Steam build remains the verified local identifier. |
| Loader | BepInEx `5.4.23.3`; log reports Unity `6000.0.41`. Use these observed identifiers rather than guessing a marketed game version. |
| Captured local session | `BepInEx/LogOutput.log`, 6,059 lines, modified October 1 at 3:03:55 PM PDT. Its opening executable timestamp is not a reliable session-start time. |
| Authored runtime coverage | 25 of 28 authored plugins have loading announcements matching their current manifest versions. Those lines do not establish successful initialization; the supplied Eyes error demonstrates the distinction. Glorious UI, Wyrdsoul Reserve, and Magic Cast Diagnostics were absent from both the loading list and the live plugin inventory. Ambush Integrity reported `Enabled=False`. |
| Supplemental evidence | User-provided Unity exception text and four player-report screenshots supplied after the initial plan. These are separate evidence from the captured local log, whose Unity log writer failed. The local log remained unchanged when these reports were reviewed. |
| Source review | All 28 manifests' authoritative `sourceFiles`, including shared helpers and Reference Creature Spawner's source under `tools`. An automated syntax inventory contains 1,612 patch/reflection/type-related candidate sites, including 46 Harmony attributes and 33 target-selector declarations; these are not 1,612 distinct hooks. |
| Native code comparison | Full old/new `TG.Main.dll` decompiles: 6,975 versus 7,009 type declarations; 309 changed or removed declarations. Nested declarations and generated code are included. |
| Managed API comparison | Metadata inspected across the old and current managed assembly directories: 50,881 versus 52,705 indexed types. 193 types have removed members or were removed. The compiled authored mods had 10,263 member references resolvable against the old inventory; all were checked against the new inventory. This supplements source hook review and does not execute the mods. |
| Dynamic selectors | Supplementary inventory of 121 game-qualified type string literals and 159 dynamic member-selection sites; helper-based hook registration, inherited methods, and loop-selected cloud providers were also reviewed. |
| Transpilers | Seven actual authored transpilers, all in Blood Magic Expansion and Steel and Bone. Their native target type bodies are unchanged in normalized decompiled source. Binary instruction/local-slot checks remain necessary. |
| Assets | Old/current catalogs have 9,313 versus 9,377 mapped asset GUIDs. All 861 catalog-resolved GUID literal sites in authored source retain their old mappings. This checks identity and catalog location, not prefab structure, serialized data, or balance values. |

File hashes changed for many managed assemblies that did not change size. A
hash difference can reflect rebuild metadata; it is not by itself a reason to
rewrite a mod. Conversely, retained method names and signatures do not prove
retained behavior. The review combines logs, API signatures, decompiled bodies,
dynamic selectors, and the existing tests.

The metadata checker resolves inherited members and normalizes constructed
generic declaring types. It is an inspection tool, not the CLR or Harmony:
assembly identity/forwarding edge cases, reflection generated at runtime,
Harmony argument binding, and actual IL pattern matches still need validation.
The syntax inventory is also heuristic; short type names and generic type
names can produce candidates requiring interpretation. Report confirmed API
removals separately from these candidates.

The working tree already contains substantial ongoing mod work. Preserve those
changes, and compare/test the current authored manifests and sources. The 25
announced version strings match their manifests, but equal version strings alone
do not prove deployed DLL bytes match every uncommitted source change.


Supplemental runtime findings
------------------------------

| Finding | What the additional evidence establishes | Change to the plan |
| --- | --- | --- |
| Eyes type loading | `ThreatMeterController._sourceHealth` cannot resolve removed `VCHeroHealthBar`; the supplied stack reaches `GameObject.AddComponent(Type)` during chainloader startup. | Promote Eyes to the first repair. This is an observed startup failure, not only a future HUD risk. A config switch cannot be assumed to prevent field-type resolution. |
| Unity ECS initialization | `Assembly.GetTypes()` encounters the same Eyes type failure during `Unity.Entities.TypeManager.InitializeAllComponentTypes`. Both `AttachToEntityClonerInjection` and default-world initialization report resulting exceptions. | Add a clean-process ECS/default-world initialization gate after repairing Eyes. Remove the invalid Eyes type dependency rather than changing Unity ECS internals. |
| Later ECS null reference | `TypeManager.GetTypeIndex` / `SceneDisableEcsRendering` fail after those initialization errors. | Treat this as a likely downstream consequence until the repaired build is tested in a fresh process. If it persists, investigate it independently. |
| Versatile Weapons sheathing | Player report shows `MissingFieldException` from `HandleToggleWeaponInput` and `VHeroKeysHandlePatch.Prefix`, with sheathing failing. The reporter states 41 repeats in one session. | Add repeated R/toggle-input reproduction and error-count verification; the count is reported, not independently counted in a local log. |
| Deeds, Blood Magic, Soul | Screenshots repeat the missing `MarkSucceeded`, missing `instant` binding, and missing summon collision target already identified locally. | Reinforce the existing repair tasks; do not count these as three new root causes. |
| Interaction UI warning | `AccessTools.Field` cannot find `View<IHeroInteractionUI>.Target`. | Retain the separate third-party interaction-UI issue. The captured log associated this warning with Value/Weight Loot Name Colors; the pasted warning alone does not prove a Grailwright owner. |

The Versatile Weapons report describes `HideWeapons` as removed. Local native
inspection shows the event remains, but its field type changed from a boolean
payload to `Hero.HideWeaponData`. An older compiled reference includes the old
field type and can therefore throw `MissingFieldException` even when a field
with that name still exists. Update the event binding and payload semantics;
do not select a replacement event based only on the report's wording.

The Eyes exception chain suggests wider initialization disruption than a
missing threat meter. It does not establish that every later game exception
has the same cause. Repair the invalid types first and retest from a fresh game
process: failed static initializers should not be assessed by toggling a mod
within an already failed process. Do not catch and suppress broad type-loading
errors to make startup appear successful.


Confirmed repair work
----------------------

### Deeds of Avalon 1.9.5

Priority: first repair group, because saving and loading statistics depend on a
removed success signal and startup leaves only part of the patch set applied.

Evidence: captured log lines 3759-3770 show the missing
`SaveInProgressHandle.MarkSucceeded` patch. The new class also removes `Success`
and changes `Dispose` into unconditional `CloudService.Get.CleanupSaving()`.
It no longer tells the mod whether a save succeeded. The compiled mod also
references the removed `VCQuickItemTooltipUI` type and its `HideItem` method.

Owning source: [DeedsOfAvalon.cs](../mods/DeedsOfAvalon/src/DeedsOfAvalon.cs),
especially snapshot handling around lines 2995-3022 and patches around
3411-3509; tooltip helpers begin around 2792.

Required work:

1. Replace both old save-outcome patches together. Preserve snapshot capture,
   publish the JSON export and loading-panel cache only after a confirmed
   successful save, and discard pending data after a confirmed failure.
2. Use the actual new save flow to select the completion point:
   `LoadSave.SaveAsync` checks `BeginSaving`, metadata serialization,
   `SaveDomainsAsync`, and `CloudService.EndSave(...).IsSuccess`. Correlate the
   saved slot with the captured snapshot. A postfix on an async method's initial
   return or on `Dispose` is insufficient evidence of success.
3. Evaluate a result-aware hook on concrete cloud-service `EndSave` methods
   together with early-failure cleanup and slot capture, or another verified
   completion signal. Handle background-thread execution deliberately; marshal
   UI work to the game thread. Keep slot correlation and pending-snapshot
   cleanup bounded and ensure publication happens once.
4. Migrate tooltip suppression/restoration to the new quick-wheel layout:
   `VQuickUseWheelUI.ShowItemTooltips` and `VCQuickTooltipsLayout.ShowItems` /
   `HideItems`. Preserve the statistics panel's existing coexistence with the
   wheel, pause menu, and loading screen.
5. Resolve and validate required patch targets before reporting startup success.
   If required installation fails, unwind this mod's installed patches and
   listeners so a partially initialized provider is not treated as healthy.

Acceptance: successful manual/quick/auto saves export exactly once; unsuccessful
or interrupted saves never publish a successful-save snapshot; loading the same
or another slot displays that slot's correct statistics; wheel tooltips and
statistics restore correctly after closing UI. Test failed-save branches with
an isolated harness or disposable save fixture, rather than damaging an actual
player save.

Existing checks:
[Test-StatisticsContracts.ps1](../mods/DeedsOfAvalon/tools/Test-StatisticsContracts.ps1),
[Test-PanelPresentationContracts.ps1](../mods/DeedsOfAvalon/tools/Test-PanelPresentationContracts.ps1),
[Test-DisplayVisibility.ps1](../mods/DeedsOfAvalon/tools/Test-DisplayVisibility.ps1),
and [TEST-MATRIX.md](../mods/DeedsOfAvalon/docs/TEST-MATRIX.md).
Add focused executable coverage for success, failure, slot correlation, and
duplicate completion where the current source contracts cannot prove them.

### Soul and Service 3.9.6

Priority: first repair group; startup fails after installing earlier patches.

Evidence: log lines 4684-4688 show the missing
`NpcHeroSummon.ToggleWalkThroughColliders` target.
[SummonRuntime.cs](../mods/SoulAndService/src/SummonRuntime.cs) requires it around
line 934 and reapplies player pass-through after it around line 8713. The game
moved collision toggling to `NpcController.ToggleWalkThroughColliders(bool)`;
`NpcHeroSummon.Init`, `OnAllyEnteredCombat`, and `OnAllyExitedCombat` call it.

Required work:

1. Choose a verified new point to refresh collision pairs after native toggles.
   If hooking `NpcController`, map the controller back to its qualifying allied
   summon and exclude unrelated NPCs and `NpcHeroPetAlly`; do not apply a global
   NPC pass-through change. Alternatively, hook the summon lifecycle calls
   that cover every native toggle and prove that coverage.
2. Preserve hero-only collision ignores, existing collider refresh logic, and
   restoration on discard, disable, combat transitions, travel, and prefab or
   hero-controller replacement.
3. Preflight the complete required hook set and unwind partial initialization
   on failure. Check that all patch registration after the currently failing
   call actually runs after the repair.
4. Review changed `KillTracker.OnHeroKilledSomething` logic in
   [QuestKillCreditRuntime.cs](../mods/SoulAndService/src/QuestKillCreditRuntime.cs).
   Native kill tracking now uses refreshed matching logic; preserve quest
   scene/enemy/weapon requirements when forwarding servant credit, rather than
   assuming the previous tracker internals.
5. Retest summon initialization/discard, Restoring Order tracking, raised
   servants, ownership, and native combat enter/exit behavior.

Acceptance: plugin fully initializes; eligible followers pass through the hero
in and out of combat; ordinary enemies and pets retain their intended
collision behavior; restored or newly spawned followers refresh correctly;
collision pairs are restored when the feature stops; quests advance only for
valid kills. Crosshair and Steel and Bone integrations must observe a healthy
Soul and Service provider, rather than only its presence in the chainloader.

Existing checks: use the affected summon, pet exclusion, hostility, quest,
Restoring Order, and transient-save checks under
[tools](../mods/SoulAndService/tools), plus the
[test matrix](../mods/SoulAndService/docs/TEST-MATRIX.md). Add an executable
collision-lifecycle case for the new native target and a startup-failure case.

### Blood Magic Expansion 3.3.0

Priority: first repair group; a specific patch fails while the plugin continues
and announces itself active.

Evidence: log lines 3827-3837 show that `MagicFSM.OnHideWeapons` no longer has
the `instant` argument expected by the postfix. It now accepts
`Hero.HideWeaponData data`, containing `instantHide` and `forceHide`.
The owning registration is in
[BloodMagicExpansion.cs](../mods/BloodMagicExpansion/src/BloodMagicExpansion.cs)
around line 3252; hidden-weapon tracking begins around line 2007.

Required work:

1. Update the postfix binding to the new payload and pass the intended instant
   and forced-hide semantics into spell readiness and Inner Light cleanup.
   Review native `MagicFSM.OnHideWeapons` behavior before deciding which
   conditions clear the tracked state.
2. Check ordinary sheathing, forced hiding, interrupted held/light/strong casts,
   dual-hand states, and Versatile Weapons suppression. Readiness must not stay
   latched after a spell is hidden, and unrelated show/cast paths must retain
   their behavior.
3. Make diagnostics distinguish a fully installed required patch set from a
   degraded optional feature. The current generic active message conceals the
   missing hidden-weapon hook.
4. Verify both range transpilers against actual new IL, including the type and
   meaning of the first `stloc.1` local. Do not rewrite them merely because the
   assembly was rebuilt.

Acceptance: no hidden-weapon patch error; readiness/light state clears at the
correct native transition; all cast families and range tuning remain functional
with and without Versatile Weapons. Run affected contracts under
[tools](../mods/BloodMagicExpansion/tools) and the
[test matrix](../mods/BloodMagicExpansion/docs/TEST-MATRIX.md), adding focused
coverage for the new payload and forced-hide path.

### Eyes in the Dark 1.5.6

Priority: first repair, before broad gameplay testing. Supplemental Unity
errors confirm type-loading failure during plugin startup and subsequent ECS
type discovery, making this broader than an isolated HUD failure.

Evidence: [ThreatMeter.cs](../mods/EyesInTheDark/src/ThreatMeter.cs), around
lines 40-42, 105-110, and 126-167, directly references removed
`VCHeroHealthBar`, `VCHeroManaBar`, and `VCHeroStaminaBar` types and clones the
mana controller. Optional prediction/reservation component names also refer
to removed classes. The game now uses the combined `HeroBars.VCHeroBars`
controller and material-backed stat data. These missing types were confirmed
in the compiled mod's metadata. The supplied `TypeLoadException` specifically
identifies `_sourceHealth` and `VCHeroHealthBar`; repeated
`ReflectionTypeLoadException` stacks repeat the same root type failure during
ECS initialization. These errors are absent from the captured BepInEx log,
whose Unity log writer was unavailable; the supplied text supplements that
diagnostic gap without assuming it came from exactly the same session.

Required work:

1. Replace separate native resource-controller discovery and the mana-controller
   cloning strategy. Evaluate an Eyes-owned meter anchored to the new native
   HUD so it does not retain the combined HUD's resource listeners or update
   all three native resource channels.
2. Preserve placement, above/below layout, mirroring, color/brightness behavior,
   exact values, summon HUD offsets, and material ownership/release. Remove
   assumptions about the deleted prediction/reservation controllers.
3. Validate new HUD lifecycle and bounds after spawning, save/load, travel,
   resolution changes, HUD hiding, and plugin disable/re-enable. Verify that
   native health, mana, stamina, damage/status displays, and summon UI remain
   correct while the threat meter updates.
4. Retest encounter spawn/catalog behavior, night transitions, shelter,
   teleporting, and hunt cleanup. Stable GUID mappings do not prove identical
   enemy prefab contents or navigation behavior.
5. Confirm every Eyes field, method signature, generic argument, and component
   lookup avoids the deleted resource types. Test assembly type enumeration and
   actual chainloader/ECS/default-world initialization in a fresh process before
   relying on the threat-meter gameplay tests. Config-based disablement alone
   does not prove a DLL with unresolved field types is safe to load.

Acceptance: no Eyes type-load or reflection type-load errors at startup; ECS
initialization completes without the observed related exceptions; any remaining
`SceneDisableEcsRendering` failure is investigated separately. Threat values and
appearance update correctly without affecting native resource bars or leaking
materials/listeners; travel and repeated HUD recreation recover. Use the
affected Threat/Wyrd visual/encounter contracts under
[tools](../mods/EyesInTheDark/tools) and the
[test matrix](../mods/EyesInTheDark/docs/TEST-MATRIX.md).

### Glorious UI 1.7.6

Priority: second repair group; absent from the inspected session, with confirmed
compiled API incompatibilities.

Evidence: [GloriousUI.cs](../mods/GloriousUI/src/GloriousUI.cs), around
6526-6533, calls removed quick-wheel tooltip properties and `ShowItem` on the
removed `VCQuickItemTooltipUI`. Around line 9012, it expects the old boolean
`Hero.Events.HideWeapons` event. Native `VCQuickLoadout.OnShow`,
`VCSelectedQuickSlot.OnAttach`, and `VHeroKeys.Handle` also changed.

Required work:

1. Migrate quick-wheel tooltip selection and presentation to
   `VQuickUseWheelUI.ShowItemTooltips(Item, Item)` and
   `VCQuickTooltipsLayout.ShowItems` / `HideItems`. Coordinate with the Deeds
   repair to preserve intended panel suppression and avoid competing layouts.
2. Update hide-event dispatch to `Hero.HideWeaponData`; keep show-event handling
   separate, since `ShowWeapons` still uses a boolean payload. Avoid a
   conditional expression that assumes both event types are interchangeable.
3. Review quick-slot icon updates and native `AnySlotChanged` subscriptions;
   ensure the mod's callbacks do not overwrite newer native refreshes.
4. Check native arrow-sprite clearing and active-state handling in
   `VHeroHUD.TryToSetupArrowsSprite`, plus changed item-tab classification and
   loadout behavior.
5. Recheck save-provider archive access and persistence with the new cleanup
   lifecycle. The `_activeSaveArchive` field moved to base `CloudService`, and
   `AccessTools.Field` can traverse inheritance; this is not a confirmed
   missing-field failure. Do not rewrite it on that premise.

Acceptance: deployed plugin loads cleanly; quick-wheel, quick-slot, inventory,
loadout, pause/rest UI, and arrow icons update without stale or duplicated
presentation; hide/show events retain native timing; save/load presentation
persists across slots and cloud-service variants. There is no existing authored
test matrix for this mod; add a focused update smoke matrix during repair.

### Versatile Weapons 0.9.6

Priority: first repair group after Eyes startup is stable; the supplied player
report confirms a gameplay failure in a path already flagged by static review.

Evidence: [VersatileWeapons.cs](../mods/VersatileWeapons/src/VersatileWeapons.cs)
dispatches the old boolean hide event around line 3853 and calls the removed
`CharacterHandBase.HideWeapon(bool)` at 5100, 6211, 6402, 6464, and 6469.
The new method accepts `Hero.HideWeaponData`; native event and input handling
changed with it. VSG also fails its own hide-weapon patch in the inspected log.
The player screenshot confirms `MissingFieldException` in
`HandleToggleWeaponInput`, reached from `VHeroKeysHandlePatch.Prefix`, and
reports that repeated R presses do not sheath the weapon. Its stated 41 repeats
are a report observation rather than a locally verified count.

Required work:

1. Migrate the event payload and all five direct hide callers, choosing native
   `Default`, `Instant`, or a deliberately composed payload according to the
   purpose of each path. `forceHide` has a separate meaning; a global boolean
   substitution is insufficient.
2. Preserve paired-hand suppression, grip switching, magic hand ownership,
   sheathed presentation, and restoration. Review changed native hand attach,
   weapon hide, item-equip, and animator behavior.
3. Verify the changed `VHeroKeys.Handle` integration and save/load of grip state.
   Include the reported R/sheath-toggle case with a two-handed weapon used in
   one-handed mode, repeated toggles, normal grip, paired hands, and magic. Each
   press must produce the expected transition without repeated exceptions.
4. Treat Visible Sheathed Gear as an unhealthy optional provider until its
   hide-weapon patch is repaired or a compatible release is verified. Test
   Versatile Weapons without VSG first, then test their integration separately.
   A plugin-loaded check must not imply provider health.

Acceptance: grip/pairing paths never call old signatures; native sheathing,
forced hiding, perspective changes, magic readiness, restore, and paired-hand
visibility behave correctly. Use
[Test-PairingContracts.ps1](../mods/VersatileWeapons/tools/Test-PairingContracts.ps1),
[Test-HandOwnershipExecutable.ps1](../mods/VersatileWeapons/tools/Test-HandOwnershipExecutable.ps1),
[Test-SheathedPresentationExecutable.ps1](../mods/VersatileWeapons/tools/Test-SheathedPresentationExecutable.ps1),
[Test-VsgCompatibilityExecutable.ps1](../mods/VersatileWeapons/tools/Test-VsgCompatibilityExecutable.ps1),
and the [test matrix](../mods/VersatileWeapons/docs/TEST-MATRIX.md).


Coverage and action for every authored mod
-----------------------------------------

"Verify" means that this audit found no required code repair for that mod. It
does not mean gameplay passed. Every row still requires a compile/reference
check against the new game and its focused runtime smoke. Version numbers are
the reviewed local manifests, not promises about future releases.

| Mod | Version | Session and static finding | Planned action and focused gameplay coverage |
| --- | --- | --- | --- |
| [Ambush Integrity](../mods/AmbushIntegrity) | 0.1.8 | Loaded but disabled; no removed binary references found. | Verify with feature enabled: detection, stealth attacks, combat handoff, and Crosshair integration. Review melee/hide and hero lifecycle changes if behavior differs. |
| [Battlecry Voice Tuner](../mods/BattlecryVoiceTuner) | 1.4.5 | Loaded; hooked `VHeroKeys.Handle` body changed. | Verify hotkey routing, held/repeated input, voice playback, dialogue/menu restrictions, summon commands, and scene changes. |
| [Blood Magic Expansion](../mods/BloodMagicExpansion) | 3.3.0 | Confirmed hidden-weapon patch failure. | Repair payload binding; verify casts, readiness, interruptions, range transpilers, and shared combat integrations. |
| [Deeds of Avalon](../mods/DeedsOfAvalon) | 1.9.5 | Confirmed startup failure plus removed save-success and tooltip APIs. | Repair save outcome and tooltip hooks; test statistics, slot correlation, panel restore, exports, and successful/failed saves. |
| [Dishonored Dynamic Crosshair](../mods/DishonoredDynamicCrosshair) | 3.7.6 | Loaded; claims Soul integration despite provider failure. Native raycaster now also stops interaction when dying/dead. | Verify death/revive, interaction cleanup, ranged/magic/melee hit markers, and provider health with repaired Soul, Ambush, and Versatile Weapons. |
| [Enemy Respawn Control](../mods/EnemyRespawnControl) | 2.2.2 | Loaded; reviewed dynamic spawner hook families have no recorded member delta. | Verify cooldowns, killed-spawner state, time advancement, rest, save/load, scene changes, and each configured spawner variant. |
| [Eyes in the Dark](../mods/EyesInTheDark) | 1.5.6 | Loading announced; supplied Unity errors confirm type-load failure and ECS initialization exceptions from removed HUD types. | Repair first; gate on clean startup/ECS in a fresh process, then verify threat HUD and full night/hunt/shelter lifecycle. |
| [First Person Arms Adjuster](../mods/FirstPersonArmsAdjuster) | 1.0.5 | Loaded; no removed direct API references. Native hand/animator lifecycle changed. | Verify melee, bow, magic, attached effects, equip/hide, perspective changes, and pose restoration on disable. |
| [Glorious UI](../mods/GloriousUI) | 1.7.6 | Not deployed; removed tooltip APIs and old hide-event payload. | Repair and then test quick wheel, loadouts, inventory, rest/pause UI, arrow icons, and save/load persistence. |
| [Grail Floating Text](../mods/GrailFloatingText) | 2.7.0 | Loaded; no removed direct references found. | Verify damage/heal/XP/kill notifications, wheel text/layout, delayed notifications after load, provider diagnostics, and duplicate-claim suppression. |
| [Killing Blow Mastery](../mods/KillingBlowMastery) | 2.0.7 | Loaded; reviewed dynamic death/finisher families have no recorded member delta. | Verify eligibility, attribution, player versus summon kills, finisher transitions, animation completion, and cleanup. |
| [King's Elegy](../mods/KingsElegyMainMenuMusic) | 2.2.6 | Loaded; one FMOD-not-loaded warning, followed by successful three-layer playback. | Verify cold menu start, title/loading transitions, new game/NG+, menu return, volume, and teardown. Add retry/readiness work only if the recovered warning becomes a functional problem. |
| [KS Better Movement Addon](../mods/KSAddons/KSBetterMovementAddon) | 0.2.7 | Loaded; no removed direct references found. | Verify movement and stamina, sprint/crouch/slide, surface SFX routing, parent mod compatibility, and state reset after travel. |
| [KS Persistent Corpses Addon](../mods/KSAddons/KSPersistentCorpsesAddon) | 1.1.1 | Loaded; no removed direct references found. | Verify corpse persistence through travel/save/load, interaction, cleanup limits, and Soul/Eyes ownership coexistence. |
| [KS All Lights Cast Shadows Addon](../mods/KSAddons/KSTGAllLightsCastShadowsAddon) | 2.1.2 | Loaded; no removed direct references found; native shadow preset logic changed. | Verify dynamic/static lights, quality/preset changes, scene refresh, restoration, and performance bounds. |
| [KS Contact Shadows Addon](../mods/KSAddons/KSTGContactShadowsAddon) | 0.1.4 | Loaded; no removed direct references found. | Verify contact shadows through camera/quality/scene changes and exact restoration on disable. |
| [KS Global Illumination Addon](../mods/KSAddons/KSTGGlobalIlluminationAddon) | 0.1.9 | Loaded; no removed direct references found. | Verify lighting overrides, night/interior transitions, parent mod interaction, and restoration. |
| [KS Better Volumetric Fog Addon](../mods/KSAddons/KSTGVolumetricFixAddon) | 0.1.3 | Loaded; no removed direct references found. | Verify fog settings across interiors/exteriors, weather/night changes, camera changes, and override restoration. |
| [KS Wyrd Sight Addon](../mods/KSAddons/KSWyrdSightAddon) | 1.2.8 | Loaded; no removed direct references found. | Verify Wyrd sight targets and story/quest inspection against the updated data, parent mod compatibility, and UI close/reset. |
| Magic Cast Diagnostics (local only) | 0.1.0 | Not deployed; local diagnostic utility; no removed direct API references found. | Verify diagnostic hooks against current MagicFSM and skill lifecycle if needed for the repair work. Keep it outside ordinary player validation. |
| [No Player Light](../mods/NoPlayerLight) | 1.3.5 | Loaded; no removed direct references found. | Verify player light suppression, settings toggle, equipped torch/magic exceptions, and scene/perspective refresh. |
| [Reference Creature Spawner](../mods/ReferenceCreatureSpawner) | 0.2.8 | Loaded; local utility; 75 catalog GUID sites retain mappings. | Verify bounded spawning, prefab/controller readiness, diagnostics, and cleanup on disposable test scenarios. |
| [Soul and Service](../mods/SoulAndService) | 3.9.6 | Confirmed partial startup failure after removed collision hook. | Repair collision lifecycle; verify summons, servants, pet exclusions, quest credit, save/load, and integrations. |
| [Steel and Bone](../mods/SteelAndBone) | 4.6.2 | Loaded; no removed direct references found; five transpiler target type bodies unchanged. | Verify actual IL matches, armor/combat/prediction/display consistency, archery scaling, hostile projectile speed, summon attribution, and talent/load behavior. |
| [Torchlight Rekindled](../mods/TorchlightRekindled) | 0.4.4 | Loaded; no removed direct references found; native hide/hand lifecycle changed. | Verify torch equip/sheathing, halo animation, first/third person, settings, hand ownership, and restoration with Versatile Weapons/arms adjustment. |
| [Ultrawide Fixes](../mods/UltrawideFixes) | 1.1.1 | Loaded; no removed direct references found. | Verify supported aspect ratios, HUD/menu clipping, safe areas, new combined resource bars, resolution changes, and quick-wheel layout. |
| [Versatile Weapons](../mods/VersatileWeapons) | 0.9.6 | Loading announced; old hide signatures remain in binary; player report confirms repeated missing-field errors and failed sheathing. | Repair all hide paths; reproduce R/toggle input, then verify paired hands, grip, magic ownership, perspective/restore, and optional VSG health. |
| [Wyrdsoul Reserve](../mods/WyrdsoulReserve) | 1.0.6 | Not deployed; no removed direct references found; save and native HUD behavior changed. | Verify mana/reserve behavior, display, save/load, scene restore, and new resource HUD coexistence. |


Transpiler and dynamic hook gates
--------------------------------

The following is the complete actual transpiler inventory found in the
authoritative source files. Retain these implementations if the new IL and
behavior checks pass.

| Mod and target | Current pattern | Required gate |
| --- | --- | --- |
| Blood Magic Expansion: `FindAlives.Collection` | Inject after first `stloc.1`. | Prove local slot 1 is still the range value and injection occurs once; verify held target range. |
| Blood Magic Expansion: `FindDeadBodies.Collection` | Same first-local-store helper. | Prove the corpse range local's type/meaning and one injection; verify corpse search range. |
| Steel and Bone: `TweakSystem.Recalculate(Stat)` | One `Stat.BaseValue` getter. | Exactly one match and correct player/hostile archery scaling boundaries. |
| Steel and Bone: `DamageTypeDataBase.CalculateMultiplier` | One native armor conversion. | Exactly one match; combat multiplier follows selected armor curve. |
| Steel and Bone: `Damage.PreCalculateTakenDamage` | Same armor conversion. | Exactly one match; predicted and actual damage agree. |
| Steel and Bone: `VEquipmentUI.SetArmorWeightBar` | `Hero.ArmorValue`, float `0.01`, multiply. | Exactly one match; displayed armor agrees with the curve. |
| Steel and Bone: `CombatBehaviourUtils.FireProjectile` | One float `Mathf.Clamp` call. | Exactly one match; hostile arrow speed changes without altering player/summon ownership behavior. |

For every repaired or suspect hook, record the declaring type, actual overload
and parameter names/types, prefix/postfix/finalizer/transpiler binding, inherited
declaring method, required/optional status, registration outcome, and cleanup
path. Resolve reflection-selected targets against current assemblies as well
as compile-checking ordinary calls. In particular, name-only reflection can
survive a signature change while Harmony parameter injection fails.

Cloud hooks selected from Debug/Gog/Steam/SteamNoCloud providers deserve
save success/failure coverage. Their existing `BeginLoadSlot`, `EndLoadSlot`,
and `EndSave` hooks remain; removal of `RollbackSaving` is not itself a missing
Grailwright hook. Check the changed cleanup lifecycle and Gog `EndSave` behavior
without inventing a required rename for methods the mods do not patch.


Other installed mods and integration isolation
----------------------------------------------

These findings belong to third-party mods or the loader. Track them separately
so their failures do not get mistaken for a Grailwright regression.

| Provider | Captured log evidence | Impact on this plan |
| --- | --- | --- |
| Visible Sheathed Gear 1.0.0 | Lines 828-831: `CharacterHandBase.HideWeapon` patch cannot find old `instantHide` argument. | Directly affects Versatile Weapons compatibility. Verify a compatible provider or isolate it before testing the integration. |
| TG Combat Mod 1.1.0 | Lines 732, 740, 748, 756: inherited-method patch warnings. | Treat combat coexistence as unresolved; isolate before attributing shared combat failures. |
| Tainted Economy 0.15.4 | Lines 1838 and 1845-1847: four service-cost IL patch failures. | Keep economic/service behavior failures separate; use a clean test set before expanding integration checks. |
| Value/Weight Loot Name Colors 1.2.0 | Line 5525: expected `View<IHeroInteractionUI>.Target` field missing. | May affect interaction UI. Verify provider compatibility before blaming Crosshair/UI tests. |
| Avalon AI FoA Host 0.8.2 | Line 1397: skipped for six missing dependencies. | No active-provider coverage; no basis to claim this host works with the update. |
| ImprovedInventory | Line 936: potion-tab warning. | Check inventory coexistence separately if the warning produces visible problems. |
| Avalon Exceptions | Lines 5839-5840: support-bundle redaction failed; report still written. | Diagnostics issue separate from authored game hooks. |
| BepInEx / Rewired | Line 1: Unity log writer unavailable; lines 6017-6027: action warnings with uncertain attribution. | The captured BepInEx log may omit some Unity-only diagnostics. Keep attribution unresolved without additional evidence. |

Crosshair reports Soul and Service integration at line 4691 after Soul's
startup failure. Versatile Weapons reports VSG ready at line 3540 after VSG's
patch failure. Repair or verify those health assumptions where they affect
gameplay and diagnostics; a plugin-loaded flag is insufficient.

The current request authorizes this plan and inspection, not changing Vortex
profiles or removing/deploying live plugins. During implementation, use an
explicitly authorized test profile to start with repaired Grailwright mods and
their required dependencies, then add optional and third-party integrations.
Keep the current installed profile and retained release archives available.


Implementation sequence
-------------------------

1. Preserve evidence. Retain the pre-update baseline, current decompiles, and
   captured session. Before code repair, confirm the game build is still
   `25629220`, record the exact deployed DLL identities needed for reproduction,
   and keep existing user changes intact.
2. Repair Eyes' deleted field/component type dependencies and HUD implementation
   first. Compile/check the repair, then gate further gameplay testing on a fresh
   process completing type discovery and ECS/default-world initialization. If
   the later ECS null reference persists, investigate that separate failure.
3. Repair the native payload/collision/save boundaries. Establish
   `HideWeaponData` semantics for Blood Magic Expansion, Versatile Weapons, and
   Glorious UI; prioritize the confirmed Versatile Weapons sheathing path.
   Repair Soul's required collision hook and Deeds' save-success handling with
   their failure cleanup. Migrate Deeds and Glorious UI together to the new
   quick-tooltip layout. Complete all direct hide calls and paired-hand
   behavior. Compile and run each affected contract locally before deploying;
   check Glorious, Eyes, GFT, Wyrdsoul, Soul, and Ultrawide together on the HUD.
4. Run all 28 compile/reference checks against the installed game in a way that
   preserves historical/staged package identities. Resolve actual failures,
   then run only relevant existing contracts and new focused behavioral tests.
   Review all seven transpiler patterns against the actual game IL. Compile-only
   success does not complete this step's gameplay requirements.
5. Run focused in-game checks for every table row. Cover previously absent
   Glorious UI and Wyrdsoul explicitly; enable Ambush for its checks. Use the
   diagnostic utilities only where needed. Capture startup and post-gameplay
   logs and review exceptions, degraded-feature warnings, and patch counts.
6. Run integration groups: combat and attribution; weapon/hand presentation;
   HUD/quick wheel; save/load/travel; and graphics overrides. Start without
   providers known to be unhealthy, then verify each optional provider
   separately. Recheck provider health and expected config defaults.
7. Prepare releases only for packages that changed. Apply the existing version
   and staged-payload rules; do not bump all mods merely because the game
   updated. Update manifests, README table, changelogs, relevant compatibility
   text, and changed test matrices together. Run version consistency and any
   shared recovery/API checks warranted by the actual changes. Use the existing
   finalization workflow only when an update/release is authorized.

The sequence groups work by shared game changes, not by the alphabetical mod
list. Do not mark unaffected mods as needing code changes unless their compile,
reflection, IL, or gameplay checks identify a concrete problem.


Verification and completion criteria
--------------------------------------

The 15 existing authored test matrices remain the starting point. Do not
promote their unrun rows to Passed based on this startup log. Ambush's matrix
header is `0.1.7` while its manifest is `0.1.8`; Soul's matrix header is `3.9.5`
while its manifest is `3.9.6`. Bring the relevant headers and smoke coverage
current when implementing their update work. Thirteen mods have no authored
matrix; add concise update-specific smoke checks where they provide needed
coverage, rather than duplicating exhaustive matrices for small utilities.

Use the documented `tools/Build-Mod.ps1` / `tools/Build-All.ps1` compile-only
workflow during actual repairs. Those commands produce local binaries, so they
were not run merely to validate this planning document. Ordinary compilation
must not implicitly stage, deploy, or publish. Add the expanded shared checks
only when the implementation changes config recovery, schema, or a public API.
Existing configuration must stay compatible unless a real schema change needs
the repository's recovery protocol; a game API repair alone does not require a
schema reset.

The game-update work is complete when:

- All required hooks resolve and install without partial initialization, all
  confirmed old API references are removed, and transpiler patterns match the
  intended new IL exactly once.
- A fresh process completes Eyes type loading and Unity ECS/default-world
  initialization without the supplied exception chain; repeated weapon-toggle
  input successfully sheathes/unsheathes without missing-field exceptions.
- Every player-facing mod has its relevant new-build smoke evidence; absent
  plugins and disabled features have been exercised deliberately.
- Saving/statistics exports, summon collision and quest credit, threat/native
  HUD coexistence, quick-wheel UI, and forced/ordinary weapon hiding pass their
  explicit success and failure cases.
- Integration tests distinguish healthy providers from loaded-but-failed
  providers and account for third-party incompatibilities.
- Logs from actual combat, save/load, travel, and UI use contain no unexplained
  attributable errors or required-feature degradation. Unity-log coverage
  gaps and unrelated provider failures are recorded rather than called passes.
- Changed releases carry correct versions and documentation; unchanged mods
  have recorded compatibility results without unnecessary package changes.

The initial investigation completed the planning goal. The implementation
record above tracks subsequent local repairs; runtime and release acceptance
still require the criteria listed here. No manual test outcome is asserted.


Retained local evidence
-------------------------

The following files contain local inspection material and game-derived output.
They remain ignored and must not be committed, packaged with mods, or removed
as routine scratch cleanup while this update is underway.

| Artifact | Purpose |
| --- | --- |
| [Old baseline](../.codex-temp/game-baselines/steam-24270691-mono-20261001-215812/README.txt) | 270 verified files, asset inventory, and old authored mod manifests. Asset bundles were not copied; this is not a full rollback copy. |
| [Captured session](../.codex-temp/update-audit-25629220/LogOutput-captured.log) | Stable log evidence for the line references in this plan. |
| [Old decompile](../.codex-temp/decompiled/TG.Main-steam-24270691/_decompile-info.txt) | Old native game code for comparison. |
| [Current decompile](../.codex-temp/decompiled/TG.Main-steam-25629220/_decompile-info.txt) | New native game code for comparison. |
| [Changed files](../.codex-temp/update-audit-25629220/changed-files.json) | Old/current copied-file hashes. |
| [Source inventory](../.codex-temp/update-audit-25629220/hook-audit.json) | Candidate patch/reflection sites with source lines and native member comparisons. |
| [Native type changes](../.codex-temp/update-audit-25629220/game-type-changes.json) | TG.Main declaration/member changes. |
| [Binary reference audit](../.codex-temp/update-audit-25629220/binary-reference-audit.json) | Per-mod direct game-reference results. |
| [Managed API removals](../.codex-temp/update-audit-25629220/managed-api-removals.json) | API removals across managed assemblies. |
| [Dynamic type inventory](../.codex-temp/update-audit-25629220/dynamic-game-type-audit.json) | Game-qualified string-selected types and changes. |
| [Dynamic member inventory](../.codex-temp/update-audit-25629220/dynamic-game-member-audit.json) | Supplementary dynamic selector results. |
| [Asset reference audit](../.codex-temp/update-audit-25629220/asset-reference-audit.json) | Old/current catalog mappings for authored GUID literal sites. |
| [Unchanged-mod builds](../.codex-temp/update-audit-25629220/builds/build-results.json) | Isolated compile results for the other 22 mods. |
| [Focused contracts](../.codex-temp/update-audit-25629220/verification/contract-results.json) | Initial targeted results; later reruns supersede migrated-check failures. |
| [Transpiler IL validation](../.codex-temp/update-audit-25629220/verification/transpiler-il-validation.json) | Seven actual IL/local comparisons and unique insertion counts. |
| [Save completion test](../.codex-temp/update-audit-25629220/verification/Deeds-save-completion.log) | Executable async publication success/failure/cancellation and isolation checks. |
| [Final candidate checks](../.codex-temp/update-audit-25629220/verification/final/results.json) | Final six builds, version contract and migrated-check outcomes. |
| [Post-repair compiled references](../.codex-temp/update-audit-25629220/verification/post-repair/binary-reference-audit.json) | All 28 binaries; zero previously-resolvable removed-reference findings, subject to the audit limits above. |

The scratch inspection program and its run log are retained alongside these
reports for reproducibility. Its generated project is an analysis utility;
the initial planning did not rebuild mods. Subsequent implementation rebuilt
only the six repaired repository binaries, as recorded above.
