$ErrorActionPreference = "Stop"
$modRoot = Split-Path -Parent $PSScriptRoot
$progression = Get-Content -LiteralPath (Join-Path $modRoot "src\SoulProgressionRuntime.cs") -Raw
$salvage = Get-Content -LiteralPath (Join-Path $modRoot "src\SoulSalvageRuntime.cs") -Raw

$gainFormatter = [regex]::Match(
    $progression,
    '(?s)internal static string FormatSoulVigorGain\(float award\).+?(?=\r?\n\s*internal static)')
if (!$gainFormatter.Success) {
    throw 'Missing shared Soul Vigor gain formatter.'
}
$gainHarness = @'
using System.Globalization;
using System.Reflection;
public static class SoulVigorGainHarness {
    public static float Total;
    public static bool CompatibleDeeds;
    private static MethodInfo _deedsRecordStatisticsMethod;
    private static void ResolveDeedsBridge() {
        _deedsRecordStatisticsMethod = CompatibleDeeds
            ? typeof(object).GetMethod("ToString") : null;
    }
    private static float GetSoulVigor() { return Total; }
    FORMATTER
}
'@
Add-Type -TypeDefinition $gainHarness.Replace(
    'FORMATTER', $gainFormatter.Value.Replace('internal static', 'public static'))
[SoulVigorGainHarness]::Total = 148
[SoulVigorGainHarness]::CompatibleDeeds = $false
if ([SoulVigorGainHarness]::FormatSoulVigorGain(12) -cne '+12 Soul Vigor (148 total)') {
    throw 'A gain without a compatible Deeds bridge must include the current balance.'
}
[SoulVigorGainHarness]::Total = 160
if ([SoulVigorGainHarness]::FormatSoulVigorGain(12) -cne '+12 Soul Vigor (160 total)') {
    throw 'Gain feedback must read the new balance rather than cache the preceding total.'
}
foreach ($deedsAvailable in @($false, $true)) {
    [SoulVigorGainHarness]::CompatibleDeeds = $deedsAvailable
    foreach ($nonGain in @(0, -12)) {
        if ([SoulVigorGainHarness]::FormatSoulVigorGain($nonGain) -cne '') {
            throw 'Non-positive changes must not produce a gain or balance segment.'
        }
    }
}
if ([SoulVigorGainHarness]::FormatSoulVigorGain(12) -cne '+12 Soul Vigor') {
    throw 'A compatible Deeds bridge must keep gain feedback compact.'
}
if (!$progression.Contains('text += FormatSoulVigorGain(award);') -or
    $salvage -notmatch 'FormatSoulVigorGain\(\s*actualRefund\)' -or
    !$salvage.Contains('FormatSoulVigorGain(vigorAward)')) {
    throw 'Harvests, Empowerment refunds, and rank rewards must share the gain formatter.'
}

Write-Output "Soul Vigor gain feedback checks passed."
