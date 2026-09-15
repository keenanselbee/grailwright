# Miniboss Reanimation Support Audit

This audit classifies every shipped `NpcType.MiniBoss` template against Soul and
Service's source-preserving reanimation contract. It distinguishes a reusable
NPC template from an encounter instance that is actually safe to bind.

The classification incorporates the completed September 5, 2026 diagnostic
spawn, death, reanimation, service, and save/reload tests, plus the reconciled
player reports and current-log observations recorded below. Those reports do
not replace the strict per-phase evidence ledger.

The census was produced from the installed game's `templates.npc`,
`templates.locations`, and addressable scene bundles. The inspected
`TG.Main.dll` SHA-256 is
`749AABBFBEC121BB69BDA0AE226223154406D2C990DF3312AD12365D513FA982`.

## Safety contract

A miniboss instance is bindable only when all of these remain true at runtime:

- its exact `NpcTemplate` GUID is allowlisted;
- its NPC type is `MiniBoss` and it is not a summon;
- the dead body is hostile and has a `Corpse` plus `NpcDummy`;
- its `NpcAttachment` is `RepetitiveNpcAttachment` and matches the template;
- it has no presence, dialogue, shop, temporary-death, kill-prevention,
  kill-on-spawn, ally, unique, guard, or defender protection;
- it has no story-on-death callback unless its exact family has been reviewed for
  callback isolation; an approved original callback completes once and is
  suppressed on every servant copy;
- it is a scene-authored source, a previously promoted authored source, or one
  of the exact managed runtime families that Soul and Service can promote into
  saved Gameplay ownership;
- one canonical durable `LocationTemplate` can recreate it and restore its
  original source and inventory.

Runtime, repeatable, and reviewed story-bearing stretch families also use a
persistent one-source entitlement. The first successful bind or high-soul drain
records that exact source ID as the family's sole canonical soul for the current
playthrough. Failed transactions roll the reservation back; later clones remain
ineligible even after the canonical source reaches terminal remains.

Consequently, adding a GUID to the allowlist cannot override a protected
instance. That is useful: reusable families can be admitted broadly while the
per-instance gate continues protecting quest variants.

## Definitive classification

### Ready under the current lifecycle architecture

These have at least one serialized, direct scene placement using a clean
`RepetitiveNpcAttachment`, with no actor/story protection. The first five are
ordinary hostile, lootable candidates. Cairnguard is stored in a Bosses asset
directory but is typed as `MiniBoss` at runtime, so admitting it does not broaden
the rule to `NpcType.Boss` enemies. Weak Reefback's full diagnostic lifecycle
also completed successfully, including the correct portrait.

| Template | GUID | Current allowlist | Decision |
|---|---|---:|---|
| Forlorn Ogre | `8ae71a8c2d8cd094489cd0f3bef79b43` | Yes | Retain; clean scene placements found. |
| Sleepwalker | `9f14199b71fc33847babc9df3ac610fd` | Yes | Retain; three clean scene placements found. |
| Archspire Blood Abomination | `afe81c0ae17b3f2488f11872c71722cc` | Yes | Added; clean scene placement found. |
| Ice Weaver's Champion | `3c9102f4f0e54434eb8be984bf10bf02` | Yes | Added; clean scene placement found. |
| Lost in Luminal Wight | `148d1f3c9ae0dbe43849753a144a0ccf` | Yes | Added; clean scene placement found. |
| Cairnguard | `c58abbec6fa7f294f92084481a6b3988` | Yes | Added; its runtime type is MiniBoss and three clean placements were found. |
| Weak Reefback Flesh Tree boss | `7610c7b2cb3e90d4f951c62e7d640b16` | Yes | Added after its diagnostic corpse, Claim, servant, portrait, persistence, and restored-corpse lifecycle all succeeded. |

### Verified managed runtime sources

These two templates have complete runtime corpses and exact reusable location
templates. Soul and Service promotes the individual unsaved corpse into saved
Gameplay ownership before hiding it, preserving the six-service source lifecycle
without using the diagnostic eligibility bridge. Both completed Claim, correct
portrait, active-servant reload, restored-corpse reload, rebinding, six-portion
depletion, and terminal remains testing.

