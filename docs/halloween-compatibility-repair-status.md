Halloween Compatibility Repair Status
=====================================

Updated November 7, 2026. The latest game run confirms lighting parent/addon
startup, shadow selection, toggle restoration, and scene changes. KBM 2.0.8
loaded all 167 reward sounds but exposed an unsafe early FMOD initialization
path matching a captured missing-listener exception. KBM 2.0.9 now guards audio
readiness, passes focused regression checks, and is deployed for the next game
test. Full visual and audible acceptance remains outstanding. No Nexus
publication, commit, or push is part of this work.

Current test preparation: Wessberg Lighting Compatibility Fix 0.1.1 is enabled
and deployed on the Grailwright profile. Its internal identity remains
`GrailwrightLightingCompatibility`. The previous 0.1.0 package is disabled and
retained. The user supplied Nexus file-group metadata for the new file; uploaded
archive identity has not been independently verified. The patcher stays out of
the shared KS Addons page description at the user's request.


Candidate packages
------------------

| Package | Version | Change |
| --- | --- | --- |
| Wessberg Lighting Compatibility Fix | 0.1.1 | Early BepInEx patcher; repairs the reviewed parent scene getters in memory before Awake. |
| KS All Lights Cast Shadows Addon | 2.1.3 | Removes obsolete direct scene handles; event-driven scene invalidation, exact scene comparison, and guarded parent admission. |
| KS Contact Shadows Addon | 0.1.5 | Registered-parent binding, startup/update admission, and failure isolation before runtime callbacks. |
| KS Global Illumination Addon | 0.2.0 | Registered-parent binding, startup/update admission, and failure isolation before runtime callbacks. |
| Killing Blow Mastery | 2.0.9 | Loads reward WAVs through FMOD only after the existing runtime and an audio listener are ready; guards cached playback and cancels loading during shutdown. |

Lighting Compatibility belongs under
`BepInEx/patchers/GrailwrightLightingCompatibility`; the other packages belong
under `BepInEx/plugins`. A full game restart is required. The original lighting
parents remain required. The VDB package declaration and Grailwright staging
helper require an explicit matching patcher deployment type; ordinary packages
retain their existing plugin target. No VDB extension update is required.

The early repair checks exact parent, runtime, loader, and Harmony identities,
then validates every obsolete getter and assembly-path call before rewriting.
Unity's inspected integer conversion is used without truncation. The parent
DLL and JSON files are not edited on disk. A parent with no obsolete getter
passes through unchanged; this is not a blanket feature-compatibility claim.
Unknown broken binaries are rejected with a diagnosis. See the patcher's
[support record](../mods/GrailwrightLightingCompatibility/docs/SUPPORT.md).

No config schema, default, or sound asset changes were required. Initial staging readback
shows exactly five added installed packages, all unselected, with the patcher
registered as `bepinex-patcher` and the four ordinary packages using the plugin
type. All 715 pre-existing mod records and active-profile selections, profile
identities, config contents/links, and 119 deployed DLL contents/links match the
baseline. Each finish receipt has empty profile work, unchanged activation, and
no requested deployment. Every staged file matches its immutable archive, and
each packaged DLL matches the compiled source output. KBM contains 170 files;
each lighting package contains three. Old packages remain available.

Subsequent deployment request `069cdb0a-86a4-46b9-afde-1352f2576a98` completed
on profile `k8cKjFZe0` (Grailwright). All five enabled packages passed VDB's
staged and deployed file verification with zero differences. Independent live
DLL hashes match the retained packages; the compatibility DLL is under
`BepInEx/patchers`, and the other four are under `BepInEx/plugins`, with one
matching DLL each. The four previous versions were disabled and retained;
other enabled selections did not change. The patcher was already selected
before this deployment. No game was launched. Local-only receipts and before/
after selection evidence are in `.codex-temp/halloween-deploy-20261107-01/`.


Verification and remaining acceptance
-------------------------------------

Isolated testing uses the installed game Mono runtime without launching the
Unity player. The reviewed parent Awake/Update methods compile after the repair,
and the loader interception, original-path preservation, duplicate-load handling,
native-fixed bypass, and rejection cases have focused regression coverage.
Missing Unity internal-call warnings in the isolated host are not a game test;
the parent gameplay methods are not invoked there.

All Lights scene tests cover additive changes, reused identities, active-scene
restoration, scan requests, and event unsubscription. Additive changes retain
surviving dawn/dusk ownership records so external edits are not reclaimed.
Existing shadow selection, dawn/dusk, Contact, and GI contracts pass. KBM tests
exercise the production loading, selection, playback, and disposal methods
against controlled native doubles, including malformed audio and mixer ownership.

The deployment-type checks pass. The existing VDB contract suite is blocked in
the full working tree by the pre-existing unregistered MagicCastDiagnostics
manifest. The unchanged suite passes in an isolated snapshot containing the
registered manifests and the current relevant scripts; the unrelated diagnostic
package registration was not changed.

