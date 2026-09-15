# Miniboss and icon handoff - 6 September 2026

> Update for 3.8.5: Tibby is re-enabled for lifecycle testing alongside the
> shared servant-owned equipment save fix. Its reported crash is not confirmed
> repaired. Use SAS-SMOKE-80 and SAS-SMOKE-81 on disposable saves. The original
> version-specific staging notes below are historical.

Soul and Service **3.7.2** and Reference Creature Spawner **0.2.8** are staged
in Vortex. Select and deploy them yourself, then restart the game. These are
local test builds; staging does not activate them or publish them to Nexus.
The spawner's source remains under `.codex-temp/reference-creature-spawner/src`;
`mods/ReferenceCreatureSpawner` contains its packaging metadata and quick reference.

## Delivered behavior

Persistence > Persistent Miniboss Corpses defaults on. Eligible unclaimed runtime
corpses are saved in their scene; an active servant's original source is protected
and uses the existing canonical-source persistence. Native simplified-body cleanup,
including the lower-level entry used by the corpse addon, is blocked while useful
soul portions remain. Exhaustion retains the existing one-time, loot-preserving
terminal-remains path. Turning the option off permits normal cleanup of inactive
corpses; it does not discard an active servant's source or erase saved entitlement.

Restored bodies are concealed while the native ragdoll settles. Initialization has
a bounded wait, followed by at most two seconds of active physics settling. A
native rig can be resumed when a hidden source returns. Unsupported rigs retain
their original body and loot and are revealed after the bounded wait; this does
not guarantee a correct pose for a model without a working native rig. Existing
addon settling takes precedence when its controller is present. Neither corpse
mod is a dependency. No ordinary-enemy world scan was added.

The roster remains 23 exact miniboss templates, with 21 portraits: seven have
clean scene-source evidence and/or prior live results, two have complete managed
runtime results, and 14 remain provisionally admitted. Broad player success is
recorded, but absent per-phase evidence is not labelled a pass. See
`MINIBOSS-SUPPORT-AUDIT.md` and `MINIBOSS-VALIDATION-RESULTS.md` for every GUID,
exclusion, and evidence distinction. Bosses remain harvest-only; trial golems,
fade-away Weavers, protected named actors, rooted Wyrdstump and Kingie remain out
of the actionable support/art queue. Wall-ghost identity and lifecycle remain deferred.

## Focused test order

Use a disposable baseline with no prior entitlement for the family under test.
Reload that untouched baseline between families. Enable S&S Diagnostics,
Persistent Servants, and Persistent Miniboss Corpses; provide two free summon
slots and sufficient Soul Vigor. Check the startup log says 3.7.2 and 0.2.8.
Keep Diagnostic Reanimation Test and Persist Reanimation Test Subject **off**.
Set Non-Hostile **off**. Freeze AI may stay on for photos/kills, but turn it off
and respawn on a fresh branch when checking movement and combat.

Use Actions > AuditCurrentTestSubject before death and after each lifecycle step;
after an untracked source reload, use AuditLoadedMinibosses. Saved tracked tests
also support AuditTrackedTestSubject. Retain the full session log.

Spawner 0.2.8 preserves returned saved non-diagnostic sources when spawning a
replacement. The released source is then audited with AuditLoadedMinibosses.
If a tracked source is still serving, replacement is refused until service ends;
its tracking stays intact. DespawnCurrent remains an explicit deletion action.

| Test subject | Setup and steps | Expected result / evidence needed |
| --- | --- | --- |
| Stronger Rootambusher - story wrapper | Miniboss Tests > Miniboss Test Subject; choose the story entry FIRST on an untouched baseline, then SpawnSelected. Test death, bind, active reload, service end and corpse reload. Afterwards spawn the clean entry. | Story source works independently; its original callback completes once and never repeats on servants. The later clean clone is rejected because it shares the same soul family. Repeat from another untouched baseline with clean first to check the reverse order. |
| Drowned Knight - male, then female | Separate baseline for each. First use Save Lifecycle Source off; Audit before Claim, immediately after Claim, while serving, and after service ends. On another branch kill normally before binding. If the source vanishes, repeat with Save Lifecycle Source on. | One source survives both paths and returns searchable after service. Any MINIBOSS_SOURCE_DISCARD line records source ID, activeSource, domainDrop and stack trace. Preserve the whole log and the exact action preceding disappearance. A vanished source remains a failure, even if Claim succeeded. |
| Herald of Fear, then The Beast's Bastard | Separate baseline for each; Force Hostile for Lifecycle Test on, diagnostic bypass off. SpawnSelected; confirm hostileToHero=True. Test Soul Rend damage, corpse binding, combat, and both reload phases. | Synthetic hostile actors pass normal eligibility, receive damage and perform service. Both use scion_of_the_depths.png but have separate entitlements. This establishes the hostile test path only; authentic encounter hostility still needs confirmation. |
| Forlorn Rootambusher (persistence control) | Save Lifecycle Source off. Kill without binding or harvesting. Save/load the untouched corpse, leave and return to its scene, travel out of cleanup range, and rest. Then bind and repeat the reload/service/corpse cycle. | S&S itself retains the original searchable body before the first soul transaction and preserves its inventory. No duplicate body or respawned reward. Record the initial source ID and compare after every step. |
| Cuanacht Elite Ogre, Eldritch Reaver, Change of Heart Fae, each non-trial Merlin golem | Existing 15-subject selector; use separate baselines. Fill only the missing lifecycle phases in the validation ledger. | Correct portrait, working attacks and movement, active reload, corpse reload/rebind, rejected second clone, all six portions and one terminal inventory outcome. Report each family separately. |
| Ordinary Beholder | Photo Subject > Beholder DPS; Force Hostile for Lifecycle Test on; SpawnSavedIconLifecycleTest. Diagnostic bypass off. | PERSISTENCE_TEST reports diagnosticBridge=False. Test normal bind, movement/combat, active reload and corpse reload. The existing ancient_beholder.png name does not mean Ancient Beholder boss support. |

