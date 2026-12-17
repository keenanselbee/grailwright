Keep Vanilla Summons implementation and persistence correction
==============================================================

The gameplay option shipped in 4.0.0, with the Soul Rend correction in 4.0.1.
The persistence correction is implemented for 4.0.2 on 2026-10-20. Native
in-game acceptance remains **Not run** in [TEST-MATRIX.md](TEST-MATRIX.md).
Release publication is separate from implementation and local verification.


Current persistence contract
----------------------------

Keep Vanilla Summons controls ordinary summon gameplay. The existing Persistent
Servants setting controls save/load continuity for ordinary summons and raised
servants independently. No additional setting or configuration reset is needed:
Persistent Servants already defaults to On and describes ordinary persistence.

| Keep Vanilla Summons | Persistent Servants | Ordinary summon behavior |
| --- | --- | --- |
| Off | On | Managed gameplay, native save/load continuity |
| On | On | Native gameplay, native save/load continuity |
| Off | Off | Managed gameplay, omitted from subsequent saves |
| On | Off | Native gameplay, omitted from subsequent saves |

Keep Vanilla Summons remains restart-latched. Persistent Servants applies to
existing and newly created ordinary summons on the next save; changing it does
not dismiss a live summon. Off then On before saving leaves native admission
intact. Loading an older save follows that save's contents; this cannot recover
summons already absent from a save.

Ordinary summons retain their native identity, current Health, equipment, owner
and spell-item references, Mana reservation, and any remaining native duration.
Persistence does not renew duration or resurrect dead, expired, sacrificed, or
dismissed summons. Ordinary rest and special-encounter dismissal retain native
behavior in vanilla mode. Raised reconstruction and source identity are unchanged.


Source and asset findings
-------------------------

All 26 item GUIDs in the authored `VanillaSummonTiers` roster directly reference
`Magic_Summon_Ally.prefab`, GUID `1ed1718ce1b64c747a329eb4269f529b`. Its streamed
root graph is `cdb080737183cb04a93f25a8bfa123f9`; the recursive three-graph closure
contains neither `NotSavedUnit` nor `MarkedNotSaved`. This is evidence for the
supported roster, not a promise about arbitrary third-party summon graphs.
The shared graph passes a null duration; any duration supplied by another native
producer remains native state. Local-only asset evidence and its reproduction
script are retained under
`.codex-temp/vanilla-summons-20261020/ordinary-save-graph-proof/`, relative to the
repository root. `receipt.json` records the item mapping, graph hashes, inspected
connections, reproduction command, and retention purpose.

Native `RuntimeLocationInitializer.ShouldBeSaved` is true. Ordinary
`NpcHeroSummon.OnInitialize` installs `GameplayUniqueLocation`, moving its root
to Gameplay and saving scene placement. Native serialization already preserves
owner references, Mana expenditure, and duration state. Restoration runs native
initialization of the restored model; no fresh summon is manufactured.
The reservation stat tweaks intentionally remain unsaved and are recreated once
by native initialization. No root or descendant flag needs clearing when
persistence is On.

`SaveSystem.PrepareModels` selects models before definitions and service
serialization. `GameplayMemory.OnBeforeSerialize` is too late to decide native
admission, but is the correct existing boundary for refreshing economic facts.
Items are separate model roots: excluding only a summon can leave equipment
with missing owners.


Implemented correction
----------------------

[OrdinarySummonSaveRuntime.cs](../src/OrdinarySummonSaveRuntime.cs) patches the
synchronous native `SaveSystem.Serialize` boundary. Each call captures its
persistence choice. On leaves native flags untouched. Off temporarily excludes
exact hero-owned, living ordinary roots in the domain being saved. A Harmony
finalizer restores their original flags on success or failure; nested calls
restore the previous scope. This does not change in-memory encounter stashes.

[TransientServantSaveRuntime.cs](../src/TransientServantSaveRuntime.cs) uses that
scope in its existing model-preparation postfix to exclude the ordinary root's
elements and still-owned equipment, including item elements and items prepared
before their owners. It resolves ownership for each item, so later equipment is
covered and legitimate transfers retain native admission. Item flags are never
permanently changed. Raised-copy provenance remains separate.

