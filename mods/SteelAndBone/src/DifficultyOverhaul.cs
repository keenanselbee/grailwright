using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using Awaken.TG.Assets;
using Awaken.TG.Main.AI;
using Awaken.TG.Main.AI.Combat.Attachments;
using Awaken.TG.Main.AI.Combat.Utils;
using Awaken.TG.Main.AI.Fights.Projectiles;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Animations.FSM.Heroes.Machines;
using Awaken.TG.MVC;
using Awaken.TG.MVC.Events;
using Awaken.TG.Main.Animations.FSM.Npc.Machines;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.Fights;
using Awaken.TG.Main.Fights.DamageInfo;
using Awaken.TG.Main.Fights.Factions;
using Awaken.TG.Main.Fights.Factions.Crimes;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Fights.Utils;
using Awaken.TG.Main.General.StatTypes;
using Awaken.TG.Main.Grounds;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Development;
using Awaken.TG.Main.Heroes.Development.Talents;
using Awaken.TG.Main.Heroes.Combat;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Heroes.Items.Attachments;
using Awaken.TG.Main.Heroes.Items.Tooltips.Descriptors;
using Awaken.TG.Main.Heroes.Stats;
using Awaken.TG.Main.Heroes.Stats.Controls;
using Awaken.TG.Main.Heroes.Statuses;
using Awaken.TG.Main.Heroes.Statuses.BuildUp;
using Awaken.TG.Main.Heroes.Statuses.Duration;
using Awaken.TG.Main.Rendering;
using Awaken.TG.Main.Heroes.Stats.Tweaks;
using Awaken.TG.Main.Locations.Attachments.Elements;
using Awaken.TG.Main.Locations;
using Awaken.TG.Main.Settings.Gameplay;
using Awaken.TG.Main.Skills;
using Awaken.TG.Main.Skills.Passives;
using Awaken.TG.Main.Stories.Quests;
using Awaken.TG.Main.Stories.Quests.Objectives;
using Awaken.TG.Main.Templates;
using Awaken.TG.Main.UI.HUD.Notifications;
using Awaken.TG.Main.UI.HUD.AdvancedNotifications.LeftScreen.LocationDiscovery;
using Awaken.TG.Main.Utility.RichEnums;
using Awaken.TG.Main.VisualGraphUtils;
using Awaken.TG.MVC.Utils;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using DG.Tweening;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace SteelAndBone
{
    public sealed partial class SteelAndBonePlugin
    {
        private const string AvalonAiOverhaulPluginGuid = "AvalonAIOverhaul";
        private const string CustomDifficultyPluginGuid = "jonanoj.CustomDifficulty";
        private const string FlatArrowsPluginGuid = "RedJohn260.FlatArrows";
        private const string HarderLifePluginGuid = "fuwuvi.HarderLife";
        private const string TaintedCombatPluginGuid = "kane.tgfoa.tainted-combat";
        private const string TaintedInstinctsPluginGuid = "kane.tgfoa.tainted-instincts";
        private const string VersatileWeaponsApiTypeName =
            "VersatileWeapons.VersatileWeaponsApi";
        private const float NeutralTolerance = 0.0001f;
        private const float NativeBaseParryWindowSeconds = 0.05f;
        private const string ParryKingTalentTemplateName = "DEX_Talent_IncreaseParryWindow";
        private const string ParryKingTalentValueName = "StatValue";
        private const string ParryingDaggerTemplateGuid = "d87790c35c3dfa747877e86091f7b5ba";
        private const string RadiantShieldTemplateGuid = "f1036ca31edbaaf4c867766a460c1f82";
        private const string ParryingDaggerSkillGraphGuid = "e699a32c4d76b8b48aa933b6586a5bca";
        private const string RadiantShieldParrySkillGraphGuid = "774e96217c0f56f438793c03e8cb87c2";
        private const string ParryItemModifyValueName = "ModifyValue";
        private const string ParryItemCalculatedValueName = "ValueCalculated";
        private const float NativeCriticalDamageBonus = 0.45f;
        private const float DifficultyRefreshIntervalSeconds = 1.0f;
        private const float DifficultyDiagnosticIntervalSeconds = 1.0f;
        private const float EnemyHearingRangeDiagnosticIntervalSeconds = 2.0f;
        private const string StandardFoodRecoveryGraphGuid = "1c2da8428b5a74142b93ed84593676a9";
        private const string FoodRecoveryStatusGuid = "432685012b6577f48a92c6ae8eb377cb";
        private const string PotionPoisoningStatusGuid = "60a2ed0287e14c944b53b6ab5870becd";
        private const string FlatPotionRestorationGraphGuid = "acd627b35fa17234aa6b00ea69faf646";
        private const string PercentPotionRestorationGraphGuid = "d5ab45e7eb066a84ea55f9ab4f78b92f";
        private const string TimedPotionRestorationGraphGuid = "4d431d204820819429d8f7bac4177644";
        private const float NativePotionPoisoningBuildup = 60.0f;
        private const float NativePotionPoisoningThreshold = 100.0f;
        private const float PotionPoisoningBuildupPerPotion = 40.0f;
        private const float ResourcePotionPoisoningDrainFraction = 0.30f;
        private const float UtilityPotionPoisoningDrainFraction = 0.15f;
        private const float FoodStaminaTickSeconds = 1.0f;
        private const float FoodStaminaPostOverexertionDelaySeconds = 0.10f;
        private const float FoodOverexertionDurationMultiplier = 0.50f;
        private const float FoodCombatNotificationCooldownSeconds = 0.75f;
        private const float MaterialImpactResistanceInheritance = 0.60f;
        private const float StrongResistanceFlinchThreshold = 0.35f;
        private const float TenacityStartLevel = 1.0f;
        private const float TenacityFullLevel = 35.0f;
        private const float TenacityStartingStrength = 0.40f;
        private const float TenacityMaximum = 0.80f;
        private const float TenacityStatusMaximum = 0.60f;
        private const float HostResolveSnapshotIntervalSeconds = 1.0f;
        private const float HostResolveRange = 50.0f;
        private const int HostResolveSummonCountCap = 8;
        private const float CommonHostResolveMaximum = 1.25f;
        private const float MiniBossHostResolveMaximum = 1.50f;
        private const float BossHostResolveMaximum = 1.75f;
        private const string BetterUiPluginGuid = "Better_UI";
        private const string LegacyFoodStaminaStatusSourceId = "ks.tgfoa.steel-and-bone:food-stamina";
        private const string FoodStaminaRateVariable = "SteelAndBoneFoodStaminaRate";
        private const string FoodRecoveryDurationVariable = "SteelAndBoneFoodRecoveryDuration";

        private static readonly FieldInfo SkillVariableOverridesField =
            AccessTools.Field(typeof(Skill), "_variableOverrides");
        private static readonly FieldInfo StaminaVignetteImageField =
            AccessTools.Field(typeof(VHeroStaminaUsedUpEffect), "vignette");
        private static readonly FieldInfo StaminaVignetteFadeStrengthField =
            AccessTools.Field(typeof(VHeroStaminaUsedUpEffect), "vignetteFadeStrength");
        private static readonly FieldInfo StaminaVignetteTweenField =
            AccessTools.Field(typeof(VHeroStaminaUsedUpEffect), "_vignetteFade");
        private static MethodInfo _betterUiLastEffectCountGetter;
        private static MethodInfo _betterUiLastEffectCountSetter;
        [ThreadStatic]
        private static bool _suppressRoutineResistedFlinch;
        [ThreadStatic]
        private static ICharacter _activePersistentAoEBuildupDealer;

        private ConfigEntry<bool> _difficultyModifiersEnabled;
        private ConfigEntry<float> _playerDamagePressure;
        private ConfigEntry<float> _supportingPressure;
        private ConfigEntry<float> _passiveShieldProtectionShare;
        private ConfigEntry<float> _arrowVelocityMultiplier;
        private ConfigEntry<float> _enemyAwarenessMultiplier;
        private ConfigEntry<float> _potionPoisoningWindowSeconds;
        private ConfigEntry<float> _foodHealthRateMultiplier;
        private ConfigEntry<float> _foodHealthDurationMultiplier;
        private ConfigEntry<float> _foodStaminaPerSecond;
        private ConfigEntry<float> _tenacityFactor;
        private ConfigEntry<float> _killExperienceMultiplier;
        private ConfigEntry<float> _questExperienceMultiplier;
        private ConfigEntry<float> _explorationExperienceMultiplier;
        private ConfigEntry<float> _proficiencyLevelExperienceMultiplier;
        private ConfigEntry<float> _proficiencyExperienceMultiplier;
        private ConfigEntry<float> _violentCrimeFineMultiplier;
        private ConfigEntry<float> _nonviolentCrimeFineMultiplier;
        private ConfigEntry<bool> _modifyPlayerDamageDealt;
        private ConfigEntry<float> _weakSpotDamageBonus;
        private ConfigEntry<bool> _modifyCriticalDamageBonus;
        private ConfigEntry<float> _positiveCriticalDamageBonusMultiplier;
        private ConfigEntry<bool> _modifyPlayerDamageTaken;
        private ConfigEntry<bool> _passiveShieldProtectionEnabled;
        private ConfigEntry<bool> _modifyStaminaUsage;
        private ConfigEntry<bool> _modifyDashStaminaCost;
        private ConfigEntry<float> _dashStaminaCostMultiplier;
        private ConfigEntry<bool> _modifyManaUsage;
        private ConfigEntry<bool> _modifyCombatManaRegeneration;
        private ConfigEntry<float> _combatManaRegenerationMultiplier;
        private ConfigEntry<bool> _modifyParryWindowBonus;
        private ConfigEntry<float> _positiveParryWindowBonusMultiplier;
        private ConfigEntry<bool> _modifyPlayerPoiseDamageDealt;
        private ConfigEntry<bool> _tenacityEnabled;
        private NpcElement[] _hostResolveSummonSnapshot = new NpcElement[0];
        private readonly HashSet<NpcElement> _hostResolveSummonBuildBuffer =
            new HashSet<NpcElement>();
        private Hero _hostResolveSnapshotHero;
        private float _hostResolveSnapshotExpiresAt;
        private ConfigEntry<bool> _modifyPlayerArrowVelocity;
        private ConfigEntry<bool> _modifyPlayerArrowDrop;
        private ConfigEntry<float> _playerArrowGravityMultiplier;
        private ConfigEntry<bool> _modifyArmorWeightPenalties;
        private ConfigEntry<bool> _modifyLightArmorMobility;
        private ConfigEntry<bool> _modifyFoodRecovery;
        private ConfigEntry<bool> _preventFoodUseInCombat;
        private ConfigEntry<bool> _modifyPotionOverdrinking;
        private ConfigEntry<StaminaDepletedVignetteMode> _staminaDepletedVignetteMode;
        private ConfigEntry<float> _staminaDepletedVignetteFadeSeconds;
        private ConfigEntry<bool> _modifyEnemyAttackSlots;
        private ConfigEntry<int> _enemyAttackSlotBonus;
        private ConfigEntry<bool> _modifyEnemyAttackRecovery;
        private ConfigEntry<bool> _modifyEnemyMovementSpeed;
        private ConfigEntry<float> _enemyMovementSpeedMultiplier;
        private ConfigEntry<bool> _modifyHostileArrowVelocity;
        private ConfigEntry<float> _hostileArcherAimScatter;
        private ConfigEntry<bool> _modifyEnemySightRange;
        private ConfigEntry<bool> _modifyEnemyHearingRange;
        private ConfigEntry<bool> _modifyEnemyAggroPersistence;
        private ConfigEntry<bool> _modifyKillExperience;
        private ConfigEntry<bool> _modifyQuestExperience;
        private ConfigEntry<bool> _modifyProficiencyExperience;
        private ConfigEntry<bool> _modifyExplorationExperience;
        private ConfigEntry<bool> _modifyProficiencyLevelExperience;
        private ConfigEntry<bool> _modifyCrimeBounties;

        private readonly HashSet<string> _loggedOverlapSignatures = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _notifiedOverlapSignatures = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, float> _nextDifficultyDiagnosticByLever =
            new Dictionary<string, float>(StringComparer.Ordinal);
        private Hero _difficultyTweakHero;
        private float _nextDifficultyRefreshAt;
        private float _nextEnemyHearingRangeDiagnosticAt;
        private bool _resourceStatsPatchAvailable;
        private bool _reportedEnemyRuntimeRefreshFailure;
        private bool _versatileWeaponsBridgeResolved;
        private bool _versatileWeaponsBridgeFailureLogged;
        private bool _reportedFoodStatusCaptureFailure;
        private bool _reportedPotionPoisoningTemplateFailure;
        private bool _loggedFoodStaminaTickDiagnostic;
        private float _foodStaminaTickElapsed;
        private bool _foodStaminaWasSuspendedByOverexertion;
        private float _nextFoodCombatNotificationAt;
        private VHeroStaminaUsedUpEffect _staminaVignetteView;
        private Image _staminaVignetteImage;
        private bool _staminaVignetteExhaustionActive;
        private bool _staminaVignetteFadeActive;
        private float _staminaVignetteFadeStartAlpha;
        private float _staminaVignetteFadeTargetAlpha;
        private float _staminaVignetteFadeElapsed;
        private float _staminaVignetteStrength;
        private Hero _potionPoisoningBucketHero;
        private float _potionPoisoningBucketUpdatedAt = -1.0f;
        private float _healthPotionPoisoningBuildup;
        private float _manaPotionPoisoningBuildup;
        private float _staminaPotionPoisoningBuildup;
        private float _utilityPotionPoisoningBuildup;
        private bool _applyingCompletedPotionPoisoningBuildup;
        private PotionPoisoningBucket _pendingPotionPoisoningPenaltyBuckets;
        private BuildupStatus _activePotionPoisoningDrainStatus;
        private Hero _activePotionPoisoningDrainHero;
        private PotionPoisoningBucket _activePotionPoisoningDrainBuckets;
        private float _potionPoisoningHealthDrainRemaining;
        private float _potionPoisoningManaDrainRemaining;
        private float _potionPoisoningStaminaDrainRemaining;
        private ConsumableRecoveryPatchState _activeConsumableRecoveryState;
        private Func<bool> _versatileWeaponsIsMainHandSuppressed;
        private Func<bool> _versatileWeaponsIsOffHandSuppressed;

        private enum DifficultyStatTarget
        {
            StaminaUsage,
            ManaUsage,
            ArmorPenalty,
            LightArmorMovement
        }

        [Flags]
        private enum PotionPoisoningBucket
        {
            None = 0,
            Health = 1,
            Mana = 2,
            Stamina = 4,
            Utility = 8
        }

        private enum StaminaDepletedVignetteMode
        {
            Smooth,
            Native,
            Off
        }

        private sealed class DifficultyStatTweak : StatTweak
        {
            internal DifficultyStatTarget Target { get; private set; }

            public override bool IsNotSaved
            {
                get { return true; }
            }

            internal DifficultyStatTweak(DifficultyStatTarget target, Stat stat, float multiplier)
                : base(stat, multiplier, TweakPriority.Multiply, OperationType.Multi, null)
            {
                Target = target;
                MarkedNotSaved = true;
            }
        }

        private sealed class EnemySightRangeTweak : StatTweak
        {
            public override bool IsNotSaved
            {
                get { return true; }
            }

            internal EnemySightRangeTweak(Stat stat, float multiplier)
                : base(stat, multiplier, TweakPriority.Multiply, OperationType.Multi, null)
            {
                MarkedNotSaved = true;
            }
        }

        private sealed class EnemyMovementSpeedTweak : StatTweak
        {
            public override bool IsNotSaved
            {
                get { return true; }
            }

            internal EnemyMovementSpeedTweak(Stat stat, float multiplier)
                : base(stat, multiplier, TweakPriority.Multiply, OperationType.Multi, null)
            {
                MarkedNotSaved = true;
            }
        }

        private sealed class PoisePatchState
        {
            internal Damage Damage;
            internal float OriginalPoiseDamage;
            internal bool PoiseChanged;
            internal bool PreviousSuppressRoutineResistedFlinch;
        }

        private sealed class ForcePatchState
        {
            internal Damage Damage;
            internal float OriginalForceDamage;
        }

        private sealed class ParryStaminaPatchState
        {
            internal StatTweak Tweak;
        }

        private sealed class ParryTalentDescriptionPatchState
        {
            internal SkillVariable Variable;
            internal float OriginalValue;
            internal bool Restored;
        }

        private sealed class ParryItemDescriptionPatchState
        {
            internal Skill Skill;
            internal List<SkillVariable> VariableOverrides;
            internal float EffectiveBonusSeconds;
            internal bool UseExactBonusDescription;
            internal bool Restored;
        }

        private sealed class ItemDescriptionPatchState
        {
            internal FoodSkillOverrideState Food;
            internal ParryItemDescriptionPatchState ParryItem;
        }

        private sealed class TenacityParryTweak : StatTweak
        {
            public override bool IsNotSaved
            {
                get { return true; }
            }

            internal TenacityParryTweak(Stat stat, float multiplier, Hero hero)
                : base(stat, multiplier, TweakPriority.Multiply, OperationType.Multi, hero)
            {
                MarkedNotSaved = true;
            }
        }

        private sealed class ConsumableRecoveryPatchState
        {
            internal FoodSkillOverrideState Food;
            internal Hero Hero;
            internal string PotionTemplateGuid;
            internal PotionPoisoningBucket PotionPoisoningBuckets;
            internal bool IsPotionConsumption;
            internal ConsumableRecoveryPatchState PreviousActiveState;
        }

        private sealed class SkillVariableSnapshot
        {
            internal Skill Skill;
            internal List<SkillVariable> VariableOverrides;
        }

        private sealed class FoodSkillOverrideState
        {
            internal Item Item;
            internal Hero Hero;
            internal readonly List<SkillVariableSnapshot> Snapshots =
                new List<SkillVariableSnapshot>();
            internal readonly HashSet<Status> ExistingFoodStatuses =
                new HashSet<Status>();
            internal float RecoveryDuration;
            internal bool Restored;
        }

        private void BindDifficultyConfig()
        {
            _difficultyModifiersEnabled = Config.Bind(
                "General",
                "DifficultyModifiersEnabled",
                true,
                ConfigUi("Master switch for Steel and Bone's global damage, resource, armor, projectile, enemy-awareness, enemy-pressure, poise, and experience modifiers. Material matchup rules remain active when this is disabled.", "General", "Difficulty Modifiers", 0, 10));

            _playerDamagePressure = Config.Bind(
                "Preset Values",
                "PlayerDamagePressure",
                0.10f,
                ConfigUi("Symmetric pressure applied to outgoing and incoming player health damage: 0.10 means outgoing x0.90 and incoming x1.10. Changing this value manually selects Custom.", "Preset - Player Pressure and Recovery", "Player Damage Pressure", 12, 10, new AcceptableValueRange<float>(0.0f, 0.50f)));
            _supportingPressure = Config.Bind(
                "Preset Values",
                "SupportingPressure",
                0.05f,
                ConfigUi("Shared pressure behind stamina and mana costs, armor-weight penalties, enemy attack recovery, player poise damage, and half-strength Light armor mobility. Changing this value manually selects Custom.", "Preset - Player Pressure and Recovery", "Supporting Pressure", 12, 20, new AcceptableValueRange<float>(0.0f, 0.50f)));
            _passiveShieldProtectionShare = Config.Bind(
                "Preset Values",
                "PassiveShieldProtectionShare",
                0.10f,
                ConfigUi("Share of a readied shield's effective Block used for passive frontal physical protection. Changing this value manually selects Custom.", "Preset - Player Pressure and Recovery", "Passive Shield Protection Share", 12, 60, new AcceptableValueRange<float>(0.0f, 0.50f)));
            _potionPoisoningWindowSeconds = Config.Bind(
                "Preset Values",
                "PotionPoisoningWindowSeconds",
                10.0f,
                ConfigUi("Approximate first-to-third same-class potion window that can trigger Potion Poisoning. Changing this value manually selects Custom.", "Preset - Player Pressure and Recovery", "Third-Potion Window (Seconds)", 12, 70, new AcceptableValueRange<float>(1.0f, 60.0f)));
            _foodHealthRateMultiplier = Config.Bind(
                "Preset Values",
                "FoodHealthRateMultiplier",
                0.375f,
                ConfigUi("Health-recovery rate used by standard food. Changing this value manually selects Custom.", "Preset - Player Pressure and Recovery", "Food Health Rate Multiplier", 12, 80, new AcceptableValueRange<float>(0.0f, 2.0f)));
            _foodHealthDurationMultiplier = Config.Bind(
                "Preset Values",
                "FoodHealthDurationMultiplier",
                4.0f,
                ConfigUi("Duration multiplier used by standard food. Changing this value manually selects Custom.", "Preset - Player Pressure and Recovery", "Food Health Duration Multiplier", 12, 90, new AcceptableValueRange<float>(0.25f, 8.0f)));
            _foodStaminaPerSecond = Config.Bind(
                "Preset Values",
                "FoodStaminaPerSecond",
                1.0f,
                ConfigUi("Discrete stamina restored per second by standard food outside Stamina Depleted. Changing this value manually selects Custom.", "Preset - Player Pressure and Recovery", "Food Stamina Per Second", 12, 100, new AcceptableValueRange<float>(0.0f, 10.0f)));
            _arrowVelocityMultiplier = Config.Bind(
                "Preset Values",
                "ArrowVelocityMultiplier",
                1.30f,
                ConfigUi("Shared velocity multiplier for enabled player and hostile arrow-speed rules. Changing this value manually selects Custom.", "Preset - Enemies and Progression", "Arrow Velocity Multiplier", 13, 10, new AcceptableValueRange<float>(1.0f, 3.0f)));
            _enemyAwarenessMultiplier = Config.Bind(
                "Preset Values",
                "EnemyAwarenessMultiplier",
                1.40f,
                ConfigUi("Shared multiplier for enabled enemy sight, hero-footstep hearing range, and native combat-aggro persistence. Changing this value manually selects Custom.", "Preset - Enemies and Progression", "Enemy Awareness Multiplier", 13, 30, new AcceptableValueRange<float>(1.0f, 3.0f)));
            _tenacityFactor = Config.Bind(
                "Preset Values",
                "TenacityFactor",
                1.0f,
                ConfigUi("Multiplier for the campaign-wide Tenacity curve. Changing this value manually selects Custom.", "Preset - Enemies and Progression", "Tenacity Factor", 13, 60, new AcceptableValueRange<float>(0.0f, 2.0f)));
            _killExperienceMultiplier = Config.Bind(
                "Preset Values",
                "KillExperienceMultiplier",
                0.80f,
                ConfigUi("Multiply character experience from enemy kills. Changing this value manually selects Custom.", "Preset - Progression and Crime", "Kill XP Multiplier", 14, 0, new AcceptableValueRange<float>(0.25f, 1.0f)));
            _questExperienceMultiplier = Config.Bind(
                "Preset Values",
                "QuestExperienceMultiplier",
                0.80f,
                ConfigUi("Multiply character experience from quests and objectives. Changing this value manually selects Custom.", "Preset - Progression and Crime", "Quest and Objective XP Multiplier", 14, 10, new AcceptableValueRange<float>(0.25f, 1.0f)));
            _explorationExperienceMultiplier = Config.Bind(
                "Preset Values",
                "ExplorationExperienceMultiplier",
                0.80f,
                ConfigUi("Multiply character experience from discovering locations. Changing this value manually selects Custom.", "Preset - Progression and Crime", "Exploration XP Multiplier", 14, 20, new AcceptableValueRange<float>(0.25f, 1.0f)));
            _proficiencyLevelExperienceMultiplier = Config.Bind(
                "Preset Values",
                "ProficiencyLevelExperienceMultiplier",
                0.80f,
                ConfigUi("Multiply character experience awarded when a proficiency levels up; does not change practice speed. Changing this value manually selects Custom.", "Preset - Progression and Crime", "Proficiency Level Reward XP Multiplier", 14, 30, new AcceptableValueRange<float>(0.25f, 1.0f)));
            _proficiencyExperienceMultiplier = Config.Bind(
                "Preset Values",
                "ProficiencyExperienceMultiplier",
                1.0f,
                ConfigUi("Multiply skill practice experience; does not change the character XP reward per proficiency level. Changing this value manually selects Custom.", "Preset - Progression and Crime", "Proficiency Practice XP Multiplier", 14, 40, new AcceptableValueRange<float>(0.25f, 1.0f)));
            _violentCrimeFineMultiplier = Config.Bind(
                "Preset Values",
                "ViolentCrimeFineMultiplier",
                2.0f,
                ConfigUi("Multiply new assault and murder bounties; existing bounties stay unchanged and native escalation rules still apply. Higher bounties can reach native unforgivable-crime thresholds sooner. Changing this value manually selects Custom.", "Preset - Progression and Crime", "Violent Crime Fine Multiplier", 14, 50, new AcceptableValueRange<float>(1.0f, 5.0f)));
            _nonviolentCrimeFineMultiplier = Config.Bind(
                "Preset Values",
                "NonviolentCrimeFineMultiplier",
                1.5f,
                ConfigUi("Multiply new theft, pickpocketing, trespassing, and lockpicking bounties; scripted/custom bounties remain native. Higher bounties can reach native unforgivable-crime thresholds sooner. Changing this value manually selects Custom.", "Preset - Progression and Crime", "Nonviolent Crime Fine Multiplier", 14, 60, new AcceptableValueRange<float>(1.0f, 5.0f)));

            _staminaDepletedVignetteMode = Config.Bind(
                "Feedback",
                "StaminaDepletedVignetteMode",
                StaminaDepletedVignetteMode.Smooth,
                ConfigUi(
                    "Presentation for the native Stamina Depleted screen vignette. Smooth replaces its repeating flash and abrupt removal with one fade in and out, Native keeps the game effect, and Off hides both the vignette image and stamina-depleted post-process while preserving audio and gameplay penalties.",
                    "Stamina Depleted",
                    "Vignette Mode",
                    45,
                    0));
            _staminaDepletedVignetteFadeSeconds = Config.Bind(
                "Feedback",
                "StaminaDepletedVignetteFadeSeconds",
                0.30f,
                ConfigUi(
                    "Seconds used for each fade in and fade out when Vignette Mode is Smooth. Unscaled time keeps the transition consistent across gameplay timescale changes.",
                    "Stamina Depleted",
                    "Vignette Fade (Seconds)",
                    45,
                    10,
                    new AcceptableValueRange<float>(0.05f, 2.0f)));

            _modifyPlayerDamageDealt = Config.Bind(
                "Difficulty - Player",
                "ModifyPlayerDamageDealt",
                true,
                ConfigUi("Reduce health damage dealt by the player using the current Player Damage Pressure when Difficulty Modifiers is enabled.", "Difficulty - Player", "Outgoing Player Damage", 60, 0));
            _weakSpotDamageBonus = Config.Bind(
                "Difficulty - Player",
                "WeakSpotDamageBonus",
                0.20f,
                ConfigUi(
                    "Added base damage for confirmed weak-spot hits. This is applied beside the game's native critical, weak-spot, sneak, and backstab bonuses before outgoing and material multipliers. Changing this value manually selects Custom.",
                    "Preset - Combat and Materials",
                    "Weak Spot Damage Bonus",
                    11,
                    30,
                    new AcceptableValueRange<float>(0.0f, 0.50f)));
            _modifyCriticalDamageBonus = Config.Bind(
                "Difficulty - Player",
                "ModifyCriticalDamageBonus",
                true,
                ConfigUi("Apply Positive Critical Damage Bonus Multiplier only to critical-damage bonuses above the game's native 0.45 bonus when Difficulty Modifiers is enabled. The native x1.45 critical hit and penalties remain unchanged.", "Difficulty - Player", "Positive Critical Damage Bonus", 60, 6));
            _positiveCriticalDamageBonusMultiplier = Config.Bind(
                "Difficulty - Player",
                "PositiveCriticalDamageBonusMultiplier",
                0.75f,
                ConfigUi(
                    "Multiplier for accumulated positive critical-damage bonuses above the native 0.45 bonus. Changing this value manually selects Custom. The native x1.45 critical hit is not reduced.",
                    "Preset - Combat and Materials",
                    "Positive Critical Damage Bonus Multiplier",
                    11,
                    40,
                    new AcceptableValueRange<float>(0.0f, 1.0f)));
            _modifyPlayerDamageTaken = Config.Bind(
                "Difficulty - Player",
                "ModifyPlayerDamageTaken",
                true,
                ConfigUi("Increase health damage taken from all routed damage sources using the current Player Damage Pressure when Difficulty Modifiers is enabled.", "Difficulty - Player", "Incoming Player Damage", 60, 10));
            _passiveShieldProtectionEnabled = Config.Bind(
                "Difficulty - Player",
                "PassiveShieldProtectionEnabled",
                true,
                ConfigUi("When Difficulty Modifiers is enabled, grant an equipped and readied shield modest passive protection against direct physical attacks from within its forward BlockAngle. Active blocks, rear attacks, magic, status effects, and damage over time are unaffected.", "Difficulty - Player", "Passive Shield Protection", 60, 20));
            _modifyStaminaUsage = Config.Bind(
                "Difficulty - Player",
                "ModifyStaminaUsage",
                true,
                ConfigUi("Increase player stamina usage using the current Supporting Pressure when Difficulty Modifiers is enabled.", "Difficulty - Player", "Stamina Usage", 60, 30));
            _modifyDashStaminaCost = Config.Bind(
                "Difficulty - Player",
                "ModifyDashStaminaCost",
                true,
                ConfigUi("Apply Dash Stamina Cost Multiplier to the game's resolved dash cost when Difficulty Modifiers is enabled. This stacks with native and general stamina-use multipliers.", "Difficulty - Player", "Dash Stamina Cost", 60, 31));
            _dashStaminaCostMultiplier = Config.Bind(
                "Difficulty - Player",
                "DashStaminaCostMultiplier",
                1.15f,
                ConfigUi(
                    "Multiplier for dash stamina cost. Changing this value manually selects Custom.",
                    "Preset - Player Pressure and Recovery",
                    "Dash Stamina Cost Multiplier",
                    12,
                    30,
                    new AcceptableValueRange<float>(0.25f, 3.0f)));
            _modifyManaUsage = Config.Bind(
                "Difficulty - Player",
                "ModifyManaUsage",
                true,
                ConfigUi("Increase player mana usage using the current Supporting Pressure when Difficulty Modifiers is enabled.", "Difficulty - Player", "Mana Usage", 60, 40));
            _modifyCombatManaRegeneration = Config.Bind(
                "Difficulty - Player",
                "ModifyCombatManaRegeneration",
                true,
                ConfigUi("Apply Combat Mana Regeneration Multiplier only while the hero is in combat and regenerating positive mana. Mana Shield proportionally relieves this added penalty while its native combat-regeneration reduction and post-hit regeneration lock remain in control.", "Difficulty - Player", "Combat Mana Regeneration", 60, 45));
            _combatManaRegenerationMultiplier = Config.Bind(
                "Difficulty - Player",
                "CombatManaRegenerationMultiplier",
                0.75f,
                ConfigUi(
                    "Multiplier for positive mana regeneration during combat when Combat Mana Regeneration and Difficulty Modifiers are enabled. Changing this value manually selects Custom. Out-of-combat regeneration is unchanged.",
                    "Preset - Player Pressure and Recovery",
                    "Combat Mana Regeneration Multiplier",
                    12,
                    40,
                    new AcceptableValueRange<float>(0.0f, 1.0f)));
            _modifyParryWindowBonus = Config.Bind(
                "Difficulty - Player",
                "ModifyParryWindowBonus",
                true,
                ConfigUi("Apply Positive Parry Window Bonus Multiplier to the part of each parry window above the native 0.05-second base when Difficulty Modifiers are enabled. Negative total bonuses remain unchanged.", "Difficulty - Player", "Positive Parry Window Bonus", 60, 47));
            _positiveParryWindowBonusMultiplier = Config.Bind(
                "Difficulty - Player",
                "PositiveParryWindowBonusMultiplier",
                0.75f,
                ConfigUi(
                    "Multiplier for the accumulated positive parry-window bonus from skills, equipment, and other effects. Changing this value manually selects Custom. The native 0.05-second base window is not reduced.",
                    "Preset - Player Pressure and Recovery",
                    "Positive Parry Window Bonus Multiplier",
                    12,
                    50,
                    new AcceptableValueRange<float>(0.0f, 1.0f)));
            _modifyPlayerPoiseDamageDealt = Config.Bind(
                "Difficulty - Player",
                "ModifyPlayerPoiseDamageDealt",
                true,
                ConfigUi("Reduce poise damage dealt by the player using the current Supporting Pressure when Difficulty Modifiers is enabled, making enemies slightly harder to stagger-lock.", "Difficulty - Player", "Player Poise Damage Dealt", 60, 50));
            _modifyPlayerArrowVelocity = Config.Bind(
                "Difficulty - Player",
                "ModifyPlayerArrowVelocity",
                true,
                ConfigUi("Multiply player-fired arrow speed by the current Arrow Velocity Multiplier when Difficulty Modifiers is enabled. This setting does not alter damage; Arrow Material Rules controls the separate material matchup.", "Difficulty - Player", "Player Arrow Speed", 60, 60));
            _modifyPlayerArrowDrop = Config.Bind(
                "Difficulty - Player",
                "ModifyPlayerArrowDrop",
                true,
                ConfigUi("When Difficulty Modifiers is enabled, apply Player Arrow Gravity Multiplier to player-fired arrows. This reduces arrow drop without tilting the launch direction and is independent from the preset.", "Difficulty - Player", "Reduce Player Arrow Drop", 60, 70));
            _playerArrowGravityMultiplier = Config.Bind(
                "Difficulty - Player",
                "PlayerArrowGravityMultiplier",
                0.75f,
                ConfigUi(
                    "Gravity multiplier for player-fired arrows when Reduce Player Arrow Drop and Difficulty Modifiers are enabled. 1 is vanilla gravity and 0.75 applies 25% less gravity. Arrow velocity remains controlled separately by the preset.",
                    "Difficulty - Player",
                    "Player Arrow Gravity Multiplier",
                    60,
                    80,
                    new AcceptableValueRange<float>(0.25f, 1.0f)));
            _modifyPlayerArmorCurve = Config.Bind(
                "Difficulty - Player",
                "ModifyPlayerArmorCurve",
                true,
                ConfigUi("Use diminishing returns for player armor: protection is armor / (armor + 50), capped at 95%, after native armor penetration. Improves armor below 50 points and reduces high-armor stacking. Equipment and attribute values remain armor points; the inventory percentage shows armor protection before penetration and other defenses. Disable to restore native armor. Independent from presets; requires Difficulty Modifiers.", "Difficulty - Player", "Player Armor Diminishing Returns", 60, 85));
            _modifyArmorWeightPenalties = Config.Bind(
                "Difficulty - Player",
                "ModifyArmorWeightPenalties",
                true,
                ConfigUi("Multiply the game's native armor-weight penalties using the current Supporting Pressure when Difficulty Modifiers is enabled. Existing armor proficiency still softens eligible penalties.", "Difficulty - Player", "Armor Weight Penalties", 60, 90));
            _modifyLightArmorMobility = Config.Bind(
                "Difficulty - Player",
                "ModifyLightArmorMobility",
                true,
                ConfigUi("Increase movement speed while in the game's Light armor tier by half of the current Supporting Pressure when Difficulty Modifiers is enabled.", "Difficulty - Player", "Light Armor Mobility", 60, 100));
            _modifyPotionOverdrinking = Config.Bind(
                "Difficulty - Player",
                "ModifyPotionOverdrinking",
                true,
                ConfigUi("Track Potion Poisoning separately for Health, Mana, Stamina, and Utility potions when Difficulty Modifiers is enabled. Two same-class potions are safe; a third triggers poisoning within the current Third-Potion Window. A Health, Mana, or Stamina trigger drains 30% of that resource over the native status; Utility drains 15% of all three. Mixing classes does not combine their buildup.", "Difficulty - Player", "Potion Overdrinking", 60, 120));
            _modifyFoodRecovery = Config.Bind(
                "Difficulty - Player",
                "ModifyFoodRecovery",
                true,
                ConfigUi("Reshape standard food healing with the current Food Health Rate, Food Health Duration, and Food Stamina values when Difficulty Modifiers is enabled. Active food halves native Stamina Depleted duration and pauses its added stamina ticks during it; the first point follows 0.1 seconds after the lock ends, then normal one-second ticks resume. Only the food status with the greatest remaining queued healing stays active.", "Difficulty - Player", "Food Recovery", 60, 125));
            _preventFoodUseInCombat = Config.Bind(
                "Difficulty - Player",
                "PreventFoodUseInCombat",
                true,
                ConfigUi("Prevent food and dishes from being consumed while the hero is in combat when Difficulty Modifiers is enabled. This Boolean is governed by the applied preset; changing it manually selects Custom. Noncombat use remains unrestricted.", "Preset - Player Pressure and Recovery", "Prevent Food Use In Combat", 12, 110));

            _modifyEnemyAttackSlots = Config.Bind(
                "Difficulty - Enemies",
                "ModifyEnemyAttackSlots",
                true,
                ConfigUi("Add Enemy Attack Slot Bonus to the current game difficulty when Difficulty Modifiers is enabled.", "Difficulty - Enemies", "Enemy Attack Slots", 70, 0));
            _tenacityEnabled = Config.Bind(
                "Difficulty - Enemies",
                "TenacityEnabled",
                true,
                ConfigUi("From hero level 1 through 35, Tenacity reduces direct health, poise, force, stamina, parry stamina damage, and harmful status buildup against hostile enemies. Tempered uses 75% strength, Hardened 100%, and Crucible 125%. Nearby hero-owned summons strengthen every eligible enemy's Tenacity after the first summon, reaching x1.25 for common enemies, x1.50 for MiniBosses, and x1.75 for Bosses. Material advantages progressively reduce direct-hit Tenacity, up to half at a 20% advantage. Weak spots guarantee half Tenacity; the two forms of relief do not stack. This layer remains independently toggleable.", "Difficulty - Enemies", "Tenacity", 70, 5));
            _enemyAttackSlotBonus = Config.Bind(
                "Difficulty - Enemies",
                "EnemyAttackSlotBonus",
                1,
                ConfigUi(
                    "Additional simultaneous enemy attack slots when Enemy Attack Slots and Difficulty Modifiers are enabled. Changing this value manually selects Custom.",
                    "Preset - Enemies and Progression",
                    "Additional Enemy Attack Slots",
                    13,
                    40,
                    new AcceptableValueRange<int>(0, 11)));
            _modifyEnemyAttackRecovery = Config.Bind(
                "Difficulty - Enemies",
                "ModifyEnemyAttackRecovery",
                true,
                ConfigUi("Shorten the delay before enemies release attack slots using the current Supporting Pressure when Difficulty Modifiers is enabled.", "Difficulty - Enemies", "Enemy Attack Recovery Time", 70, 20));
            _modifyEnemyMovementSpeed = Config.Bind(
                "Difficulty - Enemies",
                "ModifyEnemyMovementSpeed",
                true,
                ConfigUi("Apply Enemy Movement Speed Multiplier during combat when Difficulty Modifiers is enabled. Ordinary agile enemies receive the full bonus; Medium-armored, Elite, Beholder, and Slugholder enemies receive at most half; Heavy-armored, massive, boss, and scripted enemies retain their vanilla speed.", "Difficulty - Enemies", "Enemy Movement Speed", 70, 30));
            _enemyMovementSpeedMultiplier = Config.Bind(
                "Difficulty - Enemies",
                "EnemyMovementSpeedMultiplier",
                1.05f,
                ConfigUi(
                    "Maximum combat movement multiplier for eligible hostile enemies when Enemy Movement Speed and Difficulty Modifiers are enabled. Changing this value manually selects Custom. Medium and restricted enemy tiers receive less or no bonus.",
                    "Preset - Enemies and Progression",
                    "Enemy Movement Speed Multiplier",
                    13,
                    50,
                    new AcceptableValueRange<float>(1.0f, 2.0f)));
            _modifyHostileArrowVelocity = Config.Bind(
                "Difficulty - Enemies",
                "ModifyHostileArrowVelocity",
                true,
                ConfigUi("Multiply hostile NPC arrow speed by the current Arrow Velocity Multiplier when Difficulty Modifiers is enabled while preserving the game's ballistic aim calculation. Hostile arrow damage is unchanged.", "Difficulty - Enemies", "Hostile Arrow Speed", 70, 40));
            _hostileArcherAimScatter = Config.Bind(
                "Difficulty - Enemies",
                "HostileArcherAimScatter",
                1.25f,
                ConfigUi(
                    "Minimum random aim-point scatter in meters for hostile NPC arrows when Difficulty Modifiers is enabled. Changing this value manually selects Custom; set it to 0 for native accuracy.",
                    "Preset - Enemies and Progression",
                    "Hostile Archer Aim Scatter (Meters)",
                    13,
                    20,
                    new AcceptableValueRange<float>(0.0f, 2.0f)));
            _modifyEnemySightRange = Config.Bind(
                "Difficulty - Enemies",
                "ModifyEnemySightRange",
                true,
                ConfigUi("Multiply the native sight distance of active hostile NPCs by the current Enemy Awareness Multiplier when Difficulty Modifiers is enabled. Line of sight, visibility, alert behavior, and authored perception distances remain native.", "Difficulty - Enemies", "Hostile Enemy Sight Distance", 70, 50));
            _modifyEnemyHearingRange = Config.Bind(
                "Difficulty - Enemies",
                "ModifyEnemyHearingRange",
                true,
                ConfigUi("Multiply the native range of hero footstep noise by the current Enemy Awareness Multiplier when Difficulty Modifiers is enabled. Native hearing strength, wall checks, armor noise, and NPC hearing differences remain in control.", "Difficulty - Enemies", "Hostile Enemy Hearing Range", 70, 60));
            _modifyEnemyAggroPersistence = Config.Bind(
                "Difficulty - Enemies",
                "ModifyEnemyAggroPersistence",
                true,
                ConfigUi("Multiply native combat aggro persistence by the current Enemy Awareness Multiplier when Difficulty Modifiers is enabled. Chase boundaries, forced combat exit, target-loss rules, and alert behavior remain native.", "Difficulty - Enemies", "Enemy Aggro Persistence", 70, 70));

            _modifyKillExperience = Config.Bind(
                "Difficulty - Progression",
                "ModifyKillExperience",
                true,
                ConfigUi("Multiply experience gained from enemy kills by its own XP multiplier when Difficulty Modifiers is enabled.", "Difficulty - Progression", "Kill XP", 80, 0));
            _modifyQuestExperience = Config.Bind(
                "Difficulty - Progression",
                "ModifyQuestExperience",
                true,
                ConfigUi("Multiply experience gained from quest and objective rewards by its own XP multiplier when Difficulty Modifiers is enabled.", "Difficulty - Progression", "Quest and Objective XP", 80, 10));
            _modifyProficiencyExperience = Config.Bind(
                "Difficulty - Progression",
                "ModifyProficiencyExperience",
                true,
                ConfigUi("Multiply skill practice experience by its own multiplier when Difficulty Modifiers is enabled. Character XP per proficiency level has a separate control.", "Difficulty - Progression", "Proficiency Practice XP", 80, 40));
            _modifyExplorationExperience = Config.Bind(
                "Difficulty - Progression", "ModifyExplorationExperience", true,
                ConfigUi("Scale character XP from location discoveries when Difficulty Modifiers is enabled.", "Difficulty - Progression", "Exploration XP", 80, 20));
            _modifyProficiencyLevelExperience = Config.Bind(
                "Difficulty - Progression", "ModifyProficiencyLevelExperience", true,
                ConfigUi("Scale character XP awarded per proficiency level, independently of practice speed, when Difficulty Modifiers is enabled.", "Difficulty - Progression", "Proficiency Level Reward XP", 80, 30));
            _modifyCrimeBounties = Config.Bind(
                "Difficulty - Crime", "ModifyCrimeBounties", true,
                ConfigUi("Scale new ordinary crime bounties by the violent and nonviolent fine multipliers when Difficulty Modifiers is enabled. Preserve native reporting, payment, confiscation, prison, and escalation rules; do not change stored or scripted/custom bounties.", "Difficulty - Crime", "Crime Fines", 85, 0));
        }

        private void InitializeDifficultyOverhaul()
        {
            Config.SettingChanged += OnDifficultySettingChanged;
            ReapplyDifficultyStatTweaks();
            RefreshEnemyRuntimeTweaks();
            EvaluateCompatibilityOverlaps();
        }

        private void ShutdownDifficultyOverhaul()
        {
            _playerFreezes.Clear();
            _freezeRecovery.Clear();
            ShutdownPlayerArmor();
            Config.SettingChanged -= OnDifficultySettingChanged;
            RemoveDifficultyStatTweaks(Hero.Current);
            RemoveAllEnemySightRangeTweaks();
            RemoveAllEnemyMovementSpeedTweaks();
            RestoreNativeStaminaVignettePresentation();
            _difficultyTweakHero = null;
        }

        private void Update()
        {
            RefreshFoaModManagerIfPending();
            Grailwright.Shared.BorrowedHeroContext.Update(_enabled != null && _enabled.Value);
            UpdateFreezeRecovery();
            RefreshEquipmentBalance();
            UpdateStaminaVignetteFade();
            if (Time.unscaledTime < _nextDifficultyRefreshAt)
            {
                return;
            }

            _nextDifficultyRefreshAt = Time.unscaledTime + DifficultyRefreshIntervalSeconds;
            RefreshPlayerArmorDisplay();
            Hero hero = Hero.Current;
            if (!ReferenceEquals(hero, _difficultyTweakHero))
            {
                RemoveDifficultyStatTweaks(_difficultyTweakHero);
            }
            ReapplyDifficultyStatTweaks();
            RefreshEnemyRuntimeTweaks();

            EvaluateCompatibilityOverlaps();
        }

        private void OnDifficultySettingChanged(object sender, SettingChangedEventArgs args)
        {
            if (_applyingPreset || args == null)
            {
                return;
            }

            ConfigEntryBase changedSetting = args.ChangedSetting;
            if (ReferenceEquals(changedSetting, _preset))
            {
                ApplySelectedPreset();
                _foaModManagerRefreshPending = true;
            }
            else if (IsPresetValueSetting(changedSetting)
                && _preset != null
                && _preset.Value != Preset.Custom)
            {
                _applyingPreset = true;
                try
                {
                    _preset.Value = Preset.Custom;
                }
                finally
                {
                    _applyingPreset = false;
                }
                _foaModManagerRefreshPending = true;
            }

            if (ReferenceEquals(changedSetting, _enabled)
                    || ReferenceEquals(args.ChangedSetting, _staminaDepletedVignetteMode)
                    || ReferenceEquals(args.ChangedSetting, _staminaDepletedVignetteFadeSeconds))
            {
                ApplyCurrentStaminaVignetteMode();
            }

            ReapplyDifficultyStatTweaks();
            RefreshEnemyRuntimeTweaks();
            EvaluateCompatibilityOverlaps();
        }

        private ConfigEntryBase[] GetPresetValueSettings()
        {
            return new ConfigEntryBase[]
            {
                _materialRuleIntensity,
                _vanillaAmplificationStrength,
                _weakSpotDamageBonus,
                _positiveCriticalDamageBonusMultiplier,
                _effectivenessFeedbackSensitivity,
                _playerDamagePressure,
                _supportingPressure,
                _dashStaminaCostMultiplier,
                _combatManaRegenerationMultiplier,
                _positiveParryWindowBonusMultiplier,
                _passiveShieldProtectionShare,
                _potionPoisoningWindowSeconds,
                _foodHealthRateMultiplier,
                _foodHealthDurationMultiplier,
                _foodStaminaPerSecond,
                _preventFoodUseInCombat,
                _arrowVelocityMultiplier,
                _hostileArcherAimScatter,
                _enemyAwarenessMultiplier,
                _enemyAttackSlotBonus,
                _enemyMovementSpeedMultiplier,
                _tenacityFactor,
                _killExperienceMultiplier,
                _questExperienceMultiplier,
                _explorationExperienceMultiplier,
                _proficiencyLevelExperienceMultiplier,
                _proficiencyExperienceMultiplier,
                _violentCrimeFineMultiplier,
                _nonviolentCrimeFineMultiplier
            };
        }

        private bool IsPresetValueSetting(ConfigEntryBase setting)
        {
            ConfigEntryBase[] settings = GetPresetValueSettings();
            for (int i = 0; i < settings.Length; i++)
            {
                if (ReferenceEquals(setting, settings[i]))
                {
                    return true;
                }
            }
            return false;
        }

        private void ApplySelectedPreset()
        {
            if (_preset == null || _preset.Value == Preset.Custom)
            {
                return;
            }
            ApplyPreset(_preset.Value);
        }

        private void ApplyPreset(Preset preset)
        {
            AppliedPresetTuning tuning;
            if (!TryGetAppliedPresetTuning(preset, out tuning))
            {
                return;
            }

            _applyingPreset = true;
            try
            {
                _materialRuleIntensity.Value = tuning.MaterialRuleIntensity;
                _vanillaAmplificationStrength.Value = tuning.VanillaAmplificationStrength;
                _weakSpotDamageBonus.Value = tuning.WeakSpotDamageBonus;
                _positiveCriticalDamageBonusMultiplier.Value = tuning.PositiveBonusMultiplier;
                _effectivenessFeedbackSensitivity.Value = tuning.EffectivenessFeedbackSensitivity;
                _playerDamagePressure.Value = tuning.PlayerDamagePressure;
                _supportingPressure.Value = tuning.SupportingPressure;
                _dashStaminaCostMultiplier.Value = tuning.DashStaminaCostMultiplier;
                _combatManaRegenerationMultiplier.Value = tuning.PositiveBonusMultiplier;
                _positiveParryWindowBonusMultiplier.Value = tuning.PositiveBonusMultiplier;
                _passiveShieldProtectionShare.Value = tuning.PassiveShieldProtectionShare;
                _potionPoisoningWindowSeconds.Value = tuning.PotionPoisoningWindowSeconds;
                _foodHealthRateMultiplier.Value = tuning.FoodHealthRateMultiplier;
                _foodHealthDurationMultiplier.Value = tuning.FoodHealthDurationMultiplier;
                _foodStaminaPerSecond.Value = tuning.FoodStaminaPerSecond;
                _preventFoodUseInCombat.Value = tuning.PreventFoodUseInCombat;
                _arrowVelocityMultiplier.Value = tuning.ArrowVelocityMultiplier;
                _hostileArcherAimScatter.Value = tuning.HostileArcherAimScatter;
                _enemyAwarenessMultiplier.Value = tuning.EnemyAwarenessMultiplier;
                _enemyAttackSlotBonus.Value = tuning.EnemyAttackSlotBonus;
                _enemyMovementSpeedMultiplier.Value = tuning.EnemyMovementSpeedMultiplier;
                _tenacityFactor.Value = tuning.TenacityFactor;
                _killExperienceMultiplier.Value = tuning.KillExperienceMultiplier;
                _questExperienceMultiplier.Value = tuning.QuestExperienceMultiplier;
                _explorationExperienceMultiplier.Value = tuning.ExplorationExperienceMultiplier;
                _proficiencyLevelExperienceMultiplier.Value = tuning.ProficiencyLevelExperienceMultiplier;
                _proficiencyExperienceMultiplier.Value = tuning.ProficiencyExperienceMultiplier;
                _violentCrimeFineMultiplier.Value = tuning.ViolentCrimeFineMultiplier;
                _nonviolentCrimeFineMultiplier.Value = tuning.NonviolentCrimeFineMultiplier;
            }
            finally
            {
                _applyingPreset = false;
            }
        }

        private static bool TryGetAppliedPresetTuning(
            Preset preset,
            out AppliedPresetTuning tuning)
        {
            switch (preset)
            {
                case Preset.Tempered:
                    tuning = new AppliedPresetTuning
                    {
                        MaterialRuleIntensity = 0.55f,
                        VanillaAmplificationStrength = 0.0f,
                        WeakSpotDamageBonus = 0.10f,
                        PositiveBonusMultiplier = 1.0f,
                        EffectivenessFeedbackSensitivity = 1.20f,
                        PlayerDamagePressure = 0.05f,
                        SupportingPressure = 0.0f,
                        DashStaminaCostMultiplier = 1.0f,
                        PassiveShieldProtectionShare = 0.08f,
                        PotionPoisoningWindowSeconds = 5.0f,
                        FoodHealthRateMultiplier = 0.50f,
                        FoodHealthDurationMultiplier = 4.0f,
                        FoodStaminaPerSecond = 1.0f,
                        PreventFoodUseInCombat = false,
                        ArrowVelocityMultiplier = 1.10f,
                        HostileArcherAimScatter = 1.50f,
                        EnemyAwarenessMultiplier = 1.20f,
                        EnemyAttackSlotBonus = 0,
                        EnemyMovementSpeedMultiplier = 1.0f,
                        TenacityFactor = 0.75f,
                        KillExperienceMultiplier = 0.90f,
                        QuestExperienceMultiplier = 0.90f,
                        ExplorationExperienceMultiplier = 0.90f,
                        ProficiencyLevelExperienceMultiplier = 0.90f,
                        ProficiencyExperienceMultiplier = 1.0f,
                        ViolentCrimeFineMultiplier = 1.5f,
                        NonviolentCrimeFineMultiplier = 1.25f
                    };
                    return true;
                case Preset.Crucible:
                    tuning = new AppliedPresetTuning
                    {
                        MaterialRuleIntensity = 1.35f,
                        VanillaAmplificationStrength = 0.70f,
                        WeakSpotDamageBonus = 0.30f,
                        PositiveBonusMultiplier = 0.50f,
                        EffectivenessFeedbackSensitivity = 1.0f,
                        PlayerDamagePressure = 0.15f,
                        SupportingPressure = 0.10f,
                        DashStaminaCostMultiplier = 1.30f,
                        PassiveShieldProtectionShare = 0.12f,
                        PotionPoisoningWindowSeconds = 15.0f,
                        FoodHealthRateMultiplier = 0.25f,
                        FoodHealthDurationMultiplier = 4.0f,
                        FoodStaminaPerSecond = 1.0f,
                        PreventFoodUseInCombat = true,
                        ArrowVelocityMultiplier = 1.50f,
                        HostileArcherAimScatter = 1.0f,
                        EnemyAwarenessMultiplier = 1.60f,
                        EnemyAttackSlotBonus = 2,
                        EnemyMovementSpeedMultiplier = 1.10f,
                        TenacityFactor = 1.25f,
                        KillExperienceMultiplier = 0.70f,
                        QuestExperienceMultiplier = 0.70f,
                        ExplorationExperienceMultiplier = 0.70f,
                        ProficiencyLevelExperienceMultiplier = 0.70f,
                        ProficiencyExperienceMultiplier = 1.0f,
                        ViolentCrimeFineMultiplier = 2.5f,
                        NonviolentCrimeFineMultiplier = 1.75f
                    };
                    return true;
                case Preset.Hardened:
                    tuning = new AppliedPresetTuning
                    {
                        MaterialRuleIntensity = 1.0f,
                        VanillaAmplificationStrength = 0.35f,
                        WeakSpotDamageBonus = 0.20f,
                        PositiveBonusMultiplier = 0.75f,
                        EffectivenessFeedbackSensitivity = 1.10f,
                        PlayerDamagePressure = 0.10f,
                        SupportingPressure = 0.05f,
                        DashStaminaCostMultiplier = 1.15f,
                        PassiveShieldProtectionShare = 0.10f,
                        PotionPoisoningWindowSeconds = 10.0f,
                        FoodHealthRateMultiplier = 0.375f,
                        FoodHealthDurationMultiplier = 4.0f,
                        FoodStaminaPerSecond = 1.0f,
                        PreventFoodUseInCombat = true,
                        ArrowVelocityMultiplier = 1.30f,
                        HostileArcherAimScatter = 1.25f,
                        EnemyAwarenessMultiplier = 1.40f,
                        EnemyAttackSlotBonus = 1,
                        EnemyMovementSpeedMultiplier = 1.05f,
                        TenacityFactor = 1.0f,
                        KillExperienceMultiplier = 0.80f,
                        QuestExperienceMultiplier = 0.80f,
                        ExplorationExperienceMultiplier = 0.80f,
                        ProficiencyLevelExperienceMultiplier = 0.80f,
                        ProficiencyExperienceMultiplier = 1.0f,
                        ViolentCrimeFineMultiplier = 2.0f,
                        NonviolentCrimeFineMultiplier = 1.5f
                    };
                    return true;
                case Preset.Custom:
                default:
                    tuning = default(AppliedPresetTuning);
                    return false;
            }
        }

        private sealed class AppliedPresetTuning
        {
            internal float MaterialRuleIntensity;
            internal float VanillaAmplificationStrength;
            internal float WeakSpotDamageBonus;
            internal float PositiveBonusMultiplier;
            internal float EffectivenessFeedbackSensitivity;
            internal float PlayerDamagePressure;
            internal float SupportingPressure;
            internal float DashStaminaCostMultiplier;
            internal float PassiveShieldProtectionShare;
            internal float PotionPoisoningWindowSeconds;
            internal float FoodHealthRateMultiplier;
            internal float FoodHealthDurationMultiplier;
            internal float FoodStaminaPerSecond;
            internal bool PreventFoodUseInCombat;
            internal float ArrowVelocityMultiplier;
            internal float HostileArcherAimScatter;
            internal float EnemyAwarenessMultiplier;
            internal int EnemyAttackSlotBonus;
            internal float EnemyMovementSpeedMultiplier;
            internal float TenacityFactor;
            internal float KillExperienceMultiplier;
            internal float QuestExperienceMultiplier;
            internal float ExplorationExperienceMultiplier;
            internal float ProficiencyLevelExperienceMultiplier;
            internal float ProficiencyExperienceMultiplier;
            internal float ViolentCrimeFineMultiplier;
            internal float NonviolentCrimeFineMultiplier;
        }

        private void RefreshFoaModManagerIfPending()
        {
            if (!_foaModManagerRefreshPending)
            {
                return;
            }
            _foaModManagerRefreshPending = false;

            try
            {
                Type apiType = AccessTools.TypeByName("FoAModManager.FoAModManagerApi");
                MethodInfo refreshMethod = apiType == null
                    ? null
                    : AccessTools.Method(apiType, "Refresh");
                if (refreshMethod != null && refreshMethod.IsStatic)
                {
                    refreshMethod.Invoke(null, null);
                }
            }
            catch (Exception ex)
            {
                if (DiagnosticsEnabled())
                {
                    Log.LogWarning("Could not refresh FoA Mod Manager after applying a preset: " + ex.GetBaseException().Message);
                }
            }
        }

        private void PatchDifficultyOverhaul()
        {
            PatchPlayerArmor();
            PatchOptionalPostfix(
                AccessTools.PropertyGetter(typeof(Hero), nameof(Hero.ManaRegen)),
                typeof(CombatManaRegenerationPatch),
                nameof(CombatManaRegenerationPatch.Postfix),
                "Hero.ManaRegen",
                "combat mana-regeneration modifier");
            PatchOptionalPostfix(
                AccessTools.PropertyGetter(typeof(Hero), nameof(Hero.PredictedManaRegen)),
                typeof(PredictedCombatManaRegenerationPatch),
                nameof(PredictedCombatManaRegenerationPatch.Postfix),
                "Hero.PredictedManaRegen",
                "predicted combat mana-regeneration modifier");
            PatchOptionalPrefix(
                AccessTools.Method(
                    typeof(HeroParry),
                    nameof(HeroParry.Parry),
                    new[] { typeof(Hero), typeof(IDuration) }),
                typeof(PositiveParryWindowBonusPatch),
                nameof(PositiveParryWindowBonusPatch.Prefix),
                "HeroParry.Parry",
                "positive parry-window bonus modifier");
            PatchParryTalentDescription();
            Type humanoidMovementBaseType = AccessTools.TypeByName(
                "Awaken.TG.Main.Heroes.MovementSystems.HumanoidMovementBase");
            PatchOptionalPostfix(
                humanoidMovementBaseType == null
                    ? null
                    : AccessTools.PropertyGetter(humanoidMovementBaseType, "DashCost"),
                typeof(DashStaminaCostPatch),
                nameof(DashStaminaCostPatch.Postfix),
                "HumanoidMovementBase.DashCost",
                "dash stamina-cost modifier");
            _resourceStatsPatchAvailable = PatchOptionalPostfix(
                AccessTools.Method(typeof(CharacterStats.CharacterStatsWrapper), "Initialize"),
                typeof(CharacterStatsInitializePatch),
                nameof(CharacterStatsInitializePatch.Postfix),
                "CharacterStats.CharacterStatsWrapper.Initialize",
                "stamina and mana modifiers");
            PatchOptionalPrefix(
                AccessTools.Method(
                    typeof(AINoises),
                    "MakeHeroFootstepNoise",
                    new[] { typeof(float), typeof(float), typeof(float), typeof(Vector3) }),
                typeof(EnemyHearingRangePatch),
                nameof(EnemyHearingRangePatch.Prefix),
                "AINoises.MakeHeroFootstepNoise",
                "enemy hearing-range modifier");
            PatchOptionalPostfix(
                AccessTools.Method(
                    typeof(NpcAIDistancesUtils),
                    "CombatAggroDecreaseModifierByDistanceToLastIdlePoint",
                    new[] { typeof(NpcAI) }),
                typeof(EnemyAggroPersistencePatch),
                nameof(EnemyAggroPersistencePatch.Postfix),
                "NpcAIDistancesUtils.CombatAggroDecreaseModifierByDistanceToLastIdlePoint",
                "enemy aggro-persistence modifier");
            PatchOptionalPostfix(
                AccessTools.PropertyGetter(typeof(Difficulty), "MaxEnemiesAttacking"),
                typeof(MaxEnemiesAttackingPatch),
                nameof(MaxEnemiesAttackingPatch.Postfix),
                "Difficulty.MaxEnemiesAttacking",
                "enemy attack-slot modifier");
            PatchOptionalPostfix(
                AccessTools.PropertyGetter(typeof(Difficulty), "AttackActionUnBookProlong"),
                typeof(EnemyAttackRecoveryPatch),
                nameof(EnemyAttackRecoveryPatch.Postfix),
                "Difficulty.AttackActionUnBookProlong",
                "enemy attack-recovery modifier");
            PatchOptionalPostfix(
                AccessTools.Method(typeof(NpcTemplate), "GetExpReward"),
                typeof(KillExperiencePatch),
                nameof(KillExperiencePatch.Postfix),
                "NpcTemplate.GetExpReward",
                "kill-experience modifier");
            PatchOptionalPostfix(
                AccessTools.PropertyGetter(typeof(Quest), "ExperiencePoints"),
                typeof(QuestExperiencePatch),
                nameof(QuestExperiencePatch.Postfix),
                "Quest.ExperiencePoints",
                "quest-experience modifier");
            PatchOptionalPostfix(
                AccessTools.PropertyGetter(typeof(Objective), "ExperiencePoints"),
                typeof(ObjectiveExperiencePatch),
                nameof(ObjectiveExperiencePatch.Postfix),
                "Objective.ExperiencePoints",
                "objective-experience modifier");
            PatchOptionalPrefix(
                AccessTools.Method(typeof(ProficiencyStats), "TryAddXP"),
                typeof(ProficiencyExperiencePatch),
                nameof(ProficiencyExperiencePatch.Prefix),
                "ProficiencyStats.TryAddXP",
                "proficiency-experience modifier");
            PatchOptionalPrefix(
                AccessTools.Method(typeof(HeroDevelopment), "RewardExpAsPercentOfNextLevel"),
                typeof(PercentExperiencePatch),
                nameof(PercentExperiencePatch.Prefix),
                "HeroDevelopment.RewardExpAsPercentOfNextLevel",
                "exploration and proficiency-level experience modifiers");
            PatchOptionalPrefix(
                AccessTools.Constructor(typeof(NewLocationNotificationData), new Type[]
                {
                    typeof(Location), typeof(string), typeof(string), typeof(float), typeof(ShareableSpriteReference)
                }),
                typeof(DiscoveryExperienceNotificationPatch),
                nameof(DiscoveryExperienceNotificationPatch.Prefix),
                "NewLocationNotificationData constructor",
                "discovery experience display");
            // Capture the factor while source provenance is available. The native Crime
            // struct then retains it through deferred reports without rescaling getters.
            PatchOptionalPostfix(
                AccessTools.Constructor(typeof(Crime), new Type[]
                {
                    typeof(CrimeArchetype).MakeByRefType(), typeof(ICrimeSource),
                    typeof(float), typeof(CrimeSituation)
                }),
                typeof(CrimeBountyPatch),
                nameof(CrimeBountyPatch.Postfix),
                "Crime source constructor",
                "violent and nonviolent crime fines");
            PatchOptionalPrefix(
                AccessTools.Method(typeof(BowFSM), "FireProjectileInternal"),
                typeof(PlayerArrowVelocityPatch),
                nameof(PlayerArrowVelocityPatch.Prefix),
                "BowFSM.FireProjectileInternal",
                "player arrow-velocity modifier");
            PatchOptionalPostfix(
                AccessTools.Method(typeof(DamageDealingProjectile), "ProcessFixedUpdate"),
                typeof(PlayerArrowGravityPatch),
                nameof(PlayerArrowGravityPatch.Postfix),
                "DamageDealingProjectile.ProcessFixedUpdate",
                "player arrow-drop modifier");
            PatchOptionalPrefix(
                AccessTools.Method(typeof(Item), nameof(Item.Use), Type.EmptyTypes),
                typeof(FoodCombatUsePatch),
                nameof(FoodCombatUsePatch.Prefix),
                "Item.Use",
                "food combat-use restriction");
            PatchConsumableRecovery();
            PatchStaminaDepletedVignette();
            PatchHostileArrowBallistics();
            PatchPoiseDamage();
            PatchTenacity();
        }

        private void PatchParryTalentDescription()
        {
            MethodInfo original = AccessTools.Method(
                typeof(TalentTemplate.Level),
                nameof(TalentTemplate.Level.Description),
                new[] { typeof(Talent), typeof(int) });
            MethodInfo prefix = AccessTools.Method(
                typeof(ParryTalentDescriptionPatch),
                nameof(ParryTalentDescriptionPatch.Prefix));
            MethodInfo postfix = AccessTools.Method(
                typeof(ParryTalentDescriptionPatch),
                nameof(ParryTalentDescriptionPatch.Postfix));
            MethodInfo finalizer = AccessTools.Method(
                typeof(ParryTalentDescriptionPatch),
                nameof(ParryTalentDescriptionPatch.Finalizer));
            if (original == null || prefix == null || postfix == null || finalizer == null)
            {
                Warn("Could not patch TalentTemplate.Level.Description; the live Parry King tooltip is disabled.");
                return;
            }

            try
            {
                _harmony.Patch(
                    original,
                    prefix: new HarmonyMethod(prefix),
                    postfix: new HarmonyMethod(postfix),
                    finalizer: new HarmonyMethod(finalizer));
                LogDiagnostic("Patched TalentTemplate.Level.Description for the live Parry King tooltip.");
            }
            catch (Exception ex)
            {
                Warn("Could not patch TalentTemplate.Level.Description; the live Parry King tooltip is disabled. "
                    + ex.GetBaseException().Message);
            }
        }

        private void PatchConsumableRecovery()
        {
            MethodInfo original = AccessTools.Method(
                typeof(ItemSkillsInvoker),
                "PerformImmediate");
            MethodInfo prefix = AccessTools.Method(
                typeof(ConsumableRecoveryPatch),
                nameof(ConsumableRecoveryPatch.Prefix));
            MethodInfo postfix = AccessTools.Method(
                typeof(ConsumableRecoveryPatch),
                nameof(ConsumableRecoveryPatch.Postfix));
            MethodInfo finalizer = AccessTools.Method(
                typeof(ConsumableRecoveryPatch),
                nameof(ConsumableRecoveryPatch.Finalizer));
            if (original == null || prefix == null || postfix == null || finalizer == null)
            {
                Warn("Could not patch ItemSkillsInvoker.PerformImmediate; food recovery tuning is disabled.");
            }
            else
            {
                try
                {
                    _harmony.Patch(
                        original,
                        prefix: new HarmonyMethod(prefix),
                        postfix: new HarmonyMethod(postfix),
                        finalizer: new HarmonyMethod(finalizer));
                    LogDiagnostic("Patched ItemSkillsInvoker.PerformImmediate for food recovery.");
                }
                catch (Exception ex)
                {
                    Warn("Could not patch ItemSkillsInvoker.PerformImmediate; food recovery tuning is disabled. " + ex.GetBaseException().Message);
                }
            }

            MethodInfo descriptionGetter = AccessTools.PropertyGetter(
                typeof(ExistingItemDescriptor),
                nameof(ExistingItemDescriptor.ItemDescription));
            MethodInfo descriptionPrefix = AccessTools.Method(
                typeof(ItemDescriptionPatch),
                nameof(ItemDescriptionPatch.Prefix));
            MethodInfo descriptionPostfix = AccessTools.Method(
                typeof(ItemDescriptionPatch),
                nameof(ItemDescriptionPatch.Postfix));
            MethodInfo descriptionFinalizer = AccessTools.Method(
                typeof(ItemDescriptionPatch),
                nameof(ItemDescriptionPatch.Finalizer));
            if (descriptionGetter == null
                || descriptionPrefix == null
                || descriptionPostfix == null
                || descriptionFinalizer == null)
            {
                Warn("Could not patch ExistingItemDescriptor.ItemDescription; live food and parry-item tooltip tuning is disabled.");
                return;
            }

            try
            {
                _harmony.Patch(
                    descriptionGetter,
                    prefix: new HarmonyMethod(descriptionPrefix),
                    postfix: new HarmonyMethod(descriptionPostfix),
                    finalizer: new HarmonyMethod(descriptionFinalizer));
                LogDiagnostic("Patched ExistingItemDescriptor.ItemDescription for live food and parry-item text.");
            }
            catch (Exception ex)
            {
                Warn("Could not patch ExistingItemDescriptor.ItemDescription; live food and parry-item tooltip tuning is disabled. " + ex.GetBaseException().Message);
            }

            MethodInfo statusDescriptionGetter = AccessTools.PropertyGetter(
                typeof(Status),
                nameof(Status.StatusDescription));
            PatchOptionalPostfix(
                statusDescriptionGetter,
                typeof(FoodStatusDescriptionPatch),
                nameof(FoodStatusDescriptionPatch.Postfix),
                "Status.StatusDescription",
                "combined food health-and-stamina status description");

            MethodInfo updateStats = AccessTools.Method(
                typeof(VHeroController),
                "UpdateStats",
                new[] { typeof(float) });
            PatchOptionalPostfix(
                updateStats,
                typeof(FoodStaminaRecoveryPatch),
                nameof(FoodStaminaRecoveryPatch.Postfix),
                "VHeroController.UpdateStats",
                "direct food stamina recovery");

            MethodInfo preventStaminaRegenWithStatus = AccessTools.Method(
                typeof(PreventStaminaRegenDuration),
                nameof(PreventStaminaRegenDuration.PreventWithStatus),
                new[]
                {
                    typeof(ICharacter),
                    typeof(StaminaRegenBlockType),
                    typeof(IDuration),
                    typeof(IDuration)
                });
            PatchOptionalPrefix(
                preventStaminaRegenWithStatus,
                typeof(FoodOverexertionDurationPatch),
                nameof(FoodOverexertionDurationPatch.Prefix),
                "PreventStaminaRegenDuration.PreventWithStatus",
                "food-supported overexertion duration");

            MethodInfo activateBuildupStatus = AccessTools.Method(
                typeof(BuildupStatus),
                nameof(BuildupStatus.ActivateStatus));
            PatchOptionalPostfix(
                activateBuildupStatus,
                typeof(PotionPoisoningActivationPatch),
                nameof(PotionPoisoningActivationPatch.Postfix),
                "BuildupStatus.ActivateStatus",
                "Potion Poisoning resource-drain setup");

            PatchPotionPoisoningDecay();

            PatchBetterUiConsumableOverlay();
        }

        private void PatchStaminaDepletedVignette()
        {
            MethodInfo startFlash = AccessTools.Method(
                typeof(VHeroStaminaUsedUpEffect),
                nameof(VHeroStaminaUsedUpEffect.StartFlash));
            MethodInfo startPostfix = AccessTools.Method(
                typeof(StaminaVignetteStartPatch),
                nameof(StaminaVignetteStartPatch.Postfix));
            MethodInfo stopFlash = AccessTools.Method(
                typeof(VHeroStaminaUsedUpEffect),
                nameof(VHeroStaminaUsedUpEffect.StopFlash));
            MethodInfo stopPrefix = AccessTools.Method(
                typeof(StaminaVignetteStopPatch),
                nameof(StaminaVignetteStopPatch.Prefix));
            MethodInfo stopPostfix = AccessTools.Method(
                typeof(StaminaVignetteStopPatch),
                nameof(StaminaVignetteStopPatch.Postfix));
            if (startFlash == null
                || startPostfix == null
                || stopFlash == null
                || stopPrefix == null
                || stopPostfix == null)
            {
                Warn("Could not patch the Stamina Depleted vignette; native presentation remains active.");
                return;
            }

            try
            {
                _harmony.Patch(startFlash, null, new HarmonyMethod(startPostfix));
                _harmony.Patch(
                    stopFlash,
                    new HarmonyMethod(stopPrefix),
                    new HarmonyMethod(stopPostfix));
                LogDiagnostic("Patched the native Stamina Depleted vignette for configurable presentation.");
            }
            catch (Exception ex)
            {
                Warn("Could not patch the Stamina Depleted vignette; native presentation remains active. "
                    + ex.GetBaseException().Message);
            }
        }

        private void PatchPotionPoisoningDecay()
        {
            MethodInfo original = AccessTools.Method(
                typeof(BuildupStatus),
                nameof(BuildupStatus.Decay),
                new[] { typeof(float) });
            MethodInfo prefix = AccessTools.Method(
                typeof(PotionPoisoningDecayPatch),
                nameof(PotionPoisoningDecayPatch.Prefix));
            MethodInfo postfix = AccessTools.Method(
                typeof(PotionPoisoningDecayPatch),
                nameof(PotionPoisoningDecayPatch.Postfix));
            if (original == null || prefix == null || postfix == null)
            {
                Warn("Could not patch BuildupStatus.Decay; the Potion Poisoning resource drain is disabled.");
                return;
            }

            try
            {
                _harmony.Patch(
                    original,
                    new HarmonyMethod(prefix),
                    new HarmonyMethod(postfix));
                LogDiagnostic("Patched BuildupStatus.Decay for the Potion Poisoning resource drain.");
            }
            catch (Exception ex)
            {
                Warn("Could not patch BuildupStatus.Decay; the Potion Poisoning resource drain is disabled. " + ex.GetBaseException().Message);
            }
        }

        private void PatchBetterUiConsumableOverlay()
        {
            if (!Chainloader.PluginInfos.ContainsKey(BetterUiPluginGuid))
            {
                return;
            }

            Type helperType = AccessTools.TypeByName("Better_UI.Patches.ConsumableEffectHelper");
            MethodInfo original = helperType == null
                ? null
                : AccessTools.Method(
                    helperType,
                    "GetConsumableEffect",
                    new[] { typeof(Item), typeof(bool) });
            MethodInfo prefix = AccessTools.Method(
                typeof(BetterUiConsumableEffectPatch),
                nameof(BetterUiConsumableEffectPatch.Prefix));
            MethodInfo postfix = AccessTools.Method(
                typeof(BetterUiConsumableEffectPatch),
                nameof(BetterUiConsumableEffectPatch.Postfix));
            MethodInfo finalizer = AccessTools.Method(
                typeof(BetterUiConsumableEffectPatch),
                nameof(BetterUiConsumableEffectPatch.Finalizer));
            if (original == null || prefix == null || postfix == null || finalizer == null)
            {
                Warn("Better UI was detected, but its consumable-effect helper was not compatible; food overlays remain native.");
                return;
            }

            PropertyInfo effectCount = AccessTools.Property(helperType, "LastEffectCount");
            _betterUiLastEffectCountGetter = effectCount == null
                ? null
                : effectCount.GetGetMethod(true);
            _betterUiLastEffectCountSetter = effectCount == null
                ? null
                : effectCount.GetSetMethod(true);

            try
            {
                _harmony.Patch(
                    original,
                    prefix: new HarmonyMethod(prefix),
                    postfix: new HarmonyMethod(postfix),
                    finalizer: new HarmonyMethod(finalizer));
                LogDiagnostic("Patched Better UI consumable overlays for adjusted food health and stamina values.");
            }
            catch (Exception ex)
            {
                Warn("Better UI was detected, but food-overlay compatibility could not be applied. " + ex.GetBaseException().Message);
            }
        }

        private void PatchHostileArrowBallistics()
        {
            MethodInfo original = AccessTools.Method(
                typeof(CombatBehaviourUtils),
                "FireProjectile",
                new[] { typeof(CombatBehaviourUtils.FireProjectileParams), typeof(VGUtils.ShootParams) });
            MethodInfo prefix = AccessTools.Method(typeof(HostileArrowBallisticsPatch), nameof(HostileArrowBallisticsPatch.Prefix));
            MethodInfo transpiler = AccessTools.Method(typeof(HostileArrowBallisticsPatch), nameof(HostileArrowBallisticsPatch.Transpiler));
            MethodInfo finalizer = AccessTools.Method(typeof(HostileArrowBallisticsPatch), nameof(HostileArrowBallisticsPatch.Finalizer));
            if (original == null || prefix == null || transpiler == null || finalizer == null)
            {
                Warn("Could not patch CombatBehaviourUtils.FireProjectile; the hostile arrow ballistics modifiers are disabled.");
                return;
            }

            try
            {
                _harmony.Patch(
                    original,
                    new HarmonyMethod(prefix),
                    null,
                    new HarmonyMethod(transpiler),
                    new HarmonyMethod(finalizer),
                    null);
                LogDiagnostic("Patched CombatBehaviourUtils.FireProjectile for hostile arrow velocity and archer aim scatter.");
            }
            catch (Exception ex)
            {
                Warn("Could not patch CombatBehaviourUtils.FireProjectile; the hostile arrow ballistics modifiers are disabled. " + ex.GetBaseException().Message);
            }
        }

        private bool PatchOptionalPostfix(
            MethodBase original,
            Type patchType,
            string patchMethodName,
            string targetName,
            string featureName)
        {
            MethodInfo postfix = AccessTools.Method(patchType, patchMethodName);
            if (original == null || postfix == null)
            {
                Warn("Could not patch " + targetName + "; the " + featureName + " is disabled.");
                return false;
            }

            try
            {
                _harmony.Patch(original, null, new HarmonyMethod(postfix));
                LogDiagnostic("Patched " + targetName + " for the " + featureName + ".");
                return true;
            }
            catch (Exception ex)
            {
                Warn("Could not patch " + targetName + "; the " + featureName + " is disabled. " + ex.GetBaseException().Message);
                return false;
            }
        }

        private void PatchOptionalPrefix(
            MethodBase original,
            Type patchType,
            string patchMethodName,
            string targetName,
            string featureName)
        {
            MethodInfo prefix = AccessTools.Method(patchType, patchMethodName);
            if (original == null || prefix == null)
            {
                Warn("Could not patch " + targetName + "; the " + featureName + " is disabled.");
                return;
            }

            try
            {
                _harmony.Patch(original, new HarmonyMethod(prefix));
                LogDiagnostic("Patched " + targetName + " for the " + featureName + ".");
            }
            catch (Exception ex)
            {
                Warn("Could not patch " + targetName + "; the " + featureName + " is disabled. " + ex.GetBaseException().Message);
            }
        }

        private void PatchPoiseDamage()
        {
            MethodInfo original = AccessTools.Method(
                typeof(NpcGeneralFSM),
                "OnDamageTaken",
                new[] { typeof(DamageOutcome) });
            MethodInfo prefix = AccessTools.Method(typeof(PlayerPoiseDamagePatch), nameof(PlayerPoiseDamagePatch.Prefix));
            MethodInfo finalizer = AccessTools.Method(typeof(PlayerPoiseDamagePatch), nameof(PlayerPoiseDamagePatch.Finalizer));
            if (original == null || prefix == null || finalizer == null)
            {
                Warn("Could not patch NpcGeneralFSM.OnDamageTaken; the player poise-damage modifier is disabled.");
                return;
            }

            try
            {
                _harmony.Patch(
                    original,
                    new HarmonyMethod(prefix),
                    null,
                    null,
                    new HarmonyMethod(finalizer),
                    null);
                LogDiagnostic("Patched NpcGeneralFSM.OnDamageTaken for the player poise-damage modifier.");
            }
            catch (Exception ex)
            {
                Warn("Could not patch NpcGeneralFSM.OnDamageTaken; the player poise-damage modifier is disabled. " + ex.GetBaseException().Message);
            }

            MethodInfo forceOriginal = AccessTools.Method(
                typeof(EnemyBaseClass),
                "OnDamageTaken",
                new[] { typeof(DamageOutcome) });
            MethodInfo forcePrefix = AccessTools.Method(typeof(PlayerForceDamagePatch), nameof(PlayerForceDamagePatch.Prefix));
            MethodInfo forceFinalizer = AccessTools.Method(typeof(PlayerForceDamagePatch), nameof(PlayerForceDamagePatch.Finalizer));
            if (forceOriginal == null || forcePrefix == null || forceFinalizer == null)
            {
                Warn("Could not patch EnemyBaseClass.OnDamageTaken; resisted-arrow force scaling is disabled.");
            }
            else
            {
                try
                {
                    _harmony.Patch(
                        forceOriginal,
                        new HarmonyMethod(forcePrefix),
                        null,
                        null,
                        new HarmonyMethod(forceFinalizer),
                        null);
                    LogDiagnostic("Patched EnemyBaseClass.OnDamageTaken for resisted-arrow force scaling.");
                }
                catch (Exception ex)
                {
                    Warn("Could not patch EnemyBaseClass.OnDamageTaken; resisted-arrow force scaling is disabled. " + ex.GetBaseException().Message);
                }
            }

            MethodInfo flinchOriginal = AccessTools.Method(typeof(NpcElement), nameof(NpcElement.DealPoiseDamage));
            MethodInfo flinchPrefix = AccessTools.Method(typeof(RoutineResistedFlinchPatch), nameof(RoutineResistedFlinchPatch.Prefix));
            if (flinchOriginal == null || flinchPrefix == null)
            {
                Warn("Could not patch NpcElement.DealPoiseDamage; strongly resisted hits keep their native small flinch.");
            }
            else
            {
                try
                {
                    _harmony.Patch(flinchOriginal, new HarmonyMethod(flinchPrefix));
                    LogDiagnostic("Patched NpcElement.DealPoiseDamage for strongly resisted hit reactions.");
                }
                catch (Exception ex)
                {
                    Warn("Could not patch NpcElement.DealPoiseDamage; strongly resisted hits keep their native small flinch. " + ex.GetBaseException().Message);
                }
            }
        }

        private void PatchTenacity()
        {
            MethodInfo buildupStatus = AccessTools.Method(
                typeof(CharacterStatuses),
                nameof(CharacterStatuses.BuildupStatus),
                new[] { typeof(float), typeof(StatusTemplate), typeof(StatusSourceInfo) });
            MethodInfo buildupPrefix = AccessTools.Method(
                typeof(PotionPoisoningBuildupPatch),
                nameof(PotionPoisoningBuildupPatch.Prefix));
            if (buildupStatus == null || buildupPrefix == null)
            {
                Warn("Could not patch CharacterStatuses.BuildupStatus; Potion Poisoning and Tenacity buildup tuning are disabled.");
            }
            else
            {
                try
                {
                    _harmony.Patch(buildupStatus, prefix: new HarmonyMethod(buildupPrefix));
                    LogDiagnostic("Patched CharacterStatuses.BuildupStatus for Potion Poisoning and Tenacity buildup tuning.");
                }
                catch (Exception ex)
                {
                    Warn("Could not patch CharacterStatuses.BuildupStatus; Potion Poisoning and Tenacity buildup tuning are disabled. " + ex.GetBaseException().Message);
                }
            }

            MethodInfo applyPersistentBuildupStatus = AccessTools.DeclaredMethod(
                typeof(PersistentAoE),
                "ApplyBuildupStatus",
                new[] { typeof(IAlive) });
            MethodInfo persistentBuildupPrefix = AccessTools.Method(
                typeof(PersistentAoEBuildupSourcePatch),
                nameof(PersistentAoEBuildupSourcePatch.Prefix));
            MethodInfo persistentBuildupFinalizer = AccessTools.Method(
                typeof(PersistentAoEBuildupSourcePatch),
                nameof(PersistentAoEBuildupSourcePatch.Finalizer));
            if (applyPersistentBuildupStatus == null
                || persistentBuildupPrefix == null
                || persistentBuildupFinalizer == null)
            {
                Warn("Could not patch PersistentAoE.ApplyBuildupStatus; ownerless persistent buildup remains outside Tenacity.");
            }
            else
            {
                try
                {
                    _harmony.Patch(
                        applyPersistentBuildupStatus,
                        prefix: new HarmonyMethod(persistentBuildupPrefix),
                        finalizer: new HarmonyMethod(persistentBuildupFinalizer));
                    LogDiagnostic("Patched PersistentAoE.ApplyBuildupStatus for Tenacity source attribution.");
                }
                catch (Exception ex)
                {
                    Warn("Could not patch PersistentAoE.ApplyBuildupStatus; ownerless persistent buildup remains outside Tenacity. "
                        + ex.GetBaseException().Message);
                }
            }

            MethodInfo staminaOriginal = AccessTools.Method(
                typeof(HealthElement),
                "BeforeHealthDecreaseEvents",
                new[] { typeof(Damage) });
            MethodInfo staminaPostfix = AccessTools.Method(
                typeof(TenacityStaminaDamagePatch),
                nameof(TenacityStaminaDamagePatch.Postfix));
            if (staminaOriginal == null || staminaPostfix == null)
            {
                Warn("Could not patch HealthElement.BeforeHealthDecreaseEvents; Tenacity will not reduce direct stamina damage.");
            }
            else
            {
                try
                {
                    _harmony.Patch(staminaOriginal, null, new HarmonyMethod(staminaPostfix));
                    LogDiagnostic("Patched HealthElement.BeforeHealthDecreaseEvents for Tenacity stamina damage.");
                }
                catch (Exception ex)
                {
                    Warn("Could not patch HealthElement.BeforeHealthDecreaseEvents; Tenacity will not reduce direct stamina damage. " + ex.GetBaseException().Message);
                }
            }

            MethodInfo parryOriginal = AccessTools.Method(typeof(HeroParry), "OnTakingDamage");
            MethodInfo parryPrefix = AccessTools.Method(
                typeof(TenacityParryPatch),
                nameof(TenacityParryPatch.Prefix));
            MethodInfo parryFinalizer = AccessTools.Method(
                typeof(TenacityParryPatch),
                nameof(TenacityParryPatch.Finalizer));
            if (parryOriginal == null || parryPrefix == null || parryFinalizer == null)
            {
                Warn("Could not patch HeroParry.OnTakingDamage; Tenacity will not reduce parry stamina damage.");
                return;
            }

            try
            {
                _harmony.Patch(
                    parryOriginal,
                    new HarmonyMethod(parryPrefix),
                    null,
                    null,
                    new HarmonyMethod(parryFinalizer),
                    null);
                LogDiagnostic("Patched HeroParry.OnTakingDamage for Tenacity parry stamina damage.");
            }
            catch (Exception ex)
            {
                Warn("Could not patch HeroParry.OnTakingDamage; Tenacity will not reduce parry stamina damage. " + ex.GetBaseException().Message);
            }
        }

        private bool DifficultyModifiersAreEnabled()
        {
            return _enabled != null
                && !Grailwright.Shared.BorrowedHeroContext.IsActive
                && _enabled.Value
                && _difficultyModifiersEnabled != null
                && _difficultyModifiersEnabled.Value;
        }

        private bool DifficultyModifierIsEnabled(ConfigEntry<bool> setting)
        {
            return DifficultyModifiersAreEnabled() && setting != null && setting.Value;
        }

        private float PresetPenaltyAmount()
        {
            return _supportingPressure == null
                ? 0.05f
                : Mathf.Clamp(_supportingPressure.Value, 0.0f, 0.50f);
        }

        private float PresetCostMultiplier()
        {
            return 1.0f + PresetPenaltyAmount();
        }

        private float PresetReductionMultiplier()
        {
            return 1.0f - PresetPenaltyAmount();
        }

        private float PresetPlayerPressureAmount()
        {
            return _playerDamagePressure == null
                ? 0.10f
                : Mathf.Clamp(_playerDamagePressure.Value, 0.0f, 0.50f);
        }

        private float PresetPlayerPressureCostMultiplier()
        {
            return 1.0f + PresetPlayerPressureAmount();
        }

        private float PresetPlayerPressureReductionMultiplier()
        {
            return 1.0f - PresetPlayerPressureAmount();
        }

        private void ApplyCombatManaRegeneration(Hero hero, ref float regeneration)
        {
            if (!DifficultyModifierIsEnabled(_modifyCombatManaRegeneration)
                || _combatManaRegenerationMultiplier == null
                || hero == null
                || hero.HasBeenDiscarded
                || hero.HeroCombat == null
                || !hero.HeroCombat.IsHeroInFight
                || regeneration <= 0.0f)
            {
                return;
            }

            float configuredMultiplier = Mathf.Clamp01(_combatManaRegenerationMultiplier.Value);
            if (ApproximatelyNeutral(configuredMultiplier))
            {
                return;
            }

            float manaShield = hero.ManaShield == null
                ? 0.0f
                : Mathf.Clamp01(hero.ManaShield.ModifiedValue);
            float effectiveMultiplier = Mathf.Lerp(configuredMultiplier, 1.0f, manaShield);
            regeneration *= effectiveMultiplier;
        }

        private void ApplyPositiveParryWindowBonus(Hero hero, ref IDuration duration)
        {
            if (!DifficultyModifierIsEnabled(_modifyParryWindowBonus)
                || _positiveParryWindowBonusMultiplier == null
                || hero == null
                || !ReferenceEquals(hero, Hero.Current))
            {
                return;
            }

            TimeDuration timeDuration = duration as TimeDuration;
            if (timeDuration == null
                || timeDuration.OriginalTime <= NativeBaseParryWindowSeconds + NeutralTolerance)
            {
                return;
            }

            float multiplier = Mathf.Clamp01(_positiveParryWindowBonusMultiplier.Value);
            if (ApproximatelyNeutral(multiplier))
            {
                return;
            }

            float positiveBonus = timeDuration.OriginalTime - NativeBaseParryWindowSeconds;
            duration = new TimeDuration(
                NativeBaseParryWindowSeconds + (positiveBonus * multiplier),
                timeDuration.UnscaledTime);
        }

        private ParryTalentDescriptionPatchState ApplyParryTalentDescriptionValue(
            TalentTemplate.Level level,
            Talent talent)
        {
            if (!ParryWindowBonusModifierIsEffective()
                || talent == null
                || talent.Template == null
                || !string.Equals(
                    talent.Template.name,
                    ParryKingTalentTemplateName,
                    StringComparison.Ordinal))
            {
                return null;
            }

            float multiplier = Mathf.Clamp01(_positiveParryWindowBonusMultiplier.Value);
            List<SkillReference> skills = level.Skills;
            if (skills == null)
            {
                return null;
            }

            foreach (SkillReference skill in skills)
            {
                if (skill == null || skill.variables == null)
                {
                    continue;
                }

                foreach (SkillVariable variable in skill.variables)
                {
                    if (variable != null
                        && variable.value > 0.0f
                        && string.Equals(
                            variable.name,
                            ParryKingTalentValueName,
                            StringComparison.Ordinal))
                    {
                        ParryTalentDescriptionPatchState state =
                            new ParryTalentDescriptionPatchState
                            {
                                Variable = variable,
                                OriginalValue = variable.value
                            };
                        variable.value *= multiplier;
                        return state;
                    }
                }
            }

            return null;
        }

        private static void RestoreParryTalentDescriptionValue(
            ParryTalentDescriptionPatchState state)
        {
            if (state == null || state.Restored || state.Variable == null)
            {
                return;
            }

            state.Variable.value = state.OriginalValue;
            state.Restored = true;
        }

        private ParryItemDescriptionPatchState ApplyParryItemDescriptionValue(
            Item item,
            Hero hero)
        {
            if (!DifficultyModifierIsEnabled(_modifyParryWindowBonus)
                || _positiveParryWindowBonusMultiplier == null
                || item == null
                || item.Template == null
                || hero == null
                || SkillVariableOverridesField == null)
            {
                return null;
            }

            string templateGuid = item.Template.GUID;
            string skillGraphGuid;
            bool useExactBonusDescription;
            if (string.Equals(templateGuid, ParryingDaggerTemplateGuid, StringComparison.OrdinalIgnoreCase))
            {
                skillGraphGuid = ParryingDaggerSkillGraphGuid;
                useExactBonusDescription = true;
            }
            else if (string.Equals(templateGuid, RadiantShieldTemplateGuid, StringComparison.OrdinalIgnoreCase))
            {
                skillGraphGuid = RadiantShieldParrySkillGraphGuid;
                useExactBonusDescription = false;
            }
            else
            {
                return null;
            }

            float multiplier = Mathf.Clamp01(_positiveParryWindowBonusMultiplier.Value);
            foreach (Skill skill in item.ItemEffectsSkills)
            {
                if (skill == null
                    || skill.Graph == null
                    || !string.Equals(skill.Graph.GUID, skillGraphGuid, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                float? modifyValue = skill.GetVariable(ParryItemModifyValueName, hero);
                if (!modifyValue.HasValue || modifyValue.Value <= 0.0f)
                {
                    continue;
                }

                ParryItemDescriptionPatchState state = new ParryItemDescriptionPatchState
                {
                    Skill = skill,
                    VariableOverrides = CloneSkillVariables(
                        SkillVariableOverridesField.GetValue(skill) as List<SkillVariable>),
                    UseExactBonusDescription = useExactBonusDescription
                };
                try
                {
                    float scaledModifyValue = modifyValue.Value * multiplier;
                    skill.OverrideVariable(ParryItemModifyValueName, scaledModifyValue);
                    if (useExactBonusDescription)
                    {
                        float? calculatedValue = skill.GetVariable(
                            ParryItemCalculatedValueName,
                            hero);
                        if (!calculatedValue.HasValue)
                        {
                            RestoreParryItemDescriptionValue(state);
                            return null;
                        }
                        state.EffectiveBonusSeconds = calculatedValue.Value;
                    }
                    return state;
                }
                catch
                {
                    RestoreParryItemDescriptionValue(state);
                    throw;
                }
            }

            return null;
        }

        private static void RestoreParryItemDescriptionValue(
            ParryItemDescriptionPatchState state)
        {
            if (state == null || state.Restored)
            {
                return;
            }

            if (SkillVariableOverridesField != null && state.Skill != null)
            {
                SkillVariableOverridesField.SetValue(
                    state.Skill,
                    state.VariableOverrides);
            }
            state.Restored = true;
        }

        private static string ReplaceParryItemDescription(
            ParryItemDescriptionPatchState state,
            string description)
        {
            if (state == null || !state.UseExactBonusDescription)
            {
                return description;
            }

            return HeroStatType.ParryWindowBonus.DisplayName.ToString()
                + ": +"
                + state.EffectiveBonusSeconds.ToString("0.####", CultureInfo.InvariantCulture)
                + "s.";
        }

        private void ApplyCriticalDamageBonusMultiplier(
            DamageModifiersInfo modifiersInfo,
            ref float damageModifier)
        {
            if (!DifficultyModifierIsEnabled(_modifyCriticalDamageBonus)
                || _positiveCriticalDamageBonusMultiplier == null
                || !modifiersInfo.IsCritical
                || modifiersInfo.CriticalMultiplier <= NativeCriticalDamageBonus + NeutralTolerance)
            {
                return;
            }

            float multiplier = Mathf.Clamp01(_positiveCriticalDamageBonusMultiplier.Value);
            if (ApproximatelyNeutral(multiplier))
            {
                return;
            }

            float positiveBonus = modifiersInfo.CriticalMultiplier - NativeCriticalDamageBonus;
            damageModifier -= positiveBonus * (1.0f - multiplier);
        }

        private void ApplyDashStaminaCostMultiplier(ref float staminaCost)
        {
            if (!DifficultyModifierIsEnabled(_modifyDashStaminaCost)
                || _dashStaminaCostMultiplier == null
                || staminaCost <= 0.0f)
            {
                return;
            }

            staminaCost *= Mathf.Clamp(_dashStaminaCostMultiplier.Value, 0.25f, 3.0f);
        }

        private float PresetArrowVelocityMultiplier()
        {
            return _arrowVelocityMultiplier == null
                ? 1.30f
                : Mathf.Clamp(_arrowVelocityMultiplier.Value, 1.0f, 3.0f);
        }

        private float PresetEnemySightRangeMultiplier()
        {
            return _enemyAwarenessMultiplier == null
                ? 1.40f
                : Mathf.Clamp(_enemyAwarenessMultiplier.Value, 1.0f, 3.0f);
        }

        internal float GetEnemySightRangeMultiplierForInterop()
        {
            return DifficultyModifierIsEnabled(_modifyEnemySightRange)
                ? PresetEnemySightRangeMultiplier()
                : 1.0f;
        }

        private float PresetEnemyHearingRangeMultiplier()
        {
            return PresetEnemySightRangeMultiplier();
        }

        private float PresetEnemyAggroPersistenceMultiplier()
        {
            return PresetEnemySightRangeMultiplier();
        }

        internal float GetEnemyAggroPersistenceMultiplierForInterop()
        {
            return DifficultyModifierIsEnabled(_modifyEnemyAggroPersistence)
                ? PresetEnemyAggroPersistenceMultiplier()
                : 1.0f;
        }

        private float PresetPotionPoisoningDecayPerSecond()
        {
            float windowSeconds = _potionPoisoningWindowSeconds == null
                ? 10.0f
                : Mathf.Clamp(_potionPoisoningWindowSeconds.Value, 1.0f, 60.0f);
            return 20.0f / windowSeconds;
        }

        private float PresetFoodHealthRateMultiplier()
        {
            return _foodHealthRateMultiplier == null
                ? 0.375f
                : Mathf.Clamp(_foodHealthRateMultiplier.Value, 0.0f, 2.0f);
        }

        private float PresetFoodHealthDurationMultiplier()
        {
            return _foodHealthDurationMultiplier == null
                ? 4.0f
                : Mathf.Clamp(_foodHealthDurationMultiplier.Value, 0.25f, 8.0f);
        }

        private float PresetFoodStaminaRate()
        {
            return _foodStaminaPerSecond == null
                ? 1.0f
                : Mathf.Clamp(_foodStaminaPerSecond.Value, 0.0f, 10.0f);
        }

        private float ConfiguredEnemyMovementSpeedMultiplier(NpcElement npc)
        {
            float mobilityShare = EnemyMovementMobilityShare(npc);
            float configuredMultiplier = _enemyMovementSpeedMultiplier == null
                ? 1.0f
                : Mathf.Clamp(_enemyMovementSpeedMultiplier.Value, 1.0f, 2.0f);
            return 1.0f + ((configuredMultiplier - 1.0f) * mobilityShare);
        }

        private float EnemyMovementMobilityShare(NpcElement npc)
        {
            if (npc == null || npc.Template == null)
            {
                return 0.0f;
            }

            NpcType npcType = npc.Template.NpcType;
            if (npcType == NpcType.Boss
                || npcType == NpcType.MiniBoss
                || npcType == NpcType.Critter
                || !npc.Template.requiresPathToTarget)
            {
                return 0.0f;
            }

            TargetClassification targetClass = GetTargetClassification(npc, npc.HealthElement);
            if (targetClass.IsBossClass
                || targetClass.IsBear
                || targetClass.IsConstruct
                || targetClass.IsFlora)
            {
                return 0.0f;
            }

            int weight = npc.Template.npcWeight;
            float mobilityShare = weight >= 250 ? 0.0f : weight >= 150 ? 0.5f : 1.0f;
            if (npcType == NpcType.Elite || targetClass.IsBulkyMonster)
            {
                mobilityShare = Math.Min(mobilityShare, 0.5f);
            }

            EnemyArmorTier armorTier = targetClass.ArmorProfile == null
                ? EnemyArmorTier.Unknown
                : targetClass.ArmorProfile.Tier;
            string armorEvidence;
            if (armorTier != EnemyArmorTier.Unknown
                || TryGetOrdinaryHumanoidArmorTier(targetClass, out armorTier, out armorEvidence))
            {
                if (armorTier == EnemyArmorTier.Heavy)
                {
                    return 0.0f;
                }
                if (armorTier == EnemyArmorTier.Medium)
                {
                    mobilityShare = Math.Min(mobilityShare, 0.5f);
                }
            }

            return mobilityShare;
        }

        private float PresetLightArmorMovementMultiplier()
        {
            return 1.0f + (PresetPenaltyAmount() * 0.5f);
        }

        private int ConfiguredAttackSlotBonus()
        {
            return _enemyAttackSlotBonus == null ? 0 : Mathf.Clamp(_enemyAttackSlotBonus.Value, 0, 11);
        }

        private void ApplyOutgoingHealthDamageModifier(ref float damageModifier)
        {
            if (!DifficultyModifierIsEnabled(_modifyPlayerDamageDealt))
            {
                return;
            }

            float multiplier = PresetPlayerPressureReductionMultiplier();
            if (ApproximatelyNeutral(multiplier))
            {
                return;
            }

            float before = damageModifier;
            damageModifier *= multiplier;
            LogDifficultyDiagnostic("PlayerDamageDealt", before, damageModifier, multiplier);
        }

        private float GetActiveWeakSpotDamageBonus()
        {
            if (!DifficultyModifiersAreEnabled() || _weakSpotDamageBonus == null)
            {
                return 0.0f;
            }

            return Mathf.Clamp(_weakSpotDamageBonus.Value, 0.0f, 0.50f);
        }

        private void ApplyWeakSpotDamageBonus(
            DamageModifiersInfo modifiersInfo,
            ref float damageModifier)
        {
            if (!modifiersInfo.IsWeakSpot)
            {
                return;
            }

            float bonus = GetActiveWeakSpotDamageBonus();
            if (bonus <= NeutralTolerance)
            {
                return;
            }

            float before = damageModifier;
            damageModifier += bonus;
            LogDifficultyDiagnostic(
                "WeakSpotDamageBonus",
                before,
                damageModifier,
                bonus);
        }

        private void ApplyIncomingHealthDamageModifier(ref float damageModifier)
        {
            if (!DifficultyModifierIsEnabled(_modifyPlayerDamageTaken))
            {
                return;
            }

            float multiplier = PresetPlayerPressureCostMultiplier();
            if (ApproximatelyNeutral(multiplier))
            {
                return;
            }

            float before = damageModifier;
            damageModifier *= multiplier;
            LogDifficultyDiagnostic("PlayerDamageTaken", before, damageModifier, multiplier);
        }

        private void ApplyPassiveShieldProtection(Hero hero, Damage damage, ref float damageModifier)
        {
            if (!DifficultyModifierIsEnabled(_passiveShieldProtectionEnabled)
                || hero == null
                || damage == null
                || !hero.WeaponsVisible
                || hero.IsBlocking
                || damage.IsBlocked
                || damage.IsParried
                || !damage.CanBeBlocked
                || damage.Type != DamageType.PhysicalHitSource)
            {
                return;
            }

            bool shieldInOffHand = true;
            Item shield = hero.Inventory.EquippedItem(EquipmentSlotType.OffHand);
            if (shield == null || !shield.IsShield)
            {
                shieldInOffHand = false;
                shield = hero.Inventory.EquippedItem(EquipmentSlotType.MainHand);
            }

            if (shield == null
                || !shield.IsShield
                || shield.ItemStats == null
                || IsVersatileWeaponsHandSuppressed(shieldInOffHand))
            {
                return;
            }

            ICharacter damageDealer = damage.DamageDealer;
            if (damageDealer == null)
            {
                return;
            }

            Vector3 incomingDirection = damageDealer.Coords - hero.Coords;
            incomingDirection.y = 0.0f;
            Vector3 heroForward = hero.Forward();
            heroForward.y = 0.0f;
            if (incomingDirection.sqrMagnitude <= NeutralTolerance
                || heroForward.sqrMagnitude <= NeutralTolerance)
            {
                return;
            }

            float blockHalfAngle = Mathf.Clamp(shield.ItemStats.BlockAngle.ModifiedValue, 0.0f, 90.0f);
            float minimumForwardDot = Mathf.Cos(blockHalfAngle * Mathf.Deg2Rad);
            if (Vector3.Dot(heroForward.normalized, incomingDirection.normalized) <= minimumForwardDot)
            {
                return;
            }

            float effectiveBlock = shield.ItemStats.Block.ModifiedValue
                * ItemRequirementsUtils.GetBlockDamageReductionMultiplier(hero, shield);
            effectiveBlock = Mathf.Clamp(effectiveBlock, 0.0f, 100.0f);

            float presetShare = _passiveShieldProtectionShare == null
                ? 0.10f
                : Mathf.Clamp(_passiveShieldProtectionShare.Value, 0.0f, 0.50f);

            float passiveReduction = effectiveBlock * 0.01f * presetShare;
            if (passiveReduction <= 0.0f)
            {
                return;
            }

            float multiplier = 1.0f - passiveReduction;
            float before = damageModifier;
            damageModifier *= multiplier;
            LogDifficultyDiagnostic("PassiveShieldProtection", before, damageModifier, multiplier);
        }

        private bool IsVersatileWeaponsHandSuppressed(bool offHand)
        {
            if (!TryResolveVersatileWeaponsBridge())
            {
                return false;
            }

            try
            {
                return offHand
                    ? _versatileWeaponsIsOffHandSuppressed()
                    : _versatileWeaponsIsMainHandSuppressed();
            }
            catch (Exception exception)
            {
                _versatileWeaponsIsMainHandSuppressed = null;
                _versatileWeaponsIsOffHandSuppressed = null;
                if (!_versatileWeaponsBridgeFailureLogged)
                {
                    _versatileWeaponsBridgeFailureLogged = true;
                    Logger.LogWarning(
                        "Versatile Weapons hand-suppression API failed; passive shield protection is using native equipment state: "
                        + exception.GetBaseException().Message);
                }
                return false;
            }
        }

        private bool TryResolveVersatileWeaponsBridge()
        {
            if (_versatileWeaponsBridgeResolved)
            {
                return _versatileWeaponsIsMainHandSuppressed != null
                    && _versatileWeaponsIsOffHandSuppressed != null;
            }

            _versatileWeaponsBridgeResolved = true;
            BepInEx.PluginInfo pluginInfo;
            if (!Chainloader.PluginInfos.TryGetValue(
                    VersatileWeaponsPluginGuid,
                    out pluginInfo)
                || pluginInfo == null
                || pluginInfo.Instance == null)
            {
                return false;
            }

            Type apiType = pluginInfo.Instance.GetType().Assembly.GetType(
                VersatileWeaponsApiTypeName,
                false);
            MethodInfo mainMethod = apiType == null
                ? null
                : AccessTools.Method(
                    apiType,
                    "IsMainHandSuppressed",
                    Type.EmptyTypes);
            MethodInfo offMethod = apiType == null
                ? null
                : AccessTools.Method(
                    apiType,
                    "IsOffHandSuppressed",
                    Type.EmptyTypes);
            if (mainMethod == null || offMethod == null)
            {
                if (!_versatileWeaponsBridgeFailureLogged)
                {
                    _versatileWeaponsBridgeFailureLogged = true;
                    Logger.LogWarning(
                        "Versatile Weapons is loaded without its hand-suppression API; passive shield protection is using native equipment state.");
                }
                return false;
            }

            try
            {
                _versatileWeaponsIsMainHandSuppressed =
                    (Func<bool>)Delegate.CreateDelegate(
                        typeof(Func<bool>),
                        mainMethod);
                _versatileWeaponsIsOffHandSuppressed =
                    (Func<bool>)Delegate.CreateDelegate(
                        typeof(Func<bool>),
                        offMethod);
                return true;
            }
            catch (Exception exception)
            {
                if (!_versatileWeaponsBridgeFailureLogged)
                {
                    _versatileWeaponsBridgeFailureLogged = true;
                    Logger.LogWarning(
                        "Versatile Weapons hand-suppression API binding failed; passive shield protection is using native equipment state: "
                        + exception.GetBaseException().Message);
                }
                return false;
            }
        }

        private void ApplyPlayerArrowVelocity(ref Vector3 arrowVelocity)
        {
            if (!DifficultyModifierIsEnabled(_modifyPlayerArrowVelocity))
            {
                return;
            }

            float multiplier = PresetArrowVelocityMultiplier();
            float before = arrowVelocity.magnitude;
            arrowVelocity *= multiplier;
            LogDifficultyDiagnostic("PlayerArrowVelocity", before, arrowVelocity.magnitude, multiplier);
        }

        private void ApplyPlayerArrowGravity(DamageDealingProjectile projectile, float deltaTime)
        {
            if (!PlayerArrowDropModifierIsEffective()
                || projectile == null
                || !(projectile is Arrow)
                || Hero.Current == null
                || !ReferenceEquals(projectile.Owner, Hero.Current)
                || deltaTime <= 0.0f)
            {
                return;
            }

            Rigidbody body = projectile.GetComponentInChildren<Rigidbody>(true);
            if (body == null || body.isKinematic || !body.useGravity)
            {
                return;
            }

            float fixedDeltaTime = Time.fixedDeltaTime;
            if (fixedDeltaTime <= 0.0f)
            {
                return;
            }

            float gravityMultiplier = Clamp(_playerArrowGravityMultiplier.Value, 0.25f, 1.0f);
            float localTimeScale = deltaTime / fixedDeltaTime;
            float cancellationScale = (1.0f - gravityMultiplier) * localTimeScale * localTimeScale;
            body.AddForce(-Physics.gravity * cancellationScale, ForceMode.Acceleration);
        }

        private void ApplyEnemyHearingRange(ref float noiseRange)
        {
            if (!DifficultyModifierIsEnabled(_modifyEnemyHearingRange) || noiseRange <= 0.0f)
            {
                return;
            }

            float multiplier = PresetEnemyHearingRangeMultiplier();
            if (ApproximatelyNeutral(multiplier))
            {
                return;
            }

            float before = noiseRange;
            noiseRange *= multiplier;
            LogEnemyHearingRangeDiagnostic(before, noiseRange, multiplier);
        }

        private void ApplyEnemyAggroPersistence(NpcAI npcAI, ref float aggroDecreaseModifier)
        {
            if (!DifficultyModifierIsEnabled(_modifyEnemyAggroPersistence)
                || npcAI == null
                || !npcAI.Working
                || !npcAI.InCombat
                || npcAI.NpcElement == null
                || !npcAI.NpcElement.IsAlive
                || npcAI.NpcElement.IsSummonOrAlly
                || !WithFactionUtils.IsHostileToHero(npcAI.NpcElement)
                || aggroDecreaseModifier <= 0.0f)
            {
                return;
            }

            float multiplier = PresetEnemyAggroPersistenceMultiplier();
            if (ApproximatelyNeutral(multiplier))
            {
                return;
            }

            float before = aggroDecreaseModifier;
            aggroDecreaseModifier /= multiplier;
            LogDifficultyDiagnostic("EnemyAggroDecrease", before, aggroDecreaseModifier, 1.0f / multiplier);
        }

        private void CaptureConsumableRecovery(
            ItemSkillsInvoker invoker,
            ItemActionType actionType,
            ref ConsumableRecoveryPatchState state)
        {
            state = null;
            if (invoker == null || actionType != ItemActionType.Eat)
            {
                return;
            }

            Item item = invoker.ParentModel;
            Hero hero = Hero.Current;
            if (item == null
                || item.Template == null
                || item.Owner == null
                || hero == null
                || !ReferenceEquals(item.Owner.Character, hero))
            {
                return;
            }

            if (PotionOverdrinkingModifierIsEnabled()
                && item.Template.IsPotion)
            {
                state = new ConsumableRecoveryPatchState
                {
                    Hero = hero,
                    PotionTemplateGuid = item.Template.GUID,
                    PotionPoisoningBuckets = ClassifyPotionPoisoningBuckets(item),
                    IsPotionConsumption = true,
                    PreviousActiveState = _activeConsumableRecoveryState
                };
                _activeConsumableRecoveryState = state;
                return;
            }

            if (!item.IsEdible
                || item.Template.IsPotion
                || !FoodRecoveryModifierIsEffective())
            {
                return;
            }

            FoodSkillOverrideState foodState = ApplyFoodSkillOverrides(item, hero);
            if (foodState == null)
            {
                return;
            }

            RemoveLegacyFoodStaminaStatus(hero);
            state = new ConsumableRecoveryPatchState
            {
                Food = foodState
            };
        }

        private bool ShouldAllowFoodUse(Item item)
        {
            if (!FoodCombatRestrictionIsEffective()
                || item == null
                || item.Template == null
                || (!item.Template.IsPlainFood && !item.Template.IsDish))
            {
                return true;
            }

            Hero hero = Hero.Current;
            if (hero == null
                || item.Owner == null
                || !ReferenceEquals(item.Owner.Character, hero)
                || hero.HeroCombat == null
                || !hero.HeroCombat.IsHeroInFight)
            {
                return true;
            }

            ShowFoodCombatRestrictionNotification();
            LogDiagnostic(
                "Blocked food use during combat: item="
                + item.Template.GUID
                + ", preset="
                + _preset.Value.ToString()
                + ".");
            return false;
        }

        private void ShowFoodCombatRestrictionNotification()
        {
            float now = Time.unscaledTime;
            if (now < _nextFoodCombatNotificationAt)
            {
                return;
            }

            _nextFoodCombatNotificationAt = now + FoodCombatNotificationCooldownSeconds;
            Grailwright.Shared.GrailFloatingTextLoadErrorNotifier.TryShowEventNotification(
                PluginGuid,
                "food-combat-blocked",
                "Food cannot be consumed during combat.",
                "Gold",
                "Status",
                "Normal",
                "food-combat-blocked",
                "food",
                "VeryShort",
                0.25f,
                0.9f);
        }

        private void ApplyConsumableRecovery(ConsumableRecoveryPatchState state)
        {
            if (state == null)
            {
                return;
            }

            RestoreFoodSkillOverrides(state.Food);
            MarkFoodStatusForStaminaRecovery(state.Food);
            EnforceSingleFoodRecoveryStatus(state.Food == null ? null : state.Food.Hero);
            ApplyClassPotionPoisoningBuildup(state);
        }

        private static PotionPoisoningBucket ClassifyPotionPoisoningBuckets(Item item)
        {
            if (item == null)
            {
                return PotionPoisoningBucket.Utility;
            }

            PotionPoisoningBucket buckets = PotionPoisoningBucket.None;
            foreach (Skill skill in item.ItemEffectsSkills)
            {
                if (skill == null || skill.Graph == null)
                {
                    continue;
                }

                string graphGuid = skill.Graph.GUID;
                if (!string.Equals(graphGuid, FlatPotionRestorationGraphGuid, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(graphGuid, PercentPotionRestorationGraphGuid, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(graphGuid, TimedPotionRestorationGraphGuid, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                StatType restoredStat = skill.GetRichEnum("StatEnum");
                if (restoredStat == AliveStatType.Health)
                {
                    buckets |= PotionPoisoningBucket.Health;
                }
                else if (restoredStat == CharacterStatType.Mana)
                {
                    buckets |= PotionPoisoningBucket.Mana;
                }
                else if (restoredStat == CharacterStatType.Stamina)
                {
                    buckets |= PotionPoisoningBucket.Stamina;
                }
            }

            return buckets == PotionPoisoningBucket.None
                ? PotionPoisoningBucket.Utility
                : buckets;
        }

        private void ApplyClassPotionPoisoningBuildup(ConsumableRecoveryPatchState state)
        {
            if (state == null
                || !state.IsPotionConsumption
                || state.Hero == null
                || state.Hero.Statuses == null
                || !PotionOverdrinkingModifierIsEnabled())
            {
                return;
            }

            DecayPotionPoisoningBuckets(state.Hero);
            if (IsPotionPoisoningActive(state.Hero))
            {
                ClearPotionPoisoningBuckets(state.Hero);
                return;
            }

            float buildup = PotionPoisoningBuildupPerPotion;
            if ((state.PotionPoisoningBuckets & PotionPoisoningBucket.Health) != 0)
            {
                _healthPotionPoisoningBuildup += buildup;
            }
            if ((state.PotionPoisoningBuckets & PotionPoisoningBucket.Mana) != 0)
            {
                _manaPotionPoisoningBuildup += buildup;
            }
            if ((state.PotionPoisoningBuckets & PotionPoisoningBucket.Stamina) != 0)
            {
                _staminaPotionPoisoningBuildup += buildup;
            }
            if ((state.PotionPoisoningBuckets & PotionPoisoningBucket.Utility) != 0)
            {
                _utilityPotionPoisoningBuildup += buildup;
            }

            PotionPoisoningBucket completedBuckets = PotionPoisoningBucket.None;
            if (_healthPotionPoisoningBuildup >= NativePotionPoisoningThreshold)
            {
                completedBuckets |= PotionPoisoningBucket.Health;
            }
            if (_manaPotionPoisoningBuildup >= NativePotionPoisoningThreshold)
            {
                completedBuckets |= PotionPoisoningBucket.Mana;
            }
            if (_staminaPotionPoisoningBuildup >= NativePotionPoisoningThreshold)
            {
                completedBuckets |= PotionPoisoningBucket.Stamina;
            }
            if (_utilityPotionPoisoningBuildup >= NativePotionPoisoningThreshold)
            {
                completedBuckets |= PotionPoisoningBucket.Utility;
            }
            LogDifficultyDiagnostic(
                "PotionPoisoningBuckets:" + state.PotionPoisoningBuckets,
                0.0f,
                buildup,
                buildup);
            if (completedBuckets == PotionPoisoningBucket.None)
            {
                return;
            }

            TemplatesProvider templates = null;
            if (World.Services == null
                || !World.Services.TryGet<TemplatesProvider>(out templates)
                || !templates.AllLoaded)
            {
                ReportPotionPoisoningTemplateFailure("the native template provider was not ready");
                return;
            }

            StatusTemplate statusTemplate = templates.Get<StatusTemplate>(
                PotionPoisoningStatusGuid);
            if (statusTemplate == null)
            {
                ReportPotionPoisoningTemplateFailure("the native Potion Poisoning template was unavailable");
                return;
            }

            try
            {
                _applyingCompletedPotionPoisoningBuildup = true;
                _pendingPotionPoisoningPenaltyBuckets = completedBuckets;
                state.Hero.Statuses.BuildupStatus(
                    NativePotionPoisoningThreshold,
                    statusTemplate,
                    StatusSourceInfo.FromStatus(statusTemplate).WithCharacter(state.Hero));

                foreach (Status status in state.Hero.Statuses.AllStatuses)
                {
                    BuildupStatus potionPoisoning = status as BuildupStatus;
                    if (IsPotionPoisoningStatus(potionPoisoning)
                        && !potionPoisoning.Active)
                    {
                        potionPoisoning.CompleteBuildup();
                        break;
                    }
                }
            }
            finally
            {
                _applyingCompletedPotionPoisoningBuildup = false;
                _pendingPotionPoisoningPenaltyBuckets = PotionPoisoningBucket.None;
                ClearPotionPoisoningBuckets(state.Hero);
            }
        }

        private void DecayPotionPoisoningBuckets(Hero hero)
        {
            float now = Time.time;
            if (!ReferenceEquals(_potionPoisoningBucketHero, hero)
                || _potionPoisoningBucketUpdatedAt < 0.0f
                || now < _potionPoisoningBucketUpdatedAt)
            {
                ClearPotionPoisoningBuckets(hero);
                return;
            }

            float decay = (now - _potionPoisoningBucketUpdatedAt)
                * PresetPotionPoisoningDecayPerSecond();
            _healthPotionPoisoningBuildup = Mathf.Max(0.0f, _healthPotionPoisoningBuildup - decay);
            _manaPotionPoisoningBuildup = Mathf.Max(0.0f, _manaPotionPoisoningBuildup - decay);
            _staminaPotionPoisoningBuildup = Mathf.Max(0.0f, _staminaPotionPoisoningBuildup - decay);
            _utilityPotionPoisoningBuildup = Mathf.Max(0.0f, _utilityPotionPoisoningBuildup - decay);
            _potionPoisoningBucketUpdatedAt = now;
        }

        private void ClearPotionPoisoningBuckets(Hero hero)
        {
            _potionPoisoningBucketHero = hero;
            _potionPoisoningBucketUpdatedAt = Time.time;
            _healthPotionPoisoningBuildup = 0.0f;
            _manaPotionPoisoningBuildup = 0.0f;
            _staminaPotionPoisoningBuildup = 0.0f;
            _utilityPotionPoisoningBuildup = 0.0f;
        }

        private static bool IsPotionPoisoningActive(Hero hero)
        {
            if (hero == null || hero.Statuses == null)
            {
                return false;
            }

            foreach (Status status in hero.Statuses.AllStatuses)
            {
                BuildupStatus buildupStatus = status as BuildupStatus;
                if (IsPotionPoisoningStatus(buildupStatus)
                    && buildupStatus.Active)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsPotionPoisoningStatus(Status status)
        {
            return status != null
                && status.Template != null
                && string.Equals(
                    status.Template.GUID,
                    PotionPoisoningStatusGuid,
                    StringComparison.OrdinalIgnoreCase);
        }

        private void ReportPotionPoisoningTemplateFailure(string reason)
        {
            if (_reportedPotionPoisoningTemplateFailure)
            {
                return;
            }

            _reportedPotionPoisoningTemplateFailure = true;
            Warn("Could not complete class-based Potion Poisoning because " + reason + ".");
        }

        private void FinishConsumableRecovery(ConsumableRecoveryPatchState state)
        {
            if (state != null && ReferenceEquals(_activeConsumableRecoveryState, state))
            {
                _activeConsumableRecoveryState = state.PreviousActiveState;
            }
        }

        private FoodSkillOverrideState ApplyFoodSkillOverrides(Item item, Hero hero)
        {
            if (item == null
                || hero == null
                || SkillVariableOverridesField == null
                || !FoodRecoveryModifierIsEffective())
            {
                return null;
            }

            FoodSkillOverrideState state = new FoodSkillOverrideState
            {
                Item = item,
                Hero = hero
            };
            CaptureActiveFoodStatuses(hero, state.ExistingFoodStatuses);

            try
            {
                float rateMultiplier = PresetFoodHealthRateMultiplier();
                float durationMultiplier = PresetFoodHealthDurationMultiplier();
                foreach (Skill skill in item.ItemEffectsSkills)
                {
                    if (skill == null
                        || skill.Graph == null
                        || !string.Equals(skill.Graph.GUID, StandardFoodRecoveryGraphGuid, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (skill.GetRichEnum("StatEnum") != AliveStatType.HealthRegen)
                    {
                        continue;
                    }

                    float? authoredDuration = skill.GetVariable("Duration", hero);
                    if (authoredDuration.HasValue)
                    {
                        state.RecoveryDuration = Mathf.Max(
                            state.RecoveryDuration,
                            authoredDuration.Value * durationMultiplier);
                    }

                    List<SkillVariable> currentOverrides =
                        SkillVariableOverridesField.GetValue(skill) as List<SkillVariable>;
                    state.Snapshots.Add(new SkillVariableSnapshot
                    {
                        Skill = skill,
                        VariableOverrides = CloneSkillVariables(currentOverrides)
                    });

                    float? addValue = skill.GetVariable("AddValue", hero);
                    float? gain = skill.GetVariable("Gain", hero);
                    if (addValue.HasValue)
                    {
                        skill.OverrideVariable("AddValue", addValue.Value * rateMultiplier);
                    }
                    if (gain.HasValue)
                    {
                        skill.OverrideVariable("Gain", gain.Value * rateMultiplier);
                    }
                    if (authoredDuration.HasValue)
                    {
                        skill.OverrideVariable("Duration", authoredDuration.Value * durationMultiplier);
                    }
                }

                if (state.RecoveryDuration <= NeutralTolerance)
                {
                    RestoreFoodSkillOverrides(state);
                    return null;
                }

                return state;
            }
            catch
            {
                RestoreFoodSkillOverrides(state);
                throw;
            }
        }

        private static List<SkillVariable> CloneSkillVariables(List<SkillVariable> variables)
        {
            if (variables == null)
            {
                return null;
            }

            List<SkillVariable> clone = new List<SkillVariable>(variables.Count);
            for (int i = 0; i < variables.Count; i++)
            {
                SkillVariable variable = variables[i];
                clone.Add(variable == null ? null : variable.Copy());
            }
            return clone;
        }

        private static void RestoreFoodSkillOverrides(FoodSkillOverrideState state)
        {
            if (state == null || state.Restored)
            {
                return;
            }

            if (SkillVariableOverridesField == null)
            {
                state.Restored = true;
                return;
            }

            for (int i = 0; i < state.Snapshots.Count; i++)
            {
                SkillVariableSnapshot snapshot = state.Snapshots[i];
                if (snapshot != null && snapshot.Skill != null)
                {
                    SkillVariableOverridesField.SetValue(snapshot.Skill, snapshot.VariableOverrides);
                }
            }
            state.Restored = true;
        }

        private void MarkFoodStatusForStaminaRecovery(FoodSkillOverrideState state)
        {
            if (state == null
                || state.Hero == null
                || state.Hero.Statuses == null
                || state.RecoveryDuration <= NeutralTolerance)
            {
                return;
            }

            float staminaRate = PresetFoodStaminaRate();
            if (staminaRate <= NeutralTolerance)
            {
                return;
            }

            Status foodStatus = FindNewFoodHealthStatus(state);
            if (foodStatus == null || foodStatus.Skill == null)
            {
                if (!_reportedFoodStatusCaptureFailure)
                {
                    _reportedFoodStatusCaptureFailure = true;
                    Warn("Could not resolve the newly added native food status; added food stamina recovery was skipped.");
                }
                return;
            }

            foodStatus.Skill.OverrideVariable(FoodStaminaRateVariable, staminaRate);
            foodStatus.Skill.OverrideVariable(
                FoodRecoveryDurationVariable,
                state.RecoveryDuration);

            if (DiagnosticsEnabled())
            {
                LogDiagnostic(
                    "Food stamina status marked: item="
                    + (state.Item == null || state.Item.Template == null
                        ? "Unknown"
                        : state.Item.Template.GUID)
                    + ", status="
                    + foodStatus.Template.GUID
                    + ", rate="
                    + staminaRate.ToString("0.###", CultureInfo.InvariantCulture)
                    + ", duration="
                    + state.RecoveryDuration.ToString("0.###", CultureInfo.InvariantCulture)
                    + ".");
            }
        }

        private static void CaptureActiveFoodStatuses(
            Hero hero,
            HashSet<Status> destination)
        {
            if (hero == null || hero.Statuses == null || destination == null)
            {
                return;
            }

            foreach (Status status in hero.Statuses.AllStatuses)
            {
                if (IsFoodHealthStatus(status))
                {
                    destination.Add(status);
                }
            }
        }

        private static Status FindNewFoodHealthStatus(FoodSkillOverrideState state)
        {
            if (state == null || state.Hero == null || state.Hero.Statuses == null)
            {
                return null;
            }

            foreach (Status status in state.Hero.Statuses.AllStatuses)
            {
                if (IsFoodHealthStatus(status)
                    && !state.ExistingFoodStatuses.Contains(status))
                {
                    return status;
                }
            }

            return null;
        }

        private static bool IsFoodHealthStatus(Status status)
        {
            return status != null
                && status.Template != null
                && string.Equals(
                    status.Template.GUID,
                    FoodRecoveryStatusGuid,
                    StringComparison.OrdinalIgnoreCase)
                && status.Skill != null
                && status.Skill.GetRichEnum("StatEnum") == AliveStatType.HealthRegen;
        }

        private static void RemoveLegacyFoodStaminaStatus(Hero hero)
        {
            if (hero == null || hero.Statuses == null)
            {
                return;
            }

            List<Status> matchingStatuses = new List<Status>();
            foreach (Status status in hero.Statuses.AllStatuses)
            {
                if (status != null
                    && status.SourceInfo != null
                    && string.Equals(
                        status.SourceInfo.SourceUniqueID,
                        LegacyFoodStaminaStatusSourceId,
                        StringComparison.Ordinal))
                {
                    matchingStatuses.Add(status);
                }
            }

            for (int i = 0; i < matchingStatuses.Count; i++)
            {
                hero.Statuses.RemoveStatus(matchingStatuses[i]);
            }
        }

        private void EnforceSingleFoodRecoveryStatus(Hero hero)
        {
            if (hero == null
                || hero.Statuses == null
                || hero.HealthRegen == null
                || !FoodRecoveryModifierIsEffective())
            {
                return;
            }

            List<Status> foodStatuses = new List<Status>();
            foreach (Status status in hero.Statuses.AllStatuses)
            {
                if (IsFoodHealthStatus(status))
                {
                    foodStatuses.Add(status);
                }
            }
            if (foodStatuses.Count <= 1)
            {
                return;
            }

            Status winner = foodStatuses[0];
            float winningHealing = RemainingFoodHealing(hero, winner);
            float winningTime = winner.TimeLeftSeconds ?? 0.0f;
            for (int i = 1; i < foodStatuses.Count; i++)
            {
                Status candidate = foodStatuses[i];
                float candidateHealing = RemainingFoodHealing(hero, candidate);
                float candidateTime = candidate.TimeLeftSeconds ?? 0.0f;
                if (candidateHealing > winningHealing + NeutralTolerance
                    || (Math.Abs(candidateHealing - winningHealing) <= NeutralTolerance
                        && candidateTime > winningTime))
                {
                    winner = candidate;
                    winningHealing = candidateHealing;
                    winningTime = candidateTime;
                }
            }

            for (int i = 0; i < foodStatuses.Count; i++)
            {
                if (!ReferenceEquals(foodStatuses[i], winner))
                {
                    hero.Statuses.RemoveStatus(foodStatuses[i]);
                }
            }

            if (DiagnosticsEnabled())
            {
                LogDiagnostic(
                    "Food recovery arbitration kept one status: remainingHealing="
                    + winningHealing.ToString("0.###", CultureInfo.InvariantCulture)
                    + ", remainingSeconds="
                    + winningTime.ToString("0.###", CultureInfo.InvariantCulture)
                    + ", removed="
                    + (foodStatuses.Count - 1).ToString(CultureInfo.InvariantCulture)
                    + ".");
            }
        }

        private static float RemainingFoodHealing(Hero hero, Status status)
        {
            if (hero == null
                || hero.HealthRegen == null
                || status == null
                || status.Skill == null)
            {
                return 0.0f;
            }

            PassiveStatOverTime passive = status.Skill.TryGetElement<PassiveStatOverTime>();
            if (passive != null)
            {
                return Mathf.Max(0.0f, hero.HealthRegen.GetPrediction(passive));
            }

            float? rate = status.Skill.GetVariable("AddValue", hero);
            float timeLeft = status.TimeLeftSeconds ?? 0.0f;
            return Mathf.Max(0.0f, (rate ?? 0.0f) * timeLeft);
        }

        private bool HasActiveFoodStaminaRecovery(Hero hero)
        {
            if (hero == null
                || hero.Statuses == null
                || !FoodRecoveryModifierIsEffective())
            {
                return false;
            }

            foreach (Status status in hero.Statuses.AllStatuses)
            {
                if (!IsFoodHealthStatus(status))
                {
                    continue;
                }

                float? staminaRate = status.Skill.GetVariable(
                    FoodStaminaRateVariable,
                    hero);
                if (staminaRate.HasValue && staminaRate.Value > NeutralTolerance)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasActiveOverexertion(Hero hero)
        {
            if (hero == null)
            {
                return false;
            }

            foreach (PreventStaminaRegenDuration prevention in
                hero.Elements<PreventStaminaRegenDuration>())
            {
                if (prevention != null
                    && prevention.BlockType == StaminaRegenBlockType.Overexertion)
                {
                    return true;
                }
            }

            return false;
        }

        private void ApplyFoodOverexertionDuration(
            ICharacter character,
            StaminaRegenBlockType blockType,
            ref IDuration duration,
            ref IDuration depletedStatusDuration)
        {
            Hero hero = character as Hero;
            if (hero == null
                || blockType != StaminaRegenBlockType.Overexertion
                || !HasActiveFoodStaminaRecovery(hero))
            {
                return;
            }

            TimeDuration regenDuration = duration as TimeDuration;
            TimeDuration statusDuration = depletedStatusDuration as TimeDuration;
            if (regenDuration == null || statusDuration == null)
            {
                return;
            }

            duration = new TimeDuration(
                regenDuration.TimeLeft * FoodOverexertionDurationMultiplier,
                regenDuration.UnscaledTime);
            depletedStatusDuration = new TimeDuration(
                statusDuration.TimeLeft * FoodOverexertionDurationMultiplier,
                statusDuration.UnscaledTime);
        }

        private StaminaDepletedVignetteMode CurrentStaminaVignetteMode()
        {
            if (_enabled == null
                || !_enabled.Value
                || _staminaDepletedVignetteMode == null)
            {
                return StaminaDepletedVignetteMode.Native;
            }

            return _staminaDepletedVignetteMode.Value;
        }

        private void CacheStaminaVignette(VHeroStaminaUsedUpEffect view)
        {
            if (view == null)
            {
                return;
            }

            _staminaVignetteView = view;
            _staminaVignetteImage = StaminaVignetteImageField == null
                ? null
                : StaminaVignetteImageField.GetValue(view) as Image;
            if (StaminaVignetteFadeStrengthField != null)
            {
                object strength = StaminaVignetteFadeStrengthField.GetValue(view);
                if (strength is float && (float)strength > NeutralTolerance)
                {
                    _staminaVignetteStrength = (float)strength;
                }
            }
            if (_staminaVignetteStrength <= NeutralTolerance)
            {
                _staminaVignetteStrength = 1.0f;
            }
        }

        private static void KillNativeStaminaVignetteTween(VHeroStaminaUsedUpEffect view)
        {
            if (view == null || StaminaVignetteTweenField == null)
            {
                return;
            }

            Tween tween = StaminaVignetteTweenField.GetValue(view) as Tween;
            if (tween != null)
            {
                tween.Kill(false);
            }
        }

        private static void SetImageAlpha(Image image, float alpha)
        {
            if (image == null)
            {
                return;
            }

            Color color = image.color;
            color.a = Mathf.Clamp01(alpha);
            image.color = color;
        }

        private static void SetStaminaDepletedPostProcess(float weight, bool instant)
        {
            SpecialPostProcessService service =
                World.Services.TryGet<SpecialPostProcessService>();
            if (service == null || service.VolumeStaminaUsedUp == null)
            {
                return;
            }

            if (instant)
            {
                service.VolumeStaminaUsedUp.SetWeightInstant(weight);
            }
            else
            {
                service.VolumeStaminaUsedUp.SetWeight(weight, 1.0f);
            }
        }

        private void BeginStaminaVignetteFade(float targetAlpha)
        {
            if (_staminaVignetteImage == null)
            {
                _staminaVignetteFadeActive = false;
                return;
            }

            _staminaVignetteFadeStartAlpha = _staminaVignetteImage.color.a;
            _staminaVignetteFadeTargetAlpha = Mathf.Clamp01(targetAlpha);
            _staminaVignetteFadeElapsed = 0.0f;
            _staminaVignetteFadeActive = !Mathf.Approximately(
                _staminaVignetteFadeStartAlpha,
                _staminaVignetteFadeTargetAlpha);
            if (!_staminaVignetteFadeActive)
            {
                SetImageAlpha(
                    _staminaVignetteImage,
                    _staminaVignetteFadeTargetAlpha);
            }
        }

        private void UpdateStaminaVignetteFade()
        {
            if (!_staminaVignetteFadeActive)
            {
                return;
            }
            if (_staminaVignetteImage == null)
            {
                _staminaVignetteFadeActive = false;
                return;
            }

            float duration = _staminaDepletedVignetteFadeSeconds == null
                ? 0.30f
                : Mathf.Max(0.05f, _staminaDepletedVignetteFadeSeconds.Value);
            _staminaVignetteFadeElapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(_staminaVignetteFadeElapsed / duration);
            float easedProgress = Mathf.SmoothStep(0.0f, 1.0f, progress);
            SetImageAlpha(
                _staminaVignetteImage,
                Mathf.Lerp(
                    _staminaVignetteFadeStartAlpha,
                    _staminaVignetteFadeTargetAlpha,
                    easedProgress));
            if (progress >= 1.0f)
            {
                _staminaVignetteFadeActive = false;
            }
        }

        private float CaptureStaminaVignetteAlpha(VHeroStaminaUsedUpEffect view)
        {
            CacheStaminaVignette(view);
            return _staminaVignetteImage == null
                ? 0.0f
                : _staminaVignetteImage.color.a;
        }

        private void OnStaminaVignetteStarted(VHeroStaminaUsedUpEffect view)
        {
            bool wasActive = _staminaVignetteExhaustionActive;
            _staminaVignetteExhaustionActive = true;
            CacheStaminaVignette(view);

            StaminaDepletedVignetteMode mode = CurrentStaminaVignetteMode();
            if (mode == StaminaDepletedVignetteMode.Native)
            {
                _staminaVignetteFadeActive = false;
                if (_staminaVignetteImage != null)
                {
                    _staminaVignetteImage.enabled = true;
                }
                return;
            }
            if (wasActive)
            {
                if (mode == StaminaDepletedVignetteMode.Off)
                {
                    SetStaminaDepletedPostProcess(0.0f, true);
                }
                return;
            }

            KillNativeStaminaVignetteTween(view);
            _staminaVignetteFadeActive = false;
            if (_staminaVignetteImage == null)
            {
                return;
            }

            if (mode == StaminaDepletedVignetteMode.Off)
            {
                SetImageAlpha(_staminaVignetteImage, 0.0f);
                _staminaVignetteImage.enabled = false;
                SetStaminaDepletedPostProcess(0.0f, true);
                return;
            }

            _staminaVignetteImage.enabled = true;
            BeginStaminaVignetteFade(_staminaVignetteStrength);
        }

        private void OnStaminaVignetteStopped(
            VHeroStaminaUsedUpEffect view,
            float previousAlpha)
        {
            _staminaVignetteExhaustionActive = false;
            CacheStaminaVignette(view);

            StaminaDepletedVignetteMode mode = CurrentStaminaVignetteMode();
            if (mode == StaminaDepletedVignetteMode.Native)
            {
                _staminaVignetteFadeActive = false;
                if (_staminaVignetteImage != null)
                {
                    _staminaVignetteImage.enabled = true;
                }
                return;
            }

            KillNativeStaminaVignetteTween(view);
            if (_staminaVignetteImage == null)
            {
                return;
            }

            if (mode == StaminaDepletedVignetteMode.Off)
            {
                _staminaVignetteFadeActive = false;
                SetImageAlpha(_staminaVignetteImage, 0.0f);
                _staminaVignetteImage.enabled = false;
                return;
            }

            _staminaVignetteImage.enabled = true;
            SetImageAlpha(_staminaVignetteImage, previousAlpha);
            BeginStaminaVignetteFade(0.0f);
        }

        private void ApplyCurrentStaminaVignetteMode()
        {
            if (_staminaVignetteView == null || _staminaVignetteImage == null)
            {
                return;
            }

            StaminaDepletedVignetteMode mode = CurrentStaminaVignetteMode();
            if (mode == StaminaDepletedVignetteMode.Native)
            {
                _staminaVignetteFadeActive = false;
                _staminaVignetteImage.enabled = true;
                SetImageAlpha(
                    _staminaVignetteImage,
                    _staminaVignetteExhaustionActive
                        ? _staminaVignetteStrength
                        : 0.0f);
                SetStaminaDepletedPostProcess(
                    _staminaVignetteExhaustionActive ? 1.0f : 0.0f,
                    false);
                return;
            }

            KillNativeStaminaVignetteTween(_staminaVignetteView);
            if (mode == StaminaDepletedVignetteMode.Off)
            {
                _staminaVignetteFadeActive = false;
                SetImageAlpha(_staminaVignetteImage, 0.0f);
                _staminaVignetteImage.enabled = false;
                SetStaminaDepletedPostProcess(0.0f, true);
                return;
            }

            _staminaVignetteImage.enabled = true;
            SetStaminaDepletedPostProcess(
                _staminaVignetteExhaustionActive ? 1.0f : 0.0f,
                false);
            BeginStaminaVignetteFade(
                _staminaVignetteExhaustionActive
                    ? _staminaVignetteStrength
                    : 0.0f);
        }

        private void RestoreNativeStaminaVignettePresentation()
        {
            if (_staminaVignetteImage != null)
            {
                _staminaVignetteFadeActive = false;
                _staminaVignetteImage.enabled = true;
                SetImageAlpha(
                    _staminaVignetteImage,
                    _staminaVignetteExhaustionActive
                        ? _staminaVignetteStrength
                        : 0.0f);
            }
            SetStaminaDepletedPostProcess(
                _staminaVignetteExhaustionActive ? 1.0f : 0.0f,
                false);
        }

        private void RestoreFoodStaminaDirectly(Hero hero, float deltaTime)
        {
            if (hero == null
                || hero.Statuses == null
                || hero.Stamina == null
                || deltaTime <= 0.0f)
            {
                return;
            }

            if (!FoodRecoveryModifierIsEffective())
            {
                _foodStaminaTickElapsed = 0.0f;
                _foodStaminaWasSuspendedByOverexertion = false;
                return;
            }

            EnforceSingleFoodRecoveryStatus(hero);

            float staminaPerTick = 0.0f;
            foreach (Status status in hero.Statuses.AllStatuses)
            {
                if (!IsFoodHealthStatus(status))
                {
                    continue;
                }

                float? staminaRate = status.Skill.GetVariable(
                    FoodStaminaRateVariable,
                    hero);
                if (staminaRate.HasValue && staminaRate.Value > NeutralTolerance)
                {
                    staminaPerTick = Mathf.Max(staminaPerTick, staminaRate.Value);
                }
            }

            if (staminaPerTick <= NeutralTolerance)
            {
                _foodStaminaTickElapsed = 0.0f;
                _foodStaminaWasSuspendedByOverexertion = false;
                return;
            }

            if (HasActiveOverexertion(hero))
            {
                _foodStaminaTickElapsed = 0.0f;
                _foodStaminaWasSuspendedByOverexertion = true;
                return;
            }

            if (_foodStaminaWasSuspendedByOverexertion)
            {
                _foodStaminaWasSuspendedByOverexertion = false;
                _foodStaminaTickElapsed = FoodStaminaTickSeconds
                    - FoodStaminaPostOverexertionDelaySeconds;
            }

            if (hero.Stamina.IsMaxFloat)
            {
                _foodStaminaTickElapsed = 0.0f;
                return;
            }

            _foodStaminaTickElapsed += deltaTime;
            int ticks = Mathf.FloorToInt(_foodStaminaTickElapsed / FoodStaminaTickSeconds);
            if (ticks <= 0)
            {
                return;
            }

            _foodStaminaTickElapsed -= ticks * FoodStaminaTickSeconds;
            hero.Stamina.IncreaseBy(staminaPerTick * ticks);
            if (!_loggedFoodStaminaTickDiagnostic && DiagnosticsEnabled())
            {
                _loggedFoodStaminaTickDiagnostic = true;
                LogDiagnostic(
                    "Direct food stamina recovery ticked through the hero stat lock: rate="
                    + staminaPerTick.ToString("0.###", CultureInfo.InvariantCulture)
                    + ", ticks="
                    + ticks.ToString(CultureInfo.InvariantCulture)
                    + ", interval="
                    + FoodStaminaTickSeconds.ToString("0.###", CultureInfo.InvariantCulture)
                    + ".");
            }
        }

        private bool ShouldApplyNativePotionPoisoningBuildup(
            CharacterStatuses statuses,
            StatusTemplate statusTemplate,
            StatusSourceInfo sourceInfo)
        {
            if (statuses == null
                || !ReferenceEquals(statuses.ParentModel, Hero.Current)
                || statusTemplate == null
                || !string.Equals(
                    statusTemplate.GUID,
                    PotionPoisoningStatusGuid,
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (_applyingCompletedPotionPoisoningBuildup
                || !PotionOverdrinkingModifierIsEnabled())
            {
                return true;
            }

            ConsumableRecoveryPatchState activeState = _activeConsumableRecoveryState;
            if (activeState == null
                || !activeState.IsPotionConsumption
                || !ReferenceEquals(activeState.Hero, Hero.Current))
            {
                return true;
            }

            LogDifficultyDiagnostic(
                "SuppressedNativePotionPoisoning:" + activeState.PotionTemplateGuid,
                NativePotionPoisoningBuildup,
                0.0f,
                -NativePotionPoisoningBuildup);
            return false;
        }

        private void ApplyTenacityStatusBuildup(
            CharacterStatuses statuses,
            StatusTemplate statusTemplate,
            StatusSourceInfo sourceInfo,
            ref float buildupStrength)
        {
            Hero hero = Hero.Current;
            NpcElement target = statuses == null ? null : statuses.ParentModel as NpcElement;
            ICharacter source = sourceInfo.GetSourceCharacter ?? _activePersistentAoEBuildupDealer;
            if (buildupStrength <= 0.0f
                || statusTemplate == null
                || statusTemplate.IsPositive
                || hero == null
                || (!ReferenceEquals(source, hero) && !IsHeroSummonSource(source)))
            {
                return;
            }

            float tenacity;
            if (!TryGetTenacity(null, target, false, out tenacity))
            {
                return;
            }

            float statusTenacity = Mathf.Min(tenacity, TenacityStatusMaximum);
            float multiplier = 1.0f - (statusTenacity * 0.50f);
            float before = buildupStrength;
            buildupStrength = Mathf.Max(0.0f, before * multiplier);
            LogDifficultyDiagnostic("TenacityStatusBuildup", before, buildupStrength, multiplier);
        }

        private static void BeginPersistentAoEBuildupSource(
            WeakModelRef<ICharacter> damageDealer,
            ref ICharacter previousDealer)
        {
            previousDealer = _activePersistentAoEBuildupDealer;
            _activePersistentAoEBuildupDealer = damageDealer.Get();
        }

        private static void RestorePersistentAoEBuildupSource(ICharacter previousDealer)
        {
            _activePersistentAoEBuildupDealer = previousDealer;
        }

        private void ApplyPotionPoisoningPenalty(BuildupStatus status)
        {
            Hero hero = Hero.Current;
            if (!PotionOverdrinkingModifierIsEnabled()
                || !IsPotionPoisoningStatus(status)
                || status.Skill == null
                || hero == null
                || !ReferenceEquals(status.Character, hero)
                || _pendingPotionPoisoningPenaltyBuckets == PotionPoisoningBucket.None)
            {
                return;
            }

            List<PassiveStatModifier> modifiers =
                new List<PassiveStatModifier>();
            foreach (PassiveStatModifier modifier in status.Skill.Elements<PassiveStatModifier>())
            {
                modifiers.Add(modifier);
            }

            foreach (PassiveStatModifier modifier in modifiers)
            {
                if (ReferenceEquals(modifier.Stat, hero.CharacterStats.MaxMana)
                    && Mathf.Abs(modifier.Value + 20.0f) <= NeutralTolerance)
                {
                    modifier.Discard();
                }
            }

            _activePotionPoisoningDrainStatus = status;
            _activePotionPoisoningDrainHero = hero;
            _activePotionPoisoningDrainBuckets = _pendingPotionPoisoningPenaltyBuckets;
            float drainFraction = (_activePotionPoisoningDrainBuckets & PotionPoisoningBucket.Utility) != 0
                ? UtilityPotionPoisoningDrainFraction
                : ResourcePotionPoisoningDrainFraction;
            _potionPoisoningHealthDrainRemaining =
                (_activePotionPoisoningDrainBuckets & (PotionPoisoningBucket.Health | PotionPoisoningBucket.Utility)) != 0
                    ? hero.MaxHealth.ModifiedValue * drainFraction
                    : 0.0f;
            _potionPoisoningManaDrainRemaining =
                (_activePotionPoisoningDrainBuckets & (PotionPoisoningBucket.Mana | PotionPoisoningBucket.Utility)) != 0
                    ? hero.MaxMana.ModifiedValue * drainFraction
                    : 0.0f;
            _potionPoisoningStaminaDrainRemaining =
                (_activePotionPoisoningDrainBuckets & (PotionPoisoningBucket.Stamina | PotionPoisoningBucket.Utility)) != 0
                    ? hero.MaxStamina.ModifiedValue * drainFraction
                    : 0.0f;
        }

        private void ApplyPotionPoisoningDrain(BuildupStatus status, float previousProgress)
        {
            Hero hero = _activePotionPoisoningDrainHero;
            if (!PotionOverdrinkingModifierIsEnabled()
                || status == null
                || !ReferenceEquals(status, _activePotionPoisoningDrainStatus)
                || hero == null
                || !ReferenceEquals(hero, Hero.Current))
            {
                return;
            }

            float progressLost = Mathf.Clamp01(previousProgress)
                - Mathf.Clamp01(status.BuildupProgress);
            if (progressLost <= NeutralTolerance)
            {
                return;
            }
            float remainingProgress = Mathf.Max(
                NeutralTolerance,
                Mathf.Clamp01(previousProgress));
            float drainFraction = Mathf.Clamp01(progressLost / remainingProgress);

            ApplyPotionPoisoningStatDrain(
                hero.Health,
                ref _potionPoisoningHealthDrainRemaining,
                drainFraction,
                1.0f);
            ApplyPotionPoisoningStatDrain(
                hero.Mana,
                ref _potionPoisoningManaDrainRemaining,
                drainFraction,
                0.0f);
            ApplyPotionPoisoningStatDrain(
                hero.Stamina,
                ref _potionPoisoningStaminaDrainRemaining,
                drainFraction,
                0.0f);
        }

        private static void ApplyPotionPoisoningStatDrain(
            LimitedStat stat,
            ref float remainingDrain,
            float drainFraction,
            float minimumValue)
        {
            if (stat == null || remainingDrain <= NeutralTolerance)
            {
                return;
            }

            float plannedDrain = remainingDrain * drainFraction;
            float available = Mathf.Max(0.0f, stat.ModifiedValue - minimumValue);
            stat.DecreaseBy(Mathf.Min(plannedDrain, available));
            remainingDrain = Mathf.Max(0.0f, remainingDrain - plannedDrain);
        }

        private string ReplacePotionPoisoningDescription(
            Status status,
            string description)
        {
            if (!PotionOverdrinkingModifierIsEnabled()
                || !IsPotionPoisoningStatus(status)
                || !(status is BuildupStatus)
                || !((BuildupStatus)status).Active
                || !ReferenceEquals(status, _activePotionPoisoningDrainStatus))
            {
                return description;
            }

            if ((_activePotionPoisoningDrainBuckets & PotionPoisoningBucket.Utility) != 0)
            {
                return "Drains 15% of maximum HP, MP, and SP over this status.";
            }

            List<string> resources = new List<string>();
            if ((_activePotionPoisoningDrainBuckets & PotionPoisoningBucket.Health) != 0)
            {
                resources.Add("HP");
            }
            if ((_activePotionPoisoningDrainBuckets & PotionPoisoningBucket.Mana) != 0)
            {
                resources.Add("MP");
            }
            if ((_activePotionPoisoningDrainBuckets & PotionPoisoningBucket.Stamina) != 0)
            {
                resources.Add("SP");
            }
            if (resources.Count == 0)
            {
                return description;
            }
            string resourceText = resources.Count == 1
                ? resources[0]
                : resources.Count == 2
                    ? resources[0] + " and " + resources[1]
                    : resources[0] + ", " + resources[1] + ", and " + resources[2];
            return "Drains 30% of maximum " + resourceText + " over this status.";
        }

        private string AppendFoodStaminaDescription(
            FoodSkillOverrideState state,
            string description)
        {
            if (state == null || state.RecoveryDuration <= NeutralTolerance)
            {
                return description;
            }

            float staminaRate = PresetFoodStaminaRate();
            if (staminaRate <= NeutralTolerance)
            {
                return description;
            }

            string staminaLine = BuildFoodStaminaLine(
                staminaRate,
                state.RecoveryDuration);
            if (!string.IsNullOrEmpty(description)
                && description.IndexOf(staminaLine, StringComparison.Ordinal) >= 0)
            {
                return description;
            }

            return string.IsNullOrWhiteSpace(description)
                ? staminaLine
                : description.TrimEnd() + Environment.NewLine + staminaLine;
        }

        private string AppendActiveFoodStaminaDescription(
            Status status,
            string description)
        {
            if (status == null || status.Skill == null)
            {
                return description;
            }

            float? staminaRate = status.Skill.GetVariable(
                FoodStaminaRateVariable,
                status.Character);
            float? duration = status.Skill.GetVariable(
                FoodRecoveryDurationVariable,
                status.Character);
            if (!staminaRate.HasValue
                || staminaRate.Value <= NeutralTolerance
                || !duration.HasValue
                || duration.Value <= NeutralTolerance)
            {
                return description;
            }

            string staminaLine = BuildFoodStaminaLine(
                staminaRate.Value,
                duration.Value);
            if (!string.IsNullOrEmpty(description)
                && description.IndexOf(staminaLine, StringComparison.Ordinal) >= 0)
            {
                return description;
            }

            return string.IsNullOrWhiteSpace(description)
                ? staminaLine
                : description.TrimEnd() + Environment.NewLine + staminaLine;
        }

        private static string BuildFoodStaminaLine(float staminaRate, float durationSeconds)
        {
            string rate = staminaRate.ToString("0.###", CultureInfo.InvariantCulture);
            string duration = durationSeconds.ToString("0.###", CultureInfo.InvariantCulture);
            return "Restores " + rate + " stamina per second for " + duration
                + "s. While active, halves Stamina Depleted duration; stamina recovery pauses while depleted.";
        }

        private ValueTuple<string, Color> BuildBetterUiFoodOverlay(
            FoodSkillOverrideState state,
            ValueTuple<string, Color> result)
        {
            if (state == null || state.RecoveryDuration <= NeutralTolerance)
            {
                return result;
            }

            float staminaRate = PresetFoodStaminaRate();
            if (staminaRate <= NeutralTolerance)
            {
                return result;
            }

            int staminaTotal = Mathf.RoundToInt(staminaRate * state.RecoveryDuration);
            int duration = Mathf.RoundToInt(state.RecoveryDuration);
            string staminaText = "+" + staminaTotal + "/" + duration + "s";
            if (string.IsNullOrEmpty(result.Item1))
            {
                return new ValueTuple<string, Color>(staminaText, new Color(0.4f, 1.0f, 0.4f, 1.0f));
            }

            string existingText = result.Item2 == Color.white
                ? result.Item1
                : "<color=#" + ColorUtility.ToHtmlStringRGB(result.Item2) + ">" + result.Item1 + "</color>";
            string combined = existingText
                + " <color=#66FF66>"
                + staminaText
                + "</color>";
            if (_betterUiLastEffectCountGetter != null
                && _betterUiLastEffectCountSetter != null)
            {
                object countValue = _betterUiLastEffectCountGetter.Invoke(null, null);
                int effectCount = countValue is int ? (int)countValue : 1;
                _betterUiLastEffectCountSetter.Invoke(
                    null,
                    new object[] { Math.Max(1, effectCount) + 1 });
            }
            return new ValueTuple<string, Color>(combined, Color.white);
        }

        private float HostileArrowVelocityMultiplier(VGUtils.ShootParams shootParams)
        {
            if (!DifficultyModifierIsEnabled(_modifyHostileArrowVelocity)
                || !IsHostileNpcArrow(shootParams))
            {
                return 1.0f;
            }

            return PresetArrowVelocityMultiplier();
        }

        private void ApplyHostileArcherAimScatter(
            ref CombatBehaviourUtils.FireProjectileParams fireParams,
            VGUtils.ShootParams shootParams)
        {
            if (!DifficultyModifiersAreEnabled()
                || _hostileArcherAimScatter == null
                || !IsHostileNpcArrow(shootParams))
            {
                return;
            }

            float scatter = Mathf.Clamp(_hostileArcherAimScatter.Value, 0.0f, 2.0f);
            float before = fireParams.inaccuracy;
            if (scatter <= before + NeutralTolerance)
            {
                return;
            }

            fireParams.inaccuracy = Mathf.Max(before, scatter);
            LogDifficultyDiagnostic("HostileArcherAimScatter", before, fireParams.inaccuracy, scatter);
        }

        private static bool IsHostileNpcArrow(VGUtils.ShootParams shootParams)
        {
            return shootParams.shooter is NpcElement
                && Hero.Current != null
                && ReferenceEquals(shootParams.projectileSlotType, EquipmentSlotType.Quiver)
                && shootParams.shooter.IsHostileTo(Hero.Current);
        }

        private void ApplyEnemyAttackSlots(ref int value)
        {
            if (!DifficultyModifierIsEnabled(_modifyEnemyAttackSlots))
            {
                return;
            }

            int bonus = ConfiguredAttackSlotBonus();
            if (bonus <= 0)
            {
                return;
            }

            int before = value;
            long increased = (long)before + bonus;
            value = (int)Math.Min(increased, int.MaxValue);
            LogDifficultyDiagnostic("EnemyAttackSlots", before, value, bonus);
        }

        private void ApplyEnemyAttackRecovery(ref float value)
        {
            if (!DifficultyModifierIsEnabled(_modifyEnemyAttackRecovery))
            {
                return;
            }

            float multiplier = PresetReductionMultiplier();
            if (ApproximatelyNeutral(multiplier))
            {
                return;
            }

            float before = value;
            value = Mathf.Max(0.0f, value * multiplier);
            LogDifficultyDiagnostic("EnemyAttackRecovery", before, value, multiplier);
        }

        private void ApplyKillExperience(ref int value)
        {
            if (!DifficultyModifierIsEnabled(_modifyKillExperience) || value <= 0)
            {
                return;
            }

            float multiplier = ConfiguredExperienceMultiplier(_killExperienceMultiplier);
            if (ApproximatelyNeutral(multiplier))
            {
                return;
            }

            int before = value;
            value = Math.Max(1, Mathf.FloorToInt(value * multiplier));
            LogDifficultyDiagnostic("KillExperience", before, value, multiplier);
        }

        private void ApplyQuestExperience(ref float value)
        {
            if (!DifficultyModifierIsEnabled(_modifyQuestExperience) || value <= 0.0f)
            {
                return;
            }

            float multiplier = ConfiguredExperienceMultiplier(_questExperienceMultiplier);
            if (ApproximatelyNeutral(multiplier))
            {
                return;
            }

            float before = value;
            value *= multiplier;
            LogDifficultyDiagnostic("QuestExperience", before, value, multiplier);
        }

        private void ApplyProficiencyExperience(ref float value)
        {
            if (!DifficultyModifierIsEnabled(_modifyProficiencyExperience) || value <= 0.0f)
            {
                return;
            }

            float multiplier = ConfiguredExperienceMultiplier(_proficiencyExperienceMultiplier);
            if (ApproximatelyNeutral(multiplier))
            {
                return;
            }

            float before = value;
            value *= multiplier;
            LogDifficultyDiagnostic("ProficiencyExperience", before, value, multiplier);
        }

        private static float ConfiguredExperienceMultiplier(ConfigEntry<float> setting)
        {
            return setting == null
                ? 1.0f
                : Mathf.Clamp(setting.Value, 0.25f, 1.0f);
        }

        private bool ExperienceModifierIsEffective(ConfigEntry<bool> toggle, ConfigEntry<float> multiplier)
        {
            return DifficultyModifierIsEnabled(toggle)
                && !ApproximatelyNeutral(ConfiguredExperienceMultiplier(multiplier));
        }

        private void ApplyPercentExperience(ChangeReason reason, ref float percent)
        {
            if (percent <= 0.0f)
            {
                return;
            }
            if (reason == ChangeReason.Exploration && DifficultyModifierIsEnabled(_modifyExplorationExperience))
            {
                percent *= ConfiguredExperienceMultiplier(_explorationExperienceMultiplier);
            }
            else if (reason == ChangeReason.Proficiency && DifficultyModifierIsEnabled(_modifyProficiencyLevelExperience))
            {
                percent *= ConfiguredExperienceMultiplier(_proficiencyLevelExperienceMultiplier);
            }
        }

        private void ApplyCrimeBounty(SimpleCrimeType crimeType, ref float value)
        {
            if (!DifficultyModifierIsEnabled(_modifyCrimeBounties) || value <= 0.0f)
            {
                return;
            }
            ConfigEntry<float> setting;
            switch (crimeType)
            {
                case SimpleCrimeType.Combat:
                case SimpleCrimeType.Murder:
                    setting = _violentCrimeFineMultiplier;
                    break;
                case SimpleCrimeType.Theft:
                case SimpleCrimeType.Pickpocket:
                case SimpleCrimeType.Trespassing:
                case SimpleCrimeType.Lockpicking:
                    setting = _nonviolentCrimeFineMultiplier;
                    break;
                default:
                    return;
            }
            if (setting != null)
            {
                value *= Mathf.Clamp(setting.Value, 1.0f, 5.0f);
            }
        }

        private void ApplyPlayerPoiseDamage(DamageOutcome damageOutcome, ref PoisePatchState state)
        {
            state = null;
            Damage damage = damageOutcome.Damage;
            NpcElement target = damageOutcome.TargetPure as NpcElement;
            if (damage == null || target == null || !IsHeroDamageSource(damage, Hero.Current))
            {
                return;
            }

            float multiplier = 1.0f;
            if (DifficultyModifierIsEnabled(_modifyPlayerPoiseDamageDealt))
            {
                multiplier *= PresetReductionMultiplier();
            }

            float materialImpactMultiplier;
            if (TryGetMaterialImpactMultiplier(damageOutcome, out materialImpactMultiplier))
            {
                multiplier *= materialImpactMultiplier;
            }

            float tenacity;
            if (TryGetTenacity(damage, target, true, out tenacity))
            {
                multiplier *= 1.0f - tenacity;
            }

            bool suppressRoutineResistedFlinch = ShouldSuppressRoutineResistedFlinch(damageOutcome);
            if (!suppressRoutineResistedFlinch
                && (damage.PoiseDamage <= 0.0f || ApproximatelyNeutral(multiplier)))
            {
                return;
            }

            state = new PoisePatchState
            {
                Damage = damage,
                OriginalPoiseDamage = damage.PoiseDamage,
                PreviousSuppressRoutineResistedFlinch = _suppressRoutineResistedFlinch
            };
            _suppressRoutineResistedFlinch = _suppressRoutineResistedFlinch || suppressRoutineResistedFlinch;

            if (damage.PoiseDamage > 0.0f && !ApproximatelyNeutral(multiplier))
            {
                DamageParameters parameters = damage.Parameters;
                parameters.PoiseDamage = Mathf.Max(0.0f, state.OriginalPoiseDamage * multiplier);
                damage.Parameters = parameters;
                state.PoiseChanged = true;
                LogDifficultyDiagnostic("PlayerPoiseDamageDealt", state.OriginalPoiseDamage, parameters.PoiseDamage, multiplier);
            }
        }

        private void RestorePlayerPoiseDamage(PoisePatchState state)
        {
            if (state == null)
            {
                return;
            }

            _suppressRoutineResistedFlinch = state.PreviousSuppressRoutineResistedFlinch;
            if (state.Damage != null && state.PoiseChanged)
            {
                DamageParameters parameters = state.Damage.Parameters;
                parameters.PoiseDamage = state.OriginalPoiseDamage;
                state.Damage.Parameters = parameters;
            }
        }

        private bool TryGetMaterialImpactMultiplier(
            DamageOutcome damageOutcome,
            out float impactMultiplier)
        {
            impactMultiplier = 1.0f;
            if (!MaterialImpactRulesEnabled())
            {
                return false;
            }

            Damage damage = damageOutcome.Damage;
            if (damage == null
                || damage.IsDamageOverTime)
            {
                return false;
            }

            float effectivenessMultiplier;
            if (!TryGetDamageEffectivenessMultiplier(damage, out effectivenessMultiplier))
            {
                return false;
            }

            effectivenessMultiplier = Mathf.Clamp(effectivenessMultiplier, 0.0f, 1.0f);
            if (effectivenessMultiplier >= 0.9999f)
            {
                return false;
            }

            impactMultiplier = Mathf.Clamp(
                1.0f + ((effectivenessMultiplier - 1.0f) * MaterialImpactResistanceInheritance),
                1.0f - MaterialImpactResistanceInheritance,
                1.0f);
            return !ApproximatelyNeutral(impactMultiplier);
        }

        private bool ShouldSuppressRoutineResistedFlinch(DamageOutcome damageOutcome)
        {
            if (!MaterialImpactRulesEnabled())
            {
                return false;
            }

            Damage damage = damageOutcome.Damage;
            if (damage == null
                || damage.IsDamageOverTime)
            {
                return false;
            }

            float effectivenessMultiplier;
            return TryGetDamageEffectivenessMultiplier(damage, out effectivenessMultiplier)
                && effectivenessMultiplier <= StrongResistanceFlinchThreshold;
        }

        private void ApplyPlayerForceDamage(DamageOutcome damageOutcome, ref ForcePatchState state)
        {
            state = null;
            Damage damage = damageOutcome.Damage;
            NpcElement target = damageOutcome.TargetPure as NpcElement;
            if (damage == null
                || damage.ForceDamage <= 0.0f
                || target == null
                || !IsHeroDamageSource(damage, Hero.Current))
            {
                return;
            }

            float multiplier = 1.0f;
            float materialImpactMultiplier;
            if (TryGetMaterialImpactMultiplier(damageOutcome, out materialImpactMultiplier))
            {
                multiplier *= materialImpactMultiplier;
            }

            float tenacity;
            if (TryGetTenacity(damage, target, true, out tenacity))
            {
                multiplier *= 1.0f - tenacity;
            }

            if (ApproximatelyNeutral(multiplier))
            {
                return;
            }

            DamageParameters parameters = damage.Parameters;
            float original = parameters.ForceDamage;
            parameters.ForceDamage = Mathf.Max(0.0f, original * multiplier);
            damage.Parameters = parameters;
            state = new ForcePatchState
            {
                Damage = damage,
                OriginalForceDamage = original
            };
            LogDifficultyDiagnostic("PlayerForceDamage", original, parameters.ForceDamage, multiplier);
        }

        private void RestorePlayerForceDamage(ForcePatchState state)
        {
            if (state == null || state.Damage == null)
            {
                return;
            }

            DamageParameters parameters = state.Damage.Parameters;
            parameters.ForceDamage = state.OriginalForceDamage;
            state.Damage.Parameters = parameters;
        }

        private void ApplyTenacityHealthDamage(
            object healthElement,
            Damage damage,
            ref float damageModifier)
        {
            if (damage == null
                || damage.Type == DamageType.Interact
                || (!damage.IsDamageOverTime && damage.Type != DamageType.PhysicalHitSource
                    && damage.Type != DamageType.MagicalHitSource)
                || !IsHeroDamageSource(damage, Hero.Current))
            {
                return;
            }

            NpcElement target = ResolveDamageTargetOwner(healthElement, damage) as NpcElement;
            float tenacity;
            if (!TryGetTenacity(damage, target, true, out tenacity, true))
            {
                return;
            }

            float multiplier = 1.0f - (tenacity * 0.50f);
            if (ApproximatelyNeutral(multiplier))
            {
                return;
            }

            float before = damageModifier;
            damageModifier *= multiplier;
            LogDifficultyDiagnostic("TenacityHealthDamage", before, damageModifier, multiplier);
            RememberTenacityLesson(damage, GetTenacityWeaknessStrength(damage));
        }

        private void ApplyTenacityStaminaDamage(HealthElement healthElement, Damage damage)
        {
            if (damage == null
                || damage.IsDamageOverTime
                || (damage.Type != DamageType.PhysicalHitSource
                    && damage.Type != DamageType.MagicalHitSource)
                || damage.StaminaDamageAmount <= 0.0f)
            {
                return;
            }

            NpcElement target = healthElement == null ? null : healthElement.ParentModel as NpcElement;
            float tenacity;
            if (!TryGetTenacity(damage, target, true, out tenacity))
            {
                return;
            }

            float before = damage.StaminaDamageAmount;
            float multiplier = 1.0f - tenacity;
            damage.StaminaDamageAmount = Mathf.Max(0.0f, before * multiplier);
            LogDifficultyDiagnostic("TenacityStaminaDamage", before, damage.StaminaDamageAmount, multiplier);
        }

        private bool TryGetTenacity(
            Damage damage,
            NpcElement target,
            bool requireHeroDamageSource,
            out float tenacity,
            bool allowDamageOverTime = false)
        {
            tenacity = 0.0f;
            Hero hero = Hero.Current;
            if (!TenacityEnabled()
                || hero == null
                || target == null
                || (damage != null && damage.IsDamageOverTime && !allowDamageOverTime)
                || target.HasBeenDiscarded
                || !target.IsAlive
                || target.IsSummonOrAlly
                || target.Template == null
                || !WithFactionUtils.IsHostileToHero(target)
                || (requireHeroDamageSource && !IsHeroDamageSource(damage, hero)))
            {
                return false;
            }

            float classMaximum = TenacityClassMaximum(target.Template.NpcType);
            if (classMaximum <= 0.0f)
            {
                return false;
            }

            float campaignProgress = Mathf.Clamp01(
                (hero.Level.ModifiedValue - TenacityStartLevel)
                / (TenacityFullLevel - TenacityStartLevel));
            float campaignFactor = Mathf.Lerp(TenacityStartingStrength, 1.0f, campaignProgress);
            float baseTenacity = classMaximum
                * campaignFactor
                * PresetTenacityFactor();
            tenacity = ApplyHostResolve(baseTenacity, target, hero);
            if (tenacity <= NeutralTolerance)
            {
                return false;
            }

            if (damage != null)
            {
                tenacity *= 1.0f - 0.50f * GetTenacityWeaknessStrength(damage);
            }

            return true;
        }

        private float GetTenacityWeaknessStrength(Damage damage)
        {
            if (damage != null && damage.WeakSpotHit)
            {
                return 1.0f;
            }

            float effectivenessMultiplier;
            if (TryGetDamageEffectivenessMultiplier(damage, out effectivenessMultiplier))
            {
                return Mathf.Clamp01((effectivenessMultiplier - 1.0f) / 0.20f);
            }

            float nativeMultiplier;
            return TryGetNativeDamageEffectivenessMultiplier(damage, out nativeMultiplier)
                ? Mathf.Clamp01((nativeMultiplier - 1.0f) / 0.20f)
                : 0.0f;
        }

        private static bool TryGetNativeDamageEffectivenessMultiplier(
            Damage damage,
            out float multiplier)
        {
            multiplier = 1.0f;
            if (damage == null
                || damage.DamageTypeData == null
                || damage.DamageTypeData.Parts == null
                || damage.DamageReceivedMultiplierData == null)
            {
                return false;
            }

            float totalWeight = 0.0f;
            float weightedMultiplier = 0.0f;
            var partEnumerator = damage.DamageTypeData.Parts.GetEnumerator();
            try
            {
                while (partEnumerator.MoveNext())
                {
                    DamageTypeDataPart part = partEnumerator.Current;
                    float weight = Math.Max(0.0f, part.PercentageAsFloat);
                    if (weight <= 0.0001f)
                    {
                        continue;
                    }

                    float nativeMultiplier = damage.DamageReceivedMultiplierData.GetMultiplierForSubtype(part.SubType);
                    if (float.IsNaN(nativeMultiplier)
                        || float.IsInfinity(nativeMultiplier)
                        || nativeMultiplier < 0.0f)
                    {
                        return false;
                    }

                    totalWeight += weight;
                    weightedMultiplier += weight * nativeMultiplier;
                }
            }
            finally
            {
                partEnumerator.Dispose();
            }

            if (totalWeight <= 0.0001f)
            {
                return false;
            }

            multiplier = weightedMultiplier / totalWeight;
            return true;
        }

        private bool TenacityEnabled()
        {
            return _enabled != null
                && !Grailwright.Shared.BorrowedHeroContext.IsActive
                && _enabled.Value
                && _tenacityEnabled != null
                && _tenacityEnabled.Value;
        }

        private static float TenacityClassMaximum(NpcType npcType)
        {
            switch (npcType)
            {
                case NpcType.Trash:
                    return 0.12f;
                case NpcType.Normal:
                    return 0.18f;
                case NpcType.Elite:
                    return 0.30f;
                case NpcType.MiniBoss:
                    return 0.38f;
                case NpcType.Boss:
                    return 0.50f;
                case NpcType.Critter:
                case NpcType.HeroSummon:
                default:
                    return 0.0f;
            }
        }

        private float PresetTenacityFactor()
        {
            return _tenacityFactor == null
                ? 1.0f
                : Mathf.Clamp(_tenacityFactor.Value, 0.0f, 2.0f);
        }

        private float HostResolveFactor(NpcElement target, Hero hero)
        {
            if (target == null || hero == null || target.Template == null)
            {
                return 1.0f;
            }

            NpcType npcType = target.Template.NpcType;
            float maximumFactor = HostResolveMaximumFactor(npcType);
            if (maximumFactor <= 1.0f)
            {
                return 1.0f;
            }

            RefreshHostResolveSummonSnapshot(hero);
            float rangeSqr = HostResolveRange * HostResolveRange;
            int nearbySummons = 0;
            for (int i = 0; i < _hostResolveSummonSnapshot.Length; i++)
            {
                NpcElement summon = _hostResolveSummonSnapshot[i];
                if (!IsHostResolveSummonEligible(summon, hero)
                    || summon.CurrentDomain != target.CurrentDomain
                    || (summon.Coords - target.Coords).sqrMagnitude > rangeSqr)
                {
                    continue;
                }

                nearbySummons++;
                if (nearbySummons >= HostResolveSummonCountCap)
                {
                    break;
                }
            }

            int additionalSummons = Mathf.Max(0, nearbySummons - 1);
            float progress = Mathf.Clamp01(
                additionalSummons / (float)(HostResolveSummonCountCap - 1));
            return Mathf.Lerp(1.0f, maximumFactor, progress);
        }

        private static float HostResolveMaximumFactor(NpcType npcType)
        {
            switch (npcType)
            {
                case NpcType.Trash:
                case NpcType.Normal:
                case NpcType.Elite:
                    return CommonHostResolveMaximum;
                case NpcType.MiniBoss:
                    return MiniBossHostResolveMaximum;
                case NpcType.Boss:
                    return BossHostResolveMaximum;
                default:
                    return 1.0f;
            }
        }

        private float ApplyHostResolve(float baseTenacity, NpcElement target, Hero hero)
        {
            float cappedBaseTenacity = Mathf.Min(baseTenacity, TenacityMaximum);
            if (target == null || target.Template == null)
            {
                return cappedBaseTenacity;
            }

            float maximumFactor = HostResolveMaximumFactor(
                target.Template.NpcType);
            if (maximumFactor <= 1.0f)
            {
                return cappedBaseTenacity;
            }

            float factor = HostResolveFactor(target, hero);
            float progress = Mathf.Clamp01(
                (factor - 1.0f) / (maximumFactor - 1.0f));
            float cappedMaximumTenacity = Mathf.Min(
                baseTenacity * maximumFactor,
                TenacityMaximum);
            return Mathf.Lerp(
                cappedBaseTenacity,
                cappedMaximumTenacity,
                progress);
        }

        private void RefreshHostResolveSummonSnapshot(Hero hero)
        {
            if (ReferenceEquals(_hostResolveSnapshotHero, hero)
                && Time.unscaledTime < _hostResolveSnapshotExpiresAt)
            {
                return;
            }

            _hostResolveSnapshotHero = hero;
            _hostResolveSnapshotExpiresAt = Time.unscaledTime + HostResolveSnapshotIntervalSeconds;
            _hostResolveSummonBuildBuffer.Clear();
            foreach (NpcHeroSummon summon in World.All<NpcHeroSummon>())
            {
                if (IsHostResolveSummonEligible(summon.ParentModel, hero))
                {
                    _hostResolveSummonBuildBuffer.Add(summon.ParentModel);
                }
            }
            foreach (NpcAISummon summon in World.All<NpcAISummon>())
            {
                if (IsHostResolveSummonEligible(summon.ParentModel, hero))
                {
                    _hostResolveSummonBuildBuffer.Add(summon.ParentModel);
                }
            }
            _hostResolveSummonSnapshot = new NpcElement[_hostResolveSummonBuildBuffer.Count];
            _hostResolveSummonBuildBuffer.CopyTo(_hostResolveSummonSnapshot);
        }

        private static bool IsHostResolveSummonEligible(NpcElement summon, Hero hero)
        {
            return SummonOwnership.IsHeroOwned(summon, hero);
        }

        private void ApplyTenacityParry(
            HeroParry parry,
            HookResult<HealthElement, Damage> hook,
            ref ParryStaminaPatchState state)
        {
            state = null;
            Damage damage = hook.Value;
            NpcElement target = damage == null ? null : damage.DamageDealerPure as NpcElement;
            float tenacity;
            if (parry == null
                || !TryGetTenacity(null, target, false, out tenacity)
                || Hero.Current == null
                || Hero.Current.HeroStats == null
                || Hero.Current.HeroStats.ParryStaminaDamageMultiplier == null)
            {
                return;
            }

            state = new ParryStaminaPatchState
            {
                Tweak = new TenacityParryTweak(
                    Hero.Current.HeroStats.ParryStaminaDamageMultiplier,
                    1.0f - tenacity,
                    Hero.Current)
            };
            LogDifficultyDiagnostic("TenacityParryStaminaDamage", 1.0f, 1.0f - tenacity, 1.0f - tenacity);
        }

        private static void RestoreTenacityParry(ParryStaminaPatchState state)
        {
            if (state != null && state.Tweak != null)
            {
                state.Tweak.Discard();
            }
        }

        private void ReapplyDifficultyStatTweaks()
        {
            if (!_resourceStatsPatchAvailable)
            {
                RemoveDifficultyStatTweaks(_difficultyTweakHero);
                _difficultyTweakHero = null;
                return;
            }

            try
            {
                Hero hero = Hero.Current;
                if (hero == null || hero.HasBeenDiscarded)
                {
                    _difficultyTweakHero = null;
                    return;
                }

                _difficultyTweakHero = hero;
                ApplyDifficultyStatTweaks(hero);
            }
            catch (Exception ex)
            {
                Warn("Could not apply player stat difficulty modifiers: " + ex.GetBaseException().Message);
            }
        }

        private void ApplyDifficultyStatTweaks(Hero hero)
        {
            if (hero == null || hero.HasBeenDiscarded)
            {
                return;
            }

            CharacterStats stats = hero.CharacterStats;
            if (stats == null)
            {
                return;
            }

            float staminaMultiplier = DifficultyModifierIsEnabled(_modifyStaminaUsage)
                ? PresetCostMultiplier()
                : 1.0f;
            float manaMultiplier = DifficultyModifierIsEnabled(_modifyManaUsage)
                ? PresetCostMultiplier()
                : 1.0f;
            ApplyDifficultyStatTweak(
                hero,
                DifficultyStatTarget.StaminaUsage,
                stats.StaminaUsageMultiplier,
                staminaMultiplier);
            ApplyDifficultyStatTweak(
                hero,
                DifficultyStatTarget.ManaUsage,
                stats.ManaUsageMultiplier,
                manaMultiplier);

            float armorPenaltyMultiplier = DifficultyModifierIsEnabled(_modifyArmorWeightPenalties)
                ? PresetCostMultiplier()
                : 1.0f;
            ApplyDifficultyStatTweak(
                hero,
                DifficultyStatTarget.ArmorPenalty,
                hero.HeroStats.ArmorPenaltyMultiplier,
                armorPenaltyMultiplier);

            ArmorWeight armorWeight = hero.TryGetElement<ArmorWeight>();
            bool lightArmor = armorWeight != null && armorWeight.ArmorWeightType == ItemWeight.Light;
            float movementMultiplier = DifficultyModifierIsEnabled(_modifyLightArmorMobility) && lightArmor
                ? PresetLightArmorMovementMultiplier()
                : 1.0f;
            ApplyDifficultyStatTweak(
                hero,
                DifficultyStatTarget.LightArmorMovement,
                stats.MovementSpeedMultiplier,
                movementMultiplier);
        }

        private void ApplyDifficultyStatTweak(
            Hero hero,
            DifficultyStatTarget target,
            Stat stat,
            float multiplier)
        {
            List<DifficultyStatTweak> matchingTweaks = new List<DifficultyStatTweak>();
            foreach (DifficultyStatTweak tweak in hero.Elements<DifficultyStatTweak>())
            {
                if (tweak.Target == target)
                {
                    matchingTweaks.Add(tweak);
                }
            }

            DifficultyStatTweak current = matchingTweaks.Count > 0 ? matchingTweaks[0] : null;
            for (int i = 1; i < matchingTweaks.Count; i++)
            {
                matchingTweaks[i].Discard();
            }

            if (stat == null || ApproximatelyNeutral(multiplier))
            {
                if (current != null)
                {
                    current.Discard();
                }
                return;
            }

            if (current == null)
            {
                hero.AddElement(new DifficultyStatTweak(target, stat, multiplier));
                LogDifficultyDiagnostic(target.ToString(), 1.0f, multiplier, multiplier);
                return;
            }

            if (Math.Abs(current.Modifier - multiplier) > NeutralTolerance)
            {
                float before = current.Modifier;
                current.SetModifier(multiplier);
                LogDifficultyDiagnostic(target.ToString(), before, multiplier, multiplier);
            }
        }

        private void RemoveDifficultyStatTweaks(Hero hero)
        {
            if (hero == null || hero.HasBeenDiscarded)
            {
                return;
            }

            List<DifficultyStatTweak> tweaks = new List<DifficultyStatTweak>();
            foreach (DifficultyStatTweak tweak in hero.Elements<DifficultyStatTweak>())
            {
                tweaks.Add(tweak);
            }

            for (int i = 0; i < tweaks.Count; i++)
            {
                tweaks[i].Discard();
            }
        }

        private void RefreshEnemyRuntimeTweaks()
        {
            try
            {
                foreach (NpcElement npc in World.All<NpcElement>())
                {
                    ApplyEnemySightRangeTweak(npc);
                    ApplyEnemyMovementSpeedTweak(npc);
                }
                _reportedEnemyRuntimeRefreshFailure = false;
            }
            catch (Exception ex)
            {
                if (!_reportedEnemyRuntimeRefreshFailure)
                {
                    _reportedEnemyRuntimeRefreshFailure = true;
                    Warn("Could not refresh enemy runtime modifiers: " + ex.GetBaseException().Message);
                }
            }
        }

        private void ApplyEnemySightRangeTweak(NpcElement npc)
        {
            if (npc == null || npc.HasBeenDiscarded)
            {
                return;
            }

            EnemySightRangeTweak current = null;
            List<EnemySightRangeTweak> duplicateTweaks = null;
            foreach (EnemySightRangeTweak tweak in npc.Elements<EnemySightRangeTweak>())
            {
                if (current == null)
                {
                    current = tweak;
                }
                else
                {
                    if (duplicateTweaks == null)
                    {
                        duplicateTweaks = new List<EnemySightRangeTweak>();
                    }
                    duplicateTweaks.Add(tweak);
                }
            }

            if (duplicateTweaks != null)
            {
                for (int i = 0; i < duplicateTweaks.Count; i++)
                {
                    duplicateTweaks[i].Discard();
                }
            }

            if (!EnemySightRangeTargetIsEligible(npc))
            {
                if (current != null)
                {
                    current.Discard();
                }
                return;
            }

            float multiplier = PresetEnemySightRangeMultiplier();
            Stat sightLength = npc.NpcStats == null ? null : npc.NpcStats.SightLengthMultiplier;
            if (sightLength == null)
            {
                if (current != null)
                {
                    current.Discard();
                }
                return;
            }

            if (current == null)
            {
                npc.AddElement(new EnemySightRangeTweak(sightLength, multiplier));
                LogDifficultyDiagnostic("EnemySightRange", 1.0f, multiplier, multiplier);
                return;
            }

            if (Math.Abs(current.Modifier - multiplier) > NeutralTolerance)
            {
                float before = current.Modifier;
                current.SetModifier(multiplier);
                LogDifficultyDiagnostic("EnemySightRange", before, multiplier, multiplier);
            }
        }

        private bool EnemySightRangeTargetIsEligible(NpcElement npc)
        {
            return DifficultyModifierIsEnabled(_modifyEnemySightRange)
                && Hero.Current != null
                && npc.IsAlive
                && !npc.IsSummonOrAlly
                && npc.NpcAI != null
                && npc.NpcAI.Working
                && WithFactionUtils.IsHostileToHero(npc);
        }

        private void ApplyEnemyMovementSpeedTweak(NpcElement npc)
        {
            if (npc == null || npc.HasBeenDiscarded)
            {
                return;
            }

            EnemyMovementSpeedTweak current = null;
            List<EnemyMovementSpeedTweak> duplicateTweaks = null;
            foreach (EnemyMovementSpeedTweak tweak in npc.Elements<EnemyMovementSpeedTweak>())
            {
                if (current == null)
                {
                    current = tweak;
                }
                else
                {
                    if (duplicateTweaks == null)
                    {
                        duplicateTweaks = new List<EnemyMovementSpeedTweak>();
                    }
                    duplicateTweaks.Add(tweak);
                }
            }

            if (duplicateTweaks != null)
            {
                for (int i = 0; i < duplicateTweaks.Count; i++)
                {
                    duplicateTweaks[i].Discard();
                }
            }

            float multiplier = EnemyMovementSpeedTargetIsEligible(npc)
                ? ConfiguredEnemyMovementSpeedMultiplier(npc)
                : 1.0f;
            Stat movementSpeed = npc.CharacterStats == null
                ? null
                : npc.CharacterStats.MovementSpeedMultiplier;
            if (movementSpeed == null || ApproximatelyNeutral(multiplier))
            {
                if (current != null)
                {
                    current.Discard();
                }
                return;
            }

            if (current == null)
            {
                npc.AddElement(new EnemyMovementSpeedTweak(movementSpeed, multiplier));
                LogDifficultyDiagnostic("EnemyMovementSpeed", 1.0f, multiplier, multiplier);
                return;
            }

            if (Math.Abs(current.Modifier - multiplier) > NeutralTolerance)
            {
                float before = current.Modifier;
                current.SetModifier(multiplier);
                LogDifficultyDiagnostic("EnemyMovementSpeed", before, multiplier, multiplier);
            }
        }

        private bool EnemyMovementSpeedTargetIsEligible(NpcElement npc)
        {
            return DifficultyModifierIsEnabled(_modifyEnemyMovementSpeed)
                && Hero.Current != null
                && npc.IsAlive
                && !npc.IsSummonOrAlly
                && npc.NpcAI != null
                && npc.NpcAI.Working
                && npc.IsInCombat()
                && WithFactionUtils.IsHostileToHero(npc);
        }

        private void RemoveAllEnemySightRangeTweaks()
        {
            try
            {
                foreach (NpcElement npc in World.All<NpcElement>())
                {
                    if (npc == null || npc.HasBeenDiscarded)
                    {
                        continue;
                    }

                    List<EnemySightRangeTweak> tweaks = null;
                    foreach (EnemySightRangeTweak tweak in npc.Elements<EnemySightRangeTweak>())
                    {
                        if (tweaks == null)
                        {
                            tweaks = new List<EnemySightRangeTweak>();
                        }
                        tweaks.Add(tweak);
                    }
                    if (tweaks == null)
                    {
                        continue;
                    }
                    for (int i = 0; i < tweaks.Count; i++)
                    {
                        tweaks[i].Discard();
                    }
                }
            }
            catch (Exception ex)
            {
                Warn("Could not remove all enemy sight-range modifiers during shutdown: " + ex.GetBaseException().Message);
            }
        }

        private void RemoveAllEnemyMovementSpeedTweaks()
        {
            try
            {
                foreach (NpcElement npc in World.All<NpcElement>())
                {
                    if (npc == null || npc.HasBeenDiscarded)
                    {
                        continue;
                    }

                    List<EnemyMovementSpeedTweak> tweaks = null;
                    foreach (EnemyMovementSpeedTweak tweak in npc.Elements<EnemyMovementSpeedTweak>())
                    {
                        if (tweaks == null)
                        {
                            tweaks = new List<EnemyMovementSpeedTweak>();
                        }
                        tweaks.Add(tweak);
                    }
                    if (tweaks == null)
                    {
                        continue;
                    }
                    for (int i = 0; i < tweaks.Count; i++)
                    {
                        tweaks[i].Discard();
                    }
                }
            }
            catch (Exception ex)
            {
                Warn("Could not remove all enemy movement-speed modifiers during shutdown: " + ex.GetBaseException().Message);
            }
        }

        private static bool ApproximatelyNeutral(float value)
        {
            return Math.Abs(value - 1.0f) <= NeutralTolerance;
        }

        private void LogDifficultyDiagnostic(string lever, float before, float after, float adjustment)
        {
            if (!DiagnosticsEnabled())
            {
                return;
            }
            float nextDiagnosticAt;
            if (_nextDifficultyDiagnosticByLever.TryGetValue(
                    lever,
                    out nextDiagnosticAt)
                && Time.unscaledTime < nextDiagnosticAt)
            {
                return;
            }
            _nextDifficultyDiagnosticByLever[lever] = Time.unscaledTime
                + DifficultyDiagnosticIntervalSeconds;

            LogDiagnostic(
                "Difficulty modifier: lever="
                + lever
                + ", preset="
                + (_preset == null ? "Unknown" : _preset.Value.ToString())
                + ", before="
                + before.ToString("0.###", CultureInfo.InvariantCulture)
                + ", after="
                + after.ToString("0.###", CultureInfo.InvariantCulture)
                + ", adjustment="
                + adjustment.ToString("0.###", CultureInfo.InvariantCulture)
                + ".");
        }

        private void LogEnemyHearingRangeDiagnostic(float before, float after, float adjustment)
        {
            if (!DiagnosticsEnabled() || Time.unscaledTime < _nextEnemyHearingRangeDiagnosticAt)
            {
                return;
            }

            _nextEnemyHearingRangeDiagnosticAt = Time.unscaledTime + EnemyHearingRangeDiagnosticIntervalSeconds;
            LogDifficultyDiagnostic("EnemyHearingRange", before, after, adjustment);
        }

        private void EvaluateCompatibilityOverlaps()
        {
            try
            {
                EvaluateAvalonAiOverhaulOverlap();
                EvaluateCustomDifficultyOverlap();
                EvaluateFlatArrowsOverlap();
                EvaluateHarderLifeOverlap();
                EvaluateTaintedCombatOverlap();
                EvaluateTaintedInstinctsOverlap();
            }
            catch (Exception ex)
            {
                if (DiagnosticsEnabled())
                {
                    LogDiagnostic("Compatibility overlap check failed: " + ex.GetBaseException().Message);
                }
            }
        }

        private void EvaluateAvalonAiOverhaulOverlap()
        {
            BaseUnityPlugin plugin;
            if (!TryGetEnabledPlugin(AvalonAiOverhaulPluginGuid, out plugin)
                || !ReadExternalBool(plugin, "General", "Enabled", true))
            {
                return;
            }

            bool sightOverlap = ExternalFloatIsNonNeutral(
                plugin,
                "Vision",
                "NpcVisionDistanceMultiplier",
                1.0f);
            bool hearingOverlap = ReadExternalBool(
                    plugin,
                    "Movement Awareness",
                    "EnableStandingFootstepAwareness",
                    true)
                && (ExternalFloatIsNonNeutral(
                        plugin,
                        "Movement Awareness",
                        "OpenWorldFootstepRangeMultiplier",
                        1.0f)
                    || ExternalFloatIsNonNeutral(
                        plugin,
                        "Movement Awareness",
                        "InteriorFootstepRangeMultiplier",
                        1.0f));
            string combatLeashMode = ReadExternalString(
                plugin,
                "Return Distance",
                "CombatLeashMode",
                "Vanilla");
            bool persistenceOverlap = string.Equals(
                    combatLeashMode,
                    "FixedDistance",
                    StringComparison.OrdinalIgnoreCase)
                || (string.Equals(
                        combatLeashMode,
                        "ScalePerNpc",
                        StringComparison.OrdinalIgnoreCase)
                    && ExternalFloatIsNonNeutral(
                        plugin,
                        "Return Distance",
                        "CombatLeashScale",
                        1.0f));

            List<string> conflicts = new List<string>();
            AddConflictIf(conflicts, EnemySightRangeModifierIsEffective() && sightOverlap, "ModifyEnemySightRange");
            AddConflictIf(conflicts, EnemyHearingRangeModifierIsEffective() && hearingOverlap, "ModifyEnemyHearingRange");
            AddConflictIf(conflicts, EnemyAggroPersistenceModifierIsEffective() && persistenceOverlap, "ModifyEnemyAggroPersistence");
            ReportCompatibilityOverlap("Avalon AI Overhaul", conflicts);
        }

        private void EvaluateCustomDifficultyOverlap()
        {
            BaseUnityPlugin plugin;
            if (!TryGetEnabledPlugin(CustomDifficultyPluginGuid, out plugin))
            {
                return;
            }

            bool outgoingOverlap = ExternalFloatIsNonNeutral(
                plugin,
                "DamageDealtMultipliers",
                "PlayerDamageDealtMultiplier",
                1.0f);
            List<string> conflicts = new List<string>();
            AddConflictIf(
                conflicts,
                OutgoingDamageModifierIsEffective()
                    && outgoingOverlap,
                "ModifyPlayerDamageDealt");
            AddConflictIf(
                conflicts,
                TenacityEnabled() && outgoingOverlap,
                "TenacityEnabled");
            AddConflictIf(
                conflicts,
                PlayerPressureModifierIsEffective(_modifyPlayerDamageTaken)
                    && ExternalFloatIsNonNeutral(plugin, "DamageTakenMultipliers", "PlayerDamageTakenMultiplier", 1.0f),
                "ModifyPlayerDamageTaken");
            AddConflictIf(
                conflicts,
                PresetModifierIsEffective(_modifyStaminaUsage)
                    && ExternalFloatIsNonNeutral(plugin, "DifficultyMultipliers", "StaminaUsageMultiplier", 1.0f),
                "ModifyStaminaUsage");
            AddConflictIf(
                conflicts,
                PresetModifierIsEffective(_modifyManaUsage)
                    && ExternalFloatIsNonNeutral(plugin, "DifficultyMultipliers", "ManaUsageMultiplier", 1.0f),
                "ModifyManaUsage");
            AddConflictIf(
                conflicts,
                AttackSlotsModifierIsEffective()
                    && ExternalIntIsNonZero(plugin, "DifficultySettings", "AdditionalEnemyAttackingCount"),
                "ModifyEnemyAttackSlots");
            AddConflictIf(
                conflicts,
                ExperienceModifierIsEffective(_modifyKillExperience, _killExperienceMultiplier)
                    && ExternalFloatIsNonNeutral(plugin, "ExpMultipliers", "KillExpMultiplier", 1.0f),
                "ModifyKillExperience");
            AddConflictIf(
                conflicts,
                ExperienceModifierIsEffective(_modifyQuestExperience, _questExperienceMultiplier)
                    && ExternalFloatIsNonNeutral(plugin, "ExpMultipliers", "QuestExpMultiplier", 1.0f),
                "ModifyQuestExperience");
            AddConflictIf(
                conflicts,
                ExperienceModifierIsEffective(_modifyProficiencyExperience, _proficiencyExperienceMultiplier)
                    && CustomDifficultyChangesProficiencyExperience(plugin),
                "ModifyProficiencyExperience");
            ReportCompatibilityOverlap("Custom Difficulty", conflicts);
        }

        private void EvaluateFlatArrowsOverlap()
        {
            BaseUnityPlugin plugin;
            if (!TryGetEnabledPlugin(FlatArrowsPluginGuid, out plugin)
                || !ReadExternalBool(plugin, "General", "EnableFlatArrows", true)
                || !ReadExternalBool(plugin, "AMOD", "EnableArrowModifications", true))
            {
                return;
            }

            List<string> conflicts = new List<string>();
            AddConflictIf(
                conflicts,
                DifficultyModifierIsEnabled(_modifyPlayerArrowVelocity),
                "ModifyPlayerArrowVelocity");
            AddConflictIf(
                conflicts,
                PlayerArrowDropModifierIsEffective(),
                "ModifyPlayerArrowDrop");
            ReportCompatibilityOverlap("Flat Arrows", conflicts);
        }

        private void EvaluateHarderLifeOverlap()
        {
            BaseUnityPlugin plugin;
            if (!TryGetEnabledPlugin(HarderLifePluginGuid, out plugin)
                || !ReadExternalBool(plugin, "0. Master Switch", "Enabled", true))
            {
                return;
            }

            bool combatScalingEnabled = ReadExternalBool(
                plugin,
                "2. Combat Scaling",
                "CombatScalingEnabled",
                true);
            bool staminaPenaltyEnabled = ReadExternalBool(
                plugin,
                "3. Stamina",
                "StaminaPenaltyEnabled",
                true);
            bool parryEnabled = ReadExternalBool(plugin, "1. Parry", "ParryEnabled", true);
            bool aggroRangeEnabled = ReadExternalBool(plugin, "4. Aggro", "AggroRangeEnabled", true);
            bool potionNerfEnabled = ReadExternalBool(plugin, "5. Potions", "PotionNerfEnabled", true);
            bool enemyPerceptionEnabled = ReadExternalBool(
                plugin,
                "7. Enemy Perception",
                "EnemyPerceptionEnabled",
                true);

            bool outgoingOverlap = combatScalingEnabled
                && (ExternalFloatIsNonNeutral(plugin, "2. Combat Scaling", "OutgoingDamageMultiplier", 1.0f)
                    || ExternalFloatIsNonNeutral(plugin, "2. Combat Scaling", "OutgoingMagicDamageMultiplier", 1.0f));
            bool incomingOverlap = combatScalingEnabled
                && ExternalFloatIsNonNeutral(plugin, "2. Combat Scaling", "IncomingDamageMultiplier", 1.0f);
            bool staminaOverlap = (combatScalingEnabled
                    && ExternalFloatIsNonNeutral(plugin, "2. Combat Scaling", "StaminaUsageMultiplier", 1.0f))
                || (staminaPenaltyEnabled
                    && (ExternalFloatIsNonNeutral(plugin, "3. Stamina", "BlockStaminaCostMultiplier", 1.0f)
                        || ExternalFloatIsNonNeutral(plugin, "3. Stamina", "DashStaminaCostMultiplier", 1.0f)))
                || (parryEnabled
                    && ExternalFloatIsNonNeutral(plugin, "1. Parry", "ParryStaminaCostMultiplier", 1.0f));
            bool manaOverlap = combatScalingEnabled
                && ExternalFloatIsNonNeutral(plugin, "2. Combat Scaling", "ManaUsageMultiplier", 1.0f);
            bool sightOverlap = aggroRangeEnabled
                && ExternalFloatIsNonNeutral(plugin, "4. Aggro", "AggroRangeMultiplier", 1.0f);
            bool hearingOverlap = enemyPerceptionEnabled
                && ExternalFloatIsNonNeutral(plugin, "7. Enemy Perception", "HearingRangeMultiplier", 1.0f);
            bool persistenceOverlap = enemyPerceptionEnabled
                && ExternalFloatIsNonNeutral(plugin, "7. Enemy Perception", "AggroPersistenceMultiplier", 1.0f);
            bool consumableOverlap = potionNerfEnabled
                && (ExternalFloatIsNonNeutral(plugin, "5. Potions", "PotionEffectivenessMultiplier", 1.0f)
                    || ExternalFloatIsNonNeutral(plugin, "5. Potions", "ConsumableEffectivenessMultiplier", 1.0f));

            List<string> conflicts = new List<string>();
            AddConflictIf(conflicts, OutgoingDamageModifierIsEffective() && outgoingOverlap, "ModifyPlayerDamageDealt");
            AddConflictIf(conflicts, TenacityEnabled() && outgoingOverlap, "TenacityEnabled");
            AddConflictIf(conflicts, PlayerPressureModifierIsEffective(_modifyPlayerDamageTaken) && incomingOverlap, "ModifyPlayerDamageTaken");
            AddConflictIf(conflicts, PresetModifierIsEffective(_modifyStaminaUsage) && staminaOverlap, "ModifyStaminaUsage");
            AddConflictIf(conflicts, PresetModifierIsEffective(_modifyManaUsage) && manaOverlap, "ModifyManaUsage");
            AddConflictIf(conflicts, EnemySightRangeModifierIsEffective() && sightOverlap, "ModifyEnemySightRange");
            AddConflictIf(conflicts, EnemyHearingRangeModifierIsEffective() && hearingOverlap, "ModifyEnemyHearingRange");
            AddConflictIf(conflicts, EnemyAggroPersistenceModifierIsEffective() && persistenceOverlap, "ModifyEnemyAggroPersistence");
            AddConflictIf(conflicts, FoodRecoveryModifierIsEffective() && consumableOverlap, "ModifyFoodRecovery");
            ReportCompatibilityOverlap("HarderLife", conflicts);
        }

        private void EvaluateTaintedCombatOverlap()
        {
            BaseUnityPlugin plugin;
            if (!TryGetEnabledPlugin(TaintedCombatPluginGuid, out plugin)
                || !ReadExternalBool(plugin, "General", "Enabled", true))
            {
                return;
            }

            string preset = ReadExternalString(plugin, "General", "Preset", "Unknown");
            bool custom = string.Equals(preset, "Custom", StringComparison.OrdinalIgnoreCase);
            bool momentum = ReadExternalBool(plugin, "Combat Momentum", "Enabled", true);
            bool foodCooldownOverlap = ReadExternalBool(
                plugin,
                "Consumable Rules",
                "AffectFoodAndDishes",
                false);
            bool staminaOverlap;
            bool slotOverlap;
            bool recoveryOverlap;
            bool poiseOverlap;
            bool armorOverlap;
            bool parryWindowOverlap;

            if (custom)
            {
                bool momentumOverlap = momentum
                    && ExternalFloatIsNonNeutral(plugin, "Combat Momentum", "MaxPressureMultiplier", 1.0f);
                staminaOverlap = momentumOverlap
                    || ExternalFloatIsNonNeutral(plugin, "Custom", "ActionStaminaCostMultiplier", 1.0f)
                    || ExternalSectionContainsNonNeutralFloat(plugin, "Custom Action Split", false)
                    || ExternalFloatIsNonNeutral(plugin, "Custom Guard", "ParryStaminaCostMultiplier", 1.0f)
                    || ExternalFloatIsNonNeutral(plugin, "Custom Guard", "BlockStaminaDamageMultiplier", 1.0f)
                    || ExternalFloatIsNonNeutral(plugin, "Custom Guard", "HoldBlockCostMultiplier", 1.0f)
                    || ExternalFloatIsNonZero(plugin, "Custom Guard", "BlockEnterStaminaCost");
                slotOverlap = ExternalFloatIsNonNeutral(plugin, "Custom", "EnemyAttackSlotsMultiplier", 1.0f)
                    || momentumOverlap;
                recoveryOverlap = momentumOverlap
                    || ExternalFloatIsNonNeutral(plugin, "Custom", "EnemyAttackRecoveryMultiplier", 1.0f);
                parryWindowOverlap = ExternalFloatIsNonZero(
                    plugin,
                    "Custom Guard",
                    "ParryWindowBonus");
                armorOverlap = ExternalFloatIsNonNeutral(plugin, "Custom Armor", "ArmorPenaltyMultiplier", 1.0f);
                poiseOverlap = ExternalFloatIsNonNeutral(plugin, "Custom Poise", "PlayerPoiseDamageMultiplier", 1.0f)
                    || ExternalFloatIsNonNeutral(plugin, "Custom Poise", "HeavyAttackPoiseMultiplier", 1.0f)
                    || ExternalFloatIsNonNeutral(plugin, "Custom Poise", "PommelPoiseMultiplier", 1.0f)
                    || ExternalFloatIsNonNeutral(plugin, "Custom Poise", "ProjectilePoiseMultiplier", 1.0f)
                    || ExternalFloatIsNonNeutral(plugin, "Custom Poise", "MagicPoiseMultiplier", 1.0f)
                    || ExternalPositiveFloatIsNonNeutral(plugin, "Custom Poise", "DamageOverTimePoiseMultiplier");
            }
            else
            {
                staminaOverlap = true;
                recoveryOverlap = true;
                poiseOverlap = true;
                slotOverlap = !string.Equals(preset, "VanillaPlus", StringComparison.OrdinalIgnoreCase) || momentum;
                armorOverlap = !string.Equals(preset, "VanillaPlus", StringComparison.OrdinalIgnoreCase);
                parryWindowOverlap = !string.Equals(
                    preset,
                    "VanillaPlus",
                    StringComparison.OrdinalIgnoreCase);
            }

            List<string> conflicts = new List<string>();
            AddConflictIf(conflicts, PresetModifierIsEffective(_modifyStaminaUsage) && staminaOverlap, "ModifyStaminaUsage");
            AddConflictIf(conflicts, ParryWindowBonusModifierIsEffective() && parryWindowOverlap, "ModifyParryWindowBonus");
            AddConflictIf(conflicts, AttackSlotsModifierIsEffective() && slotOverlap, "ModifyEnemyAttackSlots");
            AddConflictIf(conflicts, PresetModifierIsEffective(_modifyEnemyAttackRecovery) && recoveryOverlap, "ModifyEnemyAttackRecovery");
            AddConflictIf(conflicts, PresetModifierIsEffective(_modifyPlayerPoiseDamageDealt) && poiseOverlap, "ModifyPlayerPoiseDamageDealt");
            AddConflictIf(conflicts, MaterialImpactRulesEnabled() && poiseOverlap, "MaterialImpactRulesEnabled");
            AddConflictIf(conflicts, TenacityEnabled() && poiseOverlap, "TenacityEnabled");
            AddConflictIf(conflicts, PresetModifierIsEffective(_modifyArmorWeightPenalties) && armorOverlap, "ModifyArmorWeightPenalties");
            AddConflictIf(
                conflicts,
                FoodRecoveryModifierIsEffective() && foodCooldownOverlap,
                "ModifyFoodRecovery");
            AddConflictIf(
                conflicts,
                FoodCombatRestrictionIsEffective() && foodCooldownOverlap,
                "PreventFoodUseInCombat");
            ReportCompatibilityOverlap("Tainted Combat", conflicts);
        }

        private void EvaluateTaintedInstinctsOverlap()
        {
            BaseUnityPlugin plugin;
            if (!TryGetEnabledPlugin(TaintedInstinctsPluginGuid, out plugin))
            {
                return;
            }

            bool wolfEnabled = ReadExternalBool(plugin, "WolfTuning", "Enabled", true);
            bool undeadEnabled = ReadExternalBool(plugin, "UndeadTuning", "Enabled", true);
            bool outlawEnabled = ReadExternalBool(plugin, "OutlawTuning", "Enabled", true);
            bool bearEnabled = ReadExternalBool(plugin, "BearTuning", "Enabled", true);
            bool drownerEnabled = ReadExternalBool(plugin, "DrownerTuning", "Enabled", true);
            bool grindylowEnabled = ReadExternalBool(plugin, "GrindylowTuning", "Enabled", true);
            bool corpseEaterEnabled = ReadExternalBool(plugin, "CorpseEaterTuning", "Enabled", true);

            bool sightOverlap = (wolfEnabled && ExternalFloatIsNonNeutral(plugin, "WolfTuning", "DetectionRangeMultiplier", 1.0f))
                || (undeadEnabled && ExternalFloatIsNonNeutral(plugin, "UndeadTuning", "DetectionRangeMultiplier", 1.0f))
                || (outlawEnabled && (
                    ExternalFloatIsNonNeutral(plugin, "OutlawTuning", "OneHandedDetectionRangeMultiplier", 1.0f)
                    || ExternalFloatIsNonNeutral(plugin, "OutlawTuning", "TwoHandedDetectionRangeMultiplier", 1.0f)
                    || ExternalFloatIsNonNeutral(plugin, "OutlawTuning", "ArcherDetectionRangeMultiplier", 1.0f)))
                || (bearEnabled && ExternalFloatIsNonNeutral(plugin, "BearTuning", "DetectionRangeMultiplier", 1.0f))
                || (drownerEnabled && ExternalFloatIsNonNeutral(plugin, "DrownerTuning", "DetectionRangeMultiplier", 1.0f))
                || (grindylowEnabled && ExternalFloatIsNonNeutral(plugin, "GrindylowTuning", "DetectionRangeMultiplier", 1.0f))
                || (corpseEaterEnabled && ExternalFloatIsNonNeutral(plugin, "CorpseEaterTuning", "DetectionRangeMultiplier", 1.0f));

            bool damageOverlap = (wolfEnabled && ExternalFloatIsNonNeutral(plugin, "WolfTuning", "MeleeDamageMultiplier", 1.0f))
                || (undeadEnabled && ExternalFloatIsNonNeutral(plugin, "UndeadTuning", "MeleeDamageMultiplier", 1.0f))
                || (outlawEnabled && (
                    ExternalFloatIsNonNeutral(plugin, "OutlawTuning", "OneHandedMeleeDamageMultiplier", 1.0f)
                    || ExternalFloatIsNonNeutral(plugin, "OutlawTuning", "TwoHandedMeleeDamageMultiplier", 1.0f)
                    || ExternalFloatIsNonNeutral(plugin, "OutlawTuning", "ArcherRangedDamageMultiplier", 1.0f)))
                || (bearEnabled && ExternalFloatIsNonNeutral(plugin, "BearTuning", "MeleeDamageMultiplier", 1.0f))
                || (drownerEnabled && ExternalFloatIsNonNeutral(plugin, "DrownerTuning", "MeleeDamageMultiplier", 1.0f))
                || (grindylowEnabled && ExternalFloatIsNonNeutral(plugin, "GrindylowTuning", "MeleeDamageMultiplier", 1.0f))
                || (corpseEaterEnabled && ExternalFloatIsNonNeutral(plugin, "CorpseEaterTuning", "MeleeDamageMultiplier", 1.0f));

            bool slotOverlap = (undeadEnabled && ReadExternalBool(plugin, "UndeadTuning", "IgnoreMeleeCombatSlots", true))
                || (outlawEnabled && (
                    ReadExternalBool(plugin, "OutlawTuning", "IgnoreOneHandedMeleeCombatSlots", true)
                    || ReadExternalBool(plugin, "OutlawTuning", "IgnoreTwoHandedMeleeCombatSlots", true)))
                || (drownerEnabled && ReadExternalBool(plugin, "DrownerTuning", "IgnoreMeleeCombatSlots", true))
                || (grindylowEnabled && ReadExternalBool(plugin, "GrindylowTuning", "IgnoreMeleeCombatSlots", true))
                || (corpseEaterEnabled && ReadExternalBool(plugin, "CorpseEaterTuning", "IgnoreMeleeCombatSlots", true));

            bool recoveryOverlap = (wolfEnabled
                    && ExternalFloatIsNonNeutral(plugin, "WolfTuning", "AttackCooldownSeconds", 2.0f))
                || (outlawEnabled && (
                    ExternalFloatIsNonNeutral(plugin, "OutlawTuning", "OneHandedApproachAttackCooldownSeconds", 9.0f)
                    || ExternalFloatIsNonNeutral(plugin, "OutlawTuning", "TwoHandedApproachAttackCooldownSeconds", 10.0f)))
                || (bearEnabled
                    && ExternalFloatIsNonNeutral(plugin, "BearTuning", "TimedPredatorAttackCooldownSeconds", 5.0f))
                || (drownerEnabled
                    && ExternalFloatIsNonNeutral(plugin, "DrownerTuning", "ApproachAttackCooldownSeconds", 12.0f))
                || (grindylowEnabled
                    && ExternalFloatIsNonNeutral(plugin, "GrindylowTuning", "ApproachAttackCooldownSeconds", 5.0f))
                || (corpseEaterEnabled
                    && ExternalFloatIsNonNeutral(plugin, "CorpseEaterTuning", "ApproachAttackCooldownSeconds", 15.0f));
            bool pursuitOverlap = wolfEnabled
                && ExternalFloatIsNonZero(plugin, "WolfTuning", "PursuitMemoryExtraSeconds");

            List<string> conflicts = new List<string>();
            AddConflictIf(conflicts, EnemySightRangeModifierIsEffective() && sightOverlap, "ModifyEnemySightRange");
            AddConflictIf(conflicts, PlayerPressureModifierIsEffective(_modifyPlayerDamageTaken) && damageOverlap, "ModifyPlayerDamageTaken");
            AddConflictIf(conflicts, AttackSlotsModifierIsEffective() && slotOverlap, "ModifyEnemyAttackSlots");
            AddConflictIf(conflicts, PresetModifierIsEffective(_modifyEnemyAttackRecovery) && recoveryOverlap, "ModifyEnemyAttackRecovery");
            AddConflictIf(conflicts, EnemyAggroPersistenceModifierIsEffective() && pursuitOverlap, "ModifyEnemyAggroPersistence");
            ReportCompatibilityOverlap("Tainted Instincts", conflicts);
        }

        private bool TryGetEnabledPlugin(string pluginGuid, out BaseUnityPlugin plugin)
        {
            plugin = null;
            if (!Chainloader.PluginInfos.ContainsKey(pluginGuid))
            {
                return false;
            }

            plugin = Chainloader.PluginInfos[pluginGuid].Instance;
            return plugin != null && plugin.enabled;
        }

        private bool OutgoingDamageModifierIsEffective()
        {
            if (!DifficultyModifierIsEnabled(_modifyPlayerDamageDealt))
            {
                return false;
            }

            float multiplier = PresetPlayerPressureReductionMultiplier();
            return !ApproximatelyNeutral(multiplier);
        }

        private bool PresetModifierIsEffective(ConfigEntry<bool> setting)
        {
            return DifficultyModifierIsEnabled(setting) && PresetPenaltyAmount() > NeutralTolerance;
        }

        private bool PlayerPressureModifierIsEffective(ConfigEntry<bool> setting)
        {
            return DifficultyModifierIsEnabled(setting) && PresetPlayerPressureAmount() > NeutralTolerance;
        }

        private bool PlayerArrowDropModifierIsEffective()
        {
            return DifficultyModifierIsEnabled(_modifyPlayerArrowDrop)
                && _playerArrowGravityMultiplier != null
                && _playerArrowGravityMultiplier.Value < 1.0f - NeutralTolerance;
        }

        private bool ParryWindowBonusModifierIsEffective()
        {
            return DifficultyModifierIsEnabled(_modifyParryWindowBonus)
                && _positiveParryWindowBonusMultiplier != null
                && _positiveParryWindowBonusMultiplier.Value < 1.0f - NeutralTolerance;
        }

        private bool EnemySightRangeModifierIsEffective()
        {
            return DifficultyModifierIsEnabled(_modifyEnemySightRange)
                && !ApproximatelyNeutral(PresetEnemySightRangeMultiplier());
        }

        private bool EnemyHearingRangeModifierIsEffective()
        {
            return DifficultyModifierIsEnabled(_modifyEnemyHearingRange)
                && !ApproximatelyNeutral(PresetEnemyHearingRangeMultiplier());
        }

        private bool EnemyAggroPersistenceModifierIsEffective()
        {
            return DifficultyModifierIsEnabled(_modifyEnemyAggroPersistence)
                && !ApproximatelyNeutral(PresetEnemyAggroPersistenceMultiplier());
        }

        private bool PotionOverdrinkingModifierIsEnabled()
        {
            return DifficultyModifierIsEnabled(_modifyPotionOverdrinking);
        }

        private bool FoodRecoveryModifierIsEffective()
        {
            return DifficultyModifierIsEnabled(_modifyFoodRecovery)
                && (!ApproximatelyNeutral(PresetFoodHealthRateMultiplier())
                    || !ApproximatelyNeutral(PresetFoodHealthDurationMultiplier())
                    || PresetFoodStaminaRate() > NeutralTolerance);
        }

        private bool FoodCombatRestrictionIsEffective()
        {
            return DifficultyModifierIsEnabled(_preventFoodUseInCombat);
        }

        private bool AttackSlotsModifierIsEffective()
        {
            return DifficultyModifierIsEnabled(_modifyEnemyAttackSlots) && ConfiguredAttackSlotBonus() > 0;
        }

        private static void AddConflictIf(List<string> conflicts, bool condition, string settingName)
        {
            if (condition)
            {
                conflicts.Add(settingName);
            }
        }

        private void ReportCompatibilityOverlap(string pluginName, List<string> conflicts)
        {
            if (conflicts == null || conflicts.Count == 0)
            {
                return;
            }

            string settingList = string.Join(", ", conflicts.ToArray());
            string signature = pluginName + "|" + settingList;
            if (_loggedOverlapSignatures.Add(signature))
            {
                Log.LogWarning(
                    "Compatibility overlap with "
                    + pluginName
                    + ". Active Steel and Bone settings: "
                    + settingList
                    + ". Disable one side of each overlap to prevent conflicting behavior.");
            }

            if (_notifiedOverlapSignatures.Contains(signature))
            {
                return;
            }

            string eventId;
            string message;
            if (string.Equals(pluginName, "Avalon AI Overhaul", StringComparison.Ordinal))
            {
                eventId = "compatibility-avalon-ai-overhaul";
                message = "Overlapping enemy perception or pursuit modifiers are active with Avalon AI Overhaul. See the BepInEx log for the settings to disable.";
            }
            else if (string.Equals(pluginName, "Tainted Combat", StringComparison.Ordinal))
            {
                eventId = "compatibility-tainted-combat";
                message = "Overlapping combat or food-use modifiers are active with Tainted Combat. See the BepInEx log for details.";
            }
            else if (string.Equals(pluginName, "Flat Arrows", StringComparison.Ordinal))
            {
                eventId = "compatibility-flat-arrows";
                message = "Overlapping player-arrow modifiers are active with Flat Arrows. See the BepInEx log for the settings to disable.";
            }
            else if (string.Equals(pluginName, "HarderLife", StringComparison.Ordinal))
            {
                eventId = "compatibility-harder-life";
                message = "Overlapping difficulty modifiers are active with HarderLife. See the BepInEx log for the settings to disable.";
            }
            else if (string.Equals(pluginName, "Tainted Instincts", StringComparison.Ordinal))
            {
                eventId = "compatibility-tainted-instincts";
                message = "Overlapping enemy modifiers are active with Tainted Instincts. See the BepInEx log for the settings to disable.";
            }
            else
            {
                eventId = "compatibility-custom-difficulty";
                message = "Overlapping modifiers are active with Custom Difficulty. See the BepInEx log for the settings to disable.";
            }
            if (Grailwright.Shared.GrailFloatingTextLoadErrorNotifier.TryShowCompatibilityWarning(
                PluginGuid,
                eventId,
                message))
            {
                _notifiedOverlapSignatures.Add(signature);
            }
        }

        private static ConfigEntryBase FindExternalConfigEntry(BaseUnityPlugin plugin, string section, string key)
        {
            if (plugin == null || plugin.Config == null)
            {
                return null;
            }

            ConfigDefinition definition = new ConfigDefinition(section, key);
            return plugin.Config.ContainsKey(definition) ? plugin.Config[definition] : null;
        }

        private static bool ReadExternalBool(BaseUnityPlugin plugin, string section, string key, bool fallback)
        {
            ConfigEntryBase entry = FindExternalConfigEntry(plugin, section, key);
            if (entry == null || entry.BoxedValue == null)
            {
                return fallback;
            }

            try
            {
                return Convert.ToBoolean(entry.BoxedValue, CultureInfo.InvariantCulture);
            }
            catch
            {
                return fallback;
            }
        }

        private static string ReadExternalString(BaseUnityPlugin plugin, string section, string key, string fallback)
        {
            ConfigEntryBase entry = FindExternalConfigEntry(plugin, section, key);
            return entry == null || entry.BoxedValue == null
                ? fallback
                : Convert.ToString(entry.BoxedValue, CultureInfo.InvariantCulture);
        }

        private static float ReadExternalFloat(BaseUnityPlugin plugin, string section, string key, float fallback)
        {
            ConfigEntryBase entry = FindExternalConfigEntry(plugin, section, key);
            if (entry == null || entry.BoxedValue == null)
            {
                return fallback;
            }

            try
            {
                return Convert.ToSingle(entry.BoxedValue, CultureInfo.InvariantCulture);
            }
            catch
            {
                return fallback;
            }
        }

        private static bool ExternalFloatIsNonNeutral(
            BaseUnityPlugin plugin,
            string section,
            string key,
            float fallback)
        {
            return !ApproximatelyNeutral(ReadExternalFloat(plugin, section, key, fallback));
        }

        private static bool ExternalPositiveFloatIsNonNeutral(
            BaseUnityPlugin plugin,
            string section,
            string key)
        {
            float value = ReadExternalFloat(plugin, section, key, 0.0f);
            return value > NeutralTolerance && !ApproximatelyNeutral(value);
        }

        private static bool ExternalIntIsNonZero(BaseUnityPlugin plugin, string section, string key)
        {
            ConfigEntryBase entry = FindExternalConfigEntry(plugin, section, key);
            if (entry == null || entry.BoxedValue == null)
            {
                return false;
            }

            try
            {
                return Convert.ToInt32(entry.BoxedValue, CultureInfo.InvariantCulture) != 0;
            }
            catch
            {
                return false;
            }
        }

        private static bool ExternalFloatIsNonZero(BaseUnityPlugin plugin, string section, string key)
        {
            return Math.Abs(ReadExternalFloat(plugin, section, key, 0.0f)) > NeutralTolerance;
        }

        private static bool ExternalSectionContainsNonNeutralFloat(
            BaseUnityPlugin plugin,
            string section,
            bool zeroIsNeutral)
        {
            foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> pair in plugin.Config)
            {
                if (!string.Equals(pair.Key.Section, section, StringComparison.Ordinal)
                    || pair.Value == null
                    || pair.Value.BoxedValue == null)
                {
                    continue;
                }

                try
                {
                    float value = Convert.ToSingle(pair.Value.BoxedValue, CultureInfo.InvariantCulture);
                    if ((zeroIsNeutral && Math.Abs(value) <= NeutralTolerance)
                        || ApproximatelyNeutral(value))
                    {
                        continue;
                    }
                    return true;
                }
                catch
                {
                }
            }

            return false;
        }

        private static bool CustomDifficultyChangesProficiencyExperience(BaseUnityPlugin plugin)
        {
            return ExternalFloatIsNonNeutral(plugin, "ExpMultipliers", "ProficiencyExpMultiplier", 1.0f)
                || ExternalSectionContainsNonNeutralFloat(plugin, "ProficiencyExpMultipliers", false);
        }

        private static class PlayerArrowVelocityPatch
        {
            public static void Prefix(ref Vector3 arrowVelocity)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null)
                {
                    plugin.ApplyPlayerArrowVelocity(ref arrowVelocity);
                }
            }
        }

        private static class PlayerArrowGravityPatch
        {
            public static void Postfix(DamageDealingProjectile __instance, float deltaTime)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null)
                {
                    plugin.ApplyPlayerArrowGravity(__instance, deltaTime);
                }
            }
        }

        private static class HostileArrowBallisticsPatch
        {
            [ThreadStatic]
            private static float _velocityMultiplier;

            public static void Prefix(
                ref CombatBehaviourUtils.FireProjectileParams fireParams,
                VGUtils.ShootParams shootParams)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null)
                {
                    _velocityMultiplier = 1.0f;
                    return;
                }

                plugin.ApplyHostileArcherAimScatter(ref fireParams, shootParams);
                _velocityMultiplier = plugin.HostileArrowVelocityMultiplier(shootParams);
            }

            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                List<CodeInstruction> patched = new List<CodeInstruction>();
                MethodInfo clamp = AccessTools.Method(
                    typeof(Mathf),
                    nameof(Mathf.Clamp),
                    new[] { typeof(float), typeof(float), typeof(float) });
                MethodInfo scale = AccessTools.Method(typeof(HostileArrowBallisticsPatch), nameof(ScaleBallisticVelocity));
                int matches = 0;

                foreach (CodeInstruction instruction in instructions)
                {
                    patched.Add(instruction);
                    if (instruction.opcode == OpCodes.Call && Equals(instruction.operand, clamp))
                    {
                        patched.Add(new CodeInstruction(OpCodes.Call, scale));
                        matches++;
                    }
                }

                if (matches != 1)
                {
                    throw new InvalidOperationException(
                        "Expected one ballistic velocity clamp in CombatBehaviourUtils.FireProjectile, found " + matches + ".");
                }

                return patched;
            }

            public static float ScaleBallisticVelocity(float velocity)
            {
                float multiplier = _velocityMultiplier <= 0.0f ? 1.0f : _velocityMultiplier;
                if (ApproximatelyNeutral(multiplier))
                {
                    return velocity;
                }

                float scaled = velocity * multiplier;
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null)
                {
                    plugin.LogDifficultyDiagnostic("HostileArrowVelocity", velocity, scaled, multiplier);
                }
                return scaled;
            }

            public static Exception Finalizer(Exception __exception)
            {
                _velocityMultiplier = 1.0f;
                return __exception;
            }
        }

        private static class CombatManaRegenerationPatch
        {
            public static void Postfix(Hero __instance, ref float __result)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null)
                {
                    plugin.ApplyCombatManaRegeneration(__instance, ref __result);
                }
            }
        }

        private static class PredictedCombatManaRegenerationPatch
        {
            public static void Postfix(Hero __instance, ref float __result)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null)
                {
                    plugin.ApplyCombatManaRegeneration(__instance, ref __result);
                }
            }
        }

        private static class PositiveParryWindowBonusPatch
        {
            public static void Prefix(Hero hero, ref IDuration duration)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null)
                {
                    plugin.ApplyPositiveParryWindowBonus(hero, ref duration);
                }
            }
        }

        private static class ParryTalentDescriptionPatch
        {
            public static void Prefix(
                ref TalentTemplate.Level __instance,
                Talent talent,
                ref ParryTalentDescriptionPatchState __state)
            {
                SteelAndBonePlugin plugin = Instance;
                __state = plugin == null
                    ? null
                    : plugin.ApplyParryTalentDescriptionValue(__instance, talent);
            }

            public static void Postfix(ParryTalentDescriptionPatchState __state)
            {
                RestoreParryTalentDescriptionValue(__state);
            }

            public static Exception Finalizer(
                Exception __exception,
                ParryTalentDescriptionPatchState __state)
            {
                RestoreParryTalentDescriptionValue(__state);
                return __exception;
            }
        }

        private static class DashStaminaCostPatch
        {
            public static void Postfix(ref float __result)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null)
                {
                    plugin.ApplyDashStaminaCostMultiplier(ref __result);
                }
            }
        }

        private static class EnemyHearingRangePatch
        {
            public static void Prefix(ref float __0)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null)
                {
                    plugin.ApplyEnemyHearingRange(ref __0);
                }
            }
        }

        private static class EnemyAggroPersistencePatch
        {
            public static void Postfix(NpcAI __0, ref float __result)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null)
                {
                    plugin.ApplyEnemyAggroPersistence(__0, ref __result);
                }
            }
        }

        private static class FoodCombatUsePatch
        {
            public static bool Prefix(Item __instance)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null)
                {
                    return true;
                }

                try
                {
                    return plugin.ShouldAllowFoodUse(__instance);
                }
                catch (Exception ex)
                {
                    plugin.Warn("Could not evaluate the food combat-use restriction: "
                        + ex.GetBaseException().Message);
                    return true;
                }
            }
        }

        private static class ConsumableRecoveryPatch
        {
            public static void Prefix(
                ItemSkillsInvoker __instance,
                ItemActionType __0,
                ref ConsumableRecoveryPatchState __state)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null)
                {
                    return;
                }

                try
                {
                    plugin.CaptureConsumableRecovery(__instance, __0, ref __state);
                }
                catch (Exception ex)
                {
                    RestoreFoodSkillOverrides(__state == null ? null : __state.Food);
                    plugin.FinishConsumableRecovery(__state);
                    __state = null;
                    plugin.Warn("Could not capture consumable recovery: " + ex.GetBaseException().Message);
                }
            }

            public static void Postfix(ConsumableRecoveryPatchState __state)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || __state == null)
                {
                    return;
                }

                try
                {
                    plugin.ApplyConsumableRecovery(__state);
                }
                catch (Exception ex)
                {
                    plugin.Warn("Could not apply consumable recovery: " + ex.GetBaseException().Message);
                }
            }

            public static Exception Finalizer(
                Exception __exception,
                ConsumableRecoveryPatchState __state)
            {
                try
                {
                    RestoreFoodSkillOverrides(__state == null ? null : __state.Food);
                    SteelAndBonePlugin plugin = Instance;
                    if (plugin != null)
                    {
                        plugin.FinishConsumableRecovery(__state);
                    }
                }
                catch (Exception ex)
                {
                    SteelAndBonePlugin plugin = Instance;
                    if (plugin != null)
                    {
                        plugin.Warn("Could not restore temporary food skill values: " + ex.GetBaseException().Message);
                    }
                }
                return __exception;
            }
        }

        private static class ItemDescriptionPatch
        {
            public static void Prefix(
                ExistingItemDescriptor __instance,
                ref ItemDescriptionPatchState __state)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || __instance == null)
                {
                    return;
                }

                FoodSkillOverrideState foodState = null;
                ParryItemDescriptionPatchState parryItemState = null;
                try
                {
                    Item item = __instance.ExistingItem;
                    Hero hero = Hero.Current;
                    if (item != null
                        && item.Template != null
                        && hero != null
                        && item.IsEdible
                        && !item.Template.IsPotion)
                    {
                        foodState = plugin.ApplyFoodSkillOverrides(item, hero);
                    }
                    parryItemState = plugin.ApplyParryItemDescriptionValue(item, hero);
                    if (foodState != null || parryItemState != null)
                    {
                        __state = new ItemDescriptionPatchState
                        {
                            Food = foodState,
                            ParryItem = parryItemState
                        };
                    }
                }
                catch (Exception ex)
                {
                    RestoreFoodSkillOverrides(foodState);
                    RestoreParryItemDescriptionValue(parryItemState);
                    __state = null;
                    plugin.Warn("Could not prepare live item tooltip values: " + ex.GetBaseException().Message);
                }
            }

            public static void Postfix(
                ref string __result,
                ItemDescriptionPatchState __state)
            {
                SteelAndBonePlugin plugin = Instance;
                if (__state == null)
                {
                    return;
                }

                try
                {
                    RestoreFoodSkillOverrides(__state.Food);
                    RestoreParryItemDescriptionValue(__state.ParryItem);
                    if (plugin != null && __state.Food != null)
                    {
                        __result = plugin.AppendFoodStaminaDescription(__state.Food, __result);
                    }
                    __result = ReplaceParryItemDescription(__state.ParryItem, __result);
                }
                catch (Exception ex)
                {
                    if (plugin != null)
                    {
                        plugin.Warn("Could not finish live item tooltip values: " + ex.GetBaseException().Message);
                    }
                }
            }

            public static Exception Finalizer(
                Exception __exception,
                ItemDescriptionPatchState __state)
            {
                try
                {
                    RestoreFoodSkillOverrides(__state == null ? null : __state.Food);
                    RestoreParryItemDescriptionValue(__state == null ? null : __state.ParryItem);
                }
                catch (Exception ex)
                {
                    SteelAndBonePlugin plugin = Instance;
                    if (plugin != null)
                    {
                        plugin.Warn("Could not restore temporary item tooltip values: " + ex.GetBaseException().Message);
                    }
                }
                return __exception;
            }
        }

        private static class FoodStatusDescriptionPatch
        {
            public static void Postfix(Status __instance, ref string __result)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || __instance == null)
                {
                    return;
                }

                try
                {
                    __result = plugin.AppendActiveFoodStaminaDescription(
                        __instance,
                        __result);
                    __result = plugin.ReplacePotionPoisoningDescription(
                        __instance,
                        __result);
                }
                catch (Exception ex)
                {
                    plugin.Warn("Could not append food stamina recovery to the active-effect description: " + ex.GetBaseException().Message);
                }
            }
        }

        private static class FoodStaminaRecoveryPatch
        {
            public static void Postfix(VHeroController __instance, float __0)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || __instance == null)
                {
                    return;
                }

                try
                {
                    plugin.RestoreFoodStaminaDirectly(Hero.Current, __0);
                }
                catch (Exception ex)
                {
                    plugin.Warn("Could not apply direct food stamina recovery: " + ex.GetBaseException().Message);
                }
            }
        }

        private static class FoodOverexertionDurationPatch
        {
            public static void Prefix(
                ICharacter __0,
                StaminaRegenBlockType __1,
                ref IDuration __2,
                ref IDuration __3)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null)
                {
                    return;
                }

                try
                {
                    plugin.ApplyFoodOverexertionDuration(
                        __0,
                        __1,
                        ref __2,
                        ref __3);
                }
                catch (Exception ex)
                {
                    plugin.Warn("Could not apply food-supported overexertion duration: "
                        + ex.GetBaseException().Message);
                }
            }
        }

        private static class StaminaVignetteStartPatch
        {
            public static void Postfix(VHeroStaminaUsedUpEffect __instance)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || __instance == null)
                {
                    return;
                }

                try
                {
                    plugin.OnStaminaVignetteStarted(__instance);
                }
                catch (Exception ex)
                {
                    plugin.Warn("Could not apply the configured Stamina Depleted vignette start: "
                        + ex.GetBaseException().Message);
                }
            }
        }

        private static class StaminaVignetteStopPatch
        {
            public static void Prefix(
                VHeroStaminaUsedUpEffect __instance,
                ref float __state)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || __instance == null)
                {
                    return;
                }

                try
                {
                    __state = plugin.CaptureStaminaVignetteAlpha(__instance);
                }
                catch (Exception ex)
                {
                    plugin.Warn("Could not capture the Stamina Depleted vignette opacity: "
                        + ex.GetBaseException().Message);
                }
            }

            public static void Postfix(
                VHeroStaminaUsedUpEffect __instance,
                float __state)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || __instance == null)
                {
                    return;
                }

                try
                {
                    plugin.OnStaminaVignetteStopped(__instance, __state);
                }
                catch (Exception ex)
                {
                    plugin.Warn("Could not apply the configured Stamina Depleted vignette finish: "
                        + ex.GetBaseException().Message);
                }
            }
        }

        private static class PotionPoisoningBuildupPatch
        {
            public static bool Prefix(
                CharacterStatuses __instance,
                ref float __0,
                StatusTemplate __1,
                StatusSourceInfo __2)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null)
                {
                    return true;
                }

                try
                {
                    bool shouldApply = plugin.ShouldApplyNativePotionPoisoningBuildup(
                        __instance,
                        __1,
                        __2);
                    if (shouldApply)
                    {
                        plugin.ApplyTenacityStatusBuildup(__instance, __1, __2, ref __0);
                    }

                    return shouldApply;
                }
                catch (Exception ex)
                {
                    plugin.Warn("Could not adjust Potion Poisoning or Tenacity buildup: " + ex.GetBaseException().Message);
                    return true;
                }
            }
        }

        private static class PersistentAoEBuildupSourcePatch
        {
            public static void Prefix(
                WeakModelRef<ICharacter> ____damageDealer,
                ref ICharacter __state)
            {
                BeginPersistentAoEBuildupSource(____damageDealer, ref __state);
            }

            public static Exception Finalizer(Exception __exception, ICharacter __state)
            {
                RestorePersistentAoEBuildupSource(__state);
                return __exception;
            }
        }

        private static class PotionPoisoningActivationPatch
        {
            public static void Postfix(BuildupStatus __instance)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || __instance == null)
                {
                    return;
                }

                try
                {
                    plugin.ApplyPotionPoisoningPenalty(__instance);
                }
                catch (Exception ex)
                {
                    plugin.Warn("Could not initialize the Potion Poisoning resource drain: " + ex.GetBaseException().Message);
                }
            }
        }

        private static class PotionPoisoningDecayPatch
        {
            public static void Prefix(BuildupStatus __instance, ref float __state)
            {
                __state = __instance == null ? 0.0f : __instance.BuildupProgress;
            }

            public static void Postfix(BuildupStatus __instance, float __state)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || __instance == null)
                {
                    return;
                }

                try
                {
                    plugin.ApplyPotionPoisoningDrain(__instance, __state);
                }
                catch (Exception ex)
                {
                    plugin.Warn("Could not apply the Potion Poisoning resource drain: " + ex.GetBaseException().Message);
                }
            }
        }

        private static class BetterUiConsumableEffectPatch
        {
            public static void Prefix(Item __0, ref FoodSkillOverrideState __state)
            {
                SteelAndBonePlugin plugin = Instance;
                Hero hero = Hero.Current;
                if (plugin == null
                    || __0 == null
                    || __0.Template == null
                    || hero == null
                    || !__0.IsEdible
                    || __0.Template.IsPotion)
                {
                    return;
                }

                try
                {
                    __state = plugin.ApplyFoodSkillOverrides(__0, hero);
                }
                catch (Exception ex)
                {
                    RestoreFoodSkillOverrides(__state);
                    __state = null;
                    plugin.Warn("Could not prepare Better UI food-overlay values: " + ex.GetBaseException().Message);
                }
            }

            public static void Postfix(
                ref ValueTuple<string, Color> __result,
                FoodSkillOverrideState __state)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || __state == null)
                {
                    return;
                }

                try
                {
                    RestoreFoodSkillOverrides(__state);
                    __result = plugin.BuildBetterUiFoodOverlay(__state, __result);
                }
                catch (Exception ex)
                {
                    plugin.Warn("Could not finish Better UI food-overlay values: " + ex.GetBaseException().Message);
                }
            }

            public static Exception Finalizer(
                Exception __exception,
                FoodSkillOverrideState __state)
            {
                try
                {
                    RestoreFoodSkillOverrides(__state);
                }
                catch (Exception ex)
                {
                    SteelAndBonePlugin plugin = Instance;
                    if (plugin != null)
                    {
                        plugin.Warn("Could not restore temporary Better UI food values: " + ex.GetBaseException().Message);
                    }
                }
                return __exception;
            }
        }

        private static class CharacterStatsInitializePatch
        {
            public static void Postfix(CharacterStats stats)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null)
                {
                    try
                    {
                        plugin.ApplyDifficultyStatTweaks(stats == null ? null : stats.ParentModel as Hero);
                    }
                    catch (Exception ex)
                    {
                        plugin.Warn("Could not apply player stat difficulty modifiers after stat initialization: " + ex.GetBaseException().Message);
                    }
                }
            }
        }

        private static class MaxEnemiesAttackingPatch
        {
            public static void Postfix(ref int __result)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null)
                {
                    plugin.ApplyEnemyAttackSlots(ref __result);
                }
            }
        }

        private static class EnemyAttackRecoveryPatch
        {
            public static void Postfix(ref float __result)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null)
                {
                    plugin.ApplyEnemyAttackRecovery(ref __result);
                }
            }
        }

        private static class KillExperiencePatch
        {
            public static void Postfix(ref int __result)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null)
                {
                    plugin.ApplyKillExperience(ref __result);
                }
            }
        }

        private static class QuestExperiencePatch
        {
            public static void Postfix(ref float __result)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null)
                {
                    plugin.ApplyQuestExperience(ref __result);
                }
            }
        }

        private static class ObjectiveExperiencePatch
        {
            public static void Postfix(ref float __result)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null)
                {
                    plugin.ApplyQuestExperience(ref __result);
                }
            }
        }

        private static class ProficiencyExperiencePatch
        {
            public static void Prefix(ref float amountOfXPToAdd)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null)
                {
                    plugin.ApplyProficiencyExperience(ref amountOfXPToAdd);
                }
            }
        }

        private static class PercentExperiencePatch
        {
            public static void Prefix(HeroDevelopment __instance, ChangeReason reason, ref float expPercent)
            {
                SteelAndBonePlugin plugin = Instance;
                Hero hero = Hero.Current;
                if (plugin != null && hero != null && ReferenceEquals(__instance, hero.Development))
                {
                    plugin.ApplyPercentExperience(reason, ref expPercent);
                }
            }
        }

        private static class DiscoveryExperienceNotificationPatch
        {
            public static void Prefix(ref float expMultiplier)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null)
                {
                    plugin.ApplyPercentExperience(ChangeReason.Exploration, ref expMultiplier);
                }
            }
        }

        private static class CrimeBountyPatch
        {
            public static void Postfix(ICrimeSource source, Crime __instance, ref float ____bountyMultiplier)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null && !(source is FakeCrimeSource))
                {
                    plugin.ApplyCrimeBounty(__instance.Archetype.SimpleCrimeType, ref ____bountyMultiplier);
                }
            }
        }

        private static class PlayerPoiseDamagePatch
        {
            public static void Prefix(DamageOutcome damageOutcome, ref PoisePatchState __state)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null)
                {
                    __state = null;
                    return;
                }

                try
                {
                    plugin.ApplyPlayerPoiseDamage(damageOutcome, ref __state);
                }
                catch (Exception ex)
                {
                    if (__state != null)
                    {
                        try
                        {
                            plugin.RestorePlayerPoiseDamage(__state);
                        }
                        catch
                        {
                            // Preserve the original patch failure below.
                        }
                    }
                    __state = null;
                    plugin.Warn("Could not apply the player poise-damage modifier: " + ex.GetBaseException().Message);
                }
            }

            public static Exception Finalizer(Exception __exception, PoisePatchState __state)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null && __state != null)
                {
                    try
                    {
                        plugin.RestorePlayerPoiseDamage(__state);
                    }
                    catch (Exception ex)
                    {
                        plugin.Warn("Could not restore native poise damage after processing: " + ex.GetBaseException().Message);
                    }
                }
                return __exception;
            }
        }

        private static class PlayerForceDamagePatch
        {
            public static void Prefix(DamageOutcome damageOutcome, ref ForcePatchState __state)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null)
                {
                    __state = null;
                    return;
                }

                try
                {
                    plugin.ApplyPlayerForceDamage(damageOutcome, ref __state);
                }
                catch (Exception ex)
                {
                    if (__state != null)
                    {
                        try
                        {
                            plugin.RestorePlayerForceDamage(__state);
                        }
                        catch
                        {
                            // Preserve the original patch failure below.
                        }
                    }
                    __state = null;
                    plugin.Warn("Could not apply resisted-arrow force scaling: " + ex.GetBaseException().Message);
                }
            }

            public static Exception Finalizer(Exception __exception, ForcePatchState __state)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin != null && __state != null)
                {
                    try
                    {
                        plugin.RestorePlayerForceDamage(__state);
                    }
                    catch (Exception ex)
                    {
                        plugin.Warn("Could not restore native force damage after processing: " + ex.GetBaseException().Message);
                    }
                }
                return __exception;
            }
        }

        private static class RoutineResistedFlinchPatch
        {
            public static void Prefix(ref bool isDamageOverTime)
            {
                if (_suppressRoutineResistedFlinch)
                {
                    isDamageOverTime = true;
                }
            }
        }

        private static class TenacityStaminaDamagePatch
        {
            public static void Postfix(HealthElement __instance, Damage damage)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null)
                {
                    return;
                }

                try
                {
                    plugin.ApplyTenacityStaminaDamage(__instance, damage);
                }
                catch (Exception ex)
                {
                    plugin.Warn("Could not apply Tenacity stamina damage: " + ex.GetBaseException().Message);
                }
            }
        }

        private static class TenacityParryPatch
        {
            public static void Prefix(
                HeroParry __instance,
                HookResult<HealthElement, Damage> hook,
                ref ParryStaminaPatchState __state)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null)
                {
                    __state = null;
                    return;
                }

                try
                {
                    plugin.ApplyTenacityParry(__instance, hook, ref __state);
                }
                catch (Exception ex)
                {
                    if (__state != null)
                    {
                        SteelAndBonePlugin.RestoreTenacityParry(__state);
                    }
                    __state = null;
                    plugin.Warn("Could not apply Tenacity parry stamina damage: " + ex.GetBaseException().Message);
                }
            }

            public static Exception Finalizer(Exception __exception, ParryStaminaPatchState __state)
            {
                try
                {
                    SteelAndBonePlugin.RestoreTenacityParry(__state);
                }
                catch (Exception ex)
                {
                    SteelAndBonePlugin plugin = Instance;
                    if (plugin != null)
                    {
                        plugin.Warn("Could not restore native parry stamina damage after processing: " + ex.GetBaseException().Message);
                    }
                }
                return __exception;
            }
        }
    }
}
