$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (Join-Path $modRoot 'src\BloodMagicExpansion.cs') -Raw
$method = [regex]::Match($source, '(?s)private float GetBloodEssenceGainForQuality\(float quality\).+?(?=\r?\n\s*private )')
if (!$method.Success) { throw 'Missing production Essence reward calculation.' }
$constants = [regex]::Matches($source, '(?m)^\s*private const float (?:\w+BloodEssenceAward|CorpseLeech(?:Meager|Worthy|Potent)QualityMax) =\s*[^;]+;')
$sharedSource = Get-Content -LiteralPath (Join-Path $modRoot '..\..\tools\shared\CorpseQualityBuckets.cs') -Raw
$thresholds = [regex]::Matches($sharedSource, 'public const float (?:Meager|Worthy|Potent)MaximumQuality = [^;]+;')
$harness = @'
using System;
public static class Mathf {
    public static float Clamp(float value, float min, float max) { return Math.Max(min, Math.Min(max, value)); }
    public static float Clamp01(float value) { return Clamp(value, 0, 1); }
    public static int RoundToInt(float value) { return (int)Math.Round(value); }
    public static int FloorToInt(float value) { return (int)Math.Floor(value); }
}
namespace UnityEngine { public static class Random { public static float value = 1; } }
public class EssenceRewardHarness {
    public class Entry { public float Value; }
    public Entry _bloodEssenceRewardMultiplier = new Entry { Value = 1 };
    private float GetBloodPower() { return 100; }
    CONSTANTS
    METHOD
}
'@
$compiledSource = $harness.Replace('CONSTANTS', ($constants.Value -join "`n")).Replace('METHOD', $method.Value.Replace('private float', 'public float'))
$compiledSource += 'namespace Grailwright.Shared { public static class CorpseQualityBuckets {' + ($thresholds.Value -join "`n") + '} }'
Add-Type -TypeDefinition $compiledSource
$reward = New-Object EssenceRewardHarness
$qualities = @(0.0, 0.4, 0.7, 1.0)
foreach ($case in @(
    @{ Multiplier = 1.0; Roll = 1.0; Expected = @(1, 3, 5, 10) },
    @{ Multiplier = 2.0; Roll = 1.0; Expected = @(2, 6, 10, 20) },
    @{ Multiplier = 5.0; Roll = 0.0; Expected = @(10, 20, 35, 65) },
    @{ Multiplier = 0.25; Roll = 1.0; Expected = @(1, 1, 1, 3) },
    @{ Multiplier = 0.5; Roll = 1.0; Expected = @(1, 2, 3, 5) },
    @{ Multiplier = 99.0; Roll = 1.0; Expected = @(5, 15, 25, 50) },
    @{ Multiplier = -2.0; Roll = 1.0; Expected = @(1, 1, 1, 3) },
    @{ Multiplier = [float]::NaN; Roll = 1.0; Expected = @(1, 3, 5, 10) },
    @{ Multiplier = [float]::PositiveInfinity; Roll = 1.0; Expected = @(1, 3, 5, 10) }
)) {
    $reward._bloodEssenceRewardMultiplier.Value = $case.Multiplier
    [UnityEngine.Random]::value = $case.Roll
    for ($index = 0; $index -lt $qualities.Count; $index++) {
        $actual = $reward.GetBloodEssenceGainForQuality($qualities[$index])
        if ($actual -ne $case.Expected[$index]) {
            throw "Reward mismatch at quality $($qualities[$index]), multiplier $($case.Multiplier): $actual"
        }
    }
}
$reward._bloodEssenceRewardMultiplier = $null
if ($reward.GetBloodEssenceGainForQuality(1) -ne 10) { throw 'Missing config must preserve default rewards.' }
if ($source -notmatch '(?s)"BloodEssenceRewardMultiplier",\s*1.0f,.*?new AcceptableValueRange<float>\(0.25f, 5.0f\)' -or
    !$source.Contains('RestorePreservedFloat("Blood Power\nBloodEssenceRewardMultiplier", _bloodEssenceRewardMultiplier')) {
    throw 'Multiplier must bind bounded defaults and remain eligible for config preservation.'
}
Write-Output 'Blood Essence reward multiplier executable checks passed.'
