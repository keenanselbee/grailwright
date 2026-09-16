Steel and Bone
Version 4.5.4

Platforms: Windows and Linux through Proton.

Bone, flesh, stone, and spirit. Know your enemy. Strike with purpose.

Steel and Bone is a lightweight, knowledge-driven [BepInEx 5 Mono](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/50?tab=description) difficulty mod for Tainted Grail: The Fall of Avalon. Material weaknesses and resistances define the experience: learn what an enemy is made from, choose the right physical or magical answer, and read the result through reactive damage numbers.

Its supporting difficulty systems make that preparation matter through sharper enemy sight and hearing, tiered combat movement, faster and flatter arrows, clearer armor roles, slower food recovery, stronger overdrinking pressure, steadier group aggression, campaign-wide Tenacity, poise tuning, and slower progression. It does not replace enemy AI, rewrite encounters, inflate enemy health, or modify coin rewards.

MATERIAL COMBAT
---------------

Native weaknesses, resistances, and immunities run first. Native physical reactions retain their original strength; magical reactions can be amplified by preset. Steel and Bone adds one focused material rule where appropriate. Specific identities take precedence, and elites retain half of custom weakness bonuses by default.

Slash favors exposed flesh and light armor, Pierce has a medium-armor role, and Blunt has a modest heavy-armor advantage. Bone resists Slash less strongly than Pierce; native skeleton Blunt weaknesses remain intact. Living flesh receives no additional arrow bonus, and the custom arrow layer remains at or above x0.25 after preset scaling. Native resistance and immunity still apply.

With a compatible Grail Floating Text installed, ShowCombatLessons displays brief contextual lessons with matching icons once across local saves, characters, and restarts. It works independently of damage numbers and diagnostics. ResetCombatLessons forgets only Steel and Bone lessons; disabling lessons cancels pending messages while preserving learned history.

Mixed hits are resolved by damage part, so an enchanted weapon's physical strike, elemental payload, and status effect each keep their own matchup.

Bone bodies favor blunt damage and resist slash and pierce, while true Bone Undead also resist blood, bleed, and Cold. Stone bodies favor blunt and resist edges, while true Constructs additionally resist biological and Cold damage. Body material remains separate from creature identity: Stagfather and the Straw spirits keep bone-body weapon reactions without becoming Bone Undead, while Sleepwalker keeps its stone body without becoming a Construct. Against ordinary humanoids, exposed flesh is neutral to Blunt while armor makes Blunt progressively stronger from Light through Heavy. Ordinary flesh receives mild biological and edged-weapon weaknesses. Flesh undead, drowned corpses, infected flesh, sea creatures, spirits, Wyrd creatures, and flora each have distinct physical or magical answers. Wyrd creatures have no blanket Wyrdness resistance; their native and exact reactions remain authoritative. Axes gain a focused advantage against wood and flora without stacking with the ordinary slash rule. Pickaxes count as Pierce on combat hits and do not inherit that Axe-versus-flora bonus; their native mining interaction remains unchanged. Bone Undead and Constructs take x0.66 Cold damage on Hardened where native data is neutral, while focused fire-body, crystal, slime, summon, and frost-aligned reactions remain authoritative. Cold resistance changes damage and impact, not independent spell effects such as Chill. Curlghasts, Marrowghasts, Slugholders, and Snail remain Cold-neutral unless their native data says otherwise. Wet answers exact fire-aligned bodies, and Electric answers drowned skeleton sailors. Singworms, Lir's summoned tentacle, Blood Abominations, Wyrd Slimes, and Tidewraiths use exact soft-body profiles that favor cutting or neutral points over absorbed Blunt impacts.

When Soul and Service API v5 or newer is installed, Steel and Bone recognizes only the exact Soul Rend packet as Necrotic while retaining its native Generic Magical carrier. On Hardened, ordinary and sea flesh take x1.10, spirits x1.225, flora or fungus x1.175, Wyrd bodies x0.875, infected flesh x0.85, drowned x0.675, flesh undead x0.60, confirmed skeletons x0.40, and constructs x0.25. Presets and elite clamps scale those values normally. Native Generic Magical armor and resistance apply first; Soul Claim remains a protected execution outside ordinary Necrotic rules.

