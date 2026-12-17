using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

[assembly: AssemblyTitle("Dishonored Dynamic Crosshair")]
[assembly: AssemblyDescription("Context-aware custom reticles for Tainted Grail: The Fall of Avalon")]
[assembly: AssemblyCompany("KS")]
[assembly: AssemblyProduct("Dishonored Dynamic Crosshair")]
[assembly: AssemblyVersion("3.7.6.0")]
[assembly: AssemblyFileVersion("3.7.6.0")]

namespace DishonoredDynamicCrosshair
{
    public enum ReticlePreset
    {
        AlwaysVisible,
        TargetOnly,
        CombatReady,
        HostilesOnly
    }

    public enum ReticleMode
    {
        AlwaysVisibleSmart,
        TargetOnlySmart,
        HostilesOnly
    }

    public enum MagicDetectionMode
    {
        CastMagicOnly,
        AnyMagic
    }

    public enum ReticleSizeMode
    {
        Reference1440p,
        ScreenPixels,
        UIUnits
    }

    public enum ReticleFilteringMode
    {
        MipmappedTrilinear,
        Bilinear
    }

    public enum BloodMagicCorpseReticleMode
    {
        Off,
        Auto
    }

    internal enum BloodMagicFocusedCorpseState
    {
        None = 0,
        Usable = 1,
        Channeling = 2,
        Spent = 3,
        Blocked = 4
    }

    internal enum HeavySoulRendHoverState
    {
        None = 0,
        Reanimate = 1,
        RequiresSoulVigor = 2,
        ClaimSoul = 3,
        RestoreServant = 4,
        EmpowerServant = 5,
        ServantFullyRestored = 6
    }

    internal enum ReticleContext
    {
        General,
        Bow,
        Magic,
        BloodMagic
    }

    internal enum TargetState
    {
        Default,
        Hostile,
        NonHostile
    }

    internal enum HitMarkerFrame
    {
        Blocked = 0,
        ExtremeResistance = 1,
        StrongResistance = 2,
        MildResistance = 3,
        Neutral = 4,
        MildWeakness = 5,
        StrongWeakness = 6,
        ExtremeWeakness = 7
    }

