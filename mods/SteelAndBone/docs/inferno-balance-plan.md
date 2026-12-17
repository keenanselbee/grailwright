Steel and Bone Inferno and Preset Balance Plan
==============================================

Implementation checkpoint: October 20, 2026. The research baseline was local
4.7.1, schema 34. Version 4.8.0 implements Inferno, the revised 52-value matrix,
and shared talent corrections with schema 35. Gameplay calibration remains open.
The user requested a comprehensive plan, welcomed substantial changes, and asked
for independent judgment from the mod, native game, and video evidence.

Add Inferno above Crucible, correct shared damage and sustain outliers, and make
the ladder primarily increase combat pressure and the value of preparation.
Keep ordinary melee, magic, archery, and summons rewarding throughout a normal
campaign. Preserve discovery, skill development, and practical access to supplies.
The reviewer's configuration is a valuable reference experiment; the recommended
matrix below is independently chosen and deliberately differs from it.

Revision rationale: the first plan weighted the demonstrated configuration too
heavily and propagated its penalties into the lower presets. Source review shows
that late armor-derived damage, full-bar stamina refunds, and overkill returns
need specific treatment. Global penalties can leave those advantages intact while
making ordinary builds weaker. This revision prioritizes those shared changes,
keeps armor K50, normal practice, native requirements, and bonfire storage, and
reduces stacked summon and logistics penalties. All recommended values remain
calibration candidates, not newly playtested results.

Accepted progression revision: retain current Tempered/Hardened/Crucible
character-XP multipliers at 0.90/0.80/0.70 and extend the ladder to 0.60 for
Inferno, uniformly across kills, quests, exploration, and skill-level awards.
Skill practice remains 1.00 throughout. This supersedes the earlier proposal
to increase quest and finite milestone rewards.

Final review: the 52-setting matrix matches the current source's governed set.
Tempered changes no preset values; Hardened changes three logistics values;
Crucible changes eight sustain/logistics values. Shared talent corrections are
separate and can affect all presets. The design direction and XP policy are
implemented in 4.8.0; exact numerical balance and live talent behavior still
require the gameplay qualification gates below.

This plan supersedes the three-preset-only recommendation in the
[October 12 campaign plan](campaign-balance-plan.md). Retain that plan's native
research, release history, and unfinished acceptance work. The
[difficulty contract](steel-and-bone-3.0-difficulty.md) and current source describe
implemented behavior. The subsequent explicit user request authorizes mod
implementation, normal release finalization, and live Nexus file and description
publication, with credit to Alexandrious1. It does not authorize Git commits or
pushes. Publication is a first calibrated candidate, not a completed campaign
balance pass; the test matrix records unrun gameplay separately.


Evidence and interpretation
---------------------------

The sources establish different things:

