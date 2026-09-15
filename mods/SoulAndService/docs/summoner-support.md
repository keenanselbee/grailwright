Summoner Support
================

Status: implemented in 3.8.0 and included in the 3.8.1 release package. Automated
verification is described below; the new behavior has not been tested in game.

The approved design charges two summon slots for a servant with an intrinsic
summoning ability. Its native children remain dependent on it and contribute
their actual hostile damage to its Soulforged progress. Children do not acquire
independent ranks, player summon slots, loot, or harvestable souls.


Reviewed Roster
---------------

The static review covered 219 combat styles, 322 distinct behavior references,
28 bundles, reusable source templates, and relevant death callbacks. This is a
combat-profile census, not proof of every arbitrary scene or skill-script spawn.
Every individual target must still satisfy the existing identity and lifecycle
protections in SoulSalvageRuntime.

| Parent | NPC template GUID | Children | Native cap / cooldown |
| --- | --- | --- | --- |
| Wolf Dryad | af1ac6847ab7db742bbf7a45f2e3b27c | Frost Wolves | 2 / 20 s |
| Gawain Dryad | 4449b06bc34b95c48a329caeb9e9ac2a | Cuanacht Frost Wolves | 2 / 20 s |
| Ice Weaver | 26cd6f9800dfba240b348211b862039a | Ice Weaver Wolves | 2 / 20 s |
| Banshee | 2295bffda1277d74fa5633143cce3d23 | Frost Wolf | 1 / 30 s |
| Skeleton Mage | b96fece76ca1ec345b6f2fc0695c3cce | Lesser skeletons | 3 / 15 s |
| Tidewraith | b0933c463c64c58409c7fdb8ca73706f | Floatlings | 3 / 20 s |
| Dark Priestess | 8c9f2039c1cdcb341b288e67631a8b1b | Undead Rangers | 2 / 20 s |
| Nivera | 8e0622644ed62f542856d76a0e49284a | Undead Rangers | 2 / 20 s |
| Fallow | 9c11e5fefd143df498ca8a630541b0e7 | Bear | 1 / 30 s |
| Ylvren | d7245fe80db33d54fa766b2dd36b27d7 | Bear | 1 / 30 s |
| Blood Abomination | 8a709501a390f4141baa2bc4dcfef4ab | Deathbound Guardians | 2 / 20 s |
| Archspire Blood Abomination | afe81c0ae17b3f2488f11872c71722cc | Deathbound Guardians | 2 / 20 s |

The caster profiles can depend on weapon mappings. Slot cost reflects the
verified intrinsic capability throughout service, not the current weapon,
cooldown, or number of living children. The two Blood Abominations already cost
two slots as minibosses; their total remains two, with one miniboss allowed.
Skeleton Mage and Tidewraith deserve the strongest sustained-combat testing.
Keep native caps, cooldowns, selection weights, and scaling initially.


Expansion Decisions
-------------------

These four reusable-source candidates required individual StoryOnDeath review.
Only the exact Torc source now has an exception. A callback flag alone never
authorizes bypassing that guard.

| Candidate | NPC GUID | Source location GUID | Review |
| --- | --- | --- | --- |
| Torc Fir Bolg | 7f2a43cfb3a24424386e9f5e4ec951de | 8e87873e072cc7f43a01cfeaba7b3546 | Exact scene-source exception implemented; 2 Rangers / 10 s |
| Melancholy | 18ee67ec541b3d44d89be36ad9ebeb6d | fc228df305f89e041bc9dcf8c1052086 | Deferred: event effects not proven safe; 1 wolf / 30 s |
| Prey of Father | bbab2956dc5bce4419e8aa3a1445e9d7 | 5c36a04f39e0d6b4fb38ca3b1bb23e83 | Deferred: encounter/progression coupling; 1 bear / 30 s |
| Echoing Ghost Dryad | 24bf880e26c0f4747bb3bdfb804ee3ce | 102c5194152a80e4ca0746dd9f08ed61 | Deferred: controller/counter coupling; 2 ghost dryads / 45 s |

The installed story archive gives these specific findings:

- Torc graph `14380a416bd3de04996ddcc682845ff4` is exactly
  `SFlagChange("Birthday:TorcDead", true)` followed by `SLeave`. The exception
  binds the exact original scene source, NPC template, and callback, retains
  the original death event, and suppresses the servant copy's callback.
  Eligibility, persistence, delayed source reconnection, and repeat-service
  paths use the same exact checks. All other typed protections still apply.
- Melancholy graph `ea50dacb3c32987449c2603a06a887ea` records
  `Melancholy:Dead` and includes event references. Harmlessness is not proven.
- Prey graph `a5c237ecd01417541a261dc7e52ce4ef` includes `POTF:dead`,
  once-only state, and progression references.
- Echoing Ghost graph `cffc3eb6cd06b7641ad4c1cc293d5ce0` includes golem/egg
  counters, controller references, and location interactability changes.
- Blood child NPC `58ac84ea5f44a154ebb486723693f8ed` carries graph
  `fee6b0bd3118a5e41a22a84b93a0f308`, which updates Deathbound Guardian/egg
  counters and a door controller. Isolate this callback on descendants of a
  player-owned Blood Abomination before any cleanup can kill them. Do not
  suppress the original encounter's children.