    internal enum InteractionIconKind
    {
        None,
        Hand,
        Lockpick,
        Mining,
        Lumbering,
        Fishing,
        Digging,
        Read,
        Talk,
        Attack,
        Hold,
        Follow,
        Behavior,
        RaiseAll,
        Rest,
        Mount,
        Campfire
    }

    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency("ks.tgfoa.grail-floating-text", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("ks.tgfoa.steel-and-bone", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("ks.tgfoa.killing-blow-mastery", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("ks.tgfoa.soul-and-service", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("ks.tgfoa.ambush-integrity", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(VersatileWeaponsPluginGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class DishonoredDynamicCrosshairPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "ks.tgfoa.dishonored-dynamic-crosshair";
        public const string PluginName = "Dishonored Dynamic Crosshair";
        public const string PluginVersion = "3.7.6";
        private const int ConfigSchemaVersion = 22;
        private const float ReferenceScreenHeight = 1440f;

        private const int CoreSectionOrder = 0;
        private const int ReticlesSectionOrder = 10;
        private const int ColorsSectionOrder = 20;
        private const int InteractionIconsSectionOrder = 30;
        private const int BloodMagicSectionOrder = 40;
        private const int HitMarkersSectionOrder = 50;
        private const int AmbushIntegritySectionOrder = 60;
        private const int AdvancedSectionOrder = 70;
        private const int DiagnosticsSectionOrder = 90;
        private const int ConfigRecoveryBaselineSchema = 3;
        private static readonly Grailwright.Shared.ConfigRecoveryKeepCurrentDefaultRule[]
            ConfigRecoveryKeepCurrentDefaultRules =
                new[]
                {
                    new Grailwright.Shared.ConfigRecoveryKeepCurrentDefaultRule(
                        21, "Steel and Bone Hit Markers", "KillingBlowSizeMultiplier",
                        "Killing-blow size now multiplies the shared corpse-quality curve.")
                };
        private static readonly ConfigDefinition[] ConfigRecoveryPermanentExclusions =
            new ConfigDefinition[0];
        private const string BloodMagicExpansionPluginGuid =
            "ks.tgfoa.blood-magic-expansion";
        private const string BloodMagicExpansionApiTypeName =
            "BloodMagicExpansion.BloodMagicApi";
        private const string SoulAndServicePluginGuid =
            "ks.tgfoa.soul-and-service";
        private const string SoulAndServiceApiTypeName =
            "SoulAndService.SoulAndServiceApi";
        private const string SoulSalvageReticleColor = "#22A886FF";
        private const string SteelAndBonePluginGuid = "ks.tgfoa.steel-and-bone";
        private const string SteelAndBoneHitFeedbackApiTypeName =
            "SteelAndBone.SteelAndBoneHitFeedbackApi";
        private const string KillingBlowMasteryPluginGuid =
            "ks.tgfoa.killing-blow-mastery";
        private const string KillingBlowMasteryExecutionVisualApiTypeName =
            "KillingBlowMastery.ExecutionVisualApi";
        private const string KillingBlowMasteryKillingBlowApiTypeName =
            "KillingBlowMastery.KillingBlowApi";
        private const string AmbushIntegrityPluginGuid =
            "ks.tgfoa.ambush-integrity";
        private const string AmbushIntegrityApiTypeName =
            "AmbushIntegrity.AmbushIntegrityApi";
        private const string VersatileWeaponsPluginGuid =
            "ks.tgfoa.versatile-weapons";
        private const string VersatileWeaponsApiTypeName =
            "VersatileWeapons.VersatileWeaponsApi";
        private const float HitMarkerFadeFraction = 0.25f;
        private const float HitMarkerInitialScale = 1.12f;
        private const int ExecutionPhaseReady = 1;
        private const int ExecutionPhaseActive = 2;
        private const int ExecutionPhaseCompleted = 3;
        private const float ExecutionTintCompleteProgress = 0.90f;
        private const float ExecutionHandoffProgress = 0.90f;
        private const float StandaloneExecutionCompletionDurationSeconds = 0.85f;
        private const float KillingBlowCorrelationSeconds = 0.25f;
        private const float BackstabUnderlyingOpacityMultiplier = 0.5f;
        private const float DefaultSummonCommandPulseSeconds = 0.675f;
        private const float SummonCommandPreviewHandoffMaximumSeconds = 0.25f;
        private const int StealthEyeFrameCount = 11;

        internal static DishonoredDynamicCrosshairPlugin Instance { get; private set; }

        private ConfigEntry<bool> _enabled;
        private ConfigEntry<ReticlePreset> _preset;
        private ConfigEntry<MagicDetectionMode> _magicDetection;
        private ConfigEntry<bool> _useGeneralWhenHandsDown;
        private ConfigEntry<BloodMagicCorpseReticleMode> _bloodMagicCorpseReticleMode;
        private ConfigEntry<bool> _bloodMagicRequireRelevantSpell;
        private ConfigEntry<bool> _diagnostics;
        private ConfigEntry<bool> _bloodMagicUseQualityScale;
        private ConfigEntry<bool> _bloodMagicQualityCrosshairsEnabled;
        private ConfigEntry<float> _bloodMagicMaximumQualityScale;
        private ConfigEntry<string> _bloodMagicUsableCorpseColor;
        private ConfigEntry<ReticleSizeMode> _sizeMode;
        private ConfigEntry<ReticleFilteringMode> _textureFiltering;
        private ConfigEntry<float> _baseSizePixels;
        private ConfigEntry<bool> _showCenterDot;
        private ConfigEntry<float> _targetDetectionRangeMultiplier;
        private ConfigEntry<float> _hostilityRefreshIntervalSeconds;
        private ConfigEntry<float> _defaultOpacity;
        private ConfigEntry<float> _hostileOpacity;
        private ConfigEntry<float> _nonHostileOpacity;
        private ConfigEntry<float> _mountedOpacityMultiplier;
        private ConfigEntry<bool> _showCrouchIndicator;
        private ConfigEntry<float> _crouchIndicatorOpacityMultiplier;
        private ConfigEntry<float> _crouchIndicatorVerticalOffset;
        private ConfigEntry<bool> _hideDefaultReticle;
        private ConfigEntry<bool> _hideMeleeReticle;
        private ConfigEntry<bool> _hideBowReticle;
        private ConfigEntry<bool> _hideItemSpecificReticles;
        private ConfigEntry<bool> _steelAndBoneHitMarkersEnabled;
        private ConfigEntry<bool> _includeSummonAttacks;
        private ConfigEntry<bool> _killingBlowOverlaysEnabled;
        private ConfigEntry<float> _hitMarkerSizeMultiplier;
        private ConfigEntry<float> _hitMarkerDamageOverTimeSizeMultiplier;
        private ConfigEntry<float> _killingBlowSizeMultiplier;
        private ConfigEntry<float> _hitMarkerDurationMultiplier;
        private ConfigEntry<float> _killingBlowDurationMultiplier;
        private ConfigEntry<bool> _ambushIntegrityBackstabOverlayEnabled;
        private ConfigEntry<string> _backstabReadyColor;
        private ConfigEntry<bool> _interactionIconsEnabled;
        private ConfigEntry<float> _interactionIconScale;
        private ConfigEntry<float> _interactionIconOpacity;
        private ConfigEntry<float> _interactionCrosshairOpacity;
        private ConfigEntry<bool> _hideVanillaInteractionKeyPrompts;
        private ConfigEntry<float> _interactionTextVerticalOffset;
        private readonly Dictionary<string, float> _pendingPreservedVisualFloats =
            new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _pendingPreservedVisualStrings =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, bool> _pendingPreservedVisualBools =
            new Dictionary<string, bool>(StringComparer.Ordinal);
        private ReticleSizeMode? _pendingPreservedSizeMode;
        private int _pendingPreservedInvalidValueCount;

        private ContextSettings _general;
        private ContextSettings _bow;
        private ContextSettings _magic;
        private ContextSettings _bloodMagic;
        private readonly Dictionary<HitMarkerFrame, ReticleAsset> _hitMarkerAssets =
            new Dictionary<HitMarkerFrame, ReticleAsset>
            {
                { HitMarkerFrame.Blocked, new ReticleAsset() },
                { HitMarkerFrame.ExtremeResistance, new ReticleAsset() },
                { HitMarkerFrame.StrongResistance, new ReticleAsset() },
                { HitMarkerFrame.MildResistance, new ReticleAsset() },
                { HitMarkerFrame.Neutral, new ReticleAsset() },
                { HitMarkerFrame.MildWeakness, new ReticleAsset() },
                { HitMarkerFrame.StrongWeakness, new ReticleAsset() },
                { HitMarkerFrame.ExtremeWeakness, new ReticleAsset() }
            };
        private readonly ReticleAsset _directHitMarkerOverlay = new ReticleAsset();
        private readonly ReticleAsset _weakSpotHitMarkerOverlay = new ReticleAsset();
        private readonly ReticleAsset _criticalHitMarkerOverlay = new ReticleAsset();
        private readonly ReticleAsset _backstabReadyOverlay = new ReticleAsset();
        private readonly Dictionary<InteractionIconKind, ReticleAsset>
            _interactionIconAssets =
                new Dictionary<InteractionIconKind, ReticleAsset>
                {
                    { InteractionIconKind.Hand, new ReticleAsset() },
                    { InteractionIconKind.Lockpick, new ReticleAsset() },
                    { InteractionIconKind.Mining, new ReticleAsset() },
                    { InteractionIconKind.Lumbering, new ReticleAsset() },
                    { InteractionIconKind.Fishing, new ReticleAsset() },
                    { InteractionIconKind.Digging, new ReticleAsset() },
                    { InteractionIconKind.Read, new ReticleAsset() },
                    { InteractionIconKind.Talk, new ReticleAsset() },
                    { InteractionIconKind.Attack, new ReticleAsset() },
                    { InteractionIconKind.Hold, new ReticleAsset() },
                    { InteractionIconKind.Follow, new ReticleAsset() },
                    { InteractionIconKind.Behavior, new ReticleAsset() },
                    { InteractionIconKind.RaiseAll, new ReticleAsset() },
                    { InteractionIconKind.Rest, new ReticleAsset() },
                    { InteractionIconKind.Mount, new ReticleAsset() },
                    { InteractionIconKind.Campfire, new ReticleAsset() }
                };
        private readonly ReticleAsset _generalDot = new ReticleAsset();
        private readonly ReticleAsset[] _stealthEyeAssets =
        {
            new ReticleAsset(),
            new ReticleAsset(),
            new ReticleAsset(),
            new ReticleAsset(),
            new ReticleAsset(),
            new ReticleAsset(),
            new ReticleAsset(),
            new ReticleAsset(),
            new ReticleAsset(),
            new ReticleAsset(),
            new ReticleAsset()
        };
        private readonly Dictionary<int, ReticleAsset> _bloodMagicQualityAssets =
            new Dictionary<int, ReticleAsset>
            {
                { 1, new ReticleAsset() },
                { 2, new ReticleAsset() },
                { 3, new ReticleAsset() },
                { 4, new ReticleAsset() }
            };
        private readonly ReticleAsset _necromagicEmpowerAsset =
            new ReticleAsset();
        private readonly ReticleAsset _necromagicHealAsset =
            new ReticleAsset();
        private readonly Dictionary<int, ReticleAsset> _killingBlowOverlayAssets =
            new Dictionary<int, ReticleAsset>
            {
                { 1, new ReticleAsset() },
                { 2, new ReticleAsset() },
                { 3, new ReticleAsset() },
                { 4, new ReticleAsset() }
            };

        private Harmony _harmony;
        private MethodInfo _getMainViewMethod;
        private MethodInfo _getCurrentLocationTypeMethod;
        private MethodInfo _getHeroMethod;
        private MethodInfo _getHeroItemsMethod;
        private MethodInfo _mainHandItemGetter;
        private MethodInfo _offHandItemGetter;
        private MethodInfo _weaponsVisibleGetter;
        private MethodInfo _mountedGetter;
        private MethodInfo _equippedItemMethod;
        private MethodInfo _isRangedGetter;
        private MethodInfo _isMagicGetter;
        private MethodInfo _isCastMagicGetter;
        private MethodInfo _bloodMagicGetCorpseStateMethod;
        private MethodInfo _bloodMagicGetCorpseQualityMethod;
        private MethodInfo _bloodMagicGetCorpseQualityTierMethod;
        private MethodInfo _soulAndServiceGetTargetStateMethod;
        private MethodInfo _soulAndServiceGetTargetQualityMethod;
        private MethodInfo _soulAndServiceGetTargetQualityTierMethod;
        private MethodInfo _soulAndServiceGetHeavyHoverStateMethod;
        private MethodInfo _soulAndServiceGetFocusedCommandStateMethod;
        private MethodInfo _soulAndServiceGetLastCommandStateMethod;
        private MethodInfo _soulAndServiceGetCommandSequenceMethod;
        private MethodInfo _soulAndServiceGetCommandPulseSecondsMethod;
        private MethodInfo _refreshCrosshairMethod;
        private MethodInfo _targetChangedMethod;
        private MethodInfo _loadImageMethod;
        private MethodInfo _interactionFillInfoMethod;
        private MethodInfo _containerIsEmptyGetter;
        private MethodInfo _containerIsIllegalGetter;
        private Type _interactionKeyIconType;
        private EventInfo _steelAndBoneHitResolvedEvent;
        private Delegate _steelAndBoneHitResolvedHandler;
        private EventInfo _killingBlowMasteryResolvedEvent;
        private Delegate _killingBlowMasteryResolvedHandler;
        private MethodInfo _killingBlowMasteryTryGetExecutionVisualStateMethod;
        private MethodInfo _killingBlowMasteryTryGetExecutionQualityMethod;
        private MethodInfo _ambushIntegrityGetBackstabStateMethod;
        private Func<bool> _versatileWeaponsIsMainHandSuppressed;
        private Func<bool> _versatileWeaponsIsOffHandSuppressed;
        private MethodInfo _tryRefreshCrouchVisibilityMethod;
        private FieldInfo _allEquipmentSlotsField;
        private FieldInfo _npcDetectionMaxDistanceField;
        private object _defaultTargetType;
        private object _hostileTargetType;
        private object _nonHostileTargetType;

        private object _heroCrosshair;
        private object _currentTargetLocation;
        private object _heroRaycaster;
        private float _originalNpcDetectionMaxDistance;
        private bool _hasOriginalNpcDetectionMaxDistance;
        private Transform _crosshairParent;
        private GameObject _reticleObject;
        private RectTransform _reticleRect;
        private Image _reticleImage;
        private Image _dotImage;
        private Image _stealthEyeImage;
        private Image _stealthPupilImage;
        private RectTransform _interactionIconRect;
        private Image _interactionIconImage;
        private RectTransform _hitMarkerRootRect;
        private Image _hitMarkerImage;
        private Image _directHitMarkerImage;
        private Image _weakSpotHitMarkerImage;
        private Image _criticalHitMarkerImage;
        private Image _killingBlowHitMarkerImage;
        private RectTransform _executionPreviewRect;
        private Image _executionPreviewBaseImage;
        private Image _executionPreviewImage;
        private Image _backstabReadyOverlayImage;
        private CanvasGroup _crouchCanvasGroup;
        private RectTransform _crouchRect;
        private GameObject _crouchViewObject;
        private Component _crouchViewComponent;
        private float _originalCrouchAlpha = 1f;
        private Vector2 _originalCrouchAnchoredPosition;
        private bool _hasOriginalCrouchAnchoredPosition;
        private bool _ownsCrouchCanvasGroup;
        private ReticleContext _currentContext;
        private TargetState _currentTargetState;
        private int _currentStealthEyeFrame = -1;
        private float _nextSpriteCheckTime;
        private float _nextContextCheckTime;
        private float _nextTargetRefreshTime;
        private float _nextBloodMagicCheckTime;
        private float _nextBloodMagicApiResolveTime;
        private float _nextSoulAndServiceCheckTime;
        private float _nextSoulAndServiceCommandCheckTime;
        private float _nextSoulAndServiceApiResolveTime;
        private float _nextSteelAndBoneApiResolveTime;
        private float _nextKillingBlowMasteryApiResolveTime;
        private float _lastCanvasScaleFactor = -1f;
        private int _lastScreenWidth = -1;
        private int _lastScreenHeight = -1;
        private bool _mainViewFailureLogged;
        private bool _targetReadFailureLogged;
        private bool _targetRefreshFailureLogged;
        private bool _raycasterRangeFailureLogged;
        private bool _equipmentReadFailureLogged;
        private bool _weaponsVisibilityReadFailureLogged;
        private bool _mountedReadFailureLogged;
        private bool _crouchVisibilityReadFailureLogged;
        private bool _bloodMagicApiFailureLogged;
        private bool _lastBloodMagicCorpseActive;
        private int _lastBloodMagicCorpseState;
        private float _lastBloodMagicCorpseQuality01 = 0.5f;
        private int _lastBloodMagicCorpseQualityTier;
        private float _currentBloodMagicQualityScale = 1f;
        private int _currentBloodMagicCorpseState;
        private int _currentBloodMagicCorpseQualityTier;
        private float _nextDiagnosticLogTime;
        private bool _bloodMagicApiUnavailableForSession;
        private bool _bloodMagicApiUnavailableLogged;
        private bool _soulAndServiceApiUnavailableForSession;
        private bool _soulAndServiceApiFailureLogged;
        private bool _lastSoulSalvageTargetActive;
        private bool _currentSoulSalvageTargetActive;
        private float _lastSoulSalvageQuality01 = 0.5f;
        private float _currentSoulSalvageQuality01 = 0.5f;
        private int _lastSoulSalvageQualityTier;
        private int _currentSoulSalvageQualityTier;
        private int _lastHeavySoulRendHoverState;
        private int _currentHeavySoulRendHoverState;
        private int _lastSoulAndServiceCommandSequence = -1;
        private bool _summonCommandPulseActive;
        private InteractionIconKind _summonCommandPulseKind;
        private float _summonCommandPulseStartedAt;
        private float _summonCommandPulseEndsAt;
        private bool _currentInteractionIsSummonCommandPreview;
        private InteractionIconKind _summonCommandPreviewHandoffKind;
        private float _summonCommandPreviewHandoffUntil;
        private bool _steelAndBoneApiUnavailableForSession;
        private bool _steelAndBoneApiFailureLogged;
        private bool _killingBlowMasteryApiUnavailableForSession;
        private bool _killingBlowMasteryApiFailureLogged;
        private bool _ambushIntegrityApiUnavailableForSession;
        private bool _ambushIntegrityApiFailureLogged;
        private bool _ambushIntegrityApiUnavailableLogged;
        private bool _versatileWeaponsApiUnavailableForSession;
        private bool _versatileWeaponsApiFailureLogged;
        private bool _versatileWeaponsApiUnavailableLogged;
        private bool _currentBackstabReady;
        private bool _backstabPresentationActive;
        private Component _currentInteractionView;
        private object _currentInteractionTarget;
        private RectTransform _interactionPromptRect;
        private Vector2 _originalInteractionPromptAnchoredPosition;
        private bool _hasOriginalInteractionPromptAnchoredPosition;
        private InteractionIconKind _currentInteractionIconKind;
        private bool _currentInteractionIsIllegal;
        private bool _currentInteractionIsHold;
        private bool _interactionHoldPulseWasActive;
        private object _quickLootContainer;
        private bool _quickLootHasItems;
        private bool _quickLootIsIllegal;
        private bool _interactionPresentationActive;
        private bool _interactionReadFailureLogged;
        private bool _quickLootReadFailureLogged;
        private bool _hitMarkerActive;
        private HitMarkerFrame _activeHitMarkerFrame;
        private bool _activeHitMarkerWeakSpot;
        private bool _activeHitMarkerCritical;
        private bool _activeHitMarkerDamageOverTime;
        private bool _activeHitMarkerPlayerAttack;
        private int _activeKillingBlowTier;
        private float _activeKillingBlowQuality01;
        private Color _activeHitMarkerColor = Color.white;
        private float _activeHitMarkerStartedAt;
        private float _activeHitMarkerEndsAt;
        private bool _executionPreviewActive;
        private int _executionPreviewSequence;
        private int _executionPreviewPhase;
        private object _executionPreviewTarget;
        private int _executionPreviewTier;
        private float _executionPreviewQuality01;
        private float _executionPreviewProgress01;
        private bool _executionPreviewDeathConfirmed;
        private bool _executionHandoffStarted;
        private int _lastCompletedExecutionSequence;
        private PendingKillingBlowFeedback _pendingExecutionKillingBlow;
        private PendingKillingBlowFeedback _pendingLethalHitFeedback;
        private object _pendingLethalHitDamage;
        private float _pendingLethalHitExpiresAt;
        private PendingKillingBlowFeedback _pendingKillingBlowFeedback;
        private float _pendingKillingBlowExpiresAt;
        private bool _lastHeroMounted;
        private bool _hasLastHeroMounted;
        private readonly HashSet<string> _invalidColorsLogged =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private string PluginDirectory
        {
            get { return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location); }
        }

        private void Awake()
        {
            Instance = this;

            try
            {
                ResetConfigIfSchemaChanged();
                BindConfig();
                RegisterSettingHandlers();
                ApplyPreset(_preset.Value);
                PatchGame();
                LoadAllSprites();
                Logger.LogInfo(PluginName + " " + PluginVersion + " loaded.");
            }
            catch (Exception exception)
            {
                Logger.LogError(PluginName + " failed to initialize: " + exception);
                Grailwright.Shared.GrailFloatingTextLoadErrorNotifier.TryShowLoadTimeError(PluginGuid, PluginName, exception);
                enabled = false;
            }
        }

        private void BindConfig()
        {
            _enabled = Config.Bind(
                "Core",
                "Enabled",
                true,
                ConfigUi("Enable Dishonored Dynamic Crosshair.", "Core", "Enabled", CoreSectionOrder, 0));
            Config.Bind(
                "Core",
                "ConfigSchemaVersion",
                ConfigSchemaVersion,
                new ConfigDescription(
                    "Configuration layout version. It changes only when an update requires fresh defaults.",
                    null,
                    new System.ComponentModel.BrowsableAttribute(false)));
            _preset = Config.Bind(
                "Core",
                "Preset",
                ReticlePreset.AlwaysVisible,
                ConfigUi(
                    "Main visibility profile. AlwaysVisible keeps reticles present; TargetOnly hides them unless an NPC is targeted; CombatReady keeps bow and magic visible; HostilesOnly shows only hostile targets.",
                    "Core", "Preset", CoreSectionOrder, 10));
            _baseSizePixels = Config.Bind(
                "Reticles",
                "ReticleSizePixels",
                80f,
                ConfigUi(
                    "Default square reticle size before Bow, Magic, or Blood Magic scale multipliers.",
                    "Reticles", "Reticle Size Pixels", ReticlesSectionOrder, 0,
                    new AcceptableValueRange<float>(4f, 256f)));
            _showCenterDot = Config.Bind(
                "Reticles",
                "ShowCenterDot",
                true,
                ConfigUi(
                    "Show the context-specific center dot. The crouch awareness eye replaces it while active, and the direct-hit marker temporarily covers it.",
                    "Reticles", "Show Center Dot", ReticlesSectionOrder, 10));

            _bloodMagicCorpseReticleMode = Config.Bind(
                "Blood Magic",
                "Mode",
                BloodMagicCorpseReticleMode.Auto,
                ConfigUi(
                    "Auto shows the blood-magic reticle when Blood Magic Expansion reports a focused corpse. Off disables this integration.",
                    "Blood Magic", "Mode", BloodMagicSectionOrder, 0));
            _bloodMagicRequireRelevantSpell = Config.Bind(
                "Blood Magic",
                "RequireRelevantBloodSpell",
                true,
                ConfigUi(
                    "Only show the corpse reticle when Blood/Life Transfusion or Abhartach's Calling is relevant and available.",
                    "Blood Magic", "Require Relevant Blood Spell", BloodMagicSectionOrder, 10));
            _bloodMagicUseQualityScale = Config.Bind(
                "Blood Magic",
                "UseCorpseQualityScale",
                true,
                ConfigUi(
                    "Scale Blood Magic, Soul and Service, and Killing Blow visuals from their reported corpse quality.",
                    "Blood Magic", "Use Corpse Quality Scale", BloodMagicSectionOrder, 30));
            _bloodMagicQualityCrosshairsEnabled = Config.Bind(
                "Blood Magic",
                "BloodMagicQualityCrosshairsEnabled",
                true,
                ConfigUi(
                    "Use tier-specific Blood Magic corpse reticles when their PNG assets are available.",
                    "Blood Magic", "Blood Magic Quality Crosshairs Enabled", BloodMagicSectionOrder, 20));
            _bloodMagicMaximumQualityScale = Config.Bind(
                "Blood Magic",
                "MaximumQualityScale",
                2f,
                ConfigUi(
                    "Shared maximum quality multiplier for Blood Magic, Soul and Service, and Killing Blow visuals. With an 80px base, 2x reaches 160px at 1440p before the Killing Blow Size Multiplier. Blocked and spent corpses stay at 1x.",
                    "Blood Magic", "Maximum Quality Scale", BloodMagicSectionOrder, 40,
                    new AcceptableValueRange<float>(0.1f, 5f)));
            _bloodMagicUsableCorpseColor = Config.Bind(
                "Blood Magic",
                "UsableCorpseColor",
                "#E8583CFF",
                ConfigUi(
                    "Color for usable blood-magic corpses in #RRGGBBAA format. Corpse quality changes scale only, not color.",
                    "Blood Magic", "Usable Corpse Color", BloodMagicSectionOrder, 50));
            _general = BindContext(
                ReticleContext.General,
                "General",
                "custom_reticle.png",
                1f);
            _bow = BindContext(
                ReticleContext.Bow,
                "Bow",
                "custom_reticle.png",
                0.9f);
            _magic = BindContext(
                ReticleContext.Magic,
                "Magic",
                "custom_reticle.png",
                1.1f);
            _bloodMagic = BindContext(
                ReticleContext.BloodMagic,
                "BloodMagic",
                "custom_reticle_bloodmagic_0.png",
                1f);

            _defaultOpacity = Config.Bind(
                "Colors and Opacity",
                "IdleOpacity",
                0.1f,
                OpacityDescription(
                    "Opacity when no NPC is targeted.",
                    "Colors and Opacity", "Idle Opacity", ColorsSectionOrder, 30));
            _hostileOpacity = Config.Bind(
                "Colors and Opacity",
                "TargetOpacity",
                0.3f,
                OpacityDescription(
                    "Opacity while targeting a hostile, friendly, or neutral NPC.",
                    "Colors and Opacity", "Target Opacity", ColorsSectionOrder, 40));
            _nonHostileOpacity = _hostileOpacity;
            _mountedOpacityMultiplier = Config.Bind(
                "Colors and Opacity",
                "MountedOpacityMultiplier",
                0f,
                OpacityDescription(
                    "Additional opacity multiplier while the hero is mounted. Set to 1 to keep custom reticles visible on mounts.",
                    "Colors and Opacity", "Mounted Opacity Multiplier", ColorsSectionOrder, 50));

            _steelAndBoneHitMarkersEnabled = Config.Bind(
                "Steel and Bone Hit Markers",
                "Enabled",
                true,
                ConfigUi(
                    "Show optional hit and killing-blow feedback from Steel and Bone and Killing Blow Mastery.",
                    "Hit Markers", "Enabled", HitMarkersSectionOrder, 0));
            _includeSummonAttacks = Config.Bind(
                "Steel and Bone Hit Markers",
                "IncludeSummonAttacks",
                false,
                ConfigUi(
                    "Show hit markers for hero-owned summon attacks at lower priority than the hero's own attacks.",
                    "Hit Markers", "Include Summon Attacks", HitMarkersSectionOrder, 10));
            _killingBlowOverlaysEnabled = Config.Bind(
                "Steel and Bone Hit Markers",
                "KillingBlowOverlaysEnabled",
                true,
                ConfigUi(
                    "Show Killing Blow Mastery's tier-specific killing-blow overlay when its PNG asset is available.",
                    "Hit Markers", "Killing Blow Overlays Enabled", HitMarkersSectionOrder, 20));
            _hitMarkerSizeMultiplier = Config.Bind(
                "Steel and Bone Hit Markers",
                "SizeMultiplier",
                1.15f,
                ConfigUi(
                    "Hit-marker size relative to ReticleSizePixels. Bow, Magic, Blood Magic, and corpse-quality scales do not affect it.",
                    "Hit Markers", "Size Multiplier", HitMarkersSectionOrder, 30,
                    new AcceptableValueRange<float>(0.5f, 3f)));
            _hitMarkerDamageOverTimeSizeMultiplier = Config.Bind(
                "Steel and Bone Hit Markers",
                "DamageOverTimeSizeMultiplier",
                1.1f,
                ConfigUi(
                    "Damage-over-time hit-marker size relative to ReticleSizePixels. This replaces SizeMultiplier for Bleed, Poison, Burn, and Breath ticks.",
                    "Hit Markers", "Damage Over Time Size Multiplier", HitMarkersSectionOrder, 40,
                    new AcceptableValueRange<float>(0.5f, 3f)));
            _killingBlowSizeMultiplier = Config.Bind(
                "Steel and Bone Hit Markers",
                "KillingBlowSizeMultiplier",
                1.2f,
                ConfigUi(
                    "Multiplier over the shared corpse-quality size for killing blows and execution previews. Defaults to 1.2x for 20% larger visuals at every quality. At 1x they match Blood Magic and Soul and Service at the same quality.",
                    "Hit Markers", "Killing Blow Size Multiplier", HitMarkersSectionOrder, 50,
                    new AcceptableValueRange<float>(0.5f, 3f)));
            _hitMarkerDurationMultiplier = Config.Bind(
                "Steel and Bone Hit Markers",
                "DurationMultiplier",
                1f,
                ConfigUi(
                    "Multiplier applied to Steel and Bone's reported duration or Dishonored's built-in Killing Blow Mastery duration.",
                    "Hit Markers", "Duration Multiplier", HitMarkersSectionOrder, 60,
                    new AcceptableValueRange<float>(0.1f, 2f)));
            _killingBlowDurationMultiplier = Config.Bind(
                "Steel and Bone Hit Markers",
                "KillingBlowDurationMultiplier",
                1.5f,
                ConfigUi(
                    "Additional multiplier applied to the normal hit-marker duration for killing blows.",
                    "Hit Markers", "Killing Blow Duration Multiplier", HitMarkersSectionOrder, 70,
                    new AcceptableValueRange<float>(0.1f, 3f)));

            _ambushIntegrityBackstabOverlayEnabled = Config.Bind(
                "Ambush Integrity",
                "BackstabReadyOverlayEnabled",
                true,
                ConfigUi(
                    "Show the backstab-ready dagger overlay when Ambush Integrity reports that the current target can be backstabbed.",
                    "Ambush Integrity", "Backstab Ready Overlay Enabled", AmbushIntegritySectionOrder, 0));
            _backstabReadyColor = Config.Bind(
                "Ambush Integrity",
                "BackstabReadyColor",
                "#8C0003FF",
                ConfigUi(
                    "Backstab-ready overlay color in #RRGGBBAA format.",
                    "Ambush Integrity", "Backstab Ready Color", AmbushIntegritySectionOrder, 10));

            _interactionIconsEnabled = Config.Bind(
                "Interaction Icons",
                "Enabled",
                true,
                ConfigUi(
                    "Show a contextual icon for the exact interaction currently offered by the game.",
                    "Interaction Icons", "Enabled", InteractionIconsSectionOrder, 0));
            _interactionIconScale = Config.Bind(
                "Interaction Icons",
                "IconScale",
                1.1f,
                ConfigUi(
                    "Interaction-icon size relative to ReticleSizePixels, independent of Bow, Magic, Blood Magic, and corpse-quality scales.",
                    "Interaction Icons", "Icon Scale", InteractionIconsSectionOrder, 10,
                    new AcceptableValueRange<float>(0.1f, 3f)));
            _interactionIconOpacity = Config.Bind(
                "Interaction Icons",
                "IconOpacity",
                0.8f,
                OpacityDescription(
                    "Opacity of the contextual interaction icon.",
                    "Interaction Icons", "Icon Opacity", InteractionIconsSectionOrder, 20));
            _interactionCrosshairOpacity = Config.Bind(
                "Interaction Icons",
                "CrosshairOpacityWhileActive",
                0f,
                OpacityDescription(
                    "Opacity multiplier for the ordinary reticle, center dot, and crouch-awareness eye while an interaction icon is active.",
                    "Interaction Icons", "Crosshair Opacity While Active", InteractionIconsSectionOrder, 30));
            _hideVanillaInteractionKeyPrompts = Config.Bind(
                "Interaction Icons",
                "HideVanillaInteractionKeyPrompts",
                true,
                ConfigUi(
                    "Hide and collapse the vanilla E, F, or controller-button container so the prompt background fits its remaining action text. Blocked explanations remain visible, while hold progress inside the hidden button container is suppressed.",
                    "Interaction Icons", "Hide Vanilla Interaction Key Prompts", InteractionIconsSectionOrder, 40));
            _interactionTextVerticalOffset = Config.Bind(
                "Interaction Icons",
                "VanillaTextVerticalOffset",
                -120f,
                ConfigUi(
                    "Vertical adjustment from the game's just-below-center interaction-text position in UI units. Positive values move the text lower; negative values move it higher.",
                    "Interaction Icons", "Vanilla Text Vertical Offset", InteractionIconsSectionOrder, 50,
                    new AcceptableValueRange<float>(-600f, 600f)));

            _magicDetection = Config.Bind(
                "Advanced",
                "MagicDetection",
                MagicDetectionMode.CastMagicOnly,
                ConfigUi(
                    "CastMagicOnly detects aimed magic. AnyMagic treats every equipped magic item as magic context.",
                    "Advanced", "Magic Detection", AdvancedSectionOrder, 0));
            _useGeneralWhenHandsDown = Config.Bind(
                "Advanced",
                "UseGeneralWhenHandsDown",
                true,
                ConfigUi(
                    "Use the General reticle whenever the game's weapons are hidden, even if a bow or magic item is equipped.",
                    "Advanced", "Use General When Hands Down", AdvancedSectionOrder, 10));
            _targetDetectionRangeMultiplier = Config.Bind(
                "Advanced",
                "RangeMultiplier",
                1.2f,
                ConfigUi(
                    "Multiplier for the game's NPC target-detection range. This affects NPC coloring and health-bar targeting, not interaction distance. Set to 1 for the vanilla range.",
                    "Advanced", "Range Multiplier", AdvancedSectionOrder, 20,
                    new AcceptableValueRange<float>(0.1f, 5f)));
            _hostilityRefreshIntervalSeconds = Config.Bind(
                "Advanced",
                "HostilityRefreshIntervalSeconds",
                0.1f,
                ConfigUi(
                    "How often to re-evaluate a hovered NPC so hostility changes update without moving the reticle.",
                    "Advanced", "Hostility Refresh Interval Seconds", AdvancedSectionOrder, 30,
                    new AcceptableValueRange<float>(0.02f, 1f)));
            _sizeMode = Config.Bind(
                "Advanced",
                "SizeMode",
                ReticleSizeMode.Reference1440p,
                ConfigUi(
                    "Reference1440p preserves the authored 2560x1440 presentation by scaling with screen height. ScreenPixels uses fixed physical pixels. UIUnits follows the game's canvas scaling.",
                    "Advanced", "Size Mode", AdvancedSectionOrder, 40));
            _textureFiltering = Config.Bind(
                "Advanced",
                "TextureFiltering",
                ReticleFilteringMode.MipmappedTrilinear,
                ConfigUi(
                    "MipmappedTrilinear improves minification quality. Bilinear preserves the legacy filtering.",
                    "Advanced", "Texture Filtering", AdvancedSectionOrder, 50));
            _showCrouchIndicator = Config.Bind(
                "Advanced",
                "ShowCrouchIndicator",
                true,
                ConfigUi(
                    "Keep the game's crouching and detection indicator available.",
                    "Advanced", "Show Crouch Indicator", AdvancedSectionOrder, 60));
            _crouchIndicatorOpacityMultiplier = Config.Bind(
                "Advanced",
                "CrouchIndicatorOpacityMultiplier",
                1f,
                OpacityDescription(
                    "Multiplier for the active crosshair opacity used by the complete crouching and detection indicator. Set to 1 to match the crosshair exactly.",
                    "Advanced", "Crouch Indicator Opacity Multiplier", AdvancedSectionOrder, 70));
            _crouchIndicatorVerticalOffset = Config.Bind(
                "Advanced",
                "CrouchIndicatorVerticalOffset",
                0f,
                ConfigUi(
                    "Vertical offset for the complete crouching and detection indicator in UI units. Positive values move it lower; negative values move it higher.",
                    "Advanced", "Crouch Indicator Vertical Offset", AdvancedSectionOrder, 80));

            _hideDefaultReticle = Config.Bind(
                "Advanced",
                "HideVanillaReticles",
                true,
                ConfigUi(
                    "Hide the game's default, melee, bow, and item-provided reticles while this plugin is enabled.",
                    "Advanced", "Hide Vanilla Reticles", AdvancedSectionOrder, 90));
            _hideMeleeReticle = _hideDefaultReticle;
            _hideBowReticle = _hideDefaultReticle;
            _hideItemSpecificReticles = _hideDefaultReticle;

            _diagnostics = Config.Bind(
                "Diagnostics",
                "Diagnostics",
                false,
                ConfigUi(
                    "Log throttled reticle context, target state, interaction ownership, Blood Magic and Soul Rend integration state, and final scale math.",
                    "Diagnostics", "Diagnostics", DiagnosticsSectionOrder, 0));
            RestorePreservedVisualProfile();
            Grailwright.Shared.ConfigPreviousSettingsRecovery.Bind(
                Config,
                Logger,
                PluginName,
                ConfigSchemaVersion,
                ConfigRecoveryBaselineSchema,
                ConfigRecoveryKeepCurrentDefaultRules,
                ConfigRecoveryPermanentExclusions);
            Config.Save();
        }

        private void ResetConfigIfSchemaChanged()
        {
            string configPath = Config.ConfigFilePath;
            if (!File.Exists(configPath))
            {
                return;
            }

            int storedSchemaVersion = 0;
            string currentSection = string.Empty;
            foreach (string rawLine in File.ReadLines(configPath))
            {
                string line = rawLine.Trim();
                if (line.Length > 1 && line[0] == '[' && line[line.Length - 1] == ']')
                {
                    currentSection = line.Substring(1, line.Length - 2);
                    continue;
                }

                const string schemaPrefix = "ConfigSchemaVersion =";
                if ((string.Equals(currentSection, "Core", StringComparison.Ordinal)
                    || string.Equals(currentSection, "1. Core", StringComparison.Ordinal)
                    || string.Equals(currentSection, "General", StringComparison.Ordinal))
                    && line.StartsWith(schemaPrefix, StringComparison.Ordinal))
                {
                    int.TryParse(
                        line.Substring(schemaPrefix.Length).Trim(),
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out storedSchemaVersion);
                    break;
                }
            }

            if (storedSchemaVersion == ConfigSchemaVersion)
            {
                return;
            }

            CapturePreservedVisualProfile(
                configPath,
                storedSchemaVersion);

            string backupPath = configPath
                + ".pre-schema-"
                + storedSchemaVersion.ToString(CultureInfo.InvariantCulture)
                + "-"
                + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)
                + ".bak";

            try
            {
                File.Copy(configPath, backupPath, false);
                File.WriteAllText(configPath, string.Empty);
                Config.Clear();
                Config.Reload();
                Logger.LogInfo(
                    "Configuration schema changed from "
                    + storedSchemaVersion.ToString(CultureInfo.InvariantCulture)
                    + " to "
                    + ConfigSchemaVersion.ToString(CultureInfo.InvariantCulture)
                    + ". Generated fresh defaults and backed up the old config to "
                    + backupPath
                    + ".");
                Grailwright.Shared.GrailFloatingTextLoadErrorNotifier.TryShowConfigReset(
                    PluginGuid, PluginName, storedSchemaVersion, ConfigSchemaVersion);
            }
            catch (Exception exception)
            {
                ClearPendingPreservedVisualProfile();

                try
                {
                    if (File.Exists(backupPath))
                    {
                        File.Copy(backupPath, configPath, true);
                        Config.Clear();
                        Config.Reload();
                    }
                }
                catch (Exception restoreException)
                {
                    Logger.LogError(
                        "Could not restore the previous crosshair config after a failed schema reset: "
                        + restoreException.Message);
                }

                Logger.LogWarning(
                    "Could not reset the outdated crosshair config. The previous config was retained when possible: "
                    + exception.Message);
            }
        }

        private void CapturePreservedVisualProfile(
            string configPath,
            int storedSchemaVersion)
        {
            ClearPendingPreservedVisualProfile();
            Grailwright.Shared.ConfigRecoveryCustomizationProfile profile =
                Grailwright.Shared.ConfigPreviousSettingsRecovery
                    .ReadCustomizationProfile(
                        configPath,
                        storedSchemaVersion,
                        ConfigSchemaVersion,
                        ConfigRecoveryKeepCurrentDefaultRules,
                        ConfigRecoveryPermanentExclusions);

            string currentSection = string.Empty;
            foreach (string rawLine in File.ReadLines(configPath))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }

                if (line.Length > 1 && line[0] == '[' && line[line.Length - 1] == ']')
                {
                    currentSection = line.Substring(1, line.Length - 2);
                    continue;
                }

                int separatorIndex = line.IndexOf('=');
                if (separatorIndex <= 0)
                {
                    continue;
                }

                string settingName = line.Substring(0, separatorIndex).Trim();
                string settingId = currentSection + "\n" + settingName;
                string preservedSettingId =
                    NormalizePreservedVisualSettingId(settingId);

                if (IsPreservedVisualFloat(preservedSettingId))
                {
                    float parsedValue;
                    if (profile.TryGetCustomizedValue(
                        currentSection,
                        settingName,
                        out parsedValue))
                    {
                        _pendingPreservedVisualFloats[preservedSettingId] = parsedValue;
                    }

                    continue;
                }

                if (IsPreservedVisualString(preservedSettingId))
                {
                    string preservedValue;
                    if (profile.TryGetCustomizedValue(
                        currentSection,
                        settingName,
                        out preservedValue))
                    {
                        _pendingPreservedVisualStrings[preservedSettingId] =
                            preservedValue;
                    }
                    continue;
                }

                if (string.Equals(
                        preservedSettingId,
                        "4. Blood Magic\nUseCorpseQualityScale",
                        StringComparison.Ordinal))
                {
                    bool parsedValue;
                    if (profile.TryGetCustomizedValue(
                        currentSection,
                        settingName,
                        out parsedValue))
                    {
                        _pendingPreservedVisualBools[preservedSettingId] = parsedValue;
                    }

                    continue;
                }

                if (string.Equals(
                        preservedSettingId,
                        "5. Advanced\nSizeMode",
                        StringComparison.Ordinal))
                {
                    ReticleSizeMode parsedValue;
                    if (profile.TryGetCustomizedValue(
                            currentSection,
                            settingName,
                            out parsedValue)
                        && Enum.IsDefined(typeof(ReticleSizeMode), parsedValue))
                    {
                        _pendingPreservedSizeMode = parsedValue;
                    }
                    else
                    {
                        _pendingPreservedInvalidValueCount++;
                    }
                }
            }
        }

        private static string NormalizePreservedVisualSettingId(
            string settingId)
        {
            string[] sectionMappings =
            {
                "Reticles\n", "2. Reticles\n",
                "Colors and Opacity\n", "3. Colors and Opacity\n",
                "Blood Magic\n", "4. Blood Magic\n",
                "Ambush Integrity\n", "5. Ambush Integrity\n",
                "Advanced\n", "5. Advanced\n",
                "Interaction Icons\n", "6. Interaction Icons\n"
            };
            for (int index = 0; index < sectionMappings.Length; index += 2)
            {
                if (settingId.StartsWith(
                    sectionMappings[index],
                    StringComparison.Ordinal))
                {
                    return sectionMappings[index + 1]
                        + settingId.Substring(sectionMappings[index].Length);
                }
            }

            return settingId;
        }

        private static bool IsPreservedVisualFloat(string settingId)
        {
            switch (settingId)
            {
                case "2. Reticles\nReticleSizePixels":
                case "2. Reticles\nBowScale":
                case "2. Reticles\nMagicScale":
                case "2. Reticles\nBloodMagicScale":
                case "3. Colors and Opacity\nIdleOpacity":
                case "3. Colors and Opacity\nTargetOpacity":
                case "3. Colors and Opacity\nMountedOpacityMultiplier":
                case "4. Blood Magic\nMaximumQualityScale":
                case "5. Advanced\nCrouchIndicatorOpacityMultiplier":
                case "5. Advanced\nCrouchIndicatorVerticalOffset":
                case "6. Interaction Icons\nIconScale":
                case "6. Interaction Icons\nIconOpacity":
                case "6. Interaction Icons\nCrosshairOpacityWhileActive":
                case "6. Interaction Icons\nVanillaTextVerticalOffset":
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsPreservedVisualString(string settingId)
        {
            switch (settingId)
            {
                case "2. Reticles\nGeneralSprite":
                case "2. Reticles\nBowSprite":
                case "2. Reticles\nMagicSprite":
                case "2. Reticles\nBloodMagicSprite":
                case "3. Colors and Opacity\nDefaultColor":
                case "3. Colors and Opacity\nHostileColor":
                case "3. Colors and Opacity\nNonHostileColor":
                case "4. Blood Magic\nUsableCorpseColor":
                case "5. Ambush Integrity\nBackstabReadyColor":
                    return true;
                default:
                    return false;
            }
        }

        private void RestorePreservedVisualProfile()
        {
            if (_pendingPreservedVisualFloats.Count == 0
                && _pendingPreservedVisualStrings.Count == 0
                && _pendingPreservedVisualBools.Count == 0
                && !_pendingPreservedSizeMode.HasValue
                && _pendingPreservedInvalidValueCount == 0)
            {
                return;
            }

            int restoredCount = 0;
            int clampedCount = 0;
            RestorePreservedFloat(
                "2. Reticles\nReticleSizePixels",
                _baseSizePixels,
                ref restoredCount,
                ref clampedCount);
            RestorePreservedString("2. Reticles\nGeneralSprite", _general.SpriteFile, ref restoredCount);
            RestorePreservedString("2. Reticles\nBowSprite", _bow.SpriteFile, ref restoredCount);
            RestorePreservedString("2. Reticles\nMagicSprite", _magic.SpriteFile, ref restoredCount);
            RestorePreservedString("2. Reticles\nBloodMagicSprite", _bloodMagic.SpriteFile, ref restoredCount);
            RestorePreservedFloat("2. Reticles\nBowScale", _bow.ScaleMultiplier, ref restoredCount, ref clampedCount);
            RestorePreservedFloat("2. Reticles\nMagicScale", _magic.ScaleMultiplier, ref restoredCount, ref clampedCount);
            RestorePreservedFloat("2. Reticles\nBloodMagicScale", _bloodMagic.ScaleMultiplier, ref restoredCount, ref clampedCount);
            RestorePreservedString("3. Colors and Opacity\nDefaultColor", _general.DefaultColor, ref restoredCount);
            RestorePreservedString("3. Colors and Opacity\nHostileColor", _general.HostileColor, ref restoredCount);
            RestorePreservedString("3. Colors and Opacity\nNonHostileColor", _general.NonHostileColor, ref restoredCount);
            RestorePreservedFloat("3. Colors and Opacity\nIdleOpacity", _defaultOpacity, ref restoredCount, ref clampedCount);
            RestorePreservedFloat("3. Colors and Opacity\nTargetOpacity", _hostileOpacity, ref restoredCount, ref clampedCount);
            RestorePreservedFloat("3. Colors and Opacity\nMountedOpacityMultiplier", _mountedOpacityMultiplier, ref restoredCount, ref clampedCount);
            RestorePreservedBool("4. Blood Magic\nUseCorpseQualityScale", _bloodMagicUseQualityScale, ref restoredCount);
            RestorePreservedFloat("4. Blood Magic\nMaximumQualityScale", _bloodMagicMaximumQualityScale, ref restoredCount, ref clampedCount);
            RestorePreservedString("4. Blood Magic\nUsableCorpseColor", _bloodMagicUsableCorpseColor, ref restoredCount);
            RestorePreservedString("5. Ambush Integrity\nBackstabReadyColor", _backstabReadyColor, ref restoredCount);
            if (_pendingPreservedSizeMode.HasValue)
            {
                bool clamped;
                if (Grailwright.Shared.ConfigPreviousSettingsRecovery.TryRestore(
                    _sizeMode,
                    _pendingPreservedSizeMode.Value,
                    out clamped))
                {
                    restoredCount++;
                }
                else
                {
                    _pendingPreservedInvalidValueCount++;
                }
            }
            RestorePreservedFloat("5. Advanced\nCrouchIndicatorOpacityMultiplier", _crouchIndicatorOpacityMultiplier, ref restoredCount, ref clampedCount);
            RestorePreservedFloat("5. Advanced\nCrouchIndicatorVerticalOffset", _crouchIndicatorVerticalOffset, ref restoredCount, ref clampedCount);
            RestorePreservedFloat("6. Interaction Icons\nIconScale", _interactionIconScale, ref restoredCount, ref clampedCount);
            RestorePreservedFloat("6. Interaction Icons\nIconOpacity", _interactionIconOpacity, ref restoredCount, ref clampedCount);
            RestorePreservedFloat("6. Interaction Icons\nCrosshairOpacityWhileActive", _interactionCrosshairOpacity, ref restoredCount, ref clampedCount);
            RestorePreservedFloat("6. Interaction Icons\nVanillaTextVerticalOffset", _interactionTextVerticalOffset, ref restoredCount, ref clampedCount);

            Logger.LogInfo(
                "Preserved "
                + restoredCount.ToString(CultureInfo.InvariantCulture)
                + " reticle visual value(s) across the config schema reset; clamped="
                + clampedCount.ToString(CultureInfo.InvariantCulture)
                + "; skippedInvalid="
                + _pendingPreservedInvalidValueCount.ToString(CultureInfo.InvariantCulture)
                + ".");
            ClearPendingPreservedVisualProfile();
        }

        private void RestorePreservedFloat(
            string settingId,
            ConfigEntry<float> entry,
            ref int restoredCount,
            ref int clampedCount)
        {
            float preservedValue;
            if (entry == null
                || !_pendingPreservedVisualFloats.TryGetValue(settingId, out preservedValue))
            {
                return;
            }

            bool clamped;
            if (!Grailwright.Shared.ConfigPreviousSettingsRecovery.TryRestore(
                entry,
                preservedValue,
                out clamped))
            {
                _pendingPreservedInvalidValueCount++;
                return;
            }

            if (clamped)
            {
                clampedCount++;
            }
            restoredCount++;
        }

        private void RestorePreservedString(
            string settingId,
            ConfigEntry<string> entry,
            ref int restoredCount)
        {
            string preservedValue;
            if (entry == null
                || !_pendingPreservedVisualStrings.TryGetValue(settingId, out preservedValue))
            {
                return;
            }

            bool clamped;
            if (Grailwright.Shared.ConfigPreviousSettingsRecovery.TryRestore(
                entry,
                preservedValue,
                out clamped))
            {
                restoredCount++;
            }
            else
            {
                _pendingPreservedInvalidValueCount++;
            }
        }

        private void RestorePreservedBool(
            string settingId,
            ConfigEntry<bool> entry,
            ref int restoredCount)
        {
            bool preservedValue;
            if (entry == null
                || !_pendingPreservedVisualBools.TryGetValue(settingId, out preservedValue))
            {
                return;
            }

            bool clamped;
            if (Grailwright.Shared.ConfigPreviousSettingsRecovery.TryRestore(
                entry,
                preservedValue,
                out clamped))
            {
                restoredCount++;
            }
            else
            {
                _pendingPreservedInvalidValueCount++;
            }
        }

        private void ClearPendingPreservedVisualProfile()
        {
            _pendingPreservedVisualFloats.Clear();
            _pendingPreservedVisualStrings.Clear();
            _pendingPreservedVisualBools.Clear();
            _pendingPreservedSizeMode = null;
            _pendingPreservedInvalidValueCount = 0;
        }

        private ContextSettings BindContext(
            ReticleContext context,
            string name,
            string defaultSpriteFile,
            float defaultScale)
        {
            ContextSettings settings = new ContextSettings(context);
            string reticleSection = "Reticles";
            int spriteOrder = 20;
            int scaleOrder = 60;
            if (context == ReticleContext.Bow)
            {
                spriteOrder = 30;
            }
            else if (context == ReticleContext.Magic)
            {
                spriteOrder = 40;
                scaleOrder = 70;
            }
            else if (context == ReticleContext.BloodMagic)
            {
                spriteOrder = 50;
                scaleOrder = 80;
            }

            settings.SpriteFile = Config.Bind(
                reticleSection,
                name + "Sprite",
                defaultSpriteFile,
                ConfigUi(
                    "PNG beside this plugin, or an absolute PNG path. Bow and Magic fall back to the general PNG if unavailable.",
                    reticleSection, name + " Sprite", ReticlesSectionOrder, spriteOrder));

            if (context != ReticleContext.General)
            {
                settings.ScaleMultiplier = Config.Bind(
                    reticleSection,
                    name + "Scale",
                    defaultScale,
                    ConfigUi(
                        name + " scale multiplier applied after ReticleSizePixels.",
                        reticleSection, name + " Scale", ReticlesSectionOrder, scaleOrder,
                        new AcceptableValueRange<float>(0.1f, 10f)));
            }

            if (context == ReticleContext.General)
            {
                settings.DefaultColor = Config.Bind(
                    "Colors and Opacity",
                    "DefaultColor",
                    "#FFFFFFFF",
                    ConfigUi(
                        "Default-state color in #RRGGBBAA format.",
                        "Colors and Opacity", "Default Color", ColorsSectionOrder, 0));
                settings.HostileColor = Config.Bind(
                    "Colors and Opacity",
                    "HostileColor",
                    "#E8583CFF",
                    ConfigUi(
                        "Hostile-target color in #RRGGBBAA format.",
                        "Colors and Opacity", "Hostile Color", ColorsSectionOrder, 10));
                settings.NonHostileColor = Config.Bind(
                    "Colors and Opacity",
                    "NonHostileColor",
                    "#8DD57AFF",
                    ConfigUi(
                        "Friendly and neutral-target color in #RRGGBBAA format.",
                        "Colors and Opacity", "Non-Hostile Color", ColorsSectionOrder, 20));
            }

            return settings;
        }

        private static ConfigDescription ConfigUi(
            string description,
            string displaySection,
            string displayName,
            int sectionOrder,
            int order,
            AcceptableValueBase acceptableValues = null)
        {
            return new ConfigDescription(
                description,
                acceptableValues,
                new Grailwright.Shared.ConfigRecoveryUiMetadata
                {
                    DisplaySection = displaySection,
                    DisplayName = displayName,
                    SectionOrder = sectionOrder,
                    Order = order
                });
        }

        private static ConfigDescription OpacityDescription(
            string text,
            string displaySection,
            string displayName,
            int sectionOrder,
            int order)
        {
            return ConfigUi(
                text,
                displaySection,
                displayName,
                sectionOrder,
                order,
                new AcceptableValueRange<float>(0f, 1f));
        }

        private void RegisterSettingHandlers()
        {
            _enabled.SettingChanged += OnBehaviorSettingChanged;
            _preset.SettingChanged += OnPresetSettingChanged;
            _magicDetection.SettingChanged += OnBehaviorSettingChanged;
            _useGeneralWhenHandsDown.SettingChanged += OnBehaviorSettingChanged;
            _bloodMagicCorpseReticleMode.SettingChanged += OnBehaviorSettingChanged;
            _bloodMagicRequireRelevantSpell.SettingChanged +=
                OnBehaviorSettingChanged;
            _bloodMagicUseQualityScale.SettingChanged +=
                OnBehaviorSettingChanged;
            _bloodMagicQualityCrosshairsEnabled.SettingChanged +=
                OnBehaviorSettingChanged;
            _bloodMagicMaximumQualityScale.SettingChanged +=
                OnBehaviorSettingChanged;
            _bloodMagicUsableCorpseColor.SettingChanged +=
                OnBehaviorSettingChanged;
            _sizeMode.SettingChanged += OnBehaviorSettingChanged;
            _textureFiltering.SettingChanged +=
                OnTextureFilteringSettingChanged;
            _baseSizePixels.SettingChanged += OnBehaviorSettingChanged;
            _showCenterDot.SettingChanged += OnBehaviorSettingChanged;
            _targetDetectionRangeMultiplier.SettingChanged +=
                OnTargetDetectionRangeSettingChanged;
            _defaultOpacity.SettingChanged += OnBehaviorSettingChanged;
            _hostileOpacity.SettingChanged += OnBehaviorSettingChanged;
            if (!ReferenceEquals(_nonHostileOpacity, _hostileOpacity))
            {
                _nonHostileOpacity.SettingChanged += OnBehaviorSettingChanged;
            }
            _mountedOpacityMultiplier.SettingChanged += OnBehaviorSettingChanged;
            _steelAndBoneHitMarkersEnabled.SettingChanged +=
                OnHitMarkerSettingChanged;
            _killingBlowOverlaysEnabled.SettingChanged +=
                OnBehaviorSettingChanged;
            _hitMarkerSizeMultiplier.SettingChanged += OnBehaviorSettingChanged;
            _hitMarkerDamageOverTimeSizeMultiplier.SettingChanged +=
                OnBehaviorSettingChanged;
            _killingBlowSizeMultiplier.SettingChanged +=
                OnBehaviorSettingChanged;
            _hitMarkerDurationMultiplier.SettingChanged += OnBehaviorSettingChanged;
            _killingBlowDurationMultiplier.SettingChanged +=
                OnBehaviorSettingChanged;
            _ambushIntegrityBackstabOverlayEnabled.SettingChanged +=
                OnBehaviorSettingChanged;
            _backstabReadyColor.SettingChanged += OnBehaviorSettingChanged;
            _interactionIconsEnabled.SettingChanged +=
                OnInteractionSettingChanged;
            _interactionIconScale.SettingChanged += OnBehaviorSettingChanged;
            _interactionIconOpacity.SettingChanged += OnBehaviorSettingChanged;
            _interactionCrosshairOpacity.SettingChanged +=
                OnBehaviorSettingChanged;
            _hideVanillaInteractionKeyPrompts.SettingChanged +=
                OnInteractionSettingChanged;
            _interactionTextVerticalOffset.SettingChanged +=
                OnInteractionSettingChanged;
            _showCrouchIndicator.SettingChanged += OnBehaviorSettingChanged;
            _crouchIndicatorOpacityMultiplier.SettingChanged += OnBehaviorSettingChanged;
            _crouchIndicatorVerticalOffset.SettingChanged +=
                OnBehaviorSettingChanged;
            _hideDefaultReticle.SettingChanged += OnBehaviorSettingChanged;
            if (!ReferenceEquals(_hideMeleeReticle, _hideDefaultReticle))
            {
                _hideMeleeReticle.SettingChanged += OnBehaviorSettingChanged;
            }
            if (!ReferenceEquals(_hideBowReticle, _hideDefaultReticle))
            {
                _hideBowReticle.SettingChanged += OnBehaviorSettingChanged;
            }
            if (!ReferenceEquals(_hideItemSpecificReticles, _hideDefaultReticle))
            {
                _hideItemSpecificReticles.SettingChanged += OnBehaviorSettingChanged;
            }

            RegisterContextHandlers(_general);
            RegisterContextHandlers(_bow);
            RegisterContextHandlers(_magic);
            RegisterContextHandlers(_bloodMagic);
        }

        private void RegisterContextHandlers(ContextSettings settings)
        {
            settings.SpriteFile.SettingChanged += OnSpriteSettingChanged;
            if (settings.ScaleMultiplier != null)
            {
                settings.ScaleMultiplier.SettingChanged += OnBehaviorSettingChanged;
            }

            if (settings.DefaultColor != null)
            {
                settings.DefaultColor.SettingChanged += OnBehaviorSettingChanged;
                settings.HostileColor.SettingChanged += OnBehaviorSettingChanged;
                settings.NonHostileColor.SettingChanged += OnBehaviorSettingChanged;
            }

        }

        private void UnregisterSettingHandlers()
        {
            Unsubscribe(_enabled, OnBehaviorSettingChanged);
            Unsubscribe(_preset, OnPresetSettingChanged);
            Unsubscribe(_magicDetection, OnBehaviorSettingChanged);
            Unsubscribe(_useGeneralWhenHandsDown, OnBehaviorSettingChanged);
            Unsubscribe(_bloodMagicCorpseReticleMode, OnBehaviorSettingChanged);
            Unsubscribe(_bloodMagicRequireRelevantSpell, OnBehaviorSettingChanged);
            Unsubscribe(_bloodMagicUseQualityScale, OnBehaviorSettingChanged);
            Unsubscribe(
                _bloodMagicQualityCrosshairsEnabled,
                OnBehaviorSettingChanged);
            Unsubscribe(_bloodMagicMaximumQualityScale, OnBehaviorSettingChanged);
            Unsubscribe(_bloodMagicUsableCorpseColor, OnBehaviorSettingChanged);
            Unsubscribe(_sizeMode, OnBehaviorSettingChanged);
            Unsubscribe(_textureFiltering, OnTextureFilteringSettingChanged);
            Unsubscribe(_baseSizePixels, OnBehaviorSettingChanged);
            Unsubscribe(_showCenterDot, OnBehaviorSettingChanged);
            Unsubscribe(
                _targetDetectionRangeMultiplier,
                OnTargetDetectionRangeSettingChanged);
            Unsubscribe(_defaultOpacity, OnBehaviorSettingChanged);
            Unsubscribe(_hostileOpacity, OnBehaviorSettingChanged);
            if (!ReferenceEquals(_nonHostileOpacity, _hostileOpacity))
            {
                Unsubscribe(_nonHostileOpacity, OnBehaviorSettingChanged);
            }
            Unsubscribe(_mountedOpacityMultiplier, OnBehaviorSettingChanged);
            Unsubscribe(
                _steelAndBoneHitMarkersEnabled,
                OnHitMarkerSettingChanged);
            Unsubscribe(_killingBlowOverlaysEnabled, OnBehaviorSettingChanged);
            Unsubscribe(_hitMarkerSizeMultiplier, OnBehaviorSettingChanged);
            Unsubscribe(
                _hitMarkerDamageOverTimeSizeMultiplier,
                OnBehaviorSettingChanged);
            Unsubscribe(_killingBlowSizeMultiplier, OnBehaviorSettingChanged);
            Unsubscribe(_hitMarkerDurationMultiplier, OnBehaviorSettingChanged);
            Unsubscribe(_killingBlowDurationMultiplier, OnBehaviorSettingChanged);
            Unsubscribe(
                _ambushIntegrityBackstabOverlayEnabled,
                OnBehaviorSettingChanged);
            Unsubscribe(_backstabReadyColor, OnBehaviorSettingChanged);
            Unsubscribe(_interactionIconsEnabled, OnInteractionSettingChanged);
            Unsubscribe(_interactionIconScale, OnBehaviorSettingChanged);
            Unsubscribe(_interactionIconOpacity, OnBehaviorSettingChanged);
            Unsubscribe(
                _interactionCrosshairOpacity,
                OnBehaviorSettingChanged);
            Unsubscribe(
                _hideVanillaInteractionKeyPrompts,
                OnInteractionSettingChanged);
            Unsubscribe(
                _interactionTextVerticalOffset,
                OnInteractionSettingChanged);
            Unsubscribe(_showCrouchIndicator, OnBehaviorSettingChanged);
            Unsubscribe(_crouchIndicatorOpacityMultiplier, OnBehaviorSettingChanged);
            Unsubscribe(_crouchIndicatorVerticalOffset, OnBehaviorSettingChanged);
            Unsubscribe(_hideDefaultReticle, OnBehaviorSettingChanged);
            if (!ReferenceEquals(_hideMeleeReticle, _hideDefaultReticle))
            {
                Unsubscribe(_hideMeleeReticle, OnBehaviorSettingChanged);
            }
            if (!ReferenceEquals(_hideBowReticle, _hideDefaultReticle))
            {
                Unsubscribe(_hideBowReticle, OnBehaviorSettingChanged);
            }
            if (!ReferenceEquals(_hideItemSpecificReticles, _hideDefaultReticle))
            {
                Unsubscribe(_hideItemSpecificReticles, OnBehaviorSettingChanged);
            }

            UnregisterContextHandlers(_general);
            UnregisterContextHandlers(_bow);
            UnregisterContextHandlers(_magic);
            UnregisterContextHandlers(_bloodMagic);
        }

        private void UnregisterContextHandlers(ContextSettings settings)
        {
            if (settings == null)
            {
                return;
            }

            Unsubscribe(settings.SpriteFile, OnSpriteSettingChanged);
            Unsubscribe(settings.ScaleMultiplier, OnBehaviorSettingChanged);

            if (settings.DefaultColor != null)
            {
                Unsubscribe(settings.DefaultColor, OnBehaviorSettingChanged);
                Unsubscribe(settings.HostileColor, OnBehaviorSettingChanged);
                Unsubscribe(settings.NonHostileColor, OnBehaviorSettingChanged);
            }
        }

        private static void Unsubscribe<T>(
            ConfigEntry<T> entry,
            EventHandler handler)
        {
            if (entry != null)
            {
                entry.SettingChanged -= handler;
            }
        }

        private void ApplyPreset(ReticlePreset preset)
        {
            ApplyReticleState();
            RefreshVanillaCrosshair();
        }

        private static ReticleMode ModeForPreset(
            ReticlePreset preset,
            ReticleContext context)
        {
            switch (preset)
            {
                case ReticlePreset.AlwaysVisible:
                    return ReticleMode.AlwaysVisibleSmart;
                case ReticlePreset.TargetOnly:
                    return ReticleMode.TargetOnlySmart;
                case ReticlePreset.CombatReady:
                    return context == ReticleContext.General
                        ? ReticleMode.TargetOnlySmart
                        : ReticleMode.AlwaysVisibleSmart;
                case ReticlePreset.HostilesOnly:
                    return ReticleMode.HostilesOnly;
                default:
                    return ReticleMode.AlwaysVisibleSmart;
            }
        }

        private void PatchGame()
        {
            Type crosshairPartType = RequireType(
                "Awaken.TG.Main.Heroes.Crosshair.CrosshairPart");
            Type heroCrosshairType = RequireType(
                "Awaken.TG.Main.Heroes.Crosshair.HeroCrosshair");
            Type heroRaycasterType = RequireType(
                "Awaken.TG.Main.Heroes.Combat.VCHeroRaycaster");
            Type targetType = RequireType(
                "Awaken.TG.Main.Heroes.Crosshair.CrosshairTargetType");
            Type heroType = RequireType(
                "Awaken.TG.Main.Heroes.Hero");
            Type itemType = RequireType(
                "Awaken.TG.Main.Heroes.Items.Item");
            Type equipmentSlotType = RequireType(
                "Awaken.TG.Main.Heroes.Items.EquipmentSlotType");
            Type inventoryExtensionsType = RequireType(
                "Awaken.TG.Main.Character.CharacterInventoryExtension");
            Type interactionViewType = RequireType(
                "Awaken.TG.Main.Heroes.Interactions.VHeroInteractionUI");
            Type containerUiType = RequireType(
                "Awaken.TG.Main.Locations.Containers.ContainerUI");
            _interactionKeyIconType = RequireType(
                "Awaken.TG.Main.Utility.UI.Keys.Components.KeyIcon");

            MethodInfo setActiveMethod = RequireMethod(
                crosshairPartType,
                "SetActive",
                new[] { typeof(bool) });
            MethodInfo initializedMethod = RequireMethod(
                heroCrosshairType,
                "OnFullyInitialized",
                Type.EmptyTypes);
            _targetChangedMethod = RequireMethod(
                heroCrosshairType,
                "OnPointingTowardsLocationWithHP",
                null);
            MethodInfo perspectiveChangedMethod = RequireMethod(
                heroCrosshairType,
                "HeroPerspectiveChanged",
                Type.EmptyTypes);
            MethodInfo equipmentSlotsChangedMethod = RequireMethod(
                heroCrosshairType,
                "SetCrosshairForEquipmentSlots",
                new[] { typeof(bool) });
            MethodInfo equipmentItemChangedMethod = RequireMethod(
                heroCrosshairType,
                "SetCrosshairForEquipmentItem",
                new[] { equipmentSlotType, itemType });
            MethodInfo crosshairSettingChangedMethod = RequireMethod(
                heroCrosshairType,
                "OnCrosshairSettingChanged",
                Type.EmptyTypes);
            MethodInfo raycasterAttachedMethod = RequireMethod(
                heroRaycasterType,
                "OnAttach",
                Type.EmptyTypes);
            MethodInfo raycasterDiscardingMethod = RequireMethod(
                heroRaycasterType,
                "OnDiscard",
                Type.EmptyTypes);
            _interactionFillInfoMethod = RequireMethod(
                interactionViewType,
                "FillInfo",
                Type.EmptyTypes);
            MethodInfo containerEnableMainViewMethod = RequireMethod(
                containerUiType,
                "EnableMainView",
                new[] { typeof(bool) });
            MethodInfo containerDiscardMethod = RequireMethod(
                containerUiType,
                "OnDiscard",
                new[] { typeof(bool) });
            _containerIsEmptyGetter = RequirePropertyGetter(
                containerUiType,
                "IsEmpty");
            _containerIsIllegalGetter = RequirePropertyGetter(
                containerUiType,
                "IsIllegal");

            _refreshCrosshairMethod = RequireMethod(
                heroCrosshairType,
                "Refresh",
                Type.EmptyTypes);
            _getMainViewMethod = RequirePropertyGetter(crosshairPartType, "MainView");
            _getCurrentLocationTypeMethod = RequirePropertyGetter(
                heroCrosshairType,
                "CurrentLocationType");
            _getHeroMethod = RequirePropertyGetter(heroCrosshairType, "Hero");
            _getHeroItemsMethod = RequirePropertyGetter(heroType, "HeroItems");
            _mainHandItemGetter = OptionalPropertyGetter(heroType, "MainHandItem");
            _offHandItemGetter = OptionalPropertyGetter(heroType, "OffHandItem");
            _weaponsVisibleGetter = RequirePropertyGetter(
                heroType,
                "WeaponsVisible");
            _mountedGetter = OptionalPropertyGetter(heroType, "Mounted");
            _equippedItemMethod = RequireStaticMethod(
                inventoryExtensionsType,
                "EquippedItem",
                2);
            _isRangedGetter = RequirePropertyGetter(itemType, "IsRanged");
            _isMagicGetter = RequirePropertyGetter(itemType, "IsMagic");
            _isCastMagicGetter = RequirePropertyGetter(itemType, "IsCastMagic");
            _allEquipmentSlotsField = RequireField(equipmentSlotType, "All");
            _npcDetectionMaxDistanceField = RequireField(
                heroRaycasterType,
                "npcDetectionMaxDistance");
            _defaultTargetType = RequireStaticField(targetType, "Default");
            _hostileTargetType = RequireStaticField(targetType, "Hostile");
            _nonHostileTargetType = RequireStaticField(targetType, "NonHostile");
            _loadImageMethod = ResolveLoadImageMethod();

            _harmony = new Harmony(PluginGuid);
            _harmony.Patch(
                setActiveMethod,
                new HarmonyMethod(
                    typeof(DishonoredDynamicCrosshairPatches),
                    nameof(DishonoredDynamicCrosshairPatches.CrosshairPartSetActivePrefix)),
                new HarmonyMethod(
                    typeof(DishonoredDynamicCrosshairPatches),
                    nameof(DishonoredDynamicCrosshairPatches.CrosshairPartSetActivePostfix)));
            _harmony.Patch(
                initializedMethod,
                postfix: new HarmonyMethod(
                    typeof(DishonoredDynamicCrosshairPatches),
                    nameof(DishonoredDynamicCrosshairPatches.HeroCrosshairInitializedPostfix)));
            _harmony.Patch(
                _targetChangedMethod,
                postfix: new HarmonyMethod(
                    typeof(DishonoredDynamicCrosshairPatches),
                    nameof(DishonoredDynamicCrosshairPatches.TargetChangedPostfix)));
            _harmony.Patch(
                perspectiveChangedMethod,
                postfix: new HarmonyMethod(
                    typeof(DishonoredDynamicCrosshairPatches),
                    nameof(DishonoredDynamicCrosshairPatches.PerspectiveChangedPostfix)));
            _harmony.Patch(
                equipmentSlotsChangedMethod,
                postfix: new HarmonyMethod(
                    typeof(DishonoredDynamicCrosshairPatches),
                    nameof(DishonoredDynamicCrosshairPatches.EquipmentChangedPostfix)));
            _harmony.Patch(
                equipmentItemChangedMethod,
                postfix: new HarmonyMethod(
                    typeof(DishonoredDynamicCrosshairPatches),
                    nameof(DishonoredDynamicCrosshairPatches.EquipmentChangedPostfix)));
            _harmony.Patch(
                crosshairSettingChangedMethod,
                postfix: new HarmonyMethod(
                    typeof(DishonoredDynamicCrosshairPatches),
                    nameof(DishonoredDynamicCrosshairPatches.EquipmentChangedPostfix)));
            _harmony.Patch(
                _refreshCrosshairMethod,
                postfix: new HarmonyMethod(
                    typeof(DishonoredDynamicCrosshairPatches),
                    nameof(DishonoredDynamicCrosshairPatches.CrosshairRefreshedPostfix)));
            _harmony.Patch(
                raycasterAttachedMethod,
                postfix: new HarmonyMethod(
                    typeof(DishonoredDynamicCrosshairPatches),
                    nameof(DishonoredDynamicCrosshairPatches.HeroRaycasterAttachedPostfix)));
            _harmony.Patch(
                raycasterDiscardingMethod,
                prefix: new HarmonyMethod(
                    typeof(DishonoredDynamicCrosshairPatches),
                    nameof(DishonoredDynamicCrosshairPatches.HeroRaycasterDiscardingPrefix)));
            _harmony.Patch(
                _interactionFillInfoMethod,
                postfix: new HarmonyMethod(
                    typeof(DishonoredDynamicCrosshairPatches),
                    nameof(DishonoredDynamicCrosshairPatches.InteractionViewFilledPostfix)));
            _harmony.Patch(
                containerEnableMainViewMethod,
                postfix: new HarmonyMethod(
                    typeof(DishonoredDynamicCrosshairPatches),
                    nameof(DishonoredDynamicCrosshairPatches.QuickLootOpenedPostfix)));
            _harmony.Patch(
                containerDiscardMethod,
                prefix: new HarmonyMethod(
                    typeof(DishonoredDynamicCrosshairPatches),
                    nameof(DishonoredDynamicCrosshairPatches.QuickLootDiscardingPrefix)));
        }

        internal void FilterVanillaPartActivation(object part, ref bool active)
        {
            if (!_enabled.Value || part == null)
            {
                return;
            }

            string partName = part.GetType().Name;
            if (partName == "CrouchCrosshairPart")
            {
                return;
            }

            if ((partName == "DefaultCrosshairPart" && _hideDefaultReticle.Value)
                || (partName == "MeleeCrosshairPart" && _hideMeleeReticle.Value)
                || (partName == "BowCrosshairPart" && _hideBowReticle.Value)
                || (partName == "CustomCrosshairPart"
                    && _hideItemSpecificReticles.Value))
            {
                active = false;
            }
        }

        internal void ObserveCrosshairPart(object part)
        {
            if (part == null || _getMainViewMethod == null)
            {
                return;
            }

            try
            {
                Component mainView = _getMainViewMethod.Invoke(part, null) as Component;
                if (mainView == null)
                {
                    return;
                }

                if (part.GetType().Name == "CrouchCrosshairPart")
                {
                    AttachCrouchIndicator(mainView);
                }

                if (mainView.transform.parent != null)
                {
                    EnsureReticle(mainView.transform.parent);
                }
            }
            catch (Exception exception)
            {
                if (!_mainViewFailureLogged)
                {
                    _mainViewFailureLogged = true;
                    Logger.LogWarning(
                        "Could not attach to the crosshair UI: " + exception.Message);
                }
            }
        }

        internal void OnHeroCrosshairInitialized(object heroCrosshair)
        {
            _heroCrosshair = heroCrosshair;
            ApplyReticleState();
        }

        internal void OnTargetChanged(
            object heroCrosshair,
            object targetLocation)
        {
            _heroCrosshair = heroCrosshair;
            _currentTargetLocation = targetLocation;
            ApplyReticleState(
                ReadCurrentContext(),
                targetLocation == null
                    ? TargetState.Default
                    : ReadCurrentTargetState());
        }

        internal void OnHeroRaycasterAttached(object heroRaycaster)
        {
            if (heroRaycaster == null)
            {
                return;
            }

            RestoreTargetDetectionRange();
            _heroRaycaster = heroRaycaster;

            try
            {
                _originalNpcDetectionMaxDistance = Convert.ToSingle(
                    _npcDetectionMaxDistanceField.GetValue(heroRaycaster));
                _hasOriginalNpcDetectionMaxDistance = true;
                ApplyTargetDetectionRange();
            }
            catch (Exception exception)
            {
                LogRaycasterRangeFailure(
                    "Could not apply the NPC target-detection range multiplier: ",
                    exception);
            }
        }

        internal void OnHeroRaycasterDiscarding(object heroRaycaster)
        {
            if (ReferenceEquals(_heroRaycaster, heroRaycaster))
            {
                RestoreTargetDetectionRange();
            }
        }

        internal void OnInteractionViewFilled(object interactionView)
        {
            if (interactionView == null)
            {
                return;
            }

            ApplyInteractionPromptLayout(interactionView);
            SuppressInteractionKeyPrompts(interactionView);

            try
            {
                object target = ReadReflectedProperty(
                    interactionView,
                    "Target");
                object targetVisible = ReadReflectedProperty(target, "Visible");
                if (targetVisible is bool && !(bool)targetVisible)
                {
                    if (_currentInteractionIsSummonCommandPreview)
                    {
                        BeginSummonCommandPreviewHandoff(
                            _currentInteractionIconKind);
                    }
                    _currentInteractionView = interactionView as Component;
                    _currentInteractionTarget = null;
                    _currentInteractionIconKind = InteractionIconKind.None;
                    _currentInteractionIsIllegal = false;
                    _currentInteractionIsHold = false;
                    _currentInteractionIsSummonCommandPreview = false;
                    ApplyReticleState();
                    return;
                }
                object interactable = ReadReflectedProperty(
                    target,
                    "Interactable");
                object hero = ReadReflectedProperty(target, "ParentModel");
                object action = InvokeSingleArgumentMethod(
                    interactable,
                    "DefaultAction",
                    hero);
                if (action == null)
                {
                    FieldInfo actionField = AccessTools.Field(
                        target.GetType(),
                        "action");
                    action = actionField == null
                        ? null
                        : actionField.GetValue(target);
                }

                bool locked = HasLockedAction(interactable, hero, action);
                bool illegal = !locked && IsIllegalInteraction(target, action);
                InteractionIconKind iconKind = locked
                    ? InteractionIconKind.Lockpick
                    : illegal
                        ? InteractionIconKind.Hand
                        : ClassifyInteractionAction(action);

                _currentInteractionView = interactionView as Component;
                _currentInteractionTarget = target;
                _currentInteractionIconKind = iconKind;
                _currentInteractionIsIllegal = illegal;
                _currentInteractionIsHold = IsTypeOrBaseNamed(
                    target,
                    "HeroInteractionHoldUI");
                _currentInteractionIsSummonCommandPreview =
                    IsSummonCommandAction(action);
                ApplyHoldToStealPromptText(interactionView);
                ApplyReticleState();
            }
            catch (Exception exception)
            {
                if (_currentInteractionIsSummonCommandPreview)
                {
                    BeginSummonCommandPreviewHandoff(
                        _currentInteractionIconKind);
                }
                _currentInteractionView = null;
                _currentInteractionTarget = null;
                _currentInteractionIconKind = InteractionIconKind.None;
                _currentInteractionIsIllegal = false;
                _currentInteractionIsHold = false;
                _currentInteractionIsSummonCommandPreview = false;
                ApplyReticleState();

                if (!_interactionReadFailureLogged)
                {
                    _interactionReadFailureLogged = true;
                    Exception cause = exception is TargetInvocationException
                        && exception.InnerException != null
                            ? exception.InnerException
                            : exception;
                    Logger.LogWarning(
                        "Could not read the current interaction action: "
                        + cause.Message);
                }
            }
        }

        internal void OnQuickLootOpened(object containerUi)
        {
            _quickLootContainer = containerUi;
            RefreshQuickLootState(true);
        }

        internal void OnQuickLootDiscarding(object containerUi)
        {
            if (!ReferenceEquals(_quickLootContainer, containerUi))
            {
                return;
            }

            _quickLootContainer = null;
            _quickLootHasItems = false;
            _quickLootIsIllegal = false;
            ApplyReticleState();
        }

        private void RefreshQuickLootState(bool forceApply = false)
        {
            if (_quickLootContainer == null
                || _containerIsEmptyGetter == null
                || _containerIsIllegalGetter == null)
            {
                return;
            }

            try
            {
                bool hasItems = !(bool)_containerIsEmptyGetter.Invoke(
                    _quickLootContainer,
                    null);
                bool illegal = (bool)_containerIsIllegalGetter.Invoke(
                    _quickLootContainer,
                    null);
                if (!forceApply
                    && hasItems == _quickLootHasItems
                    && illegal == _quickLootIsIllegal)
                {
                    return;
                }

                _quickLootHasItems = hasItems;
                _quickLootIsIllegal = illegal;
                ApplyReticleState();
            }
            catch (Exception exception)
            {
                _quickLootContainer = null;
                _quickLootHasItems = false;
                _quickLootIsIllegal = false;
                ApplyReticleState();

                if (!_quickLootReadFailureLogged)
                {
                    _quickLootReadFailureLogged = true;
                    Exception cause = exception is TargetInvocationException
                        && exception.InnerException != null
                            ? exception.InnerException
                            : exception;
                    Logger.LogWarning(
                        "Could not read the current quick-loot container: "
                        + cause.Message);
                }
            }
        }

        private static object ReadReflectedProperty(
            object instance,
            string propertyName)
        {
            if (instance == null)
            {
                return null;
            }

            MethodInfo getter = AccessTools.PropertyGetter(
                instance.GetType(),
                propertyName);
            return getter == null ? null : getter.Invoke(instance, null);
        }

        private static object InvokeSingleArgumentMethod(
            object instance,
            string methodName,
            object argument)
        {
            if (instance == null)
            {
                return null;
            }

            MethodInfo method = AccessTools.Method(instance.GetType(), methodName);
            return method == null
                ? null
                : method.Invoke(instance, new[] { argument });
        }

        private static bool HasLockedAction(
            object interactable,
            object hero,
            object selectedAction)
        {
            if (IsLockedAction(selectedAction))
            {
                return true;
            }

            IEnumerable actions = InvokeSingleArgumentMethod(
                interactable,
                "AvailableActions",
                hero) as IEnumerable;
            if (actions == null)
            {
                return false;
            }

            foreach (object action in actions)
            {
                if (IsLockedAction(action))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsLockedAction(object action)
        {
            if (!IsTypeOrBaseNamed(action, "LockAction"))
            {
                return false;
            }

            object locked = ReadReflectedProperty(action, "Locked");
            return locked is bool && (bool)locked;
        }

        private static bool IsIllegalInteraction(object target, object action)
        {
            if (target != null
                && (target.GetType().Name == "HeroIllegalInteractionUI"
                    || target.GetType().Name.IndexOf(
                        "Pickpocket",
                        StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return true;
            }

            object illegal = ReadReflectedProperty(action, "IsIllegal");
            return illegal is bool && (bool)illegal;
        }

        private static InteractionIconKind ClassifyInteractionAction(
            object action)
        {
            if (action == null)
            {
                return InteractionIconKind.None;
            }

            if (IsTypeOrBaseNamed(action, "ToolInteractAction"))
            {
                object requiredTool = ReadReflectedProperty(
                    action,
                    "RequiredToolType");
                object enumName = ReadReflectedProperty(
                    requiredTool,
                    "EnumName");
                string toolName = enumName as string;
                if (string.IsNullOrEmpty(toolName) && requiredTool != null)
                {
                    toolName = requiredTool.ToString();
                }
                switch (toolName)
                {
                    case "Mining":
                        return InteractionIconKind.Mining;
                    case "Lumbering":
                        return InteractionIconKind.Lumbering;
                    case "Digging":
                        return InteractionIconKind.Digging;
                    case "Fishing":
                        return InteractionIconKind.Fishing;
                    default:
                        return InteractionIconKind.Hand;
                }
            }

            if (IsTypeOrBaseNamed(action, "WaterFishingAction"))
            {
                return InteractionIconKind.Fishing;
            }
            if (IsTypeOrBaseNamed(action, "ReadAction"))
            {
                return InteractionIconKind.Read;
            }
            if (IsTypeOrBaseNamed(action, "DialogueAction"))
            {
                return InteractionIconKind.Talk;
            }
            if (IsTypeOrBaseNamed(action, "SummonCommandAction"))
            {
                object feedbackOnly = ReadReflectedProperty(
                    action,
                    "IsFeedbackOnly");
                if (feedbackOnly is bool && (bool)feedbackOnly)
                {
                    return InteractionIconKind.None;
                }
                object actionName = ReadReflectedProperty(
                    action,
                    "DefaultActionName");
                if (String.Equals(
                        actionName as string,
                        "Attack",
                        StringComparison.OrdinalIgnoreCase)
                    || String.Equals(
                        actionName as string,
                        "Swarm",
                        StringComparison.OrdinalIgnoreCase)
                    || String.Equals(
                        actionName as string,
                        "Hunt",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return InteractionIconKind.Attack;
                }
                if (String.Equals(
                    actionName as string,
                    "Raise All",
                    StringComparison.OrdinalIgnoreCase))
                {
                    return InteractionIconKind.RaiseAll;
                }
                if (String.Equals(
                        actionName as string,
                        "Hold",
                        StringComparison.OrdinalIgnoreCase)
                    || String.Equals(
                        actionName as string,
                        "Hold All",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return InteractionIconKind.Hold;
                }
                if (String.Equals(
                        actionName as string,
                        "Follow",
                        StringComparison.OrdinalIgnoreCase)
                    || String.Equals(
                        actionName as string,
                        "Follow All",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return InteractionIconKind.Follow;
                }
                string commandText = actionName as string;
                if (!string.IsNullOrEmpty(commandText)
                    && commandText.StartsWith(
                        "Behavior:",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return InteractionIconKind.Behavior;
                }
                return InteractionIconKind.Hand;
            }
            if (IsTypeOrBaseNamed(action, "BedElement"))
            {
                return InteractionIconKind.Rest;
            }
            if (IsTypeOrBaseNamed(action, "MountAction"))
            {
                return InteractionIconKind.Mount;
            }
            if (IsTypeOrBaseNamed(action, "StartFireplaceBaseAction"))
            {
                return InteractionIconKind.Campfire;
            }

            return InteractionIconKind.Hand;
        }

        private static bool IsSummonCommandAction(object action)
        {
            return action != null
                && IsTypeOrBaseNamed(action, "SummonCommandAction");
        }

        private static bool IsTypeOrBaseNamed(object instance, string typeName)
        {
            for (Type type = instance == null ? null : instance.GetType();
                type != null;
                type = type.BaseType)
            {
                if (type.Name == typeName)
                {
                    return true;
                }
            }

            return false;
        }

        private void ApplyHoldToStealPromptText(object interactionView)
        {
            if (!_currentInteractionIsIllegal || !_currentInteractionIsHold)
            {
                return;
            }

            FieldInfo actionFrameField = AccessTools.Field(
                interactionView.GetType(),
                "actionFrame");
            object actionFrame = actionFrameField == null
                ? null
                : actionFrameField.GetValue(interactionView);
            FieldInfo frameTextField = actionFrame == null
                ? null
                : AccessTools.Field(actionFrame.GetType(), "frameText");
            object frameText = frameTextField == null
                ? null
                : frameTextField.GetValue(actionFrame);
            PropertyInfo textProperty = frameText == null
                ? null
                : AccessTools.Property(frameText.GetType(), "text");
            string currentText = textProperty == null
                ? null
                : textProperty.GetValue(frameText, null) as string;
            if (string.Equals(
                currentText == null ? null : currentText.Trim(),
                "Steal",
                StringComparison.OrdinalIgnoreCase))
            {
                textProperty.SetValue(frameText, "Hold to Steal", null);
            }
        }

        private void SuppressInteractionKeyPrompts(object interactionView)
        {
            if (_enabled == null
                || !_enabled.Value
                || _hideVanillaInteractionKeyPrompts == null
                || !_hideVanillaInteractionKeyPrompts.Value)
            {
                return;
            }

            string[] frameNames =
            {
                "nameFrame",
                "actionFrame",
                "infoFrame1",
                "infoFrame2"
            };
            foreach (string frameName in frameNames)
            {
                FieldInfo frameField = AccessTools.Field(
                    interactionView.GetType(),
                    frameName);
                object frame = frameField == null
                    ? null
                    : frameField.GetValue(interactionView);
                FieldInfo buttonParentField = frame == null
                    ? null
                    : AccessTools.Field(frame.GetType(), "buttonParent");
                GameObject buttonParent = buttonParentField == null
                    ? null
                    : buttonParentField.GetValue(frame) as GameObject;
                if (buttonParent != null)
                {
                    SetInteractionKeyGlyphsEnabled(buttonParent, false);
                    buttonParent.SetActive(false);
                }
            }
        }

        private void ApplyInteractionPromptLayout(object interactionView)
        {
            Component view = interactionView as Component;
            RectTransform rect = view == null
                ? null
                : view.transform as RectTransform;
            if (rect == null)
            {
                return;
            }

            if (_interactionPromptRect != rect)
            {
                RestoreInteractionPromptLayout();
                _interactionPromptRect = rect;
                _originalInteractionPromptAnchoredPosition =
                    rect.anchoredPosition;
                _hasOriginalInteractionPromptAnchoredPosition = true;
            }

            float verticalOffset = _enabled != null
                && _enabled.Value
                && _interactionTextVerticalOffset != null
                    ? _interactionTextVerticalOffset.Value
                    : 0f;
            rect.anchoredPosition =
                _originalInteractionPromptAnchoredPosition
                + Vector2.down * verticalOffset;
        }

        private void RestoreInteractionPromptLayout()
        {
            if (_interactionPromptRect != null
                && _hasOriginalInteractionPromptAnchoredPosition)
            {
                _interactionPromptRect.anchoredPosition =
                    _originalInteractionPromptAnchoredPosition;
            }

            _interactionPromptRect = null;
            _hasOriginalInteractionPromptAnchoredPosition = false;
        }

        private void RestoreInteractionKeyPrompts(object interactionView)
        {
            if (interactionView == null)
            {
                return;
            }

            string[] frameNames =
            {
                "nameFrame",
                "actionFrame",
                "infoFrame1",
                "infoFrame2"
            };
            foreach (string frameName in frameNames)
            {
                FieldInfo frameField = AccessTools.Field(
                    interactionView.GetType(),
                    frameName);
                object frame = frameField == null
                    ? null
                    : frameField.GetValue(interactionView);
                FieldInfo buttonParentField = frame == null
                    ? null
                    : AccessTools.Field(frame.GetType(), "buttonParent");
                GameObject buttonParent = buttonParentField == null
                    ? null
                    : buttonParentField.GetValue(frame) as GameObject;
                if (buttonParent != null)
                {
                    SetInteractionKeyGlyphsEnabled(buttonParent, true);
                }
            }
        }

        private void SetInteractionKeyGlyphsEnabled(
            GameObject buttonParent,
            bool enabled)
        {
            if (buttonParent == null || _interactionKeyIconType == null)
            {
                return;
            }

            Component[] keyIcons = buttonParent.GetComponentsInChildren(
                _interactionKeyIconType,
                true);
            foreach (Component keyIcon in keyIcons)
            {
                if (enabled)
                {
                    MethodInfo refreshIcons = AccessTools.Method(
                        keyIcon.GetType(),
                        "RefreshIcons");
                    if (refreshIcons != null)
                    {
                        refreshIcons.Invoke(keyIcon, null);
                    }
                }

                SetReflectedGraphicEnabled(keyIcon, "icon", enabled);
                SetReflectedGraphicEnabled(
                    keyIcon,
                    "additionalImage",
                    enabled);
                SetReflectedGraphicEnabled(keyIcon, "text", enabled);
            }
        }

        private static void SetReflectedGraphicEnabled(
            Component owner,
            string fieldName,
            bool enabled)
        {
            FieldInfo field = owner == null
                ? null
                : AccessTools.Field(owner.GetType(), fieldName);
            Behaviour graphic = field == null
                ? null
                : field.GetValue(owner) as Behaviour;
            if (graphic != null)
            {
                graphic.enabled = enabled;
            }
        }

        private void RefreshInteractionPromptView()
        {
            if (_currentInteractionView == null
                || _interactionFillInfoMethod == null)
            {
                return;
            }

            try
            {
                _interactionFillInfoMethod.Invoke(
                    _currentInteractionView,
                    null);
                if (_enabled == null
                    || !_enabled.Value
                    || _hideVanillaInteractionKeyPrompts == null
                    || !_hideVanillaInteractionKeyPrompts.Value)
                {
                    RestoreInteractionKeyPrompts(_currentInteractionView);
                }
            }
            catch (Exception exception)
            {
                Logger.LogWarning(
                    "Could not refresh the vanilla interaction prompt: "
                    + exception.Message);
            }
        }

        internal void OnCrosshairChanged(object heroCrosshair)
        {
            _heroCrosshair = heroCrosshair;
            ApplyReticleState();
        }

        internal void OnPerspectiveChanged(object heroCrosshair)
        {
            _heroCrosshair = heroCrosshair;
            ApplyReticleLayout(ReadCurrentContext());
            ApplyReticleState();
        }

        private void EnsureReticle(Transform parent)
        {
            if (parent == null)
            {
                return;
            }

            if (_reticleObject != null && _crosshairParent == parent)
            {
                _reticleRect.SetAsLastSibling();
                return;
            }

            DestroyReticleObject();
            _crosshairParent = parent;

            _reticleObject = new GameObject(
                "DishonoredDynamicCrosshair",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            _reticleObject.hideFlags = HideFlags.DontSave;
            _reticleObject.layer = parent.gameObject.layer;

            _reticleRect = _reticleObject.GetComponent<RectTransform>();
            _reticleRect.SetParent(parent, false);
            _reticleRect.anchorMin = new Vector2(0.5f, 0.5f);
            _reticleRect.anchorMax = new Vector2(0.5f, 0.5f);
            _reticleRect.pivot = new Vector2(0.5f, 0.5f);

            _reticleImage = _reticleObject.GetComponent<Image>();
            _reticleImage.raycastTarget = false;
            _reticleImage.preserveAspect = true;
            _reticleImage.type = Image.Type.Simple;
            _dotImage = CreateHitMarkerOverlayImage(
                _reticleObject.transform,
                "DishonoredCenterDot");
            _stealthEyeImage = CreateHitMarkerOverlayImage(
                _reticleObject.transform,
                "DishonoredStealthEye");
            _stealthPupilImage = CreateHitMarkerOverlayImage(
                _reticleObject.transform,
                "DishonoredStealthPupil");
            _interactionIconImage = CreateHitMarkerOverlayImage(
                _reticleObject.transform,
                "DishonoredInteractionIcon");
            _interactionIconRect = _interactionIconImage.rectTransform;
            _interactionIconRect.anchorMin = new Vector2(0.5f, 0.5f);
            _interactionIconRect.anchorMax = new Vector2(0.5f, 0.5f);
            _interactionIconRect.pivot = new Vector2(0.5f, 0.5f);
            _interactionIconRect.anchoredPosition = Vector2.zero;
            _interactionIconRect.sizeDelta = Vector2.zero;
            _hitMarkerImage = CreateHitMarkerOverlayImage(
                _reticleObject.transform,
                "DishonoredHitMarkerBase");
            _hitMarkerRootRect = _hitMarkerImage.rectTransform;
            _hitMarkerRootRect.anchorMin = new Vector2(0.5f, 0.5f);
            _hitMarkerRootRect.anchorMax = new Vector2(0.5f, 0.5f);
            _hitMarkerRootRect.pivot = new Vector2(0.5f, 0.5f);
            _hitMarkerRootRect.anchoredPosition = Vector2.zero;
            _hitMarkerRootRect.sizeDelta = Vector2.zero;
            _directHitMarkerImage = CreateHitMarkerOverlayImage(
                _hitMarkerRootRect,
                "DishonoredDirectHitMarkerOverlay");
            _weakSpotHitMarkerImage = CreateHitMarkerOverlayImage(
                _hitMarkerRootRect,
                "DishonoredWeakSpotHitMarkerOverlay");
            _criticalHitMarkerImage = CreateHitMarkerOverlayImage(
                _hitMarkerRootRect,
                "DishonoredCriticalHitMarkerOverlay");
            _killingBlowHitMarkerImage = CreateHitMarkerOverlayImage(
                _hitMarkerRootRect,
                "DishonoredKillingBlowHitMarkerOverlay");
            _killingBlowHitMarkerImage.transform.SetAsLastSibling();
            _backstabReadyOverlayImage = CreateHitMarkerOverlayImage(
                _reticleObject.transform,
                "DishonoredBackstabReadyOverlay");
            _backstabReadyOverlayImage.transform.SetAsLastSibling();
            _executionPreviewBaseImage = CreateHitMarkerOverlayImage(
                _reticleObject.transform,
                "DishonoredExecutionPreviewBase");
            _executionPreviewRect = _executionPreviewBaseImage.rectTransform;
            _executionPreviewRect.anchorMin = new Vector2(0.5f, 0.5f);
            _executionPreviewRect.anchorMax = new Vector2(0.5f, 0.5f);
            _executionPreviewRect.pivot = new Vector2(0.5f, 0.5f);
            _executionPreviewRect.anchoredPosition = Vector2.zero;
            _executionPreviewRect.sizeDelta = Vector2.zero;
            _executionPreviewImage = CreateHitMarkerOverlayImage(
                _executionPreviewRect,
                "DishonoredExecutionPreviewOverlay");
            _executionPreviewBaseImage.transform.SetAsLastSibling();

            ApplyReticleState();
        }

        private static Image CreateHitMarkerOverlayImage(
            Transform parent,
            string name)
        {
            GameObject overlayObject = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            overlayObject.hideFlags = HideFlags.DontSave;
            overlayObject.layer = parent.gameObject.layer;

            RectTransform rect = overlayObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;

            Image image = overlayObject.GetComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.type = Image.Type.Simple;
            image.enabled = false;
            return image;
        }

        private void ApplyReticleLayout(ReticleContext context)
        {
            if (_reticleRect == null)
            {
                return;
            }

            ContextSettings settings = SettingsFor(context);
            float baseSize = Mathf.Clamp(_baseSizePixels.Value, 4f, 256f);
            float generalScale = 1f;
            float magicScale = 1f;
            float contextScale = 1f;
            float scale = generalScale;
            float bloodMagicQualityScale = 1f;

            if (context == ReticleContext.BloodMagic)
            {
                contextScale = ContextScale(settings);
                scale *= contextScale;

                bloodMagicQualityScale = GetBloodMagicQualityScale();
                scale *= bloodMagicQualityScale;
            }
            else if (context != ReticleContext.General)
            {
                contextScale = ContextScale(settings);
                scale *= contextScale;
            }

            float canvasScaleFactor = GetCanvasScaleFactor();
            float unitConversion = GetSizeUnitConversion(canvasScaleFactor);
            float finalSize = baseSize * scale * unitConversion;

            _reticleRect.sizeDelta = new Vector2(finalSize, finalSize);
            _reticleRect.localScale = Vector3.one;
            _reticleRect.anchoredPosition = Vector2.zero;
            _reticleRect.localRotation = Quaternion.identity;
            _reticleRect.SetAsLastSibling();
            _lastCanvasScaleFactor = canvasScaleFactor;
            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
            _currentBloodMagicQualityScale = context == ReticleContext.BloodMagic
                ? bloodMagicQualityScale
                : 1f;

            LogDiagnostics(
                context,
                baseSize,
                generalScale,
                magicScale,
                contextScale,
                bloodMagicQualityScale,
                scale,
                unitConversion,
                finalSize,
                canvasScaleFactor);
        }

        private static float ContextScale(ContextSettings settings)
        {
            return settings == null || settings.ScaleMultiplier == null
                ? 1f
                : Mathf.Clamp(settings.ScaleMultiplier.Value, 0.1f, 10f);
        }

        private void LogDiagnostics(
            ReticleContext context,
            float baseSize,
            float generalScale,
            float magicScale,
            float bloodMagicScale,
            float qualityScale,
            float finalScale,
            float unitConversion,
            float finalSize,
            float canvasScaleFactor)
        {
            if (_diagnostics == null || !_diagnostics.Value)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (now < _nextDiagnosticLogTime)
            {
                return;
            }

            _nextDiagnosticLogTime = now + 1f;

            Logger.LogInfo(
                "Reticle diagnostics: context="
                + context.ToString()
                + "; targetState=" + _currentTargetState.ToString()
                + "; interaction=" + CurrentInteractionIconKind().ToString()
                + "; interactionIllegal=" + CurrentInteractionIsIllegal().ToString()
                + "; hitMarker=" + IsHitMarkerActive().ToString()
                + "; backstabReady=" + _currentBackstabReady.ToString()
                + "; bloodMagicState="
                + ((BloodMagicFocusedCorpseState)_lastBloodMagicCorpseState).ToString()
                + "; bloodMagicTier=" + _lastBloodMagicCorpseQualityTier.ToString(CultureInfo.InvariantCulture)
                + "; corpseQuality=" + _lastBloodMagicCorpseQuality01.ToString("0.###", CultureInfo.InvariantCulture)
                + "; soulTargetActive=" + _lastSoulSalvageTargetActive.ToString()
                + "; soulTier=" + _lastSoulSalvageQualityTier.ToString(CultureInfo.InvariantCulture)
                + "; soulQuality=" + _lastSoulSalvageQuality01.ToString("0.###", CultureInfo.InvariantCulture)
                + "; soulHover=" + ((HeavySoulRendHoverState)_lastHeavySoulRendHoverState).ToString()
                + "; qualityVisualT=" + GetBloodMagicQualityVisualT().ToString("0.###", CultureInfo.InvariantCulture)
                + "; qualityDeadZone=" + GetBloodMagicQualityDeadZone().ToString("0.###", CultureInfo.InvariantCulture)
                + "; qualityCurveExponent=" + GetBloodMagicQualityCurveExponent().ToString("0.###", CultureInfo.InvariantCulture)
                + "; generalScale=" + generalScale.ToString("0.###", CultureInfo.InvariantCulture)
                + "; magicScale=" + magicScale.ToString("0.###", CultureInfo.InvariantCulture)
                + "; bloodMagicScale=" + bloodMagicScale.ToString("0.###", CultureInfo.InvariantCulture)
                + "; qualityScale=" + qualityScale.ToString("0.###", CultureInfo.InvariantCulture)
                + "; finalScale=" + finalScale.ToString("0.###", CultureInfo.InvariantCulture)
                + "; baseSize=" + baseSize.ToString("0.###", CultureInfo.InvariantCulture)
                + "; unitConversion=" + unitConversion.ToString("0.###", CultureInfo.InvariantCulture)
                + "; finalSize=" + finalSize.ToString("0.###", CultureInfo.InvariantCulture)
                + "; canvasScaleFactor=" + canvasScaleFactor.ToString("0.###", CultureInfo.InvariantCulture)
                + ".");
        }

        private float GetCanvasScaleFactor()
        {
            if (_reticleRect == null)
            {
                return 1f;
            }

            Canvas canvas = _reticleRect.GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                return 1f;
            }

            Canvas rootCanvas = canvas.rootCanvas;
            float scaleFactor = rootCanvas != null
                ? rootCanvas.scaleFactor
                : canvas.scaleFactor;
            return scaleFactor > 0.0001f ? scaleFactor : 1f;
        }

        private float GetSizeUnitConversion(float canvasScaleFactor)
        {
            if (_sizeMode.Value == ReticleSizeMode.UIUnits)
            {
                return 1f;
            }

            float physicalPixelConversion = 1f / canvasScaleFactor;
            if (_sizeMode.Value == ReticleSizeMode.Reference1440p)
            {
                float screenHeight = Mathf.Max(Screen.height, 1);
                return physicalPixelConversion
                    * screenHeight
                    / ReferenceScreenHeight;
            }

            return physicalPixelConversion;
        }

        private void ApplyReticleState()
        {
            ApplyReticleState(ReadCurrentContext());
        }

        private void ApplyReticleState(ReticleContext context)
        {
            ApplyReticleState(context, ReadCurrentTargetState());
        }

        private void ApplyReticleState(
            ReticleContext context,
            TargetState targetState)
        {
            if (_enabled == null || !_enabled.Value)
            {
                _hitMarkerActive = false;
                _currentBackstabReady = false;
                _backstabPresentationActive = false;
                _interactionPresentationActive = false;
                _executionPreviewActive = false;
                _pendingExecutionKillingBlow = null;
                _summonCommandPulseActive = false;
                _summonCommandPulseKind = InteractionIconKind.None;
                _currentInteractionIsSummonCommandPreview = false;
                _summonCommandPreviewHandoffKind = InteractionIconKind.None;
                _summonCommandPreviewHandoffUntil = 0.0f;
                _lastBloodMagicCorpseActive = false;
                _lastBloodMagicCorpseState = 0;
                _lastBloodMagicCorpseQualityTier = 0;
                _lastSoulSalvageTargetActive = false;
                _currentSoulSalvageTargetActive = false;
                _currentSoulSalvageQuality01 = 0.5f;
                _lastSoulSalvageQualityTier = 0;
                _currentSoulSalvageQualityTier = 0;
                _lastHeavySoulRendHoverState = 0;
                _currentHeavySoulRendHoverState = 0;
                _currentBloodMagicCorpseState = 0;
                _currentBloodMagicCorpseQualityTier = 0;
                ApplyCrouchIndicatorState();
                if (_reticleImage != null)
                {
                    _reticleImage.enabled = false;
                }
                SetCenterVisualsEnabled(false, false, false);
                SetInteractionIconEnabled(false);
                SetHitMarkerVisualsEnabled(false);
                SetHitMarkerOverlaysEnabled(false, false, false, false);
                SetBackstabReadyOverlayEnabled(false);
                SetImageEnabled(_executionPreviewBaseImage, false);
                SetImageEnabled(_executionPreviewImage, false);

                return;
            }

            bool backstabReady = ReadAmbushIntegrityBackstabReady();
            _currentBackstabReady = backstabReady;
            _backstabPresentationActive = false;
            bool soulSalvageActive = ReadSoulSalvageTargetActive();
            bool bloodMagicActive = !soulSalvageActive
                && ReadBloodMagicCorpseActive();
            bool qualityRitualActive = soulSalvageActive || bloodMagicActive;
            ReticleContext displayContext = qualityRitualActive
                ? ReticleContext.BloodMagic
                : context;
            TargetState displayTargetState = soulSalvageActive
                ? SoulSalvageUsesActionableVisuals(
                        _lastHeavySoulRendHoverState)
                    ? TargetState.Hostile
                    : TargetState.Default
                : bloodMagicActive
                    ? BloodMagicCorpseUsesUsableVisuals(_lastBloodMagicCorpseState)
                        ? TargetState.Hostile
                        : TargetState.Default
                    : targetState;

            _currentContext = displayContext;
            _currentTargetState = displayTargetState;
            _currentBloodMagicCorpseState = bloodMagicActive
                ? _lastBloodMagicCorpseState
                : 0;
            _currentBloodMagicCorpseQualityTier = bloodMagicActive
                ? _lastBloodMagicCorpseQualityTier
                : 0;
            _currentSoulSalvageTargetActive = soulSalvageActive;
            _currentSoulSalvageQuality01 = soulSalvageActive
                ? _lastSoulSalvageQuality01
                : 0.5f;
            _currentSoulSalvageQualityTier = soulSalvageActive
                ? _lastSoulSalvageQualityTier
                : 0;
            _currentHeavySoulRendHoverState = soulSalvageActive
                ? _lastHeavySoulRendHoverState
                : 0;
            ApplyCrouchIndicatorState();

            if (_reticleObject == null || _reticleImage == null)
            {
                return;
            }

            ContextSettings settings = SettingsFor(displayContext);
            Sprite sprite = settings.Asset.Sprite;
            if (qualityRitualActive)
            {
                sprite = ResolveBloodMagicQualitySprite(sprite);
            }
            if (sprite == null && displayContext != ReticleContext.General)
            {
                sprite = _general.Asset.Sprite;
            }

            ReticleMode mode = qualityRitualActive
                ? ReticleMode.AlwaysVisibleSmart
                : ResolveMode(settings);
            bool visible = qualityRitualActive
                || IsVisible(mode, settings, displayTargetState);
            _backstabPresentationActive = ShouldShowBackstabReadyOverlay(
                backstabReady,
                visible);
            bool hitMarkerActive = IsHitMarkerActive();
            _interactionPresentationActive =
                ShouldShowInteractionIcon(hitMarkerActive);
            ContextSettings colorSettings = qualityRitualActive
                ? ColorSettingsFor(ReticleContext.Magic, _magic)
                : ColorSettingsFor(displayContext, settings);

            string colorText = ColorFor(
                colorSettings,
                displayTargetState);
            if (qualityRitualActive)
            {
                colorText = ColorForBloodMagicCorpseState(colorText);
            }

            Color color = ParseColor(colorText);
            color.a *= OpacityFor(displayTargetState);
            bool heroMounted = ReadHeroMounted();
            RememberHeroMounted(heroMounted);
            if (heroMounted)
            {
                color.a *= Mathf.Clamp01(_mountedOpacityMultiplier.Value);
            }
            color.a *= UnderlyingCrosshairOpacityMultiplier();

            _reticleObject.SetActive(true);
            _reticleImage.sprite = sprite;
            _reticleImage.color = color;
            _reticleImage.enabled = sprite != null && visible && color.a > 0f;
            ApplyReticleLayout(displayContext);
            ApplyCenterVisuals(
                displayContext,
                visible,
                color,
                hitMarkerActive,
                qualityRitualActive);
            ApplyInteractionIcon(hitMarkerActive);
            if (hitMarkerActive)
            {
                ApplyHitMarkerVisual();
            }
            else
            {
                SetHitMarkerVisualsEnabled(false);
                SetHitMarkerOverlaysEnabled(false, false, false, false);
            }
            ApplyBackstabReadyOverlay(backstabReady, visible, heroMounted);
            ApplyExecutionPreviewVisual();
        }

        private void ApplyCenterVisuals(
            ReticleContext context,
            bool reticleVisible,
            Color reticleColor,
            bool hitMarkerActive,
            bool qualityRitualActive)
        {
            bool killingBlowPresentationActive = IsKillingBlowPresentationActive();
            bool stealthEyeVisible = ApplyStealthEyeVisual(
                reticleColor.a,
                context == ReticleContext.BloodMagic
                    || _interactionPresentationActive
                    || killingBlowPresentationActive);
            if (_dotImage == null
                || _stealthEyeImage == null
                || _stealthPupilImage == null)
            {
                return;
            }

            ReticleAsset dotAsset = _generalDot;
            bool showStealthPupil = stealthEyeVisible
                && _currentStealthEyeFrame >= 2;
            bool directHitMarkerVisible = hitMarkerActive
                && !_activeHitMarkerDamageOverTime
                && _activeKillingBlowTier == 0;
            bool showOrdinaryDot = _showCenterDot != null
                && _showCenterDot.Value
                && reticleVisible
                && !qualityRitualActive
                && !killingBlowPresentationActive
                && !stealthEyeVisible
                && !directHitMarkerVisible;
            _dotImage.sprite = dotAsset.Sprite;
            _dotImage.color = reticleColor;
            ApplySharedDotLayout(_dotImage.rectTransform, Vector2.zero);
            _dotImage.enabled = dotAsset.Sprite != null
                && showOrdinaryDot
                && reticleColor.a > 0f;

            _stealthPupilImage.sprite = dotAsset.Sprite;
            _stealthPupilImage.color = _stealthEyeImage.color;
            ApplySharedDotLayout(
                _stealthPupilImage.rectTransform,
                _stealthEyeImage.rectTransform.anchoredPosition);
            _stealthPupilImage.enabled = dotAsset.Sprite != null
                && showStealthPupil
                && _stealthPupilImage.color.a > 0f;
        }

        private bool IsKillingBlowPresentationActive()
        {
            if (_killingBlowOverlaysEnabled == null || !_killingBlowOverlaysEnabled.Value)
            {
                return false;
            }

            return (_executionPreviewActive && !_executionHandoffStarted)
                || (IsHitMarkerActive() && _activeKillingBlowTier >= 1);
        }

        private void ApplySharedDotLayout(
            RectTransform rect,
            Vector2 anchoredPosition)
        {
            float unitConversion = GetSizeUnitConversion(
                GetCanvasScaleFactor());
            float size = Mathf.Clamp(_baseSizePixels.Value, 4f, 256f)
                * unitConversion;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = anchoredPosition;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }

        private bool ApplyStealthEyeVisual(
            float reticleOpacity,
            bool presentationSuppressed)
        {
            if (_stealthEyeImage == null
                || presentationSuppressed
                || _showCrouchIndicator == null
                || !_showCrouchIndicator.Value
                || _crouchViewObject == null
                || !_crouchViewObject.activeInHierarchy)
            {
                if (_stealthEyeImage != null)
                {
                    _stealthEyeImage.enabled = false;
                }
                _currentStealthEyeFrame = -1;
                return false;
            }

            float visibility;
            if (!TryReadCrouchVisibility(out visibility))
            {
                _stealthEyeImage.enabled = false;
                _currentStealthEyeFrame = -1;
                return false;
            }

            int frame = visibility >= 0.999f
                ? StealthEyeFrameCount - 1
                : Mathf.Min(
                    StealthEyeFrameCount - 2,
                    Mathf.RoundToInt(
                        Mathf.Clamp01(visibility)
                        * (StealthEyeFrameCount - 1)));
            Sprite sprite = ResolveStealthEyeSprite(frame);
            if (sprite == null)
            {
                _stealthEyeImage.enabled = false;
                _currentStealthEyeFrame = -1;
                return false;
            }

            Color color = _reticleImage == null ? Color.white : _reticleImage.color;
            color.a = Mathf.Clamp01(reticleOpacity)
                * Mathf.Clamp01(_crouchIndicatorOpacityMultiplier.Value);

            _stealthEyeImage.sprite = sprite;
            _stealthEyeImage.color = color;
            _stealthEyeImage.rectTransform.anchoredPosition = new Vector2(
                0f,
                -SafeCrouchIndicatorOffset());
            _stealthEyeImage.enabled = color.a > 0f;
            _currentStealthEyeFrame = _stealthEyeImage.enabled ? frame : -1;
            return _stealthEyeImage.enabled;
        }

        private Sprite ResolveStealthEyeSprite(int preferredFrame)
        {
            for (int distance = 0; distance < StealthEyeFrameCount; distance++)
            {
                int lower = preferredFrame - distance;
                if (lower >= 0 && _stealthEyeAssets[lower].Sprite != null)
                {
                    return _stealthEyeAssets[lower].Sprite;
                }

                int upper = preferredFrame + distance;
                if (distance > 0
                    && upper < StealthEyeFrameCount
                    && _stealthEyeAssets[upper].Sprite != null)
                {
                    return _stealthEyeAssets[upper].Sprite;
                }
            }

            return null;
        }

        private static void SetImageEnabled(Image image, bool enabled)
        {
            if (image != null)
            {
                image.enabled = enabled;
            }
        }

        private void SetCenterVisualsEnabled(
            bool dot,
            bool stealthEye,
            bool stealthPupil)
        {
            SetImageEnabled(_dotImage, dot);
            SetImageEnabled(_stealthEyeImage, stealthEye);
            SetImageEnabled(_stealthPupilImage, stealthPupil);
        }

        private void ApplyInteractionIcon(bool hitMarkerActive)
        {
            if (_interactionIconImage == null || _interactionIconRect == null)
            {
                return;
            }

            if (!ShouldShowInteractionIcon(hitMarkerActive))
            {
                SetInteractionIconEnabled(false);
                return;
            }

            InteractionIconKind iconKind = CurrentInteractionIconKind();
            Sprite sprite = ResolveInteractionIconSprite(iconKind);
            Color color = Color.white;
            if (CurrentInteractionIsIllegal())
            {
                color = new Color32(0x8C, 0x00, 0x03, 0xFF);
            }
            color.a *= Mathf.Clamp01(_interactionIconOpacity.Value);

            float unitConversion = GetSizeUnitConversion(
                GetCanvasScaleFactor());
            float size = Mathf.Clamp(_baseSizePixels.Value, 4f, 256f)
                * Mathf.Clamp(_interactionIconScale.Value, 0.1f, 3f)
                * unitConversion;
            float pulseScale = 1.0f;
            float holdProgress;
            if (TryGetIllegalInteractionHoldProgress(out holdProgress))
            {
                pulseScale *= 1.0f
                    + (0.15f * Mathf.Sin(holdProgress * Mathf.PI));
            }
            if (_summonCommandPulseActive
                && iconKind == _summonCommandPulseKind)
            {
                float duration = Math.Max(
                    0.01f,
                    _summonCommandPulseEndsAt
                        - _summonCommandPulseStartedAt);
                float progress = Mathf.Clamp01(
                    (Time.unscaledTime - _summonCommandPulseStartedAt)
                    / duration);
                pulseScale = 1.0f
                    + (0.20f * Mathf.Sin(progress * Mathf.PI));
                color.a *= Mathf.Lerp(1.0f, 0.55f, progress);
            }

            _interactionIconImage.sprite = sprite;
            _interactionIconImage.color = color;
            _interactionIconRect.sizeDelta = new Vector2(size, size);
            _interactionIconRect.anchoredPosition = Vector2.zero;
            _interactionIconRect.localRotation = Quaternion.identity;
            _interactionIconRect.localScale = Vector3.one * pulseScale;
            _interactionIconImage.enabled = color.a > 0f;
        }

        private bool ShouldShowInteractionIcon(bool hitMarkerActive)
        {
            InteractionIconKind iconKind = CurrentInteractionIconKind();
            return _interactionIconsEnabled != null
                && _interactionIconsEnabled.Value
                && (_quickLootContainer != null
                    || _currentInteractionView != null
                    || _summonCommandPulseActive
                    || IsSummonCommandPreviewHandoffActive())
                && iconKind != InteractionIconKind.None
                && ResolveInteractionIconSprite(iconKind) != null
                && !_backstabPresentationActive
                && !_executionPreviewActive
                && !hitMarkerActive;
        }

        private InteractionIconKind CurrentInteractionIconKind()
        {
            if (_quickLootContainer != null)
            {
                return _quickLootHasItems
                    ? InteractionIconKind.Hand
                    : InteractionIconKind.None;
            }

            if (_summonCommandPulseActive)
            {
                return _summonCommandPulseKind;
            }

            if (IsSummonCommandPreviewHandoffActive())
            {
                return _summonCommandPreviewHandoffKind;
            }

            return _currentInteractionIconKind;
        }

        private bool CurrentInteractionIsIllegal()
        {
            if (_summonCommandPulseActive)
            {
                return false;
            }
            return _quickLootContainer != null
                ? _quickLootIsIllegal
                : _currentInteractionIsIllegal;
        }

        private bool TryGetIllegalInteractionHoldProgress(
            out float holdProgress)
        {
            holdProgress = 0f;
            if (_quickLootContainer != null
                || !_currentInteractionIsIllegal
                || !_currentInteractionIsHold
                || _currentInteractionTarget == null)
            {
                return false;
            }

            try
            {
                object heldButton = ReadReflectedProperty(
                    _currentInteractionTarget,
                    "HeldButton");
                if (!(heldButton is bool) || !(bool)heldButton)
                {
                    return false;
                }

                object progress = ReadReflectedProperty(
                    _currentInteractionTarget,
                    "HoldPercent");
                if (!(progress is float))
                {
                    return false;
                }

                holdProgress = Mathf.Clamp01((float)progress);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void UpdateInteractionHoldPulse()
        {
            float holdProgress;
            bool active = TryGetIllegalInteractionHoldProgress(
                out holdProgress);
            if (!active && !_interactionHoldPulseWasActive)
            {
                return;
            }

            _interactionHoldPulseWasActive = active;
            ApplyInteractionIcon(IsHitMarkerActive());
        }

        private Sprite ResolveInteractionIconSprite(
            InteractionIconKind iconKind)
        {
            ReticleAsset asset;
            if (_interactionIconAssets.TryGetValue(iconKind, out asset)
                && asset.Sprite != null)
            {
                return asset.Sprite;
            }

            return _interactionIconAssets[InteractionIconKind.Hand].Sprite;
        }

        private void SetInteractionIconEnabled(bool enabled)
        {
            if (_interactionIconImage != null)
            {
                _interactionIconImage.enabled = enabled;
            }
        }

        private void ApplyBackstabReadyOverlay(
            bool backstabReady,
            bool reticleVisible,
            bool heroMounted)
        {
            if (_backstabReadyOverlayImage == null)
            {
                return;
            }

            bool show = ShouldShowBackstabReadyOverlay(
                backstabReady,
                reticleVisible);
            if (!show)
            {
                SetBackstabReadyOverlayEnabled(false);
                return;
            }

            Color color = ParseColor(_backstabReadyColor.Value);
            if (heroMounted)
            {
                color.a *= Mathf.Clamp01(_mountedOpacityMultiplier.Value);
            }

            _backstabReadyOverlayImage.sprite = _backstabReadyOverlay.Sprite;
            _backstabReadyOverlayImage.color = color;
            _backstabReadyOverlayImage.rectTransform.localScale = Vector3.one;
            _backstabReadyOverlayImage.enabled = color.a > 0f;
            _backstabReadyOverlayImage.transform.SetAsLastSibling();
        }

        private bool ShouldShowBackstabReadyOverlay(
            bool backstabReady,
            bool reticleVisible)
        {
            return _ambushIntegrityBackstabOverlayEnabled != null
                && _ambushIntegrityBackstabOverlayEnabled.Value
                && backstabReady
                && reticleVisible
                && _backstabReadyOverlay.Sprite != null;
        }

        private float UnderlyingCrosshairOpacityMultiplier()
        {
            if (_executionPreviewActive)
            {
                return Mathf.Clamp01(_interactionCrosshairOpacity.Value);
            }

            if (_backstabPresentationActive)
            {
                return BackstabUnderlyingOpacityMultiplier;
            }

            return _interactionPresentationActive
                ? Mathf.Clamp01(_interactionCrosshairOpacity.Value)
                : 1f;
        }

        private void SetBackstabReadyOverlayEnabled(bool enabled)
        {
            if (_backstabReadyOverlayImage != null)
            {
                _backstabReadyOverlayImage.enabled = enabled;
            }
        }

        private ContextSettings ColorSettingsFor(
            ReticleContext context,
            ContextSettings settings)
        {
            if (settings == null || settings.DefaultColor == null)
            {
                return _general;
            }

            return settings;
        }

        private ReticleMode ResolveMode(ContextSettings settings)
        {
            return ModeForPreset(_preset.Value, settings.Context);
        }

        private static bool IsVisible(
            ReticleMode mode,
            ContextSettings settings,
            TargetState targetState)
        {
            switch (mode)
            {
                case ReticleMode.AlwaysVisibleSmart:
                    return true;
                case ReticleMode.TargetOnlySmart:
                    return targetState != TargetState.Default;
                case ReticleMode.HostilesOnly:
                    return targetState == TargetState.Hostile;
                default:
                    return false;
            }
        }

        private static string ColorFor(
            ContextSettings settings,
            TargetState targetState)
        {
            if (targetState == TargetState.Hostile)
            {
                return settings.HostileColor.Value;
            }

            if (targetState == TargetState.NonHostile)
            {
                return settings.NonHostileColor.Value;
            }

            return settings.DefaultColor.Value;
        }

        private float OpacityFor(TargetState targetState)
        {
            if (targetState == TargetState.Hostile)
            {
                return Mathf.Clamp01(_hostileOpacity.Value);
            }

            if (targetState == TargetState.NonHostile)
            {
                return Mathf.Clamp01(_nonHostileOpacity.Value);
            }

            return Mathf.Clamp01(_defaultOpacity.Value);
        }

        private bool ReadSoulSalvageTargetActive()
        {
            if (_enabled == null || !_enabled.Value)
            {
                _lastSoulSalvageTargetActive = false;
                _lastSoulSalvageQuality01 = 0.5f;
                _lastSoulSalvageQualityTier = 0;
                _lastHeavySoulRendHoverState = 0;
                return false;
            }

            float now = Time.unscaledTime;
            if (now < _nextSoulAndServiceCheckTime)
            {
                return _lastSoulSalvageTargetActive;
            }
            _nextSoulAndServiceCheckTime = now + 0.15f;
            _lastSoulSalvageTargetActive = QuerySoulSalvageTargetInterop();
            return _lastSoulSalvageTargetActive;
        }

        private bool QuerySoulSalvageTargetInterop()
        {
            if (!ResolveSoulAndServiceApi())
            {
                return false;
            }
            try
            {
                _lastHeavySoulRendHoverState = Convert.ToInt32(
                    _soulAndServiceGetHeavyHoverStateMethod.Invoke(
                        null,
                        null),
                    CultureInfo.InvariantCulture);
                int state = Convert.ToInt32(
                    _soulAndServiceGetTargetStateMethod.Invoke(
                        null,
                        new object[] { true }),
                    CultureInfo.InvariantCulture);
                bool active = state == 1 || state == 2;
                if (!active)
                {
                    _lastSoulSalvageQuality01 = 0.5f;
                    _lastSoulSalvageQualityTier = 0;
                    return false;
                }

                object quality = _soulAndServiceGetTargetQualityMethod.Invoke(
                    null,
                    null);
                object tier = _soulAndServiceGetTargetQualityTierMethod.Invoke(
                    null,
                    null);
                _lastSoulSalvageQuality01 = quality == null
                    ? 0.5f
                    : Mathf.Clamp01(
                        Convert.ToSingle(quality, CultureInfo.InvariantCulture));
                _lastSoulSalvageQualityTier = tier == null
                    ? 0
                    : Mathf.Clamp(
                        Convert.ToInt32(tier, CultureInfo.InvariantCulture),
                        0,
                        4);
                return true;
            }
            catch (Exception exception)
            {
                if (!_soulAndServiceApiFailureLogged)
                {
                    _soulAndServiceApiFailureLogged = true;
                    Logger.LogWarning(
                        "Soul and Service quality-reticle integration failed: "
                        + exception.GetBaseException().Message);
                }
                _soulAndServiceGetTargetStateMethod = null;
                _soulAndServiceGetTargetQualityMethod = null;
                _soulAndServiceGetTargetQualityTierMethod = null;
                _soulAndServiceGetHeavyHoverStateMethod = null;
                _soulAndServiceGetFocusedCommandStateMethod = null;
                _soulAndServiceGetLastCommandStateMethod = null;
                _soulAndServiceGetCommandSequenceMethod = null;
                _soulAndServiceGetCommandPulseSecondsMethod = null;
                _soulAndServiceApiUnavailableForSession = true;
                return false;
            }
        }

        private bool ResolveSoulAndServiceApi()
        {
            if (_soulAndServiceGetTargetStateMethod != null
                && _soulAndServiceGetHeavyHoverStateMethod != null
                && _soulAndServiceGetFocusedCommandStateMethod != null
                && _soulAndServiceGetLastCommandStateMethod != null
                && _soulAndServiceGetCommandSequenceMethod != null
                && _soulAndServiceGetCommandPulseSecondsMethod != null)
            {
                return true;
            }
            if (_soulAndServiceApiUnavailableForSession)
            {
                return false;
            }
            float now = Time.unscaledTime;
            if (now < _nextSoulAndServiceApiResolveTime)
            {
                return false;
            }
            _nextSoulAndServiceApiResolveTime = now + 0.5f;

            BepInEx.PluginInfo pluginInfo;
            if (!Chainloader.PluginInfos.TryGetValue(
                    SoulAndServicePluginGuid,
                    out pluginInfo)
                || pluginInfo == null
                || pluginInfo.Instance == null)
            {
                _soulAndServiceApiUnavailableForSession = true;
                return false;
            }
            Type apiType = pluginInfo.Instance.GetType().Assembly.GetType(
                SoulAndServiceApiTypeName,
                false);
            FieldInfo version = apiType == null
                ? null
                : apiType.GetField(
                    "ApiVersion",
                    BindingFlags.Public | BindingFlags.Static);
            if (version == null
                || Convert.ToInt32(
                    version.GetRawConstantValue(),
                    CultureInfo.InvariantCulture) < 6)
            {
                _soulAndServiceApiUnavailableForSession = true;
                return false;
            }

            _soulAndServiceGetTargetStateMethod = AccessTools.Method(
                apiType,
                "GetFocusedSoulSalvageTargetState",
                new[] { typeof(bool) });
            _soulAndServiceGetTargetQualityMethod = AccessTools.Method(
                apiType,
                "GetFocusedSoulSalvageQuality01",
                new Type[0]);
            _soulAndServiceGetTargetQualityTierMethod = AccessTools.Method(
                apiType,
                "GetFocusedSoulSalvageQualityTier",
                new Type[0]);
            _soulAndServiceGetHeavyHoverStateMethod = AccessTools.Method(
                apiType,
                "GetHeavySoulRendHoverState",
                new Type[0]);
            _soulAndServiceGetFocusedCommandStateMethod = AccessTools.Method(
                apiType,
                "GetFocusedSummonCommandState",
                new Type[0]);
            _soulAndServiceGetLastCommandStateMethod = AccessTools.Method(
                apiType,
                "GetLastSummonCommandState",
                new Type[0]);
            _soulAndServiceGetCommandSequenceMethod = AccessTools.Method(
                apiType,
                "GetSummonCommandSequence",
                new Type[0]);
            _soulAndServiceGetCommandPulseSecondsMethod = AccessTools.Method(
                apiType,
                "GetLastSummonCommandPulseSeconds",
                new Type[0]);
            _soulAndServiceApiUnavailableForSession =
                _soulAndServiceGetTargetStateMethod == null
                || _soulAndServiceGetTargetQualityMethod == null
                || _soulAndServiceGetTargetQualityTierMethod == null
                || _soulAndServiceGetHeavyHoverStateMethod == null
                || _soulAndServiceGetFocusedCommandStateMethod == null
                || _soulAndServiceGetLastCommandStateMethod == null
                || _soulAndServiceGetCommandSequenceMethod == null
                || _soulAndServiceGetCommandPulseSecondsMethod == null;
            if (!_soulAndServiceApiUnavailableForSession)
            {
                Logger.LogInfo(
                    "Soul and Service quality-reticle and summon-command integration is active.");
            }
            return !_soulAndServiceApiUnavailableForSession;
        }

        private void UpdateSoulAndServiceCommandPresentation(bool force = false)
        {
            if (!force
                && Time.unscaledTime < _nextSoulAndServiceCommandCheckTime)
            {
                return;
            }
            _nextSoulAndServiceCommandCheckTime = Time.unscaledTime + 0.05f;
            if (!ResolveSoulAndServiceApi())
            {
                return;
            }

            try
            {
                int sequence = Convert.ToInt32(
                    _soulAndServiceGetCommandSequenceMethod.Invoke(
                        null,
                        null),
                    CultureInfo.InvariantCulture);
                if (_lastSoulAndServiceCommandSequence < 0)
                {
                    _lastSoulAndServiceCommandSequence = sequence;
                    return;
                }
                if (sequence == _lastSoulAndServiceCommandSequence)
                {
                    return;
                }
                _lastSoulAndServiceCommandSequence = sequence;

                int state = Convert.ToInt32(
                    _soulAndServiceGetLastCommandStateMethod.Invoke(
                        null,
                        null),
                    CultureInfo.InvariantCulture);
                InteractionIconKind kind = SummonCommandIconKind(state);
                if (kind == InteractionIconKind.None)
                {
                    return;
                }

                float pulseSeconds = Mathf.Clamp(
                    Convert.ToSingle(
                        _soulAndServiceGetCommandPulseSecondsMethod.Invoke(
                            null,
                            null),
                        CultureInfo.InvariantCulture),
                    0.1f,
                    5.0f);
                _summonCommandPulseActive = true;
                _summonCommandPulseKind = kind;
                _summonCommandPulseStartedAt = Time.unscaledTime;
                _summonCommandPulseEndsAt = Time.unscaledTime
                    + (pulseSeconds > 0.0f
                        ? pulseSeconds
                        : DefaultSummonCommandPulseSeconds);
                _summonCommandPreviewHandoffKind = InteractionIconKind.None;
                _summonCommandPreviewHandoffUntil = 0.0f;
                ApplyReticleState();
            }
            catch (Exception exception)
            {
                _soulAndServiceGetFocusedCommandStateMethod = null;
                _soulAndServiceGetLastCommandStateMethod = null;
                _soulAndServiceGetCommandSequenceMethod = null;
                _soulAndServiceGetCommandPulseSecondsMethod = null;
                _soulAndServiceApiUnavailableForSession = true;
                if (!_soulAndServiceApiFailureLogged)
                {
                    _soulAndServiceApiFailureLogged = true;
                    Logger.LogWarning(
                        "Soul and Service command presentation failed: "
                        + exception.GetBaseException().Message);
                }
            }
        }

        private static InteractionIconKind SummonCommandIconKind(int state)
        {
            switch (state)
            {
                case 1:
                    return InteractionIconKind.Attack;
                case 2:
                    return InteractionIconKind.Hold;
                case 3:
                    return InteractionIconKind.Follow;
                case 4:
                    return InteractionIconKind.Behavior;
                case 5:
                    return InteractionIconKind.RaiseAll;
                default:
                    return InteractionIconKind.None;
            }
        }

        private void UpdateSummonCommandPulse()
        {
            if (!_summonCommandPulseActive)
            {
                return;
            }
            if (Time.unscaledTime >= _summonCommandPulseEndsAt)
            {
                _summonCommandPulseActive = false;
                _summonCommandPulseKind = InteractionIconKind.None;
                ApplyReticleState();
                return;
            }
            ApplyInteractionIcon(IsHitMarkerActive());
        }

        private void BeginSummonCommandPreviewHandoff(
            InteractionIconKind kind)
        {
            if (_summonCommandPulseActive
                || kind == InteractionIconKind.None)
            {
                return;
            }
            _summonCommandPreviewHandoffKind = kind;
            _summonCommandPreviewHandoffUntil = Math.Max(
                _summonCommandPreviewHandoffUntil,
                Time.unscaledTime
                    + SummonCommandPreviewHandoffMaximumSeconds);
            UpdateSoulAndServiceCommandPresentation(true);
        }

        private bool IsSummonCommandPreviewHandoffActive()
        {
            return _summonCommandPreviewHandoffKind
                    != InteractionIconKind.None
                && Time.unscaledTime < _summonCommandPreviewHandoffUntil;
        }

        private void UpdateSummonCommandPreviewHandoff()
        {
            if (_summonCommandPreviewHandoffUntil <= 0.0f
                || IsSummonCommandPreviewHandoffActive())
            {
                return;
            }
            _summonCommandPreviewHandoffKind = InteractionIconKind.None;
            _summonCommandPreviewHandoffUntil = 0.0f;
            ApplyReticleState();
        }

        private bool ReadBloodMagicCorpseActive()
        {
            if (_enabled == null
                || !_enabled.Value
                || _bloodMagicCorpseReticleMode == null
                || _bloodMagicCorpseReticleMode.Value == BloodMagicCorpseReticleMode.Off)
            {
                _lastBloodMagicCorpseActive = false;
                _lastBloodMagicCorpseState = 0;
                _lastBloodMagicCorpseQuality01 = 0.5f;
                _lastBloodMagicCorpseQualityTier = 0;
                return false;
            }

            float now = Time.unscaledTime;
            if (now < _nextBloodMagicCheckTime)
            {
                return _lastBloodMagicCorpseActive;
            }

            _nextBloodMagicCheckTime = now + 0.05f;
            _lastBloodMagicCorpseActive = QueryBloodMagicCorpseInterop();
            return _lastBloodMagicCorpseActive;
        }

        private bool QueryBloodMagicCorpseInterop()
        {
            if (!ResolveBloodMagicCorpseApi())
            {
                return false;
            }

            try
            {
                if (_bloodMagicGetCorpseStateMethod != null)
                {
                    _lastBloodMagicCorpseState = Convert.ToInt32(
                        _bloodMagicGetCorpseStateMethod.Invoke(
                            null,
                            new object[]
                            {
                                _bloodMagicRequireRelevantSpell.Value
                            }));
                    bool active = BloodMagicCorpseStateShowsReticle(_lastBloodMagicCorpseState);
                    _lastBloodMagicCorpseQuality01 = BloodMagicCorpseUsesQualityScale(_lastBloodMagicCorpseState)
                        ? QueryBloodMagicCorpseQuality()
                        : 0f;
                    _lastBloodMagicCorpseQualityTier = active
                        ? QueryBloodMagicCorpseQualityTier()
                        : 0;
                    return active;
                }
            }
            catch (Exception exception)
            {
                if (!_bloodMagicApiFailureLogged)
                {
                    _bloodMagicApiFailureLogged = true;
                    Exception cause = exception is TargetInvocationException
                        && exception.InnerException != null
                            ? exception.InnerException
                            : exception;
                    Logger.LogWarning(
                        "Blood Magic corpse reticle integration failed: "
                        + cause.Message);
                }
            }

            return false;
        }

        private bool BloodMagicCorpseStateShowsReticle(int state)
        {
            return state == (int)BloodMagicFocusedCorpseState.Usable
                || state == (int)BloodMagicFocusedCorpseState.Channeling
                || state == (int)BloodMagicFocusedCorpseState.Spent
                || state == (int)BloodMagicFocusedCorpseState.Blocked;
        }

        private bool BloodMagicCorpseUsesUsableVisuals(int state)
        {
            return state == (int)BloodMagicFocusedCorpseState.Usable
                || state == (int)BloodMagicFocusedCorpseState.Channeling;
        }

        private bool BloodMagicCorpseUsesQualityScale(int state)
        {
            return BloodMagicCorpseUsesUsableVisuals(state);
        }

        private static bool SoulSalvageUsesActionableVisuals(int state)
        {
            return state != (int)HeavySoulRendHoverState.RequiresSoulVigor
                && state != (int)HeavySoulRendHoverState.ServantFullyRestored;
        }

        private float QueryBloodMagicCorpseQuality()
        {
            if (_bloodMagicGetCorpseQualityMethod == null)
            {
                return 0.5f;
            }

            object result = _bloodMagicGetCorpseQualityMethod.Invoke(null, null);
            if (result == null)
            {
                return 0.5f;
            }

            try
            {
                return Mathf.Clamp01(Convert.ToSingle(result));
            }
            catch
            {
                return 0.5f;
            }
        }

        private int QueryBloodMagicCorpseQualityTier()
        {
            if (_bloodMagicGetCorpseQualityTierMethod == null)
            {
                return 0;
            }

            try
            {
                object result = _bloodMagicGetCorpseQualityTierMethod.Invoke(
                    null,
                    null);
                return result == null ? 0 : Mathf.Clamp(Convert.ToInt32(result), 0, 4);
            }
            catch
            {
                return 0;
            }
        }

        private Sprite ResolveBloodMagicQualitySprite(Sprite fallback)
        {
            if (_currentSoulSalvageTargetActive)
            {
                ReticleAsset heavyAsset = _lastHeavySoulRendHoverState == 5
                    ? _necromagicEmpowerAsset
                    : _lastHeavySoulRendHoverState == 4
                        || _lastHeavySoulRendHoverState == 6
                            ? _necromagicHealAsset
                            : null;
                if (heavyAsset != null && heavyAsset.Sprite != null)
                {
                    return heavyAsset.Sprite;
                }
            }
            if (_bloodMagicQualityCrosshairsEnabled == null
                || !_bloodMagicQualityCrosshairsEnabled.Value)
            {
                return fallback;
            }

            ReticleAsset asset;
            return _bloodMagicQualityAssets.TryGetValue(
                _currentSoulSalvageTargetActive
                    ? _lastSoulSalvageQualityTier
                    : _lastBloodMagicCorpseQualityTier,
                out asset)
                && asset.Sprite != null
                    ? asset.Sprite
                    : fallback;
        }

        private float GetBloodMagicQualityScale()
        {
            if (_bloodMagicUseQualityScale == null || !_bloodMagicUseQualityScale.Value)
            {
                return 1f;
            }

            if (!_currentSoulSalvageTargetActive
                && !BloodMagicCorpseUsesQualityScale(_lastBloodMagicCorpseState))
            {
                return 1f;
            }

            return GetQualityVisualScale(_currentSoulSalvageTargetActive
                ? _lastSoulSalvageQuality01
                : _lastBloodMagicCorpseQuality01);
        }

        private float GetQualityVisualScale(float quality01)
        {
            if (float.IsNaN(quality01) || float.IsInfinity(quality01))
                quality01 = 0f;
            if (_bloodMagicUseQualityScale == null || !_bloodMagicUseQualityScale.Value)
            {
                return 1f;
            }
            float min = 1f;
            float max = _bloodMagicMaximumQualityScale == null
                ? 2f
                : Mathf.Clamp(_bloodMagicMaximumQualityScale.Value, 0.1f, 5f);
            if (max < min)
            {
                max = min;
            }

            float normalized = Mathf.Clamp01((quality01 - 0.20f) / 0.80f);
            return Mathf.Lerp(min, max, Mathf.Pow(normalized, 1.8f));
        }

        private float GetBloodMagicQualityVisualT()
        {
            if (_bloodMagicUseQualityScale == null || !_bloodMagicUseQualityScale.Value)
            {
                return 0f;
            }

            float deadZone = GetBloodMagicQualityDeadZone();
            float denominator = Mathf.Max(0.0001f, 1f - deadZone);
            float normalized = Mathf.Clamp01(
                ((_currentSoulSalvageTargetActive
                    ? _lastSoulSalvageQuality01
                    : _lastBloodMagicCorpseQuality01) - deadZone)
                / denominator);
            return Mathf.Pow(normalized, GetBloodMagicQualityCurveExponent());
        }

        private float GetBloodMagicQualityDeadZone()
        {
            return 0.20f;
        }

        private float GetBloodMagicQualityCurveExponent()
        {
            return 1.8f;
        }

        private string ColorForBloodMagicCorpseState(string fallback)
        {
            if (_currentSoulSalvageTargetActive)
            {
                return SoulSalvageUsesActionableVisuals(
                        _currentHeavySoulRendHoverState)
                    ? SoulSalvageReticleColor
                    : _general == null || _general.DefaultColor == null
                        ? fallback
                        : _general.DefaultColor.Value;
            }
            if (BloodMagicCorpseUsesUsableVisuals(_lastBloodMagicCorpseState))
            {
                return _bloodMagicUsableCorpseColor == null
                    ? fallback
                    : _bloodMagicUsableCorpseColor.Value;
            }

            return _general == null || _general.DefaultColor == null
                ? fallback
                : _general.DefaultColor.Value;
        }

        private bool ReadAmbushIntegrityBackstabReady()
        {
            if (_ambushIntegrityBackstabOverlayEnabled == null
                || !_ambushIntegrityBackstabOverlayEnabled.Value
                || !ResolveAmbushIntegrityApi())
            {
                return false;
            }

            try
            {
                return Convert.ToInt32(
                    _ambushIntegrityGetBackstabStateMethod.Invoke(
                        null,
                        null),
                    CultureInfo.InvariantCulture) == 1;
            }
            catch (Exception exception)
            {
                _ambushIntegrityGetBackstabStateMethod = null;
                _ambushIntegrityApiUnavailableForSession = true;
                if (!_ambushIntegrityApiFailureLogged)
                {
                    _ambushIntegrityApiFailureLogged = true;
                    Logger.LogWarning(
                        "Ambush Integrity backstab-ready integration failed and is disabled for this session: "
                        + exception.GetBaseException().Message);
                }
                return false;
            }
        }

        private bool ResolveAmbushIntegrityApi()
        {
            if (_ambushIntegrityGetBackstabStateMethod != null)
            {
                return true;
            }
            if (_ambushIntegrityApiUnavailableForSession)
            {
                return false;
            }

            BepInEx.PluginInfo pluginInfo;
            if (!Chainloader.PluginInfos.TryGetValue(
                    AmbushIntegrityPluginGuid,
                    out pluginInfo)
                || pluginInfo == null)
            {
                _ambushIntegrityApiUnavailableForSession = true;
                LogAmbushIntegrityApiUnavailable(
                    "Ambush Integrity is not loaded; the optional backstab-ready overlay is inactive for this session.");
                return false;
            }

            BaseUnityPlugin plugin = pluginInfo.Instance as BaseUnityPlugin;
            if (plugin == null)
            {
                return false;
            }

            Type apiType = plugin.GetType().Assembly.GetType(
                AmbushIntegrityApiTypeName,
                false);
            if (apiType == null)
            {
                _ambushIntegrityApiUnavailableForSession = true;
                LogAmbushIntegrityApiUnavailable(
                    "Ambush Integrity is loaded, but its backstab state API was not found; the optional overlay is inactive for this session.");
                return false;
            }

            FieldInfo apiVersionField = apiType.GetField(
                "ApiVersion",
                BindingFlags.Public | BindingFlags.Static);
            if (apiVersionField == null
                || !object.Equals(apiVersionField.GetRawConstantValue(), 1))
            {
                _ambushIntegrityApiUnavailableForSession = true;
                LogAmbushIntegrityApiUnavailable(
                    "Ambush Integrity is loaded, but backstab state API v1 is unavailable; the optional overlay is inactive for this session.");
                return false;
            }

            _ambushIntegrityGetBackstabStateMethod = AccessTools.Method(
                apiType,
                "GetBackstabOpportunityState",
                new Type[0]);
            if (_ambushIntegrityGetBackstabStateMethod == null)
            {
                _ambushIntegrityApiUnavailableForSession = true;
                LogAmbushIntegrityApiUnavailable(
                    "Ambush Integrity API v1 did not expose GetBackstabOpportunityState; the optional overlay is inactive for this session.");
                return false;
            }

            Logger.LogInfo(
                "Ambush Integrity backstab-ready reticle integration is active.");
            return true;
        }

        private void LogAmbushIntegrityApiUnavailable(string message)
        {
            if (_ambushIntegrityApiUnavailableLogged)
            {
                return;
            }

            _ambushIntegrityApiUnavailableLogged = true;
            Logger.LogInfo(message);
        }

        private bool ResolveBloodMagicCorpseApi()
        {
            if (_bloodMagicGetCorpseStateMethod != null)
            {
                return true;
            }

            if (_bloodMagicApiUnavailableForSession)
            {
                return false;
            }

            float now = Time.unscaledTime;
            if (now < _nextBloodMagicApiResolveTime)
            {
                return false;
            }

            _nextBloodMagicApiResolveTime = now + 0.5f;
            BepInEx.PluginInfo pluginInfo;
            if (!Chainloader.PluginInfos.TryGetValue(
                BloodMagicExpansionPluginGuid,
                out pluginInfo)
                || pluginInfo == null)
            {
                _bloodMagicApiUnavailableForSession = true;
                LogBloodMagicApiUnavailable(
                    "Blood Magic Expansion is not loaded; optional blood-magic corpse reticle integration is inactive for this session.");
                return false;
            }

            BaseUnityPlugin plugin = pluginInfo.Instance as BaseUnityPlugin;
            if (plugin == null)
            {
                return false;
            }

            Type apiType = plugin.GetType().Assembly.GetType(
                BloodMagicExpansionApiTypeName,
                false);
            if (apiType == null)
            {
                _bloodMagicApiUnavailableForSession = true;
                LogBloodMagicApiUnavailable(
                    "Blood Magic Expansion is loaded, but its API type was not found; optional blood-magic corpse reticle integration is inactive for this session.");
                return false;
            }

            FieldInfo apiVersionField = apiType.GetField(
                "ApiVersion",
                BindingFlags.Public | BindingFlags.Static);
            int apiVersion = apiVersionField == null
                ? 0
                : Convert.ToInt32(
                    apiVersionField.GetRawConstantValue(),
                    CultureInfo.InvariantCulture);
            if (apiVersion < 9)
            {
                _bloodMagicApiUnavailableForSession = true;
                LogBloodMagicApiUnavailable(
                    "Blood Magic Expansion is loaded, but API v9 or newer is unavailable; optional blood-magic corpse reticle integration is inactive for this session.");
                return false;
            }

            _bloodMagicGetCorpseStateMethod = AccessTools.Method(
                apiType,
                "GetFocusedCorpseState",
                new[] { typeof(bool) });
            _bloodMagicGetCorpseQualityMethod = AccessTools.Method(
                apiType,
                "GetFocusedCorpseQuality01",
                new Type[0]);
            _bloodMagicGetCorpseQualityTierMethod = AccessTools.Method(
                apiType,
                "GetFocusedCorpseQualityTier",
                new Type[0]);
            if ((_bloodMagicGetCorpseStateMethod == null
                    || _bloodMagicGetCorpseQualityMethod == null
                    || _bloodMagicGetCorpseQualityTierMethod == null)
                && !_bloodMagicApiFailureLogged)
            {
                _bloodMagicApiFailureLogged = true;
                _bloodMagicApiUnavailableForSession = true;
                Logger.LogWarning(
                    "Blood Magic corpse reticle integration found Blood Magic Expansion but not its status API.");
            }

            return _bloodMagicGetCorpseStateMethod != null
                && _bloodMagicGetCorpseQualityMethod != null
                && _bloodMagicGetCorpseQualityTierMethod != null;
        }

        private void LogBloodMagicApiUnavailable(string message)
        {
            if (_bloodMagicApiUnavailableLogged)
            {
                return;
            }

            _bloodMagicApiUnavailableLogged = true;
            Logger.LogInfo(message);
        }

        private bool ResolveSteelAndBoneHitFeedbackApi()
        {
            if (_steelAndBoneHitResolvedEvent != null
                && _steelAndBoneHitResolvedHandler != null)
            {
                return true;
            }

            if (_steelAndBoneApiUnavailableForSession
                || _steelAndBoneHitMarkersEnabled == null
                || !_steelAndBoneHitMarkersEnabled.Value)
            {
                return false;
            }

            float now = Time.unscaledTime;
            if (now < _nextSteelAndBoneApiResolveTime)
            {
                return false;
            }

            _nextSteelAndBoneApiResolveTime = now + 0.5f;
            BepInEx.PluginInfo pluginInfo;
            if (!Chainloader.PluginInfos.TryGetValue(
                    SteelAndBonePluginGuid,
                    out pluginInfo)
                || pluginInfo == null)
            {
                _steelAndBoneApiUnavailableForSession = true;
                return false;
            }

            BaseUnityPlugin plugin = pluginInfo.Instance as BaseUnityPlugin;
            if (plugin == null)
            {
                return false;
            }

            Type apiType = plugin.GetType().Assembly.GetType(
                SteelAndBoneHitFeedbackApiTypeName,
                false);
            FieldInfo apiVersionField = apiType == null
                ? null
                : apiType.GetField(
                    "ApiVersion",
                    BindingFlags.Public | BindingFlags.Static);
            if (apiVersionField == null
                || !object.Equals(apiVersionField.GetRawConstantValue(), 8))
            {
                _steelAndBoneApiUnavailableForSession = true;
                LogSteelAndBoneApiFailure(
                    "Steel and Bone is loaded, but hit-feedback API v8 is unavailable.");
                return false;
            }

            EventInfo hitResolvedEvent = apiType == null
                ? null
                : apiType.GetEvent(
                    "HitResolved",
                    BindingFlags.Public | BindingFlags.Static);
            if (hitResolvedEvent == null || hitResolvedEvent.EventHandlerType == null)
            {
                _steelAndBoneApiUnavailableForSession = true;
                LogSteelAndBoneApiFailure(
                    "Steel and Bone is loaded, but its hit-feedback API is unavailable.");
                return false;
            }

            try
            {
                MethodInfo handlerMethod = GetType().GetMethod(
                    nameof(OnSteelAndBoneHitResolved),
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Delegate handler = Delegate.CreateDelegate(
                    hitResolvedEvent.EventHandlerType,
                    this,
                    handlerMethod);
                hitResolvedEvent.AddEventHandler(null, handler);
                _steelAndBoneHitResolvedEvent = hitResolvedEvent;
                _steelAndBoneHitResolvedHandler = handler;
                Logger.LogInfo(
                    "Steel and Bone target-aware hit-marker integration is active.");
                return true;
            }
            catch (Exception exception)
            {
                UnsubscribeSteelAndBoneHitFeedback();
                _steelAndBoneApiUnavailableForSession = true;
                LogSteelAndBoneApiFailure(
                    "Could not subscribe to Steel and Bone hit feedback: "
                    + exception.Message);
                return false;
            }
        }

        private bool ResolveKillingBlowMasteryExecutionVisualApi()
        {
            if (_killingBlowMasteryTryGetExecutionVisualStateMethod != null
                && _killingBlowMasteryTryGetExecutionQualityMethod != null
                && _killingBlowMasteryResolvedEvent != null
                && _killingBlowMasteryResolvedHandler != null)
            {
                return true;
            }

            if (_killingBlowMasteryApiUnavailableForSession)
            {
                return false;
            }

            float now = Time.unscaledTime;
            if (now < _nextKillingBlowMasteryApiResolveTime)
            {
                return false;
            }

            _nextKillingBlowMasteryApiResolveTime = now + 0.5f;
            BepInEx.PluginInfo pluginInfo;
            if (!Chainloader.PluginInfos.TryGetValue(
                    KillingBlowMasteryPluginGuid,
                    out pluginInfo)
                || pluginInfo == null)
            {
                _killingBlowMasteryApiUnavailableForSession = true;
                return false;
            }

            BaseUnityPlugin plugin = pluginInfo.Instance as BaseUnityPlugin;
            if (plugin == null)
            {
                return false;
            }

            Type apiType = plugin.GetType().Assembly.GetType(
                KillingBlowMasteryExecutionVisualApiTypeName,
                false);
            FieldInfo apiVersionField = apiType == null
                ? null
                : apiType.GetField(
                    "ApiVersion",
                    BindingFlags.Public | BindingFlags.Static);
            MethodInfo tryGetStateMethod = apiType == null
                ? null
                : apiType.GetMethod(
                    "TryGetState",
                    BindingFlags.Public | BindingFlags.Static);
            MethodInfo tryGetQualityMethod = apiType == null
                ? null
                : apiType.GetMethod(
                    "TryGetExecutionCorpseQuality",
                    BindingFlags.Public | BindingFlags.Static);
            Type killingBlowApiType = plugin.GetType().Assembly.GetType(
                KillingBlowMasteryKillingBlowApiTypeName,
                false);
            FieldInfo killingBlowApiVersionField = killingBlowApiType == null
                ? null
                : killingBlowApiType.GetField(
                    "ApiVersion",
                    BindingFlags.Public | BindingFlags.Static);
            EventInfo killingBlowResolvedEvent = killingBlowApiType == null
                ? null
                : killingBlowApiType.GetEvent(
                    "Resolved",
                    BindingFlags.Public | BindingFlags.Static);
            if (apiVersionField == null
                || !object.Equals(apiVersionField.GetRawConstantValue(), 2)
                || tryGetStateMethod == null
                || tryGetQualityMethod == null
                || killingBlowApiVersionField == null
                || !object.Equals(
                    killingBlowApiVersionField.GetRawConstantValue(),
                    1)
                || killingBlowResolvedEvent == null
                || killingBlowResolvedEvent.EventHandlerType == null)
            {
                _killingBlowMasteryApiUnavailableForSession = true;
                LogKillingBlowMasteryApiFailure(
                    "Killing Blow Mastery is loaded, but execution-visual API v2 or killing-blow API v1 is unavailable.");
                return false;
            }

            try
            {
                MethodInfo handlerMethod = GetType().GetMethod(
                    nameof(OnKillingBlowMasteryResolved),
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Delegate handler = Delegate.CreateDelegate(
                    killingBlowResolvedEvent.EventHandlerType,
                    this,
                    handlerMethod);
                killingBlowResolvedEvent.AddEventHandler(null, handler);
                _killingBlowMasteryResolvedEvent = killingBlowResolvedEvent;
                _killingBlowMasteryResolvedHandler = handler;
                _killingBlowMasteryTryGetExecutionVisualStateMethod =
                    tryGetStateMethod;
                _killingBlowMasteryTryGetExecutionQualityMethod =
                    tryGetQualityMethod;
                Logger.LogInfo(
                    "Killing Blow Mastery killing-blow and execution-preview integration is active.");
                return true;
            }
            catch (Exception exception)
            {
                UnsubscribeKillingBlowMastery();
                _killingBlowMasteryApiUnavailableForSession = true;
                LogKillingBlowMasteryApiFailure(
                    "Could not subscribe to Killing Blow Mastery feedback: "
                    + exception.Message);
                return false;
            }
        }

        private bool TryReadExecutionVisualState(
            out int sequence,
            out int phase,
            out object target,
            out float progress01,
            out bool targetDeathConfirmed)
        {
            sequence = 0;
            phase = 0;
            target = null;
            progress01 = 0.0f;
            targetDeathConfirmed = false;
            if (!ResolveKillingBlowMasteryExecutionVisualApi())
            {
                return false;
            }

            object[] arguments = { 0, 0, null, 0.0f, false };
            try
            {
                object result =
                    _killingBlowMasteryTryGetExecutionVisualStateMethod.Invoke(
                        null,
                        arguments);
                if (!(result is bool) || !(bool)result)
                {
                    return false;
                }

                sequence = Convert.ToInt32(
                    arguments[0],
                    CultureInfo.InvariantCulture);
                phase = Convert.ToInt32(
                    arguments[1],
                    CultureInfo.InvariantCulture);
                target = arguments[2];
                progress01 = Mathf.Clamp01(Convert.ToSingle(
                    arguments[3],
                    CultureInfo.InvariantCulture));
                targetDeathConfirmed = arguments[4] is bool
                    && (bool)arguments[4];
                return target != null;
            }
            catch (Exception exception)
            {
                _killingBlowMasteryApiUnavailableForSession = true;
                UnsubscribeKillingBlowMastery();
                LogKillingBlowMasteryApiFailure(
                    "Could not read Killing Blow Mastery execution state: "
                    + exception.Message);
                return false;
            }
        }

        private bool TryGetExecutionKillingBlowTier(
            object target,
            out int tier,
            out float quality01)
        {
            tier = 0;
            quality01 = 0f;
            if (!ResolveKillingBlowMasteryExecutionVisualApi())
            {
                return false;
            }

            object[] qualityArguments = { target, 0, 0.0f };
            try
            {
                object qualityResult =
                    _killingBlowMasteryTryGetExecutionQualityMethod.Invoke(
                        null,
                        qualityArguments);
                if (!(qualityResult is bool) || !(bool)qualityResult)
                {
                    return false;
                }

                tier = Mathf.Clamp(Convert.ToInt32(
                    qualityArguments[1],
                    CultureInfo.InvariantCulture), 1, 4);
                quality01 = Mathf.Clamp01(Convert.ToSingle(
                    qualityArguments[2], CultureInfo.InvariantCulture));
                return true;
            }
            catch (Exception exception)
            {
                _killingBlowMasteryApiUnavailableForSession = true;
                UnsubscribeKillingBlowMastery();
                LogKillingBlowMasteryApiFailure(
                    "Could not read Killing Blow Mastery's execution corpse quality: "
                    + exception.Message);
                return false;
            }
        }

        private void UpdateExecutionPresentation()
        {
            if (_steelAndBoneHitMarkersEnabled == null
                || !_steelAndBoneHitMarkersEnabled.Value
                || _killingBlowOverlaysEnabled == null
                || !_killingBlowOverlaysEnabled.Value)
            {
                ClearExecutionPreview();
                return;
            }

            int sequence;
            int phase;
            object target;
            float progress01;
            bool targetDeathConfirmed;
            if (!TryReadExecutionVisualState(
                    out sequence,
                    out phase,
                    out target,
                    out progress01,
                    out targetDeathConfirmed))
            {
                ClearExecutionPreview();
                return;
            }

            if (phase == ExecutionPhaseCompleted
                && sequence == _lastCompletedExecutionSequence)
            {
                return;
            }

            bool changedExecution = !_executionPreviewActive
                || !ReferenceEquals(target, _executionPreviewTarget)
                || (sequence != 0
                    && sequence != _executionPreviewSequence);
            if (changedExecution)
            {
                int tier;
                if (!TryGetExecutionKillingBlowTier(target, out tier, out float quality01))
                {
                    ClearExecutionPreview();
                    return;
                }

                _executionPreviewActive = true;
                _executionPreviewTarget = target;
                _executionPreviewTier = tier;
                _executionPreviewQuality01 = quality01;
                _executionPreviewSequence = sequence;
                _executionHandoffStarted = false;
                _pendingExecutionKillingBlow = null;
                if (phase == ExecutionPhaseActive)
                {
                    _hitMarkerActive = false;
                }
                ApplyReticleState();
            }
            else if (_executionPreviewSequence == 0 && sequence != 0)
            {
                _executionPreviewSequence = sequence;
            }

            _executionPreviewPhase = phase;
            _executionPreviewProgress01 = progress01;
            _executionPreviewDeathConfirmed = targetDeathConfirmed;

            if (phase == ExecutionPhaseActive
                && targetDeathConfirmed
                && progress01 >= ExecutionHandoffProgress
                && !_executionHandoffStarted)
            {
                _executionHandoffStarted = true;
                StartExecutionCompletionHitMarker(
                    _pendingExecutionKillingBlow);
            }

            if (phase == ExecutionPhaseCompleted)
            {
                if (targetDeathConfirmed
                    && !_executionHandoffStarted)
                {
                    StartExecutionCompletionHitMarker(
                        _pendingExecutionKillingBlow);
                }
                _lastCompletedExecutionSequence = sequence;
                ClearExecutionPreview();
                ApplyReticleState();
                return;
            }

            ApplyExecutionPreviewVisual();
        }

        private void ApplyExecutionPreviewVisual()
        {
            if (_executionPreviewImage == null
                || _executionPreviewRect == null
                || !_executionPreviewActive
                || _executionHandoffStarted)
            {
                SetImageEnabled(_executionPreviewBaseImage, false);
                SetImageEnabled(_executionPreviewImage, false);
                return;
            }

            ReticleAsset asset;
            _killingBlowOverlayAssets.TryGetValue(
                _executionPreviewTier,
                out asset);
            Sprite sprite = asset == null ? null : asset.Sprite;
            if (sprite == null)
            {
                SetImageEnabled(_executionPreviewBaseImage, false);
                SetImageEnabled(_executionPreviewImage, false);
                return;
            }

            float tintProgress = _executionPreviewPhase == ExecutionPhaseReady
                ? 0.0f
                : Mathf.Clamp01(
                    _executionPreviewProgress01
                    / ExecutionTintCompleteProgress);
            Color color = Color.Lerp(
                Color.white,
                new Color32(0x8C, 0x00, 0x03, 0xFF),
                Mathf.SmoothStep(0.0f, 1.0f, tintProgress));
            float unitConversion = GetSizeUnitConversion(
                GetCanvasScaleFactor());
            float size = Mathf.Clamp(_baseSizePixels.Value, 4f, 256f)
                * Mathf.Clamp(_killingBlowSizeMultiplier.Value, 0.5f, 3f)
                * GetQualityVisualScale(_executionPreviewQuality01)
                * unitConversion;
            ReticleAsset baseAsset;
            _hitMarkerAssets.TryGetValue(
                HitMarkerFrame.Neutral,
                out baseAsset);
            if (_executionPreviewBaseImage != null)
            {
                _executionPreviewBaseImage.sprite = baseAsset == null
                    ? null
                    : baseAsset.Sprite;
                _executionPreviewBaseImage.color = color;
                _executionPreviewBaseImage.enabled =
                    _executionPreviewBaseImage.sprite != null
                    && color.a > 0.0f;
            }
            _executionPreviewImage.sprite = sprite;
            _executionPreviewImage.color = color;
            _executionPreviewRect.sizeDelta = new Vector2(size, size);
            _executionPreviewRect.anchoredPosition = Vector2.zero;
            _executionPreviewRect.localRotation = Quaternion.identity;
            _executionPreviewRect.localScale = Vector3.one;
            _executionPreviewImage.enabled = color.a > 0.0f;
            _executionPreviewImage.transform.SetAsLastSibling();
        }

        private void ClearExecutionPreview()
        {
            bool wasActive = _executionPreviewActive;
            _executionPreviewActive = false;
            _executionPreviewSequence = 0;
            _executionPreviewPhase = 0;
            _executionPreviewTarget = null;
            _executionPreviewTier = 0;
            _executionPreviewProgress01 = 0.0f;
            _executionPreviewDeathConfirmed = false;
            _executionHandoffStarted = false;
            _pendingExecutionKillingBlow = null;
            SetImageEnabled(_executionPreviewBaseImage, false);
            SetImageEnabled(_executionPreviewImage, false);
            if (wasActive && _enabled != null && _enabled.Value)
            {
                ApplyReticleState();
            }
        }

        private void LogKillingBlowMasteryApiFailure(string message)
        {
            if (_killingBlowMasteryApiFailureLogged)
            {
                return;
            }

            _killingBlowMasteryApiFailureLogged = true;
            Logger.LogWarning(message);
        }

        private static object ReadApiSnapshotMember(
            object snapshot,
            string memberName)
        {
            if (snapshot == null || string.IsNullOrEmpty(memberName))
            {
                return null;
            }

            const BindingFlags flags = BindingFlags.Instance
                | BindingFlags.Public;
            PropertyInfo property = snapshot.GetType().GetProperty(
                memberName,
                flags);
            if (property != null && property.CanRead)
            {
                return property.GetValue(snapshot, null);
            }
            FieldInfo field = snapshot.GetType().GetField(
                memberName,
                flags);
            return field == null ? null : field.GetValue(snapshot);
        }

        private static bool ReadApiSnapshotBool(
            object snapshot,
            string memberName,
            bool fallback)
        {
            try
            {
                object value = ReadApiSnapshotMember(snapshot, memberName);
                return value == null
                    ? fallback
                    : Convert.ToBoolean(value, CultureInfo.InvariantCulture);
            }
            catch
            {
                return fallback;
            }
        }

        private static int ReadApiSnapshotInt(
            object snapshot,
            string memberName,
            int fallback)
        {
            try
            {
                object value = ReadApiSnapshotMember(snapshot, memberName);
                return value == null
                    ? fallback
                    : Convert.ToInt32(value, CultureInfo.InvariantCulture);
            }
            catch
            {
                return fallback;
            }
        }

        private static float ReadApiSnapshotFloat(
            object snapshot,
            string memberName,
            float fallback)
        {
            try
            {
                object value = ReadApiSnapshotMember(snapshot, memberName);
                float converted = value == null
                    ? fallback
                    : Convert.ToSingle(value, CultureInfo.InvariantCulture);
                return float.IsNaN(converted) || float.IsInfinity(converted)
                    ? fallback
                    : converted;
            }
            catch
            {
                return fallback;
            }
        }

        private void OnSteelAndBoneHitResolved(object snapshot)
        {
            object target = ReadApiSnapshotMember(snapshot, "Target");
            object damage = ReadApiSnapshotMember(snapshot, "Damage");
            bool playerAttack = ReadApiSnapshotBool(
                snapshot,
                "PlayerAttack",
                false);
            if (_enabled == null
                || !_enabled.Value
                || _steelAndBoneHitMarkersEnabled == null
                || !_steelAndBoneHitMarkersEnabled.Value
                || !ShouldAcceptHitMarker(playerAttack))
            {
                return;
            }

            PendingKillingBlowFeedback feedback =
                new PendingKillingBlowFeedback
                {
                    Target = target,
                    Damage = damage,
                    VisualEffectiveness = ReadApiSnapshotFloat(
                        snapshot,
                        "VisualEffectivenessMultiplier",
                        1.0f),
                    Immune = ReadApiSnapshotBool(
                        snapshot,
                        "Immune",
                        false),
                    Critical = ReadApiSnapshotBool(
                        snapshot,
                        "Critical",
                        false),
                    WeakSpot = ReadApiSnapshotBool(
                        snapshot,
                        "WeakSpot",
                        false),
                    DamageOverTime = ReadApiSnapshotBool(
                        snapshot,
                        "DamageOverTime",
                        false),
                    PlayerAttack = playerAttack,
                    SteelAndBone = true,
                    Color = Convert.ToString(
                        ReadApiSnapshotMember(snapshot, "Color"),
                        CultureInfo.InvariantCulture),
                    Duration = ReadApiSnapshotFloat(
                        snapshot,
                        "DurationSeconds",
                        StandaloneExecutionCompletionDurationSeconds)
                };
            bool targetHealthDepleted = ReadApiSnapshotBool(
                snapshot,
                "TargetHealthDepleted",
                false);
            if (targetHealthDepleted
                && ResolveKillingBlowMasteryExecutionVisualApi())
            {
                PendingKillingBlowFeedback killingBlow =
                    ConsumePendingKillingBlowFeedback(target, damage);
                if (killingBlow != null)
                {
                    feedback.Tier = killingBlow.Tier;
                    feedback.Quality01 = killingBlow.Quality01;
                    feedback.PlayerAttack = killingBlow.PlayerAttack;
                    HandleKillingBlowFeedback(feedback);
                    return;
                }

                _pendingLethalHitFeedback = feedback;
                _pendingLethalHitDamage = damage;
                _pendingLethalHitExpiresAt = Time.unscaledTime
                    + KillingBlowCorrelationSeconds;
                return;
            }

            if (playerAttack
                && _executionPreviewActive
                && (_executionPreviewPhase == ExecutionPhaseActive
                    || _executionPreviewPhase == ExecutionPhaseCompleted))
            {
                return;
            }

            StartResolvedHitMarker(feedback);
        }

        private void OnKillingBlowMasteryResolved(object snapshot)
        {
            object target = ReadApiSnapshotMember(snapshot, "Target");
            object damage = ReadApiSnapshotMember(snapshot, "Damage");
            int tier = Mathf.Clamp(
                ReadApiSnapshotInt(snapshot, "QualityTier", 0),
                0,
                4);
            int sourceKind = ReadApiSnapshotInt(snapshot, "SourceKind", 0);
            bool playerAttack = sourceKind == 1;
            if (_enabled == null
                || !_enabled.Value
                || _steelAndBoneHitMarkersEnabled == null
                || !_steelAndBoneHitMarkersEnabled.Value
                || _killingBlowOverlaysEnabled == null
                || !_killingBlowOverlaysEnabled.Value
                || (sourceKind != 1 && sourceKind != 2)
                || !ShouldAcceptHitMarker(playerAttack))
            {
                return;
            }

            UpdateExecutionPresentation();
            PendingKillingBlowFeedback feedback =
                ConsumePendingLethalHitFeedback(target, damage);
            bool enrichedBySteelAndBone = feedback != null;
            if (feedback == null)
            {
                feedback = new PendingKillingBlowFeedback
                {
                    Target = target,
                    Damage = damage,
                    VisualEffectiveness = 1.0f,
                    PlayerAttack = playerAttack,
                    Color = "#8C0003FF",
                    Duration = StandaloneExecutionCompletionDurationSeconds
                };
            }
            feedback.Target = target;
            feedback.Damage = damage;
            feedback.Tier = tier;
            feedback.Quality01 = Mathf.Clamp01(
                ReadApiSnapshotFloat(snapshot, "Quality01", 0f));
            feedback.PlayerAttack = playerAttack;
            if (!enrichedBySteelAndBone
                && _steelAndBoneHitResolvedEvent != null
                && _steelAndBoneHitResolvedHandler != null)
            {
                _pendingKillingBlowFeedback = feedback;
                _pendingKillingBlowExpiresAt = Time.unscaledTime
                    + KillingBlowCorrelationSeconds;
                return;
            }

            HandleKillingBlowFeedback(feedback);
        }

        private void HandleKillingBlowFeedback(
            PendingKillingBlowFeedback feedback)
        {
            object target = feedback.Target;
            if (_executionPreviewActive
                && ReferenceEquals(target, _executionPreviewTarget)
                && (_executionPreviewPhase == ExecutionPhaseActive
                    || _executionPreviewPhase == ExecutionPhaseCompleted))
            {
                _pendingExecutionKillingBlow = feedback;
                if (_executionHandoffStarted)
                {
                    if (feedback.SteelAndBone)
                    {
                        StartKillingBlowHitMarker(feedback);
                    }
                    return;
                }
                if (_executionPreviewDeathConfirmed
                    && _executionPreviewProgress01
                        >= ExecutionHandoffProgress
                    && !_executionHandoffStarted)
                {
                    _executionHandoffStarted = true;
                    StartExecutionCompletionHitMarker(feedback);
                }
                return;
            }

            StartKillingBlowHitMarker(feedback);
        }

        private PendingKillingBlowFeedback ConsumePendingKillingBlowFeedback(
            object target,
            object damage)
        {
            PendingKillingBlowFeedback feedback =
                _pendingKillingBlowFeedback;
            if (feedback == null
                || Time.unscaledTime > _pendingKillingBlowExpiresAt
                || (damage != null
                    && feedback.Damage != null
                    && !ReferenceEquals(damage, feedback.Damage))
                || ((damage == null || feedback.Damage == null)
                    && !ReferenceEquals(target, feedback.Target)))
            {
                return null;
            }

            ClearPendingKillingBlowFeedback();
            return feedback;
        }

        private PendingKillingBlowFeedback ConsumePendingLethalHitFeedback(
            object target,
            object damage)
        {
            PendingKillingBlowFeedback feedback =
                _pendingLethalHitFeedback;
            if (feedback == null
                || Time.unscaledTime > _pendingLethalHitExpiresAt
                || (damage != null
                    && _pendingLethalHitDamage != null
                    && !ReferenceEquals(damage, _pendingLethalHitDamage))
                || ((damage == null || _pendingLethalHitDamage == null)
                    && !ReferenceEquals(target, feedback.Target)))
            {
                return null;
            }

            ClearPendingLethalHitFeedback();
            return feedback;
        }

        private void FlushPendingLethalHitFeedback()
        {
            if (_pendingLethalHitFeedback == null
                || Time.unscaledTime < _pendingLethalHitExpiresAt)
            {
                return;
            }

            PendingKillingBlowFeedback feedback =
                _pendingLethalHitFeedback;
            ClearPendingLethalHitFeedback();
            if (_enabled != null
                && _enabled.Value
                && ShouldAcceptHitMarker(feedback.PlayerAttack))
            {
                StartResolvedHitMarker(feedback);
            }
        }

        private void FlushPendingKillingBlowFeedback()
        {
            if (_pendingKillingBlowFeedback == null
                || Time.unscaledTime < _pendingKillingBlowExpiresAt)
            {
                return;
            }

            PendingKillingBlowFeedback feedback =
                _pendingKillingBlowFeedback;
            ClearPendingKillingBlowFeedback();
            if (_enabled != null
                && _enabled.Value
                && _steelAndBoneHitMarkersEnabled != null
                && _steelAndBoneHitMarkersEnabled.Value
                && ShouldAcceptHitMarker(feedback.PlayerAttack))
            {
                HandleKillingBlowFeedback(feedback);
            }
        }

        private void ClearPendingLethalHitFeedback()
        {
            _pendingLethalHitFeedback = null;
            _pendingLethalHitDamage = null;
            _pendingLethalHitExpiresAt = 0.0f;
        }

        private void ClearPendingKillingBlowFeedback()
        {
            _pendingKillingBlowFeedback = null;
            _pendingKillingBlowExpiresAt = 0.0f;
        }

        private void StartResolvedHitMarker(
            PendingKillingBlowFeedback feedback)
        {
            float durationMultiplier = Mathf.Clamp(
                _hitMarkerDurationMultiplier.Value,
                0.1f,
                2f);
            float duration = Mathf.Clamp(
                feedback.Duration,
                0.05f,
                10f)
                * durationMultiplier;

            _activeHitMarkerFrame = ResolveHitMarkerFrame(
                feedback.VisualEffectiveness,
                feedback.Immune);
            _activeHitMarkerCritical = feedback.Critical;
            _activeHitMarkerWeakSpot = feedback.WeakSpot;
            _activeHitMarkerDamageOverTime = feedback.DamageOverTime;
            _activeHitMarkerPlayerAttack = feedback.PlayerAttack;
            _activeKillingBlowTier = 0;
            _activeHitMarkerColor = ParseColor(feedback.Color);
            _activeHitMarkerStartedAt = Time.unscaledTime;
            _activeHitMarkerEndsAt = _activeHitMarkerStartedAt + duration;
            _hitMarkerActive = true;
            ApplyReticleState();
        }

        private void StartExecutionCompletionHitMarker(
            PendingKillingBlowFeedback feedback)
        {
            if (feedback != null)
            {
                StartKillingBlowHitMarker(feedback);
                return;
            }

            StartKillingBlowHitMarker(
                new PendingKillingBlowFeedback
                {
                    Target = _executionPreviewTarget,
                    Tier = _executionPreviewTier,
                    Quality01 = _executionPreviewQuality01,
                    VisualEffectiveness = 1.0f,
                    PlayerAttack = true,
                    Color = "#8C0003FF",
                    Duration = StandaloneExecutionCompletionDurationSeconds
                });
        }

        private void StartKillingBlowHitMarker(
            PendingKillingBlowFeedback feedback)
        {
            float normalDurationMultiplier = Mathf.Clamp(
                _hitMarkerDurationMultiplier.Value,
                0.1f,
                2f);
            float killingBlowDurationMultiplier = _killingBlowDurationMultiplier == null
                ? 1.5f
                : Mathf.Clamp(_killingBlowDurationMultiplier.Value, 0.1f, 3f);

            _activeHitMarkerFrame = ResolveHitMarkerFrame(
                feedback.VisualEffectiveness,
                feedback.Immune);
            _activeHitMarkerCritical = feedback.Critical;
            _activeHitMarkerWeakSpot = feedback.WeakSpot;
            _activeHitMarkerDamageOverTime = feedback.DamageOverTime;
            _activeHitMarkerPlayerAttack = feedback.PlayerAttack;
            _activeKillingBlowTier = Mathf.Clamp(feedback.Tier, 0, 4);
            _activeKillingBlowQuality01 = feedback.Quality01;
            _activeHitMarkerColor = new Color32(0x8C, 0x00, 0x03, 0xFF);
            _activeHitMarkerStartedAt = Time.unscaledTime;
            _activeHitMarkerEndsAt = _activeHitMarkerStartedAt
                + Mathf.Clamp(feedback.Duration, 0.05f, 10f)
                * normalDurationMultiplier
                * killingBlowDurationMultiplier
                * GetKillingBlowTierDurationMultiplier(_activeKillingBlowTier);
            _hitMarkerActive = true;
            ApplyReticleState();
        }

        private bool ShouldAcceptHitMarker(bool playerAttack)
        {
            if (!playerAttack
                && (_includeSummonAttacks == null
                    || !_includeSummonAttacks.Value))
            {
                return false;
            }

            return playerAttack
                || !_hitMarkerActive
                || !_activeHitMarkerPlayerAttack
                || Time.unscaledTime >= _activeHitMarkerEndsAt;
        }

        private static float GetKillingBlowTierDurationMultiplier(int tier)
        {
            switch (tier)
            {
                case 2: return 1.33f;
                case 3: return 1.67f;
                case 4: return 2.00f;
                default: return 1.0f;
            }
        }

        private static HitMarkerFrame ResolveHitMarkerFrame(
            float effectivenessMultiplier,
            bool immune)
        {
            if (immune)
            {
                return HitMarkerFrame.Blocked;
            }

            if (float.IsNaN(effectivenessMultiplier)
                || float.IsInfinity(effectivenessMultiplier))
            {
                return HitMarkerFrame.Neutral;
            }

            if (effectivenessMultiplier < 0.35f)
            {
                return HitMarkerFrame.ExtremeResistance;
            }
            if (effectivenessMultiplier < 0.70f)
            {
                return HitMarkerFrame.StrongResistance;
            }
            if (effectivenessMultiplier < 0.95f)
            {
                return HitMarkerFrame.MildResistance;
            }
            if (effectivenessMultiplier <= 1.05f)
            {
                return HitMarkerFrame.Neutral;
            }
            if (effectivenessMultiplier <= 1.10f)
            {
                return HitMarkerFrame.MildWeakness;
            }
            if (effectivenessMultiplier <= 1.20f)
            {
                return HitMarkerFrame.StrongWeakness;
            }

            return HitMarkerFrame.ExtremeWeakness;
        }

        private bool IsHitMarkerActive()
        {
            if (!_hitMarkerActive
                || _steelAndBoneHitMarkersEnabled == null
                || !_steelAndBoneHitMarkersEnabled.Value)
            {
                _hitMarkerActive = false;
                return false;
            }

            if (Time.unscaledTime < _activeHitMarkerEndsAt)
            {
                return true;
            }

            _hitMarkerActive = false;
            return false;
        }

        private void ApplyHitMarkerVisual()
        {
            if (_hitMarkerImage == null || _hitMarkerRootRect == null)
            {
                return;
            }

            ReticleAsset baseAsset;
            _hitMarkerAssets.TryGetValue(_activeHitMarkerFrame, out baseAsset);
            Sprite sprite = baseAsset == null ? null : baseAsset.Sprite;
            if (sprite == null
                && _hitMarkerAssets.TryGetValue(
                    HitMarkerFrame.Neutral,
                    out baseAsset))
            {
                sprite = baseAsset.Sprite;
            }

            if (sprite == null)
            {
                SetHitMarkerVisualsEnabled(false);
                SetHitMarkerOverlaysEnabled(false, false, false, false);
                return;
            }

            _reticleObject.SetActive(true);
            _reticleImage.enabled = false;
            _hitMarkerImage.sprite = sprite;
            _hitMarkerImage.enabled = true;
            ApplyHitMarkerLayer(
                _directHitMarkerImage,
                _directHitMarkerOverlay.Sprite,
                !_activeHitMarkerDamageOverTime
                    && _activeKillingBlowTier == 0);
            ApplyHitMarkerLayer(
                _weakSpotHitMarkerImage,
                _weakSpotHitMarkerOverlay.Sprite,
                _activeHitMarkerWeakSpot);
            ApplyHitMarkerLayer(
                _criticalHitMarkerImage,
                _criticalHitMarkerOverlay.Sprite,
                _activeHitMarkerCritical);
            ReticleAsset killingBlowAsset;
            _killingBlowOverlayAssets.TryGetValue(
                _activeKillingBlowTier,
                out killingBlowAsset);
            ApplyHitMarkerLayer(
                _killingBlowHitMarkerImage,
                killingBlowAsset == null ? null : killingBlowAsset.Sprite,
                _killingBlowOverlaysEnabled != null
                    && _killingBlowOverlaysEnabled.Value
                    && _activeKillingBlowTier >= 1
                    && _activeKillingBlowTier <= 4);
            if (_killingBlowHitMarkerImage != null)
            {
                _killingBlowHitMarkerImage.transform.SetAsLastSibling();
            }
            ApplyHitMarkerLayout();
            UpdateHitMarkerAnimation();
        }

        private void ApplyHitMarkerLayout()
        {
            if (_hitMarkerRootRect == null)
            {
                return;
            }

            float sizeMultiplier = _activeKillingBlowTier >= 1
                ? _killingBlowSizeMultiplier.Value
                : _activeHitMarkerDamageOverTime
                    ? _hitMarkerDamageOverTimeSizeMultiplier.Value
                    : _hitMarkerSizeMultiplier.Value;
            float unitConversion = GetSizeUnitConversion(
                GetCanvasScaleFactor());
            float size = Mathf.Clamp(_baseSizePixels.Value, 4f, 256f)
                * Mathf.Clamp(sizeMultiplier, 0.5f, 3f)
                * (_activeKillingBlowTier >= 1
                    ? GetQualityVisualScale(_activeKillingBlowQuality01) : 1f)
                * unitConversion;
            _hitMarkerRootRect.sizeDelta = new Vector2(size, size);
            _hitMarkerRootRect.anchoredPosition = Vector2.zero;
            _hitMarkerRootRect.localRotation = Quaternion.identity;
            _hitMarkerRootRect.SetAsLastSibling();
        }

        private void ApplyHitMarkerLayer(
            Image image,
            Sprite sprite,
            bool enabled)
        {
            if (image == null)
            {
                return;
            }

            image.sprite = sprite;
            image.enabled = enabled && sprite != null;
        }

        private void UpdateHitMarkerAnimation()
        {
            if (!_hitMarkerActive || _hitMarkerImage == null)
            {
                return;
            }

            float duration = Mathf.Max(
                0.05f,
                _activeHitMarkerEndsAt - _activeHitMarkerStartedAt);
            float progress = Mathf.Clamp01(
                (Time.unscaledTime - _activeHitMarkerStartedAt) / duration);
            if (progress >= 1f)
            {
                _hitMarkerActive = false;
                ApplyReticleState();
                return;
            }

            float fadeStart = 1f - HitMarkerFadeFraction;
            float alpha = progress <= fadeStart
                ? 1f
                : 1f - Mathf.InverseLerp(fadeStart, 1f, progress);
            Color color = _activeHitMarkerColor;
            color.a *= alpha;
            if (!_executionHandoffStarted)
            {
                color.a *= UnderlyingCrosshairOpacityMultiplier();
            }
            _hitMarkerImage.color = color;
            if (_directHitMarkerImage != null)
            {
                _directHitMarkerImage.color = color;
            }
            if (_weakSpotHitMarkerImage != null)
            {
                _weakSpotHitMarkerImage.color = color;
            }
            if (_criticalHitMarkerImage != null)
            {
                _criticalHitMarkerImage.color = color;
            }
            if (_killingBlowHitMarkerImage != null)
            {
                _killingBlowHitMarkerImage.color = color;
            }

            float settle = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress / 0.2f));
            float scale = Mathf.Lerp(HitMarkerInitialScale, 1f, settle);
            if (_activeKillingBlowTier >= 1)
            {
                scale = Mathf.Min(scale,
                    GetQualityVisualScale(1f)
                        / GetQualityVisualScale(_activeKillingBlowQuality01));
            }
            if (_hitMarkerRootRect != null)
            {
                _hitMarkerRootRect.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private void SetHitMarkerVisualsEnabled(bool enabled)
        {
            SetImageEnabled(_hitMarkerImage, enabled);
            if (!enabled && _hitMarkerRootRect != null)
            {
                _hitMarkerRootRect.localScale = Vector3.one;
            }
        }

        private void SetHitMarkerOverlaysEnabled(
            bool directHit,
            bool weakSpot,
            bool critical,
            bool killingBlow)
        {
            if (_directHitMarkerImage != null)
            {
                _directHitMarkerImage.enabled = directHit;
            }
            if (_weakSpotHitMarkerImage != null)
            {
                _weakSpotHitMarkerImage.enabled = weakSpot;
            }
            if (_criticalHitMarkerImage != null)
            {
                _criticalHitMarkerImage.enabled = critical;
            }
            if (_killingBlowHitMarkerImage != null)
            {
                _killingBlowHitMarkerImage.enabled = killingBlow;
            }
        }

        private void LogSteelAndBoneApiFailure(string message)
        {
            if (_steelAndBoneApiFailureLogged)
            {
                return;
            }

            _steelAndBoneApiFailureLogged = true;
            Logger.LogWarning(message);
        }

        private void UnsubscribeSteelAndBoneHitFeedback()
        {
            if (_steelAndBoneHitResolvedEvent == null)
            {
                return;
            }

            try
            {
                if (_steelAndBoneHitResolvedEvent != null
                    && _steelAndBoneHitResolvedHandler != null)
                {
                    _steelAndBoneHitResolvedEvent.RemoveEventHandler(
                        null,
                        _steelAndBoneHitResolvedHandler);
                }
            }
            catch (Exception exception)
            {
                LogSteelAndBoneApiFailure(
                    "Could not unsubscribe from Steel and Bone hit feedback: "
                    + exception.Message);
            }

            _steelAndBoneHitResolvedEvent = null;
            _steelAndBoneHitResolvedHandler = null;
            ClearPendingLethalHitFeedback();
            FlushPendingKillingBlowFeedback();
        }

        private void UnsubscribeKillingBlowMastery()
        {
            if (_killingBlowMasteryResolvedEvent != null
                && _killingBlowMasteryResolvedHandler != null)
            {
                try
                {
                    _killingBlowMasteryResolvedEvent.RemoveEventHandler(
                        null,
                        _killingBlowMasteryResolvedHandler);
                }
                catch (Exception exception)
                {
                    LogKillingBlowMasteryApiFailure(
                        "Could not unsubscribe from Killing Blow Mastery feedback: "
                        + exception.Message);
                }
            }

            _killingBlowMasteryResolvedEvent = null;
            _killingBlowMasteryResolvedHandler = null;
            _killingBlowMasteryTryGetExecutionVisualStateMethod = null;
            _killingBlowMasteryTryGetExecutionQualityMethod = null;
            _pendingExecutionKillingBlow = null;
            ClearPendingKillingBlowFeedback();
        }

        private Color ParseColor(string colorText)
        {
            Color color;
            if (ColorUtility.TryParseHtmlString(colorText, out color))
            {
                return color;
            }

            string warningKey = colorText ?? "<null>";
            if (_invalidColorsLogged.Add(warningKey))
            {
                Logger.LogWarning(
                    "Invalid reticle color '" + warningKey + "'. Using white.");
            }

            return Color.white;
        }

        private TargetState ReadCurrentTargetState()
        {
            if (_heroCrosshair == null || _getCurrentLocationTypeMethod == null)
            {
                return TargetState.Default;
            }

            try
            {
                object targetType =
                    _getCurrentLocationTypeMethod.Invoke(_heroCrosshair, null);
                if (ReferenceEquals(targetType, _hostileTargetType))
                {
                    return TargetState.Hostile;
                }

                if (ReferenceEquals(targetType, _nonHostileTargetType))
                {
                    return TargetState.NonHostile;
                }
            }
            catch (Exception exception)
            {
                if (!_targetReadFailureLogged)
                {
                    _targetReadFailureLogged = true;
                    Logger.LogWarning(
                        "Could not read the current crosshair target type: "
                        + exception.Message);
                }
            }

            return TargetState.Default;
        }

        private bool ReadWeaponsVisible(object hero)
        {
            if (hero == null || _weaponsVisibleGetter == null)
            {
                return true;
            }

            try
            {
                return (bool)_weaponsVisibleGetter.Invoke(hero, null);
            }
            catch (Exception exception)
            {
                if (!_weaponsVisibilityReadFailureLogged)
                {
                    _weaponsVisibilityReadFailureLogged = true;
                    Logger.LogWarning(
                        "Could not determine whether the hero's weapons are visible: "
                        + exception.Message);
                }

                return true;
            }
        }

        private bool ReadHeroMounted()
        {
            if (_mountedOpacityMultiplier == null
                || _mountedOpacityMultiplier.Value >= 0.999f
                || _heroCrosshair == null
                || _getHeroMethod == null
                || _mountedGetter == null)
            {
                return false;
            }

            try
            {
                object hero = _getHeroMethod.Invoke(_heroCrosshair, null);
                return hero != null && (bool)_mountedGetter.Invoke(hero, null);
            }
            catch (Exception exception)
            {
                if (!_mountedReadFailureLogged)
                {
                    _mountedReadFailureLogged = true;
                    Logger.LogWarning(
                        "Could not determine whether the hero is mounted: "
                        + exception.Message);
                }

                return false;
            }
        }

        private void RememberHeroMounted(bool mounted)
        {
            _lastHeroMounted = mounted;
            _hasLastHeroMounted = true;
        }

        private void ReadVersatileWeaponsSuppressedItems(
            object hero,
            out object suppressedMainHandItem,
            out object suppressedOffHandItem)
        {
            suppressedMainHandItem = null;
            suppressedOffHandItem = null;
            if (hero == null || !ResolveVersatileWeaponsApi())
            {
                return;
            }

            try
            {
                if (_mainHandItemGetter != null
                    && _versatileWeaponsIsMainHandSuppressed())
                {
                    suppressedMainHandItem = _mainHandItemGetter.Invoke(
                        hero,
                        null);
                }

                if (_offHandItemGetter != null
                    && _versatileWeaponsIsOffHandSuppressed())
                {
                    suppressedOffHandItem = _offHandItemGetter.Invoke(
                        hero,
                        null);
                }
            }
            catch (Exception exception)
            {
                _versatileWeaponsIsMainHandSuppressed = null;
                _versatileWeaponsIsOffHandSuppressed = null;
                _versatileWeaponsApiUnavailableForSession = true;
                if (!_versatileWeaponsApiFailureLogged)
                {
                    _versatileWeaponsApiFailureLogged = true;
                    Logger.LogWarning(
                        "Versatile Weapons hand-suppression integration failed and is disabled for this session: "
                        + exception.GetBaseException().Message);
                }
            }
        }

        private bool ResolveVersatileWeaponsApi()
        {
            if (_versatileWeaponsIsMainHandSuppressed != null
                && _versatileWeaponsIsOffHandSuppressed != null)
            {
                return true;
            }
            if (_versatileWeaponsApiUnavailableForSession)
            {
                return false;
            }

            BepInEx.PluginInfo pluginInfo;
            if (!Chainloader.PluginInfos.TryGetValue(
                    VersatileWeaponsPluginGuid,
                    out pluginInfo)
                || pluginInfo == null
                || pluginInfo.Instance == null)
            {
                _versatileWeaponsApiUnavailableForSession = true;
                LogVersatileWeaponsApiUnavailable(
                    "Versatile Weapons is not loaded; optional stowed-hand reticle awareness is inactive for this session.");
                return false;
            }

            Type apiType = pluginInfo.Instance.GetType().Assembly.GetType(
                VersatileWeaponsApiTypeName,
                false);
            MethodInfo mainMethod = apiType == null
                ? null
                : apiType.GetMethod(
                    "IsMainHandSuppressed",
                    BindingFlags.Public | BindingFlags.Static,
                    null,
                    Type.EmptyTypes,
                    null);
            MethodInfo offMethod = apiType == null
                ? null
                : apiType.GetMethod(
                    "IsOffHandSuppressed",
                    BindingFlags.Public | BindingFlags.Static,
                    null,
                    Type.EmptyTypes,
                    null);
            if (mainMethod == null
                || mainMethod.ReturnType != typeof(bool)
                || offMethod == null
                || offMethod.ReturnType != typeof(bool))
            {
                _versatileWeaponsApiUnavailableForSession = true;
                LogVersatileWeaponsApiUnavailable(
                    "Versatile Weapons is loaded, but its hand-suppression API is unavailable; stowed-hand reticle awareness is inactive for this session.");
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
                Logger.LogInfo(
                    "Versatile Weapons stowed-hand reticle awareness is active.");
                return true;
            }
            catch (Exception exception)
            {
                _versatileWeaponsApiUnavailableForSession = true;
                LogVersatileWeaponsApiUnavailable(
                    "Versatile Weapons hand-suppression API binding failed; stowed-hand reticle awareness is inactive for this session: "
                    + exception.GetBaseException().Message);
                return false;
            }
        }

        private void LogVersatileWeaponsApiUnavailable(string message)
        {
            if (_versatileWeaponsApiUnavailableLogged)
            {
                return;
            }

            _versatileWeaponsApiUnavailableLogged = true;
            Logger.LogInfo(message);
        }

        private ReticleContext ReadCurrentContext()
        {
            if (_heroCrosshair == null
                || _getHeroMethod == null
                || _allEquipmentSlotsField == null)
            {
                return ReticleContext.General;
            }

            try
            {
                object hero = _getHeroMethod.Invoke(_heroCrosshair, null);
                if (_useGeneralWhenHandsDown.Value
                    && !ReadWeaponsVisible(hero))
                {
                    return ReticleContext.General;
                }

                object inventory = hero == null
                    ? null
                    : _getHeroItemsMethod.Invoke(hero, null);
                IEnumerable slots =
                    _allEquipmentSlotsField.GetValue(null) as IEnumerable;
                if (inventory == null || slots == null)
                {
                    return ReticleContext.General;
                }

                object suppressedMainHandItem;
                object suppressedOffHandItem;
                ReadVersatileWeaponsSuppressedItems(
                    hero,
                    out suppressedMainHandItem,
                    out suppressedOffHandItem);

                bool hasMagic = false;
                foreach (object slot in slots)
                {
                    object item = _equippedItemMethod.Invoke(
                        null,
                        new[] { inventory, slot });
                    if (item == null)
                    {
                        continue;
                    }
                    if (ReferenceEquals(item, suppressedMainHandItem)
                        || ReferenceEquals(item, suppressedOffHandItem))
                    {
                        continue;
                    }

                    if ((bool)_isRangedGetter.Invoke(item, null))
                    {
                        return ReticleContext.Bow;
                    }

                    bool itemIsMagic = _magicDetection.Value
                        == MagicDetectionMode.AnyMagic
                            ? (bool)_isMagicGetter.Invoke(item, null)
                            : (bool)_isCastMagicGetter.Invoke(item, null);
                    hasMagic |= itemIsMagic;
                }

                return hasMagic
                    ? ReticleContext.Magic
                    : ReticleContext.General;
            }
            catch (Exception exception)
            {
                if (!_equipmentReadFailureLogged)
                {
                    _equipmentReadFailureLogged = true;
                    Logger.LogWarning(
                        "Could not determine the equipped reticle context: "
                        + exception.Message);
                }

                return ReticleContext.General;
            }
        }

        private ContextSettings SettingsFor(ReticleContext context)
        {
            if (context == ReticleContext.Bow)
            {
                return _bow;
            }

            if (context == ReticleContext.Magic)
            {
                return _magic;
            }

            return context == ReticleContext.BloodMagic ? _bloodMagic : _general;
        }

        private void AttachCrouchIndicator(Component viewComponent)
        {
            if (viewComponent == null)
            {
                return;
            }

            GameObject viewObject = viewComponent.gameObject;
            if (_crouchViewComponent == viewComponent)
            {
                ApplyCrouchIndicatorState();
                return;
            }

            RestoreCrouchIndicator();
            _crouchViewComponent = viewComponent;
            _crouchViewObject = viewObject;
            _tryRefreshCrouchVisibilityMethod = AccessTools.Method(
                viewComponent.GetType(),
                "TryRefreshVisibility",
                new[] { typeof(float).MakeByRefType() });
            if (_tryRefreshCrouchVisibilityMethod == null)
            {
                Logger.LogWarning(
                    "Could not resolve the vanilla crouch visibility sampler; the custom stealth eye will remain hidden.");
            }
            _crouchRect = viewObject.transform as RectTransform;
            if (_crouchRect != null)
            {
                _originalCrouchAnchoredPosition = _crouchRect.anchoredPosition;
                _hasOriginalCrouchAnchoredPosition = true;
            }
            _crouchCanvasGroup = viewObject.GetComponent<CanvasGroup>();
            if (_crouchCanvasGroup == null)
            {
                _crouchCanvasGroup = viewObject.AddComponent<CanvasGroup>();
                _ownsCrouchCanvasGroup = true;
                _originalCrouchAlpha = 1f;
            }
            else
            {
                _ownsCrouchCanvasGroup = false;
                _originalCrouchAlpha = _crouchCanvasGroup.alpha;
            }

            ApplyCrouchIndicatorState();
        }

        private void ApplyCrouchIndicatorState()
        {
            ApplyCrouchIndicatorOpacity();
            ApplyCrouchIndicatorPosition();
        }

        private void ApplyCrouchIndicatorOpacity()
        {
            if (_crouchCanvasGroup == null)
            {
                return;
            }

            _crouchCanvasGroup.alpha = _enabled != null && _enabled.Value
                ? 0f
                : _originalCrouchAlpha;
        }

        private void ApplyCrouchIndicatorPosition()
        {
            if (_crouchRect == null || !_hasOriginalCrouchAnchoredPosition)
            {
                return;
            }

            if (_enabled == null || !_enabled.Value)
            {
                _crouchRect.anchoredPosition = _originalCrouchAnchoredPosition;
                return;
            }

            _crouchRect.anchoredPosition = _originalCrouchAnchoredPosition;
        }

        private float SafeCrouchIndicatorOffset()
        {
            float offset = _crouchIndicatorVerticalOffset == null
                ? 0f
                : _crouchIndicatorVerticalOffset.Value;
            return float.IsNaN(offset) || float.IsInfinity(offset) ? 0f : offset;
        }

        private bool TryReadCrouchVisibility(out float visibility)
        {
            visibility = 0f;
            if (_crouchViewComponent == null
                || _tryRefreshCrouchVisibilityMethod == null)
            {
                return false;
            }

            try
            {
                object[] arguments = { 0f };
                _tryRefreshCrouchVisibilityMethod.Invoke(
                    _crouchViewComponent,
                    arguments);
                float easedVisibility = Convert.ToSingle(
                    arguments[0],
                    CultureInfo.InvariantCulture);
                visibility = UneaseCrouchVisibility(easedVisibility);
                return true;
            }
            catch (Exception exception)
            {
                if (!_crouchVisibilityReadFailureLogged)
                {
                    _crouchVisibilityReadFailureLogged = true;
                    Logger.LogWarning(
                        "Could not read crouch awareness for the custom stealth eye: "
                        + exception.GetBaseException().Message);
                }
                return false;
            }
        }

        private static float UneaseCrouchVisibility(float easedVisibility)
        {
            float eased = Mathf.Clamp01(easedVisibility);
            return eased < 0.5f
                ? eased * 0.1f
                : 0.05f + (eased - 0.5f) * 1.9f;
        }

        private void RestoreCrouchIndicator()
        {
            if (_crouchRect != null && _hasOriginalCrouchAnchoredPosition)
            {
                _crouchRect.anchoredPosition =
                    _originalCrouchAnchoredPosition;
            }

            if (_crouchCanvasGroup != null)
            {
                _crouchCanvasGroup.alpha = _originalCrouchAlpha;
                if (_ownsCrouchCanvasGroup)
                {
                    UnityEngine.Object.Destroy(_crouchCanvasGroup);
                }
            }

            _crouchCanvasGroup = null;
            _crouchRect = null;
            _crouchViewObject = null;
            _crouchViewComponent = null;
            _tryRefreshCrouchVisibilityMethod = null;
            _ownsCrouchCanvasGroup = false;
            _originalCrouchAlpha = 1f;
            _originalCrouchAnchoredPosition = Vector2.zero;
            _hasOriginalCrouchAnchoredPosition = false;
        }

        private void LoadAllSprites()
        {
            LoadSprite(_general);
            LoadSprite(_bow);
            LoadSprite(_magic);
            LoadSprite(_bloodMagic);
            LoadCenterVisualSprites();
            LoadAllInteractionIconSprites();
            LoadBackstabReadyOverlay();
            LoadAllBloodMagicQualitySprites();
            LoadNecromagicHoverSprites();
            LoadAllHitMarkerSprites();
        }

        private void LoadNecromagicHoverSprites()
        {
            LoadPngAsset(
                _necromagicEmpowerAsset,
                ResolveHitMarkerPath("custom_reticle_necromagic_empower.png"),
                "Heavy Soul Rend Empower reticle",
                "The corpse-quality Soul Rend reticle will be used as a fallback.",
                "DishonoredDynamicCrosshairNecromagicEmpower");
            LoadPngAsset(
                _necromagicHealAsset,
                ResolveHitMarkerPath("custom_reticle_necromagic_heal.png"),
                "Heavy Soul Rend restoration reticle",
                "The corpse-quality Soul Rend reticle will be used as a fallback.",
                "DishonoredDynamicCrosshairNecromagicHeal");
        }

        private void LoadCenterVisualSprites()
        {
            LoadPngAsset(
                _generalDot,
                ResolveHitMarkerPath("dot.png"),
                "shared center dot",
                "All reticle contexts will remain dotless.",
                "DishonoredDynamicCrosshairGeneralDot");

            for (int frame = 0; frame < StealthEyeFrameCount; frame++)
            {
                LoadStealthEyeSprite(frame);
            }
        }

        private void LoadStealthEyeSprite(int frame)
        {
            LoadPngAsset(
                _stealthEyeAssets[frame],
                ResolveHitMarkerPath(StealthEyeFileName(frame)),
                "stealth-eye frame " + frame.ToString(CultureInfo.InvariantCulture),
                "The custom crouch awareness eye will use the nearest available frame.",
                "DishonoredDynamicCrosshairStealthEye" + frame.ToString(CultureInfo.InvariantCulture));
        }

        private void LoadBackstabReadyOverlay()
        {
            LoadPngAsset(
                _backstabReadyOverlay,
                ResolveHitMarkerPath("interaction_backstab.png"),
                "Ambush Integrity backstab-ready overlay",
                "Backstab readiness will use the normal reticle only.",
                "DishonoredDynamicCrosshairBackstabReadyOverlay");
        }

        private void LoadAllInteractionIconSprites()
        {
            foreach (KeyValuePair<InteractionIconKind, ReticleAsset> pair in
                _interactionIconAssets)
            {
                LoadPngAsset(
                    pair.Value,
                    ResolveHitMarkerPath(InteractionIconFileName(pair.Key)),
                    pair.Key + " interaction icon",
                    "That interaction will use the general hand icon when available.",
                    "DishonoredDynamicCrosshairInteraction" + pair.Key);
            }
        }

        private void LoadAllBloodMagicQualitySprites()
        {
            for (int tier = 1; tier <= 4; tier++)
            {
                LoadBloodMagicQualitySprite(tier);
            }
        }

        private void LoadBloodMagicQualitySprite(int tier)
        {
            ReticleAsset asset = _bloodMagicQualityAssets[tier];
            LoadPngAsset(
                asset,
                ResolveHitMarkerPath(BloodMagicQualityReticleFileName(tier)),
                "Blood Magic quality reticle tier " + tier,
                "The standard Blood Magic reticle will be used as a fallback.",
                "DishonoredDynamicCrosshairBloodMagicQuality" + tier);
        }

        private void LoadSprite(ContextSettings settings)
        {
            string path = ResolveSpritePath(settings);
            string fallback = settings.Context == ReticleContext.General
                ? "The custom reticle will remain hidden."
                : "The general reticle will be used as a fallback.";
            LoadPngAsset(
                settings.Asset,
                path,
                settings.Context + " reticle",
                fallback,
                "DishonoredDynamicCrosshair" + settings.Context);
        }

        private void LoadAllHitMarkerSprites()
        {
            for (int frame = 0; frame <= 7; frame++)
            {
                LoadHitMarkerSprite((HitMarkerFrame)frame);
            }
            LoadPngAsset(
                _directHitMarkerOverlay,
                ResolveHitMarkerPath("hitmarker.png"),
                "direct-hit marker overlay",
                "Direct hits will use only the base result marker.",
                "DishonoredDynamicCrosshairDirectHitMarkerOverlay");
            LoadPngAsset(
                _weakSpotHitMarkerOverlay,
                ResolveHitMarkerPath("hitmarker_weakspot_overlay.png"),
                "weak-spot hit-marker overlay",
                "Weak-spot hits will use only the base result marker.",
                "DishonoredDynamicCrosshairWeakSpotHitMarkerOverlay");
            LoadPngAsset(
                _criticalHitMarkerOverlay,
                ResolveHitMarkerPath("hitmarker_critical_overlay.png"),
                "critical hit-marker overlay",
                "Critical hits will use only the base result marker.",
                "DishonoredDynamicCrosshairCriticalHitMarkerOverlay");
            for (int tier = 1; tier <= 4; tier++)
            {
                LoadKillingBlowOverlaySprite(tier);
            }
        }

        private void LoadKillingBlowOverlaySprite(int tier)
        {
            ReticleAsset asset = _killingBlowOverlayAssets[tier];
            LoadPngAsset(
                asset,
                ResolveHitMarkerPath(KillingBlowOverlayFileName(tier)),
                "killing-blow overlay tier " + tier,
                "Killing blows will use only the base result marker.",
                "DishonoredDynamicCrosshairKillingBlowOverlay" + tier);
        }

        private void LoadHitMarkerSprite(HitMarkerFrame frame)
        {
            ReticleAsset asset = _hitMarkerAssets[frame];
            string fileName = HitMarkerFileName(frame);
            LoadPngAsset(
                asset,
                ResolveHitMarkerPath(fileName),
                "effectiveness frame " + (int)frame,
                frame == HitMarkerFrame.Neutral
                    ? "Steel and Bone hit markers will remain hidden when no numbered marker is available."
                    : "The neutral effectiveness frame will be used as a fallback.",
                "DishonoredDynamicCrosshairHitMarkerFrame" + (int)frame);
        }

        private void LoadPngAsset(
            ReticleAsset asset,
            string path,
            string label,
            string missingDescription,
            string unityName)
        {
            DateTime writeTimeUtc = File.Exists(path)
                ? File.GetLastWriteTimeUtc(path)
                : DateTime.MinValue;
            long length = File.Exists(path) ? new FileInfo(path).Length : -1L;

            if (!File.Exists(path))
            {
                bool shouldLog = asset.ResolvedPath != path
                    || !asset.Missing;
                ClearAsset(asset);
                asset.ResolvedPath = path;
                asset.WriteTimeUtc = DateTime.MinValue;
                asset.Length = -1L;
                asset.Missing = true;
                ApplyReticleState();

                if (shouldLog)
                {
                    Logger.LogWarning(
                        label
                        + " PNG was not found: "
                        + path
                        + " "
                        + missingDescription);
                }

                return;
            }

            try
            {
                byte[] pngBytes = File.ReadAllBytes(path);
                bool useMipMaps = _textureFiltering.Value
                    == ReticleFilteringMode.MipmappedTrilinear;
                Texture2D texture =
                    new Texture2D(
                        2,
                        2,
                        TextureFormat.RGBA32,
                        useMipMaps);
                texture.name = unityName + "Texture";
                texture.hideFlags = HideFlags.DontSave;
                texture.wrapMode = TextureWrapMode.Clamp;

                if (!(bool)_loadImageMethod.Invoke(
                    null,
                    new object[] { texture, pngBytes, false }))
                {
                    UnityEngine.Object.Destroy(texture);
                    asset.ResolvedPath = path;
                    asset.WriteTimeUtc = writeTimeUtc;
                    asset.Length = length;
                    asset.Missing = false;
                    Logger.LogError(
                        "Unity could not decode the " + label + " PNG: "
                        + path);
                    return;
                }

                if (useMipMaps)
                {
                    texture.Apply(true, false);
                    texture.filterMode = FilterMode.Trilinear;
                }
                else
                {
                    texture.filterMode = FilterMode.Bilinear;
                }

                Sprite sprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f),
                    100f,
                    0,
                    SpriteMeshType.FullRect);
                sprite.name = unityName + "Sprite";
                sprite.hideFlags = HideFlags.DontSave;

                Sprite oldSprite = asset.Sprite;
                Texture2D oldTexture = asset.Texture;
                asset.Sprite = sprite;
                asset.Texture = texture;
                asset.ResolvedPath = path;
                asset.WriteTimeUtc = writeTimeUtc;
                asset.Length = length;
                asset.Missing = false;

                ApplyReticleState();
                if (oldSprite != null)
                {
                    UnityEngine.Object.Destroy(oldSprite);
                }

                if (oldTexture != null)
                {
                    UnityEngine.Object.Destroy(oldTexture);
                }

                Logger.LogInfo(
                    "Loaded "
                    + label
                    + " PNG: "
                    + path
                    + " ("
                    + texture.width
                    + "x"
                    + texture.height
                    + ", "
                    + texture.filterMode
                    + ", mipLevels="
                    + texture.mipmapCount
                    + ")");
            }
            catch (Exception exception)
            {
                asset.ResolvedPath = path;
                asset.WriteTimeUtc = writeTimeUtc;
                asset.Length = length;
                asset.Missing = false;
                Logger.LogError(
                    "Failed to load "
                    + label
                    + " PNG '"
                    + path
                    + "': "
                    + exception);
            }
        }

        private string ResolveHitMarkerPath(string fileName)
        {
            return Path.GetFullPath(Path.Combine(PluginDirectory, fileName));
        }

        private static string HitMarkerFileName(HitMarkerFrame frame)
        {
            if (frame == HitMarkerFrame.Neutral)
            {
                return "custom_reticle.png";
            }

            return "hitmarker_"
                + ((int)frame).ToString(CultureInfo.InvariantCulture)
                + ".png";
        }

        private static string StealthEyeFileName(int frame)
        {
            return "stealth_eye_"
                + frame.ToString(CultureInfo.InvariantCulture)
                + ".png";
        }

        private static string InteractionIconFileName(
            InteractionIconKind iconKind)
        {
            switch (iconKind)
            {
                case InteractionIconKind.Hand:
                    return "interaction_hand.png";
                case InteractionIconKind.Lockpick:
                    return "interaction_lockpick.png";
                case InteractionIconKind.Mining:
                    return "interaction_mining.png";
                case InteractionIconKind.Lumbering:
                    return "interaction_lumbering.png";
                case InteractionIconKind.Fishing:
                    return "interaction_fishing.png";
                case InteractionIconKind.Digging:
                    return "interaction_digging.png";
                case InteractionIconKind.Read:
                    return "interaction_read.png";
                case InteractionIconKind.Talk:
                    return "interaction_talk.png";
                case InteractionIconKind.Attack:
                    return "interaction_command_attack.png";
                case InteractionIconKind.Hold:
                    return "interaction_command_hold.png";
                case InteractionIconKind.Follow:
                    return "interaction_command_follow.png";
                case InteractionIconKind.Behavior:
                    return "interaction_command_behavior.png";
                case InteractionIconKind.RaiseAll:
                    return "interaction_command_raiseall.png";
                case InteractionIconKind.Rest:
                    return "interaction_rest.png";
                case InteractionIconKind.Mount:
                    return "interaction_mount.png";
                case InteractionIconKind.Campfire:
                    return "interaction_campfire.png";
                default:
                    throw new ArgumentOutOfRangeException("iconKind");
            }
        }

        private static string BloodMagicQualityReticleFileName(int tier)
        {
            switch (tier)
            {
                case 1:
                    return "custom_reticle_bloodmagic_0.png";
                case 2:
                    return "custom_reticle_bloodmagic_1.png";
                case 3:
                    return "custom_reticle_bloodmagic_2.png";
                case 4:
                    return "custom_reticle_bloodmagic_3.png";
                default:
                    throw new ArgumentOutOfRangeException("tier");
            }
        }

        private static string KillingBlowOverlayFileName(int tier)
        {
            switch (tier)
            {
                case 1:
                    return "hitmarker_killingblow_0_overlay.png";
                case 2:
                    return "hitmarker_killingblow_1_overlay.png";
                case 3:
                    return "hitmarker_killingblow_2_overlay.png";
                case 4:
                    return "hitmarker_killingblow_3_overlay.png";
                default:
                    throw new ArgumentOutOfRangeException("tier");
            }
        }

        private string ResolveSpritePath(ContextSettings settings)
        {
            string configuredPath = settings.SpriteFile.Value;
            if (string.IsNullOrWhiteSpace(configuredPath))
            {
                return string.Empty;
            }

            if (Path.IsPathRooted(configuredPath))
            {
                return Path.GetFullPath(configuredPath);
            }

            return Path.GetFullPath(
                Path.Combine(PluginDirectory, configuredPath));
        }

        private void CheckSprite(ContextSettings settings)
        {
            string path = ResolveSpritePath(settings);
            if (AssetChanged(settings.Asset, path))
            {
                LoadSprite(settings);
            }
        }

        private void CheckAllHitMarkerSprites()
        {
            string generalDotPath = ResolveHitMarkerPath("dot.png");
            if (AssetChanged(_generalDot, generalDotPath))
            {
                LoadCenterVisualSprites();
            }
            else
            {
                for (int frame = 0; frame < StealthEyeFrameCount; frame++)
                {
                    string path = ResolveHitMarkerPath(
                        StealthEyeFileName(frame));
                    if (AssetChanged(_stealthEyeAssets[frame], path))
                    {
                        LoadStealthEyeSprite(frame);
                    }
                }
            }

            foreach (KeyValuePair<InteractionIconKind, ReticleAsset> pair in
                _interactionIconAssets)
            {
                string path = ResolveHitMarkerPath(
                    InteractionIconFileName(pair.Key));
                if (AssetChanged(pair.Value, path))
                {
                    LoadPngAsset(
                        pair.Value,
                        path,
                        pair.Key + " interaction icon",
                        "That interaction will use the general hand icon when available.",
                        "DishonoredDynamicCrosshairInteraction" + pair.Key);
                }
            }

            string backstabReadyPath = ResolveHitMarkerPath(
                "interaction_backstab.png");
            if (AssetChanged(_backstabReadyOverlay, backstabReadyPath))
            {
                LoadBackstabReadyOverlay();
            }

            foreach (KeyValuePair<int, ReticleAsset> pair in
                _bloodMagicQualityAssets)
            {
                string path = ResolveHitMarkerPath(
                    BloodMagicQualityReticleFileName(pair.Key));
                if (AssetChanged(pair.Value, path))
                {
                    LoadBloodMagicQualitySprite(pair.Key);
                }
            }

            if (AssetChanged(
                    _necromagicEmpowerAsset,
                    ResolveHitMarkerPath("custom_reticle_necromagic_empower.png"))
                || AssetChanged(
                    _necromagicHealAsset,
                    ResolveHitMarkerPath("custom_reticle_necromagic_heal.png")))
            {
                LoadNecromagicHoverSprites();
            }

            foreach (KeyValuePair<HitMarkerFrame, ReticleAsset> pair in
                _hitMarkerAssets)
            {
                string path = ResolveHitMarkerPath(
                    HitMarkerFileName(pair.Key));
                if (AssetChanged(pair.Value, path))
                {
                    LoadHitMarkerSprite(pair.Key);
                }
            }

            string directHitPath = ResolveHitMarkerPath("hitmarker.png");
            if (AssetChanged(_directHitMarkerOverlay, directHitPath))
            {
                LoadPngAsset(
                    _directHitMarkerOverlay,
                    directHitPath,
                    "direct-hit marker overlay",
                    "Direct hits will use only the base result marker.",
                    "DishonoredDynamicCrosshairDirectHitMarkerOverlay");
            }

            string weakSpotPath = ResolveHitMarkerPath(
                "hitmarker_weakspot_overlay.png");
            if (AssetChanged(_weakSpotHitMarkerOverlay, weakSpotPath))
            {
                LoadPngAsset(
                    _weakSpotHitMarkerOverlay,
                    weakSpotPath,
                    "weak-spot hit-marker overlay",
                    "Weak-spot hits will use only the base result marker.",
                    "DishonoredDynamicCrosshairWeakSpotHitMarkerOverlay");
            }

            string criticalPath = ResolveHitMarkerPath(
                "hitmarker_critical_overlay.png");
            if (AssetChanged(_criticalHitMarkerOverlay, criticalPath))
            {
                LoadPngAsset(
                    _criticalHitMarkerOverlay,
                    criticalPath,
                    "critical hit-marker overlay",
                    "Critical hits will use only the base result marker.",
                    "DishonoredDynamicCrosshairCriticalHitMarkerOverlay");
            }

            foreach (KeyValuePair<int, ReticleAsset> pair in
                _killingBlowOverlayAssets)
            {
                string path = ResolveHitMarkerPath(
                    KillingBlowOverlayFileName(pair.Key));
                if (AssetChanged(pair.Value, path))
                {
                    LoadKillingBlowOverlaySprite(pair.Key);
                }
            }
        }

        private static bool AssetChanged(ReticleAsset asset, string path)
        {
            bool exists = !string.IsNullOrEmpty(path) && File.Exists(path);
            DateTime writeTimeUtc = exists
                ? File.GetLastWriteTimeUtc(path)
                : DateTime.MinValue;
            long length = exists ? new FileInfo(path).Length : -1L;

            return asset.ResolvedPath != path
                || asset.Missing == exists
                || asset.WriteTimeUtc != writeTimeUtc
                || asset.Length != length;
        }

        private static void ClearAsset(ReticleAsset asset)
        {
            if (asset.Sprite != null)
            {
                UnityEngine.Object.Destroy(asset.Sprite);
            }

            if (asset.Texture != null)
            {
                UnityEngine.Object.Destroy(asset.Texture);
            }

            asset.Sprite = null;
            asset.Texture = null;
        }

        private void Update()
        {
            if (_enabled == null || !_enabled.Value)
            {
                return;
            }

            RefreshQuickLootState();
            UpdateSoulAndServiceCommandPresentation();
            UpdateSummonCommandPulse();
            UpdateSummonCommandPreviewHandoff();

            if (_currentInteractionView == null
                && (_currentInteractionIconKind != InteractionIconKind.None
                    || _currentInteractionIsSummonCommandPreview))
            {
                if (_currentInteractionIsSummonCommandPreview)
                {
                    BeginSummonCommandPreviewHandoff(
                        _currentInteractionIconKind);
                }
                _currentInteractionView = null;
                _currentInteractionTarget = null;
                _currentInteractionIconKind = InteractionIconKind.None;
                _currentInteractionIsIllegal = false;
                _currentInteractionIsHold = false;
                _currentInteractionIsSummonCommandPreview = false;
                ApplyReticleState();
            }

            ResolveSteelAndBoneHitFeedbackApi();
            UpdateExecutionPresentation();
            FlushPendingLethalHitFeedback();
            FlushPendingKillingBlowFeedback();
            bool backstabReady = ReadAmbushIntegrityBackstabReady();
            if (backstabReady != _currentBackstabReady)
            {
                ApplyReticleState();
            }
            if (_hitMarkerActive)
            {
                UpdateHitMarkerAnimation();
            }
            UpdateStealthEyeAnimation();

            if (Time.unscaledTime >= _nextSpriteCheckTime)
            {
                _nextSpriteCheckTime = Time.unscaledTime + 1f;
                CheckSprite(_general);
                CheckSprite(_bow);
                CheckSprite(_magic);
                CheckSprite(_bloodMagic);
                CheckAllHitMarkerSprites();
            }

            if (Time.unscaledTime >= _nextTargetRefreshTime)
            {
                _nextTargetRefreshTime = Time.unscaledTime
                    + Mathf.Clamp(
                        _hostilityRefreshIntervalSeconds.Value,
                        0.02f,
                        1f);
                RefreshHoveredTargetState();
            }

            if (Time.unscaledTime >= _nextContextCheckTime)
            {
                _nextContextCheckTime = Time.unscaledTime + 0.25f;
                if (_currentInteractionView != null)
                {
                    ApplyInteractionPromptLayout(
                        _currentInteractionView);
                    SuppressInteractionKeyPrompts(
                        _currentInteractionView);
                }
                ReticleContext context = ReadCurrentContext();
                TargetState targetState = ReadCurrentTargetState();
                bool soulSalvageActive = ReadSoulSalvageTargetActive();
                bool bloodMagicActive = !soulSalvageActive
                    && ReadBloodMagicCorpseActive();
                bool qualityRitualActive = soulSalvageActive || bloodMagicActive;
                ReticleContext displayContext = qualityRitualActive
                    ? ReticleContext.BloodMagic
                    : context;
                TargetState displayTargetState = soulSalvageActive
                    ? SoulSalvageUsesActionableVisuals(
                            _lastHeavySoulRendHoverState)
                        ? TargetState.Hostile
                        : TargetState.Default
                    : bloodMagicActive
                        ? BloodMagicCorpseUsesUsableVisuals(_lastBloodMagicCorpseState)
                            ? TargetState.Hostile
                            : TargetState.Default
                        : targetState;
                float bloodMagicQualityScale = qualityRitualActive
                    ? GetBloodMagicQualityScale()
                    : 1f;
                int bloodMagicState = bloodMagicActive
                    ? _lastBloodMagicCorpseState
                    : 0;
                int bloodMagicQualityTier = bloodMagicActive
                    ? _lastBloodMagicCorpseQualityTier
                    : 0;
                int soulSalvageQualityTier = soulSalvageActive
                    ? _lastSoulSalvageQualityTier
                    : 0;
                float soulSalvageQuality01 = soulSalvageActive
                    ? _lastSoulSalvageQuality01
                    : 0.5f;
                bool heroMounted = ReadHeroMounted();
                if (displayContext != _currentContext
                    || displayTargetState != _currentTargetState
                    || soulSalvageActive != _currentSoulSalvageTargetActive
                    || soulSalvageQualityTier != _currentSoulSalvageQualityTier
                    || (soulSalvageActive
                        ? _lastHeavySoulRendHoverState
                        : 0) != _currentHeavySoulRendHoverState
                    || !Mathf.Approximately(
                        soulSalvageQuality01,
                        _currentSoulSalvageQuality01)
                    || bloodMagicState != _currentBloodMagicCorpseState
                    || bloodMagicQualityTier != _currentBloodMagicCorpseQualityTier
                    || !Mathf.Approximately(
                        bloodMagicQualityScale,
                        _currentBloodMagicQualityScale)
                    || !_hasLastHeroMounted
                    || heroMounted != _lastHeroMounted)
                {
                    ApplyReticleState(context, targetState);
                }

                if (_sizeMode.Value != ReticleSizeMode.UIUnits)
                {
                    float canvasScaleFactor = GetCanvasScaleFactor();
                    if (Screen.width != _lastScreenWidth
                        || Screen.height != _lastScreenHeight
                        || !Mathf.Approximately(
                            canvasScaleFactor,
                            _lastCanvasScaleFactor))
                    {
                        ApplyReticleState(context, targetState);
                    }
                }
            }

            UpdateInteractionHoldPulse();
        }

        private void UpdateStealthEyeAnimation()
        {
            if (_reticleObject == null || _stealthEyeImage == null)
            {
                return;
            }

            bool wasVisible = _stealthEyeImage.enabled;
            int previousFrame = _currentStealthEyeFrame;
            float reticleOpacity = _reticleImage == null
                ? 0f
                : _reticleImage.color.a;
            bool isVisible = ApplyStealthEyeVisual(
                reticleOpacity,
                _currentContext == ReticleContext.BloodMagic
                    || _interactionPresentationActive
                    || IsKillingBlowPresentationActive());
            if (wasVisible != isVisible
                || previousFrame != _currentStealthEyeFrame)
            {
                ApplyReticleState();
            }
        }

        private void RefreshHoveredTargetState()
        {
            if (_heroCrosshair == null
                || _currentTargetLocation == null
                || _targetChangedMethod == null)
            {
                return;
            }

            try
            {
                _targetChangedMethod.Invoke(
                    _heroCrosshair,
                    new[] { _currentTargetLocation });
            }
            catch (Exception exception)
            {
                _currentTargetLocation = null;
                ApplyReticleState(
                    ReadCurrentContext(),
                    TargetState.Default);

                if (!_targetRefreshFailureLogged)
                {
                    _targetRefreshFailureLogged = true;
                    Exception cause = exception is TargetInvocationException
                        && exception.InnerException != null
                            ? exception.InnerException
                            : exception;
                    Logger.LogWarning(
                        "Could not refresh the hovered NPC's hostility: "
                        + cause.Message);
                }
            }
        }

        private void OnPresetSettingChanged(object sender, EventArgs eventArgs)
        {
            ApplyPreset(_preset.Value);
        }

        private void OnBehaviorSettingChanged(object sender, EventArgs eventArgs)
        {
            ApplyReticleState();
            ApplyTargetDetectionRange();
            RefreshVanillaCrosshair();
            RefreshInteractionPromptView();
        }

        private void OnInteractionSettingChanged(
            object sender,
            EventArgs eventArgs)
        {
            ApplyReticleState();
            RefreshInteractionPromptView();
        }

        private void OnHitMarkerSettingChanged(
            object sender,
            EventArgs eventArgs)
        {
            if (_steelAndBoneHitMarkersEnabled == null
                || !_steelAndBoneHitMarkersEnabled.Value)
            {
                _hitMarkerActive = false;
                ClearExecutionPreview();
                UnsubscribeSteelAndBoneHitFeedback();
                UnsubscribeKillingBlowMastery();
            }
            else
            {
                _steelAndBoneApiUnavailableForSession = false;
                _nextSteelAndBoneApiResolveTime = 0f;
                ResolveSteelAndBoneHitFeedbackApi();
                _killingBlowMasteryApiUnavailableForSession = false;
                _nextKillingBlowMasteryApiResolveTime = 0f;
                ResolveKillingBlowMasteryExecutionVisualApi();
            }

            ApplyReticleState();
        }

        private void OnTargetDetectionRangeSettingChanged(
            object sender,
            EventArgs eventArgs)
        {
            ApplyTargetDetectionRange();
        }

        private void ApplyTargetDetectionRange()
        {
            if (_heroRaycaster == null
                || !_hasOriginalNpcDetectionMaxDistance
                || _npcDetectionMaxDistanceField == null)
            {
                return;
            }

            try
            {
                float multiplier = _enabled != null && _enabled.Value
                    ? Mathf.Clamp(_targetDetectionRangeMultiplier.Value, 0.1f, 5f)
                    : 1f;
                _npcDetectionMaxDistanceField.SetValue(
                    _heroRaycaster,
                    _originalNpcDetectionMaxDistance * multiplier);
            }
            catch (Exception exception)
            {
                LogRaycasterRangeFailure(
                    "Could not update the NPC target-detection range: ",
                    exception);
            }
        }

        private void RestoreTargetDetectionRange()
        {
            if (_heroRaycaster != null
                && _hasOriginalNpcDetectionMaxDistance
                && _npcDetectionMaxDistanceField != null)
            {
                try
                {
                    _npcDetectionMaxDistanceField.SetValue(
                        _heroRaycaster,
                        _originalNpcDetectionMaxDistance);
                }
                catch (Exception exception)
                {
                    LogRaycasterRangeFailure(
                        "Could not restore the NPC target-detection range: ",
                        exception);
                }
            }

            _heroRaycaster = null;
            _hasOriginalNpcDetectionMaxDistance = false;
        }

        private void LogRaycasterRangeFailure(
            string message,
            Exception exception)
        {
            if (_raycasterRangeFailureLogged)
            {
                return;
            }

            _raycasterRangeFailureLogged = true;
            Logger.LogWarning(message + exception.Message);
        }

        private void OnTextureFilteringSettingChanged(
            object sender,
            EventArgs eventArgs)
        {
            if (_loadImageMethod != null)
            {
                LoadAllSprites();
            }
        }

        private void OnSpriteSettingChanged(object sender, EventArgs eventArgs)
        {
            if (_loadImageMethod == null)
            {
                return;
            }

            if (ReferenceEquals(sender, _bow.SpriteFile))
            {
                LoadSprite(_bow);
            }
            else if (ReferenceEquals(sender, _magic.SpriteFile))
            {
                LoadSprite(_magic);
            }
            else if (ReferenceEquals(sender, _bloodMagic.SpriteFile))
            {
                LoadSprite(_bloodMagic);
            }
            else
            {
                LoadSprite(_general);
            }
        }

        private void RefreshVanillaCrosshair()
        {
            if (_heroCrosshair == null || _refreshCrosshairMethod == null)
            {
                return;
            }

            try
            {
                _refreshCrosshairMethod.Invoke(_heroCrosshair, null);
            }
            catch (Exception exception)
            {
                Logger.LogWarning(
                    "Could not refresh the vanilla crosshair: "
                    + exception.Message);
            }
        }

        private void DestroyReticleObject()
        {
            if (_reticleObject != null)
            {
                UnityEngine.Object.Destroy(_reticleObject);
            }

            _reticleObject = null;
            _reticleRect = null;
            _reticleImage = null;
            _dotImage = null;
            _stealthEyeImage = null;
            _stealthPupilImage = null;
            _interactionIconRect = null;
            _interactionIconImage = null;
            _hitMarkerRootRect = null;
            _hitMarkerImage = null;
            _directHitMarkerImage = null;
            _weakSpotHitMarkerImage = null;
            _criticalHitMarkerImage = null;
            _killingBlowHitMarkerImage = null;
            _executionPreviewRect = null;
            _executionPreviewBaseImage = null;
            _executionPreviewImage = null;
            _backstabReadyOverlayImage = null;
            _crosshairParent = null;
        }

        private void OnDestroy()
        {
            UnregisterSettingHandlers();
            UnsubscribeSteelAndBoneHitFeedback();
            UnsubscribeKillingBlowMastery();
            RestoreTargetDetectionRange();

            if (_harmony != null)
            {
                _harmony.UnpatchSelf();
            }

            RefreshInteractionPromptView();
            RestoreInteractionKeyPrompts(_currentInteractionView);
            RestoreInteractionPromptLayout();

            RestoreCrouchIndicator();
            RefreshVanillaCrosshair();
            DestroyReticleObject();
            ClearAsset(_general.Asset);
            ClearAsset(_bow.Asset);
            ClearAsset(_magic.Asset);
            ClearAsset(_bloodMagic.Asset);
            ClearAsset(_generalDot);
            foreach (ReticleAsset asset in _stealthEyeAssets)
            {
                ClearAsset(asset);
            }
            foreach (ReticleAsset asset in _bloodMagicQualityAssets.Values)
            {
                ClearAsset(asset);
            }
            ClearAsset(_necromagicEmpowerAsset);
            ClearAsset(_necromagicHealAsset);
            foreach (ReticleAsset asset in _hitMarkerAssets.Values)
            {
                ClearAsset(asset);
            }
            ClearAsset(_directHitMarkerOverlay);
            ClearAsset(_weakSpotHitMarkerOverlay);
            ClearAsset(_criticalHitMarkerOverlay);
            ClearAsset(_backstabReadyOverlay);
            foreach (ReticleAsset asset in _interactionIconAssets.Values)
            {
                ClearAsset(asset);
            }
            foreach (ReticleAsset asset in _killingBlowOverlayAssets.Values)
            {
                ClearAsset(asset);
            }
            _currentInteractionView = null;
            _currentInteractionTarget = null;
            _currentInteractionIconKind = InteractionIconKind.None;
            _currentInteractionIsIllegal = false;
            _currentInteractionIsHold = false;
            _interactionHoldPulseWasActive = false;
            _quickLootContainer = null;
            _quickLootHasItems = false;
            _quickLootIsIllegal = false;
            Instance = null;
        }

        private static Type RequireType(string fullName)
        {
            Type type = AccessTools.TypeByName(fullName);
            if (type == null)
            {
                throw new TypeLoadException(
                    "Could not find game type " + fullName + ".");
            }

            return type;
        }

        private static MethodInfo RequireMethod(
            Type type,
            string name,
            Type[] argumentTypes)
        {
            MethodInfo method = argumentTypes == null
                ? AccessTools.Method(type, name)
                : AccessTools.Method(type, name, argumentTypes);
            if (method == null)
            {
                throw new MissingMethodException(type.FullName, name);
            }

            return method;
        }

        private static MethodInfo RequireStaticMethod(
            Type type,
            string name,
            int parameterCount)
        {
            const BindingFlags flags = BindingFlags.Static
                | BindingFlags.Public
                | BindingFlags.NonPublic;
            foreach (MethodInfo method in type.GetMethods(flags))
            {
                if (method.Name == name
                    && method.GetParameters().Length == parameterCount)
                {
                    return method;
                }
            }

            throw new MissingMethodException(type.FullName, name);
        }

        private static MethodInfo RequirePropertyGetter(Type type, string name)
        {
            MethodInfo getter = OptionalPropertyGetter(type, name);
            if (getter != null)
            {
                return getter;
            }

            throw new MissingMemberException(type.FullName, name);
        }

        private static MethodInfo OptionalPropertyGetter(Type type, string name)
        {
            const BindingFlags flags = BindingFlags.Instance
                | BindingFlags.Static
                | BindingFlags.Public
                | BindingFlags.NonPublic
                | BindingFlags.DeclaredOnly;

            for (Type current = type; current != null; current = current.BaseType)
            {
                PropertyInfo property = current.GetProperty(name, flags);
                if (property == null)
                {
                    continue;
                }

                MethodInfo getter = property.GetGetMethod(true);
                if (getter != null)
                {
                    return getter;
                }
            }

            return null;
        }

        private static FieldInfo RequireField(Type type, string name)
        {
            FieldInfo field = AccessTools.Field(type, name);
            if (field == null)
            {
                throw new MissingFieldException(type.FullName, name);
            }

            return field;
        }

        private static object RequireStaticField(Type type, string name)
        {
            FieldInfo field = RequireField(type, name);
            object value = field.GetValue(null);
            if (value == null)
            {
                throw new InvalidOperationException(
                    "Game field " + type.FullName + "." + name + " was null.");
            }

            return value;
        }

        private static MethodInfo ResolveLoadImageMethod()
        {
            Type imageConversionType = Type.GetType(
                "UnityEngine.ImageConversion, UnityEngine.ImageConversionModule");
            if (imageConversionType == null)
            {
                throw new TypeLoadException(
                    "Could not find UnityEngine.ImageConversion.");
            }

            MethodInfo method = imageConversionType.GetMethod(
                "LoadImage",
                BindingFlags.Public | BindingFlags.Static,
                null,
                new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) },
                null);
            if (method == null)
            {
                throw new MissingMethodException(
                    imageConversionType.FullName,
                    "LoadImage(Texture2D, byte[], bool)");
            }

            return method;
        }

        private sealed class PendingKillingBlowFeedback
        {
            internal object Target;
            internal object Damage;
            internal int Tier;
            internal float Quality01;
            internal float VisualEffectiveness;
            internal bool Immune;
            internal bool Critical;
            internal bool WeakSpot;
            internal bool DamageOverTime;
            internal bool PlayerAttack;
            internal bool SteelAndBone;
            internal string Color;
            internal float Duration;
        }

        private sealed class ContextSettings
        {
            internal ContextSettings(ReticleContext context)
            {
                Context = context;
                Asset = new ReticleAsset();
            }

            internal ReticleContext Context { get; private set; }
            internal ReticleAsset Asset { get; private set; }
            internal ConfigEntry<string> SpriteFile { get; set; }
            internal ConfigEntry<float> ScaleMultiplier { get; set; }
            internal ConfigEntry<string> DefaultColor { get; set; }
            internal ConfigEntry<string> HostileColor { get; set; }
            internal ConfigEntry<string> NonHostileColor { get; set; }
        }

        private sealed class ReticleAsset
        {
            internal Texture2D Texture { get; set; }
            internal Sprite Sprite { get; set; }
            internal string ResolvedPath { get; set; }
            internal DateTime WriteTimeUtc { get; set; }
            internal long Length { get; set; }
            internal bool Missing { get; set; }
        }
    }

    internal static class DishonoredDynamicCrosshairPatches
    {
        internal static void CrosshairPartSetActivePrefix(
            object __instance,
            ref bool __0)
        {
            DishonoredDynamicCrosshairPlugin plugin =
                DishonoredDynamicCrosshairPlugin.Instance;
            if (plugin != null)
            {
                plugin.FilterVanillaPartActivation(__instance, ref __0);
            }
        }

        internal static void CrosshairPartSetActivePostfix(object __instance)
        {
            DishonoredDynamicCrosshairPlugin plugin =
                DishonoredDynamicCrosshairPlugin.Instance;
            if (plugin != null)
            {
                plugin.ObserveCrosshairPart(__instance);
            }
        }

        internal static void HeroCrosshairInitializedPostfix(object __instance)
        {
            DishonoredDynamicCrosshairPlugin plugin =
                DishonoredDynamicCrosshairPlugin.Instance;
            if (plugin != null)
            {
                plugin.OnHeroCrosshairInitialized(__instance);
            }
        }

        internal static void TargetChangedPostfix(
            object __instance,
            object __0)
        {
            DishonoredDynamicCrosshairPlugin plugin =
                DishonoredDynamicCrosshairPlugin.Instance;
            if (plugin != null)
            {
                plugin.OnTargetChanged(__instance, __0);
            }
        }

        internal static void PerspectiveChangedPostfix(object __instance)
        {
            DishonoredDynamicCrosshairPlugin plugin =
                DishonoredDynamicCrosshairPlugin.Instance;
            if (plugin != null)
            {
                plugin.OnPerspectiveChanged(__instance);
            }
        }

        internal static void EquipmentChangedPostfix(object __instance)
        {
            DishonoredDynamicCrosshairPlugin plugin =
                DishonoredDynamicCrosshairPlugin.Instance;
            if (plugin != null)
            {
                plugin.OnCrosshairChanged(__instance);
            }
        }

        internal static void CrosshairRefreshedPostfix(object __instance)
        {
            DishonoredDynamicCrosshairPlugin plugin =
                DishonoredDynamicCrosshairPlugin.Instance;
            if (plugin != null)
            {
                plugin.OnCrosshairChanged(__instance);
            }
        }

        internal static void HeroRaycasterAttachedPostfix(object __instance)
        {
            DishonoredDynamicCrosshairPlugin plugin =
                DishonoredDynamicCrosshairPlugin.Instance;
            if (plugin != null)
            {
                plugin.OnHeroRaycasterAttached(__instance);
            }
        }

        internal static void HeroRaycasterDiscardingPrefix(object __instance)
        {
            DishonoredDynamicCrosshairPlugin plugin =
                DishonoredDynamicCrosshairPlugin.Instance;
            if (plugin != null)
            {
                plugin.OnHeroRaycasterDiscarding(__instance);
            }
        }

        internal static void InteractionViewFilledPostfix(object __instance)
        {
            DishonoredDynamicCrosshairPlugin plugin =
                DishonoredDynamicCrosshairPlugin.Instance;
            if (plugin != null)
            {
                plugin.OnInteractionViewFilled(__instance);
            }
        }

        internal static void QuickLootOpenedPostfix(object __instance)
        {
            DishonoredDynamicCrosshairPlugin plugin =
                DishonoredDynamicCrosshairPlugin.Instance;
            if (plugin != null)
            {
                plugin.OnQuickLootOpened(__instance);
            }
        }

        internal static void QuickLootDiscardingPrefix(object __instance)
        {
            DishonoredDynamicCrosshairPlugin plugin =
                DishonoredDynamicCrosshairPlugin.Instance;
            if (plugin != null)
            {
                plugin.OnQuickLootDiscarding(__instance);
            }
        }
    }
}
