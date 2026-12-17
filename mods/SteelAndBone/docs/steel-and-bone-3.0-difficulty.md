# Steel and Bone 3.0 Difficulty Contract

## Independent community controls (4.8.5)

The Wyrdspawn section binds DamageFromWyrdspawnMultiplier and DamageToWyrdspawnMultiplier at 1, bounded to 0.25-3. Exact ordinary NPCTemplate GUIDs admit ten native tiers, excluding special variants and friendly/owned actors. Eligible hero/owned-summon hits, projectiles, and attributable status DoT compose with existing damage settings. Difficulty Modifiers and borrowed-hero suspension gate both controls. Eyes in the Dark uses these native actors without changing their damage statistics; Soul and Service ownership is handled through the shared ownership resolver.

Fixed Matchups binds Enabled=false, ResistanceMultiplier=0.50 (0.05-0.95), and WeaknessMultiplier=1.25 (1.05-2). It resolves each valid weighted damage component after native amplification, material rules, and elite limits, then replaces its nonimmune, nonneutral matchup with the selected value. The correction divides by the already-applied native multiplier; it does not multiply native resistance twice. Component shares, feedback, lesson direction, and material Tenacity relief use that same final result. Heavy-breach lessons are suppressed while fixed mode holds resistance constant. Native immunity stays zero; armor and general damage remain separate. Unavailable/invalid component data retains the existing fallback. Both sections bind before typed recovery and stay outside the 52-value presets; schema 36 remains current.

Standard health-food DurationCalculated tokens receive a default 0.### format only within the matching item descriptor and only without an authored format. Indexed effects, localization, nesting, and exception restoration are preserved; actual effects are unchanged.

Current implementation: 4.8.5 (independent Wyrdspawn controls, optional fixed matchups, lighter parry Tenacity, and food duration formatting). Automated and gameplay verification statuses are recorded separately in [TEST-MATRIX.md](TEST-MATRIX.md).

Steel and Bone 3.0 is a lightweight but impactful difficulty layer built on the game's native damage, stat, armor-weight, projectile, awareness, enemy-pressure, and reward routes.

## Preset Scope

Tempered, Hardened, Crucible, Inferno, and Damnation are applied templates rather than permanent runtime branches. Selecting one writes the 52 governed values shown by the preset model into ordinary live config entries. Editing any governed entry selects `Custom` without reverting the change; selecting a named preset reapplies its complete template. System toggles and non-balance presentation or expert settings stay independent.

