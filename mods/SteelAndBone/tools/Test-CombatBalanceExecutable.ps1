[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$modRoot = Split-Path -Parent $PSScriptRoot
$repositoryRoot = Split-Path -Parent (Split-Path -Parent $modRoot)
$mainPath = Join-Path $modRoot 'src\SteelAndBone.cs'
$difficultyPath = Join-Path $modRoot 'src\DifficultyOverhaul.cs'
$catalogPath = Join-Path $modRoot 'src\CombatLessonCatalog.cs'
$harnessPath = Join-Path $PSScriptRoot 'CombatBalanceHarness.cs'
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'

foreach ($path in @($mainPath, $difficultyPath, $catalogPath, $harnessPath)) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing combat balance harness input: $path" }
}
if (-not (Test-Path -LiteralPath $dotnet -PathType Leaf)) { throw "The .NET SDK host is missing: $dotnet" }

function Get-MethodBlock([string]$Source, [string]$Name) {
    $matches = [regex]::Matches($Source, ('private (?:static )?[\w<>]+\s+' + [regex]::Escape($Name) + '\s*\('))
    if ($matches.Count -ne 1) { throw "Expected exactly one production method: $Name" }
    $start = $matches[0].Index
    $opening = $Source.IndexOf('{', $start)
    $depth = 1
    $position = $opening + 1
    while ($depth -gt 0 -and $position -lt $Source.Length) {
        if ($Source[$position] -eq '{') { $depth++ }
        if ($Source[$position] -eq '}') { $depth-- }
        $position++
    }
    if ($depth -ne 0) { throw "Unterminated production method: $Name" }
    return $Source.Substring($start, $position - $start).Replace('private ', 'internal ')
}

$scratchRoot = [IO.Path]::GetFullPath((Join-Path $repositoryRoot '.codex-temp'))
$scratch = Join-Path $scratchRoot ('combat-balance-harness-' + [guid]::NewGuid().ToString('N'))
function Assert-OwnedScratch([string]$Path) {
    $resolved = [IO.Path]::GetFullPath($Path)
    $prefix = $scratchRoot.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if (-not $resolved.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to remove a path outside the combat-balance scratch root: $resolved"
    }
}