When Blood Magic Expansion API v10 or newer is installed, its exact Blood Magic packets use a separate Hardened matrix instead of inheriting generic blood-name matching: flesh x1.15, sea flesh x1.10, Wyrd and infected bodies x0.85, flesh undead x0.75, drowned and flora or fungus x0.65, spirits x0.30, and skeletons or constructs x0.25. Its Bleed buildup bonus composes multiplicatively with Tenacity without changing completed-proc detection or duration extensions. If the optional API is absent, the established conservative text fallback remains available for other blood effects. Blood and Necrotic therefore complement each other: living flesh favors Blood, spirits and growth favor Necrotic, and bloodless bodies resist Blood most strongly.

Direct player arrows now have their own material identity instead of acting as generic Pierce. Against ordinary humanoids, equipped armor creates a clear curve: exposed flesh is most vulnerable, Light armor remains slightly favorable, Medium is neutral, and Heavy strongly resists arrows while also resisting ordinary Pierce. Other material families retain their own arrow reactions. Fire, Electric, and other payloads keep their own matchup rather than inheriting the physical arrow penalty.

Direct player spells receive a small tiered advantage against armor, while Fire, Electric, and Cold also react to the equipped armor's native Fabric, Leather, or Metal surface. Electricity is strongest against metal, while fire remains useful against fabric, leather, and heated metal. Blood, Necrotic, Wyrdness, biological effects, and spells that already ignore armor do not receive a duplicate armor-tier bonus. Set ArrowMaterialRulesEnabled or ArmoredSpellWeaknessEnabled to false to disable either feature independently.

Material impact keeps reactions proportional to effectiveness. Every resisted direct player hit carries 60% of its resistance into reduced poise and force, without letting weaknesses amplify control. Immune or very strongly resisted hits also lose the routine small flinch. Real poise breaks, force stumbles, ragdolls, damage processing, effects, and aggro remain intact. MaterialImpactRulesEnabled disables this complete layer.

Tenacity is active from hero level 1 and grows smoothly from 40% campaign strength to 100% at level 35. Its full-strength class maxima are 12% for Trash, 18% for Normal, 30% for Elite, 38% for MiniBoss, and 50% for Boss enemies; Critters and Hero Summon targets receive none. Tempered, Hardened, and Crucible multiply the result by x0.75, x1.00, or x1.25.

Host Resolve makes large summon groups draw a proportionate response without inflating enemy health or damage. The first qualifying summon is free. Summons two through eight smoothly and evenly increase the enemy's Tenacity, reaching x1.25 for Trash, Normal, and Elite enemies, x1.50 for MiniBosses, or x1.75 for Bosses at eight qualifying summons. When the 80% cap limits an endpoint, the available headroom is distributed across the complete curve so every qualifying summon through the eighth contributes. Each living, active player-owned servant and each creature it summons counts as one when sharing the target's scene and within 50 meters of it. A dryad with two wolves counts as three creatures, independently of its service slot cost. Ownership must trace back to a native Hero Summon; unrelated allies do not qualify. Steel and Bone checks the shared host once per second. Soul and Service servants qualify without a hard dependency.

Tenacity reduces player-caused poise, force, enemy stamina, and parry stamina damage at full strength. Direct and attributable player-owned damage-over-time health damage use half strength. Harmful status buildup from the hero or a hero-owned summon also uses half strength, with status Tenacity capped at 60%; native Weak, Normal, Resistant, and immune thresholds remain authoritative. Player-owned persistent areas count, while positive statuses, direct status application, forced buildup completion, active status strength, duration and decay remain unchanged.