| Template | GUID | Current allowlist | Decision |
|---|---|---:|---|
| Blood Abomination | `8a709501a390f4141baa2bc4dcfef4ab` | Yes | Verified; its original native death callback completes once and every servant copy has that callback removed. |
| Rootambusher | `86fe83f56653eb44497ebc6526f8e93e` | Yes | Verified through the complete managed-source lifecycle. |

### Soul and Service 3.6.5 stretch cohort

All 14 families have provisional production-path support. Tibby is re-enabled
for testing in 3.8.5 alongside the shared transient-item save fix. Its reported
crash is not yet reproduced or confirmed repaired. The first three
admit their exact reviewed original story callback while stripping it from every
servant copy. All 14 use the one-source entitlement, so cooldown, group, hide,
and manual spawners cannot create unlimited high-soul pools or servants. Each
remains subject to all ordinary typed safety checks and will be removed if its
controlled lifecycle test fails.

| Template | GUID | Source risk controlled by entitlement | Test status |
|---|---|---|---|
| Cuanacht Elite Ogre | `ac9330736104895449a94ed80309fc45` | Direct placement has story-on-death. | Not run |
| Horns of the South Eldritch Reaver | `700f1027ba90b464581e5b49f3208e2d` | Lancelot-crypt placement has story-on-death. | Not run |
| Change of Heart Fae Monster | `9220824b875fcec438769c4c0d58e77c` | Quest-dungeon placement has story-on-death. | Not run |
| Forlorn Rootambusher | `12ef9ba53b049af499d0b743a9141e07` | Group-spawned encounter. | Not run |
| Stronger Rootambusher | `61f291a7f98df8d46816af23bad76acb` | Hide/ambush source with clean and story-bearing LocationSpecs. | Not run |
| Tibby | `53043da3f5163ac44ac2b2283ceabeb9` | Re-enabled for testing in 3.8.5; reported reload crash remains unverified. | Not run |
| Merlin Fire Golem | `81599521c97a7f84592b338f743cb49d` | Repeatable 3600-second encounter spawner. | Not run |
| Merlin Ice Golem | `4ac50927d38ade84eb1c1d7acc2ee1f0` | Repeatable 3600-second encounter spawner. | Not run |
| Merlin Lightning Golem | `22def49c0a7df6f4cb29835d3cd8dafc` | Repeatable 3600-second encounter spawner. | Not run |
| Merlin Poison Golem | `f8ac21b096f2fc94f82b337ccf04acfb` | Repeatable 3600-second encounter spawner. | Not run |
| Male Drowned Knight miniboss | `047c5028d57a6244e8b65ef839c90961` | Scaling Proving Grounds spawners with completion stories and cooldowns. | Not run |
| Female Drowned Knight miniboss | `a2ab5d1f3714248488c82c2601be4485` | Scaling Proving Grounds spawner with completion story and cooldown. | Not run |
| Herald of Fear | `3756f86fde1e5e6468b09ac83dc509a4` | Scaling manual 7200-second spawner. | Not run |
| The Beast's Bastard | `dde7bff2db17cab46b07ef1e2e35683f` | Scaling manual 7200-second spawner. | Not run |

### Reconciled session evidence

The current 23-template reanimatable roster contains nine established
families and 14 provisional stretch families. Tibby is re-enabled under the
normal Claim, reanimation, and reconstruction guards. Its original source
recovery and one-source entitlement remain intact. In particular, the
rooted Wyrdstump and every Trial family remain outside this roster and retain
their existing exclusions; no report below broadens the source-safe contract.

The per-selector `Not run` statuses in the stretch table are strict
phase-by-phase evidence statuses, not claims that the player did not test a
selector. The player reports that the other tested minibosses worked, with the
following qualified exceptions and confirmations:

