[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$modRoot = Split-Path -Parent $PSScriptRoot
$main = Get-Content -Raw -LiteralPath (Join-Path $modRoot 'src\SteelAndBone.cs')
$difficulty = Get-Content -Raw -LiteralPath (Join-Path $modRoot 'src\DifficultyOverhaul.cs')
$testMatrix = Get-Content -Raw -LiteralPath (Join-Path $modRoot 'docs\TEST-MATRIX.md')
$source = $main + "`n" + $difficulty + "`n" + (Get-Content -Raw -LiteralPath (Join-Path $modRoot 'src\CampaignLogistics.cs')) + "`n" + (Get-Content -Raw -LiteralPath (Join-Path $modRoot 'src\CampaignCombatOptions.cs'))

function Assert-Contains {
    param([string]$Text, [string]$Pattern, [string]$Message)
    if ($Text -notmatch $Pattern) {
        throw "Steel and Bone applied-preset contract failed: $Message"
    }
}

Assert-Contains $main 'private enum Preset\s*\{\s*Tempered = 0,\s*Hardened = 1,\s*Crucible = 2,\s*Inferno = 3,\s*Damnation = 4,\s*Custom = 5\s*\}' 'current preset order must progress through Damnation with Custom last; stored numeric identities require schema-aware recovery.'
Assert-Contains $main 'Config\.Bind\("General", "Preset", Preset\.Hardened' 'Hardened must remain the fresh-config default.'
Assert-Contains $main '"Difficulty Preset", "Difficulty Preset", 10, 0' 'the selector must own its dedicated first preset section.'
Assert-Contains $main 'ConfigRecoveryPermanentExclusions\s*=\s*new\[\]\s*\{\s*new ConfigDefinition\("Feedback", "ResetCombatLessons"\)\s*\};' 'only the one-shot lesson reset is excluded; the durable applied selector and values must remain importable.'
Assert-Contains $main 'RestorePreservedSetting\(profile, _preset' 'automatic typed recovery must retain eligible schema-31-and-later selector values.'
foreach ($section in @(
    'Preset - Combat and Materials',
    'Preset - Player Pressure and Recovery',
    'Preset - Enemies and Progression',
    'Preset - Progression and Crime')) {
    Assert-Contains $source ([regex]::Escape('"' + $section + '"')) "missing adjacent display section $section."
}

$presetValues = [ordered]@{
    Tempered = [ordered]@{
        PlayerDamageDealtMultiplier = '0.95f'
        PlayerDamageTakenMultiplier = '1.00f'
        StaminaUsageMultiplier = '1.00f'
        ManaUsageMultiplier = '1.00f'
        CombatStaminaRegenerationMultiplier = '1.00f'
        CombatManaRegenerationMultiplier = '1.00f'
        ManaShieldEffectiveness = '1.00f'
        PlayerArmorCurveConstant = '50.0f'
        PlayerArmorProtectionCap = '0.95f'
        ArmorWeightPenaltyMultiplier = '1.00f'
        DashStaminaCostMultiplier = '1.00f'
        LightArmorMovementMultiplier = '1.00f'
        PassiveShieldProtectionShare = '0.08f'
        WeakSpotDamageBonus = '0.10f'
        PositiveCriticalDamageBonusMultiplier = '1.00f'
        PositiveParryWindowBonusMultiplier = '1.00f'
        PlayerPoiseDamageMultiplier = '1.00f'
        MaterialRuleIntensity = '0.55f'
        VanillaAmplificationStrength = '0.00f'
        TenacityFactor = '0.75f'
        EnemyAttackSlotBonus = '0'
        EnemyAttackRecoveryMultiplier = '1.00f'
        EnemyStaminaRegenerationMultiplier = '1.00f'
        EnemyMovementSpeedMultiplier = '1.00f'
        EnemyAwarenessMultiplier = '1.20f'
        PlayerArrowVelocityMultiplier = '1.10f'
        HostileArrowVelocityMultiplier = '1.10f'
        HostileArcherAimScatter = '1.50f'
        OwnedSummonIncomingMultiplier = '1.00f'
        OwnedSummonOutgoingMultiplier = '1.00f'
        PotionPoisoningWindowSeconds = '5.0f'
        ResourcePotionDrainFraction = '0.30f'
        UtilityPotionDrainFraction = '0.15f'
        FoodHealthRateMultiplier = '0.50f'
        FoodHealthDurationMultiplier = '4.0f'
        FoodStaminaPerSecond = '1.0f'
        PreventFoodUseInCombat = 'false'
        KillExperienceMultiplier = '0.90f'
        QuestExperienceMultiplier = '0.90f'
        ExplorationExperienceMultiplier = '0.90f'
        ProficiencyLevelExperienceMultiplier = '0.90f'
        ProficiencyExperienceMultiplier = '1.00f'
        BuyPriceMultiplier = '1.00f'
        SellPriceMultiplier = '1.00f'
        FoodWeightMultiplier = '1.0f'
        PotionWeightMultiplier = '1.0f'
        ArrowWeightMultiplier = '1.0f'
        EquipmentRequirementMultiplier = '1.00f'
        DisableBonfireStashAccess = 'false'
        ViolentCrimeFineMultiplier = '1.50f'
        NonviolentCrimeFineMultiplier = '1.25f'
        EffectivenessFeedbackSensitivity = '1.20f'
    }
    Hardened = [ordered]@{
        PlayerDamageDealtMultiplier = '0.90f'
        PlayerDamageTakenMultiplier = '1.10f'
        StaminaUsageMultiplier = '1.05f'
        ManaUsageMultiplier = '1.05f'
        CombatStaminaRegenerationMultiplier = '1.00f'
        CombatManaRegenerationMultiplier = '0.85f'
        ManaShieldEffectiveness = '1.00f'
        PlayerArmorCurveConstant = '50.0f'
        PlayerArmorProtectionCap = '0.95f'
        ArmorWeightPenaltyMultiplier = '1.05f'
        DashStaminaCostMultiplier = '1.15f'
        LightArmorMovementMultiplier = '1.025f'
        PassiveShieldProtectionShare = '0.08f'
        WeakSpotDamageBonus = '0.15f'
        PositiveCriticalDamageBonusMultiplier = '0.75f'
        PositiveParryWindowBonusMultiplier = '0.75f'
        PlayerPoiseDamageMultiplier = '0.95f'
        MaterialRuleIntensity = '1.00f'
        VanillaAmplificationStrength = '0.35f'
        TenacityFactor = '1.00f'
        EnemyAttackSlotBonus = '1'
        EnemyAttackRecoveryMultiplier = '0.95f'
        EnemyStaminaRegenerationMultiplier = '1.00f'
        EnemyMovementSpeedMultiplier = '1.05f'
        EnemyAwarenessMultiplier = '1.40f'
        PlayerArrowVelocityMultiplier = '1.10f'
        HostileArrowVelocityMultiplier = '1.30f'
        HostileArcherAimScatter = '1.25f'
        OwnedSummonIncomingMultiplier = '1.00f'
        OwnedSummonOutgoingMultiplier = '1.00f'
        PotionPoisoningWindowSeconds = '12.0f'
        ResourcePotionDrainFraction = '0.30f'
        UtilityPotionDrainFraction = '0.15f'
        FoodHealthRateMultiplier = '0.375f'
        FoodHealthDurationMultiplier = '4.0f'
        FoodStaminaPerSecond = '1.0f'
        PreventFoodUseInCombat = 'true'
        KillExperienceMultiplier = '0.80f'
        QuestExperienceMultiplier = '0.80f'
        ExplorationExperienceMultiplier = '0.80f'
        ProficiencyLevelExperienceMultiplier = '0.80f'
        ProficiencyExperienceMultiplier = '1.00f'
        BuyPriceMultiplier = '1.05f'
        SellPriceMultiplier = '0.95f'
        FoodWeightMultiplier = '1.0f'
        PotionWeightMultiplier = '2.0f'
        ArrowWeightMultiplier = '1.0f'
        EquipmentRequirementMultiplier = '1.00f'
        DisableBonfireStashAccess = 'false'
        ViolentCrimeFineMultiplier = '2.00f'
        NonviolentCrimeFineMultiplier = '1.50f'
        EffectivenessFeedbackSensitivity = '1.10f'
    }
    Crucible = [ordered]@{
        PlayerDamageDealtMultiplier = '0.85f'
        PlayerDamageTakenMultiplier = '1.20f'
        StaminaUsageMultiplier = '1.10f'
        ManaUsageMultiplier = '1.10f'
        CombatStaminaRegenerationMultiplier = '0.95f'
        CombatManaRegenerationMultiplier = '0.70f'
        ManaShieldEffectiveness = '0.90f'
        PlayerArmorCurveConstant = '50.0f'
        PlayerArmorProtectionCap = '0.95f'
        ArmorWeightPenaltyMultiplier = '1.10f'
        DashStaminaCostMultiplier = '1.30f'
        LightArmorMovementMultiplier = '1.05f'
        PassiveShieldProtectionShare = '0.08f'
        WeakSpotDamageBonus = '0.20f'
        PositiveCriticalDamageBonusMultiplier = '0.50f'
        PositiveParryWindowBonusMultiplier = '0.50f'
        PlayerPoiseDamageMultiplier = '0.90f'
        MaterialRuleIntensity = '1.35f'
        VanillaAmplificationStrength = '0.70f'
        TenacityFactor = '1.25f'
        EnemyAttackSlotBonus = '2'
        EnemyAttackRecoveryMultiplier = '0.90f'
        EnemyStaminaRegenerationMultiplier = '1.15f'
        EnemyMovementSpeedMultiplier = '1.10f'
        EnemyAwarenessMultiplier = '1.60f'
        PlayerArrowVelocityMultiplier = '1.10f'
        HostileArrowVelocityMultiplier = '1.50f'
        HostileArcherAimScatter = '1.00f'
        OwnedSummonIncomingMultiplier = '1.00f'
        OwnedSummonOutgoingMultiplier = '1.00f'
        PotionPoisoningWindowSeconds = '20.0f'
        ResourcePotionDrainFraction = '0.30f'
        UtilityPotionDrainFraction = '0.15f'
        FoodHealthRateMultiplier = '0.25f'
        FoodHealthDurationMultiplier = '4.0f'
        FoodStaminaPerSecond = '1.0f'
        PreventFoodUseInCombat = 'true'
        KillExperienceMultiplier = '0.70f'
        QuestExperienceMultiplier = '0.70f'
        ExplorationExperienceMultiplier = '0.70f'
        ProficiencyLevelExperienceMultiplier = '0.70f'
        ProficiencyExperienceMultiplier = '1.00f'
        BuyPriceMultiplier = '1.10f'
        SellPriceMultiplier = '0.90f'
        FoodWeightMultiplier = '1.50f'
        PotionWeightMultiplier = '3.0f'
        ArrowWeightMultiplier = '1.25f'
        EquipmentRequirementMultiplier = '1.00f'
        DisableBonfireStashAccess = 'false'
        ViolentCrimeFineMultiplier = '2.50f'
        NonviolentCrimeFineMultiplier = '1.75f'
        EffectivenessFeedbackSensitivity = '1.00f'
    }
    Inferno = [ordered]@{
        PlayerDamageDealtMultiplier = '0.80f'
        PlayerDamageTakenMultiplier = '1.30f'
        StaminaUsageMultiplier = '1.15f'
        ManaUsageMultiplier = '1.15f'
        CombatStaminaRegenerationMultiplier = '0.90f'
        CombatManaRegenerationMultiplier = '0.70f'
        ManaShieldEffectiveness = '0.85f'
        PlayerArmorCurveConstant = '50.0f'
        PlayerArmorProtectionCap = '0.95f'
        ArmorWeightPenaltyMultiplier = '1.10f'
        DashStaminaCostMultiplier = '1.30f'
        LightArmorMovementMultiplier = '1.05f'
        PassiveShieldProtectionShare = '0.08f'
        WeakSpotDamageBonus = '0.20f'
        PositiveCriticalDamageBonusMultiplier = '0.50f'
        PositiveParryWindowBonusMultiplier = '0.50f'
        PlayerPoiseDamageMultiplier = '0.90f'
        MaterialRuleIntensity = '1.50f'
        VanillaAmplificationStrength = '0.70f'
        TenacityFactor = '1.35f'
        EnemyAttackSlotBonus = '2'
        EnemyAttackRecoveryMultiplier = '0.85f'
        EnemyStaminaRegenerationMultiplier = '1.25f'
        EnemyMovementSpeedMultiplier = '1.10f'
        EnemyAwarenessMultiplier = '1.60f'
        PlayerArrowVelocityMultiplier = '1.10f'
        HostileArrowVelocityMultiplier = '1.50f'
        HostileArcherAimScatter = '1.00f'
        OwnedSummonIncomingMultiplier = '1.00f'
        OwnedSummonOutgoingMultiplier = '0.90f'
        PotionPoisoningWindowSeconds = '20.0f'
        ResourcePotionDrainFraction = '0.30f'
        UtilityPotionDrainFraction = '0.15f'
        FoodHealthRateMultiplier = '0.25f'
        FoodHealthDurationMultiplier = '4.0f'
        FoodStaminaPerSecond = '1.0f'
        PreventFoodUseInCombat = 'true'
        KillExperienceMultiplier = '0.60f'
        QuestExperienceMultiplier = '0.60f'
        ExplorationExperienceMultiplier = '0.60f'
        ProficiencyLevelExperienceMultiplier = '0.60f'
        ProficiencyExperienceMultiplier = '1.00f'
        BuyPriceMultiplier = '1.15f'
        SellPriceMultiplier = '0.85f'
        FoodWeightMultiplier = '2.0f'
        PotionWeightMultiplier = '4.0f'
        ArrowWeightMultiplier = '1.50f'
        EquipmentRequirementMultiplier = '1.00f'
        DisableBonfireStashAccess = 'false'
        ViolentCrimeFineMultiplier = '2.50f'
        NonviolentCrimeFineMultiplier = '1.75f'
        EffectivenessFeedbackSensitivity = '1.00f'
    }
    Damnation = [ordered]@{
        PlayerDamageDealtMultiplier = '0.70f'
        PlayerDamageTakenMultiplier = '1.50f'
        StaminaUsageMultiplier = '1.25f'
        ManaUsageMultiplier = '1.25f'
        CombatStaminaRegenerationMultiplier = '0.80f'
        CombatManaRegenerationMultiplier = '0.70f'
        ManaShieldEffectiveness = '0.75f'
        PlayerArmorCurveConstant = '50.0f'
        PlayerArmorProtectionCap = '0.95f'
        ArmorWeightPenaltyMultiplier = '1.10f'
        DashStaminaCostMultiplier = '1.30f'
        LightArmorMovementMultiplier = '1.05f'
        PassiveShieldProtectionShare = '0.08f'
        WeakSpotDamageBonus = '0.20f'
        PositiveCriticalDamageBonusMultiplier = '0.50f'
        PositiveParryWindowBonusMultiplier = '0.50f'
        PlayerPoiseDamageMultiplier = '0.90f'
        MaterialRuleIntensity = '1.65f'
        VanillaAmplificationStrength = '0.70f'
        TenacityFactor = '1.45f'
        EnemyAttackSlotBonus = '3'
        EnemyAttackRecoveryMultiplier = '0.75f'
        EnemyStaminaRegenerationMultiplier = '1.45f'
        EnemyMovementSpeedMultiplier = '1.10f'
        EnemyAwarenessMultiplier = '1.60f'
        PlayerArrowVelocityMultiplier = '1.10f'
        HostileArrowVelocityMultiplier = '1.50f'
        HostileArcherAimScatter = '1.00f'
        OwnedSummonIncomingMultiplier = '1.00f'
        OwnedSummonOutgoingMultiplier = '0.80f'
        PotionPoisoningWindowSeconds = '20.0f'
        ResourcePotionDrainFraction = '0.30f'
        UtilityPotionDrainFraction = '0.15f'
        FoodHealthRateMultiplier = '0.25f'
        FoodHealthDurationMultiplier = '4.0f'
        FoodStaminaPerSecond = '1.0f'
        PreventFoodUseInCombat = 'true'
        KillExperienceMultiplier = '0.50f'
        QuestExperienceMultiplier = '0.50f'
        ExplorationExperienceMultiplier = '0.50f'
        ProficiencyLevelExperienceMultiplier = '0.50f'
        ProficiencyExperienceMultiplier = '1.00f'
        BuyPriceMultiplier = '1.20f'
        SellPriceMultiplier = '0.80f'
        FoodWeightMultiplier = '2.50f'
        PotionWeightMultiplier = '5.0f'
        ArrowWeightMultiplier = '1.75f'
        EquipmentRequirementMultiplier = '1.00f'
        DisableBonfireStashAccess = 'false'
        ViolentCrimeFineMultiplier = '2.50f'
        NonviolentCrimeFineMultiplier = '1.75f'
        EffectivenessFeedbackSensitivity = '1.00f'
    }
}

foreach ($preset in $presetValues.Keys) {
    $match = [regex]::Match(
        $difficulty,
        '(?s)case Preset\.' + [regex]::Escape($preset) + ':\s*tuning = new AppliedPresetTuning\s*\{(?<body>.*?)\};')
    if (!$match.Success) {
        throw "Steel and Bone applied-preset contract failed: missing $preset tuning block."
    }

    $body = $match.Groups['body'].Value
    $assignedProperties = [regex]::Matches($body, '(?m)^\s*(?<property>[A-Za-z0-9]+)\s*=') |
        ForEach-Object { $_.Groups['property'].Value }
    $uniqueAssignedProperties = @($assignedProperties | Select-Object -Unique)
    $expectedPropertyCount = $presetValues[$preset].Count
    $completeAssignmentSet = $assignedProperties.Count -eq $expectedPropertyCount -and
        $uniqueAssignedProperties.Count -eq $expectedPropertyCount
    if (!$completeAssignmentSet) {
        throw "Steel and Bone applied-preset contract failed: $preset must assign the complete tuning matrix exactly once."
    }

    foreach ($entry in $presetValues[$preset].GetEnumerator()) {
        $assignmentPattern = '(?m)^\s*' + [regex]::Escape($entry.Key) +
            '\s*=\s*' + [regex]::Escape($entry.Value) + ',?\s*$'
        if ($body -notmatch $assignmentPattern) {
            throw "Steel and Bone applied-preset contract failed: $preset is missing exact assignment $($entry.Key) = $($entry.Value)."
        }
    }
}

$governedBlock = [regex]::Match(
    $difficulty,
    '(?s)private ConfigEntryBase\[\] GetPresetValueSettings\(\).*?return new ConfigEntryBase\[\]\s*\{(?<body>.*?)\};')
if (!$governedBlock.Success) {
    throw 'Steel and Bone applied-preset contract failed: governed setting list is missing.'
}
$governedFields = [regex]::Matches($governedBlock.Groups['body'].Value, '_[A-Za-z0-9]+') |
    ForEach-Object Value
if ($governedFields.Count -ne 52 -or ($governedFields | Select-Object -Unique).Count -ne 52) {
    throw "Steel and Bone applied-preset contract failed: expected 52 unique governed settings; found $($governedFields.Count)."
}

$templateBody = [regex]::Match($difficulty, '(?s)private IDictionary<ConfigEntryBase, object> GetAppliedPresetValues\(object selected\).*?return new Dictionary<ConfigEntryBase, object>\s*\{(?<body>.*?)\};').Groups['body'].Value
$templateFields = [regex]::Matches($templateBody, '\{\s*(_[A-Za-z0-9]+),') | ForEach-Object { $_.Groups[1].Value }
if ($templateFields.Count -ne 52 -or ($templateFields | Select-Object -Unique).Count -ne 52 -or
    (Compare-Object $governedFields $templateFields)) {
    throw 'Steel and Bone applied-preset contract failed: the shared template must cover exactly the 52 governed settings.'
}
Assert-Contains $difficulty 'GetAppliedPresetValues\(preset\);[\s\S]{0,100}_applyingPreset = true;[\s\S]{0,120}pair.Key.BoxedValue = pair.Value;[\s\S]{0,100}_applyingPreset = false;' 'ApplyPreset must apply the shared template under the preset guard.'
Assert-Contains $main '_preset, 31, GetAppliedPresetValues, SetPresetRecoveryImporting, ResolveStoredPreset' 'Named recovery must use the same current template from applied-preset schema 31 onward.'
Assert-Contains $main 'profile.ApplyPresetPolicy\(CreateAppliedPresetRecoveryPolicy\(\)\);' 'Automatic recovery must use the named-preset policy.'
Assert-Contains $main 'ConfigPreviousSettingsRecovery.Bind\([^;]+CreateAppliedPresetRecoveryPolicy\(\)\);' 'Manual recovery must use the named-preset policy.'
foreach ($field in $governedFields) {
    Assert-Contains $main ([regex]::Escape('RestorePreservedSetting(profile, ' + $field + ',')) "$field must remain recoverable."
    $assignments = [regex]::Matches(
        $templateBody,
        '\{\s*' + [regex]::Escape($field) + ',\s*tuning\.').Count
    if ($assignments -ne 1) {
        throw "Steel and Bone applied-preset contract failed: $field must have one centralized applied assignment; found $assignments."
    }
}

foreach ($contract in @(
    'private void ApplySelectedPreset\(\)[\s\S]{0,250}_preset\.Value == Preset\.Custom',
    'private void OnDifficultySettingChanged[\s\S]{0,900}_preset\.Value = Preset\.Custom;',
    'private void Update\(\)\s*\{\s*RefreshFoaModManagerIfPending\(\);',
    'AccessTools\.TypeByName\("FoAModManager\.FoAModManagerApi"\)[\s\S]{0,250}AccessTools\.Method\(apiType, "Refresh"\)[\s\S]{0,250}refreshMethod\.Invoke\(null, null\);',
    'PrepareAppliedPresetRecovery\(\);\s*RestorePreservedConfigSettings\(\);\s*CompleteAppliedPresetRecovery\(\);\s*Grailwright\.Shared\.ConfigPreviousSettingsRecovery\.Bind\([^;]+\);\s*ApplySelectedPreset\(\);\s*Config\.Save\(\);',
    'private void Awake\(\)[\s\S]{0,500}BindConfig\(\);[\s\S]{0,1500}InitializeDifficultyOverhaul\(\);',
    'private void InitializeDifficultyOverhaul\(\)\s*\{\s*Config\.SettingChanged \+= OnDifficultySettingChanged;',
    'storedPreset[\s\S]*ResolveStoredPreset\(storedPreset, storedSchemaVersion\)',
    'oldAmplificationKey[\s\S]{0,500}_vanillaAmplificationStrength\.Value',
    'matchesNamedPreset[\s\S]{0,250}Preset\.Custom')) {
    Assert-Contains $source $contract "missing lifecycle or matrix contract: $contract"
}

Assert-Contains $main 'private bool AppliedPresetValuesMatch\(Preset preset\)[\s\S]{0,150}GetAppliedPresetValues\(preset\)' 'recovery matching must consume the same complete template.'
Assert-Contains $main '_invalidStoredPreset[\s\S]{0,150}_preset.Value = ' 'stored selector normalization must be applied after binding.'
Assert-Contains $difficulty '!Enum.IsDefined\(typeof\(Preset\), _preset.Value\)' 'unknown runtime selectors must never apply a named template.'
Assert-Contains $main 'ConfigSchemaVersion = 36;' 'schema 36 must reset persisted numeric selector metadata after adding Damnation and moving Custom.'
Assert-Contains $main 'ConfigRecoveryBaselineSchema = 14;' 'the original recovery baseline must not move.'

# Fixed Bind defaults are recovery metadata, not merely initial live values.
foreach ($field in $governedFields) {
    $property = $field.Substring(1, 1).ToUpperInvariant() + $field.Substring(2)
    $binding = [regex]::Match($source, [regex]::Escape($field) + '\s*=\s*Config\.Bind\(\s*"[^"]+",\s*"[^"]+",\s*(?<value>true|false|[0-9.]+f?)\s*,')
    if (!$binding.Success) { throw "Missing declared default for $field." }
    $expected = $presetValues.Hardened[$property]
    if ($expected -in @('true', 'false')) {
        $equal = $binding.Groups['value'].Value -eq $expected
    } else {
        $equal = [double]::Parse($binding.Groups['value'].Value.TrimEnd('f'), [cultureinfo]::InvariantCulture) -eq
            [double]::Parse($expected.TrimEnd('f'), [cultureinfo]::InvariantCulture)
    }
    if (!$equal) { throw "Hardened declared default differs from its template: $field." }
    $bindingBody = [regex]::Match($source, [regex]::Escape($field) + '\s*=\s*Config\.Bind\([\s\S]*?\);').Value
    $range = [regex]::Match($bindingBody, 'new AcceptableValueRange<(?:float|int)>\((?<min>[0-9.]+)f?,\s*(?<max>[0-9.]+)f?\)')
    if ($range.Success) {
        $minimum = [double]::Parse($range.Groups['min'].Value, [cultureinfo]::InvariantCulture)
        $maximum = [double]::Parse($range.Groups['max'].Value, [cultureinfo]::InvariantCulture)
        foreach ($preset in $presetValues.Keys) {
            $value = [double]::Parse($presetValues[$preset][$property].TrimEnd('f'), [cultureinfo]::InvariantCulture)
            if ($value -lt $minimum -or $value -gt $maximum) {
                throw "$preset value for $field is outside its actual binding range."
            }
        }
    } elseif ($expected -notin @('true', 'false')) {
        throw "Missing numeric range for governed setting $field."
    }
}

foreach ($runtimeContract in @(
    '_materialRuleIntensity\.Value',
    '_vanillaAmplificationStrength\.Value',
    '_playerDamageDealtMultiplier\.Value',
    '_playerDamageTakenMultiplier\.Value',
    '_staminaUsageMultiplier\.Value',
    '_manaUsageMultiplier\.Value',
    '_armorWeightPenaltyMultiplier\.Value',
    '_enemyAttackRecoveryMultiplier\.Value',
    '_playerPoiseDamageMultiplier\.Value',
    '_lightArmorMovementMultiplier\.Value',
    '_playerArrowVelocityMultiplier\.Value',
    '_hostileArrowVelocityMultiplier\.Value',
    '_enemyAwarenessMultiplier\.Value',
    '_potionPoisoningWindowSeconds\.Value',
    '_foodHealthRateMultiplier\.Value',
    '_foodHealthDurationMultiplier\.Value',
    '_foodStaminaPerSecond\.Value',
    '_tenacityFactor\.Value',
    'ConfiguredExperienceMultiplier\(_killExperienceMultiplier\)',
    'ConfiguredExperienceMultiplier\(_questExperienceMultiplier\)',
    'ConfiguredExperienceMultiplier\(_explorationExperienceMultiplier\)',
    'ConfiguredExperienceMultiplier\(_proficiencyLevelExperienceMultiplier\)',
    'ConfiguredExperienceMultiplier\(_proficiencyExperienceMultiplier\)',
    'setting = _violentCrimeFineMultiplier',
    'setting = _nonviolentCrimeFineMultiplier')) {
    Assert-Contains $source $runtimeContract "runtime does not read $runtimeContract."
}

if ($source -match 'switch\s*\(\s*_preset\.Value\s*\)') {
    throw 'Steel and Bone applied-preset contract failed: runtime still branches directly on the selector.'
}
if ($source -match '_temperedVanillaAmplification|_hardenedVanillaAmplification|_crucibleVanillaAmplification') {
    throw 'Steel and Bone applied-preset contract failed: inactive parallel amplification settings remain bound.'
}

Assert-Contains $testMatrix 'SAB-SMOKE-PRESET-01[\s\S]*all 52 governed values[\s\S]*selects Custom[\s\S]*Named and Custom states persist across reload' 'the focused in-game preset smoke row is missing or incomplete.'

Write-Output 'Steel and Bone applied-preset contracts passed.'