[SoulSalvageRuntime.cs](../src/SoulSalvageRuntime.cs) no longer sets lasting
ordinary exclusions during initialization. Legacy raised-record suppression
remains scoped to raised provenance. Before serializing GameplayMemory, active
ordinary investments are refreshed so payment made while persistence was Off
is retained when the player turns it On before saving. Existing paid/free
transition bookkeeping and original model IDs prevent duplicate charges or
invented unbinding rewards.

Eligibility retains enabled-feature and borrowed-hero guards. Pets, foreign
owners, discarded/dead summons, raised copies, and legacy raised provenance
remain outside the ordinary policy. Managed commands, upkeep, ranks,
Empowerment, Blood Magic scope, and the two capacity pools keep their existing
policies. Restored overflow follows native restoration rather than fresh-cast
eviction. No corpse-source payload, second snapshot store, or general save
framework was added.


Correction verification and limits
----------------------------------

Focused executable fixtures use production code with real Harmony and
native-shaped models. The 4.0.2 run passed 586 ordinary-save assertions plus
the existing raised-copy exclusion cases. They cover both gameplay choices and persistence choices,
next-save toggles, root and equipment admission, transfers, unchanged native
flags, excluded ownership categories, repeated saves, and exception/nested-scope
cleanup. A negative control checks that the former vanilla-mode bypass fails
ordinary Off exclusion. Economy coverage checks that enabling persistence after
payment neither loses the investment nor charges again on restoration.

Local verification passed: `Test-TransientServantSaveExecutable.ps1
-NativeSignatures`, its `-NegativeControl` run, vanilla scope/capacity/economy
checks, Soul Salvage and pet contracts, encounter coordinator/stash/state
fixtures, and the summoner runtime with historical/current raised codecs.
The 4.0.2 build, version consistency, Nexus metadata, and whitespace/link checks
also passed. The native signature probe reads metadata without executing game
code. Fixture tools live under `mods/SoulAndService/tools`; build and metadata
tools live under the repository's `tools` directory.

Native signatures and the supported spell graph are checked separately from
these doubles. No fixture substitutes for actual disk roundtrips. The release
smoke row requires quickload, cold restart, a second save/reload, Health,
equipment, one Mana reservation, native duration/rest/expiry, mode changes,
paid/free provenance, mixed hosts, and ordinary overflow. Its status remains
Not run until that in-game work is performed.

Runtime version, installed README, config help, and Nexus copy describe the
independent settings. The existing schema is retained because this restores the
already documented Persistent Servants contract without reinterpreting saved
values. Current implementation supersedes only the persistence behavior in the
released 4.0.1 history below.


Released 4.0.1 player contract
-----------------------------

`Core > Keep Vanilla Summons` defaults to Off. Enable it and restart the game
to retain ordinary spell summoning alongside the raised/claimed servant overhaul.
The effective value is captured once after configuration recovery. Changes and
imports during play notify the player that a restart is required. The additive
setting is included in typed config preservation without a schema reset.

| Surface | Ordinary summon with option On | Raised or claimed servant |
| --- | --- | --- |
| Creation | Native casting and Mana reservation; no Vigor charge | Existing eligibility and costs |
| Capacity | Native hero limit, ordinary-only replacement | Existing weighted servant capacity |
| AI and commands | Native following, targeting, movement | Commands, formations, Recall, Swarm |
| Progression | Native stats and learned-talent repairs | Necromantic Power, Soulforged, Empowerment |
| Rest and encounters | Native lifecycle | Managed host attrition and preservation |
| Save/load | Native save admission and remaining duration | Existing compact reconstruction |
| Presentation | Native collision, chatter, name, and effects | Configured servant presentation |
| Soul Rend | Native sacrifice; no added healing or rewards | Existing servant interactions |
| Blood Magic bridge | Declined by managed-servant APIs | Existing supported integration |

Separate capacity permits a larger combined army. Native talents can still count
both groups. Narrow repairs for learned native talents, allied ownership, quest
safety, and lifecycle cleanup remain active. Pets stay outside both management
categories; dependent creatures inherit their root's category without becoming
independent player capacity slots.

Released implementation boundaries
----------------------------------

