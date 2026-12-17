Steel and Bone
Version 4.8.5

Wyrdspawn controls
-----------------
In FoA Mod Manager, Wyrdspawn > Damage From Wyrdspawn and Damage To Wyrdspawn separately scale ordinary Wyrdspawn health damage against you and your owned summons. Both default to 1 and allow 0.25-3. Lower Damage From to soften their attacks; raise Damage To to make them less durable without easing other enemies. These require Difficulty Modifiers and remain independent of presets. Exact native template identities exclude Wyrdstalkers, Wyrdspirits, tutorial, challenge, ice, and charred variants.

Fixed Matchups
--------------
Enable Fixed Matchups to replace each resolved nonimmune resistance with Resistance Multiplier (default 0.50, range 0.05-0.95) and each resolved weakness with Weakness Multiplier (default 1.25, range 1.05-2). Set weakness to 1.50 if preferred. This is off by default and independent of presets. Native and material effects, including elite limits, resolve first; fixed values then replace the resulting matchup strength. Neutral matchups and native immunity remain intact. Armor, Tenacity, and general damage settings still apply separately, so these are matchup multipliers rather than guaranteed final health-damage ratios. Mixed attacks retain component weighting, and feedback and Tenacity relief use the same resolved values. Heavy attacks do not further soften a resistance held at the fixed value.

Standard food health-recovery duration tooltips display up to three decimal places, so floating-point artifacts such as 479.9998 display as 480. Actual duration and healing remain unchanged.

Better UI food overlays support both its shared icon/text collector and the older text helper. Adjusted health and duration include one matching green stamina effect; zero stamina omits it. Unsupported parent contracts leave this optional integration inactive and report a diagnostic. Better UI still owns refresh timing; in-game verification of the updated overlays remains pending.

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

Tenacity is active from hero level 1 and grows smoothly from 40% campaign strength to 100% at level 35. Its full-strength class maxima are 12% for Trash, 18% for Normal, 30% for Elite, 38% for MiniBoss, and 50% for Boss enemies; Critters and Hero Summon targets receive none. Tempered, Hardened, Crucible, Inferno, and Damnation multiply the result by x0.75, x1.00, x1.25, x1.35, or x1.45.

Host Resolve makes large summon groups draw a proportionate response without inflating enemy health or damage. The first qualifying summon is free. Against a lone enemy, summons two through eight evenly increase the enemy's Tenacity, reaching maximum factors of x1.25 for Trash, Normal, and Elite enemies, x1.50 for MiniBosses, or x1.75 for Bosses, subject to the overall 80% cap. Each living, active player-owned servant and each creature it summons counts as one when sharing the target's scene and within 50 meters of it. A dryad with two wolves counts as three creatures, independently of its service slot cost. Ownership must trace back to a native Hero Summon; unrelated allies do not qualify. Each additional eligible enemy fighting you or your summons within that same range reduces only the summon-added Tenacity by 10%, up to 50%. This adjustment changes gradually as enemies join or leave combat; normal campaign Tenacity remains intact. The shared snapshot updates at most once per gameplay second. Soul and Service servants qualify without a hard dependency.

Tenacity reduces player-caused poise, force, and direct enemy stamina damage at full strength. Parry stamina damage uses half strength, retaining native parry and perk scaling. Direct and attributable player-owned damage-over-time health damage use half strength. Harmful status buildup from the hero or a hero-owned summon also uses half strength, with status Tenacity capped at 60%; native Weak, Normal, Resistant, and immune thresholds remain authoritative. Player-owned persistent areas count, while positive statuses, direct status application, forced buildup completion, active status strength, duration and decay remain unchanged.

Hero-owned summon attacks and harmful status buildup, including those of dependent creatures, count as player-caused, so servants participate in the same rule they provoke. Effective Tenacity is capped at 80% before direct-hit counterplay; a material advantage proportionally relieves it, reaching half Tenacity at a 20% advantage. A weak spot guarantees half Tenacity without stacking. Criticals, backstabs, and generic bonuses do not count as weaknesses, and criticals receive no additional Tenacity penalty. Environmental damage, unrelated NPC combat, enemy health pools, saved NPC state, preset values, and stagger immunity remain unchanged. Set TenacityEnabled to false to disable the complete system.

