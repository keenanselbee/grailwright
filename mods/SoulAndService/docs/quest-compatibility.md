# Reviewed quest compatibility

Implemented in Soul and Service 3.8.2, extending the
[Restoring Order fix](restoring-order-compatibility.md). Source compilation and
executable tests do not establish in-game results. The release smoke rows
SAS-SMOKE-75 through 78 in [TEST-MATRIX.md](TEST-MATRIX.md) remain Not run.

The original quest enemy keeps its identity, native death events, spawner
bookkeeping, and cleanup. The separate S&S replacement retains its creature
template and service behavior but does not inherit reviewed encounter cleanup
or count as a remaining quest enemy. Eligibility is unchanged.

## Forge Extinguished

Quest `e213a2b13b11a07479d54a3da3ef8eaf`, objective
`0fd450c0-8afe-4640-b380-8651fbb7c81e`, counts live locations matching
`Ulfr:ForgeTarget` or Ice Weaver location template
`01320bdc662e90b48b2afc80807c6126`. Template matching also catches servants
brought from outside the dungeon; tag removal alone is insufficient.

RestoringOrderRuntime filters AddLocation for the exact reviewed tracker shape.
Before World.Add finishes, a try/finally creation scope establishes ownership
of only the new replacement object. Once registered, observed S&S servants
provide ownership and provenance. Ordinary enemies, foreign summons, and other
quest/objective shapes are not excluded by this filter.

Ice Weaver replacements are observed even when their reusable template lacks
the scene-only tag. After main-scene stories and initialization, existing cached
copies are removed through native RemoveLocation. Zero-count recovery checks
both selectors, ignores only proven owned copies, and conservatively counts
unknown living components. Native completion remains authoritative. The Forge
initialization story independently checks the original scene tag; it is not
modified or replaced by an unconditional quest-completion call.

## Reviewed encounter cleanup

| Instance tag removed from replacements | Native encounter behavior retained on originals |
| --- | --- |
| `Vidar:AmbushTeam` | The HideAmbushersAndVidar story branch discards tagged locations. |
| `seacoastMansion:bandit` | The Alisa/Duncan disableThem branch discards tagged locations. The original bandit spawner retains its all-killed story. |
| `Wither:Summons` | Wither's death kills the tagged original skeletons. |

Tags are removed before replacement World.Add and when observing/restoring
accepted servants. A throttled ownership-checked update maintains isolation.
Shared prefab tags and original source locations remain intact. No global
Location.Discard, SNpcKill, or spawner-cleanup exemption is introduced.

Wither's IndependentSummon skeletons use ordinary GroupLocationSpawner paths,
not native NpcAISummon ownership. Their name alone does not make existing
native-summon exclusions sufficient. This fix applies only if the existing
Claim/reanimation safety checks admit a source; it grants no eligibility
exception. Actual eligibility, persistence, and encounter timing still require
the dedicated in-game check. Genuine owned descendants continue to end with
their summoner under SummonerRuntime.

Stronghold bandits remain unchanged. Their friendliness, scene overrides, and
replacement tags did not establish a currently affected servant. Named,
presence, dialogue, guard, unique, and scripted-death protections remain intact.

## Tower gift-objective kill attribution

Quest `3497cc087a79de74691247bc5ae58797` has two KillTrackers:

| Objective | GUID | Native result when its NPC is killed |
| --- | --- | --- |
| GiftBTW | `c4375b7f-317b-4330-a164-40d9f8da80d7` | Fail the active gift objective for Brunor the Wise. |
| GiftBTB | `fe79e1e8-3291-431e-b4c3-e39fb659c699` | Fail the active gift objective for Brunor the Bold. |

QuestKillCreditRuntime uses HealthElement.OnDeathEvents, after native lethal
damage/prevention handling. For a living, verified owned descendant, it snapshots
the two reviewed active quest trackers and calls their native kill handler.
Victim/weapon filtering and failure semantics remain native. Direct
NpcHeroSummon attackers are skipped because native code already reports them.
Ordinary damage, rank-credit updates, and nonlethal duels do not use this hook.

No global OnHeroSummonKill event is rebroadcast: achievement and visual-script
consumers remain outside this patch. Native objective-state guards prevent
subsequent credit after failure. Missing handler APIs stop installation with
the plugin's normal error reporting; a runtime handler exception disables this
bridge with a warning while allowing native death processing to continue.

## Inspection and verification

The corrected shipped quest census is 267 roots, five location trackers, two
KillTrackers, and 15 AliveNPCTrackers. This corrects the earlier incomplete
1/7 kill/alive totals. Wither, Forge initialization, and seacoast story graphs
were fully decoded; Vidar's cleanup branch was decoded sequentially. Scene
spawners and reusable NPC/location attachments were inspected directly.

Run `tools/Test-RestoringOrderExecutable.ps1` from this mod directory for the
actual-source regressions with native test doubles and integration checks.
Run the mod build against installed assemblies separately. Test doubles cannot
verify Unity scene ordering, every saved-instance variant, or gameplay results.

See [borrowed-hero compatibility and status balance](../../../docs/borrowed-hero-and-status-balance.md) for temporary preset-character encounters and their validation boundaries.