| Scope | Reconciled result | Current-log support and disposition |
|---|---|---|
| Blood Abomination and ordinary Rootambusher | Previously reported full lifecycle pass. | Retain as established managed-runtime families; this confirms, rather than expands, their existing classification. |
| Stronger Rootambusher story wrapper | Rejected after the clean wrapper had worked. | The log shows the clean wrapper reserved the shared template's canonical soul and the story wrapper was rejected because another corpse already owned it. Treat as expected same-family duplicate protection, not a story-wrapper safety failure; retest it first on an untouched branch. |
| Male and female Drowned Knight minibosses | Claim worked, but no usable corpse remained. | Both Claims and promotions are logged, followed by canonical-corpse-unavailable warnings on service end; a Drowned Knight was also logged as discarded. This supports a source-retention issue but does not yet locate the discard point, so both remain provisional pending a controlled trace. |
| Herald of Fear and The Beast's Bastard | Corpses were reported, but Soul Rend could neither hit nor reanimate them. | Both test spawns were logged with `hostileToHero=False`, and Soul Rend explicitly rejects non-hostile living enemies. This qualifies the failure as a native non-hostile setup result, not yet a hostile production-path failure; keep both provisional pending that retest. |

### Permanent lifecycle exclusions

These are excluded regardless of diagnostic allowlist bypass. Their death path
does not preserve the one canonical corpse required for reversible service.

| Template | GUID | Live result |
|---|---|---|
| Foredweller Weaver | `65d1cb395b9dfef45861bc23bbcc6ccb` | Death faded to black and left no corpse. Removed from the allowlist. |
| Foredweller Weaver Mage | `1bf99bc722b8c9a41abf0f0fd5aa7fb6` | Death faded to black and left no corpse. Removed from the allowlist. |
| Trial Ice Statue | `f3f61a75e39a99143b2f50cbdc74354e` | Its transforming encounter path lost the canonical source corpse after service. It is hard-blocked from Claim and reanimation, including diagnostic tests. |
| Lightning Trial Golem | `e59f5a68c1f93394a8a25fdc1e1a9724` | Deliberately excluded with the rest of the trial family; its neutral base faction and specialized encounter lifecycle do not justify a one-off support exception. |
| Fire Trial Golem | `ee490ec0350943c4e91cf0c5abf25bf4` | Story-on-death LocationSpec; live Claim preparation remained zero. |
| Ice Trial Golem | `390f4d4857321fa4ab030eaf8a20f2b7` | Skill-created, non-lootable encounter object; live Claim reported protection. |
| Poison Trial Golem | `6f6b04df64814884f94ecba4ab985d0f` | Repeatable five-second group spawner, so binding could duplicate the encounter entitlement. |

### Structurally incompatible with source-safe reanimation

These use the unique `NpcAttachment` rather than `RepetitiveNpcAttachment`, or
are reached exclusively through `NpcPresence`. They cannot pass the existing
identity contract. Supporting them would mean cloning named/story identities and
is intentionally out of scope.

| Template | GUID | Reason |
|---|---|---|
| COM Trickster | `f01c60a58c8641c4a8569df731df2da4` | Named actor and NPC presence. |
| Gaelric | `75e77abce431e1c4ab558af2ecd4634b` | Named actor and NPC presence. |
| Gawain | `e114b79d57df5c74c8b6f53bd6cc1dc2` | Named actor, story-on-death, and NPC presence. |
| Sir Bertilak | `4fd2d5887d6cfef469edacc6c6228784` | Named actor, story-on-death, and NPC presence. |
| Friendly Foxglove | `5e1118a721ead154db7b1e8e02c138b1` | Friendly named actor, story-on-death, and NPC presence. |
| Unholy Matrimony Fae Council | `1528b69783c3f6045a6abe395317cee6` | Named actor, story-on-death, and NPC presence. |
| Weak Bullrat miniboss | `b472450fe6d191d458567dd8b083f16b` | Plain unique NPC attachment and presence-driven encounters. |
| Apse | `f46647d69a2db5e44a14ba8420378c8b` | Named scaling actor and NPC presence. |
| Sir Lionel Drowner | `3a44934d24e1b4a4f8179b91b9e9cc2f` | Named scaling actor, NPC presence, and non-lootable body. |
| Sir Lohengrin Drowner | `a59abe23a3faa384da4884cb846b66e7` | Named scaling actor, story-on-death, and NPC presence. |
| Original Galahad | `8bc9930d82edb314a96f28cdf400dac5` | Named actor, story-on-death, and NPC presence. |
| King Nobody | `6d00bd8569771a6499d84584227963d0` | Named actor and NPC presence. |
| Frode Chieftain | `d53a8fd2a70f8c346b88bf4d7b7e7809` | Named actor, dialogue, and NPC presence. |
| Govannon | `bd097fd60de71434196c419d510f2d65` | Named actor, dialogue, shop, and NPC presence. |
| Thrygve | `f7f974d69564e3f459fee99b579bbb7b` | Named actor, dialogue, unconscious-state handling, and multiple presences. |