The compact technique layer gives focused builds a fallback without replacing the best material counter. Pommel strikes borrow the Blunt matchup against bone, stone, and ordinary armor; heavy melee attacks partially breach custom rigid resistance; and direct area hits pressure otherwise-neutral swarms. Native reactions still take priority, and TechniqueMatchupRulesEnabled disables the complete layer.

An equipped and readied shield also provides modest passive protection against direct physical attacks from the front. Its effective vanilla Block rating supplies 8% of that value as damage reduction on every preset, while its vanilla BlockAngle controls coverage up to the forward 180 degrees. Rear attacks, magic, status effects, damage over time, sheathed shields, active blocks, and shields suppressed by Versatile Weapons receive no passive reduction.

The design is inspired by Requiem's emphasis on coherent rules, preparation, and intelligent tactical play, but Steel and Bone is not a port or total conversion. It translates that philosophy into Tainted Grail's native combat systems with independently toggleable features.

PRESETS
-------

Selecting Tempered, Hardened, Crucible, Inferno, or Damnation writes that preset's 52 balance values into the adjacent Preset sections in FoA Mod Manager. Those values are ordinary live settings: changing any one of them switches the selector to Custom without undoing the edit. Selecting a named preset again reapplies its complete template and refreshes the manager display. System enable toggles, diagnostics, damage-number styling, player-arrow gravity, native multiplier limits, elite clamps, and target-family terms are not overwritten by preset changes. Prevent Food Use In Combat is the preset-governed Boolean rule value.

Tempered keeps incoming health damage native, reduces outgoing health damage by 5% and character XP by 10%, and adds 10% base damage to confirmed weak spots. Resource costs, combat regeneration, poise and attack recovery stay neutral. A third same-class potion risks poisoning within 5 seconds. Food remains usable in combat; the material, awareness and Tenacity systems still apply.

Hardened is the default. Incoming health damage rises by 10%, outgoing damage falls by 10%, and character XP falls by 20%. Confirmed weak spots add 15% base damage. Stamina, mana and armor-weight costs rise by 5%; positive combat mana regeneration uses x0.85; extra critical and parry bonuses use x0.75. A third same-class potion risks poisoning within 12 seconds. Buying prices use x1.05, selling prices x0.95, and potion weight x2. Existing food, movement, awareness, dash and group-pressure rules remain active.

Crucible increases incoming health damage by 20%, reduces outgoing damage by 15% and character XP by 30%, and adds 20% base damage to confirmed weak spots. Stamina, mana and armor-weight costs rise by 10%; positive combat mana regeneration uses x0.70; extra critical and parry bonuses use x0.50. A third same-class potion risks poisoning within 20 seconds. Combat stamina regeneration uses x0.95, Mana Shield effectiveness x0.90, and hostile stamina regeneration x1.15. Buying/selling prices use x1.10/x0.90; food/potion/arrow weight uses x1.50/x3/x1.25. Player arrows use x1.10 speed on every preset; hostile arrows use x1.10/x1.30/x1.50/x1.50/x1.50. Survival with native attribute soft caps is the calibration target; other base-game difficulties stack with these settings. Full multi-build campaign and NG+ balance still require playtesting.

Inferno uses x1.50 material-rule intensity, x1.30 incoming health damage, x0.80 outgoing damage, x1.15 stamina/mana costs, x0.90 combat stamina regeneration, x0.85 Mana Shield effectiveness, x1.35 Tenacity, x0.85 attack-slot recovery delay, and x1.25 hostile stamina regeneration. Summons receive an additional x0.90 outgoing multiplier but retain their durability. Character XP is x0.60 across kills, quests, exploration, and skill-level awards; skill practice remains x1.00. Buying/selling prices use x1.15/x0.85; food/potion/arrow weight uses x2/x4/x1.50. Other upper-tier combat, food, potion, and crime values match Crucible.

