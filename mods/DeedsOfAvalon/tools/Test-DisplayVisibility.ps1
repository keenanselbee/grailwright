[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (Join-Path $modRoot "src\DeedsOfAvalon.cs") -Raw

$displayToggles = @(
    '_showCharacterName', '_showLevel', '_showExperience', '_showHealth',
    '_showMana', '_showStamina', '_showEtherealCobweb', '_showGold',
    '_showEncumbrance', '_showAttributePoints', '_showSkillPoints',
    '_showCatalystPoints', '_showArthurMemories', '_showWyrdWhispers',
    '_showWyrdnightsSurvived', '_showQuestsCompleted', '_showLocationsDiscovered',
    '_showRecipesLearned', '_showItemsCrafted', '_showTotalGoldEarned',
    '_showFoodEaten', '_showPotionsUsed', '_showFishCaught', '_showCrimesCommitted',
    '_showLocksPicked', '_showItemsPickpocketed', '_showActiveBounty',
    '_showHighestBounty', '_showHoursRested', '_showDeaths', '_showBloodEssence',
    '_showBloodPower', '_showCorpsesDrained', '_showMeagerCorpses',
    '_showWorthyCorpses', '_showPotentCorpses', '_showPrimeCorpses',
    '_showSoulVigor', '_showNecromanticPower', '_showCorpsesHarvested',
    '_showMeagerHarvests', '_showWorthyHarvests', '_showPotentHarvests',
    '_showPrimeHarvests', '_showFoesDefeated'
)

if ($displayToggles.Count -ne 45) {
    throw "Expected 45 explicit display toggles."
}

function Get-CSharpMethodBody {
    param(
        [string] $Text,
        [string] $Signature
    )

    $start = $Text.IndexOf($Signature, [StringComparison]::Ordinal)
    if ($start -lt 0) {
        throw "Could not locate authored method: $Signature"
    }

    $brace = $Text.IndexOf('{', $start)
    if ($brace -lt 0) {
        throw "Could not locate method body: $Signature"
    }

    $depth = 0
    for ($index = $brace; $index -lt $Text.Length; $index++) {
        if ($Text[$index] -eq '{') {
            $depth++
        }
        elseif ($Text[$index] -eq '}') {
            $depth--
            if ($depth -eq 0) {
                return $Text.Substring($start, $index - $start + 1)
            }
        }
    }

    throw "Could not close method body: $Signature"
}

foreach ($toggle in $displayToggles) {
    $bindPattern = [regex]::Escape($toggle) + '\s*=\s*Config\.Bind\([^\r\n]+,\s*true,\s*ConfigUi\([^\r\n]+Hiding this display does not stop tracking, saving, or JSON export\.'
    if (-not [regex]::IsMatch($source, $bindPattern)) {
        throw "Display toggle $toggle must be default-on with explicit display-only metadata."
    }
    if ($source.IndexOf('RestorePreserved(' + $toggle + ',', [StringComparison]::Ordinal) -lt 0) {
        throw "Display toggle $toggle is missing from typed settings recovery."
    }
    if ($source.IndexOf('                ' + $toggle + ',', [StringComparison]::Ordinal) -lt 0) {
        throw "Display toggle $toggle is missing from the display cache signature."
    }
}

$trackingMethods = @(
    'private bool ShouldTrack(',
    'private void OnHeroDied(',
    'private void ReconcileStatistics(',
    'internal bool RecordCorpseDrain(',
    'internal bool RecordBloodMagicEssence(',
    'internal bool RecordBloodMagicProgression(',
    'internal bool RecordSoulVigorStatistics(',
    'private bool ExportCurrentSavedStatistics(',
    'private StatisticsSnapshot CreateStatisticsSnapshot('
)
foreach ($signature in $trackingMethods) {
    $method = Get-CSharpMethodBody $source $signature
    foreach ($toggle in $displayToggles) {
        if ($method.IndexOf($toggle, [StringComparison]::Ordinal) -ge 0) {
            throw "$toggle must not gate tracking or export in $signature"
        }
    }
}

$buildRows = Get-CSharpMethodBody $source 'private List<PanelRow> BuildDeedRows(ContextualFacts facts)'
$buildRows = $buildRows.Replace(
    'private List<PanelRow> BuildDeedRows(ContextualFacts facts)',
    'public List<PanelRow> BuildDeedRows(ContextualFacts facts)')

$fieldDeclarations = ($displayToggles | ForEach-Object {
    'public BoolSetting ' + $_ + ' = new BoolSetting();'
}) -join [Environment]::NewLine

$harness = @"
using System;
using System.Collections.Generic;
using System.Globalization;

namespace DeedsDisplayVisibilityHarness
{
    public enum BloodMagicStatisticsMode { Simple, Detailed }
    public enum SoulAndServiceStatisticsMode { Simple, Detailed }

    public sealed class BoolSetting { public bool Value; }
    public sealed class ModeSetting<T> { public T Value; }

    public sealed class ContextualFacts
    {
        private readonly Dictionary<string, float> _values = new Dictionary<string, float>();
        public int Get(string key, int fallback) { float value; return _values.TryGetValue(key, out value) ? (int)value : fallback; }
        public float Get(string key, float fallback) { float value; return _values.TryGetValue(key, out value) ? value : fallback; }
        public void Set(string key, float value) { _values[key] = value; }
    }

    public static class Mathf
    {
        public static int RoundToInt(float value) { return (int)Math.Round(value, MidpointRounding.AwayFromZero); }
        public static int Clamp(int value, int minimum, int maximum) { return Math.Max(minimum, Math.Min(maximum, value)); }
    }

    public sealed class PanelRow
    {
        public readonly string Text;
        public readonly string Icon;
        public readonly string Style;
        public readonly int Value;
        public PanelRow(string text, string icon, string style, int value) { Text = text; Icon = icon; Style = style; Value = value; }
    }

    public sealed class Harness
    {
        public BoolSetting _showBloodMagicStatistics = new BoolSetting();
        public ModeSetting<BloodMagicStatisticsMode> _bloodMagicStatisticsMode = new ModeSetting<BloodMagicStatisticsMode>();
        public BoolSetting _showSoulAndServiceStatistics = new BoolSetting();
        public ModeSetting<SoulAndServiceStatisticsMode> _soulAndServiceStatisticsMode = new ModeSetting<SoulAndServiceStatisticsMode>();
$fieldDeclarations

        private static void AddRow(List<PanelRow> rows, int value, string label, string icon, string style)
        {
            rows.Add(new PanelRow(label + ": " + Math.Max(0, value).ToString("N0", CultureInfo.InvariantCulture), icon, style, Math.Max(0, value)));
        }

        private static int DisplayInteger(string label, int value) { return Math.Max(0, value); }
        private static string GoldEarnedIcon(int value) { return "gold"; }
        private static string CorpseTierIcon(ContextualFacts facts) { return "corpse"; }
        private static int SaturatingAdd(int left, int right) { return Math.Max(0, left) + Math.Max(0, right); }
        private static bool DiagnosticPreviewEnabled() { return false; }

$buildRows
    }
}
"@

Add-Type -TypeDefinition $harness -Language CSharp

function Set-AllDisplayToggles {
    param(
        $Harness,
        [bool] $Value
    )

    foreach ($toggle in $displayToggles) {
        $Harness.$toggle.Value = $Value
    }
}

function Get-RowTexts {
    param($Harness, $Facts)
    return @($Harness.BuildDeedRows($Facts) | ForEach-Object { $_.Text })
}

function Require-Contains {
    param([string[]] $Rows, [string] $Text, [string] $Message)
    if ($Rows -notcontains $Text) {
        throw $Message
    }
}

function Require-NotContains {
    param([string[]] $Rows, [string] $Text, [string] $Message)
    if ($Rows -contains $Text) {
        throw $Message
    }
}

$panel = [DeedsDisplayVisibilityHarness.Harness]::new()
$facts = [DeedsDisplayVisibilityHarness.ContextualFacts]::new()
Set-AllDisplayToggles $panel $false

$facts.Set('deeds.quests_completed', 9)
$hiddenRows = Get-RowTexts $panel $facts
Require-NotContains $hiddenRows 'Quests completed: 9' 'A hidden ordinary deed must not render.'
$facts.Set('deeds.quests_completed', 17)
$panel._showQuestsCompleted.Value = $true
$shownRows = Get-RowTexts $panel $facts
Require-Contains $shownRows 'Quests completed: 17' 'An ordinary deed must reappear with its value advanced while hidden.'

$facts.Set('blood.essence', 143)
$facts.Set('blood.power', 21)
$facts.Set('blood.corpses_drained.total', 23)
$facts.Set('blood.corpses_drained.meager', 12)
$facts.Set('blood.corpses_drained.worthy', 7)
$facts.Set('blood.corpses_drained.potent', 3)
$facts.Set('blood.corpses_drained.prime', 1)

Set-AllDisplayToggles $panel $false
$panel._showBloodMagicStatistics.Value = $true
$panel._bloodMagicStatisticsMode.Value = [DeedsDisplayVisibilityHarness.BloodMagicStatisticsMode]::Simple
$panel._showBloodEssence.Value = $true
$panel._showBloodPower.Value = $true
$panel._showCorpsesDrained.Value = $true
$bloodSimple = Get-RowTexts $panel $facts
Require-Contains $bloodSimple 'Blood Essence: 143 (21)' 'Simple Blood Magic mode must combine visible Essence and Power.'
Require-Contains $bloodSimple 'Corpses Drained: 23' 'Simple Blood Magic mode must show its enabled total.'
Require-NotContains $bloodSimple 'Meager corpses: 12' 'Simple Blood Magic mode must not show detailed tiers.'

$panel._showBloodEssence.Value = $false
$bloodPowerOnly = Get-RowTexts $panel $facts
Require-Contains $bloodPowerOnly 'Blood Power: 21' 'Blood Power must remain independently visible when Essence is hidden.'
Require-NotContains $bloodPowerOnly 'Blood Essence: 143 (21)' 'Hidden Blood Essence must not leave a combined row behind.'

$panel._bloodMagicStatisticsMode.Value = [DeedsDisplayVisibilityHarness.BloodMagicStatisticsMode]::Detailed
$panel._showCorpsesDrained.Value = $true
$panel._showMeagerCorpses.Value = $true
$panel._showWorthyCorpses.Value = $true
$panel._showPotentCorpses.Value = $true
$panel._showPrimeCorpses.Value = $true
$bloodDetailed = Get-RowTexts $panel $facts
Require-NotContains $bloodDetailed 'Corpses Drained: 23' 'Detailed Blood Magic mode must hide the total even when its toggle is enabled.'
foreach ($tier in @('Meager corpses: 12', 'Worthy corpses: 7', 'Potent corpses: 3', 'Prime corpses: 1')) {
    Require-Contains $bloodDetailed $tier 'Detailed Blood Magic mode must show each enabled tier.'
}
$panel._showMeagerCorpses.Value = $false
$panel._showWorthyCorpses.Value = $false
$panel._showPotentCorpses.Value = $false
$bloodPrimeOnly = Get-RowTexts $panel $facts
Require-Contains $bloodPrimeOnly 'Prime corpses: 1' 'An enabled detailed Blood Magic tier must remain visible.'
foreach ($tier in @('Meager corpses: 12', 'Worthy corpses: 7', 'Potent corpses: 3')) {
    Require-NotContains $bloodPrimeOnly $tier 'A hidden detailed Blood Magic tier must not render.'
}

$facts.Set('soul.soul_vigor', 116)
$facts.Set('soul.necromantic_power', 18)
$facts.Set('soul.harvests.meager', 12)
$facts.Set('soul.harvests.worthy', 7)
$facts.Set('soul.harvests.potent', 3)
$facts.Set('soul.harvests.prime', 1)

Set-AllDisplayToggles $panel $false
$panel._showSoulAndServiceStatistics.Value = $true
$panel._soulAndServiceStatisticsMode.Value = [DeedsDisplayVisibilityHarness.SoulAndServiceStatisticsMode]::Simple
$panel._showSoulVigor.Value = $true
$panel._showNecromanticPower.Value = $true
$panel._showCorpsesHarvested.Value = $true
$soulSimple = Get-RowTexts $panel $facts
Require-Contains $soulSimple 'Soul Vigor: 116 (18)' 'Simple Soul and Service mode must combine visible Vigor and Power.'
Require-Contains $soulSimple 'Corpses Harvested: 23' 'Simple Soul and Service mode must show its enabled total.'
Require-NotContains $soulSimple 'Meager harvests: 12' 'Simple Soul and Service mode must not show detailed tiers.'

$panel._showSoulVigor.Value = $false
$soulPowerOnly = Get-RowTexts $panel $facts
Require-Contains $soulPowerOnly 'Necromantic Power: 18' 'Necromantic Power must remain independently visible when Soul Vigor is hidden.'
Require-NotContains $soulPowerOnly 'Soul Vigor: 116 (18)' 'Hidden Soul Vigor must not leave a combined row behind.'

$panel._soulAndServiceStatisticsMode.Value = [DeedsDisplayVisibilityHarness.SoulAndServiceStatisticsMode]::Detailed
$panel._showCorpsesHarvested.Value = $true
$panel._showMeagerHarvests.Value = $true
$panel._showWorthyHarvests.Value = $true
$panel._showPotentHarvests.Value = $true
$panel._showPrimeHarvests.Value = $true
$soulDetailed = Get-RowTexts $panel $facts
Require-NotContains $soulDetailed 'Corpses Harvested: 23' 'Detailed Soul and Service mode must hide the total even when its toggle is enabled.'
foreach ($tier in @('Meager harvests: 12', 'Worthy harvests: 7', 'Potent harvests: 3', 'Prime harvests: 1')) {
    Require-Contains $soulDetailed $tier 'Detailed Soul and Service mode must show each enabled tier.'
}
$panel._showMeagerHarvests.Value = $false
$panel._showWorthyHarvests.Value = $false
$panel._showPotentHarvests.Value = $false
$soulPrimeOnly = Get-RowTexts $panel $facts
Require-Contains $soulPrimeOnly 'Prime harvests: 1' 'An enabled detailed Soul and Service tier must remain visible.'
foreach ($tier in @('Meager harvests: 12', 'Worthy harvests: 7', 'Potent harvests: 3')) {
    Require-NotContains $soulPrimeOnly $tier 'A hidden detailed Soul and Service tier must not render.'
}

Write-Output "Deeds display visibility contracts passed."
