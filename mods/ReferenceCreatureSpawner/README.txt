Reference Creature Spawner 0.2.8
================================

Local diagnostic utility for controlled enemy and persistence testing.

Usage
-----

1. Load a disposable save and stand on open, level ground.
2. Open FoA Mod Manager and select Reference Creature Spawner.
3. Choose a focused subject under Miniboss Tests > Miniboss Test Subject.
4. Set Actions > Action to SpawnSelected.
5. Aim at the creature to see its readable reference name.
6. Select DespawnCurrent when the loaded test is complete.

Use AuditCurrentTestSubject after spawning, after death, and after each Soul Rend
step. Its REFERENCE_TEST line records the exact NPC template/type, hostility,
living/corpse/dummy state, save state, attachment, story callback, and domain.

To inspect authentic enemies already loaded by the game, set Actions > Action to
AuditLoadedMinibosses. The BepInEx log receives one MINIBOSS_AUDIT line per
loaded miniboss plus a scene summary. Run it before and after killing an encounter
to capture its real initializer, save state, attachment type, corpse state, and
typed protections.

To collect actual loaded enemy counts for icon prioritization, set Actions > Action
to AuditLoadedEnemyCounts. The log receives one ENEMY_CENSUS line per NPC template,
including living, corpse, dummy, hostile, saved, and unsaved counts, plus a scene
summary. Trigger it once in each representative region or dungeon before combat;
these runtime observations complement the static template and spawn-spec census.

Ordinary spawned references are marked unsaved. By default they use the hero
summon faction, leave combat, disable perception and AI updates, and are discarded
on scene changes or plugin shutdown. Keep NonHostile and FreezeAI enabled, and use
this diagnostic tool only in a disposable save.

Icon-reference photographs
--------------------------

Icon References > Photo Subject is separate from the miniboss validation roster.
It contains ordinary creatures and equipment-driven roles that still need accurate
raised-servant icon reference photographs. Choose a subject and set Actions > Action
to SpawnSelectedIconReference. These actors are always temporary photo references:
the diagnostic reanimation and persistence toggles are ignored for this action.

Keep Non-Hostile, Freeze AI, and Show Name Interaction enabled. Take one clear
front-three-quarter full-body image with the head, hands, weapon, and shield visible.
Use RotateLeft45Degrees or RotateRight45Degrees when a second angle is needed, then
use DespawnCurrent before selecting the next subject. The current photo roster is:

- Beholder DPS, Bullrat, and Snail
- Slugholder DPS, Mage, and Roller
- Foredweller Warrior
- Skeleton Archer, Two-Handed, and Elite
- Red Death Two-Handed, Frantic, and Shield
- Dark Priestess Caster and Melee
- Poisoned Warrior One-Handed and Two-Handed
- Demented Miner, Outcast Archer, Outlaw Spear and Shield, Deranged Battlemage,
  and Disgraced Knight

Diagnostic reanimation test
---------------------------

For current production-path tests leave Diagnostic Reanimation Test OFF.
Force Hostile for Lifecycle Test is a separate option: it makes the chosen test
actor hostile without granting any S&S eligibility bypass. It overrides
Non-Hostile for miniboss/saved-lifecycle tests, never ordinary photographs.
Treat success as a synthetic hostile-source result, not proof of the encounter's
native hostility. Herald of Fear and The Beast's Bastard need this distinction.

Save Lifecycle Source saves the selected miniboss actor without the bypass.
Leave it OFF when checking whether S&S retains a fresh runtime corpse itself;
turn it ON for a controlled saved-source comparison. The new
SpawnSavedIconLifecycleTest action does the same for the Photo Subject, allowing
ordinary Beholder persistence tests. Enable Force Hostile for Lifecycle Test,
disable Diagnostic Reanimation Test, and use this action on a disposable save.
AuditTrackedTestSubject reports diagnosticBridge=False for these saved actors.
Ordinary SpawnSelectedIconReference remains photo-only and unsaved.