Damnation extends Inferno with x1.50 incoming damage, x0.70 outgoing damage, x1.25 stamina/mana costs, x0.80 combat stamina regeneration, x0.75 Mana Shield effectiveness, x1.65 material intensity, and x1.45 Tenacity. Enemies gain three additional attack slots, x0.75 slot recovery delay, and x1.45 stamina regeneration. Summon outgoing damage uses x0.80. Character XP is x0.50 while practice remains x1.00. Buying/selling prices use x1.20/x0.80; food/potion/arrow weight uses x2.50/x5/x1.75. Other values retain Inferno's limits. The stronger combat step is a tuning candidate awaiting multi-build campaign validation. Existing named Damnation selections receive the current template on startup; Custom retains individual values.

The Inferno idea came from Alexandrious1, whose feedback, configuration experiments, and in-game testing helped shape this rebalance: https://next.nexusmods.com/profile/Alexandrious1

All named presets retain K50 armor, the 95% protection cap, native equipment requirements, and bonfire storage. Custom remains available for personal restrictions. The menu orders all five named presets from Tempered to Damnation, with Custom last.

PlayerArrowGravityMultiplier also remains independent from presets and defaults to 0.75, reducing player-arrow gravity by 25% on every preset without tilting the native launch direction.

HostileArcherAimScatter changes to 1.50, 1.25, 1.00, 1.00, or 1.00 meters with Tempered, Hardened, Crucible, Inferno, or Damnation. Editing it afterward selects Custom, and 0 restores native accuracy.

Every global modifier has its own control. Set WeakSpotDamageBonus=0 to disable only the added weak-spot reward, or set DifficultyModifiersEnabled=false to retain material combat and damage feedback while disabling the complete preset-driven layer.

VANILLA SYSTEMS
---------------

Player armor uses diminishing returns on every preset: protection = armor / (armor + 50), capped at 95%, after native penetration. 8 armor gives 13.8% protection, 28 gives 35.9%, 64 gives 56.1%, and 90 gives 64.3%. This strengthens low armor and reduces high-armor stacking; heavily armored existing characters take more damage than before. Enemies and summons keep native armor.

Armor Tier Protection multiplies physical armor points by x1.00 in Light, x1.05 in Medium, and x1.10 in Heavy or Overload on every preset, before penetration and the curve. Magical armor receives no tier bonus. At 90 armor, Heavy raises physical protection from 64.3% to 66.4% before penetration.

Equipment and attribute comparisons remain armor points. The inventory percentage, including Better UI's copied label, shows base protection before the physical-only tier bonus, penetration, and separate defenses. Upgrades, equipment requirements, perks, NG+ adjustments, damage eligibility, shields, and IgnoreArmor remain native. ModifyArmorTierProtection independently disables the tier bonuses. They also require ModifyPlayerArmorCurve and Difficulty Modifiers; disabling either restores native armor and its display without altering saves. Disable the curve when another mod replaces the player armor formula.

Steel and Bone reads the game's Light, Medium, Heavy, or Overload tier and scales native armor-weight penalties. Native thresholds, proficiency, and individual weight penalties remain in control. Light receives a modest movement bonus on higher presets.

Player arrows are scaled at the native bow launch and use 0.75x gravity by default on every preset. The separate gravity control reduces drop without changing native aim, draw strength, projectile offsets, collision, elemental payloads, or damage. Hostile NPC arrows receive preset-scaled minimum aim scatter at the native target-point route, then their speed is scaled before the game's movement-prediction and ballistic solve. Larger authored scatter and native gravity are preserved. The optional material layer modifies only the physical share of direct player arrow hits.