## Portrait coverage audit

All 23 established or provisional reanimatable miniboss template GUIDs have an
exact portrait mapping. They resolve to 21 icon files. Sharing is permitted only
for the two pairs whose extracted visual asset is byte-identical; every other
miniboss template maps to its own icon.

| Templates | Extracted visual asset | Portrait decision |
|---|---|---|
| Blood Abomination and Archspire Blood Abomination | `asset:4f1a292155031e741bc29b7cfe221089` | Share `blood_abomination.png`. |
| Herald of Fear and The Beast's Bastard | `asset:fe30cf9e996efc8469a32ce74facbd68` | Share `scion_of_the_depths.png`. |
| Ordinary Rootambusher | `asset:bbc95b142e9ec434c82d6cce99eabd24` | Dedicated `rootambusher.png`; distinct mesh and material. |
| Forlorn Rootambusher | `asset:5c07ea0734d392a4ab9075d678f1d849` | Dedicated `rootambusher_forlorn.png`; frost-pale diffuse and cyan emissive material. |
| Stronger Rootambusher | `asset:12d0c4762cf28e448ae2152176e8d8d0` | Dedicated `rootambusher_stronger.png`; slate-violet, blood-streaked material. |

The portrait contract enforces the 23-template roster and rejects any new
shared miniboss icon unless its exact GUID group is explicitly proven here.

## Recommended expansion order

Record the per-selector evidence in `MINIBOSS-VALIDATION-RESULTS.md`; the
consolidated smoke test alone is not sufficient to promote an individual family.

1. Run the 15-subject Reference Creature Spawner 0.2.8 cohort with both
   diagnostic-test toggles off. Confirm exact production eligibility rather than
   relying on the diagnostic bridge. The spawner must first confirm each reviewed
   LocationTemplate resolves its expected NPC-template GUID.
2. For each NPC family, verify Claim/binding, its unique or shared-model icon,
   active-servant reload, restored-corpse reload, rebinding, all six portions,
   terminal remains, and absence of story replay or duplicate inventory.
3. After the first successful bind or drain, spawn a second same-family clone.
   It must remain ineligible before and after save/reload while the original
   canonical source continues normally.
4. Remove any candidate that fades, cannot form a normal hostile corpse, cannot
   initialize as a servant, loses its source, replays encounter logic, or fails
   second-clone rejection. Keep every per-instance protection intact.

## Current allowlist caveat

Forlorn Ogre, Sleepwalker, both Blood Abominations, ordinary Rootambusher, Ice
Weaver's Champion, Lost in Luminal Wight, Cairnguard, and Weak Reefback are the
supported families with completed architecture or live evidence. Soul and
Service 3.8.5 retains 14 families from the stretch cohort first admitted in 3.6.5 behind the
one-source entitlement. Weaver and Weaver Mage remain excluded after their
no-corpse result; Trial Ice Statue and all four elemental Trial Golems remain
permanent exclusions. Unique/presence-driven named actors remain structurally
incompatible rather than being bypassed by the expanded allowlist.
