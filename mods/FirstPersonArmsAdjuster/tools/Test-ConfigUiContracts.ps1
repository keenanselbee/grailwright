[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$modRoot = Split-Path -Parent $PSScriptRoot
$sourcePath = Join-Path $modRoot "src\FirstPersonArmsAdjuster.cs"
if (-not (Test-Path -LiteralPath $sourcePath -PathType Leaf)) {
    throw "Missing source file: $sourcePath"
}

$source = Get-Content -LiteralPath $sourcePath -Raw
$expectedSections = @(
    "General",
    "Position",
    "Equipment Depth",
    "Head Bob",
    "Animation Guards",
    "Finishers",
    "Advanced - Guard Tuning",
    "Advanced - Retraction Profile",
    "Advanced - Armor Retraction",
    "Advanced - Head Bob",
    "Advanced - Effects",
    "Diagnostics"
)
$expectedLabels = @(
    "Enabled",
    "Base / Unarmed Depth Offset (m)",
    "Horizontal Offset (m)",
    "Vertical Offset (m)",
    "Shoulder Retraction (m)",
    "Spine Retraction (%)",
    "Spine1 Retraction (%)",
    "Spine2 Retraction (%)",
    "Left Shoulder Retraction (%)",
    "Right Shoulder Retraction (%)",
    "Upper-Arm Retraction (%)",
    "Forearm Retraction (%)",
    "Lower Torso Retraction (%)",
    "Chest Helper Retraction (%)",
    "Shoulder-Fix Retraction (%)",
    "Native Cloth Retraction (%)",
    "Torso Renderer Retraction (%)",
    "Test Retraction Bone Name",
    "Test Bone Retraction (%)",
    "Use Separate Equipment Depths",
    "Melee Depth Offset (m)",
    "Bow Depth Offset (m)",
    "Magic Depth Offset (m)",
    "Enable Head Bob",
    "Head Bob Strength",
    "Head Bob Smoothness",
    "Sprint Emphasis",
    "Head Bob Speed (%)",
    "Force Full Viewmodel Stabilization",
    "Viewmodel Stabilization (%)",
    "Suppress Motion Blur During Head Bob",
    "Temporal-Safe Head Bob Timing (Test)",
    "Enable Animation Guards",
    "Enable Attack Guards",
    "Enable Dodge Guard",
    "Enable Sheathing Guard",
    "Enable Bow Draw Guard",
    "Bow Draw Maximum Offset (%)",
    "Sprint Shoulder Retraction (m)",
    "Use Shared Guard Target",
    "Shared Move Toward Vanilla (%)",
    "Finisher Move Toward Vanilla (%)",
    "Finisher Shoulder Retraction (m)",
    "Finisher Torso Emphasis (%)",
    "Hide Torso Renderer During Finishers",
    "Normal Offset Retained - Shared Target Off (0-1)",
    "Extra Depth - Shared Target Off (m)",
    "Extra Vertical - Shared Target Off (m)",
    "Keep Attached Effects Aligned",
    "Diagnostics"
)

$metadataCount = ([regex]::Matches(
    $source,
    "new Grailwright\.Shared\.ConfigRecoveryUiMetadata")).Count
if ($metadataCount -ne $expectedLabels.Count) {
    throw "Expected $($expectedLabels.Count) user-facing UI metadata entries; found $metadataCount."
}

foreach ($section in $expectedSections) {
    if (-not $source.Contains('DisplaySection = "' + $section + '"')) {
        throw "Missing FoA Mod Manager display section: $section"
    }
}

foreach ($label in $expectedLabels) {
    if (-not $source.Contains('DisplayName = "' + $label + '"')) {
        throw "Missing FoA Mod Manager display label: $label"
    }
}

$expectedSectionOrders = [ordered]@{
    "General" = 0
    "Position" = 10
    "Equipment Depth" = 20
    "Head Bob" = 30
    "Animation Guards" = 40
    "Finishers" = 50
    "Advanced - Guard Tuning" = 100
    "Advanced - Retraction Profile" = 110
    "Advanced - Armor Retraction" = 120
    "Advanced - Head Bob" = 130
    "Advanced - Effects" = 140
    "Diagnostics" = 900
}
$metadataPattern = '(?s)new Grailwright\.Shared\.ConfigRecoveryUiMetadata\s*\{\s*DisplaySection = "(?<section>[^"]+)",\s*DisplayName = "(?<name>[^"]+)",\s*SectionOrder = (?<sectionOrder>[^,\r\n]+),\s*Order = (?<order>\d+)\s*\}'
$metadataMatches = [regex]::Matches($source, $metadataPattern)
if ($metadataMatches.Count -ne $expectedLabels.Count) {
    throw "Could not parse every FPAA UI metadata entry for ordering validation."
}

$usedSectionOrders = @{}
$usedSettingOrders = @{}
foreach ($metadata in $metadataMatches) {
    $section = $metadata.Groups['section'].Value
    $name = $metadata.Groups['name'].Value
    $sectionOrderToken = $metadata.Groups['sectionOrder'].Value.Trim()
    $sectionOrder = if ($sectionOrderToken -eq 'Grailwright.Shared.ConfigUiDescription.DiagnosticsSectionOrder') {
        900
    } else {
        [int]$sectionOrderToken
    }
    $order = [int]$metadata.Groups['order'].Value

    if (-not $expectedSectionOrders.Contains($section) -or
        $expectedSectionOrders[$section] -ne $sectionOrder) {
        throw "Unexpected FoA Mod Manager section order for '$section': $sectionOrder"
    }
    if ($usedSectionOrders.ContainsKey($sectionOrder) -and
        $usedSectionOrders[$sectionOrder] -ne $section) {
        throw "Duplicate FoA Mod Manager section order $sectionOrder for '$section' and '$($usedSectionOrders[$sectionOrder])'."
    }
    $usedSectionOrders[$sectionOrder] = $section

    $settingOrderKey = $section + '|' + $order
    if ($usedSettingOrders.ContainsKey($settingOrderKey)) {
        throw "Duplicate setting order $order in '$section' for '$name' and '$($usedSettingOrders[$settingOrderKey])'."
    }
    $usedSettingOrders[$settingOrderKey] = $name
}

if ($source -notmatch '(?s)"ConfigSchemaVersion",\s*ConfigSchemaVersion,.+BrowsableAttribute\(false\)' -or
    $source -notmatch 'private const int ConfigSchemaVersion = 23;') {
    throw "The schema marker must remain hidden and use schema 23 for the validated finisher defaults."
}

Write-Host "First Person Arms Adjuster config UI contracts passed."