| Setting | Tempered | Hardened | Crucible | Inferno | Damnation |
| --- | ---: | ---: | ---: | ---: | ---: |
| PlayerDamageDealtMultiplier | 0.95 | 0.90 | 0.85 | 0.80 | 0.70 |
| PlayerDamageTakenMultiplier | 1.00 | 1.10 | 1.20 | 1.30 | 1.50 |
| StaminaUsageMultiplier | 1.00 | 1.05 | 1.10 | 1.15 | 1.25 |
| ManaUsageMultiplier | 1.00 | 1.05 | 1.10 | 1.15 | 1.25 |
| CombatStaminaRegenerationMultiplier | 1.00 | 1.00 | 0.95 | 0.90 | 0.80 |
| CombatManaRegenerationMultiplier | 1.00 | 0.85 | 0.70 | 0.70 | 0.70 |
| ManaShieldEffectiveness | 1.00 | 1.00 | 0.90 | 0.85 | 0.75 |
| PlayerArmorCurveConstant | 50 | 50 | 50 | 50 | 50.0 |
| PlayerArmorProtectionCap | 0.95 | 0.95 | 0.95 | 0.95 | 0.95 |
| ArmorWeightPenaltyMultiplier | 1.00 | 1.05 | 1.10 | 1.10 | 1.10 |
| DashStaminaCostMultiplier | 1.00 | 1.15 | 1.30 | 1.30 | 1.30 |
| LightArmorMovementMultiplier | 1.00 | 1.025 | 1.05 | 1.05 | 1.05 |
| PassiveShieldProtectionShare | 0.08 | 0.08 | 0.08 | 0.08 | 0.08 |
| WeakSpotDamageBonus | 0.10 | 0.15 | 0.20 | 0.20 | 0.20 |
| PositiveCriticalDamageBonusMultiplier | 1.00 | 0.75 | 0.50 | 0.50 | 0.50 |
| PositiveParryWindowBonusMultiplier | 1.00 | 0.75 | 0.50 | 0.50 | 0.50 |
| PlayerPoiseDamageMultiplier | 1.00 | 0.95 | 0.90 | 0.90 | 0.90 |
| MaterialRuleIntensity | 0.55 | 1.00 | 1.35 | 1.50 | 1.65 |
| VanillaAmplificationStrength | 0.00 | 0.35 | 0.70 | 0.70 | 0.70 |
| TenacityFactor | 0.75 | 1.00 | 1.25 | 1.35 | 1.45 |
| EnemyAttackSlotBonus | 0 | 1 | 2 | 2 | 3 |
| EnemyAttackRecoveryMultiplier | 1.00 | 0.95 | 0.90 | 0.85 | 0.75 |
| EnemyStaminaRegenerationMultiplier | 1.00 | 1.00 | 1.15 | 1.25 | 1.45 |
| EnemyMovementSpeedMultiplier | 1.00 | 1.05 | 1.10 | 1.10 | 1.10 |
| EnemyAwarenessMultiplier | 1.20 | 1.40 | 1.60 | 1.60 | 1.60 |
| PlayerArrowVelocityMultiplier | 1.10 | 1.10 | 1.10 | 1.10 | 1.10 |
| HostileArrowVelocityMultiplier | 1.10 | 1.30 | 1.50 | 1.50 | 1.50 |
| HostileArcherAimScatter | 1.50 | 1.25 | 1.00 | 1.00 | 1.00 |
| OwnedSummonIncomingMultiplier | 1.00 | 1.00 | 1.00 | 1.00 | 1.00 |
| OwnedSummonOutgoingMultiplier | 1.00 | 1.00 | 1.00 | 0.90 | 0.80 |
| PotionPoisoningWindowSeconds | 5 | 12 | 20 | 20 | 20.0 |
| ResourcePotionDrainFraction | 0.30 | 0.30 | 0.30 | 0.30 | 0.30 |
| UtilityPotionDrainFraction | 0.15 | 0.15 | 0.15 | 0.15 | 0.15 |
| FoodHealthRateMultiplier | 0.50 | 0.375 | 0.25 | 0.25 | 0.25 |
| FoodHealthDurationMultiplier | 4 | 4 | 4 | 4 | 4.0 |
| FoodStaminaPerSecond | 1 | 1 | 1 | 1 | 1.0 |
| PreventFoodUseInCombat | false | true | true | true | true |
| KillExperienceMultiplier | 0.90 | 0.80 | 0.70 | 0.60 | 0.50 |
| QuestExperienceMultiplier | 0.90 | 0.80 | 0.70 | 0.60 | 0.50 |
| ExplorationExperienceMultiplier | 0.90 | 0.80 | 0.70 | 0.60 | 0.50 |
| ProficiencyLevelExperienceMultiplier | 0.90 | 0.80 | 0.70 | 0.60 | 0.50 |
| ProficiencyExperienceMultiplier | 1.00 | 1.00 | 1.00 | 1.00 | 1.00 |
| BuyPriceMultiplier | 1.00 | 1.05 | 1.10 | 1.15 | 1.20 |
| SellPriceMultiplier | 1.00 | 0.95 | 0.90 | 0.85 | 0.80 |
| FoodWeightMultiplier | 1 | 1 | 1.50 | 2 | 2.50 |
| PotionWeightMultiplier | 1 | 2 | 3 | 4 | 5.0 |
| ArrowWeightMultiplier | 1 | 1 | 1.25 | 1.50 | 1.75 |
| EquipmentRequirementMultiplier | 1.00 | 1.00 | 1.00 | 1.00 | 1.00 |
| DisableBonfireStashAccess | false | false | false | false | false |
| ViolentCrimeFineMultiplier | 1.50 | 2.00 | 2.50 | 2.50 | 2.50 |
| NonviolentCrimeFineMultiplier | 1.25 | 1.50 | 1.75 | 1.75 | 1.75 |
| EffectivenessFeedbackSensitivity | 1.20 | 1.10 | 1.00 | 1.00 | 1.00 |

`DifficultyModifiersEnabled` disables the supporting difficulty layer without disabling material rules or feedback. Outgoing and incoming player damage each have one toggle, and their exact values come from the live applied settings. Material-rule intensity and native-multiplier amplification remain effective through their own combat-rule toggles.


Inferno extends all four character-XP sources to 0.60; Damnation extends them to 0.50 while practice stays 1.00. Damnation leaves the four existing templates unchanged. Version 4.8.3 doubles the previous Inferno-to-Damnation step for outgoing/incoming damage, stamina/mana costs, combat stamina regeneration, Mana Shield effectiveness, attack-slot recovery delay, and enemy stamina regeneration. Its other values retain the 4.8.1 tuning. Schema 36 remains current because bound defaults and setting identities are unchanged; startup reapplies the current named template while Custom retains individual values. Its third additional attack slot and 0.80 summon damage multiplier are priority gameplay-calibration checks. Tempered's governed values are unchanged from 4.7.1. Hardened changes only buying/selling prices and potion weight; Crucible additionally changes combat stamina regeneration, shield effectiveness, hostile stamina regeneration, and supplies. Global armor K/cap, requirement scaling, and stash access retain the values shown above. Player-arrow gravity remains independently configurable at 0.75; two same-class potions remain safe.

Preset IDs are Tempered=0, Hardened=1, Crucible=2, Inferno=3, Damnation=4, and Custom=5. Schema 36 changes numeric selector meanings; the recovery baseline remains 14. Read the source schema before decoding numeric IDs: supported pre-35 backups retain Custom=3, schema 35 retains Custom=3/Inferno=4, and schema 36 uses the new order. Exact named selectors keep their identity from the applied-preset era onward. Supported schemas 14-30 predate applied templates and recover individual settings as Custom, regardless of the old runtime-profile name. Missing/unknown-schema numeric selectors, absent selectors, and invalid values recover as Custom. A newer unsupported active schema stops initialization before rewriting the file.

Automatic upgrades and manual imports share the selector resolver. Named applied presets from schema 31 onward restore the complete current template; Custom and earlier backups restore compatible individual edits under the event guard. Pre-template imports remain Custom on repeated imports. Selector type/default metadata must first pass the shared compatibility check; uncertain metadata selects Custom before any template is applied. Numeric identity is then resolved using the source schema, and saved values use names. Untouched old setting defaults still follow the existing typed recovery policy; numerical values still clamp to supported ranges. Original and pre-import backups remain available, repeated imports are idempotent, and historical mappings remain supported for later backup imports.