Hero-owned summon attacks and harmful status buildup, including those of dependent creatures, count as player-caused, so servants participate in the same rule they provoke. Effective Tenacity is capped at 80% before direct-hit counterplay; a material advantage proportionally relieves it, reaching half Tenacity at a 20% advantage. A weak spot guarantees half Tenacity without stacking. Criticals, backstabs, and generic bonuses do not count as weaknesses, and criticals receive no additional Tenacity penalty. Environmental damage, unrelated NPC combat, enemy health pools, saved NPC state, preset values, and stagger immunity remain unchanged. Set TenacityEnabled to false to disable the complete system.

The compact technique layer gives focused builds a fallback without replacing the best material counter. Pommel strikes borrow the Blunt matchup against bone, stone, and ordinary armor; heavy melee attacks partially breach custom rigid resistance; and direct area hits pressure otherwise-neutral swarms. Native reactions still take priority, and TechniqueMatchupRulesEnabled disables the complete layer.

An equipped and readied shield also provides modest passive protection against direct physical attacks from the front. Its effective vanilla Block rating supplies 8%, 10%, or 12% of that value as damage reduction by preset, while its vanilla BlockAngle controls coverage up to the forward 180 degrees. Rear attacks, magic, status effects, damage over time, sheathed shields, active blocks, and shields suppressed by Versatile Weapons receive no passive reduction.

The design is inspired by Requiem's emphasis on coherent rules, preparation, and intelligent tactical play, but Steel and Bone is not a port or total conversion. It translates that philosophy into Tainted Grail's native combat systems with independently toggleable features.

PRESETS
-------

Selecting Tempered, Hardened, or Crucible writes that preset's 29 balance values into the four adjacent Preset sections in FoA Mod Manager. Those values are ordinary live settings: changing any one of them switches the selector to Custom without undoing the edit. Selecting a named preset again reapplies its complete template and refreshes the manager display. System enable toggles, diagnostics, damage-number styling, player-arrow gravity, native multiplier limits, elite clamps, and target-family terms are not overwritten by preset changes. Prevent Food Use In Combat is the preset-governed Boolean rule value.

Tempered increases incoming health damage by 5%, reduces outgoing health damage by 5% and character XP by 10%, adds 10% base damage to confirmed weak-spot hits, keeps resource, armor-weight, recovery, poise, enemy combat movement, combat mana regeneration, positive critical-damage bonuses, positive parry-window bonuses, and dash cost neutral, gives a third same-class potion a 5-second poisoning window, uses x1.10 arrows, and raises enemy sight, hero footstep hearing range, and native aggro persistence to x1.20. Food remains usable during combat, heals at half rate for four times its native duration, and restores 1 stamina each second outside Stamina Depleted.

Hardened is the default. Incoming health damage rises by 10%, while outgoing health damage falls by 10% and character XP by 20%. Confirmed weak spots add 20% base damage. Stamina use, mana use, and native armor-weight penalties rise by 5%; dash stamina cost uses an additional x1.15; positive combat mana regeneration, accumulated positive critical-damage bonuses above the native baseline, and accumulated positive parry-window bonuses use x0.75; a third same-class potion has a 10-second poisoning window; food cannot be consumed during combat by default, heals at 37.5% rate for four times its native duration, and restores 1 stamina each second outside Stamina Depleted; agile common enemies gain up to 5% combat movement; enemy attack slots gain 1; enemy sight, hero footstep hearing range, and native aggro persistence rise to x1.40; enemy recovery and player poise damage fall by 5%; light armor movement gains 2.5%; player armor uses diminishing returns; and arrows use x1.30.

Crucible increases incoming health damage by 15%, reduces outgoing health damage by 15% and character XP by 30%, adds 30% base damage to confirmed weak-spot hits, uses 10% resource, armor-weight, recovery, poise, and enemy combat movement pressure, applies an additional x1.30 dash stamina cost, and reduces positive combat mana regeneration, accumulated positive critical-damage bonuses above the native baseline, and accumulated positive parry-window bonuses to x0.50. It gives a third same-class potion a 15-second poisoning window, prevents food consumption during combat by default, makes food heal at 25% rate for four times its native duration with 1 stamina restored each second outside Stamina Depleted, raises enemy sight, hero footstep hearing range, and native aggro persistence to x1.60, adds 2 enemy attack slots, grants 5% light armor movement, uses player armor diminishing returns, and uses x1.50 arrows.