Enemy awareness remains native-first. Sight tuning multiplies each active hostile NPC's sight-distance stat, while hearing tuning changes only the range of hero footstep noise and preserves native strength, wall checks, armor noise, and individual NPC hearing. Aggro persistence slows only the native combat decay rate on Hardened, Crucible, Inferno, and Damnation. Steel and Bone does not force immediate combat, extend chase boundaries, suppress combat exit, or replace target-loss rules. Friendly NPCs, summons, allies, inactive AI, and dead actors remain outside owned NPC tuning.

Positive mana regeneration is scaled only while the hero is in combat: x1.00 on Tempered, x0.85 on Hardened, and x0.70 on Crucible/Inferno/Damnation. Mana Shield no longer relieves this added multiplier; native shield reduction and post-hit regeneration locks still apply first. Positive critical-damage bonuses above the native 0.45 bonus and positive parry-window bonuses above the native 0.05-second base separately use x1.00/x0.75/x0.50/x0.50/x0.50. Native critical and parry bases and non-positive bonuses are unchanged. Parry tooltips show effective live bonuses. All three systems are independently toggleable and adjustable. Dash stamina cost uses x1.00/x1.15/x1.30/x1.30/x1.30 and stacks with resolved native and general stamina-use cost.

Potion healing, auxiliary effects, item tooltips, and Better UI presentation remain native. Steel and Bone tracks overdrinking independently for Health, Mana, Stamina, and Utility potions. Every potion adds 40 buildup to its matching class, so two same-class potions are safe. A third triggers Potion Poisoning when the first-to-third span is within 5 seconds on Tempered, 12 seconds on Hardened, or 20 seconds on Crucible/Inferno/Damnation; a lone potion fully clears after 10, 24, or 40 seconds respectively. Mixing classes does not combine their buildup. Direct multi-resource restoratives contribute once to every resource they restore; temporary buffs, cures, locks, regeneration effects, reset potions, and other non-restoratives share Utility. Triggering any class clears every bucket and pauses buildup during the native status. Health, Mana, or Stamina poisoning assigns a drain budget of 30% of the matching snapshotted maximum over the status, while Utility assigns 15% of maximum HP, MP, and SP. Stamina-use modifiers also affect actual stamina loss; the two authored fractions are independently configurable. Normal recovery can offset the drain; Health stops at 1 HP, while Mana and Stamina can reach zero.

Standard food always lasts four times its native duration and restores 1 stamina in discrete one-second ticks. Tempered heals at 50% of the native rate (200% total), Hardened at 37.5% (150% total), and Crucible/Inferno/Damnation at 25% (100% total). Selecting Tempered sets PreventFoodUseInCombat off, while Hardened, Crucible, Inferno, and Damnation set it on; editing the setting afterward selects Custom. When enabled, food and dishes cannot be consumed during combat, while noncombat use remains unrestricted. Blocked attempts are silent unless Grail Floating Text is installed, which shows a brief food-styled explanation. Food does not stack: when several native food statuses exist, Steel and Bone keeps only the one with the greatest remaining queued health recovery, using remaining time as the tie-breaker. Health and stamina share that status, timer, and icon. Direct stamina ticks remain effective through ordinary regeneration lockouts from sprinting, blocking, attacks, and ranged-weapon use. During true native Overexertion, however, active food halves the calculated regeneration lock and matching Stamina Depleted duration; its added stamina ticks pause for the complete lock. The first food stamina point arrives 0.1 seconds after that lock ends, then the normal one-second cadence resumes. Food health recovery and the shared status duration continue normally, so missed stamina ticks are not banked or repaid. If the food status expires or food recovery is disabled during exhaustion, the pending point is discarded. Exact-zero stamina and Potion Poisoning remain distinct because neither creates native Overexertion. The native health status still drives queued-healing prediction. Food item and active-effect descriptions use the live configured stamina rate and summarize that recovery pauses while depleted; a zero rate omits the stamina line because it disables that channel and its depletion benefit. Better UI receives the adjusted health and maximum possible stamina-recovery overlay values when installed; its normal slot refresh timing remains authoritative.

