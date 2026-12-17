[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
$modRoot = Split-Path -Parent $PSScriptRoot
$repoRoot = Split-Path -Parent (Split-Path -Parent $modRoot)
$plugin = Get-Content -LiteralPath (
    Join-Path $modRoot "src\EyesInTheDark.cs") -Raw
$visual = Get-Content -LiteralPath (
    Join-Path $modRoot "src\WyrdVisualRuntime.cs") -Raw
$boundary = Get-Content -LiteralPath (
    Join-Path $modRoot "src\BoundaryController.cs") -Raw
$layeredBoundary = Get-Content -LiteralPath (
    Join-Path $modRoot "src\LayeredBoundaryPass.cs") -Raw
$meter = Get-Content -LiteralPath (
    Join-Path $modRoot "src\ThreatMeter.cs") -Raw
$manifest = Get-Content -LiteralPath (
    Join-Path $modRoot "mod.json") -Raw

function Assert-VisualContract {
    param([bool]$Condition, [string]$Message)
    if (!$Condition) {
        throw "Eyes Wyrd visual contract failed: $Message"
    }
}

function Get-VisualMathMethodSource {
    param([string]$StartToken, [string]$EndToken)

    $start = $visual.IndexOf($StartToken, [StringComparison]::Ordinal)
    $end = $visual.IndexOf($EndToken, $start, [StringComparison]::Ordinal)
    Assert-VisualContract ($start -ge 0 -and $end -gt $start) `
        "could not extract $StartToken from WyrdVisualMath"
    return $visual.Substring($start, $end - $start)
}

$paletteStart = $visual.IndexOf(
    '    internal enum WyrdnessPalette',
    [StringComparison]::Ordinal)
$paletteEnd = $visual.IndexOf(
    '    internal struct WyrdVisualSettings',
    $paletteStart,
    [StringComparison]::Ordinal)
Assert-VisualContract ($paletteStart -ge 0 -and $paletteEnd -gt $paletteStart) `
    'could not extract WyrdnessPalette'
$paletteSource = $visual.Substring($paletteStart, $paletteEnd - $paletteStart)
$worldLowThreatBrightnessSource = Get-VisualMathMethodSource `
    '        public static float WorldLowThreatBrightness(' `
    '        public static float ThreatScale('
$threatScaleSource = Get-VisualMathMethodSource `
    '        public static float ThreatScale(' `
    '        public static float RedBlend('
$mathHarnessSource = @"
using System;

namespace UnityEngine
{
    public static class Mathf
    {
        public static float Max(float left, float right)
        {
            return Math.Max(left, right);
        }

        public static float Lerp(float start, float end, float amount)
        {
            return start + (end - start) * amount;
        }

        public static float Clamp01(float value)
        {
            return value < 0f ? 0f : (value > 1f ? 1f : value);
        }
    }
}

namespace EyesInTheDark
{
    using UnityEngine;

$paletteSource
    internal static class WyrdVisualMath
    {
$worldLowThreatBrightnessSource$threatScaleSource    }

    public static class WyrdVisualMathContractHarness
    {
        public static void Run()
        {
            float purpleLow = WyrdVisualMath.WorldLowThreatBrightness(
                WyrdnessPalette.Purple, 2f);
            Near(purpleLow, 3f, "Purple configured 2 calibrates to 3");
            Near(WyrdVisualMath.ThreatScale(0f, purpleLow, 1f), 3f,
                "Purple low threat remains 3");
            Near(WyrdVisualMath.ThreatScale(50f, purpleLow, 1f), 2f,
                "Purple mid threat becomes 2");
            Near(WyrdVisualMath.ThreatScale(100f, purpleLow, 1f), 1f,
                "Purple high threat becomes 1");

            float orangeLow = WyrdVisualMath.WorldLowThreatBrightness(
                WyrdnessPalette.NativeOrange, 2f);
            Near(orangeLow, 2f, "Orange configured 2 remains 2");
            Near(WyrdVisualMath.ThreatScale(0f, orangeLow, 1f), 2f,
                "Orange low threat remains 2");
            Near(WyrdVisualMath.ThreatScale(50f, orangeLow, 1f), 1.5f,
                "Orange mid threat becomes 1.5");
            Near(WyrdVisualMath.ThreatScale(100f, orangeLow, 1f), 1f,
                "Orange high threat becomes 1");

            Near(WyrdVisualMath.ThreatScale(50f, purpleLow, 1.5f), 2.25f,
                "Purple midpoint follows the brighter maximum-threat default");
            Near(WyrdVisualMath.ThreatScale(50f, orangeLow, 1.5f), 1.75f,
                "Orange midpoint follows the brighter maximum-threat default");
            Near(WyrdVisualMath.ThreatScale(100f, purpleLow, 1.5f), 1.5f,
                "Purple maximum-threat brightness defaults to 1.5");
            Near(WyrdVisualMath.ThreatScale(100f, orangeLow, 1.5f), 1.5f,
                "Orange maximum-threat brightness defaults to 1.5");

            Near(WyrdVisualMath.ThreatScale(0f, 1f, 2f), 1f,
                "Moon surface has no extra brightness at zero threat");
            Near(WyrdVisualMath.ThreatScale(50f, 1f, 2f), 1.5f,
                "Moon surface gains half its extra brightness at mid threat");
            Near(WyrdVisualMath.ThreatScale(100f, 1f, 2f), 2f,
                "Moon surface doubles at maximum threat");
            Near(WyrdVisualMath.ThreatScale(50f, 1f, 1f), 1f,
                "Moon surface multiplier of one disables extra brightness");
            Near(WyrdVisualMath.ThreatScale(100f, 1f, 0f), 0f,
                "Moon surface supports a dark maximum-threat endpoint");
            Near(WyrdVisualMath.ThreatScale(-10f, 1f, 2f), 1f,
                "Moon surface clamps threat below zero");
            Near(WyrdVisualMath.ThreatScale(110f, 1f, 2f), 2f,
                "Moon surface clamps threat above maximum");

            Near(WyrdVisualMath.WorldLowThreatBrightness(
                    WyrdnessPalette.Purple, 0f), 0f,
                "Purple zero brightness stays zero");
            Near(WyrdVisualMath.WorldLowThreatBrightness(
                    WyrdnessPalette.NativeOrange, -2f), 0f,
                "Orange negative brightness clamps to zero");
            Near(WyrdVisualMath.WorldLowThreatBrightness(
                    WyrdnessPalette.Purple, 2.5f), 3.75f,
                "Purple custom brightness retains palette calibration");
            Near(WyrdVisualMath.WorldLowThreatBrightness(
                    WyrdnessPalette.NativeOrange, 2.5f), 2.5f,
                "Orange custom brightness stays direct");

            Near(WyrdVisualMath.ThreatScale(0f, 0.8f, 1.2f), 0.8f,
                "HUD low threat scale is unchanged");
            Near(WyrdVisualMath.ThreatScale(50f, 0.8f, 1.2f), 1f,
                "HUD mid threat scale is unchanged");
            Near(WyrdVisualMath.ThreatScale(100f, 0.8f, 1.2f), 1.2f,
                "HUD high threat scale is unchanged");
        }

        private static void Near(float actual, float expected, string message)
        {
            if (Math.Abs(actual - expected) > 0.001f)
            {
                throw new InvalidOperationException(
                    message + "; expected=" + expected + ", actual=" + actual);
            }
        }
    }
}
"@
Add-Type -TypeDefinition $mathHarnessSource -Language CSharp
[EyesInTheDark.WyrdVisualMathContractHarness]::Run()

foreach ($required in @(
    'src/WyrdVisualRuntime.cs',
    'src/SettlementBorderRuntime.cs',
    'src/SettlementEffectBundle.cs',
    'UnityEngine.AssetBundleModule.dll',
    'UnityEngine.VFXModule.dll')) {
    Assert-VisualContract ($manifest.Contains($required)) "manifest omits $required"
}

foreach ($required in @(
    'TintSettlementBorders',
    'SettlementBorderColor',
    'SettlementBorderIntensity')) {
    Assert-VisualContract ($plugin.Contains('"' + $required + '"') -and $visual.Contains($required)) `
        "settlement setting is not wired into the visual runtime: $required"
}
foreach ($required in @(
    '_settlementBorders.Patch(harmony);',
    '_settlementBorders.Release();',
    '_active && _settings.TintSettlementBorders',
    '_settings.Palette == WyrdnessPalette.Purple')) {
    Assert-VisualContract ($visual.Contains($required)) "settlement integration omits $required"
}
Assert-VisualContract (([regex]::Matches($visual, 'RefreshSettlementBorders\(\);')).Count -eq 2) `
    'settlement controls must refresh during both load priming and ordinary visual updates'

foreach ($required in @(
    'public static float WorldLowThreatBrightness(',
    'private float CurrentWorldLowThreatBrightness()',
    'WyrdVisualMath.WorldLowThreatBrightness(',
    'MinimumWorldThreatBrightnessScale = CurrentWorldLowThreatBrightness()',
    'ThreatVisualScale = WyrdVisualMath.ThreatScale(',
    '? CurrentWorldLowThreatBrightness()')) {
    Assert-VisualContract ($plugin.Contains($required) -or $visual.Contains($required)) `
        "low-threat brightness wiring omits $required"
}
$boundaryScaleStart = $plugin.IndexOf(
    'ThreatVisualScale = WyrdVisualMath.ThreatScale(',
    [StringComparison]::Ordinal)
Assert-VisualContract ($boundaryScaleStart -ge 0) `
    'boundary threat scale construction was not found'
$boundaryScale = $plugin.Substring(
    $boundaryScaleStart,
    [Math]::Min(800, $plugin.Length - $boundaryScaleStart))
Assert-VisualContract ($boundaryScale.Contains(
        'CurrentWorldLowThreatBrightness()')) `
    'boundary does not use the palette-calibrated low-threat brightness helper'
Assert-VisualContract ($plugin -match
    'new Grailwright\.Shared\.ConfigRecoveryKeepCurrentDefaultRule\(\s*29,\s*"Wyrd Visuals",\s*"MinimumWorldThreatBrightnessScale",') `
    'schema 29 does not reset older customized low-threat brightness values'

foreach ($required in @(
    'private const int ConfigSchemaVersion = 30;',
    'DefaultMinimumWorldThreatBrightnessScale = 2.0f;',
    'DefaultMaximumWorldThreatBrightnessScale = 1.5f;',
    'DefaultWyrdnightBrightness = 0.75f;',
    'DefaultPurpleWyrdnessSaturation = 0.7f;',
    'DefaultThreatVisualSmoothingSeconds = 2.0f;',
    'DefaultThreatMeterBrightness = 1.0f;',
    'DefaultMinimumThreatMeterBrightnessScale = 0.8f;',
    'DefaultMaximumThreatMeterBrightnessScale = 1.2f;',
    'DefaultWorldThreatTargetColor = "#FF0000";',
    'DefaultMaximumWorldThreatColorShift = 0.8f;',
    'DefaultMoonSurfaceColor = "#3200FF";',
    'DefaultMoonSurfaceTintStrength = 0.75f;',
    'DefaultMoonSurfaceIntensity = 1.5f;',
    'DefaultMaximumThreatMoonSurfaceIntensityMultiplier = 2.0f;',
    'DefaultMoonCoronaColor = "#8000FF";',
    'DefaultMoonCoronaIntensity = 1.5f;',
    'DefaultMoonlightColor = "#3F007F";',
    'DefaultMoonlightTintStrength = 1.0f;',
    'DefaultNightSkyAmbientColor = "#7133AF";',
    'DefaultNightSkyAmbientTintStrength = 1.0f;',
    'DefaultProtectionBubbleColor = "#B050FF";',
    'DefaultWyrdVisualTransitionSeconds = 60.0f;',
    '"EnableWyrdnightVisuals"',
    '"WyrdVisualTransitionSeconds"',
    '"WyrdnessPalette"',
    '"WyrdnightBrightness"',
    '"PurpleWyrdnessSaturation"',
    '"PurpleThreatMeterColor"',
    '"OrangeThreatMeterColor"',
    '"PurpleThreatMeterRedColor"',
    '"OrangeThreatMeterRedColor"',
    '"PurpleThreatMeterBrightness"',
    '"OrangeThreatMeterBrightness"',
    '"ThreatVisualSmoothingSeconds"',
    '"MinimumWorldThreatBrightnessScale"',
    '"MaximumWorldThreatBrightnessScale"',
    '"WorldThreatTargetColor"',
    '"MaximumWorldThreatColorShift"')) {
    Assert-VisualContract ($plugin.Contains($required)) "plugin omits $required"
}

Assert-VisualContract ($plugin -match
    'MaximumThreatMoonSurfaceIntensityMultiplier = ValueOrDefault\(\s*_maximumThreatMoonSurfaceIntensityMultiplier,\s*DefaultMaximumThreatMoonSurfaceIntensityMultiplier\)') `
    'moon surface threat multiplier is not passed from live config'
Assert-VisualContract ($visual -match
    'Mathf.Clamp\(_settings.MoonSurfaceIntensity, 0f, 8f\)\s*\* scale\s*\* WyrdVisualMath.ThreatScale\(\s*_threat,\s*1f,\s*Mathf.Clamp\(\s*_settings.MaximumThreatMoonSurfaceIntensityMultiplier,\s*0f,\s*8f\)\)') `
    'moon surface does not compose its bounded multiplier with smoothed threat and world brightness'
Assert-VisualContract (([regex]::Matches($visual,
    '_settings.MaximumThreatMoonSurfaceIntensityMultiplier')).Count -eq 1) `
    'moon surface threat multiplier leaks into another visual layer'

foreach ($removed in @(
    'BoundaryThreatReactivity',
    'MinimumThreatIntensityMultiplier',
    'MaximumThreatIntensityMultiplier',
    'MaximumThreatThicknessMultiplier')) {
    Assert-VisualContract (!$plugin.Contains($removed)) "removed boundary threat setting remains: $removed"
    Assert-VisualContract (!$boundary.Contains($removed)) "boundary runtime retains: $removed"
}

foreach ($removedConfigKey in @(
    '"MinimumThreatVisualScale"',
    '"MaximumThreatVisualScale"',
    '"ThreatRedColor"',
    '"MaximumThreatRedBlend"')) {
    Assert-VisualContract (!$plugin.Contains($removedConfigKey)) "retired shared world/meter setting remains: $removedConfigKey"
}

foreach ($required in @(
    'MinimumWorldThreatBrightnessScale',
    'MaximumWorldThreatBrightnessScale',
    'WorldThreatTargetColor',
    'MaximumWorldThreatColorShift')) {
    Assert-VisualContract ($visual.Contains($required)) "world visual runtime omits $required"
}

foreach ($required in @(
    'DayNightSystemTypeName',
    'WyrdnightSphereRepellerTypeName',
    'MoonSurfaceColor',
    'MoonCoronaColor',
    'MoonlightColor',
    'NightSkyAmbientColor',
    'ProtectionBubbleColor',
    'WyrdVisualMath.ThreatScale(',
    'WyrdVisualMath.ShiftTowardRed(',
    'WyrdVisualMath.AdvanceBlend(',
    'public static float CenteredDuskBlend(',
    'TransitionSeconds',
    'DayNightSystemHandleExposurePostfix',
    'ApplyWyrdnightBrightness(',
    'settings.WyrdnightBrightness',
    '_lastReportedWyrdnightBrightness',
    'return brightness * 1.75f;',
    'settings.WyrdnightBrightness',
    '2f) * 0.35f;',
    'exposurePostfix.after',
    '"owrocc.DayNightLightTweaks"',
    'exposure.compensation.value * multiplier + compensation;',
    'exposure.fixedExposure.value * multiplier - compensation;',
    'public static float SmoothThreat(',
    'activeSeconds / halfLifeSeconds',
    'settings.ThreatSmoothingHalfLifeSeconds',
    'WyrdVisualMath.ScaleRgbLinear(',
    'public static Color ScaleSaturation(',
    'float retainedSaturation = Mathf.Clamp01(',
    'Color linear = color.linear;',
    'linear.r * 0.2126f',
    'linear.g * 0.7152f',
    'linear.b * 0.0722f',
    'linear.r = Mathf.Lerp(',
    'linear.g = Mathf.Lerp(',
    'linear.b = Mathf.Lerp(',
    'Color adjusted = linear.gamma;',
    'PurpleWyrdnessSaturation',
    '_lastReportedPurpleSaturation',
    'BeginLoadThreatTransition(',
    '_loadThreatTransitionActive',
    '_visualBlend',
    '_transitioning',
    'WyrdnessPalette.NativeOrange',
    'DynamicGI.UpdateEnvironment();',
    'EnvironmentRefreshIntervalSeconds = 0.25f;',
    'FlushEnvironmentRefresh(false);',
    '_parsedColors',
    'CalculationVersion',
    'ReapplyDayNightState(',
    'if (!_active)',
    'RestoreDayNightSystems();',
    'RestoreProtectionBubbles();')) {
    Assert-VisualContract ($visual.Contains($required)) "integrated runtime omits $required"
}

$sampleLinear = @(0.18, 0.04, 0.72)
$sampleLuminance = $sampleLinear[0] * 0.2126 `
    + $sampleLinear[1] * 0.7152 `
    + $sampleLinear[2] * 0.0722
$halfSaturation = @(
    ($sampleLuminance + ($sampleLinear[0] - $sampleLuminance) * 0.5),
    ($sampleLuminance + ($sampleLinear[1] - $sampleLuminance) * 0.5),
    ($sampleLuminance + ($sampleLinear[2] - $sampleLuminance) * 0.5))
$halfLuminance = $halfSaturation[0] * 0.2126 `
    + $halfSaturation[1] * 0.7152 `
    + $halfSaturation[2] * 0.0722
$originalChroma = (
    ($sampleLinear | Measure-Object -Maximum).Maximum `
        - ($sampleLinear | Measure-Object -Minimum).Minimum)
$halfChroma = (
    ($halfSaturation | Measure-Object -Maximum).Maximum `
        - ($halfSaturation | Measure-Object -Minimum).Minimum)
Assert-VisualContract ([Math]::Abs($halfLuminance - $sampleLuminance) -lt 0.000001) `
    "half saturation does not preserve linear-light luminance"
Assert-VisualContract ([Math]::Abs($halfChroma - $originalChroma * 0.5) -lt 0.000001) `
    "half saturation does not halve linear-light chroma"
Assert-VisualContract (!$visual.Contains('Color.RGBToHSV(')) `
    "HSV-value saturation scaling can still brighten the world palette"

$twoSecondBlend = 1.0 - [Math]::Pow(0.5, 2.0 / 2.0)
$sixSecondBlend = 1.0 - [Math]::Pow(0.5, 6.0 / 2.0)
Assert-VisualContract ([Math]::Abs($twoSecondBlend - 0.5) -lt 0.000001) `
    "default threat smoothing does not apply half a jump after two seconds"
Assert-VisualContract ([Math]::Abs($sixSecondBlend - 0.875) -lt 0.000001) `
    "default threat smoothing does not settle to 87.5 percent after six seconds"
Assert-VisualContract ($plugin -match '_wyrdVisuals\.Update\([\s\S]*?_threat\.Value,\s*settings\);') `
    "authoritative gameplay threat is no longer passed separately into visuals"

foreach ($required in @(
    'beginNaturalTransition',
    'canContinueTransition',
    'WorldTimescalePolicy.RemainingNightRealSeconds(',
    'WorldTimescalePolicy.RemainingDaylightRealSeconds(',
    'WorldTimescalePolicy.ElapsedNightRealSeconds(',
    'WyrdVisualMath.PreDawnBlendLimit(',
    'WyrdVisualMath.CenteredDuskBlend(',
    'phaseBlendLimit',
    'LoadThreatVisualTransitionSeconds',
    'IsStableExteriorVisualPhase(',
    'CurrentVisualIntent(',
    'IsKnownValidWyrdNightForVisuals(',
    'IsKnownDaylightForVisuals(',
    'PrimeWyrdVisualsDuringTransientLoad(',
    'TrySampleImmediateVisualState(',
    '_visualLoadContinuityPending',
    '_wyrdVisuals.TargetActive',
    '_wyrdVisuals.Prime(')) {
    Assert-VisualContract ($plugin.Contains($required)) "plugin omits transition ownership token $required"
}

Assert-VisualContract ($plugin.Contains('!observation.IsResting')) "gameplay Wyrdnight validity no longer excludes rest"
$visualNightStart = $plugin.IndexOf('private static bool IsKnownValidWyrdNightForVisuals(', [StringComparison]::Ordinal)
$visualDayStart = $plugin.IndexOf('private static bool IsKnownDaylight(', $visualNightStart, [StringComparison]::Ordinal)
Assert-VisualContract ($visualNightStart -ge 0 -and $visualDayStart -gt $visualNightStart) "visual Wyrdnight predicate was not found"
$visualNightMethod = $plugin.Substring($visualNightStart, $visualDayStart - $visualNightStart)
Assert-VisualContract (!$visualNightMethod.Contains('observation.IsResting')) "rest still disables Wyrdnight visuals"

foreach ($required in @(
    'public bool TargetActive',
    'public void Prime(',
    'ApplyDayNightSystem(state.Component);')) {
    Assert-VisualContract ($visual.Contains($required)) "visual continuity runtime omits $required"
}

$skyStart = $visual.IndexOf('private void ApplySky(', [StringComparison]::Ordinal)
$skyEnd = $visual.IndexOf('private Color PaletteColor(', $skyStart, [StringComparison]::Ordinal)
Assert-VisualContract ($skyStart -ge 0 -and $skyEnd -gt $skyStart) "night-sky method was not found"
$skyMethod = $visual.Substring($skyStart, $skyEnd - $skyStart)
Assert-VisualContract (!$skyMethod.Contains('ShiftTowardRed(')) "night sky incorrectly shifts toward red"
Assert-VisualContract (!$visual.Contains('SkyEmissionMultiplierId')) "Eyes still owns original sky emission"
Assert-VisualContract (!$visual.Contains('MoonlightTintStrength * scale')) "threat still weakens the configured moonlight tint"
Assert-VisualContract (!$visual.Contains('NightSkyAmbientTintStrength * scale')) "threat still weakens the configured sky tint"
Assert-VisualContract (!$visual.Contains('MoonSurfaceTintStrength * scale')) "threat still weakens the configured moon-surface tint"
Assert-VisualContract (!$plugin.Contains('PurpleWyrdnessBrightness')) "retired Purple brightness setting remains in the plugin"
Assert-VisualContract (!$visual.Contains('PurpleWyrdnessBrightness')) "retired Purple brightness plumbing remains in the visual runtime"
foreach ($retired in @(
    'PurpleExposureMultiplier',
    'PurpleExposureCompensation',
    'PurpleIndirectDiffuseMultiplier')) {
    Assert-VisualContract (!$plugin.Contains($retired)) "retired config setting remains in the plugin: $retired"
    Assert-VisualContract (!$visual.Contains($retired)) "retired visual plumbing remains: $retired"
}
Assert-VisualContract (!$visual.Contains('HandleIndirectLighting')) "Eyes still patches native indirect lighting"
Assert-VisualContract (!$visual.Contains('indirectDiffuseLightingMultiplier')) "Eyes still writes native indirect diffuse lighting"
Assert-VisualContract (!$visual.Contains('postExposure')) "Eyes still modifies HDRP post-exposure"
Assert-VisualContract (!$visual.Contains('GammaSetting')) "Eyes still modifies HDRP gamma"
Assert-VisualContract (!$visual.Contains('VolumeProfile')) "Eyes still owns a global volume profile"
Assert-VisualContract ($visual.Contains('Shader.PropertyToID("_SkyTint")')) "night sky does not use the full-sky tint"
Assert-VisualContract (!$visual.Contains('Shader.PropertyToID("_NightSkyTint")')) "narrow night-texture tint remains"
Assert-VisualContract ($visual.Contains("WyrdVisualMath.ScaleSaturation(`r`n                    ReadColor(") -or $visual.Contains("WyrdVisualMath.ScaleSaturation(`n                    ReadColor(")) `
    "Purple saturation is not applied to configured world base colors"
Assert-VisualContract ($boundary.Contains('WyrdVisualMath.ScaleSaturation(')) `
    "Purple saturation is not applied to the configured boundary base color"
Assert-VisualContract (!$meter.Contains('PurpleWyrdnessSaturation')) `
    "world saturation incorrectly changes the independently configured threat meter"

foreach ($required in @(
    'Mathf.Max(0f, brightness)',
    'private const float BrightnessScale = 3.0f;',
    'DefaultPurpleColorText = "#1F003F";',
    'DefaultOrangeColorText = "#3F1F00";',
    'WyrdVisualMath.ShiftTowardRed(',
    'WyrdVisualMath.ThreatScale(')) {
    Assert-VisualContract ($meter.Contains($required)) "threat meter omits $required"
}
foreach ($required in @(
    'ThreatVisualScale',
    'WyrdVisualMath.ShiftTowardRed(',
    'WyrdnessPalette.NativeOrange',
    '_layeredPass.SetVisibility(visible);')) {
    Assert-VisualContract ($boundary.Contains($required)) "boundary does not use unified response: $required"
}

Assert-VisualContract (
    ([regex]::Matches($visual, 'DynamicGI\.UpdateEnvironment\(\);')).Count -eq 1) `
    "environment lighting has more than one refresh call site"
Assert-VisualContract (
    $layeredBoundary.Contains('_visibilityIntensity <= 0.0001f')) `
    "inactive layered boundary still reaches the fullscreen draw path"

Assert-VisualContract ($plugin.Contains('wyrdness.IsInRepeller(hero.Coords)')) `
    "boundary visibility does not query physical repeller coverage"
Assert-VisualContract ($plugin.Contains('NightStateEvaluator.CanShowBoundary(')) `
    "boundary visibility does not use the authoritative weather-clock policy"
Assert-VisualContract (!$boundary.Contains('_nativeRuntimeMaterial')) `
    "boundary visibility still depends on a cached native material"

Assert-VisualContract (!(Test-Path -LiteralPath (
    Join-Path $repoRoot 'mods\PurpleMoonTest'))) "standalone PurpleMoonTest package remains"

Write-Host "Eyes in the Dark Wyrd visual contracts passed."
