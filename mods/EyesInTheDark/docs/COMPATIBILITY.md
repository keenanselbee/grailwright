# Compatibility and release hardening

This document owns the current save, summon, guard and borrowed-character
compatibility rules. [TEST-MATRIX.md](TEST-MATRIX.md) owns candidate versions,
release gates and in-game results. The completed implementation audit is
retained in [COMPATIBILITY-HARDENING-GOAL.md](COMPATIBILITY-HARDENING-GOAL.md).

## Save ownership

Native `Model.PrepareForSaving` admits Item models independently from their
owner Location. Marking a hunter Location unsaved alone does not exclude its
equipment. EITD now records exact actor provenance in a weak registry before
initialization, and its final save postfix excludes only Items and nested Item
elements whose current owner resolves to one of those still-unsaved Locations.
It never reverses another save rejection. Player transfers and unrelated
unsaved actors retain their ordinary save policy. The SAS and EITD filters
coexist without sharing a registry or requiring either plugin.

Native `SummonAllyBehaviour.InitializeAlly` supplies the actual owner Location.
EITD marks its descendants before native initialization and remembers weak
child references. Forced encounter cleanup visits descendants before parents,
continues after individual discard failures, and reports the first failure once
after traversal, without wrapping it again for every ancestor.
Normal death retains native corpse/loot behaviour and save protection. Dawn
retains living fights, companions and descendants in tracked departure rather
than discarding them immediately. Safe departure tests every living owned actor
for combat, distance and camera visibility; missing evidence retains ownership.
The encounter lane remains occupied until survivors resolve. Normal corpses and
transferred loot retain native behavior; loading/scene/disable cleanup still
releases living transient actors.
Existing broken saves are not repaired or claimed safe by this change.

## Summons and passive stalkers

The optional version-1 `EyesInTheDarkEncounterApi.IsPassiveStalker(object)`
query identifies only EITD's current passive actor while the feature is active.
SAS caches this query per installed provider instance; absent, unsupported or
throwing providers use ordinary native targeting. It does not scan assemblies
on each AI update. Its exact native `WantToFight(NpcElement, NpcElement)`
postfix prevents autonomous aggression by serving roots and their descendants.
An explicit Attack order remains valid for that root and target.

EITD accepts player-owned summon damage through the native owner chain,
bounded to 16 links; faction membership is insufficient. Direct and summon
damage share the existing combat window cap. An incoming owned hit can provoke
the stalker once. Kill handling uses the existing relief/threat route, while
formal lead-hunter death remains independently observed regardless of killer.
Hunters and hostile stalkers retain valid targets that are player-owned summons
or assisting guards instead of repeatedly switching back to the Hero.

## Guards and roster

Guard searches use the native nearby-NPC grid with the existing 24-metre
Hero-to-guard and guard-to-hunter limits and four-guard cap. Assistance first
tries normal native combat, then an exact `CharacterAntagonism` marker marked
unsaved before attachment. Failed engagement rolls back its marker; encounter
reset removes only markers EITD created. This grants no faction-wide hostility.

Unique/story-death actors, presences, shops, dialogue actors and structural
death-protection attachments are excluded at the live actor and source level.
Name exclusions remain an additional filter. Quest-adjacent native acceptance
is still required because source metadata is not a proof of every scene script.

The official catalog now contains 49 profiles (one universal and 48 regional).
Barnaclator is excluded because native behaviour restores `NoMove` after
interruption. No stationary-hunter subsystem replaces it.

Static inspection of the installed Mono 1.25 assets followed all 49 catalog
Locations to NPC templates, 33 distinct fighting styles, and all 92 base/weapon/custom
combat-behaviour references; every reference resolved. The inspected
`SummonAllyBehaviour` belongs to Tidewraith's custom behaviour
`c6c28845172b7af43bd881bd88b00281`: maximum three allies,
`killWhenOwnerDies=true`, child template `560b1076391307948b338acf33d85a1a`
(`Spec_SoS_EnemyMonster_T4_Floatling_WithSpawnAnimation`). Ambient templates are
a subset of those reviewed official templates.
Slugholder Mage, Bonemask Mage and Wyrdspirit had no such behaviour in these
referenced sets. This reviews serialized configuration, not actual navigation,
spell execution or corpse cleanup; Tidewraith children require native testing.

## Borrowed characters

EITD uses the same compiled shared borrowed-Hero detector as SAS and Steel and
Bone. Entry invalidates gameplay state before releasing encounters, rest
restrictions, clock overrides, meter, boundary and visuals. Failure to release
one component does not skip the others. The active-time clock and activity
callbacks are suspended. Exit resamples normal state with load grace and no
elapsed-time catch-up. Configuration is not rewritten; normal Sarras exploration
continues to use Eyes. Test all three Afterimages, death/retry and same-Hero exit.

## Combined mod boundaries

Eyes gates only new automatic `BaseLocationSpawner.CanSpawnWyrdSpawns`
admission while its enabled director owns an initialized, supported outdoor
night. Native false results remain false; unavailable ownership or callback
failure retains the native answer. Ordinary respawns, existing actors and the
soul-progression `HeroWyrdStalker` are outside this wave hook. Its independent
Wyrdknight return feature replaces only active spawn admission's defeated-state
read after a per-save weather-time cooldown; it preserves the native saved death
flag, soul unlock, templates, loot, and death story. A native GameplayMemory string
fact stores the last defeat, including native defeats while returns are disabled.
No new serialized type is added. The active creature and Eyes encounters share
admission exclusivity; passive native watchers and corpses are not adopted.
Disabling Eyes permits
future native waves; it does not recreate a nightfall event already handled.
The pacing and handoff boundaries are recorded in
[ENCOUNTER-IMPROVEMENT-GOAL.md](ENCOUNTER-IMPROVEMENT-GOAL.md).

| Companion | Boundary and required check |
| --- | --- |
| Soul and Service 3.8.8 | Passive targeting, explicit Attack, root/descendant tanking, independent save filters. EITD transient actors remain ineligible as persistent servant sources. |
| Blood Magic Expansion 3.2.9 | Corpse drain and SAS harvest use the existing committed-once ritual report. Repeat/failed rituals and executed-servant remains must not double count. |
| Steel and Bone 4.5.3 | Owns its damage/balance changes. EITD adds no damage multiplier; combined kills and borrowed-character suspension need testing. |
| Glorious UI 1.7.6 and GFT 2.7.0 | EITD owns one meter; Glorious supplies optional placement. Verify summon-row restoration, HUD rebuilds and notification ownership with either plugin absent or disabled. |
| Enemy Respawn Control 2.2.2 | Its world-time respawn intervals can elapse at different real-time rates as Eyes changes night duration. Ordinary respawns remain native; only new automatic Wyrdspawn night admission is gated. Test both spawn paths and temporary encounter cleanup together. |
| Corpse retention settings/mods | Retained EITD corpses keep exact save exclusion while looted items save normally. Verify rituals and reloads without assuming a corpse is a persistent summon source. |
| Wyrd Hunt / KS Wyrd Hunt Addon / Custom Timescale | Retain the existing incompatible-director/clock boundary; do not combine for ordinary acceptance. |

## Verification limits

The executable encounter fixture uses actual EITD/SAS source and real Harmony
with explicit native doubles. Model and source contracts cover existing threat,
clock, presets and presentation rules. Successful builds prove linkage to the
installed game assemblies. None of these demonstrate actual save round trips,
pathfinding, quest completion or subjective night pacing. Those results belong
in the native matrix, never inferred from fixtures or compilation.