Stamina Depleted uses Smooth vignette presentation by default. Steel and Bone keeps the game's existing image but replaces its repeating flash and abrupt removal with one eased fade in and fade out over 0.30 seconds. Native restores the original presentation, while Off hides both the HUD vignette and stamina-depleted post-process. All modes retain native exhaustion audio, movement penalties, action restrictions, and status behavior. StaminaDepletedVignetteFadeSeconds adjusts the Smooth transition from 0.05 to 2 seconds.

Enemy movement tuning multiplies the game's native combat movement stat without changing attack animation speed. EnemyMovementSpeedMultiplier defaults to x1.00/x1.05/x1.10 by preset and can be tuned from x1.00 to x2.00 afterward. Exposed, Light-armored, and ordinary agile enemies such as wolves and swarms receive the full bonus. Medium-armored, Elite, Beholder, and Slugholder enemies receive at most half. Heavy-armored enemies, bears, constructs, flora, bosses, minibosses, scripted Critters, and non-pathing actors retain their vanilla speed. It applies only to living, active, hostile combatants and can also affect native movement during lunging attacks.

Vanilla attack slots are Story/Easy 1, Normal/Challenge 2, Hard 3, and Survival 4. EnemyAttackSlotBonus defaults to 0/1/2 by preset and can be customized afterward. The configured bonus adds directly to the value supplied by the game or another mod.

MAIN DIFFICULTY SETTINGS
------------------------

Enabled = true
Preset = Hardened
MaterialRuleIntensity = 1.00
VanillaAmplificationStrength = 0.35
PlayerDamageDealtMultiplier = 0.90
PlayerDamageTakenMultiplier = 1.10
StaminaUsageMultiplier = 1.05
ManaUsageMultiplier = 1.05
ArmorWeightPenaltyMultiplier = 1.05
PlayerPoiseDamageMultiplier = 0.95
EnemyAttackRecoveryMultiplier = 0.95
LightArmorMovementMultiplier = 1.025
PassiveShieldProtectionShare = 0.08
PotionPoisoningWindowSeconds = 12.00
FoodHealthRateMultiplier = 0.375
FoodHealthDurationMultiplier = 4.00
FoodStaminaPerSecond = 1.00
PlayerArrowVelocityMultiplier = 1.10
HostileArrowVelocityMultiplier = 1.30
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
WeakSpotDamageBonus = 0.15
ModifyCriticalDamageBonus = true
PositiveCriticalDamageBonusMultiplier = 0.75
ModifyPlayerDamageTaken = true
ModifyStaminaUsage = true
ModifyDashStaminaCost = true
DashStaminaCostMultiplier = 1.15
ModifyManaUsage = true
ModifyCombatManaRegeneration = true
CombatManaRegenerationMultiplier = 0.85
ModifyParryWindowBonus = true
PositiveParryWindowBonusMultiplier = 0.75
ModifyPlayerPoiseDamageDealt = true
ModifyPlayerArrowVelocity = true
ModifyPlayerArrowDrop = true
PlayerArrowGravityMultiplier = 0.75
ModifyArmorWeightPenalties = true
ModifyPlayerArmorCurve = true
ModifyArmorTierProtection = true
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

EffectivenessFeedbackSensitivity expands or compresses resistance and weakness distance from neutral for damage-number color and hit-marker tier selection only. Selecting Tempered, Hardened, Crucible, Inferno, or Damnation sets it to 1.20, 1.10, 1.00, 1.00, or 1.00; editing it afterward selects Custom without changing combat damage, number size, or duration.

WeakSpotDamageBonus changes to 0.10, 0.15, 0.20, 0.20, or 0.20 with Tempered, Hardened, Crucible, Inferno, or Damnation. It is added beside the game's native precision bonuses before outgoing and matchup multipliers. PositiveCriticalDamageBonusMultiplier scales only critical-damage bonuses above the native 0.45 bonus by x1.00, x0.75, or x0.50; the native x1.45 critical hit is unchanged. Critical and weak-spot number size and red tint follow their combined real bonus up to x1.50 size and 50% red on unresisted hits, then fade with material resistance so heavily resisted hits remain dim; immunity remains grey. Hit-marker frames continue to report material effectiveness rather than being promoted by precision hits.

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

