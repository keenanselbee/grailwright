[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$sharedPath = Join-Path $PSScriptRoot "shared\CorpseQualityBuckets.cs"
$steelPath = Join-Path $repoRoot "mods\SteelAndBone\src\SteelAndBone.cs"
$steelManifestPath = Join-Path $repoRoot "mods\SteelAndBone\mod.json"
$bloodPath = Join-Path $repoRoot "mods\BloodMagicExpansion\src\BloodMagicExpansion.cs"
$kbmPath = Join-Path $repoRoot "mods\KillingBlowMastery\src\KillingBlowMastery.cs"
$kbmManifestPath = Join-Path $repoRoot "mods\KillingBlowMastery\mod.json"

function Assert-Contract {
    param([bool]$Condition, [string]$Message)

    if (-not $Condition) {
        throw "Corpse-quality contract failed: $Message"
    }
}

function Get-QualityTier {
    param([double]$Quality)

    if ($Quality -le 0.25) { return "Meager" }
    if ($Quality -le 0.50) { return "Worthy" }
    if ($Quality -le 0.75) { return "Potent" }
    return "Prime"
}

function Apply-LevelAdjustment {
    param([double]$Quality, [double]$EnemyLevel, [double]$HeroLevel)

    $adjustment = [Math]::Max(-0.075, [Math]::Min(0.075, ($EnemyLevel - $HeroLevel) * 0.025))
    return [Math]::Max(0.0, [Math]::Min(1.0, $Quality + $adjustment))
}

$shared = Get-Content -LiteralPath $sharedPath -Raw
$steel = Get-Content -LiteralPath $steelPath -Raw
$steelManifest = Get-Content -LiteralPath $steelManifestPath -Raw | ConvertFrom-Json
$blood = Get-Content -LiteralPath $bloodPath -Raw
$kbm = Get-Content -LiteralPath $kbmPath -Raw
$kbmManifest = Get-Content -LiteralPath $kbmManifestPath -Raw | ConvertFrom-Json

Assert-Contract ($shared.Contains('DefaultReferenceKillXp = 700.0f')) "untagged XP reference is not 700."
Assert-Contract ($shared.Contains('DefaultReferenceMaxHealth = 3400.0f')) "untagged health reference is not 3400."
Assert-Contract ($shared.Contains('DefaultLevelQualityPerLevel = 0.025f')) "level adjustment is not 2.5% per level."
Assert-Contract ($shared.Contains('DefaultMaximumLevelQualityAdjustment = 0.075f')) "level adjustment cap is not 7.5%."
Assert-Contract ($shared.Contains('EliteQualityBonus = 0.10f')) "Elite bonus is not 10%."
Assert-Contract ($shared.Contains('MiniBossQualityBonus = 0.175f')) "MiniBoss bonus is not 17.5%."
Assert-Contract ($shared.Contains('BossMinimumQuality = 0.875f')) "Boss minimum is not Prime."
Assert-Contract ($shared.Contains('case 0:') -and $shared.Contains('quality01 = 0.05f;')) "Tier 0 anchor is not 0.05."
Assert-Contract ($shared.Contains('case 1:') -and $shared.Contains('quality01 = 0.125f;')) "Tier 1 anchor is not 0.125."
Assert-Contract ($shared.Contains('case 2:') -and $shared.Contains('quality01 = 0.23f;')) "Tier 2 anchor is not 0.23."
Assert-Contract ($shared.Contains('case 3:') -and $shared.Contains('quality01 = 0.425f;')) "Tier 3 anchor is not 0.425."
Assert-Contract ($shared.Contains('case 4:') -and $shared.Contains('quality01 = 0.625f;')) "Tier 4 anchor is not 0.625."
Assert-Contract ($shared.Contains('case 5:') -and $shared.Contains('quality01 = 0.80f;')) "Tier 5 anchor is not 0.80."
Assert-Contract ($shared.Contains('case 6:') -and $shared.Contains('quality01 = 0.90f;')) "Tier 6 anchor is not 0.90."
Assert-Contract ($shared.Contains('case 7:') -and $shared.Contains('quality01 = 1.0f;')) "Tier 7 anchor is not 1.0."

Assert-Contract (-not (@($steelManifest.sourceFiles) -contains '../../tools/shared/CorpseQualityBuckets.cs')) "Steel and Bone still compiles the corpse-quality helper."
Assert-Contract (-not $steel.Contains('CorpseQualityBuckets')) "Steel and Bone still owns corpse-quality calculation."
Assert-Contract (-not $steel.Contains('TryGetKillingBlowQuality')) "Steel and Bone still exposes killing-blow quality."
Assert-Contract (-not $steel.Contains('KillingBlowResolved')) "Steel and Bone still publishes killing-blow events."

Assert-Contract (@($kbmManifest.sourceFiles) -contains '../../tools/shared/CorpseQualityBuckets.cs') "Killing Blow Mastery does not compile the shared corpse-quality buckets."
Assert-Contract ($kbm.Contains('public const int ApiVersion = 2;')) "Killing Blow Mastery execution-visual API is not v2."
Assert-Contract ($kbm.Contains('public static bool TryGetExecutionCorpseQuality(')) "Killing Blow Mastery does not expose standalone execution corpse quality."
Assert-Contract ([regex]::IsMatch($kbm, 'TryGetExecutionTargetQualityForInterop[\s\S]*?TryCalculateExecutionTargetQuality')) "Killing Blow Mastery does not own execution corpse quality."
Assert-Contract (-not $kbm.Contains('TryGetSteelAndBoneTargetQuality')) "Killing Blow Mastery still delegates corpse quality to Steel and Bone."
Assert-Contract ($kbm.Contains('public static class KillingBlowApi') -and $kbm.Contains('public const int ApiVersion = 1;')) "Killing Blow Mastery's killing-blow API v1 is missing."
Assert-Contract ($kbm.Contains('public sealed class KillingBlowSnapshot') -and $kbm.Contains('public static event Action<object> Resolved;')) "Killing Blow Mastery does not publish quality-bearing killing-blow snapshots."
Assert-Contract ([regex]::IsMatch($kbm, 'string\.Equals\([\s\S]*?"Tier:" \+ tier\.ToString\([\s\S]*?StringComparison\.Ordinal')) "Killing Blow Mastery does not use exact Tier tags."
Assert-Contract ([regex]::IsMatch($kbm, 'CorpseQualityBuckets\s*\.CalculateIntrinsicQuality01\(')) "Killing Blow Mastery does not use shared intrinsic quality."
Assert-Contract ([regex]::IsMatch($kbm, 'CorpseQualityBuckets\s*\.ApplyThreatClassAdjustment\(')) "Killing Blow Mastery does not use shared threat-class weighting."
Assert-Contract ([regex]::IsMatch($kbm, 'CorpseQualityBuckets\s*\.ApplyBoundedRelativeLevelAdjustment\(')) "Killing Blow Mastery does not use shared bounded level weighting."
Assert-Contract ([regex]::IsMatch($kbm, 'CorpseQualityBuckets\s*\.GetTier\(')) "Killing Blow Mastery does not use shared final tier buckets."

Assert-Contract ($blood.Contains('ConfigSchemaVersion = 30')) "Blood Magic Expansion schema is not 30."
Assert-Contract (-not $blood.Contains('"ReferenceKillXP"')) "Blood Magic Expansion still binds ReferenceKillXP."
Assert-Contract (-not $blood.Contains('"ReferenceMaxHealth"')) "Blood Magic Expansion still binds ReferenceMaxHealth."
Assert-Contract ($blood.Contains('TryResolveCorpseNativeTier(')) "Blood Magic Expansion does not resolve native tiers."
Assert-Contract ($blood.Contains('ResolveCorpseExpLevel(')) "Blood Magic Expansion does not resolve enemy XP level."
Assert-Contract ($blood.Contains('ResolveCorpseEffectiveKillXp(')) "Blood Magic Expansion lost its separate actual-XP path."
Assert-Contract ($blood.Contains('public const int ApiVersion = 10;')) "Blood Magic API changed unexpectedly."

Assert-Contract ((Get-QualityTier (Apply-LevelAdjustment 0.125 3 8)) -eq "Meager") "a level-8 hero's early wolf is not Meager."
Assert-Contract ((Get-QualityTier (Apply-LevelAdjustment 0.23 10 8)) -eq "Worthy") "a level-8 hero's early Lost Knight is not Worthy."
Assert-Contract ((Get-QualityTier (Apply-LevelAdjustment 0.23 5 8)) -eq "Meager") "a level-8 hero's early skeleton is not Meager."
Assert-Contract ([Math]::Abs((Apply-LevelAdjustment 0.90 1 100) - 0.825) -lt 0.000001) "downward level adjustment exceeds its 7.5% cap."
Assert-Contract ([Math]::Abs((Apply-LevelAdjustment 0.23 100 1) - 0.305) -lt 0.000001) "upward level adjustment exceeds its 7.5% cap."

Write-Host "Corpse-quality contracts passed."