PlayerArrowGravityMultiplier also remains independent from presets and defaults to 0.75, reducing player-arrow gravity by 25% on every preset without tilting the native launch direction.

HostileArcherAimScatter changes to 1.50, 1.25, or 1.00 meters with Tempered, Hardened, or Crucible. Editing it afterward selects Custom, and 0 restores native accuracy.

Every global modifier has its own control. Set WeakSpotDamageBonus=0 to disable only the added weak-spot reward, or set DifficultyModifiersEnabled=false to retain material combat and damage feedback while disabling the complete preset-driven layer.

VANILLA SYSTEMS
---------------

Player armor uses diminishing returns on every preset: protection = armor / (armor + 50), capped at 95%, after native penetration. 8 armor gives 13.8% protection, 28 gives 35.9%, 64 gives 56.1%, and 90 gives 64.3%. This strengthens low armor and reduces high-armor stacking; heavily armored existing characters take more damage than before. Enemies and summons keep native armor.

Equipment and attribute comparisons remain armor points. The inventory percentage, including Better UI's copied label, shows armor protection before penetration and separate defenses. Upgrades, equipment requirements, perks, NG+ adjustments, damage eligibility, shields, and IgnoreArmor remain native. ModifyPlayerArmorCurve is an independent opt-out; disabling it or Difficulty Modifiers restores native armor and its display without altering saves. Disable it when another mod replaces the player armor formula.

Steel and Bone reads the game's Light, Medium, Heavy, or Overload tier and scales native armor-weight penalties. Native thresholds, proficiency, and individual weight penalties remain in control. Light receives a modest movement bonus on higher presets.

Player arrows are scaled at the native bow launch and use 0.75x gravity by default on every preset. The separate gravity control reduces drop without changing native aim, draw strength, projectile offsets, collision, elemental payloads, or damage. Hostile NPC arrows receive preset-scaled minimum aim scatter at the native target-point route, then their speed is scaled before the game's movement-prediction and ballistic solve. Larger authored scatter and native gravity are preserved. The optional material layer modifies only the physical share of direct player arrow hits.

Enemy awareness remains native-first. Sight tuning multiplies each active hostile NPC's sight-distance stat, while hearing tuning changes only the range of hero footstep noise and preserves native strength, wall checks, armor noise, and individual NPC hearing. Aggro persistence slows only the native combat decay rate on Hardened and Crucible. Steel and Bone does not force immediate combat, extend chase boundaries, suppress combat exit, or replace target-loss rules. Friendly NPCs, summons, allies, inactive AI, and dead actors remain outside owned NPC tuning.

Positive mana regeneration is scaled only while the hero is in combat: x1.00 on Tempered, x0.75 on Hardened, and x0.50 on Crucible. Mana Shield proportionally relieves only Steel and Bone's added penalty, while the game's own Mana Shield reduction and post-hit regeneration lock remain authoritative. Positive critical-damage bonuses above the native 0.45 bonus and positive parry-window bonuses above the native 0.05-second base use the same x1.00/x0.75/x0.50 sequence. The native x1.45 critical hit, native parry base, and non-positive bonuses are unchanged. Parry King's current- and next-rank tooltips and the Parrying Dagger and Radiant Shield descriptions show their effective live bonuses. All three systems are independently toggleable and adjustable after a preset change. Dash stamina cost separately uses x1.00/x1.15/x1.30 and stacks with the resolved native and general stamina-use cost.