Assert-OwnedScratch $scratch
New-Item -ItemType Directory -Path $scratch | Out-Null
try {
    $main = Get-Content -LiteralPath $mainPath -Raw
    $difficulty = Get-Content -LiteralPath $difficultyPath -Raw
    $catalog = Get-Content -LiteralPath $catalogPath -Raw
    $harness = Get-Content -LiteralPath $harnessPath -Raw
    $methods = @(
        'EliteRuleClampsEnabled', 'GetEliteWeaknessBonusRetention', 'GetEliteMinimumResistanceMultiplier',
        'ApplyEliteRuleClamp', 'TryGetOrdinaryHumanoidArmorTier', 'GetOrdinaryHumanoidArmorMaterial',
        'GetArmorTargetLabel', 'TryResolveArrowMaterialRule', 'TryResolveArmorTierPhysicalRule',
        'ApplyPresetIntensity', 'ResolveFixedMatchup', 'HasMeaningfulEffect', 'GetRuleImpact', 'ResolveNativePartSubtype',
        'GetVanillaAmplificationStrength', 'GetMinimumAmplifiedVanillaResistance',
        'GetMaximumAmplifiedVanillaWeakness', 'AmplifyVanillaMultiplier',
        'EnsureDamagePartAdjustmentCapacity', 'TryApplyWeightedDamageComposition',
        'PopulatePartDamageClassification'
    ) | ForEach-Object { Get-MethodBlock $main $_ }
    $methods += Get-MethodBlock $difficulty 'GetTenacityWeaknessStrength'
    $harnessBody = [regex]::Replace($harness, '^(?:using [^;]+;\s*)+', '')
    $doubles = @"
namespace SteelAndBone
{
    internal sealed class ConfigEntry<T> { internal T Value; internal ConfigEntry(T value) { Value = value; } }
    internal static class Mathf { internal static float Clamp01(float value) { return value < 0.0f ? 0.0f : value > 1.0f ? 1.0f : value; } }
    [System.Flags]
    internal enum DamageTag { None = 0, BloodMagic = 1, Bleed = 2, Poison = 4, Wyrdness = 8, Slashing = 16, Piercing = 32, Bludgeoning = 64, GenericPhysical = 128, GenericMagical = 256, Fire = 512, Cold = 1024, Electric = 2048, Wet = 4096, Burn = 8192, Arrow = 16384, DirectSpell = 32768, Necrotic = 65536 }
    internal enum DamageSubType { GenericPhysical, Slashing, Piercing, Bludgeoning, GenericMagical, Fire, Cold, Electric, Wet, Pure, Default, Poison, Wyrdness }
    internal enum EnemyArmorTier { Unknown, Exposed, Light, Medium, Heavy }
    internal enum EnemyArmorMaterial { Unknown, None, Fabric, Leather, Metal }
    internal sealed class EnemyArmorProfile { internal EnemyArmorTier Tier; internal EnemyArmorMaterial Material; internal string Evidence; }
    internal sealed class TargetClassification {
        internal bool IsEliteClass; internal bool IsHumanoidFlesh; internal bool IsArmoredHumanoid; internal bool IsBoneUndead;
        internal bool IsConstruct; internal bool IsFleshUndead; internal bool IsWyrd; internal bool IsDrownedZombie;
        internal bool IsInfectedFlesh; internal bool IsSeaFlesh; internal bool IsSpirit; internal bool IsFlora;
        internal bool IsConfirmedSkeleton; internal bool HasStoneBody; internal bool HasWoodBody; internal bool IsSwarm; internal bool IsFlesh;
        internal EnemyArmorProfile ArmorProfile;
    }
    internal sealed class DamageClassification {
        internal bool IsArrow; internal bool IsDirectSpell; internal bool IsBludgeoning; internal bool IsPiercing;
        internal bool IsSlashing; internal bool IsGenericPhysical; internal bool IsGenericMagical; internal bool IsMiningToolCombatHit; internal string PhysicalTypeHint;
        internal bool IsNecrotic; internal bool IsBurn; internal bool IsPommel; internal bool IsHeavyAttack; internal bool IsAreaAttack;
        internal bool IsAxe; internal bool IsBloodMagic; internal bool IsBleed; internal bool IsPoison; internal bool IsWyrdness;
        internal bool IsFire; internal bool IsCold; internal bool IsElectric; internal bool IsWet;
        internal bool HasResolvedPhysicalNative; internal float ResolvedPhysicalNative; internal string ResolvedPhysicalSubtype; internal DamageTag Tags;
        internal bool HasAny(DamageTag tags) { return (Tags & tags) != DamageTag.None; }
    }
    internal sealed class Damage {
        internal bool WeakSpotHit; internal bool HasResolvedEffectiveness; internal float ResolvedEffectiveness;
        internal bool HasNativeEffectiveness; internal float NativeEffectiveness; internal bool SkipNative; internal float DampedMultiplier;
        internal bool IsDamageOverTime; internal DamageTypeData DamageTypeData; internal DamageReceivedMultiplierData DamageReceivedMultiplierData;
        internal readonly System.Collections.Generic.Dictionary<DamageTag, float> CustomMultipliers = new System.Collections.Generic.Dictionary<DamageTag, float>();
        internal readonly System.Collections.Generic.HashSet<DamageTag> NativeSkippedCustomRules = new System.Collections.Generic.HashSet<DamageTag>();
    }
    internal sealed class DamageTypeData { internal DamageParts Parts; }
    internal struct DamageTypeDataPart {
        internal DamageSubType SubType; internal float PercentageAsFloat; internal float TotalDamageMultiplier;
        internal DamageTypeDataPart(DamageSubType subtype, float percentage, float total) { SubType = subtype; PercentageAsFloat = percentage; TotalDamageMultiplier = total; }
        internal void SetTotalDamageMultiplier(float multiplier) { TotalDamageMultiplier = multiplier; }
    }
    internal sealed class DamageParts {
        private readonly DamageTypeDataPart[] _parts;
        internal DamageParts(DamageTypeDataPart[] parts) { _parts = parts; }
        internal int Count { get { return _parts.Length; } }
        internal DamageTypeDataPart this[int index] { get { return _parts[index]; } }
        internal Enumerator GetEnumerator() { return new Enumerator(_parts); }
        internal struct Enumerator : System.IDisposable {
            private readonly DamageTypeDataPart[] _parts; private int _index;
            internal Enumerator(DamageTypeDataPart[] parts) { _parts = parts; _index = -1; }
            internal bool MoveNext() { _index++; return _index < _parts.Length; }
            internal ref DamageTypeDataPart Current { get { return ref _parts[_index]; } }
            public void Dispose() { }
        }
    }
    internal sealed class DamageReceivedMultiplierData {
        private readonly System.Collections.Generic.Dictionary<DamageSubType, float> _multipliers = new System.Collections.Generic.Dictionary<DamageSubType, float>();
        internal void Set(DamageSubType subtype, float multiplier) { _multipliers[subtype] = multiplier; }
        internal float GetMultiplierForSubtype(DamageSubType subtype) { float multiplier; return _multipliers.TryGetValue(subtype, out multiplier) ? multiplier : 1.0f; }
    }
    internal sealed class PendingDamageFeedback { internal System.Collections.Generic.List<CombatLesson> Lessons; }
    internal struct DamageRuleMatch {
        internal float Multiplier; internal string TargetLabel; internal string DamageLabel; internal int Priority;
        internal float Impact; internal float PresetMultiplier; internal bool WasEliteClamped;
        internal DamageRuleMatch(float multiplier, string targetLabel, string damageLabel, int priority, float impact, float presetMultiplier, bool wasEliteClamped) {
            Multiplier = multiplier; TargetLabel = targetLabel; DamageLabel = damageLabel; Priority = priority;
            Impact = impact; PresetMultiplier = presetMultiplier; WasEliteClamped = wasEliteClamped;
        }
    }
    public sealed partial class SteelAndBonePlugin {
        private ConfigEntry<bool> _eliteRuleClampsEnabled;
        private ConfigEntry<float> _eliteWeaknessBonusRetention;
        private ConfigEntry<float> _eliteMinimumResistanceMultiplier;
        private ConfigEntry<float> _materialRuleIntensity;
        private ConfigEntry<bool> _fixedMatchupsEnabled;
        private ConfigEntry<float> _fixedResistanceMultiplier;
        private ConfigEntry<float> _fixedWeaknessMultiplier;
        private ConfigEntry<bool> _amplifyVanillaMultipliers;
        private ConfigEntry<float> _vanillaAmplificationStrength;
        private ConfigEntry<float> _minimumAmplifiedVanillaResistance;
        private ConfigEntry<float> _maximumAmplifiedVanillaWeakness;
        private DamageClassification _partDamageClassification = new DamageClassification();
        private float[] _damagePartAdjustments = new float[1];
        private readonly System.Collections.Generic.Dictionary<int, PendingDamageFeedback> _pendingDamageFeedback = new System.Collections.Generic.Dictionary<int, PendingDamageFeedback>();
        internal float LastFeedbackMultiplier = float.NaN;
        internal float LastLessonMultiplier = float.NaN;
        public void SetFixedMatchups(bool enabled, float resistance, float weakness) {
            _fixedMatchupsEnabled = new ConfigEntry<bool>(enabled);
            _fixedResistanceMultiplier = new ConfigEntry<float>(resistance);
            _fixedWeaknessMultiplier = new ConfigEntry<float>(weakness);
        }
        private static readonly DamageTag PhysicalDamageTags = DamageTag.Slashing | DamageTag.Piercing | DamageTag.Bludgeoning | DamageTag.GenericPhysical;
        public void SetEliteSettings(bool enabled, float retention, float floor) {
            _eliteRuleClampsEnabled = new ConfigEntry<bool>(enabled); _eliteWeaknessBonusRetention = new ConfigEntry<float>(retention);
            _eliteMinimumResistanceMultiplier = new ConfigEntry<float>(floor);
        }
        public void SetMaterialIntensity(float intensity) { _materialRuleIntensity = new ConfigEntry<float>(intensity); }
        public void SetNativeAmplification(bool enabled, float strength) {
            _amplifyVanillaMultipliers = new ConfigEntry<bool>(enabled); _vanillaAmplificationStrength = new ConfigEntry<float>(strength);
            _minimumAmplifiedVanillaResistance = new ConfigEntry<float>(0.20f); _maximumAmplifiedVanillaWeakness = new ConfigEntry<float>(1.85f);
        }
        private static float Clamp(float value, float minimum, float maximum) { return System.Math.Max(minimum, System.Math.Min(maximum, value)); }
        private bool ShouldSkipForVanillaMultiplier(DamageTag tags, DamageClassification classification, object damage, out string subtype, out float multiplier) {
            Damage test = damage as Damage; subtype = test != null && test.SkipNative ? "harness" : ""; multiplier = test != null && test.SkipNative ? 0.80f : 1.0f; return test != null && test.SkipNative;
        }
        private float DampArmorTierResistanceAgainstNativeArmor(float multiplier, TargetClassification target, object damage) {
            Damage test = damage as Damage; return test != null && test.DampedMultiplier > 0.0f ? test.DampedMultiplier : multiplier;
        }
        private bool TryGetDamageEffectivenessMultiplier(Damage damage, out float multiplier) {
            multiplier = damage == null ? 1.0f : damage.ResolvedEffectiveness; return damage != null && damage.HasResolvedEffectiveness;
        }
        private static bool TryGetNativeDamageEffectivenessMultiplier(Damage damage, out float multiplier) {
            multiplier = damage == null ? 1.0f : damage.NativeEffectiveness; return damage != null && damage.HasNativeEffectiveness;
        }
        private bool TryResolveDamagePartRule(TargetClassification target, DamageClassification part, Damage damage, out DamageRuleMatch match) {
            match = default(DamageRuleMatch); if (damage == null || damage.NativeSkippedCustomRules.Contains(part.Tags)) return false;
            float multiplier; if (!damage.CustomMultipliers.TryGetValue(part.Tags, out multiplier)) return false;
            match = new DamageRuleMatch(multiplier, "Harness", part.ResolvedPhysicalSubtype, 1, GetRuleImpact(multiplier), multiplier, false); return true;
        }
        private bool CombatLessonsEnabled() { return false; }
        private void CollectPartLessons(System.Collections.Generic.List<CombatLesson> lessons, TargetClassification target, DamageClassification part, DamageRuleMatch match, bool matched, float multiplier) { LastLessonMultiplier = multiplier; }
        private void RememberDamageFeedback(Damage damage, float multiplier, string target, string kind) {
            LastFeedbackMultiplier = multiplier; _pendingDamageFeedback[System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(damage)] = new PendingDamageFeedback();
        }
        private bool DiagnosticsEnabled() { return false; }
        private void LogDiagnostic(string message) { }
        private void ShowDamageDecisionDiagnostic(string key, string message) { }
$($methods -join "`n")
    }
}
"@
    $program = @"
public static class Program
{
    public static void Main() { SteelAndBone.CombatBalanceHarness.Run(); }
}
"@
    Set-Content -LiteralPath (Join-Path $scratch 'Program.cs') -Value ("using System.Globalization;`nusing System.Runtime.CompilerServices;`n" + $catalog + "`n" + $doubles + "`n" + $harnessBody + "`n" + $program) -Encoding utf8
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable><NoWarn>0649</NoWarn></PropertyGroup>
</Project>
"@ | Set-Content -LiteralPath (Join-Path $scratch 'CombatBalanceHarness.csproj') -Encoding utf8
    & $dotnet run --project (Join-Path $scratch 'CombatBalanceHarness.csproj') --nologo
    if ($LASTEXITCODE -ne 0) { throw "Combat balance harness failed with exit code $LASTEXITCODE." }
}
finally {
    if (Test-Path -LiteralPath $scratch) { Assert-OwnedScratch $scratch; Remove-Item -LiteralPath $scratch -Recurse -Force }
}

Write-Output 'Steel and Bone combat balance executable regressions passed.'
