Halloween 1.31 First-Launch Preflight
====================================

Prepared November 7, 2026. This is an installed-mod and available-update audit,
not a completed 1.31 runtime test. No game launch, installation, config edit,
Vortex profile change, or deployment occurred.


Evidence and environment
------------------------

Steam still reports installed build `25629220`, target build `26298687`,
`StateFlags=1030`, and branch `mono`. The user is updating the game. Capture the
completed build after Steam finishes; a target-build entry is not completion.
The preserved BepInEx log was last written October 10, 2026, at 08:42:02 UTC and
reports BepInEx 5.4.23.3 and Unity 6000.0.41.4645959. This is an older baseline.

The official Nexus API returned file listings for 34 of 42 relevant pages and
HTTP 403 for eight. Current active Mono release manifests were compared against
installed DLL SHA-256 hashes. Selected installed BepInPlugin attributes were
read as metadata without executing the assemblies. Vortex deployment manifests
provided source-package identities. Package labels, assembly versions, and plugin
versions are different identifiers; old staging-folder labels proved misleading.
DLL identity is not proof of asset/config identity or runtime compatibility.


Available updates
------------------

Eight packages have newer available releases and changed installed DLLs. Upload
dates alone do not establish a 1.31 fix. These are verified update candidates;
their combined gameplay compatibility remains untested.

| Mod | Installed plugin | Current Nexus file label | Uploaded UTC | Notes |
| --- | --- | --- | --- | --- |
| [Better Movement](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/102?tab=files) | 1.3.0 | 1.3.2 | November 6, 2026 | File 1921; retest KS Better Movement Addon hooks and slide/combat behavior. |
| [Wyrd Sight](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/94?tab=files) | 1.2.0 | 1.3.0 | November 6, 2026 | File 1918; retest KS pulse/outline integration. |
| [Better UI](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/111?tab=files) | 1.0.2 | 1.0.6 | November 7, 2026 | File 1925. |
| [Glowing Ores](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/227?tab=files) | 1.0.2 | 1.0.3 | November 5, 2026 | File 1913; preserve brightness preferences. |
| [Visible Sheathed Gear](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/255?tab=files) | 1.0.0 | 1.0.1a | October 3, 2026 | File 1789; existing hide-weapon failure makes this a priority. |
| [FoA Mod Manager](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/167?tab=files) | 0.6.62 | 19 (package label) | September 22, 2026 | File 1723; choose Mono and preserve profiles. |
| [Immersive Footsteps](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/257?tab=files) | 0.4.1 | 4 (package label) | August 24, 2026 | File 1446. |
| [Avalon Optimized](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/286?tab=files) | Load 0.4.8; Optimizer 1.7.3; Render 0.9.0 | 2.4 (bundle label) | October 3, 2026 | File 1786; all three active DLLs differ. Preserve the disabled BetterLOD selection. |

One additional replacement needs review: the current
[Block with Spell in Offhand](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/204)
package (file 1474, label 1, uploaded August 25) replaces the installed TG Combat
Mod 1.1.0. The author's live description explicitly renames
`TaintedGrailCombatMod.dll` to `BlockwSpellinOffhand.dll` and the config to
`ludachris.blockwspellinoffhand.cfg`. Update the enabled Vortex package rather
than loading both DLLs; preserve the old package for rollback and review migrated
settings. File label 1 is not directly comparable to plugin version 1.1.0.


No newer DLL in the inspected active files
------------------------------------------

All Lights Cast Shadows and Contact Shadows still list Mono 1.0.0-mono from
April 2; Better Volumetric Fog lists 1.0.2-mono from May 3. Installed parent DLLs
match those files. There is no newer native Mono lighting repair in these
listings. Continue the [lighting repair plan](lighting-addon-update-compatibility-plan.md)
after capturing the actual target failure. The screenshot proves an All Lights
add-on failure, not three independently confirmed parent failures.

These packages also have matching deployed DLLs: Global Illumination, Animation
Framerate Unlock, Avalon Core, Avalon Cheat Panel, Tainted Interface, Tainted
Music, Avalon Stash, Hold to Steal, Skills Uncapped, The Missing Pebbles, Tainted
Texture Budget, Calm Deaths, Improved Inventory, Less Hold Time, Light Control,
Persistent Corpses, Fishing Multiplier, Mining Multiplier, Woodcutting Multiplier,
and Visible First Person Body. This does not establish 1.31 compatibility.

All 19 enabled Control and Menu Tweaks DLLs match current release 61, although
the staging folder says 60.2. Reinstalling identical bytes will not fix the old
Loot Colors warning. Preserve the unselected optional components.

The Nexus BepInEx package remains 5.4.23.3, matching the old logged loader version.
This plugin-directory hash audit did not compare loader core files. Keep the
Mono loader; an IL2CPP/BepInEx 6 package is not an interchangeable upgrade.

Avalon Progression Core's main DLL is absent. A differently hashed abstractions
DLL is bundled with Crime and Consequences. That is not evidence that the whole
framework should be added or the bundled DLL overwritten; verify the owning
mod's exact requirements first.


Unresolved Nexus pages
-----------------------

The following official API inspections returned HTTP 403. Cached descriptions,
historical hidden notices, and old file pages do not establish current status
or download availability. Mark each Verify; do not infer a current release or
replacement from the cached web results.

