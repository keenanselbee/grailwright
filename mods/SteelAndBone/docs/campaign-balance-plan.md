Steel and Bone Campaign Balance Plan
===================================

October 20 implementation update: the [Inferno and preset balance plan](inferno-balance-plan.md)
supersedes this document's three-preset-only recommendation and proposed future
tuning. The implementation checkpoint, native research, release history, and
unfinished gameplay gates below remain evidence for the 4.7 baseline. Historical
"current" and "proposed" comparisons below describe their original investigation
stage, not a fresh description of 4.8.0. Inferno and the revised matrix are implemented in 4.8.0; gameplay qualification remains outstanding.

Recommendation dated October 12, 2026, revised after native NG+ and active-shield
tracing, damage/resource and progression composition tracing, and a primary-source
Requiem review.
Status: first-pass implementation published as 4.7.0. The user authorized
implementation and a full Nexus release on October 12. Automated implementation
checks are recorded below; mandatory campaign and substitution evidence remains
outstanding. This authorization does not turn unperformed gameplay into a pass.

Release decision: after reviewing the built candidate and outstanding gates,
the user explicitly chose "Publish 4.7.0 now as a first-pass rebalance."
This relaxes the hold on publication for this provisional release only. The
acquisition, Druid's Bane substitution, live lifecycle, campaign and NG+ evidence
still must be collected before calling the rebalance proven or complete.

Release record: Nexus page 241, file group 7703772, immutable version
25280177506099, game-scoped file 1843. The exact uploaded version was verified
and the changelog POST succeeded. A separate changelog GET returned HTTP 404,
so the remote changelog text was not independently read back. Short/full
description text was verified at 2026-10-12T23:55:45.757Z; rendered appearance
was not separately inspected.
The exact archive SHA256 is
`17026737EE0EDF4EA725E6AC3742D771B9D01CF0B7CB31CE13C8ABF6AB55FBBF`.
Vortex finish request `49ee87d8-1eca-4434-ab0e-2bddde78528e`, build
`12473846aa0b658479970032`, remains queued; deployment and exact-release
promotion await the retained stage request. No Vortex startup was forced.

Implementation checkpoint, October 12
-------------------------------------

The first-pass matrix, Perceval changes, shield-independent combat regeneration,
independent former coupled controls, and 52-value template/recovery contract are
implemented. Custom adds owned-summon incoming/outgoing damage, hostile stamina
regeneration, player combat stamina regeneration, effective Mana Shield scaling,
armor K/cap, potion drain budgets, prices, weights, equipment requirements and
bonfire stash access. Named templates reset these optional extensions to neutral
or the existing armor/potion defaults. The README includes a personal recipe;
it is not a fourth preset or a playtested recommendation.

Enemy maximum-resource scaling and additional summon mana reservation remain
deferred: their native current-resource and serialized reservation paths require
separate restoration work. Enemy mana regeneration is not exposed: the game has
the stats, but this audit did not establish an NPC combat consumer. No inert
setting or claim of support substitutes for that evidence.

Canonical compilation, both focused source contracts, the shared five-owner
applied-preset dispatcher, config recovery/preservation, and executable equipment,
armor, campaign resource/logistics/combat, encounter, combat, progression/crime,
summon ownership and combat-lesson checks pass. The scoped configuration-ordering
check passes for Steel and Bone's 137 visible bindings. The repository-wide
ordering check stops on an unchanged ReferenceCreatureSpawner binding without
metadata; that is not a Steel and Bone pass or a change made by this goal.

Native `BuildupStatus.IsNotSaved` is always true. Save eligibility does not add a
poisoning restriction, so a permitted save/reload clears active poisoning rather
than reconstructing its remaining budget. This is the retained native lifecycle,
not a new persistent penalty. The conditional poisoned-drink interval below is
still disabled and would need its own persistence design before implementation.

The Druid's Bane 50%-versus-25% substitution decision remains open; its native 50%
source is unchanged. No acquisition ledger, live hook/UI smoke, multi-build
campaign comparison or NG+1 playtest was performed. The corresponding test matrix
rows remain Not run. The first pass is not yet the completed campaign rebalance
and has not satisfied this plan's original gameplay acceptance criteria. Its
first-pass publication is separately authorized by the release decision above.

Keep Tempered, Hardened, and Crucible, with Custom for personal settings.
Rebalance the sources of excessive power before increasing general penalties.
Crucible should sustain meaningful decisions against contemporary campaign
threats through late Act 2, Act 3, DLC, and tested NG+ encounters. Strong builds
should earn faster victories, but equipment alone should not provide practical
invulnerability, uninterrupted enemy lockdown, or effortless boss deletion.

The recommended first package targets Perceval's passive protection and melee
growth, removes the shield-dependent relief of the mod's regeneration penalty,
separates coupled controls, and adjusts the existing presets conservatively.
Campaign threat, acquisition costs, sustain and control loops are mandatory
validation work. Broad new caps and timers are conditional experiments, not a
bundle to enable merely because their arithmetic works. Ordinary damage output,
skill practice, enemy health, and travel convenience remain restrained.

The first-pass preset matrix and targeted Perceval changes below are implemented.
Arithmetic and native mechanisms support them; encounter balance still requires
the acceptance work specified below. The difficulty contract records the exact
implemented controls; conditional experiments remain disabled.

This is the definitive recommended direction and decision process, not a claim
of proven final tuning. Static inspection identifies mechanisms and hazards;
it cannot establish campaign difficulty or the practical cost of obtaining a
build. Do not mark this revision balanced until its gameplay gates pass.


Scope and calibration
---------------------

Use base-game Survival, the user's normal mode, with native attribute soft caps
enabled as the proposed reference configuration. Verify Normal and Hard
separately rather than silently changing the player's base-game difficulty.
Challenge and NG+ need
their own coverage: the same native damage multipliers do not establish the
same encounters or progression. Record the exact configuration with every run.

