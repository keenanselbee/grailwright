Lighting Addon Update Compatibility Plan
=======================================

Current status, November 7, 2026: candidate implementation and isolated
verification are complete for All Lights, Contact Shadows, and Global
Illumination; all five repair packages were staged disabled and subsequently
enabled/deployed on the Grailwright profile at the user's request. Gameplay acceptance remains
pending. The original research and plan below are retained as history; its
older game-build observations and original Fog/GI scope are superseded by
[the current repair receipt](halloween-compatibility-repair-status.md).

The confirmed parent initialization failures require a separate early-load
Grailwright Lighting Compatibility patcher. Normal dependent addons start too
late, and Harmony cannot safely rewrite the already-invalid parent method on
the inspected Mono runtime. The patcher redirects the reviewed loader's plugin
load call, repairs exact reviewed parent bytes only in memory, and preserves
the parent JSON directory. Original DLLs remain unchanged. It is packaged for
the existing Vortex `bepinex-patcher` type; the addons remain normal plugins.

Current candidate versions are All Lights 2.1.3, Contact Shadows 0.1.5, Global
Illumination 0.2.0, and Lighting Compatibility 0.1.0. Better Volumetric Fog's
latest startup succeeded and remains a visual regression case rather than a
demonstrated repair target.

Restore the three reported lighting integrations while retaining the original
parent mod plus KS Addon installation model. Support later parent releases when
their required contracts remain compatible, and stop applying temporary repairs
when a verified native update makes them unnecessary. Do not promise automatic
support for arbitrary future game, Unity, HDRP, or parent-mod changes.


Scope and evidence
------------------

| Integration | Current authored add-on | Initial scope |
| --- | --- | --- |
| All Lights Cast Shadows | 2.1.2 | Repair confirmed add-on initialization failure; verify parent, selection, atlas protection, restoration, and dawn/dusk behavior. |
| Contact Shadows | 0.1.4 | Reproduce reported failure; inspect parent contracts and HDRP light, camera, and volume integration. |
| Better Volumetric Fog | 0.1.3 | Reproduce reported failure; inspect parent application, fog discovery replacement, and HDRP cache events. |

The user-supplied screenshot reports `MissingMethodException: Method not found:
int UnityEngine.SceneManagement.Scene.get_handle()` during All Lights Cast
Shadows Addon 2.1.2 initialization. The source calls that getter in
[ManagedShadowController.cs](../mods/KSAddons/KSTGAllLightsCastShadowsAddon/src/ManagedShadowController.cs)
at initialization and scene changes, and in
[DawnDuskShadowController.cs](../mods/KSAddons/KSTGAllLightsCastShadowsAddon/src/DawnDuskShadowController.cs)
when computing the loaded-scene signature. Fixing only the first call would leave
other failure paths.