Next game test: confirm the early repair precedes all three parent initializers,
then check interiors/exteriors, fast travel, save/load, toggles, dawn/dusk, and
exact restoration. Trigger KBM rewards and verify audible playback at the SFX
volume. Confirm S&B food display values and Wyrd Sight behavior. Glorious UI
1.7.8 remains disabled by the existing profile choice; its virtual-wheel test is
deferred until selected.
All new manual matrix rows remain Not run.

KBM startup follow-up: VDB finish request
`d732280d-f0a4-48c1-973e-1e0420632379` deployed 2.0.9 on Grailwright profile
`k8cKjFZe0`. Build `f8901ad4a75c48906101e23d` passed full staged/live verification
with zero differences. Version 2.0.8 is disabled and retained; all other enabled
selections and config files are unchanged. Glorious UI remains disabled.
The executable production-method harness now covers absent runtime, absent or
lost listeners, runtime loss, readiness recovery, cached playback, cooldown
preservation, and teardown while waiting. A readiness-bypass mutation fails
the regression suite. Existing playback, routing, finisher, and notification
contracts and the canonical build pass. The first build attempt caught a stale
local Nexus changelog target; it was corrected to 2.0.9 before the successful
build and deployment. No remote Nexus content was changed.

Next KBM acceptance: start the game fresh, check for waiting/resumption diagnostics
and all 167 loaded sounds, confirm no GetListenerPosition startup incident,
trigger reward sounds at normal SFX volume, and exit normally. No game was
launched after deploying 2.0.9. Local-only evidence and the previous log are under
`.codex-temp/kbm-startup-fix-20261107-01/`.

Next-test deployment request `17a30b02-fcb6-430f-bd04-053cddce1b88` completed
on November 7, 2026. All five repair packages above, Wyrd Sight Addon 1.2.9,
and Steel and Bone 4.8.4 passed full staged/deployed verification with zero
differences. The three live lighting parents match the reviewed repair hashes.
Only the lighting patcher's enabled version changed. Existing diagnostics remain
enabled for lighting, Wyrd Sight, and Steel and Bone. KBM diagnostics were enabled,
and its previously saved ExecuteAtAnyHealth test override was disabled to retain
normal execution rules. All other config files are unchanged. The previous game
log, configuration backup, and exact receipts are retained locally under
`.codex-temp/next-game-test-20261107-01/`. No game was launched.


Other findings from the user's latest run
----------------------------------------

The run captured at 18:10 UTC uses Better Movement 1.3.2, FoA Mod Manager 0.6.66,
Immersive Footsteps 0.4.2, and the updated Avalon optimizer components. VSG's
hash matches the updated package; its old patch failure is gone and Versatile
Weapons reports integration ready. The old Combat Mod is absent. Wyrd Sight
Addon 1.2.9 and Steel and Bone 4.8.4 initialize successfully. Glorious UI is absent.

| Item | Current disposition |
| --- | --- |
| Tainted Economy | Four open-generic service-price patches fail; concrete WeightReduction patches succeed. Service mutation and dry-run settings are off. A generic-target issue is the leading explanation, not a fully captured inner compiler diagnosis. An upstream fix or separately tested adapter must avoid multiplying both base and override results. |
| Loot Name Colors | The warning is an unnecessary field fallback probe after finding the supported Target property. No functional repair is justified by that warning alone. |
| FOA Diagnostic Tool | Old integer scene getter aborts its startup dump. Prefer an upstream rebuild. Disabling WriteSceneSnapshot is a possible narrow workaround, not applied or game-tested here. |
| Avalon AI FoA Host | Six dependencies are missing. Leave unresolved until the intended compatible dependency set is selected; do not install overlapping systems automatically. |
| BetterLOD | 2.6.17 is now loaded, contrary to the previous baseline exclusion. Culling and far-clip changes are active; no code failure was demonstrated. Component selection remains a separate test-setup decision. |
| Better Volumetric Fog | Startup succeeds; visuals and transitions remain unverified. |
| Main Menu Music | Recovered from the initial bus warning and played successfully. |

Local-only retained evidence: `.codex-temp/halloween-repairs-20261107-02/`
contains the baseline log, state verification, and focused VDB snapshot.
`.codex-temp/kbm-thirdparty-triage-20261107-a4cf6e/` contains approximately
0.8 MB of exact-identity third-party research and its reproduction note.
Immutable staged archives and receipts must remain under `.vdb` for rollback
and exact package identification.

The early-load investigation retains approximately 5.4 MiB under local-only
`.codex-temp/lighting-parent-probe-20261107-9f2c/`. Automatic approval review
rejected cleanup of its copied test binaries with the sole reason "blocked by
policy"; no alternative deletion was attempted. Its RETENTION.txt records the
purpose, reproduction commands, and cleanup result. Successful regression-suite
scratch cleaned itself normally.