No reusable location source was found in the inspected location bundle for
CT Dryad `ae0781ca75e96d647b3daeed60c0d282`, Melancholy Sagremor
`0f53f2ab42ae9db4fa8358539d5abfb1`, or the five story Dark Priestess variants.
Sagremor's summon behavior also has zero selection weight. These are unresolved
source/behavior gaps; never substitute a sibling identity.

Fionola, Iona, Heledd, Royal Crypt Necromancer, Queen Bee, Bridei, and Ulloriaq
retain their protected source exclusions. Mistbearer encounter copies remain
excluded. Flesh Tree and Calm/Cold ghost dryads had no native summoning profile
justifying a surcharge.


Implementation Requirements
---------------------------

- Use one slot-cost rule across Claim, Raise, Raise All, ordinary spells,
  registry accounting, restoration, and UI. Raise All skips a two-slot body
  when only one slot remains and continues looking for an affordable body.
- Preserve existing overcapacity servants. Native registry LimitChanged and
  AddLocation can destroy old entries; never shrink physical storage below
  the existing body count, and gate admission separately by weighted capacity.
- Show two-slot cost before Claim/Raise. Report required and available slots
  on rejection, and report the one-miniboss restriction separately.
- Resolve descendants through INpcSummon.Owner to one active NpcHeroSummon.
  Bound ancestry traversal; faction membership alone proves no ownership.
- Use one OnDamageDealt listener for direct and descendant damage. Credit
  FinalAmount once, retaining Power gates, thresholds, rank cap, and hostility
  checks. No independent child ranks or extra inherited rank multipliers.
- End children on actual parent death, dismissal, sacrifice, or service expiry.
  Native CharacterLimitedLocations already cascades owner-discard cleanup,
  regardless of the behavior's killWhenOwnerDies flag. Reuse native ownership.
- Guard late initialization before visual callbacks. NpcAISummon.OnFullyInitialized
  precedes its deferred SummonSpawned event and is the early ownership hook.
- Distinguish domain unload from service end. Preserve native surviving owner
  relationships; snapshot descendants of reconstructed parents without saving
  dangling references into the native graph. Restore health, identity,
  ancestry, caps, and remaining cooldowns without granting fresh armies.
- Count children by their immediate native owner and exact summoned location
  template. Enforce the native behavior's configured cap against that count
  before selection and actual spawning, including after load/weapon changes.
  Do not depend on its transient _spawnedAllies list for restored children.
- Keep children dependent for target/follow/recall behavior and friendly
  projectile pass-through; do not turn them into extra NpcHeroSummon instances.
- Preserve native no-loot/no-corpse behavior and prevent callback replay.


Implementation And Verification
-------------------------------

SummonerRuntime owns the reviewed slot-cost roster, bounded ancestry resolution,
early Blood child callback isolation, and root-service cleanup. Claim, Raise,
Raise All, and registry accounting share weighted costs. Ordinary spell admission
rejects an already-full host and checks the exact newly created NPC's cost before
it can remain in service. Only the new summon is rejected; old servants survive.
Hover text includes two-slot requirements. Soulforged has one shared native
damage listener, renewed when the loaded hero changes.

SummonerPersistenceRuntime extends the existing host payload to version 5 while
reading versions 1-4. Its bounded descendant state records native template
identities, health fractions, ancestry, and remaining summoning cooldowns. Copy
children stay out of the native save graph alongside their reconstructed parent.
Restoration checks native or exact reviewed parent/child relationships before
spawning, preserves health, and enforces caps. Saves during partial recovery keep
current health and omit completed children that died. Invalid recovery restores
the source and refunds the trustworthy parent investment. The original source
identity and finite service ledger remain authoritative.

Children receive a native NpcAlly component pointing to their immediate summoner,
retaining NpcAISummon ownership and the separate NPC summon registry. They use
native follow/pathfinding behavior, share explicit Attack targets, and disengage
with Recall. They have no extra formation slot or separate command UI. Player
projectile pass-through follows the existing setting through native ancestry.

Local verification uses the documented Build-Mod command, the Soul Salvage,
Soulforged, Summon Command, and Miniboss Corpse contracts, and
`tools/Test-SummonerRuntimeExecutable.ps1`. The executable harness compiles the
actual new runtime sources with native-model doubles; it checks slot accounting,
ownership, callback isolation, cleanup, caps, cooldowns, and saved-state recovery.
It also compiles the current host codec directly from its production methods and
reads a version-4 fixture generated by the exact checkpoint writer (93a03c0).
That regression preserves invested Soul Vigor, ranks, and High Soul fields;
version-5 tests round-trip descendant state and reject malformed payloads.
These doubles do not replace engine, animation, navigation, or encounter testing.

Required in-game checks include all supported families (especially conditional
caster mappings), mixed capacity and overcapacity saves, child projectiles/DoT
and overkill attribution, death/dismissal/rest/sacrifice, reload/travel/weapon
changes, no loot or soul farming, and no original-event loss or copy-event replay.
Automated/source checks do not establish those in-game results.