On an incompatible config update, Steel and Bone restores a saved named preset to its current complete template and recovers compatible independent settings. Genuine Custom settings retain compatible edits, with new defaults where meanings changed. This named-preset rule applies to backups from schema 31 onward; older backups retain conservative typed recovery. FoA Mod Manager also keeps a final Import Previous Settings tab using the same rules. Restart after importing manually. If 4.7.0 already changed your named preset to Custom during an upgrade, reselect your intended preset once; compatible Custom configurations retain their edits rather than guessing which edits were intentional.

INSTALLATION
------------

Install with Vortex as a BepInEx plugin, or place the SteelAndBone folder under BepInEx/plugins.

TROUBLESHOOTING
---------------

Enable Diagnostics for target classification, modifier, armor, projectile, enemy-awareness, and compatibility details. Repeated EnemyHearingRange messages are capped at one every two seconds. ShowGrailFloatingTextDiagnostics defaults to true and, only while Diagnostics is enabled, controls short collapsed summaries when the final target, damage, or multiplier decision changes. Disabling the GFT switch leaves detailed BepInEx logging active. Disable other damage-number overlays if duplicate combat text appears.

Item Tweaks
-----------
[Item Tweaks] EnableItemTweaks=true enables targeted equipment and archery adjustments, including The Best Offense, Respite in Cruelty, the Garb stamina returns, and Unending Volley's stamina refund. Turning it off restores their native behavior. This toggle requires Difficulty Modifiers, suspends during borrowed-hero encounters, and is not changed by preset selection.

The five Perceval pieces now grant 50% total Mana Shield instead of 100%. Their dual-wield melee bonus keeps its 60% combined base, with half the native upgrade gain: 81% at internal item level 7 and 111% at level 17. Existing items and tooltips follow the same values; disabling Item Tweaks restores native behavior. The separate effectiveness multiplier applies to the effective total shield: an otherwise eligible 50% contribution becomes 50/50/45/42.5/37.5% on Tempered/Hardened/Crucible/Inferno/Damnation.

Poison Ring and the Bleed-applying Hefty Spear have their conditional damage bonuses reduced to a fixed +50%. Witchglass has its outgoing status strength reduced to a fixed +25%. These bonuses no longer grow with item level.

Tainted Greataxe of the Four Afflictions has heavy detonations reduced to at most 150% rolled weapon damage per consumed status in its native 1 m area, with no coefficient growth from upgrades. Each contribution is bounded by its status's full duration or buildup.

Undertow Bloom Vest converts a fixed 50% of sneak damage bonus into critical damage, capped at +200 percentage points before other stat multipliers. Older copies also lose their extra conversion-coefficient growth. Anchor's intrinsic critical damage bonus is reduced from +200% to +100%. The Lightning loses item-level growth in its lightning multiplier, fixing it at 120% weapon damage. Weapon upgrades still increase underlying weapon damage.

Sixteen powerful bows receive individual base-damage tuning to narrow early premium light-bow jumps while preserving stronger heavy bows and late rewards. Ordinary bows retain native damage. Advanced ordinary arrow base damage retains its first 10 points and half the excess; scripted ammunition is excluded. These adjustments precede buffs and preserve normal weapon upgrade increments. NPC weapon damage remains native. Deadeye's weak-spot bonus starts at +50%, gains two percentage points per internal item level, and caps at +100% at level 25. Its accuracy condition and normal weapon damage upgrades remain native.

Corpsebinder chest, helm and gloves, Fleetshot boots and vambraces, Strong Arrow, and retained legacy critical accessories have smaller standout bonuses. Affected ranged-damage and draw-speed bonuses gain half as much per item level. Unending Volley restores 5/10 stamina per arrow weak-spot hit instead of 10/20. Other talents, item effects, arrow recipes and mobility bonuses retain their native behavior.