For full lifecycle testing, carry the canonical source through all six portions.
Confirm one searchable terminal-remains outcome with the remaining original
inventory, no extra reward, no story replay, and no further soul extraction.
Reload those remains and verify the same result. The diagnostic 10x Soul Rend
damage option can speed killing, but record it and disable it for damage tuning.

## Corpse rendering and compatibility

Run the persistence control first with Persistent Corpses and KS Persistent
Corpses Addon absent. Repeat with both present. Start on level ground, then test a
slope with a large humanoid and a golem. Save/load the returned corpse and watch
for a brief concealment followed by a settled body. Loot and targeting must work
after reveal. Record persistent T-poses, floating bodies, endless invisibility,
or missing inventory with the subject name and log.

During another branch, disable Persistent Miniboss Corpses while a servant is
active: its source must survive service. Once inactive, native cleanup may resume.
Toggle during settling and pause/unpause during loading; renderer visibility must
recover. The corresponding formal checks are SAS-SMOKE-61 and SAS-SMOKE-62 in
`TEST-MATRIX.md`; they remain pending in-game.

## Art and reference work

Six exact NPC mappings now use existing reviewed art: Dark Priestess caster,
Poisoned Warrior two-handed, both Archivist templates, Bee Swarm, and Deranged
Battlemage (intentional generic caster). No generated PNG was altered, so the
approved dark backgrounds and existing small-icon rendering settings are retained.
After the September 8 cleanup, there are 243 unique template mappings using 95 of
110 PNGs, with no duplicate GUIDs or missing mapped files. The remaining 15 files and
their evidence gaps are listed in `ICON-REFERENCE-AUDIT-2026-09-06.md`.

Take new references with SpawnSelectedIconReference, Non-Hostile and Freeze AI on.
This action creates temporary photo actors and is unsuitable for persistence tests.
Keep one labelled front-three-quarter view and one side view showing weapons,
hands and silhouette. Run AuditCurrentTestSubject immediately before each shot
and preserve its NPC GUID; photo order alone cannot reliably establish a subtype.

Priority gaps are Skeleton Archer (currently shares melee art), exact Red Death
subtypes, Dark Priestess melee, and the Frostgrot/Marrowghast/Curlghast display-name
to template matches. Photograph the Ice Weaver's Champion in a clearly labelled
spawn if its current portrait still differs from the model. Existing photographs
remain usable family references; the screenshot index explicitly marks uncertain
subtype assignments. No new Wyrdstump, Kingie or wall-ghost art is requested.

Static spawn-spec counts measure authored usage, not actual encounter frequency.
Run AuditLoadedEnemyCounts once before combat in representative regions/dungeons
to decide which common enemies deserve the next dedicated icons.

## Local verification and remaining limits

The affected corpse, portrait, Soul Salvage, spawner and configuration recovery/
preservation contracts pass. Both built versions pass version consistency.
The S&S 3.6.9 archive was additionally checked against all 169 staged files
after the original build process handle became unavailable: every hash matches,
with the expected single package root and no source/tool payload. Its DLL SHA-256
is `6828D23C85EB8D99D112F4B9DD8A61524A5C0483C777D714DE5969D068D2ADF7`.

These checks establish source contracts, compilation and staging. They do not
establish live physics, new corpse persistence across rest/scene transitions,
or success for the unresolved enemies. Those checks remain pending above.
Native DiscardOnDeathBehaviour can discard a location after an asynchronous delay;
the new source-discard trace will determine whether this or another call path is
responsible for Drowned Knight source loss. No general discard suppression was
introduced: story/quest destruction must not be blocked without that evidence.