Potion healing, auxiliary effects, item tooltips, and Better UI presentation remain native. Steel and Bone tracks overdrinking independently for Health, Mana, Stamina, and Utility potions. Every potion adds 40 buildup to its matching class, so two same-class potions are safe. A third triggers Potion Poisoning when the first-to-third span is within 5 seconds on Tempered, 10 seconds on Hardened, or 15 seconds on Crucible; a lone potion fully clears after 10, 20, or 30 seconds respectively. Mixing classes does not combine their buildup. Direct multi-resource restoratives contribute once to every resource they restore; temporary buffs, cures, locks, regeneration effects, reset potions, and other non-restoratives share Utility. Triggering any class clears every bucket and pauses buildup during the native status. Health, Mana, or Stamina poisoning drains 30% of the matching snapshotted maximum over the status, while Utility drains 15% of maximum HP, MP, and SP. Normal recovery can offset the drain; Health stops at 1 HP, while Mana and Stamina can reach zero.

Standard food always lasts four times its native duration and restores 1 stamina in discrete one-second ticks. Tempered heals at 50% of the native rate (200% total), Hardened at 37.5% (150% total), and Crucible at 25% (100% total). Selecting Tempered sets PreventFoodUseInCombat off, while Hardened and Crucible set it on; editing the setting afterward selects Custom. When enabled, food and dishes cannot be consumed during combat, while noncombat use remains unrestricted. Blocked attempts are silent unless Grail Floating Text is installed, which shows a brief food-styled explanation. Food does not stack: when several native food statuses exist, Steel and Bone keeps only the one with the greatest remaining queued health recovery, using remaining time as the tie-breaker. Health and stamina share that status, timer, and icon. Direct stamina ticks remain effective through ordinary regeneration lockouts from sprinting, blocking, attacks, and ranged-weapon use. During true native Overexertion, however, active food halves the calculated regeneration lock and matching Stamina Depleted duration; its added stamina ticks pause for the complete lock. The first food stamina point arrives 0.1 seconds after that lock ends, then the normal one-second cadence resumes. Food health recovery and the shared status duration continue normally, so missed stamina ticks are not banked or repaid. If the food status expires or food recovery is disabled during exhaustion, the pending point is discarded. Exact-zero stamina and Potion Poisoning remain distinct because neither creates native Overexertion. The native health status still drives queued-healing prediction. Food item and active-effect descriptions use the live configured stamina rate and summarize that recovery pauses while depleted; a zero rate omits the stamina line because it disables that channel and its depletion benefit. Better UI receives the adjusted health and maximum possible stamina-recovery overlay values when installed; its normal slot refresh timing remains authoritative.

Stamina Depleted uses Smooth vignette presentation by default. Steel and Bone keeps the game's existing image but replaces its repeating flash and abrupt removal with one eased fade in and fade out over 0.30 seconds. Native restores the original presentation, while Off hides both the HUD vignette and stamina-depleted post-process. All modes retain native exhaustion audio, movement penalties, action restrictions, and status behavior. StaminaDepletedVignetteFadeSeconds adjusts the Smooth transition from 0.05 to 2 seconds.

Enemy movement tuning multiplies the game's native combat movement stat without changing attack animation speed. EnemyMovementSpeedMultiplier defaults to x1.00/x1.05/x1.10 by preset and can be tuned from x1.00 to x2.00 afterward. Exposed, Light-armored, and ordinary agile enemies such as wolves and swarms receive the full bonus. Medium-armored, Elite, Beholder, and Slugholder enemies receive at most half. Heavy-armored enemies, bears, constructs, flora, bosses, minibosses, scripted Critters, and non-pathing actors retain their vanilla speed. It applies only to living, active, hostile combatants and can also affect native movement during lunging attacks.

Vanilla attack slots are Story/Easy 1, Normal/Challenge 2, Hard 3, and Survival 4. EnemyAttackSlotBonus defaults to 0/1/2 by preset and can be customized afterward. The configured bonus adds directly to the value supplied by the game or another mod.

MAIN DIFFICULTY SETTINGS
------------------------