Version 0.2.7 uses schema 6 because the photo selector removes Barnaclator,
Kingie, and Ghost in Painting and defaults to Beholder DPS. Old config is backed
up; compatible durable customizations use typed recovery. One-shot actions and
saved-subject tracking are not imported. Start a fresh disposable baseline after
updating; an old tracked actor is not deleted by the config reset.

Enable Safety > Diagnostic Reanimation Test before spawning to expose that one
spawned location to Soul and Service's narrow diagnostic bridge. The utility
forces a known enemy faction so even normally neutral trial subjects are hostile,
while Freeze AI can keep them motionless for a controlled kill. Without the
persistence option, the resulting
servant and source are unsaved, cannot persist across a scene change or reload,
and never broaden authentic miniboss eligibility. End or dismiss the servant
before replacing or despawning its hidden source.

Persistent reanimation test
---------------------------

Enable both Diagnostic Reanimation Test and Persist Reanimation Test Subject
before spawning. The subject receives a saved model identity, and Soul and
Service treats it as diagnostic only for the controlled source and allowlist
bypass. With Persistent Servants enabled, the raised servant then uses the normal
surrogate snapshot and restoration path. The tracked identity survives reloads.

Use Actions > AuditTrackedTestSubject before killing, after the corpse forms,
after save/reload, while its servant is active, after another save/reload, and
after service ends. Each action writes one PERSISTENCE_TEST line containing the
tracked ID, loaded and saved state, living/corpse/dummy state, interactability,
and domain. DespawnCurrent removes the loaded tracked subject and clears its
tracking. If tracking is stale and the subject is not loaded, use
ForgetMissingPersistentSubject to clear only the diagnostic ID and template;
the action refuses while the subject is loaded and never discards a game model.
Persistent subjects are never discarded merely because a scene changes or the
plugin shuts down.

Stretch miniboss cohort
------------------------

The selector now contains only the unresolved Soul and Service 3.6.5 stretch
cohort: three reviewed story-bearing encounters, Rootambusher variants, Tibby,
four non-trial Merlin golems, male and female Drowned Knights, Herald of Fear,
and The Beast's Bastard. The two Stronger Rootambusher entries deliberately test
its clean and story-bearing LocationTemplates separately.

Each selector stores both the reviewed LocationTemplate GUID and its expected
NPC-template GUID. SpawnSelected refuses the test if that relationship no longer
matches the loaded game data, so a stale or incorrect location wrapper cannot
produce a misleading support result.

Begin each family from a fresh copy of the same disposable baseline save. The
entitlement is deliberately permanent, so an earlier family test must not leak
into the next one. Test the clean and story-bearing Stronger Rootambusher entries
on separate baseline branches; within one branch, the first is supposed to make
the other ineligible.

For production-path testing, disable both Diagnostic Reanimation Test and
Persist Reanimation Test Subject, disable Non-Hostile, leave Freeze AI enabled,
and spawn the selected subject. Soul and Service must recognize the ordinary
unsaved runtime enemy without using the diagnostic bridge. Once it is first
bound or drained, that exact source becomes the family's persistent canonical
soul. Later clones of the same NPC template must remain ineligible, preventing
repeatable encounter spawners from becoming unlimited Soul Vigor or servant
sources.

Use Audit Current Test Subject before killing and after the corpse forms. Claim
or bind the first corpse, save/reload while it serves, end service, save/reload
the restored corpse, and rebind it. Use SpawnSelected again after the first
source is serving or restored to create a second same-family clone; the spawner
releases the saved canonical source without discarding it, then Soul and Service
must reject the new clone.
Continue the canonical source through all six portions and confirm the final
loot-preserving remains. After reload, use Audit Loaded Minibosses because these
non-diagnostic sources are intentionally outside the spawner's private tracker.

The diagnostic toggles remain useful for inspecting a problematic model, but
they are not evidence of authentic eligibility. True bosses remain harvest-only.
Trial golems, fade-away Weavers, and all other protected named encounters remain
excluded.

The source code is intentionally retained only under the repository's
.codex-temp directory and is not part of the staged package.