The installed Steam mono build is 25629220. The October 1 official announcement
identifies patch 1.30 and adds unarmed weapons, equipment, and a skill tree;
unarmed must therefore be included in the build matrix. Older local reports
identify 1.25 and cannot establish every current item or encounter value.
See the [official announcements](https://steamcommunity.com/app/1466060/announcements/?l=english)
and the repository's [current-game update investigation](../../../docs/game-update-25629220-plan.md).

This selects the environment used to tune and test the presets; it does not
change the game's difficulty selector. These presets remain overlays and will
be easier on Normal. Soft caps are the reference assumption, not a verified
observation of the user's current setting.

Native Normal supplies outgoing/incoming damage x1/x1 and two attack slots;
Hard supplies x0.8/x1.5 and three; Survival supplies x0.8/x1.75 and four,
alongside its resource and saving rules. These are native setting values, not
universal final-packet multipliers. Survival applies outgoing difficulty through
Hero Strength/MagicStrength; some later bonuses and directly authored packets
do not share that route. The simple x0.80 * x0.85 = x0.68 outgoing example is
valid only for a fully affected contribution, not all player-owned damage.

With otherwise neutral stat modifiers, proposed Crucible on Survival gives
x2.10 incoming, general stamina usage x1.21, mana usage x1.155, additional-dash
composition x1.573, and six configured attack slots. Equipment, same-priority
stat tweaks, affordability checks and encounter eligibility require separate
resolution. Current Crucible's corresponding incoming factor is x2.0125.
The proposed additional incoming increase is only 4.35%;
the structural changes carry most of the late-game revision.
Never describe the preset without distinguishing that baseline.

Consistency means comparable pressure from relevant threats at each campaign
stage. It does not mean that a late character must struggle with every early
bandit. Avoid player-DPS matching, dynamically increased enemy health, endless
level scaling, adaptive punishment for successful play, and forced stat resets.
No finite multiplier can guarantee unchanged difficulty across unlimited NG+
and arbitrary external mods; qualify the supported campaign and NG+ range.


Requiem principles and scope boundary
------------------------------------

Requiem's relevant lesson is a coherent world with meaningful specialization,
preparation and earned power. Its official encounter guidance specifies static
levels for actors other than followers and emphasizes authored integration.
That supports preserving the ability to outgrow old threats; it does not
justify raising an old boss's strength whenever the player gains levels.
See the [official encounter guidance](https://github.com/ProbablyManuel/requiem/wiki/Other-Mods).

Its 6.0 changelog includes stronger rewards and recovery options alongside
restrictions, including an optional faster out-of-combat recovery setting.
This supports treating resource logistics as a deliberate preference rather
than assuming more downtime always improves difficulty. These are design
inferences, not evidence for our proposed numeric values.
See the [official changelog](https://github.com/ProbablyManuel/requiem/wiki/Changelogs#requiem-600---unbroken-road).

Steel and Bone's existing design explicitly excludes a full Requiem-style
world, perk, AI and encounter rebuild. This revision keeps that boundary.
Audit contemporary threats and rewards, correct exact outliers through existing
hooks, and retain counterplay. Do not introduce encounter spawns, perk-tree
redesign, runtime player-performance matching or an automatic late-level tail
under the label of Requiem inspiration.

Tempered should permit imperfect preparation, Hardened should make it valuable,
and Crucible should make repeated mistakes costly even late in the campaign.
All three use the same item identities and matchup rules. A properly prepared
specialist may decisively defeat a favorable opponent; a passive all-purpose
combination that trivializes unrelated contemporary threats is the problem.


Findings that determine the revision
-----------------------------------

| System | Current finding | Consequence |
| --- | --- | --- |
| Preset architecture | Named templates write live settings; manual edits select Custom. Player damage shares one symmetric pressure value, and several unrelated effects share SupportingPressure. | Retain applied templates, but separate outgoing/incoming damage and the supporting costs, recovery, poise, and mobility values. Players need useful independent controls. |
| Mana Shield | Native shield redirects damage to available mana at 1:1, after preceding defenses. Steel and Bone progressively removes its added regeneration penalty as shield rises. Active Absorption also spends mana repeatedly. | Remove shield-dependent regeneration relief and target passive outliers. A universal final-stat cap would also alter active defenses and shield-to-power conversions. |
| Perceval | Live five-piece set has 70% shield with zero shield upgrade gain, plus substantial growing dual-wield melee bonuses and ordinary armor growth. | The complaint implicates a compound equipment advantage, not shield upgrade growth. Preserve set identity and narrow its offensive growth. |
| Armor | Player protection is A/(A+50), capped at 95%; physical armor gains a load-tier bonus. NG+ also subtracts 50 hero armor per cycle. | Retain current conversion for the first package. Item armor growth alone does not establish increasing final NG+ protection. Reserve an 85% cap for demonstrated extreme stacking. |
| Criticals and equipment | Positive critical excess is multiplied by 1/0.75/0.50, but remains linear. Several exact item corrections and a substantial archery pass are already implemented. | Measure their combined result first. A further critical knee is a conditional experiment; legitimate specialization must retain its payoff. |
| Tenacity | Campaign strength rises from 40% at level 1 to 100% at 35, then stops. Health uses half strength; control uses full strength; weaknesses can halve Tenacity again. | A plateau alone is not evidence of a broken campaign curve. Keep current scaling and counter relief initially; audit late threats after fixing dominant equipment. |
| Summons | Player-owned damage and dependent creatures participate in Tenacity; Host Resolve begins with summon two and saturates at eight, with crowd relief. | Do not add simultaneous default damage, durability, and reservation penalties. Test army action economy directly. |
| Enemy control | Frozen has a three-second post-thaw recovery for elite/miniboss/boss targets. Native stagger, poise break, and other interruptions are distinct routes. | A freeze-only rule cannot establish protection against alternating control effects. Trace and test those routes before claiming reliable enemy action windows. |
| Potions | Independent class buckets clear on poisoning; new buildup pauses while poisoned; potion effects otherwise remain native. | Test intentional poisoning followed by rapid drinking. Stronger drains alone may leave that strategy advantageous. |
| Food | One retained food status, prolonged healing, one stamina/second, combat eating blocked on Hardened/Crucible, and a food-assisted exhaustion recovery benefit. | Keep preparation useful. Do not add a simultaneous general stamina-regeneration nerf. |
| Awareness and movement | Existing native sight, hearing, persistence, attack-slot and eligible-movement modifiers already apply. Movement excludes several heavy/scripted classes and bosses. | Preserve eligibility and attack telegraphs; movement speed is not an AI intelligence slider. |
| Progression | Character XP already uses 0.90/0.80/0.70; practice XP remains 1. | Do not make slower skill development the principal answer to a powerful item combination. |
| Verification | Important current campaign, armor, item, summon, and preset smoke rows remain Not run. | Compare against the current working-tree baseline and record real gameplay results before publishing balance claims. |

Implementation anchors are [DifficultyOverhaul.cs](../src/DifficultyOverhaul.cs),
[SteelAndBone.cs](../src/SteelAndBone.cs),
[PlayerArmor.cs](../src/PlayerArmor.cs),
[EncounterBalance.cs](../src/EncounterBalance.cs),
[EquipmentBalance.cs](../src/EquipmentBalance.cs), and
[ArcheryBalance.cs](../src/ArcheryBalance.cs). Existing scope is described in
the [difficulty contract](steel-and-bone-3.0-difficulty.md),
[design](steel-and-bone-design.md), [armor](player-armor.md),
[archery](archery-balance.md), and
[Host Resolve plan](archery-and-host-resolve-plan.md).


How the layers actually compose
------------------------------

The following findings qualify the arithmetic; they do not add new tuning.

| Layer | Traced behavior | Balance consequence |
| --- | --- | --- |
| Native outgoing difficulty | DifficultyObserver adjusts Hero Strength and MagicStrength. Damage.GetStatModifiers resolves the compound strength/proficiency contribution, then adds eligible melee/ranged stat excess. | Large later bonuses can dilute the native difficulty penalty. Trace each proc/summon source; do not assign Survival's x0.80 to every player-owned packet. |
| Native damage resolution | Source events precede armor/subtype calculation. ApplyDamageModifiers includes critical/sneak/weak-spot/backstab additions; Steel and Bone adjusts that result and then applies eligible Tenacity. Native multiplied-damage events and IncomingDamage follow, before Mana Shield. | Armor, material response, criticals, Tenacity and absorption are distinct stages. A changed early factor can affect later resource use and secondary damage. |
| Mana Shield | Absorbs min(current damage * shield fraction, available mana), debits mana directly, then leaves residual health damage. | Incoming pressure raises both health and shield-mana burden. Spell-cost scaling does not multiply this absorption debit. |
| Final health loss | Native non-DoT residual damage strictly between zero and one becomes one. Full shield cancellation uses SetToZero instead. FinalAmount records actual health lost. | Complete absorption differs from nearly complete absorption; continuous formulas omit this small-hit boundary and overkill clamping. |
| Regeneration | Hero.ManaRegen computes a rate. VHeroController applies it only when no mana-regen blocker or MagicHeld state prevents it. Shield hits renew a blocker on the non-DoT route. | Displayed rate is not realized recovery. Repeated-hit pressure, DoT, gaps between hits, casting state and direct resource refunds need separate measurements. |
| Native lifesteal | Heals actual health lost times the dealer's LifeSteal stat; the shown route does not require a primary hit. | Overkill is not extra lifesteal. Attributable DoT/secondary damage and multi-target damage can still matter; examine events rather than nominal weapon DPS. |
| Native retaliation | Shield retaliation uses actual mana absorbed; melee retaliation uses a different post-shield damage basis. Both create nonprimary packets; the native retaliation generator itself only runs for primary hits. | There is no native retaliation-on-retaliation chain on this route. Nonprimary packets still pass damage processing and may reach lifesteal or other listeners. |

For a deliberately simplified eligible melee example, let the otherwise neutral
strength/proficiency contribution be 1 and later melee excess be 1.02, the
native full Perceval +7 contribution. Normal's source multiplier is 2.02;
Survival's is 0.80+1.02=1.82, about 90.1% of Normal, before Steel and Bone's
separate outgoing factor. Including x0.85 gives about 76.6% of that Normal
reference, not 68%. This illustrates ordering; it is not a measured build or
a claim that every proficiency/override combination has this form.

Keep incoming and outgoing labels precise. Current incoming pressure is a
hero-target damage-route adjustment, not a hostile-NPC-only multiplier. Direct
resource decrements such as poisoning do not become combat damage merely
because their result is health loss. Generic owner checks do not prove a
particular graph passes through the same route.


Recommended first-pass preset matrix
------------------------------------

All multipliers are absolute Steel and Bone settings, not another percentage
applied to the old preset. Unchanged values are included to make the complete
direction reviewable. Independent feature switches and presentation preferences
retain their established meaning. New numeric controls below require code.

| Combat and resources | Tempered | Hardened | Crucible |
| --- | ---: | ---: | ---: |
| Outgoing player-owned health damage | 0.95 | 0.90 | 0.85 |
| Incoming player health damage | 1.00 | 1.10 | 1.20 |
| Added weak-spot base damage | +0.10 | +0.15 | +0.20 |
| Positive critical excess multiplier | 1.00 | 0.75 | 0.50 |
| Additional critical diminishing returns | Off | Off | Off |
| Stamina usage | 1.00 | 1.05 | 1.10 |
| Mana usage | 1.00 | 1.05 | 1.10 |
| Additional dash cost | 1.00 | 1.15 | 1.30 |
| Positive combat mana regeneration, without shield relief | 1.00 | 0.85 | 0.70 |
| General stamina regeneration | 1.00 | 1.00 | 1.00 |
| Positive parry-window bonus multiplier | 1.00 | 0.75 | 0.50 |
| Armor conversion constant K in A/(A+K) | 50 | 50 | 50 |
| Maximum protection from this armor curve alone | 95% | 95% | 95% |
| Physical armor points by Light/Medium/Heavy/Overload | 1/1.05/1.10/1.10 | Same | Same |
| Armor-weight penalties | 1.00 | 1.05 | 1.10 |
| Light armor movement | 1.00 | 1.025 | 1.05 |
| Passive shield share of effective Block | 8% | 8% | 8% |
| Global Mana Shield soft cap | Off | Off | Off |

| Matchups and enemies | Tempered | Hardened | Crucible |
| --- | ---: | ---: | ---: |
| Custom material intensity | 0.55 | 1.00 | 1.35 |
| Native magical amplification | 0.00 | 0.35 | 0.70 |
| Tenacity factor | 0.75 | 1.00 | 1.25 |
| Additional major-class Tenacity beyond current level-35 curve | 0% | 0% | 0% |
| Maximum Tenacity relief from a correct material/weak spot | 50% | 50% | 50% |
| Player poise damage before Tenacity/material effects | 1.00 | 0.95 | 0.90 |
| Enemy attack slots added | 0 | 1 | 2 |
| Enemy attack recovery time | 1.00 | 0.95 | 0.90 |
| Eligible common-enemy combat movement | 1.00 | Up to 1.05 | Up to 1.10 |
| Sight / footstep hearing / aggro persistence | 1.20 | 1.40 | 1.60 |
| Player arrow velocity | 1.10 | 1.10 | 1.10 |
| Hostile arrow velocity | 1.10 | 1.30 | 1.50 |
| Hostile archer minimum aim scatter, meters | 1.50 | 1.25 | 1.00 |
| Player arrow gravity | 0.75 | 0.75 | 0.75 |
| Existing post-Frozen recovery for eligible major enemies, seconds | 3 | 3 | 3 |
| New shared recovery across other control routes | Off | Off | Off |
| Raw enemy health / stamina / mana / regeneration multipliers | 1.00 | 1.00 | 1.00 |
| Extra summon outgoing / incoming / mana-reservation multipliers | 1.00 | 1.00 | 1.00 |

Shared control recovery is a conditional experiment described below, not an
extension enabled by this matrix. The arrow split removes an unintended
increase in player aiming assistance with difficulty while retaining flatter
arrows. Do not change projectile damage, draw animations, collision or gravity
for hostile projectiles as part of this split.

| Recovery and progression | Tempered | Hardened | Crucible |
| --- | ---: | ---: | ---: |
| Safe same-class potions | 2 | 2 | 2 |
| Third-potion poisoning window, seconds | 5 | 12 | 20 |
| Resource poisoning drain, fraction of matching maximum | 0.30 | 0.30 | 0.30 |
| Utility poisoning drain, fraction of each maximum | 0.15 | 0.15 | 0.15 |
| New ordinary-potion interval while already poisoned | Off | Off | Off |
| Food health rate | 0.50 | 0.375 | 0.25 |
| Food duration | 4.00 | 4.00 | 4.00 |
| Food stamina per second | 1 | 1 | 1 |
| Prevent eating during combat | No | Yes | Yes |
| Each of four character XP rates | 0.90 | 0.80 | 0.70 |
| Proficiency practice XP | 1.00 | 1.00 | 1.00 |
| Violent / other ordinary crime fines | 1.50/1.25 | 2.00/1.50 | 2.50/1.75 |
| Buying / selling / consumable weight / arrow weight / requirements | Native | Native | Native |
| Bonfire stash access | Available | Available | Available |

Tempered keeps the most forgiveness, Hardened rewards consistent tactical play,
and Crucible demands it. There is no new difficulty-exclusive material table.
Diagnostic frequency, visuals, lessons, accessibility, and text presentation
are not difficulty levers.


Mana Shield and Perceval
-----------------------

Target the five Perceval passive shield contributions first. The candidate
total is 50%, with gauntlets/tunic/boots/headpiece/dress contributing
7.5%/15%/7.5%/10%/10%. Use the same item values on every preset, under Item
Tweaks. This is a proposed tuning point, not a derived optimum. Preserve the
native final shield stat, other sources, insufficient-mana handling, armor
ordering, damage eligibility and post-hit regeneration lock.

Native shield continues to pay one mana per absorbed damage. A player who
invests additional slots or an active ability can exceed the set's 50%; that
combination is an explicit stress case, not something this item correction
claims to prevent. Test full and partial sets against equally obtainable
Arcanist, Druid's Bane and conventional armor builds before fixing the values.

Remove the existing shield-dependent relief of our combat regeneration penalty.
The native source initializer is 0.5 and the official 1.21 notes describe that
ratio; the serialized live GameConstants value has not been established.
Using 0.5 as an explicit modeling assumption, eligible positive combat
regeneration becomes:

```text
regen = otherwise eligible regen * (1 - 0.5 * nativeShield) * presetRegen
```

Native locks prevent the controller from applying regeneration; they do not
necessarily make the ManaRegen getter or displayed rate zero. Direct on-hit
refunds and potion restoration are separate routes. Negative and out-of-combat
regeneration retain native treatment. If a future game patch changes the native rate, keep that native rule
and repeat the analysis rather than hardcoding 0.5 into the implementation.

The higher proposed base regeneration intentionally protects ordinary casters.
On Crucible, an unshielded caster goes from 0.50 to 0.70. A full Perceval user's
shield goes from 70% to 50%, giving a composite regeneration factor of 0.525
instead of 0.5525 under that assumption. The health-directed share rises from
30% to 50% while mana is sufficient. Including the incoming modifier change
gives about 1.74 times the previous health-directed damage in that simplified
case, before other unchanged defenses. This is already a substantial defensive
nerf. Lower shield also means slower mana depletion from hits, so health
exposure and total sustain must both be measured; this is not a 74% reduction
in overall survivability. Do not also halve all shield items or add a blanket
10% mana-regeneration reduction.

Live Perceval evidence from build 25629220:

| Piece | Base armor | Mana Shield | Dual-wield melee base / gain per internal level |
| --- | ---: | ---: | ---: |
| Gauntlets | 8 | 10% | 10% / 1 percentage point |
| Tunic | 11 | 20% | 20% / 2 percentage points |
| Boots | 7 | 10% | 10% / 1 percentage point |
| Headpiece | 9 | 15% | 10% / 1 percentage point |
| Dress | 10 | 15% | 10% / 1 percentage point |

Each piece has native armor gain 1 and no shield gain. All five require
Strength 8, Spirituality 8, and Endurance 5. At equal internal level L, the
listed armor contributions total 45+5L and the conditional melee contributions
total 0.60+0.06L, before other native adjustments. These are stat contributions,
not final damage. Native display subtracts ten internal levels per NG+ cycle:
an ordinary displayed +7 is L=7, giving 80 armor and +102% conditional melee;
NG+1 displayed +7 is L=17, giving 130 armor and +162%. Shield remains 70%.
However, native NG+ also applies -50 hero armor per cycle. It explicitly uses
Override priority with an AddPreMultiply operation: despite that operation's
name, this is an additive subtraction after ordinary Multiply/Add priority
groups. The five pieces' extra +50 raw armor per cycle cancels it only with
appropriately neutral intervening modifiers. For example, an earlier x1.5
armor multiplier would turn that growth into +75 before the -50. Neither
unchanged final protection nor runaway protection follows from item levels
alone. Capture final armor and the load-tier/curve ordering in NG+ tests.
The dual-wield graph adds to the owner's MeleeDamageMultiplier; it does not
multiply both weapon bases independently. Preserve the native dual-wield
predicate, which includes Fists plus Fists and some mixed-hand configurations;
this is not exclusively a two-sword bonus. Native melee damage eligibility
still determines which attacks consume the stat.

The Arcanist set totals 60% shield, Druid's Bane Coat supplies 50%, Paladin
Breastplate 20%, and Skull Staff 10% in current bindings. Those values establish
comparison cases, not that every source needs the same nerf. Battle-Mage staff
has a blocking-dependent 50% shield binding and a parry mana return.

There is already a concrete substitution hazard: Druid's Bane Coat and
Perceval's Tunic both use the native Cuirass slot. Replacing the tunic with the
coat gives 100% listed passive shield with the other four native Perceval
pieces, or 85% after the proposed Perceval changes. This establishes stat
stacking, not proven acquisition or combat invulnerability. It means the
Perceval correction cannot pass review in isolation.

Include an exact Druid's Bane Coat 50%-to-25% shield variant in the mandatory
item comparison. Together with the proposed other four Perceval pieces, this
would give 60% rather than 85%. Compare the lost tunic melee bonus and armor,
changed load tier, coat's other effects, acquisition cost, and pure-caster use.
Adopt that additional item correction only if the mixed loadout retains broad
low-cost dominance; otherwise retain its native value and document the real
tradeoff. The first-pass matrix is not releasable while that decision is open.
Arcanist, Skull Staff, Tempest Alliance and Absorption combinations then undergo
the same substitution check. Do not call passive dominance solved by the
50% full-set figure alone.

The traced Absorption graph applies a 25% light-cast buff with a 20-second
duration binding. Its heavy branch toggles a recurring 0.1-second event, spends
the resolved heavy mana cost per second times the interval, and applies its
100% shield contribution after successful spending. Failure ends the skill and
clears the contribution; cancellation unregisters the event. This establishes
ongoing resource cost and state, but not the practical interruption risk or
simultaneous-action restrictions. Do not describe it as free passive defense,
or assume that "channel" necessarily prevents other actions. Test those costs
and restrictions in game before changing this spell.
The live item supplies a base light cost of 30 mana and heavy upkeep of 5 mana
per second with zero upkeep gain per item level, before resolved modifiers;
absorbed hits consume mana separately. Five mana per second may become cheap
late in a campaign. Active cost is therefore a reason to measure the tradeoff,
not an exemption from the sustain audit. Include casting then swapping hands,
cost reduction, regeneration locks and on-hit refunds.

Tainted Robe of the Archmage converts ManaShield to MagicStrength with coefficient
0.50+0.05L; Tempest Alliance converts Perception to ManaShield at 0.0025+0.0001L.
Keep those conversion rules native in the first package. Perceval's changed
contribution naturally changes downstream results; do not separately nerf the
robe or rewrite all readers of ManaShield. A universal cap would affect
offensive conversion as well as defensive absorption and active abilities.

Keep the set's base melee bonuses and armor growth. Halve the dual-wield bonus
gain, giving a combined 0.60+0.03L when the pieces share a level: +81% at
ordinary +7 and +111% at NG+1 displayed +7. Defer the earlier proposed +90%
full-set ceiling; it would stop growth at internal level 10 while native NG+
enemy durability continues rising. Apply gains per piece for mixed levels and
partial sets. Scope the
change to the five exact item templates, their exact dual-wield graph and melee
stat; use EnableItemTweaks and accurate live tooltips. Do not touch unrelated
items sharing the graph or secretly raise equip requirements.

Compare shield changes alone, Perceval offense alone, then both. If the package
makes the set worse than equally obtainable alternatives for its intended
build, revise the responsible coefficient. Preserve a reason to earn the set;
the goal is to remove its combination of broad safety and escalating offense,
not to make legendary equipment interchangeable with ordinary gear.

If other passive combinations still trivialize contemporary threats, trace
their individual contributions and acquisition costs before expanding scope.
The fallback global shield experiment is:

```text
s = clamp(nativeEffectiveShield * optional effectiveness multiplier, 0, 1)
effectiveShield = min(s, 0.50) + max(s - 0.50, 0) * excessRetention
```

NativeEffectiveShield means the native ModifiedValue after its existing 0-1
limit, not the uncapped source sum. Candidate retention is 50%/35%/20%, so raw
70% becomes 60%/57%/54% and raw 100% becomes 75%/67.5%/60%. This experiment is
off in the recommended matrix. Do not stack it with the targeted item nerf
without an isolated comparison. It requires explicit qualification of active
defenses, conversions, retaliation, regeneration, prediction and displayed
totals. A passive-only replacement needs reliable contribution provenance;
absence of that provenance is not permission to silently cap active effects.
Never mutate saved stats, double-apply a read transform, or cancel damage for
free when mana runs out. A clearly labeled global Custom control can remain a
deliberate player choice once those implementation routes are qualified.


Armor and offensive stacking
----------------------------

Retain A/(A+50), the current 95% limit, physical tier bonuses, penetration, and
native bypass rules in the first package. A conditional experiment lowers only
the maximum armor reduction to 85%. This would affect effective
armor above approximately 283.33 points, leaving 45, 80, 99 and 150 armor at
47.37%, 61.54%, 66.44% and 75% respectively. It is an extreme-stack boundary,
not a general heavy-armor nerf. Nevertheless, it removes investment value above
that point and needs real attainability, NG+ and defensive-stack evidence.
The cap concerns armor alone, not the sum of
armor, blocking, shield transfer, resistances and other defenses. Test those
combinations explicitly; do not claim an overall damage-reduction cap.

Keep active blocking native. Set passive shield share to 8% on all presets;
raising difficulty should not also grant more passive defense. At Block 50,
this is 4% frontal physical protection. Preserve angle, readied state, offhand
compatibility and exclusion of active blocking, rear attacks, magic and DoT.

For criticals, preserve the existing preset treatment and native +0.45 baseline
in the first package. The following is a conditional experiment for measured
remaining extreme stacks. Let B be positive critical
bonus above that baseline and M the existing preset multiplier:

```text
x = B * M
effectiveExcess = min(x, 1.00) + max(x - 1.00, 0) * criticalExcessRetention
```

Candidate excess retention is 1.00/0.50/0.25. It remains disabled until current
item and archery corrections are tested together against a properly specialized
comparison build. Native attribute soft caps are per-effect mappings, not proof
that every final critical contribution is already bounded.

Subtract only the difference from the existing critical component. Do not cap
the final damage packet or compress weak spots, backstabs, elemental shares or
base weapon damage through the same formula. Negative bonuses retain native
behavior. The standalone critical factor, excluding other bonuses, is
1.45+effectiveExcess. On Crucible, B=2 remains 2.45 total; B=5 changes from
3.95 to 2.825; B=10 changes from 6.45 to 3.45. Investment keeps improving damage,
but extreme stacks stop gaining at the ordinary rate.

Reduce added weak-spot reward to 10%/15%/20%, preserving native precision bonuses
and the material counter reward. Keep current Undertow, Anchor, Poison Ring,
Witchglass, Greataxe, spear, Lightning and archery corrections. Their aggregate
effects must be included when testing the new critical rule. The prior
[weapon coefficient review](weapon-effect-scaling-review.md) does not justify
freezing every proc, and Stormbringer remains native unless a new measured
outlier justifies a separate change.

Audit high attack-speed, partial-draw, multi-target proc, damage-to-mana,
lifesteal and retaliation loops against their exact source events. A percentage
proc can grow twice when both its weapon roll and coefficient scale. A refund
can grow with hit count even when its per-hit amount is fixed. Prefer capping
an offending item's coefficient or correcting duplicate/provenance behavior.
Native lifesteal heals actual health lost, outcome.FinalAmount, times the
lifesteal stat. Lower damage can reduce sustain when the hit is not already
limited by remaining target health; overkill never becomes extra native
lifesteal on this route. Current direct bindings include 1%
on each of three Dryadskin pieces, 2% on Cursed Bloodblade, 3% on Thornsword
with a separate downside, and 10% on Blood Sucker Potion. Treat those as audit
cases, not a finding that every listed item is overpowered or obtainable.
Do not add a universal healing cap, proc cooldown or spell-power nerf without
identifying the affected route and comparing legitimate specialist builds.


Campaign pressure and enemy opportunities
----------------------------------------

Keep the current level 1-35 curve, class maxima and 50% maximum counter relief
for the first package. A level-35 plateau is not inherently a defect: later
native encounters can be harder independently. Audit native templates, actual
encounters and remaining build dominance before adding another scaling layer.

Use a campaign ledger for early/mid/late Act 2, Act 3, DLC and NG+1. For each
representative encounter, record exact template/class, native level and any
scaling-template route, final health/armor/resistances, attack repertoire,
interruptions, group composition and the hero's acquisition path. Compare an
ordinary build, an optimized specialist and the same specialist using a wrong
tool. Examine why pressure vanished: premature reward access, sustain, burst,
control, favorable counters, or weak native encounter pressure require different
responses. Act labels or hero level alone do not identify the cause.

If broad trivialization survives the equipment corrections, prefer a small
evidence-backed exception through existing template/class/matchup hooks. Keep
shared rules across presets. Do not rebuild encounters or invent spawn systems.
If this scope cannot deliver the late-game target, report the remaining gap
instead of claiming that higher damage or a successful early-game test solved it.

The earlier bounded-tail proposal is retained below solely as an alternative
experiment, not a recommended default. It applies only to Elite, MiniBoss and
Boss classes:

```text
early = 0.40 + 0.60 * clamp((heroLevel - 1) / 34, 0, 1)
late = 1 + lateBonus * clamp((heroLevel - 35) / 20, 0, 1)
B = classMaximum * early * presetTenacityFactor * late
```

For Trash and Normal, late is always 1; Critter and HeroSummon remain excluded.
Experimental LateBonus is 0/0.10/0.20. This retains the existing hero-level basis, rather than
pretending the values were derived from measured act-level distributions. It
also makes earlier major enemies somewhat tougher as the hero levels; the
small capped change must still permit them to be outgrown. No scaling continues
past 55. If actual progression reaches an act earlier or later, use recorded
campaign results to revise the landmarks before release.

Apply existing Host Resolve interpolation after B, retaining its 0.80 overall
cap, first free summon, eight-body saturation and crowd relief. Apply the
material/weak-spot relief afterward. The experiment pairs 50% maximum relief on
Tempered and Hardened with 35% on Crucible. The first-pass matrix retains 50%
for all three. The relief threshold stays at a resolved
20% material advantage; a weak spot guarantees the same maximum without
stacking. Status buildup still has its separate cap and no invented weak-spot
credit where the route carries no direct-hit evidence.

| Solo Crucible boss, neutral hit | Level 15 | Level 25 | Level 35 | Level 45 | Level 55 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Experimental general Tenacity | 40.44% | 51.47% | 62.50% | 68.75% | 75.00% |
| Health reduction from Tenacity alone | 20.22% | 25.74% | 31.25% | 34.38% | 37.50% |

At 55, the neutral boss damage factor including outgoing x0.85 changes from
0.584375 to 0.53125, approximately 10% longer to kill with otherwise identical
damage. At full counter relief it changes from 0.7171875 to 0.6428125, about
11.6% longer, excluding material and precision bonuses themselves. This modest
tail cannot solve a fivefold equipment advantage. Raising Tenacity alone would mostly punish
ordinary builds and make summon caps erase progression differences.

This experiment also weakens the reward for using the correct tool and raises
older major enemies with hero level. Those are meaningful costs. Retain it only
if campaign evidence establishes a general residual problem and shows that
narrower corrections fail; it is not justified merely by Requiem inspiration.

Keep the native-magic amplification and material-intensity values. Increasing
both weaknesses and resistances is not uniformly harder: prepared players gain
damage, and wrong-tool specialists can become ineffective. Preserve native
immunities, existing elite limits, custom arrow floor, mixed-packet accounting,
body/identity distinctions, and the secondary technique alternatives. Check
Blood, Necrotic, cold, poison/bleed, unarmed and proc packets, not just melee.

First reproduce alternating control loops and measure their investment and
opportunity costs. A successful parry or stamina-break build is not a defect
simply because it interrupts attacks. Correct duplicate or source-rotation
bypasses at their exact route where possible. If unrelated sources can maintain
near-total control with negligible cost across contemporary major enemies,
experiment with extending the current post-freeze recovery into a shared, target-owned recovery
for qualified player-caused hard disables on elite/miniboss/boss targets:
3/4/5 gameplay seconds after control ends. Preserve the first successful
control effect and native immunity. An active hard disable cannot be prolonged
by alternating qualifying sources; switching weapons, party members or owned
summons must not reset the protection.

Qualification is required for Frozen, native stagger, and genuine poise-break
interruptions before enabling them. Native StaggerBehaviour has a five-second
default and restores stamina on exit; PoiseBreakBehaviour follows animation
completion. They cannot be handled as identical duration-based statuses.
Trace direct Stun and force/ragdoll separately. Do not block generic animation
entry globally or swallow scripted transitions, knockback positioning, ordinary
flinches, parry responses or quest mechanics. During recovery, retain health
damage and applicable non-disabling effects; do not bank a blocked break for an
automatic immediate retrigger. Expose a clear short combat lesson and diagnostic
reason. Timers pause with gameplay and reset on death/domain/suspension.

If a native route cannot distinguish ordinary player control from scripted
control, leave that route untouched and report the remaining gap. This is a
release gate for enabling that experiment and claiming it fixes a reproduced
loop, not a license to add universal stun immunity. If a loop persists, correct its precise
route rather than adding enemy stamina or attack speed everywhere.

NG+ needs a separate comparison, not a higher hero-level row. Native
NewGamePlusSystem applies class-specific flat additions and multipliers to
enemy resources and damage, and scales poise/force thresholds with health.
For the Boss health-map path at NG+1, health is (base + 4000) * 2. A hypothetical
3400-health input becomes 14800; this illustrates the formula, not a measured
boss encounter. Item levels rise by ten per cycle while hero armor falls by
50, and XP/wealth also change. Additional blanket caps can therefore suppress
intended compensation. Test NG0 and NG+1 separately, including scaling-template
exceptions, before claiming support; later cycles remain unqualified.


Potions food and resource economy
--------------------------------

Retain independent potion classes, two safe drinks, native restoration,
nonlethal health drain, and the current 30%/15% drain fractions. Extend the
Hardened/Crucible third-drink windows to 12/20 seconds. A 20-second window is
not a 20-second cooldown: a first emergency potion must still work immediately.

Those fractions currently specify an initial drain budget, not a guarantee of
the final resource delta. ApplyPotionPoisoningStatDrain calls DecreaseBy with
hooks enabled, and native CharacterStats scales negative stamina changes by
the resolved StaminaUsageMultiplier. With neutral other modifiers, Survival
plus Crucible turns a 30%-of-maximum stamina budget into up to 36.3% actual
stamina loss over the status, or 18.15% from the utility budget, if enough
stamina remains. Empty-resource clamping and continued spending/recovery change
that outcome; unused scheduled drain is not banked as debt. Mana's spell-usage
multiplier is not a parallel hook on every mana decrement. Qualify displayed
severity against actual deltas before proposing any additional poisoning nerf
or deciding whether that inherited stamina scaling is intended.

The current native poisoning attachment has a ten-second base active decay
duration, modified by effect/debuff-duration statistics. Do not mistake a
consumable graph's separate Duration=60 binding for this active duration.

The bucket pause during active poisoning is a structural concern, not a proven
net-beneficial exploit. Compare repeated drinking while poisoned against its
resource drain, duration, cost and alternatives. If it produces repeatable
low-cost sustain or a shorter path to unlimited drinking, first fix the exact
bookkeeping route. Avoid punishing an expensive last-resort recovery merely
because multiple drinks are possible.

The retained fallback experiment is a minimum 3/4/5-second interval between
ordinary potion consumptions while poisoned. Use one hero-wide interval shared
by every potion class, quickslot, controller and inventory consumption route.
The triggering potion succeeds and starts that interval. Later ordinary potions
work at full effect when the
interval permits; they restart the interval but do not refresh poisoning or
multiply drains. Check eligibility before consuming inventory, playing effects
or firing consumption events. A blocked attempt consumes nothing and receives
one compact explanation with remaining time. On poisoning expiry or disable,
remove the restriction; the next permitted-drink time merely allows another
drink while poisoning continues. An eligible cure that actually ends poisoning
also clears the restriction. Preserve native cures, quest-critical items and development/reset
items through verified item classifications; do not guess from localized names.
Save/reload, domain changes and active-status reconstruction must preserve the
remaining gameplay-time interval and drain accounting without granting an
immediate free drink, duplicating a drain or restarting the full penalty. Treat
that persistence requirement as part of the feature, not optional polish.

This experiment restricts rapid drinking without silently weakening every potion. It
does not prove that buying many potions can never sustain a build. Test large
inventory, utility-triggered poisoning, mixed restoratives, regeneration buffs,
cures and UI shortcuts. If a three-potion trigger plus bounded follow-up drinks
still permits effortless elite trading, correct the measured interaction before
increasing damage globally. The interval is off in the first-pass matrix and needs
native duration, controller, quickslot and save/reload qualification.

Keep the established food preparation loop and exhaustion assistance. Preserve
the best-status retention rule and consumption snapshots. Do not reduce stamina
regeneration by another 20% while increasing costs and enemy pressure. At
Crucible, general stamina cost and dash cost already multiply to 1.43 before
native difficulty and other equipment effects, or 1.573 with Survival's
stamina multiplier included, for an otherwise neutral cost composition.
Cost reductions and refunds need the source-level qualification below.
Positive combat-only stamina regeneration scaling belongs in Custom,
with out-of-combat recovery and native locks preserved.

Native stat tweaks do not all multiply sequentially. TweakSystem evaluates each
ordinary same-priority tweak against the group's entering value, then sums its
delta; explicit Override operations have separate precedence behavior.
Steel and Bone's mana/stamina usage tweaks use Multiply priority, while the
native difficulty applies a Multi operation at later Override priority. A
hypothetical x0.50 cost effect sharing Multiply priority with our x1.10 yields
x0.60 at that group, not x0.55. A x0 effect there plus our x1.10 yields x0.10,
so increasing our setting can move an additive-cancellation threshold. These
are composition examples, not evidence of an obtainable zero-cost loadout.

Ordinary spell costs then use the resolved item cost, ManaUsageMultiplier and
missing-requirements multiplier. Mana usage is bounded at zero, with no positive
minimum on the traced route. A genuinely zero resolved item cost or final usage
still gives zero spending; percentage penalties do not impose a floor. Native
attribute/proficiency soft caps curve individual contributions rather than
clamping every final equipment/perk total. Stamina usage is a plain unbounded
Stat, and its negative-change hook has broader scope than attacks alone.
Record item cost, final usage stat, affordability and actual debit separately.
Dash checks preliminary affordability before general usage scaling at debit;
test near-empty stamina and exhaustion rather than inferring behavior from
the nominal x1.573 example. No new minimum-cost rule is proposed by this finding.


Summons progression and convenience
----------------------------------

Retain Host Resolve as the default anti-army system. Do not additionally reduce
all summon damage, raise all damage to summons, and increase reservation.
Summons already contribute to player-owned damage processing, and player
defense changes can alter how safely the summoner supports them. Measure one,
two, four and eight effective bodies, dependent creatures, and encounters with
multiple enemies. Include a summoner who actively casts versus one who only
waits; an army should not erase major-enemy action opportunities.

Current Host Resolve protects survival/control, not the number of independent
attacks an army can make. If the army still deletes bosses, first trace
high-tier servant abilities and the shared control loop. Add an optional
summon-damage scalar with default 1, but do not use an unmeasured default nerf
to conceal an integration defect. Soul and Service's admission resources and
native mana reservation must not be treated as the same system.

Native NpcHeroSummon subtracts graph-supplied manaExpended from MaxMana and
records a separate reservation total. It does not independently recompute the
ordinary spell-usage factor. Trace how each summon graph supplies that amount;
do not confuse ReserveManaCostUnit's refundable skill payment with persistent
summon reservation. Hero.ManaRegen uses available MaxMana for its percentage
component, so reservation can reduce both the available shield/spell pool and
percentage-based recovery. This is another reason to measure reservation changes
before considering a combined package of additional summon penalties.

Keep character XP and practice rates from the current presets. The four XP
controls cover distinct entry points, not every possible character-XP award:

| Reward route | Native composition relevant to the preset |
| --- | --- |
| Kills | Mod scaling and positive-reward floor precede KillExpMultiplier, the under-level-enemy adjustment and applicable global ExpMultiplier. The under-level comparison uses template ExpLevel, not measured combat strength. |
| Quests/objectives | Mod scaling applies to the generated reward. The hero XP hook cancels the global NG+ factor here; tiered rewards have separate NG+ reward-level growth, while the ordinary custom-points route returns before that calculation. |
| Discovery | Scales a percentage of the current next-level XP requirement, with native rounding; bypasses global ExpMultiplier. |
| Proficiency-level awards | Also scales a percentage of the next-level requirement and bypasses global ExpMultiplier. This reward is separate from practice earned toward the proficiency itself. |
| Proficiency practice | Event-derived practice is multiplied by the mod practice factor and native ProfMultiplier, then accumulates against proficiency-level thresholds. Practice 1.00 does not guarantee equal practice per encounter: eligible weapon hits use actual health loss, while summons, blocking, movement and crafting have other inputs. |

The native global NG+ XP factor is 3 * sqrt(cycle), with 1 in NG0, but is not
a universal multiplier across this table. Enemy rewards can also change before
that factor. Percentage awards undergo coarse native rounding, so a 30% setting
reduction need not produce exactly 30% less final XP on each award.

Lower character XP delays level-granted attributes and talents relative to
independently advancing proficiencies and equipment access. A lower hero level
can also retain more XP from the same enemy template and can reduce Tenacity
within its rising hero-level curve; that curve plateaus at level 35.
Consequently, slower leveling is not a
uniform difficulty increase. Record attributes, talents, proficiencies, resolved
armor load tier and gear at both act milestones and matched hero levels. If
overleveling remains the cause after equipment fixes, adjust the responsible
reward route, not all XP and proficiency at once. Do not add a compensating
Tenacity or practice change without demonstrating the resulting campaign gap.

Keep default prices, weights, requirements and bonfire access. Existing crime
fines remain, but test faction escalation independently: they can cross native
unforgivable-crime thresholds. Do not further raise fines to simulate scarcity.
Legendary lore is not a numerical character-level formula, and a requirement
in every attribute can encourage generalization rather than specialization.
Native requirements also have a threshold effect beyond damage/armor penalties:
ItemSkillsInvoker requires the hero's non-magic equipment to meet requirements
before invoking its equipped skills. Crossing below the threshold while equipped
invokes their unequip lifecycle; meeting it again invokes equip. Magic items are
exempt from this particular gate, not necessarily from their other penalties.
Requirements use modified attributes, so temporary bonuses and their expiry
matter. A global 50% increase could switch off equipment passives as well as
delay access. Preserve this native behavior and verify it when offering a Custom
requirement multiplier; do not add a new gate or silently treat unmet requirements
as only a small stat penalty. The exact serialized penalty coefficients remain
unverified and must not be inferred from source initializers.


Acquisition and build-payoff audit
---------------------------------

Before freezing Perceval's numbers, establish each piece's practical earliest
and typical acquisition, prerequisite combat/quests, purchase or loot route,
upgrade materials and costs through +7, and attribute-investment cost. Include
temporary stat boosters and any route that bypasses the nominal obstacle.
The user's Act 2 report is evidence about that playthrough; the extracted T5
template path does not establish a universal acquisition point.

Trace upgrade benefits and costs separately. ItemStats applies growth using
internal item level, including the NG+ bonus; the sharpening interface uses
displayed level for its cost curves and ingredients. The currently traced NG+
money and cobweb upgrade-service multiplier methods return 1 for every cycle.
This does not establish equal practical affordability: serialized cost curves,
income, materials and access still need qualification. Do not infer an upgrade
cap, unlimited upgrades or a campaign cost from the level-stat type alone.

Weight reduction uses a separate WeightLevel and service/configuration. Native
armor load tier uses current equipped armor weight relative to EncumbranceLimit,
with ArmorWeightMultiplier; it is not fixed by an item's template label. Armor
proficiency moves most load-tier effects toward the next lighter tier, excluding
the dash-count effect and overload. Relevant talents can also reduce mana costs
or remove the heavy-armor stamina-use increase. Steel and Bone's physical armor
bonus follows the resolved load tier. Thus upgrades, weight reduction, carrying
capacity, proficiency and talents must be recorded together: a strong defensive
set does not necessarily retain its initial mobility/resource costs. Consumable
inventory weight is not part of this equipped-armor sum, so heavier potions do
not directly restore those armor costs. These are build-payoff checks, not a
proposal to nerf weight reduction or armor training.

Compare complete loadouts obtainable with similar effort, not simply items
with the same tier label. Record foregone armor slots, offensive bonuses,
regen, mana for spells/summons, weight and active defense. Test partial sets,
mixed sets and the strongest replacement after Perceval is reduced. If the
best passive loop merely moves to another coat or conversion item, the package
has failed the substitution check. If access is the only problem, distinguish
it from the item's intended endgame payoff before proposing any quest/loot edit.
No acquisition-route rewrite is authorized by this plan.

The broader audit must retain the following unresolved cases, rather than
treating a single Perceval correction as a top-to-bottom gameplay verdict:

| Area | Evidence or qualification still required | Default response |
| --- | --- | --- |
| Perks and attributes | Map high-value cost reduction, critical, attack-speed, spell-strength and regeneration effects through native soft caps and final stat composition. | Fix a demonstrated route or source; do not cap every final stat. |
| Upgrading and crafting | Compare growth of base damage, proc coefficients, rewards and upgrade-material access by campaign stage and NG cycle. | Keep useful upgrades; correct compounded outliers. |
| Physical builds | One/two-handed, dual wield, unarmed, heavy/shield and light mobility, including mixed-hand native predicates. | Preserve distinct defensive and offensive costs. |
| Archery | Current bow/arrow/item corrections plus velocity, draw/refund behavior, criticals and weak spots. | Measure the combined current pass before further damage reductions. |
| Magic | Ordinary casting, ongoing Absorption, blocking staff, shield conversions, status/proc and Blood Magic interactions. | Separate paid active defense from passive protection; preserve viable resource cycles. |
| Sustain | Lifesteal, retaliation, regen, absorption, on-hit returns and damage-to-resource conversion under realistic incoming hits. | Correct negligible-cost self-sustaining loops, not all recovery. |
| Control | Freeze, stagger, poise break, parry, force and source alternation, including summons. | Preserve earned openings; qualify any shared restriction against specialist play. |
| Summons | Admission, reservation, ownership, effective bodies, damage/control action economy and crowd relief. | Keep current Host Resolve; isolate a residual bypass before extra penalties. |
| Enemies and matchups | Current metadata, resistances, immunity routes, mixed packets, group composition and late native threats. | Preserve clear counters and secondary answers; no preset-exclusive taxonomy. |
| Consumables | Poisoning net benefit, food, duration modifiers, bought/crafted supply, cure routes and UI behavior. | Preserve emergency recovery; close demonstrated bypasses. |
| Economy and progression | Reward income, repeatable farming, acquisition costs, proficiency-to-character XP, crime escalation and late level distribution. | Keep current rates initially; target a proven source rather than universal grind. |
| Lifecycle and integrations | Borrowed heroes, ownership changes, config transitions, current/legacy items and companion mods. | No duplicated adjustments, saved-stat mutation or refresh refills. |

This ledger makes evidence gaps explicit. Static routes have been inspected
across the mod; acquisition, every build combination, and a complete campaign
have not been played or verified during this review.


Custom controls and the feedback request
---------------------------------------

Use visible numeric values, units, bounded ranges and neutral defaults for
optional restrictions. Split currently coupled levers before adding a fourth
preset. Put frequently useful combat settings first and the optional economy
and logistics surface behind Advanced. Clearly label new planned controls;
many below do not exist in 4.6.2.

| Requested change | Default decision | Personal configuration support |
| --- | --- | --- |
| Half Mana Shield from every source | Target Perceval first; no global default cap | New optional shield effectiveness 0.50 with excess retention 1 halves the native effective total. Halving each uncapped source is a different, unqualified feature. |
| 10% less player damage | Keep 0.85 on Crucible | New independent outgoing multiplier; 0.765 reproduces 10% less than today's Crucible. |
| 10% more enemy damage to player | Use 1.20 | New independent incoming multiplier; 1.265 is 10% above today's 1.15. Scope hero damage consistently with the present route. |
| 25% more damage to summons | Default 1 | New owned-summon incoming multiplier 1.25, hostile combat only. |
| 15% less summon damage | Default 1 | New additional owned-summon outgoing multiplier 0.85, applied exactly once with existing player-owned rules. |
| 10% more reserved mana per summon | Default 1 | New native reservation multiplier 1.10; exclude non-mana services and document integration ownership. |
| Enemy health +10% | Native | Optional enemy maximum-health multiplier 1.10 with reversible runtime ownership. |
| Enemy stamina +20% | Native | Optional maximum-stamina multiplier 1.20; do not confuse capacity with poise or control immunity. |
| Enemy stamina regeneration +10% | Native | Optional positive enemy stamina-regeneration multiplier 1.10. |
| Enemy mana and regeneration +10% | Native | Separate optional capacity and positive regeneration multipliers, both 1.10. |
| Player mana regeneration -10% | Use proposed sustain redesign | Existing combat mana control; multiply the chosen baseline by 0.90. Out-of-combat restriction is not a preset feature. |
| Player stamina regeneration -20% | Native | New positive combat stamina-regeneration multiplier 0.80. |
| Stamina use +10% over old Crucible | Keep 1.10 | New independent stamina-use value 1.21 gives that ratio with neutral other tweaks; same-priority reductions can change the actual ratio. |
| XP -15% over old Crucible | Keep 0.70 | Existing four XP controls at 0.595. |
| Practice XP -20% | Keep 1 | Existing practice XP control at 0.80. |
| Potion window 20 seconds | Adopt for Crucible | Existing window setting at 20, with accurate description. |
| Poisoning severity +20% | Keep present drain | New resource/utility drain fractions 0.36/0.18. |
| Food and potion weight +500% | Native | Separate optional food and potion weight multipliers 6.0. |
| Arrow weight +200% | Native | Optional ammunition weight multiplier 3.0. |
| Disable bonfire stash | Keep access | Optional bonfire-only restriction; retain town/home stash access and withdrawals through those routes. |
| 99 armor gives 60% protection | Keep ordinary curve | New K setting 66 gives 99/(99+66)=60%; K=57.5 from a 15% increase would instead give about 63.3%. |
| Enemy speed/ferocity +5% | Keep current eligible movement and recovery | Existing eligible movement at 1.155 for 5% above 1.10; independent attack recovery if wanted. No generic animation-speed or AI-aggression slider. |
| Material intensity +15% | Keep 1.35 | Existing intensity 1.5525; explain that weaknesses also become stronger and immunity is not a percentage. |
| Buy prices +30%, sell prices -60% | Native | Separate new buy/sell multipliers 1.30/0.40. |
| Equipment requirements +50% | Review exceptional items, no global default | New requirement multiplier 1.50; ceil each positive native requirement, preserve zero and native equip penalties. Thus 5 becomes 8 and 6 becomes 9. |

Weights in the request mean increases, not final percentages: +500% is x6,
and +200% is x3. Buying at x1.3 and selling at x0.4 increases the sale-funded
purchasing burden by x3.25. Explain these consequences without presenting the
entire requested stack as a recommended configuration.

The distinction in shield scaling matters when sources exceed the native cap:
140% of uncapped contributions becomes native 100%, then 50% with the optional
multiplier; halving the sources first would yield 70%. Do not promise the
latter result with a final-stat setting. Current regular King Arthur pieces
confirm the commenter's 5/6 example: STR/DEX/SPIRIT/PER/END/PRACT requirements
are 6/6/6/5/6/5 on each piece. The optional requirement rule gives
9/9/9/8/9/8, but the data does not establish that those are better defaults.

Prioritize controls required by the first package: independent damage and
supporting values, player/hostile arrows, and exact equipment-tweak behavior.
Then add the qualified personal controls and only the experiments supported by
their evidence gates. Do not build every speculative mechanic before testing
the smaller package. Candidate experimental controls include shield and
critical knees/retention, armor K/cap, late Tenacity/relief, poison drain and
poisoned-use interval.
Keep existing control ranges where compatible. New ordinary multipliers should
start with bounded 0.25-2 ranges, shield effectiveness/retention and protection
fractions 0-1 with a protection cap no higher than 0.95, armor K 25-100,
late bonus 0-0.30, late full level 36-70, recovery interval 0-10 seconds, and
weights 1-10. Use semantic validation where one value depends on another.
These are proposed UI ranges, not permission to change existing ranges blindly.

Then add optional summon/resource controls and economy/logistics controls as
separate, qualified work. Missing hooks must not result in displayed settings
that do nothing. Capacity changes preserve the resource fraction on actual
configuration/eligibility transitions, never heal repeatedly on refresh, never
alter stored NPC templates, and reconcile safely on unload. Enemy capacity and
regeneration controls use qualified hostile eligibility and exclude owned
summons and unrelated allies. Reconcile allegiance and ownership changes
without layering enemy and summon adjustments or granting a refill.
Price and weight
previews must match transactions and encumbrance. Bonfire access restriction
does not delete, move or make stored items permanently inaccessible. Requirement
changes must refresh equipped-item warnings and native penalties consistently.

Provide one documented personal Custom recipe rather than a fourth named
difficulty. For the commenter's requested slower progression, XP 0.595 and
practice 0.80 are trial values relative to current Crucible, not validated
campaign tuning. Trial each independently before combining them. Poison drains
0.36/0.18 and summon adjustments require separate net-benefit/resource checks;
do not bundle them into the first trial. Add the requested economic/logistics
restrictions individually.
Mark controls awaiting implementation, and offer no downloadable config that
pretends they already work.

All numeric balance settings added to the named matrix must participate in
applied-preset detection: selecting a template writes its full values; editing
one selects Custom; selecting Custom changes nothing. Optional economy and
logistics values should also reset to their neutral named values when a named
preset is deliberately reapplied. Existing independent system toggles,
diagnostics and presentation stay independent; show disabled systems clearly
when recording a test configuration. Do not silently reset personal controls
at startup or disguise a modified ruleset as the reference Crucible setup.


Iteration and stress review
---------------------------

The first candidate was a broadly harder Crucible: outgoing 0.80, incoming
1.25, increased enemy pools, slower resources, slower progression. Reject it.
Enemy health x1.10 with damage x0.90 alone extends time to kill by 22.2%, before
all other interactions, and does not prevent an optimized character from
remaining functionally invulnerable.

The second candidate changed equipment and sustain. A subsequent candidate
added global shield/critical/armor caps, a late Tenacity tail, reduced counter
relief, shared control recovery and poisoned-drink intervals. Those are concrete
experiments, but the second-pass native/Requiem review found insufficient
evidence to make them a single default package. A plateau or a theoretically
possible loop is not a measured campaign failure.

The revised first package is the matrix above. After confirming the user's Survival
baseline, reduce the candidate incoming values to 1.00/1.10/1.20 rather than
1.05/1.15/1.25. Survival already contributes a large incoming multiplier and
more attack slots. Retain outgoing 0.85 on Crucible,
give unshielded casters more room, narrow Perceval's passive shield and offensive
growth, and make incoming pressure and potion decisions meaningful. Keep
enemy movement/attack recovery and other resource settings at existing values while those systems
change. Lower added weak-spot rewards and player-arrow assistance so harder
presets do not hand optimized ranged builds compensating advantages.

Stress-review conclusions:

- A low-shield early caster gains regeneration; it does not suffer a blanket
  shield halving. Check the higher incoming pressure against low health.
- A full Perceval user keeps substantial absorption and dual-wield identity,
  but takes meaningfully more health-directed damage and has slower melee-bonus
  growth. The set's acquisition cost and substitute loadouts must still justify it.
- An ordinary noncritical build retains damage and normal skill development;
  it is not charged for a critical-stacking outlier.
- A high-crit archer retains existing equipment corrections. Test that baseline
  and the smaller weak-spot bonus before activating another diminishing-return rule.
- Heavy armor retains its normal curve and role; only extreme stacking would
  reach a lower cap if that experiment were enabled. Low incoming hit size plus
  flat reduction remains a separate
  interaction to measure, not a claimed solved problem.
- A controller retains earned openings. Test whether source rotation actually
  grants low-cost permanent lockdown before changing native stagger or parry payoff.
- A summoner keeps viable small groups; large-group tests must establish whether
  current capped Tenacity contains the extra independent attacks and control.
- Extremely fast regeneration, leech, proc chains and unlimited NG+ remain
  explicit stress cases. Do not call the revision balanced because its formulas
  are monotonic or its contracts compile.


Implementation order and acceptance
-----------------------------------

1. Freeze a read-only baseline record: game build, mod/source state, exact
   config, base-game difficulty, soft-cap setting, NG+ count, other mods, hero
   stats, equipment internal levels, perks, summons and representative saves.
   Preserve existing working-tree changes. Record current versus legacy items.
   Record resolved damage contributions, item costs, final usage stats,
   regeneration uptime and actual resource deltas; nominal preset values alone
   do not describe an optimized loadout.
2. Split the coupled settings with matching native UI and recovery behavior.
   Establish the baseline gameplay comparisons and acquisition ledger before
   changing more values; do not treat old test rows as passes.
3. Implement the targeted Perceval shield/growth and regeneration changes as
   separately comparable experiments, then the first-pass preset adjustments.
   Validate each and their combined result. Exact
   source identity, reversibility and tooltip correctness precede tuning.
4. Complete late-campaign and NG+1 comparisons. Only if a documented failure
   survives the first package, qualify the narrow correction or relevant
   conditional experiment. Each requires its own baseline, substitution test
   and ordinary-build check. No automatic promotion of the full experimental
   package. If fights become slow, revisit the responsible change rather than
   adding damage back through a blanket buff. Do not call step 3 alone the
   completed late-game rebalance.
5. Add the personal-control extensions independently; first summon/resources,
   then economy/logistics. Update overlap detection and integration tests.
   Their absence must not delay core balance evidence, but do not call the
   requested personal-control work complete until its supported subset is clear.
6. Update owning design contracts, packaged help and smoke expectations only
   after decisions are accepted. Publish or deploy only under separate release
   authorization and after the required evidence is available.

Changing meanings or replacing PlayerDamagePressure/SupportingPressure needs
a schema reset with the established backup and typed recovery policy. Preserve
compatible explicit custom values; do not invent a broad migration or interpret
one old symmetric setting as two independently chosen preferences. Keep schema
baseline rules, default-change explanations and public setting identities
explicit. Reuse the current preset startup ordering and deferred UI refresh.

Respect actual existing gates: Tenacity currently has its own Enabled/Tenacity/
borrowed-hero gates, separate from Difficulty Modifiers. Materials have their
own controls. New systems need explicit documented owners, exact disable
behavior and no secret dependency on the selected preset name. Temporary
borrowed heroes remain native throughout capture/restore, including removing
owned tweaks before capture. Changing config must not rewrite saved item or
enemy bases.

Run affected production-method harnesses for difficulty, combat, equipment,
armor, encounters, summons, progression and presets, plus shared config
recovery/preservation contracts and the canonical compile when code changes.
Existing tools live under [tools](../tools). New mechanics need meaningful
boundary, mixed-source and lifecycle cases, not tests that only restate constants.
No application build is required for this planning document.

Gameplay sampling must cover levels approximately 5, 15, 25, 35, 45 and 55,
plus actual act transitions and at least one supported NG+ cycle. Use at least
three repeatable encounters per stage: an ordinary group, an elite/mixed group,
and a major enemy with meaningful mechanics. Include melee/light, melee/heavy,
shield, dual wield, archer, pure caster, status, summoner, and current unarmed
builds; test both competent ordinary equipment and optimized legal equipment.
Use repeated runs with comparable tactics, and record failed attempts rather
than selecting only successful runs. Reduce the full cross-product by using
Crucible for every stress build and matched representative builds on the other
two presets; do not omit early-game checks on the easier presets.

| Acceptance area | Proposed release criterion |
| --- | --- |
| Sustained campaign pressure | Late-stage contemporary elite/boss encounters do not consistently collapse to less than half the meaningful engagement of the matched midgame reference without an identifiable counter/build investment. Old weak enemies may become easy. |
| Enemy opportunities | Use two meaningful action opportunities as a screening target for representative major fights against ordinary peer builds, not a universal minimum. Investigate low-cost zero-action locks across unrelated contemporary enemies; earned specialist counters, finite burst, scripted phases and overleveled fights can legitimately finish faster. Never force a boss survival window. |
| Sustain | Optimized Perceval/regen/leech builds cannot repeatedly trade into a contemporary elite for 30 seconds with nondecreasing health and mana, no defensive actions and no meaningful consumable expenditure. Weak enemies and deliberate active tanking are separate cases. |
| Burst and scaling | Flag repeatable same-tier optimized sustained output above roughly twice a competent comparison build for source review; allow earned short burst and correct counters. Do not enforce this ratio with runtime damage matching. |
| Fight length | As a screening range on the reference setup, ordinary peer enemies should usually resolve in seconds and representative nonscripted major fights in roughly 45-120 seconds. Repeated multi-minute simple fights require review; mechanics, earned burst and specialist counters determine exceptions. Never use a runtime minimum duration. |
| Recovery and fairness | Properly equipped ordinary builds have usable attack/defense/recovery cycles, visible counterplay, and no new unavoidable routine one-hit deaths. Successful play still conserves resources. |
| Resource composition | Verify same-priority reductions, zero/near-zero costs, final mana/stamina usage, dash affordability versus debit, casting/regen-lock uptime, direct refunds and graph-supplied summon reservation. Compare poisoning's authored budget with actual stamina loss. |
| Progression and equipment costs | Compare both campaign milestones and matched hero levels; record attributes, talents, proficiency, internal/displayed upgrade level, weight reduction and resolved load tier. Verify requirement-dependent passives across temporary stat changes and save/reload. Do not assume equal level or item tier means equal investment. |
| Consumables | First emergency drinks work; two safe same-class drinks behave as documented; poisoning does not create a reproducible negligible-cost sustain advantage. If the interval experiment is adopted, mixed/utility routes cannot bypass it or consume a blocked item. |
| Acquisition and substitution | Perceval remains a worthwhile specialist reward at comparable acquisition/upgrade cost; partial sets and its strongest replacements do not simply reproduce the same broad passive dominance. |
| Summons | One summon remains useful; 2/4/8 bodies, child summons, mixed groups and idle summoner tests do not bypass control or damage rules. Native and Soul and Service ownership remain distinct from unrelated allies. |
| Configuration | Every new control has a real effect, an exact neutral state and a matching display. Template selection, Custom edits, save/reload and recovery behave consistently. |
| Compatibility | Survival is the calibration baseline; verify Normal and Hard as secondary stacks, native soft caps, borrowed heroes, Blood Magic Expansion, Soul and Service and Versatile Weapons, relevant UI, and explicitly overlapping difficulty mods. No duplicated reductions/refunds. |
| Lifecycle | No health/resource refill on repeated refresh, double soft-cap application, persistent saved-stat mutation, timer progress during pause, stale ownership or scene/save references. |

These are acceptance targets and investigation triggers, not measured results
or universal fixed encounter times. Current [TEST-MATRIX.md](TEST-MATRIX.md)
remains the source of recorded in-game outcomes. The final balance claim needs
campaign evidence, not only this plan, arithmetic, compilation or startup logs.


Evidence and review record
--------------------------

Live item/status bindings were extracted read-only on October 12 from the
installed build 25629220. TG.Main.dll SHA-256 was
`57E9FBE5659B25539FDCF1A734F0C5CDE277FEDF36EEA6FEACB237855C69EE2A`.
The matching retained decompile is under
`.codex-temp/decompiled/TG.Main-steam-25629220` at the repository root.
Important native routes are HealthElement.HandleManaShield and
GetLifeFromLifesteal, Hero.ManaRegen/PredictedManaRegen,
VStatsSummaryUI, CharacterStats.ManaShield, Item.ModifiedLevelWithoutNewGamePlus,
NewGamePlusSystem.CalculateBonusItemLevelValue, CharacterInventoryExtension.IsDualWielding,
BuildupStatus.Decay, StaggerBehaviour, PoiseBreakBehaviour and Difficulty.

Reproducible inspection scripts, exact item paths/GUIDs and extracted bindings
are intentionally retained in ignored `.codex-temp/percival-balance-20261012`.
They are research evidence, not production inputs. The current Perceval, Arthur,
shield peers and poisoning findings above are summaries of those extracts;
template presence alone does not establish availability in a particular save.

A separate read-only consistency review checked the live-item findings,
formulas, Survival stacking, NG+ mapping and implementation boundaries. Its
corrections are incorporated: native-capped versus uncapped shield semantics,
fist/mixed-hand dual wield, poisoning persistence, and hostile-only optional
resource adjustments. The earlier algebra review covered the candidate formulas across
shield and critical ranges, armor through 10,000 points, levels 1-80, five
eligible Tenacity classes, 0-9 summons and 0-6 additional enemies. Bounds,
monotonicity and the reported arithmetic passed. These are mathematical checks
of proposals, not execution of the proposed production code or gameplay tests.

The second pass additionally traced the Absorption skill archive and its macro,
SpendManaCostUnit, native NG+ armor loss and class stat maps, and the current
Requiem encounter/changelog guidance. The Absorption graph extraction is
retained beside the other scratch evidence as trace_absorption.py and its JSON
outputs. These findings moved broad caps, automatic late scaling and new timers
out of the first-pass defaults and added acquisition/substitution qualification.
They do not establish final encounter balance or the serialized live
GameConstants regeneration coefficient.

The next interaction review traced DifficultyObserver, Damage.GetStatModifiers,
TweakSystem/StatTweak/CompoundStat, RawDamageData, DamageOutcome,
VHeroController.UpdateStats, CharacterStats.OnStaminaChangeHook, MagicUtils,
StatEffect and NpcHeroSummon. It corrected universal outgoing-difficulty
arithmetic, cost-tweak composition, NG+ armor ordering, actual lifesteal basis
and poisoning stamina deltas. No additional tuning lever followed from those
findings; they refine the existing candidates and their tests.

The progression/equipment pass traced ItemRequirementsUtils,
ItemStatsRequirements and ItemSkillsInvoker (requirement checks and equipped-skill
lifecycle), ItemStats, SharpeningUI, WeightReductionUI and ArmorWeight (growth,
service costs and resolved load effects). It also traced DifficultyOverhaul's
XP entry points, ProficiencyStats, ProficiencyEventListener, HeroDevelopment,
Hero.ChangingStatXp, NpcElement.DeathNonCriticalFunctions, NpcTemplate and
QuestUtils. These establish distinct practice/character-XP routes and qualify
global NG+ XP claims. They do
not establish serialized reward/cost curves, practical acquisition costs or
campaign-level distributions. No new preset penalty was added from this pass.

The installed ApplicationScene in level1, path ID 327, references GameConstants
at resources.assets, path ID 51756. The read-only header/reference extraction is
retained as inspect_scene_constants.py and constants-location.json in the same
scratch directory. The selected asset is identified, but its complete serialized
schema is unavailable to the current parser: only the header decodes. Neither
the live mana-shield regeneration coefficient nor hit-lock duration was verified.
Keep the coefficient assumption explicit and capture those values during
runtime qualification or a correctly decoded asset inspection.


Decision
--------

Proceed with three presets calibrated primarily on Survival. Start with exact
Perceval passive-shield and melee-growth corrections, shield-regeneration
interaction, and the first-pass preset matrix. Require acquisition, substitute
build, late-campaign and NG+1 evidence before declaring the rebalance complete.
Fix any remaining demonstrated sustain, control or damage outlier at its
responsible route. Broad caps and timers remain conditional experiments.

Crucible must retain pressure from relevant late threats while allowing old
enemies and well-countered encounters to become easier. Preserve worthwhile
specialization and rewards. Support scarcity and grind preferences through
real, independent Custom controls.
Do not add Inferno, inflate every enemy pool, halve every shield source by
default, or use slower progression as a substitute for fixing dominant builds.