- [Tainted Economy, 197](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/197)
- [Avalon AI FoA Host, 220](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/220)
- [Crime and Consequences, 185](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/185)
- [True Third Person, 188](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/188)
- [Avalon Exceptions, 216](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/216)
- [Merchant Stock Tweaks, 179](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/179)
- [Tainted Diagnostic Tool, 182](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/182)
- [QuickAuto Save Slots, 122](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/122)


Existing failures and misleading test conditions
------------------------------------------------

These line references belong to the preserved October 10 log, not the earlier
log referenced by the old game-update plan.

| Finding | Evidence | Interpretation |
| --- | --- | --- |
| VSG hide-weapon patch fails | Lines 819-831: missing `instantHide` parameter. | Existing real failure; verify after updating, including Versatile Weapons integration. |
| Avalon AI FoA Host never loads | Line 1397: six missing dependencies. | Dependency rejection, not evidence of a new 1.31 regression. Resolve the intended set or leave the optional host disabled in a separately approved test setup. |
| Tainted Economy loses four service-cost hooks | Lines 1838 and 1845-1847: IL compile failures. | Existing feature failures; upstream availability remains unverified. |
| Loot Name Colors expects absent interaction-UI field | Lines 6169-6172: `Target` missing. | Potential coloring degradation; current enabled DLL matches latest package. |
| TG Combat Mod inherited-target warnings | Lines 732, 740, 748, and 756. | Investigate replacement and combat coexistence; not proof every patch failed. |
| Unity log writer unavailable | Line 1. | BepInEx may omit Unity-only exceptions. |
| Rewired missing action names | Lines 6794-6804. | Attribution unresolved. |

ImprovedInventory's potion-tab warning prevents duplication and is not a proven
failure. The diagnostic tool eventually writes its report; main-menu music also
reports successful playback after a warning. The older plan's support-bundle
redaction failure is absent from this particular baseline log.

Three deployed Grailwright assembly versions lag their local manifests:

| Mod | Installed assembly | Local manifest |
| --- | --- | --- |
| Eyes in the Dark | 1.5.9.0 | 1.6.2 |
| Soul and Service | 3.9.7.0 | 4.0.2 |
| Steel and Bone | 4.6.2.0 | 4.8.3 |

Choose explicitly whether the run tests deployed releases or current local
candidates. If the latter, finish relevant checks and deploy those exact chosen
builds through the normal authorized workflow. Do not call an old-DLL failure a
test of newer source. Glorious UI, Wyrdsoul Reserve, and Magic Cast Diagnostics
are absent, not failed. The other 22 authored manifests numerically match
installed assembly versions; that alone does not prove byte identity or health.

Current Eyes config still enables `EnableThreatOverride=true` with
`ThreatOverrideValue=0`, and `EnableTimescaleOverride=true` with
`TimescaleOverrideMultiplier=0.01`, under Diagnostics in
`BepInEx/config/ks.tgfoa.eyes-in-the-dark.cfg`. Turn off both overrides before a
representative gameplay test. The multiplier changes world-clock speed, not
Unity gameplay time scale. `Diagnostics=false` does not disable these overrides.
No settings were changed here.

Reference Creature Spawner has `Action=None`, diagnostics enabled, and its
persistent reanimation test disabled. Avoid invoking spawn actions during the
baseline; installation alone does not mean it automatically spawns a creature.


First-launch sequence
----------------------

1. Finish the Mono update and record the final build/runtime.
2. Review and install the chosen nine update/replacement candidates through
   Vortex in a deliberate follow-up. Preserve optional selections, supported
   settings, requirements, and rollback packages; do not add dependencies based
   solely on similar DLL names or switch to IL2CPP files.
3. Choose the Grailwright versions under test and disable the two Eyes overrides
   for representative gameplay. Record any intentional deviations.
4. Launch once and wait at the main menu for startup diagnostics. Identify the
   first loader or parent failure before interpreting dependent add-on errors.
5. If startup succeeds, use a backed-up or disposable test save and exercise
   movement/Wyrd Sight, drawing/sheathing, short combat, inventory/settings,
   interior/exterior travel, and lighting. Do not overwrite the only real save.
6. Exit normally and capture the new logs before another launch. Separate old
   third-party failures, new third-party failures, Grailwright failures, loader
   or dependency failures, and unattributed errors. One pass is a smoke test,
   not acceptance of every mod's gameplay behavior.

BepInEx disk logging is enabled at Info and higher with `AppendLog=false`, so
the next launch overwrites its log. Unity listening is enabled but
`WriteUnityLog=false`; full Unity forwarding is not established. No Player.log
currently exists in the expected Questline LocalLow directory. Also check new
files under `C:/Users/Keenan/AppData/LocalLow/Questline/Fall of Avalon/Logs`;
the existing `10_10_2026_01_39_41.txt` is historical evidence.


Retained evidence and limits
-----------------------------

Local-only evidence is retained in `.codex-temp/halloween-preflight-20261107-01/`:
the preserved log and Steam manifest, installed DLL inventory and SHA-256 hashes,
Vortex deployment sources, selected plugin metadata, API observations/errors,
release manifests, comparisons, reproduction scripts, and a retention note.
Keep these through the first-launch comparison. They are small, ignored local
evidence; no entire game copy or release archive was downloaded. No historical
release, rollback payload, or unrelated task output was removed.

No compatibility checks were run against the incomplete target game update.
Available updates are not certified fixes. Eight upstream pages remain
unverified, and new Grailwright failures require the actual updated-game run.