Enabled = true
Preset = Hardened
MaterialRuleIntensity = 1.00
VanillaAmplificationStrength = 0.35
PlayerDamagePressure = 0.10
SupportingPressure = 0.05
PassiveShieldProtectionShare = 0.10
PotionPoisoningWindowSeconds = 10.00
FoodHealthRateMultiplier = 0.375
FoodHealthDurationMultiplier = 4.00
FoodStaminaPerSecond = 1.00
ArrowVelocityMultiplier = 1.30
EnemyAwarenessMultiplier = 1.40
TenacityFactor = 1.00
KillExperienceMultiplier = 0.80
QuestExperienceMultiplier = 0.80
ExplorationExperienceMultiplier = 0.80
ProficiencyLevelExperienceMultiplier = 0.80
ProficiencyExperienceMultiplier = 1.00
ViolentCrimeFineMultiplier = 2.0
NonviolentCrimeFineMultiplier = 1.5
ArrowMaterialRulesEnabled = true
MaterialImpactRulesEnabled = true
ArmoredSpellWeaknessEnabled = true
TechniqueMatchupRulesEnabled = true
PassiveShieldProtectionEnabled = true
DifficultyModifiersEnabled = true
TenacityEnabled = true
ModifyPlayerDamageDealt = true
WeakSpotDamageBonus = 0.20
ModifyCriticalDamageBonus = true
PositiveCriticalDamageBonusMultiplier = 0.75
ModifyPlayerDamageTaken = true
ModifyStaminaUsage = true
ModifyDashStaminaCost = true
DashStaminaCostMultiplier = 1.15
ModifyManaUsage = true
ModifyCombatManaRegeneration = true
CombatManaRegenerationMultiplier = 0.75
ModifyParryWindowBonus = true
PositiveParryWindowBonusMultiplier = 0.75
ModifyPlayerPoiseDamageDealt = true
ModifyPlayerArrowVelocity = true
ModifyPlayerArrowDrop = true
PlayerArrowGravityMultiplier = 0.75
ModifyArmorWeightPenalties = true
ModifyPlayerArmorCurve = true
ModifyLightArmorMobility = true
ModifyPotionOverdrinking = true
ModifyFoodRecovery = true
PreventFoodUseInCombat = true
StaminaDepletedVignetteMode = Smooth
StaminaDepletedVignetteFadeSeconds = 0.30
ModifyEnemyAttackSlots = true
EnemyAttackSlotBonus = 1
ModifyEnemyAttackRecovery = true
ModifyEnemyMovementSpeed = true
EnemyMovementSpeedMultiplier = 1.05
ModifyHostileArrowVelocity = true
HostileArcherAimScatter = 1.25
ModifyEnemySightRange = true
ModifyEnemyHearingRange = true
ModifyEnemyAggroPersistence = true
ModifyKillExperience = true
ModifyQuestExperience = true
ModifyProficiencyExperience = true
ModifyExplorationExperience = true
ModifyProficiencyLevelExperience = true

[Difficulty - Crime]
ModifyCrimeBounties = true

COMPATIBILITY
-------------

Avalon AI Overhaul is conditionally compatible. Disable ModifyEnemySightRange, ModifyEnemyHearingRange, and ModifyEnemyAggroPersistence in Steel and Bone so Avalon can control enemy perception and pursuit without stacking modifiers. Its camp response, investigation, and alert behavior do not otherwise overlap. When both mods and Grail Floating Text are active, Steel and Bone warns at the main menu only for matching modifiers that are currently effective.

Custom Difficulty is flagged as incompatible because it changes many of the same difficulty systems. Both can load, but overlapping Steel and Bone settings must be disabled.

Tainted Combat is conditionally compatible. Disable matching stamina, parry-window, attack-slot, recovery, poise, or armor-penalty settings when both mods alter that system. Tenacity is included in warnings when its poise reduction overlaps. Its AffectFoodAndDishes option also overlaps Steel and Bone's food recovery and combat-use restriction; leave that option disabled when Steel and Bone owns food behavior.

Better Movement is compatible. Its movement multipliers stack with Steel and Bone's optional Light armor bonus; disable either modifier if the combined speed is not desired.

Versatile Weapons 0.3.0+ is an optional soft integration. A shield hidden while
the opposite weapon uses both hands grants no passive shield protection; normal
protection returns when the shield hand becomes active.