The Best Offense uses the native 20/40/60% armor coefficient and normalization to add armor-based damage to eligible primary melee strikes before target defenses and subsequent damage modifiers, with no repeated secondary/proc contribution. Respite in Cruelty retains its native 20/30/40% proc chances but restores 25% of maximum stamina instead of a full refill. Crow's Garb and Fledgeling's Garb retain 15%/10% returns based on actual health removed, excluding overkill. These changes follow Item Tweaks and borrowed-hero suspension.

Catalyst Mantle separately displays its effective buildup bonus while Difficulty Modifiers is enabled, even with Item Tweaks off.

Borrowed-hero encounters
------------------------
During temporary preset-hero sequences such as Sarras Afterimages, this mod automatically uses native encounter rules. Your configured settings resume when your original character returns. Ordinary Sarras exploration keeps the mod active. With Grail Floating Text 2.7.0 or newer, a short explanation appears once.


Progression and Crime
---------------------

Character XP from kills, quests/objectives, exploration, and proficiency-level rewards now has four independent multipliers. Proficiency Practice XP separately controls skill advancement. Character XP defaults to x0.90/x0.80/x0.70/x0.60/x0.50 on Tempered/Hardened/Crucible/Inferno/Damnation. Proficiency practice remains at the native x1.00 on every preset, so skills develop at their normal pace while their character-XP rewards are reduced. All five rates remain independently adjustable. Discovery notifications use the adjusted reward; native XP rounding still applies.

Crime Fines is enabled by default. New assault and murder bounties use x1.5/x2/x2.5/x2.5/x2.5; theft, pickpocketing, trespassing, and lockpicking use x1.25/x1.5/x1.75/x1.75/x1.75. Both multipliers are independently adjustable. Stored bounties and scripted/custom bounties are unchanged. A crime keeps the multiplier from when it occurred, including if witnesses report it later. Native reporting, confiscation, prison, and escalation remain in control, so larger bounties can reach unforgivable-crime thresholds sooner. Setting a multiplier to 1 restores that group's native amounts for future crimes. These rules follow Difficulty Modifiers and borrowed-hero suspension.

Config schema 36 backs up and regenerates older configs because numeric preset identities changed. Source-schema-aware recovery preserves old Custom and Inferno selections in automatic upgrades and Import Previous Settings, and saves readable names. Compatible Custom edits and independent settings retain the normal typed recovery policy. Backups predating applied presets or containing missing/invalid preset type or default metadata recover compatible individual settings as Custom. The fixed recovery baseline remains available. Configs from newer unsupported schemas are left intact.

CUSTOM CAMPAIGN OPTIONS
-----------------------

Advanced Combat and Advanced Logistics add independent summon incoming/outgoing damage, hostile stamina regeneration, positive player combat stamina regeneration, effective total Mana Shield, armor curve constant/cap, potion drain budgets, buy/sell prices, food/potion/arrow weight, equipment attribute requirements, and bonfire stash access. Named presets apply their complete combat and logistics values while retaining the K=50/95% armor curve, 30%/15% potion budgets, native requirements, and bonfire storage. Editing any value selects Custom. Requirement increases round up and preserve native penalties/passive eligibility; weights retain weightless items, and shop unit prices retain a one-coin minimum. Container totals include the Custom weight multipliers for stored items and unspawned loot, and open containers refresh when weights or their gates change. Native container totals still use template weights; player-only weight reductions retain their native carried-inventory behavior. These options follow Difficulty Modifiers and borrowed-hero suspension.

Choose Damnation for the strongest named template, then edit individual values to make a Custom setup. Global ManaShieldEffectiveness affects the effective total from every source and compounds with targeted Perceval adjustments. Enemy maximum-resource scaling, enemy mana regeneration, and extra summon mana reservation are not implemented controls.
