[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$modRoot = Split-Path -Parent $PSScriptRoot
$sourcePath = Join-Path $modRoot 'src\VersatileWeapons.cs'
$harnessPath = Join-Path $PSScriptRoot 'SheathedPresentationHarness.cs'
foreach ($path in @($sourcePath, $harnessPath)) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Missing executable test input: $path"
    }
}

$source = Get-Content -LiteralPath $sourcePath -Raw
$harness = Get-Content -LiteralPath $harnessPath -Raw

function Get-ProductionMethod([string]$Name) {
    $pattern = '(?ms)^        private void\s+' + [regex]::Escape($Name) + '\s*\(.*?^        \}'
    $match = [regex]::Match($source, $pattern)
    if (-not $match.Success) {
        throw "Missing production method: $Name"
    }

    return $match.Value
}

foreach ($requiredField in @(
    '_offHandTwoHandedPresentationWeapon',
    '_offHandTwoHandedPresentationOriginalParent',
    '_offHandTwoHandedPresentationAppliedParent',
    '_offHandTwoHandedPresentationLocalPosition',
    '_offHandTwoHandedPresentationLocalRotation',
    '_offHandTwoHandedPresentationLocalScale'
)) {
    if ($source -notmatch [regex]::Escape($requiredField)) {
        throw "Missing production sheathed-presentation state: $requiredField"
    }
}

$methods = @(
    'UpdateOffHandTwoHandedPresentation',
    'RestoreOffHandTwoHandedPresentation'
) | ForEach-Object { Get-ProductionMethod $_ }
$harness = $harness.Replace(
    '// PRODUCTION_PRESENTATION_METHODS',
    ($methods -join "`n"))

# Compile the production presentation methods verbatim. The harness supplies
# only the Unity transform, hero, and active-offhand selection behavior needed
# to exercise parent and local-pose ownership across VSG sheathing transitions.
Add-Type -TypeDefinition $harness -Language CSharp
[VersatileWeaponsSheathedPresentationTests.Plugin]::Run()