Flat Arrows is conditionally compatible. Its bow pull, release, and instant-fire options do not directly overlap, but its arrow modifications stack with Steel and Bone's player velocity and gravity changes. Disable Flat Arrows' EnableArrowModifications or disable both ModifyPlayerArrowVelocity and ModifyPlayerArrowDrop in Steel and Bone.

HarderLife is conditionally compatible. Its incoming and outgoing damage, general and action stamina, mana, enemy vision, hearing, aggro persistence, and consumable-effectiveness modifiers can stack with Steel and Bone's matching food or difficulty systems, including Tenacity's direct-health reduction. Steel and Bone's Potion Poisoning buildup tuning is distinct from HarderLife's potion effectiveness. Set matching multipliers to 1 or disable the corresponding Steel and Bone settings when an overlap warning appears. HarderLife's parry health cost, backstab bonus, extended chase boundary, and debuff duration remain distinct.

Tainted Instincts is flagged as incompatible because it can modify enemy sight, damage, attack cadence, pursuit, and combat-slot behavior. Both can load, but overlapping Steel and Bone settings must be disabled.

Steel and Bone says nothing when no overlap is active. With Grail Floating Text installed, a confirmed overlap produces one short warning-styled System notice at the main menu and lists the exact conflicting Steel and Bone toggles in BepInEx/LogOutput.log.

CONFIGURATION
-------------

BepInEx/config/ks.tgfoa.steel-and-bone.cfg

FoA Mod Manager presents common controls first, keeps related toggles and values together, groups expert rule tuning and target-family terms under Advanced sections, and places Diagnostics immediately before the final Import Previous Settings section. Version 3.8.3 removes numeric prefixes from all stored section names; the schema reset backs up the previous config and regenerates the clean layout.

DamageNumberMode defaults to AllDamage for the existing floating-number presentation. ResistAndImmuneOnly replaces numbers with RESISTED or IMMUNE on every qualifying direct hit, while ResistAndImmuneOnlyOnce shows each of those notices only once per enemy. The notice-only modes ignore neutral hits, weaknesses, and damage-over-time ticks. DamageNumbersEnabled remains the master switch for all built-in floating combat text.

Direct melee damage numbers remain visible for 2x the final duration of other damage numbers by default, making them easier to catch while the camera follows a swing. Set MeleeDamageNumberDurationMultiplier to 1 for equal timing or tune it from 1 to 3.

Bleed, Poison, Burn, and Breath status-tick numbers begin at 3x the ordinary world-space height and 0.75x the ordinary text size by default so they remain visually distinct from direct hits. DamageOverTimeNumberHeightMultiplier can be tuned from 0 to 6, and DamageOverTimeNumberScale can be tuned from 0.5 to 2.

EffectivenessFeedbackSensitivity expands or compresses resistance and weakness distance from neutral for damage-number color and hit-marker tier selection only. Selecting Tempered, Hardened, or Crucible sets it to 1.20, 1.10, or 1.00; editing it afterward selects Custom without changing combat damage, number size, or duration.

WeakSpotDamageBonus changes to 0.10, 0.20, or 0.30 with Tempered, Hardened, or Crucible. It is added beside the game's native precision bonuses before outgoing and matchup multipliers. PositiveCriticalDamageBonusMultiplier scales only critical-damage bonuses above the native 0.45 bonus by x1.00, x0.75, or x0.50; the native x1.45 critical hit is unchanged. Critical and weak-spot number size and red tint follow their combined real bonus up to x1.50 size and 50% red on unresisted hits, then fade with material resistance so heavily resisted hits remain dim; immunity remains grey. Hit-marker frames continue to report material effectiveness rather than being promoted by precision hits.