[ServantScopeRuntime.cs](../src/ServantScopeRuntime.cs) centralizes management
identity. It uses exact transient-copy provenance during creation/restoration,
then live or persisted raised provenance. Species, rank, template, name, and
spell-item presence never decide the category. Lifecycle identity does not require
a fully initialized, living NPC. Control paths retain their own readiness checks.
Native ownership remains distinct so ally and quest safeguards continue to work.

AI, costs, commands, upkeep, progression, presentation, custom child persistence,
and encounter snapshots use managed scope. Ordinary initialization still visits
Soul Salvage's transition bookkeeping before skipping the overhaul. Native talent
repair enumerates owned summons independently of the managed formation host.

[VanillaSummonCapacityRuntime.cs](../src/VanillaSummonCapacityRuntime.cs) keeps
ordinary logical capacity separate from the native registry's physical storage.
It preserves native per-item admission, normal Mana reservation and destruction,
and native replacement ordering while preventing ordinary replacement from
removing raised servants. Existing ordinary overflow survives reconstruction;
new ordinary casts wait until the count is no greater than the native limit.
An actual later native limit decrease can dismiss ordinary summons. Managed
capacity still uses existing weighted admission. Storage growth never edits the
hero's summon-limit stat. Capacity safety follows the restart-latched choice even
if the live master feature switch is disabled.

Soul Rend filters selection and execution, including stale integration targets.
Native ordinary sacrifice marks the cast handled so the completion fallback
cannot harvest a nearby corpse as a second result. Since 4.0.1, this detection is
limited to synchronous native cast execution; unrelated expiry or death during
charging cannot suppress the intended action. Completion and exception cleanup
close that execution window before the next cast. Blood Magic's existing public
API signatures remain unchanged; managed-servant queries and actions decline
ordinary summons in this mode.

Released existing-save transitions
----------------------------------

The exact native restore callback distinguishes loading from a fresh purchase.
Existing ordinary summons are adopted without retroactive Vigor charges or an
automatic refund. Paid investment/rank facts remain dormant in vanilla mode;
normal identity disposal still clears them. Native save flags are left alone.

A durable `ordinary_native_created` fact prevents free adoption from creating a
base unbinding reward. Separately purchased Empowerment and earned ranks retain
their normal earned rewards. Encounter restoration preserves and validates the
original model IDs, so this fact survives temporary removal without migration.
Old rank/Empowerment effects do not change maximum Health; their saved maximum
Health value is a rank-progress baseline, not a stat modifier to convert.

Released verification and limits
--------------------------------

Production-scope, capacity, and economy executable fixtures cover both settings,
exact early provenance, ordinary-only replacement, restored overflow, native
limit changes, pets, disabled-feature capacity safety, dormant investment, and
free-adoption rewards. Capacity fixtures also validate patched native signatures
and reflected fields against the installed assembly without executing game code.
Existing encounter/state/stash, transient-save, dependent-summoner, command,
chatter, naming, hostility, Soul Salvage, Soulforged, and config checks cover the
integration surfaces. These fixtures use native-shaped doubles where needed;
they do not prove actual Harmony execution, spell graphs, or save-graph behavior.

The focused native checks are `SAS-SMOKE-VANILLA-01` through
`SAS-SMOKE-VANILLA-03` in the test matrix. They cover mixed capacity, cold save/load
and mode changes, native talent results, Soul Rend, Blood Magic, and the restart
notice. Do not mark them passed from compilation or fixture results.

Read-only decompilation of the installed `TG.Main.dll` confirmed current native
registry, initialization, per-item admission, and aggregate count behavior.
Assembly SHA-256:
`57E9FBE5659B25539FDCF1A734F0C5CDE277FEDF36EEA6FEACB237855C69EE2A`.

Local-only research is at
`.codex-temp/decompiled/TG.Main-steam-25629220/Awaken/TG/Main/`, relative to the
repository root. Relevant classes are `CharacterLimitedLocations`,
`NpcHeroSummon`, `SkillHeroSummonsLimit`, and `MagicUtils`. Persistence planning
also inspected `MVC/Model`, `MVC/Elements/Element`, `SaveSystem`,
`GameplayUniqueLocation`, `RuntimeLocationInitializer`, and `NotSavedUnit`.
Research is not a production dependency; no decompiled source is copied into
implementation. These static findings do not establish actual spell-graph
admission or a successful native save/load roundtrip.