The Inferno idea came from [Alexandrious1](https://next.nexusmods.com/profile/Alexandrious1), whose feedback and playtesting informed the independently calibrated values. See [the implementation and validation plan](inferno-balance-plan.md) for evidence and outstanding campaign gates.

## Tenacity

Tenacity is controlled by `TenacityEnabled`, active from the beginning, and scales linearly from 40% campaign strength at hero level 1 to 100% at level 35:

`campaignFactor = 0.40 + (0.60 * clamp((hero level - 1) / 34, 0, 1))`

`baseTenacity = classMaximum * campaignFactor * presetFactor`

For every Tenacity-eligible enemy, normalize the current Host Resolve factor between 1.00 and its class-group maximum, then interpolate from capped base Tenacity to the capped eight-summon endpoint:

`hostProgress = clamp((hostResolveFactor - 1) / (hostResolveMaximum - 1), 0, 1)`

`tenacity = lerp(min(baseTenacity, 0.80), min(baseTenacity * hostResolveMaximum, 0.80), hostProgress * crowdRetention)`

For a direct hit, `reliefStrength = clamp((resolvedMaterialMultiplier - 1) / 0.20, 0, 1)` and `effectiveTenacity = tenacity * (1 - 0.50 * reliefStrength)`. A weak spot sets relief strength to 1. These answers do not stack. A resolved neutral or resisted mixed result is authoritative even if a native component was individually favorable; native fallback is used only when no resolved material result exists.

| Native NPC type | Class maximum | Full-strength Hardened direct-health reduction |
|---|---:|---:|
| Critter | 0% | 0% |
| Trash | 12% | 6% |
| Normal | 18% | 9% |
| Elite | 30% | 15% |
| MiniBoss | 38% | 19% |
| Boss | 50% | 25% |
| HeroSummon | 0% | 0% |

Preset factors are 0.75 for Tempered, 1.00 for Hardened, 1.25 for Crucible, 1.35 for Inferno, and 1.45 for Damnation.

Host Resolve applies to every Tenacity-eligible class. The first qualifying summon is free; summons two through eight interpolate the capped baseline-to-maximum headroom in seven even steps. Lone-enemy maximum factors are x1.25 for Trash/Normal/Elite, x1.50 for MiniBoss, and x1.75 for Boss. Living, active hero-owned native summons and their owned dependent creatures each count once in the target's domain and within 50m; ownership is checked on every query. Additional eligible enemies reduce only this summon-added headroom by 10% each, capped at five enemies (50% retention). Exclude the target itself, critters, allies, idle actors and unrelated fights. Candidates need living, undiscarded hostile identity, a Tenacity class, native AI in combat, and a current target of the hero or a hero-owned creature. Use the target's domain and 50m range.

`tenacity = min(B, .80) + (min(B * M, .80) - min(B, .80)) * clamp((S - 1) / 7, 0, 1) * crowdRetention`, where B is campaign/class/preset baseline and M the class Host Resolve maximum. Target retention is `1 - .10 * min(additionalEnemies, 5)`; material/weak-spot relief and channel conversion follow this result. An eight-summon Hardened boss is 80% general Tenacity alone or 65% with five additional enemies; six summons yield 71.43% alone or 60.71% with five. Baseline and summon changes remain immediate.

Reusable summon buffers and one filtered hostile snapshot refresh lazily at most once per gameplay second. No hostile registry scan is needed with fewer than two snapshot summons. Each queried target caches its local enemy count for that snapshot. Retention starts at the first sample and moves toward subsequent samples at 0.25 per gameplay second, retaining transition state across refreshes; pauses freeze it. Sampling delay is at most one second and a complete retention transition takes two seconds. At most 128 target states are retained; overflow uses ordinary Host Resolve without eviction or rescan churn. Sampling prunes dead/discarded, departed and five-second-unused targets. Hero/domain changes, disabled or borrowed-hero-suspended Tenacity, and shutdown clear all references. Lists/hash sets retain capacity; no per-hit scene scan, temporary arrays, LINQ or physics queries. In-game crowd frame-time and allocation profiling remains unrun. This is runtime-only state and introduces no setting or notification.

Tenacity reduces player-caused poise, force, and direct enemy stamina damage at full strength. Parry stamina damage uses half strength (1 - 0.5 * tenacity), preserving native parry and perk scaling. Direct and attributable player-owned damage-over-time health damage use half strength. Harmful status buildup from the hero or a native hero-owned summon also uses half strength with `statusTenacity = min(tenacity, 0.60)`, so every buildup contribution retains at least 70%. Native status thresholds remain authoritative. Player-owned persistent areas count through a scoped owner fallback; positive buildup, direct status application, forced completion, and active status duration, strength, and decay do not change.

Native hero-owned summon attacks count as player-caused, while Hero Summon targets remain exempt. Criticals, backstabs, and generic damage bonuses do not count as weaknesses, and critical damage receives no separate Tenacity penalty. Tenacity does not change enemy maximum health or damage, apply stagger immunity, track performance, store NPC state, or affect environmental damage, or unrelated NPC combat.

## Native-System Contract

| System | Route | Contract |
|---|---|---|
| Enemy sight | One-second loaded-NPC reconciliation plus non-saved `StatTweak` elements | Multiply `NpcStats.SightLengthMultiplier` only for living, active, hostile, non-allied native-AI actors. Preserve authored ranges, visibility, line of sight, and alert buildup. |
| Enemy hearing | `AINoises.MakeHeroFootstepNoise` prefix | Scale only the native hero footstep noise range. Preserve noise strength, wall checks, armor noise, and each NPC's authored hearing. |
| Aggro persistence | `NpcAIDistancesUtils.CombatAggroDecreaseModifierByDistanceToLastIdlePoint` postfix | Slow positive native combat-aggro decay only for living hostile enemies. Do not patch chase boundaries, forced combat/alert exit, or target-loss rules. |
| Enemy movement | The same one-second reconciliation plus non-saved `StatTweak` elements | Multiply `CharacterStats.MovementSpeedMultiplier` only for living, active, hostile combatants. Let `EnemyMovementSpeedMultiplier` tune the preset's x1.00/x1.05/x1.10/x1.10/x1.10 default up to x2.00. Apply the full configured bonus to ordinary agile enemies; cap Medium, Elite, Beholder, and Slugholder enemies at half; exclude Heavy armor, bears, constructs, flora, bosses, minibosses, Critters, and non-pathing actors. |
| Player arrows | `BowFSM.FireProjectileInternal` prefix plus filtered `DamageDealingProjectile.ProcessFixedUpdate` postfix | Scale the native launch vector by preset, then apply the independent gravity multiplier only to active player-owned arrows. Preserve native aim, projectile offsets, draw strength, collision, payloads, and damage. |
| Hostile arrows | `CombatBehaviourUtils.FireProjectile` prefix/transpiler/finalizer | Apply the configured minimum native aim-point scatter, then scale clamped speed before movement prediction and ballistic solving, only for hostile NPC Quiver projectiles. Preserve larger authored scatter, native gravity, and damage. |
| Armor penalties | Non-saved tweak on `HeroStats.ArmorPenaltyMultiplier` | Let native tier penalties, proficiency mitigation, and overload rules remain authoritative. |
| Light mobility | Non-saved tweak on `CharacterStats.MovementSpeedMultiplier` | Apply only while native `ArmorWeightType` is Light. |
| Player armor protection | `Hero.TotalArmor` physical-tier postfix; target-aware conversion in `DamageTypeDataBase.CalculateMultiplier` and `Damage.PreCalculateTakenDamage`; equipment display conversion | Physical points use Light x1.00, Medium x1.05, Heavy/Overload x1.10 before penetration, then `min(0.95, A/(A+50))`. Other eligible subtypes use the curve without tier bonuses. Bonuses require the curve and their own toggle. Inventory shows base protection before the physical bonus. Preserve raw stats, native coverage/bypasses, NPC armor and other defenses. See [player armor](player-armor.md). |
| Passive shields | Hero-target branch of `HealthElement.ApplyDamageModifiers` | For direct physical hits within native `BlockAngle`, reduce damage by effective Block multiplied by the preset share. Require a readied shield, cap coverage to the forward 180 degrees, and skip active blocks, rear hits, magic, status effects, and damage over time. |
| Tenacity buildup | `CharacterStatuses.BuildupStatus` prefix plus scoped `PersistentAoE.ApplyBuildupStatus` owner recovery | Scale only positive harmful buildup contributions against eligible hostile NPCs when the source is the hero or a native hero-owned summon. Compose multiplicatively with other buildup modifiers and preserve direct statuses, forced completion, native thresholds, and active-status behavior. |
| Critical and weak-spot tuning | Hero-source branch of `HealthElement.ApplyDamageModifiers` | Preserve the native +0.45 critical bonus, scale only accumulated positive critical bonus above it by 1.00/0.75/0.50/0.50, and add the preset's `WeakSpotDamageBonus` beside native precision components before outgoing pressure and material matchups. Do not mutate hero stats, item stats, or hitbox definitions. |
| Resources | Non-saved stat tweaks | Keep exactly one owned tweak per active lever. |
| Dash stamina cost | `HumanoidMovementBase.DashCost` postfix | Multiply the game's resolved dash cost by 1.00/1.15/1.30/1.30 so affordability checks and payment agree. Preserve native and general stamina multipliers. |
| Combat mana regeneration | `Hero.ManaRegen` and `Hero.PredictedManaRegen` postfixes | Scale positive regeneration only while native hero combat state is active. Apply 1.00/0.85/0.70/0.70 by preset with no shield-dependent relief. Preserve native Mana Shield reduction, post-hit regeneration locks, and all out-of-combat regeneration. |
| Positive parry-window bonus | `HeroParry.Parry(Hero, IDuration)` prefix | Scale only the duration above the native 0.05-second base by 1.00/0.75/0.50/0.50. Preserve the base, non-positive total bonuses, unscaled-time identity, and every unrelated parry consequence. |
| Parry tooltips | Transactions around `TalentTemplate.Level.Description(Talent, int)` and `ExistingItemDescriptor.ItemDescription` | Scale Parry King's temporary `StatValue` token and the exact Parrying Dagger and Radiant Shield `ModifyValue` inputs by the live positive-bonus multiplier during description resolution, then restore every shared or runtime value in postfix and finalizer paths. Keep the talent and Radiant Shield native localized wording; use the Dagger graph's resulting `ValueCalculated` with the localized Parry Window stat label and exact seconds where its static duration claim cannot express the result accurately. |
| Potion overdrinking | Transaction around `ItemSkillsInvoker.PerformImmediate`, suppression at `CharacterStatuses.BuildupStatus`, exact-status activation postfix, and `BuildupStatus.Decay` progress postfix | Classify direct flat, percentage, and timed restoration into independent Health, Mana, and Stamina buckets; send every other consumed potion to Utility. Add 40 to each matching bucket and decay all buckets at 4/1.667/1 points per second, producing 5/12/20-second first-to-third poisoning windows without combining different classes. On completion, clear all buckets and activate the single native buildup status at its exact threshold. Snapshot the relevant maxima and meter a 30% matching-resource drain, or 15% all-resource Utility drain, from actual native progress loss. Preserve healing, auxiliary effects, tooltips, Better UI presentation, icon, and active decay. |
| Standard food | Temporary overrides around `ItemSkillsInvoker.PerformImmediate` and `ExistingItemDescriptor.ItemDescription`, saved variables on the resulting native food status, and a narrow `PreventStaminaRegenDuration.PreventWithStatus` prefix | Match only the native `Consumable_ApplyStatus_FoodHealForDuration` graph on edible non-potions. Scale health rate to 0.50/0.375/0.25 and duration to x4 before the native status is created, restore item-skill overrides transactionally, and preserve native queued-healing prediction. Permit only one food-health status, selecting the greatest remaining predicted healing and then remaining time. Store the configured stamina-per-second value on that same status and apply whole-point ticks during the player-stat update. For hero `Overexertion` only, halve both native duration arguments while positive food stamina recovery is active and suppress food stamina for the complete lock. Detect the transition out, preload 0.9 seconds of the next interval, and then retain normal one-second cadence. |
| Stamina Depleted vignette | Postfix `VHeroStaminaUsedUpEffect.StartFlash`; prefix/postfix `StopFlash`; reuse the native image and dedicated post-process volume | Smooth kills only the native repeating image tween after native audio starts, then performs one eased unscaled fade in and out. Native performs no presentation override. Off hides the image and zeros the dedicated stamina-depleted volume. Preserve movement, action gating, status timing, audio, and snapshots in every mode. |
| Attack slots and recovery | Native `Difficulty` property postfixes | Add to current slots and scale current recovery without lowering another source's value. |
| Experience | Native reward getters and proficiency prefix | Scale positive rewards once at their authoritative route. |

## Enemy Runtime Safety

- Apply no template-specific runtime table.
- Exclude friends, summons, allies, inactive AI, dead actors, and discarded actors.
- Remove each owned tweak whenever eligibility, combat state, the preset, the individual toggle, or the master switch changes.
- Keep the game's native `SightLengthMultiplier` limit and every authored base distance.
- Keep enemy movement on the native multiplier route; do not alter attack animation speed, chase/leash boundaries, forced combat exit, alert gain, immediate combat, per-attack cooldowns, or factions.
- Use the extracted 469-enemy dataset only as an offline audit and testing matrix.

## Corpse Quality Contract

Corpse quality is a shared presentation and reward signal used by Steel and Bone killing-blow feedback and Blood Magic Expansion. It does not alter an enemy's actual XP award.

| Native enemy tag | Intrinsic quality | Bucket |
|---|---:|---|
| `Tier:0` | 0.050 | Meager |
| `Tier:1` | 0.125 | Meager |
| `Tier:2` | 0.230 | Meager |
| `Tier:3` | 0.425 | Worthy |
| `Tier:4` | 0.625 | Potent |
| `Tier:5` | 0.800 | Prime |
| `Tier:6` | 0.900 | Prime |
| `Tier:7` | 1.000 | Prime |

Exact native Tier tags are authoritative. Untagged enemies fall back to the 50/50 base-kill-XP and maximum-health calculation with fixed references of 700 XP and 3400 health. The audited 469-template dataset contains 449 tagged templates. Before threat-class and relative-level weighting, applying the fallback to the other 20 produces 118 Meager, 88 Worthy, 116 Potent, and 147 Prime.

After the native anchor or fallback, Elite enemies add 0.10 quality, MiniBosses add 0.175, and Bosses receive a minimum quality of 0.875. Relative enemy level then adds or subtracts 0.025 per level, capped at 0.075 in either direction. This bounded tie-breaker lets a Tier 2 Lost Knight two levels above the hero become Worthy while preventing distant future enemies from being promoted across the whole scale or old enemies from collapsing indefinitely. Do not include Steel and Bone's XP pressure, Blood Magic Expansion's XP payout handling, or another difficulty multiplier in corpse quality.

The full template audit remains varied under this formula. At hero levels 10, 20, 30, and 40, Meager stays between 23.0% and 24.1%; Worthy between 15.8% and 18.1%; Potent between 22.2% and 30.7%; and Prime between 27.3% and 38.4%. These are template counts, not encounter-frequency weights; the 20 untagged templates use the export-available health fallback because their runtime kill XP is not present in the audit CSV.

## Compatibility Contract

| Plugin | Policy |
|---|---|
| Custom Difficulty | Flag as incompatible publicly. Allow both to load; warn only for confirmed active overlapping values. |
| Tainted Combat | Conditionally compatible. Detect stamina, parry-window, slots, recovery, poise, and armor-penalty overlaps. |
| Avalon AI Overhaul | Conditionally compatible. Detect active sight, standing-footstep hearing, and combat-pursuit overlaps while leaving its camp response, investigation, and alert behavior distinct. |
| Better Movement | Compatible. Its movement multiplier can stack with Light mobility; disclose that behavior without warning. |
| Flat Arrows | Conditionally compatible. Detect its active arrow modifications and warn for active Steel and Bone player velocity or gravity controls. Its bow timing and instant-fire options do not directly overlap. |
| HarderLife | Conditionally compatible. Detect active damage, stamina, mana, sight, hearing, aggro-persistence, and food-effectiveness overlaps. Potion Poisoning buildup is distinct from its potion-effectiveness scaling; keep its parry health, backstab, extended chase boundary, and debuff duration distinct. |
| Tainted Instincts | Flag as incompatible publicly. Detect active sight-range, damage-taken, attack-slot, attack-cadence, and pursuit conflicts; allow individual Steel and Bone toggles to remove those overlaps. |

Normal operation is silent. With Grail Floating Text installed, a confirmed overlap produces one deferred Warning-styled System notice at the main menu and one detailed BepInEx warning naming the Steel and Bone toggles to disable.

## Acceptance Matrix

| Test | Expected |
|---|---|
| Master or individual toggle off | Governed route is an exact no-op and owned tweaks are removed. |
| Native 30-meter sight range | Resolves to 33/39/45 meters before other native clamping. |
| Native 20-meter hero footstep noise | Resolves to 22/24/26 meters while strength and wall handling remain native. |
| Native combat-aggro decay | Tempered is unchanged; Hardened and Crucible divide positive decay by 1.10 and 1.20 without changing chase or forced-exit decisions. |
| Friendly, allied, summon, inactive, or dead NPC | No Steel and Bone sight tweak exists. |
| Hostility or AI state changes | Eligibility reconciles within one second. |
| Existing NPC plus newly loaded NPC | Exactly one Steel and Bone sight tweak per eligible actor. |
| Exposed, Light, or ordinary common combatant | Movement resolves to 1.00/1.05/1.10 times its current native and modded value. |
| Medium armor or template weight 150-249 | Movement resolves to 1.00/1.025/1.05 times its current native and modded value. |
| Heavy armor, template weight 250+, bear, construct, flora, boss, miniboss, Critter, or non-pathing actor | No Steel and Bone movement tweak exists. |
| Eligible enemy leaves combat | Its Steel and Bone movement tweak is removed within one second. |
| Player arrows | Velocity magnitude is x1.10 on every preset; projectile damage is unchanged by the velocity control. |
| Player arrow with default gravity control | Uses 0.75x gravity on every preset without changing its native launch direction or draw strength. |
| Hostile arrow, thrown item, or non-arrow projectile | Receives no Steel and Bone gravity adjustment. |
| Standard hostile archer | Speed is scaled before trajectory solving and collision remains native. |
| Light/Medium/Heavy/Overload swap | Owned armor-penalty and Light-mobility tweaks refresh within one second; physical armor queries use x1.00/x1.05/x1.10/x1.10/x1.10 immediately before the shared curve. Test upgrades crossing load thresholds. |
| Physical versus magical armor query | Physical armor points receive the documented load-tier bonus; magical armor points do not. Both retain native eligibility and the shared player conversion curve. |
| Player armor conversion | Eligible player damage and armor prediction use the curve; only physical subtypes gain the load-tier bonus. NPCs use the original helper. Native stats/comparisons remain points. Equipment and Better UI show base protection before physical tier bonuses. Disabling the curve or its masters also removes tier bonuses. |
| Readied Block 50 shield, frontal physical hit | Passive reduction is 4% on every preset; active blocking is unchanged and never double-dips. |
| Confirmed weak spot with no native precision bonus | Adds 10%/20%/30% before the 0.95/0.90/0.85 outgoing multiplier and the material matchup. |
| Critical without a weak spot | Uses native critical damage only; Steel and Bone adds no critical damage. |
| Critical plus weak spot | Native critical, native weak spot, and Steel and Bone weak-spot bonuses are summed once before outgoing and matchup multipliers. |
| Parry King current or next rank tooltip | Shows the effective live +0.1/+0.2/+0.3 seconds on Tempered, +0.075/+0.15/+0.225 on Hardened, or +0.05/+0.1/+0.15 on Crucible through the native localized sentence. Disabling either governing toggle restores native values. |
| Numeric parry-equipment tooltip | At baseline item power, Parrying Dagger and Radiant Shield show +0.5/+0.375/+0.25 seconds across Tempered/Hardened/Crucible; native item-power modifiers remain reflected when present. Custom follows its live multiplier. Radiant Shield retains its native localized first-parry cooldown sentence; the Dagger uses the localized Parry Window label with exact seconds and retains its native text if the graph cannot supply a calculated value. Disabling either governing toggle restores native descriptions. |
| Rear, magical, status, damage-over-time, or sheathed-shield hit | No passive shield reduction. |
| Any native potion healing or auxiliary effect | Remains native, including tooltip and Better UI presentation. No Steel and Bone healing queue or health-bar prediction is created. |
| Potion Poisoning buildup | Every potion adds 40 to each matching class bucket. Tempered, Hardened, and Crucible decay buildup at 4/1.667/1 points per second, so two same-class potions are safe and a third triggers when the first-to-third span is within 5/12/20 seconds. A lone potion clears after 10/24/40 seconds. Health, Mana, Stamina, and Utility do not combine. Multi-resource restoratives contribute once to each restored resource. Triggering clears every bucket and pauses buildup while the native status is active. Health, Mana, and Stamina triggers drain 30% of each completed resource's snapshotted maximum; Utility drains 15% of maximum HP, MP, and SP. Recovery can offset the drain, Health stops at 1 HP, and Mana or Stamina can reach zero. |
| Standard food health effect | Every preset uses x4 duration. Tempered is 0.50 rate (2.00 total), Hardened is 0.375 rate (1.50 total), and Crucible is 0.25 rate (1.00 total). The native health status still drives queued-healing prediction. |
| Standard food stamina effect | Every named preset restores exactly 1 stamina per elapsed second, while Custom uses its configured 0-10 rate. Positive recovery shares the adjusted health duration and native food status, remains effective during ordinary action regeneration lockouts, and disappears with that single status. Native Overexertion lasts half as long while positive food stamina is active; food stamina pauses for that lock and discards partial tick progress. The first point follows 0.1 seconds after the lock ends, then normal one-second cadence resumes. Health recovery and the shared food timer are not paused. No fractional per-frame stamina is added. A zero rate creates neither the stamina channel nor the depletion benefit. |
| Smooth Stamina Depleted vignette | The native repeating image tween is stopped without suppressing the native StartFlash or StopFlash audio paths. The existing image performs one 0.30-second eased unscaled fade in and fade out by default. |
| Off Stamina Depleted vignette | Both the native HUD image and dedicated stamina-depleted post-process stay hidden while native audio, movement penalty, continuous-action restriction, and status timing remain active. |
| Multiple native food-health statuses | Keep only the status with the greatest remaining queued health recovery; use remaining duration as the tie-breaker. Removing the others also removes their native health-bar prediction and stamina channel. |
| Food tooltip after a preset or Custom value change | The next descriptor resolution uses the live food values, retains unrelated/native text, replaces the native health values through graph tokens, and appends exactly one unlabeled line: `Restores {rate} stamina per second for {duration}s. While active, halves Stamina Depleted duration; stamina recovery pauses while depleted.` A zero stamina rate omits the line because no stamina channel or depletion benefit is created. Already-active statuses keep their consumed values. |
| Better UI food overlay | A validated optional adapter targets the shared `GetEffects(Item, bool)` collector for icon and text overlays, or the legacy text helper only when that collector is absent. Food health/duration values are temporary transactions with nested-call and exception restoration. One typed green stamina effect is added when enabled, and the effect count matches the final collection. Zero stamina, disabled recovery, potions, and nonfood preserve their native channels. Unsupported contracts leave the optional adapter inactive with a diagnostic. Refresh timing remains owned by Better UI; gameplay acceptance remains pending. |
| Avalon AI Overhaul overlap active | Warning lists only the matching effective Steel and Bone sight, hearing, or aggro-persistence toggles. Avalon-neutral settings remain silent. |
| HarderLife overlap active | Warning lists only the matching active Steel and Bone toggles, including hearing, persistence, or consumable recovery when applicable. |
| Tainted Instincts sight tuning disabled | No sight-range overlap warning. |
| Tainted Instincts sight tuning active | Warning names `ModifyEnemySightRange`; other active exact overlaps are listed. |
| Tenacity external overlap | Matching Custom Difficulty or HarderLife outgoing-health changes and Tainted Combat poise changes name `TenacityEnabled` in the warning. |
| External overlap inactive | No in-game notification. |
| Automatic reset recovery or manual import from schema 31+ | A saved named applied preset uses the same current 52-value template as direct selection, including values absent from the backup. Fixed historical Bind defaults do not identify custom edits inside that template. Recover independent settings separately, retain disabled system toggles, and suppress intermediate preset-change events during manual import. Genuine Custom uses conservative typed recovery. |
| Recovery from older supported schemas | Retain the legacy recovery base and typed customizations, migrate the active legacy amplification value, skip removed settings, clamp restored values, and select Custom when the result differs. |
| Package | One top-level `SteelAndBone` folder with DLL and installed-user docs only. |

Config schema is 35. Version 4.8.0 changes Hardened buying/selling and potion-weight defaults; named selections apply all 52 current values while genuine Custom and independent settings retain typed recovery. Version 4.7.0 splits coupled damage, supporting-pressure and arrow settings, changes defaults, and removes shield relief from combat mana regeneration. Removed keys are skipped; the same-name combat mana regeneration value uses the current named template or keeps its new default during Custom recovery. Version 4.7.1 retains schema 34 and fixes named-template recovery without resetting current configs. A config already converted to Custom by 4.7.0 requires explicit preset reselection; do not infer provenance or overwrite subsequent user edits. The shared ExperienceMultiplier was removed in 4.5.4; five independent XP entries replace it, with no migration of the removed key. Version 4.5.0 replaces the flat elite bonus reduction with fractional EliteWeaknessBonusRetention and narrows native amplification to magical reactions. Old flat values are skipped during typed recovery; learned lessons live separately from config. Version 4.1.0 renamed `ProgressiveTenacityEnabled` to `TenacityEnabled` and changed the system from a preset-independent late-game curve to campaign-wide preset and host scaling. Version 4.2.1 expands that same setting to harmful status buildup, so schema-28 configs are backed up and regenerated rather than silently inheriting the broader meaning. Version 4.2.4 removes `ModifyArmorPhysicalProtection` so every player armor tier retains native protection on every preset. Version 4.2.6 changes `Preset` from a hybrid runtime profile into an applied template and replaces the three per-preset native-amplification settings with one live value; schema-30 configs are backed up and regenerated while compatible durable settings remain recoverable. The fixed recovery baseline remains 14.


## Progression and crime (4.5.4)

Character XP from kills, quests/objectives, exploration, and proficiency-level rewards now has four independent multipliers. Proficiency Practice XP separately controls skill advancement. Character XP defaults to x0.90/x0.80/x0.70/x0.60/x0.50 on Tempered/Hardened/Crucible/Inferno/Damnation. Proficiency practice remains at the native x1.00 on every preset, so skills develop at their normal pace while their character-XP rewards are reduced. All five rates remain independently adjustable. Discovery notifications use the adjusted reward; native XP rounding still applies.

Crime Fines is enabled by default. New assault and murder bounties use x1.5/x2/x2.5/x2.5/x2.5; theft, pickpocketing, trespassing, and lockpicking use x1.25/x1.5/x1.75/x1.75/x1.75. Both multipliers are independently adjustable. Stored bounties and scripted/custom bounties are unchanged. Native reporting, confiscation, prison, and escalation remain in control, so larger bounties can reach unforgivable-crime thresholds sooner. Setting a multiplier to 1 restores that group's native amounts for future crimes. These rules follow Difficulty Modifiers and borrowed-hero suspension.

Kills retain the native reward getter; quest and objective getters share only their own rate. ProficiencyStats.TryAddXP scales practice. HeroDevelopment.RewardExpAsPercentOfNextLevel scales only Exploration and Proficiency reasons, before native rounding; crafting and forceful awards are excluded. The location notification constructor applies the same exploration percentage adjustment for display. The source-based Crime constructor captures the selected multiplier after native archetype overrides, preserving existing quantity/source multipliers. The resulting Crime struct carries its factor through delayed reporting and later setting changes; native bounty getters, stored totals, payment and escalation are not patched. Only the six ordinary crime categories qualify. FakeCrimeSource (used by scripted ordinary crimes as well as scripted custom bounties), Custom and None remain native. No crime thresholds or severity rules are rewritten; higher bounties deliberately reach native thresholds sooner.

Local 1.25 faction assets confirm that Cuanacht's low murder bounty is 7,500 against an unforgivable threshold of 10,000. Even Tempered raises that new bounty to 11,250, making the native escalation consequential. Horns already reaches its 5,000 threshold on the lowest native murder bounty; main Dal Riata already treats Combat as unforgivable. Keep those faction distinctions and verify payment, jail eligibility and persistent escalation in game.

Automated checks cover the routing, categories, presets, recovery wiring and master/toggle/suspension gates. Campaign progression, native UI patch behavior and faction escalation still require the in-game smoke rows; enabled defaults are not a claim of completed playtesting.

Run `tools/Test-ProgressionCrimeExecutable.ps1` from the mod folder for executable reward and crime regressions, including scripted sources and captured multipliers on deferred reports. Pair it with `tools/Test-AppliedPresetContracts.ps1` and `tools/Test-DifficultyOverhaulContracts.ps1`; shared recovery checks live under the repository's `tools/` folder.

## Campaign Custom controls

See [the Inferno plan](inferno-balance-plan.md) for rationale and open gameplay gates.
All 52 values are explicit template fields; the table above is authoritative.
Combat controls include stamina regeneration, effective Mana Shield, armor K/cap,
poisoning budgets, summon damage, and hostile stamina regeneration. Logistics
controls include buying/selling prices, food/potion/arrow weights, equipment
requirements, and bonfire storage. The five presets vary selected controls while
Custom permits independent edits; requirements remain 1 and stash restriction
remains false in every named preset.

All follow Enabled, Difficulty Modifiers and borrowed-hero suspension. Prices apply to native unit prices before quantity and preserve a one-coin minimum. Requirements scale positive effective requirements and round upward, retaining native penalty and passive eligibility rules. Neutral values bypass rounding. Inventory and shop requirement caches refresh when the factor changes; inventory weight and encumbrance refresh without rewriting item templates or saved bases. `ContainerUI.CurrentWeight` adds only the configured multiplier delta to its native template-weight total, for both `SpawningDataItems` and `AllItemsVisibleOnUI()` inventory entries. Preserve native quantities, hidden-item filtering, weightless entries, potion buff-applier exclusions and the native distinction between template totals and player item-stat reductions. Live weight/gate changes trigger each active container's native change event. Bonfire restriction uses a real native popup model so the caller can restore its overlay correctly; ordinary storage remains available.

Summon damage uses current native/optional ownership and hostile faction checks, once per damage packet, alongside existing player-owned rules. Enemy stamina regeneration scales only positive live hostile NPC rates. Enemy mana regeneration is deliberately omitted because a native NPC combat consumer has not been established. Maximum enemy pools and summon reservation are deferred pending save/restore qualification. New settings participate in matching, Custom selection, typed recovery and complete named-template replacement.