Dishonored Dynamic Crosshair 3.7.3 or newer can replace its current reticle
with eight effectiveness frames covering immunity or a direct physical or
magical hit that finalizes at exactly 1 damage, three resistance strengths, neutral
damage, and three weakness strengths, plus independent weak-spot and critical
overlays. Steel and Bone supplies the exact hit result, target, and source;
Killing Blow Mastery 2.0.6 can independently add Meager, Worthy, Potent, or
Prime killing-blow feedback and Execute previews. When both are installed,
Dishonored combines their matching results into one marker without confusing
unrelated deaths. Hero-owned summon damage can still be excluded.
Hit-feedback API v8 exposes the target- and damage-aware resolved-hit snapshot
used for that composition without owning killing-blow classification or corpse
quality.
Steel and Bone shows RESISTED instead of 1 for ineffective hits. Damage-over-
time ticks use their separate marker sizing and do not use the 1-damage frame.
The markers use the same final colors and durations as Steel and Bone's damage
numbers and remain available when DamageNumbersEnabled=false.

On an incompatible config update, Steel and Bone automatically restores compatible values that you customized while retaining new safe defaults where meanings changed. FoA Mod Manager also keeps a final Import Previous Settings tab for conservative manual recovery. Restart after importing manually.

INSTALLATION
------------

Install with Vortex as a BepInEx plugin, or place the SteelAndBone folder under BepInEx/plugins.

TROUBLESHOOTING
---------------

Enable Diagnostics for target classification, modifier, armor, projectile, enemy-awareness, and compatibility details. Repeated EnemyHearingRange messages are capped at one every two seconds. ShowGrailFloatingTextDiagnostics defaults to true and, only while Diagnostics is enabled, controls short collapsed summaries when the final target, damage, or multiplier decision changes. Disabling the GFT switch leaves detailed BepInEx logging active. Disable other damage-number overlays if duplicate combat text appears.

Equipment balance
-----------------
With Difficulty Modifiers enabled, Poison Ring grants a fixed +50% damage against poisoned enemies, and the Bleed-applying Hefty Spear grants a fixed +50% against bleeding enemies. Witchglass grants a fixed +25% outgoing status strength while keeping its native wearer penalties.

Tainted Greataxe of the Four Afflictions detonates each consumed status for up to 150% rolled weapon damage in its native 1 m area. Stormbringer has one 20% lightning chance per heavy attack, dealing 400% rolled weapon damage in its native 8 m area, with at most one burst per attack. Those coefficients no longer grow with item level; upgrades still improve weapon damage.

Catalyst Mantle keeps its native buildup bonus and now displays the effective percentage. These rules are the same across presets and suspend with Difficulty Modifiers or during borrowed-hero encounters.

Borrowed-hero encounters
------------------------
During temporary preset-hero sequences such as Sarras Afterimages, this mod automatically uses native encounter rules. Your configured settings resume when your original character returns. Ordinary Sarras exploration keeps the mod active. With Grail Floating Text 2.7.0 or newer, a short explanation appears once.


Progression and Crime
---------------------

Character XP from kills, quests/objectives, exploration, and proficiency-level rewards now has four independent multipliers. Proficiency Practice XP separately controls skill advancement. Character XP defaults to x0.90/x0.80/x0.70 on Tempered/Hardened/Crucible. Proficiency practice remains at the native x1.00 on every preset, so skills develop at their normal pace while their character-XP rewards are reduced. All five rates remain independently adjustable. Discovery notifications use the adjusted reward; native XP rounding still applies.

Crime Fines is enabled by default. New assault and murder bounties use x1.5/x2/x2.5; theft, pickpocketing, trespassing, and lockpicking use x1.25/x1.5/x1.75. Both multipliers are independently adjustable. Stored bounties and scripted/custom bounties are unchanged. A crime keeps the multiplier from when it occurred, including if witnesses report it later. Native reporting, confiscation, prison, and escalation remain in control, so larger bounties can reach unforgivable-crime thresholds sooner. Setting a multiplier to 1 restores that group's native amounts for future crimes. These rules follow Difficulty Modifiers and borrowed-hero suspension.

Config schema 33 replaces the old shared ExperienceMultiplier. The old config is backed up; compatible customized settings are recovered, but the removed shared XP value is skipped. The new settings use their preset defaults.
