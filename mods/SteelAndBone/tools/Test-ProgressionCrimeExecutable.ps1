[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$modRoot = Split-Path -Parent $PSScriptRoot
$repositoryRoot = Split-Path -Parent (Split-Path -Parent $modRoot)
$difficultyPath = Join-Path $modRoot 'src\DifficultyOverhaul.cs'
$mainPath = Join-Path $modRoot 'src\SteelAndBone.cs'
$harnessPath = Join-Path $PSScriptRoot 'ProgressionCrimeHarness.cs'
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'

foreach ($path in @($difficultyPath, $mainPath, $harnessPath)) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing progression/crime executable input: $path" }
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

function Get-NestedTypeBlock([string]$Source, [string]$Name) {
    $matches = [regex]::Matches($Source, ('private static class\s+' + [regex]::Escape($Name) + '\s*\{'))
    if ($matches.Count -ne 1) { throw "Expected exactly one production nested type: $Name" }
    $start = $matches[0].Index
    $opening = $Source.IndexOf('{', $start)
    $depth = 1
    $position = $opening + 1
    while ($depth -gt 0 -and $position -lt $Source.Length) {
        if ($Source[$position] -eq '{') { $depth++ }
        if ($Source[$position] -eq '}') { $depth-- }
        $position++
    }
    if ($depth -ne 0) { throw "Unterminated production nested type: $Name" }
    return $Source.Substring($start, $position - $start).Replace('private ', 'internal ')
}

function Assert-Contains([string]$Source, [string]$Pattern, [string]$Message) {
    if ($Source -notmatch $Pattern) { throw "Steel and Bone progression/crime source contract failed: $Message" }
}

$scratchRoot = [IO.Path]::GetFullPath((Join-Path $repositoryRoot '.codex-temp'))
$scratch = Join-Path $scratchRoot ('progression-crime-harness-' + [guid]::NewGuid().ToString('N'))
function Assert-OwnedScratch([string]$Path) {
    $resolved = [IO.Path]::GetFullPath($Path)
    $prefix = $scratchRoot.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if (-not $resolved.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to remove a path outside the progression/crime scratch root: $resolved"
    }
}

Assert-OwnedScratch $scratch
New-Item -ItemType Directory -Path $scratch | Out-Null
try {
    $difficulty = Get-Content -LiteralPath $difficultyPath -Raw
    $main = Get-Content -LiteralPath $mainPath -Raw

    foreach ($binding in @(
        '"KillExperienceMultiplier",\s*0\.80f',
        '"QuestExperienceMultiplier",\s*0\.80f',
        '"ExplorationExperienceMultiplier",\s*0\.80f',
        '"ProficiencyLevelExperienceMultiplier",\s*0\.80f',
        '"ProficiencyExperienceMultiplier",\s*1\.0f',
        '"ViolentCrimeFineMultiplier",\s*2\.0f',
        '"NonviolentCrimeFineMultiplier",\s*1\.5f',
        '"ModifyExplorationExperience",\s*true',
        '"ModifyProficiencyLevelExperience",\s*true',
        '"ModifyCrimeBounties",\s*true')) {
        Assert-Contains $difficulty $binding "missing default binding $binding"
    }
    foreach ($setting in @(
        '_killExperienceMultiplier', '_questExperienceMultiplier', '_explorationExperienceMultiplier',
        '_proficiencyLevelExperienceMultiplier', '_proficiencyExperienceMultiplier',
        '_violentCrimeFineMultiplier', '_nonviolentCrimeFineMultiplier', '_modifyCrimeBounties')) {
        Assert-Contains $main ('RestorePreservedSetting\(profile,\s*' + [regex]::Escape($setting)) "missing config recovery for $setting"
    }
    Assert-Contains $difficulty 'HeroDevelopment\), "RewardExpAsPercentOfNextLevel"' 'missing character percent-experience hook'
    Assert-Contains $difficulty 'NewLocationNotificationData constructor[\s\S]*?ApplyPercentExperience\(ChangeReason\.Exploration, ref expMultiplier\)' 'discovery display does not use the exploration scale'
    Assert-Contains $difficulty 'AccessTools\.Constructor\(typeof\(Crime\), new Type\[\][\s\S]*?typeof\(CrimeArchetype\)\.MakeByRefType\(\), typeof\(ICrimeSource\),[\s\S]*?typeof\(float\), typeof\(CrimeSituation\)[\s\S]*?CrimeBountyPatch' 'missing Crime constructor bounty-snapshot hook'
    Assert-Contains $difficulty 'Postfix\(ICrimeSource source, Crime __instance, ref float ____bountyMultiplier\)' 'crime snapshot postfix does not inject the source and private multiplier'
    Assert-Contains $difficulty 'source is FakeCrimeSource' 'scripted crime source is not excluded from bounty scaling'
    if ($difficulty -match 'AccessTools\.Method\(typeof\(Crime\), "Bounty"\)') {
        throw 'Steel and Bone progression/crime source contract failed: Crime.Bounty getter must not rescale deferred bounties.'
    }
    Assert-Contains $difficulty 'ExperienceModifierIsEffective\(_modifyKillExperience, _killExperienceMultiplier\)' 'kill XP overlap does not use its own live multiplier'
    if ($difficulty -match 'PlayerPressureModifierIsEffective\(_modify(?:Kill|Quest|Proficiency)Experience\)') {
        throw 'Steel and Bone progression/crime source contract failed: XP overlap still depends on player damage pressure.'
    }

    $methods = @(
        'DifficultyModifiersAreEnabled', 'DifficultyModifierIsEnabled', 'ApplyKillExperience',
        'ApplyQuestExperience', 'ApplyProficiencyExperience', 'ConfiguredExperienceMultiplier',
        'ExperienceModifierIsEffective', 'ApplyPercentExperience', 'ApplyCrimeBounty', 'ApproximatelyNeutral'
    ) | ForEach-Object { Get-MethodBlock $difficulty $_ }
    $crimeBountyPatch = Get-NestedTypeBlock $difficulty 'CrimeBountyPatch'
    $harness = Get-Content -LiteralPath $harnessPath -Raw
    $harnessBody = [regex]::Replace($harness, '^(?:using [^;]+;\s*)+', '')
    $doubles = @"
namespace BepInEx.Configuration
{
    internal sealed class ConfigEntry<T> { internal T Value; internal ConfigEntry(T value) { Value = value; } }
}
namespace UnityEngine
{
    internal static class Mathf {
        internal static float Clamp(float value, float minimum, float maximum) { return System.Math.Max(minimum, System.Math.Min(maximum, value)); }
        internal static int FloorToInt(float value) { return (int)System.Math.Floor(value); }
    }
}
namespace Grailwright.Shared { internal static class BorrowedHeroContext { internal static bool IsActive; } }
namespace Awaken.TG.Main.Heroes.Stats { internal enum ChangeReason { Exploration, Proficiency, Quest, Crafting, Forceful } }
namespace Awaken.TG.Main.Fights.Factions.Crimes
{
    internal enum SimpleCrimeType { None, Trespassing, Theft, Pickpocket, Combat, Murder, Lockpicking, Custom }
    internal interface ICrimeSource { }
    internal sealed class FakeCrimeSource : ICrimeSource { }
    internal sealed class OrdinaryCrimeSource : ICrimeSource { }
    internal enum CrimeSituation { None }
    internal sealed class CrimeArchetype { internal SimpleCrimeType SimpleCrimeType; internal CrimeArchetype(SimpleCrimeType type) { SimpleCrimeType = type; } }
    internal sealed class Crime { internal CrimeArchetype Archetype; internal Crime(CrimeArchetype archetype) { Archetype = archetype; } }
}
namespace SteelAndBone
{
    using System;
    using BepInEx.Configuration;
    using UnityEngine;
    using Awaken.TG.Main.Heroes.Stats;
    using Awaken.TG.Main.Fights.Factions.Crimes;

    public sealed partial class SteelAndBonePlugin
    {
        private const float NeutralTolerance = 0.0001f;
        private ConfigEntry<bool> _enabled;
        private ConfigEntry<bool> _difficultyModifiersEnabled;
        private ConfigEntry<bool> _modifyKillExperience;
        private ConfigEntry<bool> _modifyQuestExperience;
        private ConfigEntry<bool> _modifyProficiencyExperience;
        private ConfigEntry<bool> _modifyExplorationExperience;
        private ConfigEntry<bool> _modifyProficiencyLevelExperience;
        private ConfigEntry<bool> _modifyCrimeBounties;
        private ConfigEntry<float> _killExperienceMultiplier;
        private ConfigEntry<float> _questExperienceMultiplier;
        private ConfigEntry<float> _proficiencyExperienceMultiplier;
        private ConfigEntry<float> _explorationExperienceMultiplier;
        private ConfigEntry<float> _proficiencyLevelExperienceMultiplier;
        private ConfigEntry<float> _violentCrimeFineMultiplier;
        private ConfigEntry<float> _nonviolentCrimeFineMultiplier;

        internal static SteelAndBonePlugin Instance;

        internal ConfigEntry<bool> KillToggle { get { return _modifyKillExperience; } }
        internal ConfigEntry<float> KillMultiplier { get { return _killExperienceMultiplier; } }
        internal ConfigEntry<bool> CrimeToggle { get { return _modifyCrimeBounties; } }

        internal void InitializeHarnessSettings()
        {
            _enabled = new ConfigEntry<bool>(true);
            _difficultyModifiersEnabled = new ConfigEntry<bool>(true);
            _modifyKillExperience = new ConfigEntry<bool>(true);
            _modifyQuestExperience = new ConfigEntry<bool>(true);
            _modifyProficiencyExperience = new ConfigEntry<bool>(true);
            _modifyExplorationExperience = new ConfigEntry<bool>(true);
            _modifyProficiencyLevelExperience = new ConfigEntry<bool>(true);
            _modifyCrimeBounties = new ConfigEntry<bool>(true);
            SetExperienceMultipliers(0.90f, 0.90f, 0.90f, 0.90f, 0.90f);
            SetCrimeMultipliers(2.0f, 1.5f);
        }

        internal void SetMaster(bool enabled) { _difficultyModifiersEnabled.Value = enabled; }
        internal void SetPluginEnabled(bool enabled) { _enabled.Value = enabled; }
        internal void SetExperienceMultipliers(float kill, float quest, float exploration, float proficiencyLevel, float practice)
        {
            _killExperienceMultiplier = new ConfigEntry<float>(kill);
            _questExperienceMultiplier = new ConfigEntry<float>(quest);
            _explorationExperienceMultiplier = new ConfigEntry<float>(exploration);
            _proficiencyLevelExperienceMultiplier = new ConfigEntry<float>(proficiencyLevel);
            _proficiencyExperienceMultiplier = new ConfigEntry<float>(practice);
        }
        internal void SetCrimeMultipliers(float violent, float nonviolent)
        {
            _violentCrimeFineMultiplier = new ConfigEntry<float>(violent);
            _nonviolentCrimeFineMultiplier = new ConfigEntry<float>(nonviolent);
        }
        private void LogDifficultyDiagnostic(string lever, float before, float after, float adjustment) { }
$($methods -join "`n")
$crimeBountyPatch
    }
}
"@
    $program = @"
public static class Program
{
    public static void Main() { SteelAndBone.ProgressionCrimeHarness.Run(); }
}
"@
    Set-Content -LiteralPath (Join-Path $scratch 'Program.cs') -Value ("using System;`nusing Awaken.TG.Main.Heroes.Stats;`nusing Awaken.TG.Main.Fights.Factions.Crimes;`n" + $doubles + "`n" + $harnessBody + "`n" + $program) -Encoding utf8
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable><NoWarn>0649</NoWarn></PropertyGroup>
</Project>
"@ | Set-Content -LiteralPath (Join-Path $scratch 'ProgressionCrimeHarness.csproj') -Encoding utf8
    & $dotnet run --project (Join-Path $scratch 'ProgressionCrimeHarness.csproj') --nologo
    if ($LASTEXITCODE -ne 0) { throw "Progression/crime harness failed with exit code $LASTEXITCODE." }
}
finally {
    if (Test-Path -LiteralPath $scratch) { Assert-OwnedScratch $scratch; Remove-Item -LiteralPath $scratch -Recurse -Force }
}

Write-Output 'Steel and Bone progression and crime executable regressions passed.'