Unity documents an `int` to `SceneHandle` return-type change that affects compiled
plugins in its [Unity 6.3 upgrade guide](https://docs.unity.com/en-us/engine/6000.3/manual/upgrade-guides/upgrade-guide-unity63).
This is a plausible explanation, not confirmation of the reporter's runtime.
The screenshot's replies associate the failures with game update 1.31; they do
not supply independent logs proving that all three original mods fail.

The local Steam manifest inspected during diagnosis still records installed
build `25629220`, with target build `25966682` and branch `mono`. A target build
entry is not evidence of a completed update. The available local BepInEx log
reports Unity `6000.0.41`; it is older evidence, not a fresh 1.31 session.
The [earlier update plan](game-update-25629220-plan.md) also targets the older
build and cannot establish compatibility with the reported Halloween update.

All three add-ons currently declare hard parent dependencies and resolve private
parent members using reflection. Those dependencies establish ordering and
presence, not successful parent initialization. Source review also found stale
version wording in the Contact Shadows and Fog smoke matrices and the
[KS Addons overview](../mods/KSAddons/README.md); reconcile that wording during
implementation without treating the old text as a test result.

Global Illumination is an integration regression case, not a fourth confirmed
repair target. Expand its implementation scope only if evidence identifies a
related failure. IL2CPP support, unrelated mods, parent redistribution, automatic
downloads, and a universal mod compatibility framework are outside this plan.


1. Establish the exact failing combinations
-------------------------------------------

Before selecting a patch, collect a reproducible identity record for each tested
combination: game build and branch, Unity and HDRP assembly versions, BepInEx
version, parent package/file version, parent plugin GUID and reported version,
parent assembly identity and SHA-256, and add-on version and SHA-256. Parent
package labels and embedded plugin versions can differ; record both.

Use a unique repository-local `.codex-temp` investigation directory for receipts,
logs, metadata reports, and any legally available test references. Keep originals
read-only and record where each input came from. Reuse useful existing inputs;
do not copy the entire game merely to collect a few assembly references.

Inspect installed files read-only with the repository's ILSpy and UnityPython
wrappers. Obtain matching target references before claiming a target build pass.
Updating Steam, changing branches or profiles, deploying mods, and launching a
controlled game test remain separately authorized actions; this planning request
does not authorize them.

For each parent, separate these checks:

1. Inspect parent-only startup and first gameplay application on the target game.
2. Inspect parent plus the currently released add-on under the same conditions.
3. Record the first failing method, complete exception, and whether it occurs
   before parent initialization, during add-on startup, or during gameplay.
4. Compare the exact referenced Unity/HDRP/game members against target metadata,
   including signatures, return types, field types, and access patterns.
5. Check any newer upstream parent release independently; do not infer its
   behavior from a version number or assume the old binary is still current.

Exit criterion: classify each failure as add-on API incompatibility, parent API
incompatibility, changed integration contract, loader/branch mismatch, or still
unreproduced. An unreproduced report stays open; it does not justify a blind patch.


2. Separate compatibility repairs from add-on features
------------------------------------------------------

Keep three concerns distinct in the implementation:

- Runtime compatibility: our own calls into Unity, HDRP, and the game.
- Temporary parent repairs: narrowly scoped fixes for demonstrated defects in
  identified parent implementations.
- Add-on features: bounded shadow selection, state restoration, interior-only
  policies, performance settings, and other player-selected behavior.

A native parent update can remove the need for a temporary repair without
removing the usefulness of the add-on's features. Conversely, matching member
names alone does not establish that a replacement controller can safely own a
new parent's state.

Resolve the parent assembly through its registered plugin identity, then resolve
types within that assembly. Avoid selecting an unrelated or duplicate assembly
through unrestricted type-name lookup. Resolve exact method signatures, return
types, field/property types, static versus instance members, and required access
before installing patches. Reject ambiguous overloads and missing contracts.

Use small per-parent adapters for meaningful known contract differences. Prefer
a documented parent API if one exists and is verified. Share only demonstrated
common probe/cleanup logic; do not build an adapter registry or public framework
before the three integrations require it.

| Detected parent/runtime state | Temporary repair | Add-on features |
| --- | --- | --- |
| Known broken implementation with matching repair preconditions | Apply the narrowly tested repair once. | Enable validated feature groups. |
| Verified native fix with compatible feature contracts | Skip the obsolete repair. | Keep compatible features and user settings. |
| Newer parent with matching structural contracts, but unverified semantics | Do not infer repair applicability from its version. | Admit only groups whose required behavior can be established; otherwise suspend them pending validation. |
| Renamed, missing, ambiguous, or incompatible core contract | Do not guess a substitute or rewrite unknown code. | Leave the parent untouched by the unsupported group and explain what was disabled. |
| Missing parent or wrong loader branch | Do not bypass the dependency. | Remain inactive with an actionable dependency diagnosis. |
| Parent fails before the add-on starts | A late patch cannot establish recovery. | Follow the early-load decision in section 4. |

Repair eligibility must include the actual defect precondition: for example,
an obsolete member reference and a reviewed method-body pattern. Version ranges
are supporting metadata. Use exact binary fingerprints for repairs where a
safe semantic signature cannot be established. Absence of the old pattern means
"repair not applicable or unknown," not automatically "native fix verified."

Report per-feature states such as active, repair unnecessary, or disabled because
of an unsupported contract. Log parent identity and the exact reason once at
startup. Preserve the existing optional Grail Floating Text reporting without
repeated per-frame warnings. Do not report the whole add-on active after a partial
startup failure.


3. Repair our scene tracking first
----------------------------------

Remove direct dependencies on the obsolete `int Scene.get_handle()` signature
from all All Lights add-on execution paths, including disabled-feature paths
that may still be JIT-compiled during initialization. A version check around a
direct call is not sufficient proof that the old reference cannot fail.

Prefer scene-loaded, scene-unloaded, and active-scene-change events to invalidate
cached discovery and owned state. Select a scene-identity implementation only
after testing its APIs on both the retained older runtime and the target runtime.
Options are a verified stable Scene equality API or a cached reflected handle
getter whose boxed value retains the actual runtime type. Avoid compiling a new
unconditional `SceneHandle` dependency if the same DLL is intended to support
older Unity versions.

Do not identify scenes by name or build index alone. Additive instances can share
those values. Do not truncate a new handle representation to an integer or use a
hash as unique identity. Clear identity and discovery state on unload so reused
handles cannot resurrect stale lighting snapshots. Dawn/dusk invalidation should
observe actual scene membership changes rather than rely solely on a potentially
colliding integer signature.

Keep resolution cached and work bounded. No reflection-based global search every
frame, and no new recurring all-object discovery. Preserve restoration before
discarding still-valid owned light or day/night state.

Exit criteria: all affected source sites are addressed; compiled-reference
inspection finds no obsolete direct getter dependency in the repaired add-on;
identity, invalidation, startup, and scene transitions work on both supported
runtime families. If one DLL cannot safely span them, document that evidence and
choose explicit runtime-specific packaging rather than claiming false coverage.


4. Repair original mods only where diagnosis requires it
--------------------------------------------------------

An ordinary KS Addon remains the preferred delivery model. Patch a failing
parent method at runtime only when the parent can initialize sufficiently for
the add-on to attach and the replacement behavior is narrow and testable. Keep
parent DLLs and JSON files unchanged on disk.

If the parent fails during `Awake`, a static initializer, or earlier, establish
the actual loader lifecycle before choosing an earlier hook. Do not remove hard
dependencies merely to race the parent's initialization, or blindly rerun its
`Awake` after an exception; partially initialized subscriptions and state may
already exist. A native parent update is preferable when available and verified.

If a startup repair is unavoidable, prototype a narrowly targeted early-load
component against exact parent/runtime identities in isolation. It must alter
only the necessary load-time behavior, preserve disk originals, skip already
fixed parents, and stop cleanly on mismatched inputs. Verify that the installed
BepInEx preloader/loader mechanism can actually reach the required assembly and
method before relying on it. This is a conditional design branch, not an assumed
capability of a normal plugin.

An early component may require a different BepInEx installation location. Before
adopting it, review the existing package exporter, VDB plugin deployment type,
duplicate installation handling, and removal/rollback behavior. Do not place a
patcher in a normal plugin folder and assume it runs early. If this changes the
installation model, record the tradeoff explicitly before implementing that
branch. Never distribute a modified parent DLL as an unannounced replacement.


5. Harden each integration against native updates
-------------------------------------------------

### All Lights Cast Shadows

Inspect `TGAllLightsCastShadows.ShadowManager`, its apply, restore, update, and
scene-cooldown methods, its config representation, and HDRP refresh/dimmer hooks.
Review `TGAllLightsCastShadowsAddon.cs`, `ManagedShadowController.cs`, and
`DawnDuskShadowController.cs` together.

Treat managed selection, captured-state restoration, and parent suppression as
one coupled group: do not suppress parent behavior unless the replacement and
restoration paths are ready. Optional dawn/dusk behavior can disable separately
if its day/night contract changes. Do not fall back automatically to an unbounded
legacy mode when safe-selection prerequisites are missing.

Preserve hard light/map budgets, staged fill, non-overlapping handoffs, stricter
parent limits, live parent strength, special-light exclusions, and external
HeroLight ownership. Validate these semantics again if a newer parent introduces
its own budget, scheduler, or selection controller. A native fix to startup alone
must not silently turn off these features.

### Contact Shadows

Inspect `TGContactShadows.ContactShadowManager`, `LocalConfig.Current`, runtime
enable state, scan scheduling, apply/revert/cooldown/update methods, and
`HdrpSupport` volume and per-light methods. Validate the actual HDRP camera-frame
and light-state members before capture or mutation.

Keep stable selection and exact light/camera/volume restoration atomic. Use a
verified parent API when a future version exposes one; otherwise retain the
known private-member adapter only while its complete contract holds. Preserve
parent toggle behavior, live JSON reload, configured light limits, and interior
transitions without writing temporary overrides back to the JSON file.

### Better Volumetric Fog

Inspect `TGVolumetricFix.VolumetricFixManager`, `VolumetricFixSupport`, config
quality, runtime enable state, and scheduling. Separately inspect the fog-search
replacement and the HDRP `VolumeManager`, `VolumeStack`, and `VolumeProfile`
events used to keep cached Fog discovery complete.

The current discovery transpiler already requires exactly one generic,
zero-argument `Resources.FindObjectsOfTypeAll<Fog>` call and throws otherwise.
It is installed first, even when `OptimizeFogDiscovery` is false. Consequently,
a native change to the search can currently disable the whole add-on. Move this
check into preflight and install the replacement and its supporting cache hooks
only when the optimization is enabled and its complete contract is supported.
Preserve the existing live `OptimizeFogDiscovery` setting: a false-to-true change
must validate, seed the cache, and activate the complete group transactionally;
true-to-false must restore the original search and remove only that group's hooks
and cache state. Repeated toggles must not duplicate hooks, and failed activation
must leave contextual behavior and the original search intact.
Preserve the exact-match safeguard and verify surrounding IL semantics, labels,
and exception blocks. Zero, duplicate, or changed matches must not produce a
partial rewrite. A newer parent may already cache discovery: skip our replacement
only after confirming the native behavior, and do not add a second cache that
fights it. If cache hooks become incompatible, retain contextual quality behavior
only when its independent apply/restore contract is verified; explicitly report
that discovery optimization is unavailable. Do not claim smooth frametimes from
a startup-only test.


6. Make initialization and cleanup transactional
------------------------------------------------

Probe contracts without mutating parent state, decide supported feature groups,
prepare snapshots and bindings, then install each group's patches and events.
Publish an active state only after the complete group succeeds.

All Lights and Contact currently log startup exceptions and disable their
components without immediately clearing `Instance`, unpatching partial Harmony
work, or unsubscribing config events. Disabling a component does not make static
patch callbacks unreachable. Fog already unwinds those resources, but needs a
review of restoration when post-patching context initialization has already
mutated parent state. Its temporary quality override finalizer must continue
restoring the value while preserving the original exception.

Track ownership of patches, events, coroutines, caches, temporary overrides, and
created resources. Use distinct patch ownership where groups need independent
rollback. On partial failure, stop callbacks, restore only captured state still
owned by that group, remove only its patches/subscriptions, clear references,
and remain inactive. Preserve other mods' Harmony patches. Cleanup must be safe
after any initialization step and safe to repeat on disable and destruction.
Attempt cleanup steps independently: one restoration exception must not prevent
later unpatching, unsubscription, or instance clearing. Report any incomplete
restoration explicitly rather than hiding it behind a successful unload message.

Restoration must not overwrite a newer external owner's change. Define ownership
rules for every changed field; preserve existing compare-before-restore behavior
where available and test conflicts explicitly. Do not restore stale snapshots
into a replacement scene or a different parent config instance.

Resolve compatibility once per process, with bounded retries only for explicitly
expected late runtime objects. Parent DLL replacement requires a game restart;
do not attempt to hot-swap parent assemblies. Preserve plugin GUIDs, config keys,
and user settings. Apply repository schema/recovery policy only if a qualifying
setting meaning or default actually changes; a compatibility refactor alone
does not justify a config reset.


7. Verification and acceptance
------------------------------

Create small authored fixtures for parent contracts and failure injection; do
not commit third-party assemblies or copied implementation. Use actual permitted
game/parent references locally to confirm that fixture assumptions match reality.

| Case | Required result |
| --- | --- |
| Older supported runtime and known parent | Existing add-on behavior and restoration remain correct. |
| Reported target runtime and known parent | Reproduced failure is repaired; successful startup and gameplay are separately recorded. |
| Native-fixed parent | Obsolete repair installs zero patches; compatible add-on features remain active. |
| Higher parent version with unchanged validated contracts | Version alone does not reject it; tested feature groups behave correctly. |
| Same parent version label with different binary | Re-evaluate actual contracts and repair identity; never trust the label alone. |
| Changed return type, field type, overload, or declaring assembly | Reject unsupported bindings before mutation with a useful diagnosis. |
| Fog transpiler zero, one, and duplicate matches | Only the reviewed expected pattern transforms; other inputs remain unchanged. |
| Fog optimization false-to-true-to-false, repeated across scene changes | Cache seeds before takeover, hooks install once, and disabling restores original discovery without affecting contextual quality. |
| Failure after each patch/subscription/mutation step | No orphan patch, callback, override, volume, or stale active-state claim. |
| Parent absent, duplicate, disabled, or failed initialization | Clear classification; no speculative takeover or false recovery. |
| Repeated toggle, config reload, scene reload, additive scenes, and unload | Exact ownership and cache invalidation; no accumulated subscriptions or stale state. |
| Another mod changes an owned value | Release or coordinate ownership without restoring over its newer value. |

Synthetic native-fixed fixtures validate our decision logic, not compatibility
with an unreleased upstream version. Mark real native-update verification pending
until that binary exists and has been tested. Keep a compact support table keyed
by game/runtime and parent identity with separate inspected, built, startup,
gameplay, and performance results.

Extend the existing [All Lights matrix](../mods/KSAddons/KSTGAllLightsCastShadowsAddon/docs/TEST-MATRIX.md),
[Contact Shadows matrix](../mods/KSAddons/KSTGContactShadowsAddon/docs/TEST-MATRIX.md),
and [Fog matrix](../mods/KSAddons/KSTGVolumetricFixAddon/docs/TEST-MATRIX.md).
Preserve permanent IDs and existing results. New rows start as `Not run`.
Cover parent-only versus repaired combinations, interiors/exteriors, fast travel,
additive loading, dawn/dusk, hotkeys, config reload, disable/unload, and simultaneous
use of all three add-ons. Include Global Illumination, No Player Light, MageLight,
Eyes in the Dark, and Grail Floating Text where their existing integrations apply.

Measure identical views with consistent settings and warmed-up runs for light
budgets, shadow-map pressure, global discovery frequency, and frametime spikes.
Record inputs and observations; do not set an unsupported universal FPS promise.

Run the existing relevant checks during implementation:

```powershell
.\mods\KSAddons\KSTGAllLightsCastShadowsAddon\tools\Test-SafeShadowSelectionRules.ps1
.\mods\KSAddons\KSTGAllLightsCastShadowsAddon\tools\Test-SafeShadowSelectionContracts.ps1
.\mods\KSAddons\KSTGAllLightsCastShadowsAddon\tools\Test-DawnDuskShadowContracts.ps1
.\mods\KSAddons\KSTGContactShadowsAddon\tools\Test-StableContactShadowContracts.ps1
.\tools\Build-Mod.ps1 -Mod TGAllLightsCastShadowsAddon
.\tools\Build-Mod.ps1 -Mod TGContactShadowsAddon
.\tools\Build-Mod.ps1 -Mod TGVolumetricFixAddon
.\tools\Test-ModVersionConsistency.ps1
```

Add focused executable coverage for compatibility selection, scene identity,
patch rollback, and Fog cache/transpiler behavior. These are proposed tests, not
existing passed checks. If shared config code, schemas, preservation rules, or
config manifests change, also run `Test-ConfigRecoveryContracts.ps1` and
`Test-ConfigPreservationContracts.ps1`. Shared runtime helper changes require
checks and builds for every consuming mod.

The example builds auto-detect the local game. For target verification, supply
`-GameRoot` and, when needed, `-BepInExRoot` pointing to the verified matching
reference environment. A successful build against the current older install is
only an older-runtime build result. Retain exact candidate identities before a
subsequent build replaces an output; cross-runtime claims require testing the
same intended release DLL on each advertised runtime.


8. Delivery order and completion gates
--------------------------------------

| Milestone | Deliverable | Gate |
| --- | --- | --- |
| A. Reproduction | Identity receipt and failure classification for each integration. | Matching target references and reproducible evidence; unknowns remain explicit. |
| B. Add-on repair | All Lights scene compatibility plus focused tests and cleanup. | No obsolete getter path; scene lifecycle and rollback checks pass. |
| C. Parent integration | Validated adapters and only necessary parent repairs. | Known-broken, native-fixed, and unsupported-contract cases behave distinctly. |
| D. Regression | Builds, compiled-reference audit, and gameplay/performance evidence. | Each claimed supported combination passes its required checks. |
| E. Release preparation | Final metadata, changelog, README, support table, and package identity. | Reviewed source and test evidence correspond to the candidate bytes. |
| F. Authorized release | Exact retained archive staged/published through existing tools. | VDB/Nexus outcomes reported separately from gameplay acceptance. |

Implement B first because the screenshot and source establish a concrete add-on
failure path. Contact and Fog repairs follow their reproduction evidence; do not
delay a verified All Lights repair solely to invent fixes for unconfirmed causes.

Before release version selection or packaging, read the shared software-versioning
policy. Choose new versions from the actual release/reservation state at that time;
do not preassign or reuse staged versions in this plan. Update each changed
`mod.json`, source version, changelog, installed-user README, applicable overview,
and the top-level Current Mods table together. Describe supported parent families
and native-repair handoff accurately; avoid an unqualified "all newer versions."

Build iterations remain compile-only. A later authorized release uses the existing
per-mod locks, final VDB staging, retained archive, and Nexus workflow. Do not
alter live installs, parent files, deployment profiles, or publication state as
part of creating this plan. Retain existing rollback packages and release receipts.

For future upstream releases, repeat identity capture, static contract comparison,
repair applicability checks, and focused gameplay tests. Prefer removing obsolete
repair paths from newly released candidates once older supported combinations no
longer need them, while retaining historical release bytes and evidence.

Completion means the reproduced failures are fixed, supported features survive
verified native parent updates, unsupported contracts degrade without partial
takeover, and each advertised combination has matching runtime evidence. Passing
source checks, compiling, or printing a plugin loading line alone is insufficient.

Retain only useful investigation evidence with its purpose, reproduction command,
and retention reason. Remove task-owned transient scratch after verification,
without touching unrelated working-tree changes, historical evidence, `.vdb`,
or Nexus upload journals.