| Evidence | What it establishes | Limit |
| --- | --- | --- |
| October 12 public feedback, supplied in the new attachment | Original goals, Perceval +7 dominance, proposed broad restrictions | Several suggestions precede the 4.7 changes and were never claimed to be implemented tests |
| Later public feedback in the same attachment | The tester's Custom experiment and reasons for economy, weight, requirements, and XP changes | Relative percentages are not an exact configuration; some descriptions conflict with later values |
| Supplied private conversation and two full config snapshots | Exact intermediate schema-34 settings and subsequent corrections | The two original attachments are byte-identical copies, not two independent reports; one contains two different config revisions |
| [October 19 feedback video](https://www.youtube.com/watch?v=DLXHm3S7p88) | Spoken assessment, displayed config, selected character/perk screens, and example encounters | One legacy character and mod stack; no matched baseline or complete campaign comparison |
| Current mod source and matching native inspection | Implemented formulas, hooks, eligibility, and configuration contracts | Static correctness and arithmetic do not establish encounter enjoyment or campaign pacing |

Video review used the automatic English transcript and selected frames, not a
continuous frame-by-frame combat measurement. Timestamped observations:

| Video point | Observation |
| --- | --- |
| [1:42](https://youtu.be/DLXHm3S7p88?t=102) | Economy, carrying limits, and equipment access are intended to make preparation matter. |
| [4:10](https://youtu.be/DLXHm3S7p88?t=250) | Displayed food/potion/arrow weights are 4/9/4; requirements 1.5; prices 1.3/0.7. |
| [12:30](https://youtu.be/DLXHm3S7p88?t=750) | Enemy regeneration 1.5, player combat regeneration 0.8, shield effectiveness 0.7, and armor K65. |
| [17:55](https://youtu.be/DLXHm3S7p88?t=1075) | Displayed attack recovery is 0.75; the later forum message says 0.70. |
| [19:15](https://youtu.be/DLXHm3S7p88?t=1155) | Tenacity 1.35; kill/quest/discovery/proficiency-level/practice XP 0.6/0.6/0.9/1/0.7. |
| [22:15](https://youtu.be/DLXHm3S7p88?t=1335) | Level 42, raw armor 85.9, stamina 108, displayed regeneration 100.92/s, attack speed 189%, and shield 35%. |
| [22:27](https://youtu.be/DLXHm3S7p88?t=1347) | Legacy attributes and later-area rewards complicate the Act 2 comparison. |
| [33:14](https://youtu.be/DLXHm3S7p88?t=1994) | The Best Offense shows 40% armor-derived melee damage, with 60% next rank. |
| [35:44](https://youtu.be/DLXHm3S7p88?t=2144) | Rapid stamina recovery remains a concern; its source is uncertain. |

Use the displayed later values when reconciling differences, while distinguishing
a file shown in an editor from proof that every setting was loaded. K65 is
consistent with the separate equipment display: 85.9/(85.9+65) is about 56.9%.
The character-stat armor figure is raw points; the equipment percentage is not.
Base-game difficulty, exact running DLL, soft-cap settings, all third-party mods,
and the live resolved values still belong in a reproduction record.

Do not translate the reviewer's enthusiasm into a universal balance verdict.
Equally, do not discard this playtest merely because it is not a controlled study.
It supplies a credible candidate and concrete failure cases to reproduce.

Current mod owners for these comparisons are [PlayerArmor.cs](../src/PlayerArmor.cs),
[CampaignCombatOptions.cs](../src/CampaignCombatOptions.cs),
[CampaignLogistics.cs](../src/CampaignLogistics.cs),
[EquipmentBalance.cs](../src/EquipmentBalance.cs), and
[DifficultyOverhaul.cs](../src/DifficultyOverhaul.cs). The native event order,
skill graphs, and actual-health-based practice routes are retained inspection
evidence, not assumptions imported from another game's balance model.


Independent recommendation and reviewer comparison
--------------------------------------------------

The intended outcome is a demanding action RPG with earned build strength.
Inferno should punish poor approaches, create recovery decisions, and reward
matchups without making campaign length, hauling, or repeated skill practice its
main difficulty. An optimized dual-wield character with legacy attributes is a
useful stress case, but cannot set the baseline for fresh casters, two-handed
fighters, archers, or a first summoned companion.

The following comparison preserves the later displayed/reference values. It
does not relabel the reviewer's tests as tests of the recommendation. All other
Inferno settings retain the reference values in the full matrix below.

| Setting or decision | Reviewer reference | Recommended Inferno | Reason |
| --- | --- | --- | --- |
| Player damage dealt / taken | 0.70 / 1.30 | 0.80 / 1.30 | Keep threatening mistakes; fix damage bypasses before extending every fight |
| Armor K / shield effectiveness | 65 / 0.70 | 50 / 0.85 | Preserve armor investment; use modest shield pressure rather than three large stacked defense penalties |
| Stamina and mana usage | 1.20 / 1.20 | 1.15 / 1.15 | Native difficulty, dash cost, armor load, and recovery restrictions already compose |
| Combat stamina regeneration | 0.80 | 0.90 | Finite direct returns address the source of full-bar sustain; ordinary regeneration should still work |
| Player poise damage | 0.80 | 0.90 | Higher Tenacity and hostile regeneration already resist control |
| Enemy recovery / stamina regeneration | 0.75 / 1.50 | 0.85 / 1.25 | Increase opportunities while retaining exhaustion and punish windows |
| Summon outgoing / incoming damage | 0.70 / 1.50 | 0.90 / 1.00 | Global damage and Host Resolve already apply; preserve useful companion durability |
| Kill / quest XP | 0.60 / 0.60 | 0.60 / 0.60 | Extend the existing character-XP ladder consistently |
| Discovery / proficiency-level XP | 0.90 / 1.00 | 0.60 / 0.60 | Preserve the relative XP value of activities while slowing character growth |
| Proficiency practice | 0.70 | 1.00 | More attacks do not automatically replace practice lost when awards use actual health damage |
| Buy / sell prices | 1.30 / 0.70 | 1.15 / 0.85 | Keep economic decisions without nearly doubling sale-funded purchase burden |
| Food / potion / arrow weight | 4 / 9 / 4 | 2 / 4 / 1.50 | Moderate supply planning; ammunition is an ongoing attack cost, unlike melee supplies |
| Equipment requirements | 1.50 | 1.00 | Rounded all-stat inflation is a blunt access gate and can discourage specialization |
| Bonfire stash access | Disabled | Enabled | Keep combat difficulty separate from a transport preference; restrictive Custom remains available |

Keep the reviewer's stronger material intensity (1.50), incoming damage (1.30),
Tenacity (1.35), and existing upper-tier critical/parry, movement, archery, and
potion controls. These retain a distinct upper tier without turning every knob
further. Inferno extends the reduced character-XP ladder while sharing several
comfort/control rules with Crucible. Consistency means the same mechanics and understandable
steps, not a requirement that every setting become harsher at every step.

These exact replacement numbers are design hypotheses supported by composition
analysis. Neither the video nor the source establishes 0.85 recovery or fourfold
potion weight as an optimum. Weight must be judged from real inventory contents,
capacity, supply consumption, and expedition length. In particular, ninefold
weight is not automatically excessive when native units are very light. The
video's 116/239 carrying display is one snapshot, not a resupply-time study.


Preset identities and shared rules
----------------------------------

| Preset | Intended experience |
| --- | --- |
| Tempered | Accessible tactical combat; forgiving preparation and ordinary character growth |
| Hardened | Default tactical combat; regular resource and loadout decisions, with light supply pressure |
| Crucible | Demanding encounters and purposeful specialization, with workable hybrid builds |
| Inferno | Experienced-player combat pressure, stronger matchup demands, and limited excess supplies; ordinary campaign progression remains viable |

Against the current 4.7.1 templates, Hardened changes buying prices to 1.05,
selling prices to 0.95, and potion weight to 2.00. Crucible changes combat stamina
regeneration to 0.95, shield effectiveness to 0.90, hostile stamina regeneration
to 1.15, buying/selling prices to 1.10/0.90, and food/potion/arrow weight to
1.50/3.00/1.25. All other governed values on those existing presets remain
unchanged. Inferno is the new complete template shown below.

Hardened remains the default. Inferno must be explicitly selected. The initial
calibration target is base-game Survival with native attribute soft caps enabled,
NG0, and declared mod versions. Verify Normal and Hard separately. NG+1 is a
separate acceptance case, not a promise of fixed challenge over unlimited cycles.

All four retain the same material identities, item identities, control rules,
ownership checks, and counterplay. Keep native immunities, the existing elite
clamps, material/weak-spot Tenacity relief, borrowed-hero suspension, two safe
same-class potions, and useful out-of-combat recovery. Strong specialists may
outgrow old enemies. No adaptive player-DPS matching, minimum fight duration,
new encounter spawns, blanket AI replacement, or automatic enemy health scaling.

Progression need not change every value on every step. Inferno does not add
stronger player arrows or compensating precision rewards above Crucible. The
existing lower-tier weak-spot ladder remains an explicit tactical reward, not
proof that every individual value moves toward punishment. Matchup identities
remain shared. Independent system toggles and accessibility settings stay
independent; recorded preset tests must list disabled systems.


Complete proposed preset matrix
-------------------------------

All values are absolute settings, not additional changes on top of the current
preset. These 52 entries cover the current governed set. This is the recommended
candidate after shared mechanical corrections have been qualified; it is not
the reviewer's configuration. Isolate those corrections and compare both profiles
before choosing release values. None of the four revised profiles is playtested.
Current values can be reconstructed from `GetAppliedPresetValues` and
`TryGetAppliedPresetTuning` in [DifficultyOverhaul.cs](../src/DifficultyOverhaul.cs).

### Player combat and defenses

| Setting | Tempered | Hardened | Crucible | Inferno |
| --- | ---: | ---: | ---: | ---: |
| PlayerDamageDealtMultiplier | 0.95 | 0.90 | 0.85 | 0.80 |
| PlayerDamageTakenMultiplier | 1.00 | 1.10 | 1.20 | 1.30 |
| StaminaUsageMultiplier | 1.00 | 1.05 | 1.10 | 1.15 |
| ManaUsageMultiplier | 1.00 | 1.05 | 1.10 | 1.15 |
| CombatStaminaRegenerationMultiplier | 1.00 | 1.00 | 0.95 | 0.90 |
| CombatManaRegenerationMultiplier | 1.00 | 0.85 | 0.70 | 0.70 |
| ManaShieldEffectiveness | 1.00 | 1.00 | 0.90 | 0.85 |
| PlayerArmorCurveConstant | 50 | 50 | 50 | 50 |
| PlayerArmorProtectionCap | 0.95 | 0.95 | 0.95 | 0.95 |
| ArmorWeightPenaltyMultiplier | 1.00 | 1.05 | 1.10 | 1.10 |
| DashStaminaCostMultiplier | 1.00 | 1.15 | 1.30 | 1.30 |
| LightArmorMovementMultiplier | 1.00 | 1.025 | 1.05 | 1.05 |
| PassiveShieldProtectionShare | 0.08 | 0.08 | 0.08 | 0.08 |
| WeakSpotDamageBonus | 0.10 | 0.15 | 0.20 | 0.20 |
| PositiveCriticalDamageBonusMultiplier | 1.00 | 0.75 | 0.50 | 0.50 |
| PositiveParryWindowBonusMultiplier | 1.00 | 0.75 | 0.50 | 0.50 |
| PlayerPoiseDamageMultiplier | 1.00 | 0.95 | 0.90 | 0.90 |

### Matchups, enemies, and summons

| Setting | Tempered | Hardened | Crucible | Inferno |
| --- | ---: | ---: | ---: | ---: |
| MaterialRuleIntensity | 0.55 | 1.00 | 1.35 | 1.50 |
| VanillaAmplificationStrength | 0.00 | 0.35 | 0.70 | 0.70 |
| TenacityFactor | 0.75 | 1.00 | 1.25 | 1.35 |
| EnemyAttackSlotBonus | 0 | 1 | 2 | 2 |
| EnemyAttackRecoveryMultiplier | 1.00 | 0.95 | 0.90 | 0.85 |
| EnemyStaminaRegenerationMultiplier | 1.00 | 1.00 | 1.15 | 1.25 |
| EnemyMovementSpeedMultiplier | 1.00 | 1.05 | 1.10 | 1.10 |
| EnemyAwarenessMultiplier | 1.20 | 1.40 | 1.60 | 1.60 |
| PlayerArrowVelocityMultiplier | 1.10 | 1.10 | 1.10 | 1.10 |
| HostileArrowVelocityMultiplier | 1.10 | 1.30 | 1.50 | 1.50 |
| HostileArcherAimScatter | 1.50 | 1.25 | 1.00 | 1.00 |
| OwnedSummonIncomingMultiplier | 1.00 | 1.00 | 1.00 | 1.00 |
| OwnedSummonOutgoingMultiplier | 1.00 | 1.00 | 1.00 | 0.90 |

The video does not justify a movement or animation-speed increase beyond 1.10.
The phrase "ferocity" conflates movement, recovery, and attack opportunities.
Recovery modifies native attack-slot release delay, not a universal attack
animation or cooldown. Regeneration multiplies an existing positive hostile
stamina rate, not the maximum pool; zero remains zero. Preserve all movement
tier exclusions. Evaluate the reported self-exhaustion using actual enemies.

### Recovery and progression

| Setting | Tempered | Hardened | Crucible | Inferno |
| --- | ---: | ---: | ---: | ---: |
| PotionPoisoningWindowSeconds | 5 | 12 | 20 | 20 |
| ResourcePotionDrainFraction | 0.30 | 0.30 | 0.30 | 0.30 |
| UtilityPotionDrainFraction | 0.15 | 0.15 | 0.15 | 0.15 |
| FoodHealthRateMultiplier | 0.50 | 0.375 | 0.25 | 0.25 |
| FoodHealthDurationMultiplier | 4 | 4 | 4 | 4 |
| FoodStaminaPerSecond | 1 | 1 | 1 | 1 |
| PreventFoodUseInCombat | false | true | true | true |
| KillExperienceMultiplier | 0.90 | 0.80 | 0.70 | 0.60 |
| QuestExperienceMultiplier | 0.90 | 0.80 | 0.70 | 0.60 |
| ExplorationExperienceMultiplier | 0.90 | 0.80 | 0.70 | 0.60 |
| ProficiencyLevelExperienceMultiplier | 0.90 | 0.80 | 0.70 | 0.60 |
| ProficiencyExperienceMultiplier | 1.00 | 1.00 | 1.00 | 1.00 |

Retain current character-XP settings on the existing three presets and extend
their uniform 0.90/0.80/0.70 ladder to 0.60 for Inferno. Kills, quests, exploration,
and skill-level character-XP awards retain their relative value. The earlier
proposal to accelerate quest and milestone rewards is withdrawn.

Keep skill practice at 1.00: skills develop through use at their existing rate,
while their level-up awards grant the selected fraction of character XP. Native
weapon and summon practice uses actual health lost on the inspected routes, so
needing more hits against the same enemy health does not automatically offset
a practice penalty. Native eligibility and other practice sources differ.

For identical nominal awards, Inferno grants `0.60/0.70` of current Crucible's
character XP: approximately 14.3% less, requiring about 16.7% more equivalent
reward-producing activity for the same XP total. This is not a fixed increase
in campaign time: native scaling, rounding, encounter duration, and player choices
still matter. Record XP sources and levels at matched campaign milestones for
main-route and completionist runs. Lower hero level can also reduce level-scaled
Tenacity before level 35; slower leveling is not a monotonic difficulty control.
Verify its interaction with Inferno's higher Tenacity rather than assuming the
two increases compose uniformly throughout the campaign.

### Economy, logistics, and feedback

| Setting | Tempered | Hardened | Crucible | Inferno |
| --- | ---: | ---: | ---: | ---: |
| BuyPriceMultiplier | 1.00 | 1.05 | 1.10 | 1.15 |
| SellPriceMultiplier | 1.00 | 0.95 | 0.90 | 0.85 |
| FoodWeightMultiplier | 1 | 1 | 1.50 | 2 |
| PotionWeightMultiplier | 1 | 2 | 3 | 4 |
| ArrowWeightMultiplier | 1 | 1 | 1.25 | 1.50 |
| EquipmentRequirementMultiplier | 1.00 | 1.00 | 1.00 | 1.00 |
| DisableBonfireStashAccess | false | false | false | false |
| ViolentCrimeFineMultiplier | 1.50 | 2.00 | 2.50 | 2.50 |
| NonviolentCrimeFineMultiplier | 1.25 | 1.50 | 1.75 | 1.75 |
| EffectivenessFeedbackSensitivity | 1.20 | 1.10 | 1.00 | 1.00 |

Keep bonfire storage in all named presets. Existing Custom can support the
reviewer's expedition preference without a new fifth preset or a second mode
system. Retain fast travel; no new implementation is justified by this experiment.
Judge heavier supplies during an actual expedition with enough usable food,
ammunition, and emergency potions plus room for worthwhile loot. Inventory weight
and equipped armor load are different systems: extra potion weight does not
restore an armor-load movement or stamina tradeoff.

Keep global requirements neutral. Rounding makes even a small increase double
a native requirement of 1; scaling all requirements on an all-stat item can
force a broad attribute spread instead of specialization. Native penalties and
passive shutdown can make a nominally available item much worse than expected.
Audit acquisition, upgrade costs, and the specific dominant effects of exceptional
gear first. Add a targeted requirement change only if that item's access is the
demonstrated problem, with an explicit identity, rationale, and tooltip/lifecycle
checks. No new arbitrary legendary-wide gate is part of this matrix. Custom
requirement scaling remains available. Changing a preset must never equip,
unequip, sell, discard, or move items.

Arrow gravity, item-tweak activation, material feature switches, diagnostic
settings, lessons, and display preferences are not newly governed. Keep the
existing arrow gravity default 0.75 and its independent toggle. Feedback sensitivity
retains existing template behavior; it does not increase actual damage or difficulty.


Shared mechanics to investigate and improve
-------------------------------------------

### The Best Offense and late damage

This is the first mechanical priority. Confirmed by current native data: ranks
contribute 20/40/60% of `Hero.ArmorValue()`, with the new rank replacing the old.
The graph requires a melee item and positive raw armor, but has no primary-hit,
dual-wield, rate, or cooldown gate. It listens to `BeforeDamageDealt`, after
armor/type calculation, critical processing, incoming damage, and Mana Shield.
An earlier outgoing-damage or Tenacity reduction therefore does not simply scale
this later contribution in the ordinary way.

The graph divides the authored armor contribution L by current packet damage,
then adds it to the additive-multiplier accumulator A. For A=1 the increment is
L; more generally it is L/A. Zero-current-damage packets are skipped. At raw
armor 85.9, the rank-two authored L is 34.36 and rank three is 51.54. This is
neither 40% more total DPS nor a universally flat increment in every mod stack.
Fast attacks benefit from qualifying packet frequency without a special
dual-wield multiplier. That makes the late route a stronger finding than the
mere impression that a high-level character kills Act 2 enemies quickly.

Preferred experiment: make the exact talent's contribution participate in the
ordinary eligible melee packet before armor/type and downstream modifiers, and
suppress its original late contribution exactly once. Preserve the existing
rank coefficients initially so movement of the contribution can be measured
alone. Inspect the native `HealthElement.OnDamage` route before
`DamageTypeData.CalculateMultiplier`, retaining cancellation, immunity, native
damage types, and the packet's source. Compare primary weapon strikes with
secondary/proc packets explicitly; the preferred final eligibility is primary
melee weapon strikes, including either hand when it qualifies, with no recursive
secondary application. Qualify that eligibility change separately from moving
the contribution. Do not globally change `BeforeDamageDealt` or every
armor-derived effect. Earlier timing can expose the contribution to positive
critical and matchup bonuses as well as reductions; it is not a guaranteed nerf
on every target. Compare actual packets before choosing final rank coefficients.

Comparison experiment: retain native timing with 10/20/30% coefficients. This
halves the authored contribution and is simpler, but does not resolve late
defense bypass. Do not call the two approaches equivalent or stack them before
independent comparison. Select the early-route correction only if its exact
identity, critical/shield/retaliation interactions, cancellation, and unchanged
unrelated packets are demonstrated; otherwise retain the explicit unresolved
issue rather than shipping a broad final-damage rewrite.

Both experiments must preserve a worthwhile armored melee identity and cover
fast/slow/heavy attacks, mixed hands, unarmed, procs, and multiple targets. Require
symmetric disable/restoration, current/next-rank descriptions, and borrowed-hero
behavior. The changed talent's effects must be visible in measured packet amounts,
not merely in a modified tooltip.

### Stamina sources and actual recovery

Measure the source of the displayed regeneration and the actual in-combat
recovery loop. Distinguish Endurance, attribute soft caps, equipment, skill
passives, action lockouts, native exhaustion, direct refunds, and the mod's
separate food ticks. The existing combat multiplier changes positive regeneration;
it does not prove that direct restoration or usage reductions are contained.
Amberstride must not be nerfed on a spoken guess: native inspection identifies
its +5% stamina capacity and +0.5 percentage points per internal item level,
not a regeneration contribution.

Confirmed current native sources broaden the investigation substantially:

| Source | Confirmed behavior | Proposed treatment |
| --- | --- | --- |
| Respite in Cruelty | 20/30/40% proc chance on eligible primary critical hits; the restoration amount is positive infinity, producing a full available-capacity refill | Independent candidate: retain chances and restore 25% of resolved maximum stamina per proc, clamped to missing stamina; no new cooldown initially |
| Crow's Garb / Fledgeling's Garb | Restore 15%/10% stamina from nominal packet `DamageOutcome.Amount`, including overkill rather than just actual health lost | Independent candidate: retain percentages and eligibility, base the return on nonnegative actual health lost (`FinalAmount`), and clamp to missing stamina |
| Exploit Weakness / Gaining Momentum / Determination | Direct stamina returns on stagger / kill / damage received | Preserve initially and test their composition; they are not evidence that passive regeneration is miscalculated |
| Duel Knight Cape / T5 cape | Flat regeneration 25+2L / 30+3L | Trace acquisition and growth; compare with direct returns before choosing any item-specific reduction |
| Honorary Blade | Regeneration 15+L while dual wielding | Test paired and mixed weapons, actual passive ownership, and opportunity cost |
| Ironlung Stone / Fore-Dweller Handwraps | Stone variants include 10+L or fixed 30/50; handwraps 45+L regeneration | Include slot cost, variant identity, upgrade level, and ordinary specialized recovery builds |

L means the relevant internal item level in the traced skill binding, not an
assumed displayed upgrade. None of these newly identified items or talents is
established as owned by the video's character. They are concrete substitution
tests and independent proposed changes, not additional in-game-tested findings.
Multiplying an infinite restoration amount by 0.8 still leaves infinity; a
finite-return rule must replace that exact source's amount.

With native soft caps enabled, Endurance contributes 1.5 regeneration per point
through 20, then 1 through 40, then 0.5. Strength contributes stamina capacity,
and Practicality reduces usage at 1% per point through 20, then 0.5% through 40.
The inspected armor-load regeneration factors are VeryLight/Light/Medium/Heavy/
Overload 1.25/1.20/1.00/0.90/0.25; proficiency and other effects still matter.
Controller recovery requires an eligible grounded/swimming/mounted state and
is blocked by relevant sprint/block/draw/action conditions and prevention effects.
Native melee attack states and spending/exhaustion install recovery locks.
Their source initializer durations are not verified live serialized durations.

The displayed 108/100.92 ratio is about 1.07 eligible recovery seconds. It does
not identify the active combat multiplier, actual lock duration, direct refills,
or equipment contribution. Measure a no-hit recovery interval separately from
critical hits and kills; otherwise a full-bar proc can masquerade as regeneration.

Use the proposed regeneration values as a modest general pressure, and
qualify each shared source correction independently. Preserve recovery between
encounters and meaningful food preparation. If an ordinary low-level build
cannot attack, defend, and recover, reduce the responsible pressure rather than
requiring the same optimized gear that caused the complaint.

### Shields, armor, and substitution

The current five Perceval adjustments sum to 50% shield, not the reported 45%.
Native effective shield is capped before the existing effectiveness multiplier.
The candidate therefore gives an otherwise eligible full-set contribution of
50/50/45/42.5% across the four presets. Other sources and requirement failures
change the actual result. This differs from halving each uncapped source.

Keep current Perceval offensive-growth adjustments for the first comparison.
Test its strongest substitute, partial sets, active Absorption, Druid's Bane,
shield-dependent regeneration/conversion/retaliation, and ordinary casters.
Do not additionally nerf every item with Mana Shield by 50% when the candidate
already lowers effective shield and raises incoming damage. Lower shield also
absorbs less damage into mana; measure the resulting spell budget as well as
health loss instead of treating effectiveness as a one-dimensional defense stat.
If a specific substitute recreates passive invulnerability, correct that route
after measuring the complete loadout and acquisition cost.

Retain K50, the 95% cap, and physical tier bonuses on every named preset. Higher
K changes the whole curve, not only extreme armor, and penalizes armored builds
that do not own the damage/refund outliers. The reviewer's K65 needs 1,235
effective armor for 95%, versus 950 at K50; there is no promised +20 upgrade
threshold. Native eligibility, penetration, NG+ armor effects, and bypasses remain
relevant. If ordinary high-armor builds still remove meaningful risk after the
source corrections, compare K55 as an isolated defense experiment; do not assume
the severe K65/shield0.70 combination is necessary.

### Summons, archery, and control

Summon penalties compose with player-owned outgoing damage and existing Host
Resolve. Preserve summon durability and apply only the modest additional 0.90
Inferno outgoing factor initially. Host Resolve deliberately gives the first
nearby summon no additional army resistance, then scales with further bodies.
Broad durability penalties hit that first companion too. If uninvested armies
remain dominant, evaluate count-aware resistance, exact creature strength,
acquisition, and actual investment before taxing every summon again. Count owned
dependent creatures once, and distinguish body count from
service-slot cost. Test native summons and Soul and Service separately, including
one ordinary summon, a dedicated specialist, mixed armies, and an idle summoner.
Do not add reservation or maximum-resource changes before their lifecycle work.

Current archery item/refund changes are already implemented. Reproduce their
combined effect before another blanket bow reduction. Include expensive advanced
arrows, weaker bows, actual hit rate, weak spots, and stamina/arrow-weight costs.
Matchups must retain practical alternatives, not demand every build carry every
weapon. Preserve earned interrupts and the existing Frozen rules; faster enemy
recovery is not permission to add hidden stagger immunity. Inferno keeps Crucible's
0.90 poise factor because higher Tenacity and hostile stamina recovery already
resist the same control loop. Test heavy attacks and shields against that combined
pressure, including foes with no native positive regeneration.


Combined effects and pressure limits
------------------------------------

These calculations describe restricted examples, not universal final packets.
New late-damage corrections must be measured separately from the existing routes.

| Combination | Consequence to test |
| --- | --- |
| Recommended buy 1.15 / sell 0.85 | Sale-funded purchasing burden is about 1.35 times native, versus the reference's 1.86; skills, rounding, price floors, income, and availability still matter |
| Recommended potion weight 4 | A native 0.02 unit becomes 0.08, versus 0.18 at reference weight 9; zero remains zero. Count actual supplies before calling either burden appropriate |
| Reference requirement 1.50; recommended 1.00 | Native 5 becomes 8 and 6 becomes 9 in the reference, while the recommendation preserves native thresholds |
| Reference practice 0.70; recommended 1.00 | The reference needs about 1.43 times the activity for a fixed required award total before native scaling/rounding; the recommendation adds no practice slowdown |
| Recommended outgoing 0.80 and summon outgoing 0.90 | 0.72 before applicable native factors, material, and Tenacity: 15.3% less than old Crucible's 0.85 on that route, versus reference 0.49 (42.4% less) |
| Survival incoming 1.75 and Inferno 1.30 | 2.275 on the simple affected route before defenses; not a multiplier for every resource loss |
| Survival stamina 1.10, Inferno usage 1.15, dash 1.30 | 1.6445 relative cost on a fully affected dash contribution, versus reference 1.716; affordability and actual payment must agree |
| Full-strength solo boss Tenacity | Old Crucible general Tenacity is 0.625, Inferno 0.675; health uses half and control uses full strength before relief |

For an otherwise unchanged neutral solo-boss hit controlled by these routes,
old Crucible's outgoing/health-Tenacity product is 0.584375; recommended Inferno is
0.53, versus 0.46375 in the reference. That alone suggests about 10.3% longer
damage-limited fights than old Crucible, versus 26% for the reference. It is not
proof of better challenge. Correct matchups, weak spots, late additive effects, phases, and Host
Resolve alter the comparison. Raising material intensity also strengthens correct
weaknesses and can activate more Tenacity relief; it is not a universal nerf.

Armor, shield, and incoming damage stack particularly strongly. Holding raw armor
at 85.9 and available shield mana sufficient, a simplified eligible hit goes from
`1.20 * 50/(85.9+50) * (1-0.50)` on old Crucible to
`1.30 * 50/(85.9+50) * (1-0.425)` on recommended Inferno: about 24.6% more
health damage. The reference's `1.30 * 65/(85.9+65) * (1-0.35)` gives about 65%
more than old Crucible. Recommended Crucible itself gives 10% more than old
Crucible in this example; recommended Inferno is about 13.3% above that revised
Crucible. These illustrations omit physical tier
bonuses, penetration, other defenses, and mana depletion. Quantify the real
combination with available mana and regeneration. A more threatening fight is useful;
unavoidable routine deaths or long damage sponges are failures. No additional
enemy health, movement, aim, attack-slot, poisoning-severity, or crime escalation
is included beyond the candidate merely to make every number look harsher.


Feedback disposition
--------------------

| Request or lesson | Planned response |
| --- | --- |
| A real fourth difficulty | Add explicitly selected Inferno with the full candidate matrix and coherent lower tiers |
| Money should matter | Include progressive prices; measure upgrade affordability and the Practicality investment benefit |
| Carrying supplies should require choices | Trial moderate progressive weights and count actual loads/consumption; no preset should require routine hauling in place of combat |
| Legendary equipment should require commitment | Keep global requirements native; audit specific acquisition and effect outliers, including upgrade costs and substitute gear |
| Fast camp resupply weakens expeditions | Preserve access in named presets; existing Custom supports this expedition preference |
| Disable bonfire fast travel | Defer separately; do not silently add it to this preset or imply it already exists |
| More enemy activity without self-exhaustion | Trial recovery and positive regeneration together, with retained fatigue openings |
| Summons should need investment | Keep existing army resistance, add modest Inferno damage scaling, preserve durability, and compare specialists with uninvested armies |
| Discovery and skill milestones deserve rewards | Preserve their relative character-XP value within the uniform preset ladder; retain normal practice and validate campaign milestones |
| Broad health/mana pools, extra reservation, and larger packs | Defer; these require additional native/lifecycle or encounter scope and lack this playtest's direct validation |
| More severe sickness | Keep existing budgets/window in the first candidate; the tested stack already increases resource pressure |
| Perceval, armor-derived damage, and sustain dominate | Audit exact shared mechanisms and substitutes before layering additional broad penalties |
| Missing Wyrd enemies or ambushes | Route to a separate native/Eyes in the Dark reproduction; preset tuning does not prove a spawn defect |


Whole-mod experience and adjustment order
-----------------------------------------

The shared changes should restore the value of investment across the entire
ladder. Tempered can remain forgiving without leaving bypasses untouched;
Hardened keeps its current basic damage, resource, armor, and shield behavior;
Crucible adds modest sustain and supply pressure; Inferno adds a further combat
step and extends the existing character-XP reduction. Preserve strong builds and fast
victories over outgrown enemies. A successful specialist should feel better at
its role, not have its earned advantage continually canceled.

| Build or activity | Required experience | First adjustment if it fails |
| --- | --- | --- |
| Ordinary early melee | Can attack, defend, and recover without owning a refund talent | Ease the relevant usage/regeneration pressure; do not require recovery gear |
| Heavy or shield specialist | Can trade selected hits and create meaningful interruptions | Inspect combined Tenacity, poise, armor load, and hostile recovery before increasing defense penalties |
| Fast dual wield | High activity and damage remain worthwhile, but late additive damage and repeated full refills do not remove decisions | Correct exact damage/refund sources and packet eligibility before cutting all melee output |
| Ordinary caster | Has a workable spell/potion/recovery cycle without needing shield gear or a melee respec | Inspect actual mana spending, native difficulty, and potion budgets; shield reduction can free mana while exposing health |
| Archer | Can carry enough ammunition for a normal outing and benefit from deliberate weak spots | Reduce the arrow burden or specific bow outlier; do not apply a global bow nerf from one strong setup |
| Single companion / dedicated summoner | One companion remains useful; invested summons outperform uninvested armies at comparable campaign effort | Compare creature identity, ownership, Host Resolve, and actual investment before changing durability |
| Hybrid or status build | Has practical answers to unfavorable targets without every weapon/stat being mandatory | Check matchup classification, application scaling, immunity, and equipment gates rather than normalizing all damage types |
| Exploration and upgrades | Discoveries feel rewarding; a useful upgrade and reasonable supplies remain affordable | Measure actual income, merchant prices, service costs, and resupply time; reduce hauling/friction that adds no meaningful decision |

Use the following order when choosing final tuning: remove unintended damage
bypasses and unbounded returns; verify ordinary build viability; tune enemy action
opportunities and recovery windows; tune incoming/outgoing pressure; then tune
economy, supplies, and campaign XP. This order reduces the chance that a broad
penalty compensates for one broken source and must be undone later.

Do not presume every native source in the audit needs a nerf. The flat-regeneration
items, Druid's Bane, maximum-upgrade armor, and acquisition costs remain explicit
comparison cases, with changes conditional on observed dominance at comparable
effort. If the desired pressure requires a bigger source-specific change, make
and test that change rather than preserving a broken effect for fear of scope.
Conversely, a setting supported by Custom need not become a named-preset default.

The initial candidate is ready for implementation planning, but release values
must be selected from matched comparisons. Do not collapse source corrections,
different loot, legacy attributes, a new game difficulty, and revised presets
into one before/after result. Maintain a feedback ledger with the failed
experience, measured cause, changed value or mechanism, and repeat result.


Implementation work packages
----------------------------

1. **Freeze the reproduction baseline.** Record source and DLL hashes, game
   build, complete config including disabled toggles, native difficulty/soft caps,
   NG cycle, mod versions, legacy items, attributes, perks, upgrades, armor load,
   active buffs, summons, and acquisition effort. Preserve the user's saves and
   current configs. Reconstruct the demonstrated Custom setup as a separate
   reference, not as a silent modification of their installation.
2. **Qualify shared mechanics.** Trace and test the exact late armor-damage route
   and stamina sources. Establish baseline and isolated correction results, then
   measure their combination with the unmodified reference configuration. Resolve
   substitution and ordinary-build failures before claiming a shared fix.
3. **Implement four complete applied templates.** Extend tuning for currently
   hardcoded values, keep live settings authoritative, and update recovery matching.
   Implement the matrix as named templates, not runtime `if Inferno` behavior.
   Retain Custom and all existing independent switches.
4. **Implement presentation and recovery contracts.** Expose preset consequences,
   effective prices/weights/requirements, shield/armor meaning, and all preset
   values consistently. Test reload/import and mid-session switching before
   campaign comparisons. Update descriptions that hardcode three presets,
   strongest Crucible, or neutral named logistics. K50 remains correct for named
   presets; editable Custom armor descriptions must still reflect their values.
5. **Calibrate in separate experiments.** Compare current 4.7.1 Crucible, the
   reviewer's reference Custom, shared corrections alone, the four-preset candidate,
   and the full candidate with corrections. For failures, isolate combat/sustain,
   enemy pacing, logistics, and XP blocks; do not change several unexplained
   numbers and lose the comparison.
6. **Complete campaign and compatibility gates.** Record outcomes below, adjust
   the candidate with reasons, and update the owning difficulty/design/help/test
   documents to the final implemented state. Choose a release version under the
   repository's version policy when implementation occurs. Publication, staging,
   installation, and commits remain separate actions.

### Preset persistence and recovery details

`Preset` currently encodes Tempered=0, Hardened=1, Crucible=2, Custom=3. Preserve
those meanings; Inferno=4 is added explicitly. Inspection of the installed FoA
Mod Manager shows enum choices use numeric order, so Custom appears before
Inferno. Preserve compatible IDs rather than changing the manager or selector
type merely for display order. Unknown selectors
must not silently select Inferno or another named preset. Test legacy numeric
and textual values and downgrade behavior; never promise old versions recognize
the new choice.

There are 52 governed settings. The 4.7.1 baseline hardcoded 16 values in
`GetAppliedPresetValues` and duplicated them in `AppliedPresetValuesMatch` in
[SteelAndBone.cs](../src/SteelAndBone.cs). Version 4.8.0 makes both paths
consume the same complete template values. Otherwise an
Inferno import with nonneutral logistics or resources can be falsely classified
as Custom. A small shared value source is justified; an unrelated configuration
framework rewrite is not.

Verify all 52 `Config.Bind` stored defaults against revised Hardened and update
the differing values, including bindings in CampaignLogistics and DifficultyOverhaul.
Applying Hardened after load does not fix stale `ConfigEntry.DefaultValue` or
generated `# Default value` metadata. Those defaults influence typed recovery's
recognition of actual customizations. Verify a freshly generated config and
manual/automatic imports using its actual metadata, not only runtime values.

Recovery must run before applying the selected template and subscribing to edits.
Named selectors adopt the complete current named template; compatible Custom
values and independent feature toggles retain their existing typed recovery
policy. Manual edits to governed values select Custom, direct Custom selection
changes no values, and programmatic template writes do not recursively select
Custom. Preserve deferred optional manager refresh and teardown unsubscription.

Changing existing defaults/meanings requires the documented schema decision;
this candidate changes Hardened prices and potion weight defaults.
Keep the recovery baseline at 14 and state exact reset reasons at implementation. A compatible
new enum option alone is not the reset reason. Do not add keep-current-default
rules merely to erase valid customizations. Cover same-selector manual imports,
schema-34 Custom, old named profiles, missing keys, invalid/numeric selectors,
disabled systems, and repeated imports without changing the live game.

The existing stash message says "your Custom settings", which remains accurate
because all recommended named presets preserve access. Do not change it based
on the superseded proposal to disable Inferno storage. Current/next-rank perk
descriptions, price transactions, loot/container weights, and equipment comparisons
must agree with actual effects.
No saved item/template mutation, recurring resource refill, permanent withdrawal
restriction, or hidden additional consent mechanism is needed for a preset.

Keep narrow shared equipment/talent adjustments under the existing
`EnableItemTweaks` feature owner, Difficulty Modifiers, and borrowed-hero gates;
the current feature already covers an archery talent refund. Expand its displayed
description to name the new talent scope without renaming the stored key. Test
each new effect with that feature off and when a temporary native hero takes over.
Do not introduce preset-specific perk formulas or silently change an independent
feature switch when a preset is selected.


Validation and completion gates
-------------------------------

All new gameplay gates below are **Not run**. Existing results in
[TEST-MATRIX.md](TEST-MATRIX.md) retain their actual status; the earlier release
exception is not authorization to call this redesign tested.

| Gate | Required evidence | Stop or revise when |
| --- | --- | --- |
| Reproduction | Tester reference configuration, declared runtime, representative encounters, and character state | A claimed loaded setting cannot be reconciled with runtime or source |
| Shared damage | Exact talent identity; raw armor sweeps; fast/slow/mixed/unarmed/multi-target and proc cases; before/after packet amounts | New double scaling, late bypass, wrong target, or shield/retaliation interaction |
| Recovery | Resource deltas and action locks for ordinary and optimized builds; food, direct returns, exhaustion, and zero costs | Ordinary builds cannot complete attack/defense/recovery cycles or an alleged fix misses the actual route |
| Enemy pressure | Same enemies and tactics with recovery-only, regeneration-only, and combined settings | Faster enemies merely exhaust themselves, lose readable counterplay, or sustain unintended endless attacks |
| Defense/substitution | Perceval, mixed equipment, strongest substitute, light/heavy/shield/caster builds at comparable effort | The same passive dominance moves to another set, or ordinary contemporary hits become routinely unavoidable one-shots |
| Summons | Native and Soul and Service; 0/1/2/4/8 bodies, children, mixed foes, idle and active summoners | Ordinary single summons become disposable, dedicated investment fails to help, or ownership/Host Resolve is applied twice |
| Logistics | Actual normal expedition: supplies, ammunition, loot, income, upgrade affordability, and resupply trips | Repeated transport/grind replaces meaningful decisions or a supported archetype cannot carry workable supplies |
| Requirements | Low requirements, all-stat gear, temporary boosts, equipped-passive activation, and save/reload | UI conceals disabled effects, items are lost, or modest scaling unexpectedly blocks ordinary progression |
| Progression | Same-route campaign milestones plus matched-level comparisons; XP source ledger, unchanged practice, and Inferno's uniform 0.60 awards | Practice changes unexpectedly, the 0.60 rate demands excessive filler, reward scaling is duplicated, or lower levels weaken early Tenacity enough to invert the intended pressure |
| Preset ladder | Ordinary and specialized loadouts across all four; identical seeds/encounters where practical | Lower presets become disproportionate punishment or higher presets are easier from compensation effects without a documented intended tradeoff |
| Lifecycle | Switch presets/toggles during combat and equipment use; hero/scene changes, reload, Afterimages, death, and dismissals | Saved-stat mutation, duplicated tweaks, lost inventory, resource refill, stale state, or modified borrowed heroes |
| Performance/UI | Combat frame-time observations, no repeated asset/scene scans, accurate manager/tooltips/lessons | Added hitching or misleading effective values |

Start with three repeated attempts per selected build/encounter, retaining failures
and consumable use. Screening is not statistical proof. Use early, mid, and late
milestones near levels 5/15/25/35/45/55 and actual act transitions, Sarras, and NG+1.
At each representative stage include an ordinary group, mixed elite encounter,
and major fight. Reduce the cross-product with targeted coverage, not by dropping
early melee/caster/archer/summoner viability. Include unarmed, two-handed,
dual-wield, shield/heavy, light mobility, status, and dedicated summons.

Record time/hits to kill, enemy meaningful action opportunities, incoming damage,
recovery/lock duration, stamina and mana deltas, consumables per encounter,
summon losses, and successful/failed attempts. For campaigns also record time
spent traveling/resupplying/grinding, loot retained, upgrades afforded, attribute
allocation, and skill progress. A 30-second passive trade against a contemporary
elite with nondecreasing health/mana and negligible expense is a sustain review
trigger, not an automatic runtime ban. Likewise, trivialization of early enemies
is not itself a failure. Do not enforce universal fight times or DPS ratios.

Before code release, run the affected existing applied-preset/difficulty contracts,
campaign resource/combat/logistics executables, equipment/armor/combat/encounter/
summon/progression checks, shared config recovery/preservation contracts, and
canonical local compilation. Extend tests for the new actual behavior, including
enum/recovery and late-damage boundaries; checking constants alone is insufficient.
See [TEST-MATRIX.md](TEST-MATRIX.md) for the integrated 4.8.0 automated
qualification and the separate outstanding in-game checks.

Keep global requirements at 1.00 and storage available in the named-preset gates;
exercise nonneutral requirement/stash settings in separate Custom regression
cases. Run the reference and recommended configurations with the same character
and encounter, then repeat on ordinary fresh-progression builds. Include item
tweaks disabled: the preset must not assume a shared correction silently remains
active when its independent switch is off. Record that difference instead of
changing the switch automatically.


Implementation status and evidence retention
--------------------------------------

The matrix and shared corrections are implemented in 4.8.0. Gameplay
qualification remains future work. Preserve the 4.7.1 baseline evidence,
reference Custom values, and unfinished earlier campaign gates; unrelated
local uncommitted work is not disposable material. Release integration evidence
is retained locally under `.codex-temp/inferno-release-20261020-c64a`.

Local-only supplied inputs: attachment `ffc72603-422e-4a2a-be2d-b08b33f036ba`
contains the public feedback paste; `b2937deb-8ff2-4dd8-917a-28b01c9c2b20` and
`966961aa-88ac-455f-b8f7-350d33709b77` contain the identical conversation paste.
Do not publish the private inbox or unrelated conversation entries. This plan
records only task-relevant paraphrases and configuration facts.

The prior native evidence is retained locally under
`.codex-temp/decompiled/TG.Main-steam-25629220` and
`.codex-temp/percival-balance-20261012`; these ignored paths are not production
dependencies. New source inspection and validation receipts are recorded in the
task's local-only `.codex-temp/inferno-plan-20261020-4dbc827f` directory.
The independent revision retains its before-edit plan and a validation receipt in
local-only `.codex-temp/inferno-holistic-review-20261020-9fc2`. This preserves the
earlier recommendation for comparison without treating it as the current plan.

New native inspection is retained locally under
`.codex-temp/inferno-native-20261020-stamina-7a41`. Its receipt records reproduction
commands and input hashes; no production code depends on those files. Current
TG.Main.dll SHA-256 is
`57E9FBE5659B25539FDCF1A734F0C5CDE277FEDF36EEA6FEACB237855C69EE2A`,
matching the retained decompile. Current live bundles, skill archive, localization,
and resources are separately fingerprinted there. GameConstants object 51756 was
decoded only for bounded RPG-stat and armor-load fields, not as a complete asset.

| Finding | Reproducible local-only evidence |
| --- | --- |
| Talent ranks, packet conditions, and armor contribution | `templates.json`, `graph-summary.txt` (Best Offense graph and linear-damage macro); native `Hero.ArmorValue`, `BeforeDamageDealtUnit`, `HealthElement.OnDamage`, and `RawDamageData` |
| Stamina attribute and armor-load values | `rpg-constants.json`, `armor-weight-constants.json`, and their bounded decoder; native `StatEffect` |
| Direct returns, chances, and infinite restoration | `stamina-talents.json`, `stamina-source-graph-summary.txt`; native `CharacterStats`, `DamageOutcome`, and limited-stat behavior |
| Equipment and gem contributions | `stamina-items.json`, `templates.json`; exact template/graph identities and internal-level bindings |
| Recovery eligibility and locks | Native `VHeroController`, `MeleeAttackAnimatorState`, and `HeroTweaks`; initializer-only durations remain unqualified |
| Practice scaling and requirement consequences | Native `Heroes/Stats/Observers/ProficiencyEventListener`, `Heroes/Items/ItemSkillsInvoker`, and `ItemRequirementsUtils`; current mod `ApplyProficiencyExperience` and requirement rounding |

Retain these approximately 1.2 MB of research and scripts to support
implementation review and subsequent calibration. A small import-cache cleanup was rejected by automatic tool
approval; no cleanup ran, and the native-research receipt identifies the retained
cache. This does not affect the read-only inspection results.
